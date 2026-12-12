# Übersetzte Anforderung: Autorisierung für Hilfe- und Attachment-Endpunkte (Issue #660)

## Fachliche Zusammenfassung

Die Autorisierungsentscheidungen für Hilfeinhalte (`api/help`), benutzerbezogene Attachments und öffentliche Standardsymbol-Assets (`StandardSymbolCatalog`) sind bereits getroffen und werden nun dokumentiert, umgesetzt und durch Tests abgesichert. Konkret: Hilfeinhalte bleiben bewusst anonym abrufbar (explizites `[AllowAnonymous]` am `HelpController`), der anonyme tokenbasierte Attachment-Download wird vollständig entfernt (Endpoint `POST api/attachments/{id}/download-token`, Token-Validierungszweig in `DownloadAsync`, API-Client-Methode und DTO), und der bereits dokumentierte öffentliche Symbolpfad des `StandardSymbolCatalog` bleibt bestehen. Die exakten Verweigerungsantworten (Statuscodes) werden explizit festgelegt, dokumentiert und durch Tests für erlaubte und verweigerte Zugriffe abgesichert.

## Fachlicher Scope

- **Verarbeitungseinheit:** Ein HTTP-Zugriff auf einen der drei klar getrennten Endpunkt-Bereiche: (1) statische Hilfeinhalte unter `api/help`, (2) benutzerbezogene Attachments unter `api/attachments` (insbesondere `GET api/attachments/{id}/download`), (3) öffentliche Standardsymbol-Assets des `StandardSymbolCatalog`, die über denselben Download-Pfad aufgelöst werden.
- **Auslösende Ereignisse:** HTTP-Requests von Browsern/API-Clients — sowohl anonym (ohne JWT) als auch authentifiziert (JWT-Bearer). Kein Zeit- oder Systemtrigger; reine Zugriffskontrolle auf bestehende Endpunkte.
- **Erwartete Wirkung:**
  - Hilfeinhalte sind anonym und authentifiziert abrufbar (200 bei vorhandenem Inhalt), die öffentliche Bereitstellung ist als Sicherheitsentscheidung dokumentiert.
  - Benutzerbezogene Attachments sind ausschließlich authentifiziert und nur für den Owner abrufbar; anonyme Aufrufe und Fremdzugriffe werden mit einem explizit festgelegten Verweigerungscode beantwortet.
  - Der frühere Endpunkt `POST api/attachments/{id}/download-token` existiert nicht mehr; der anonyme Token-Query-Parameter am Download hat keine Wirkung mehr.
  - Katalog-GUIDs des `StandardSymbolCatalog` liefern weiterhin anonym die statischen Symbol-Assets aus `wwwroot`.
- **Umgang mit fehlenden Objekten:**
  - Attachment-Datensatz nicht vorhanden oder gelöscht: Download schlägt mit dem festgelegten Verweigerungscode fehl (bisher `NotFound`/404) — Datensatz wird nicht erzeugt.
  - Symbol-Asset-Datei unter `wwwroot` fehlt: 404.
  - Nicht authentifizierter Benutzerkontext: keine Erzeugung von Sitzungen o. Ä.; der Request wird abgelehnt (Challenge/401/403 bzw. bewusstes 404 — exakter Code wird festgelegt und dokumentiert).
- **Scope-Ausschlüsse:**
  - Kein Widerrufskonzept für Tokens und keine Einmal-Token — entfällt, weil der anonyme Token-Pfad vollständig entfernt wird.
  - Keine Invalidierung bestehender Tokens bei Passwortänderung, Security-Stamp-Wechsel, Deaktivierung oder Löschung des Benutzers — obsolet durch die Entfernung des Token-Pfads; bereits ausgestellte, noch gültige Tokens verlieren mit der Auslieferung schlicht ihre Wirkung, ein Übergangskonzept ist nicht gefordert.
  - Keine Erweiterung oder Neukonzeption der Token-Eigenschaften (Lebensdauer 10–3600 s, Standard 60 s wurden bestätigt, werden aber nicht mehr benötigt).
  - Keine Änderung am Inhalt oder an der Integritäts-/Sanitizing-Prüfung der Hilfeinhalte und keine funktionale Änderung an den übrigen Attachment-Endpunkten (Upload, Liste, Update, Delete, Kategorien).
  - Kein sonstiger Ausbau des `StandardSymbolCatalog`; nur Abgrenzung/Dokumentation.

## Betroffene Klassen und Komponenten

- **Controller:**
  - `FinanceManager.Web.Controllers.HelpController` (`FinanceManager.Web/Controllers/HelpController.cs`) — ergänzt `[AllowAnonymous]` als explizite, dokumentierte Entscheidung.
  - `FinanceManager.Web.Controllers.AttachmentsController` (`FinanceManager.Web/Controllers/AttachmentsController.cs`) — Entfernung von `CreateDownloadTokenAsync` (Zeilen 239–267), des anonymen Token-Zweigs in `DownloadAsync` (Zeilen 311–331) und des `[AllowAnonymous]`-Attributs am Download; Bereinigung von `IDataProtectionProvider`/`_protector`/`ProtectorPurpose`, sofern danach ungenutzt. Der `StandardSymbolCatalog`-Auflösungsblock (Zeilen 287–301) bleibt und muss trotz Entfernung von `[AllowAnonymous]` anonym erreichbar bleiben — hierzu ist zu klären/umzusetzen, wie der Symbolpfad technisch anonym bleibt (z. B. `[AllowAnonymous]` am Download mit interner Authentifizierungsprüfung, oder separate Behandlung), ohne benutzerbezogene Attachments preiszugeben.
- **Shared/API-Client:**
  - `FinanceManager.Shared/IApiClient.cs` — Entfernung von `Attachments_CreateDownloadTokenAsync` (Zeile 436).
  - `FinanceManager.Shared/ApiClient.Attachments.cs` — Entfernung der Implementierung (Zeilen 187–193).
  - `FinanceManager.Shared/Dtos/Attachments/AttachmentDownloadTokenDto.cs` — Entfernung des DTO.
- **Services/Domain:** `IAttachmentService`/`AttachmentService` bleiben unverändert (Owner-Filterung bereits vorhanden); keine neuen Entitäten, Enums oder Interfaces.
- **Dokumentation:** `Docs/development.md` (Abschnitt um Zeile 166 zum `StandardSymbolCatalog`) bzw. verlinkte Sicherheits-/Betriebsdokumentation — Festhaltung aller drei Entscheidungen inkl. Begründung, Schutzumfang, akzeptierten Restrisiken und der festgelegten Antwortcodes.
- **Tests:**
  - `FinanceManager.Tests/Controllers/HelpControllerSecurityTests.cs` — Attribut-/Zugriffstests (anonym + authentifiziert erlaubt).
  - `FinanceManager.Tests/Controllers/AttachmentsControllerTests.cs` — Anpassung/Ergänzung: Attachment-Download ohne Authentifizierung verweigert; Owner-Zugriff erlaubt; Fremdzugriff verweigert; gelöschtes/nicht vorhandenes Attachment; öffentliches Standardsymbol anonym erreichbar; Nichtverfügbarkeit des entfernten Token-Endpunkts bzw. Wirkungslosigkeit des Token-Parameters.
  - Ggf. Integrationstests für die exakten Antwortcodes (401/403 vs. bewusstes 404).

## Implementierungsansatz

- Keine neuen Erweiterungspunkte, Events oder Interfaces nötig; es handelt sich um eine Bereinigung und Absicherung bestehender ASP.NET-Core-Autorisierungsmechanismen (`[Authorize]` mit `JwtBearerDefaults.AuthenticationScheme`, `[AllowAnonymous]`).
- `HelpController`: explizites `[AllowAnonymous]` auf Controller-Ebene als sichtbare, gewollte Entscheidung (derzeit implizit anonym, da kein `[Authorize]` und keine Fallback-Policy mit `RequireAuthenticatedUser`).
- `AttachmentsController`: Der Download-Endpunkt muss zwei Fälle trennen — Katalog-GUIDs (öffentlich) und benutzerbezogene Attachments (authentifiziert). Da beide über denselben Pfad `api/attachments/{id}/download` laufen, ist die bestehende Reihenfolge (Katalog-Auflösung vor Authentifizierungsprüfung) beizubehalten; der anonyme Token-Zweig wird ersatzlos gestrichen, sodass anonymer Zugriff auf Nicht-Katalog-GUIDs künftig mit dem festgelegten Verweigerungscode endet. Konkrete Ausprägung (z. B. `[AllowAnonymous]` am Endpunkt mit expliziter `_current.IsAuthenticated`-Prüfung — wie heute bereits implementiert — oder policy-basierte Lösung) ist im Umsetzungsschritt festzulegen; die bereits vorhandene `IsAuthenticated`-Prüfung deckt den Fall faktisch ab.
- Entfernen von `CreateDownloadTokenAsync` samt `IDataProtectionProvider`-Abhängigkeit, `AttachmentDownloadTokenDto` und den API-Client-Membern; danach Solution-weite Prüfung auf verbliebene Referenzen.
- Dokumentation der drei Entscheidungen und der exakten Verweigerungsantworten in `Docs/development.md`; Kontext/Evidenz in `Docs/maintenance/architecture-security-review-2026-12.md` (Befund B-6, Empfehlung S-6 aus Review #635/PR #648).

## Konfiguration

Nicht erforderlich — die Entscheidungen sind fest verdrahtete Sicherheitsentscheidungen; keine Anwendungs- oder Benutzereinstellung. (Annahme: Es ist keine Konfigurierbarkeit gefordert, da das Issue keine solche nennt.)

## Offene Fragen

- **Exakte Verweigerungsantworten:** Das Issue verlangt, die Antwortcodes explizit festzulegen (bewusstes 404 zur Vermeidung von Informationslecks vs. 401/403-Challenge durch die Authentifizierung), trifft diese Wahl aber nicht final. Vor der Implementierung festlegen: Welcher Code gilt für (a) anonymer Zugriff auf benutzerbezogene Attachments, (b) authentifizierter Fremdzugriff, (c) gelöschtes/nicht vorhandenes Attachment?
- **Technische Form des öffentlichen Symbolpfads:** Soll der Download-Endpunkt weiterhin `[AllowAnonymous]` tragen (mit interner `IsAuthenticated`-Prüfung für Benutzer-Attachments) oder gibt es eine bevorzugte Trennung (z. B. eigener Endpunkt für Katalog-Assets)? Beide Varianten erfüllen die Entscheidung; die erste ist minimalinvasiv.
- **Externe/historische Nutzer des Token-Endpoints:** Im Repository existiert kein interner Aufrufer von `Attachments_CreateDownloadTokenAsync`; sofern externe Integrationen den Endpunkt nutzen, wäre deren Umstellung zu kommunizieren. (Aufwand-Einordnung im Issue: S–M.)
