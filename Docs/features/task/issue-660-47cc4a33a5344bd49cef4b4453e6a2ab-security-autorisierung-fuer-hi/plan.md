# Umsetzungsplan: Autorisierung für Hilfe- und Attachment-Endpunkte (Issue #660)

## Übersicht

Die Autorisierung der Hilfe- und Attachment-Endpunkte wird explizit festgelegt, bereinigt und dokumentiert. `api/help` bleibt bewusst anonym abrufbar, der anonyme tokenbasierte Attachment-Download wird vollständig entfernt, und die öffentlichen `StandardSymbolCatalog`-Assets bleiben über den bestehenden Download-Pfad anonym erreichbar. Benutzerbezogene Attachments werden künftig nur noch authentifiziert und Owner-gefiltert ausgeliefert; die exakten Verweigerungscodes werden einheitlich dokumentiert und durch Unit-, Integrations- und E2E-Tests abgesichert.

## Scope-Klärung

Verbindliche fachliche Abgrenzung vor der Umsetzung — übernommen bzw. konkretisiert aus dem Abschnitt `Fachlicher Scope` der `requirement.md`:

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Ein HTTP-Zugriff auf einen der drei getrennten Bereiche: statische Hilfeinhalte unter `api/help`, benutzerbezogene Attachments unter `api/attachments` sowie öffentliche `StandardSymbolCatalog`-Assets, die weiterhin über `GET api/attachments/{id}/download` aufgelöst werden. |
| Auslösende Ereignisse | Anonyme oder per JWT-Bearer/Auth-Cookie authentifizierte HTTP-Requests von Browsern und API-Clients. Es gibt keinen Zeit-, Hintergrund- oder Systemtrigger. |
| Erwartete Wirkung | Hilfeinhalte liefern anonym und authentifiziert bei vorhandenem Inhalt `200`; Katalog-GUIDs liefern anonym und authentifiziert bei vorhandener Datei `200`; benutzerbezogene Attachments liefern nur für den authentifizierten Owner `200`. Anonyme Zugriffe auf Nicht-Katalog-Attachments werden mit `401` abgelehnt; authentifizierte Fremdzugriffe sowie fehlende/gelöschte Attachments werden mit `404` beantwortet. |
| Umgang mit fehlenden Objekten | Ein fehlender oder gelöschter Attachment-Datensatz wird nicht erzeugt und führt bei authentifiziertem Zugriff zu `404`; ein anonymer Zugriff auf eine Nicht-Katalog-GUID endet unabhängig von der Existenz in `401`. Eine fehlende Symbol-Datei unter `wwwroot` führt zu `404`. Fehlende Hilfedateien oder manipulierte Hilfeinhalte bleiben unverändert `404` bzw. werden nach den bestehenden Hilfe-Regeln behandelt. Ein nicht authentifizierter Benutzerkontext erzeugt keine Sitzung und keine Ersatzidentität. Bereits ausgestellte Download-Tokens werden nicht migriert oder erneuert, sondern verlieren mit der Auslieferung ihre Wirkung. |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Kein Widerrufskonzept und keine Einmal-Token für anonyme Attachment-Downloads. | Der anonyme Token-Pfad entfällt vollständig; damit ist ein Widerrufskonzept obsolet. | bestätigt (2026-12-12, durch die fachlichen Entscheidungen im Issue #660) |
| 2 | Keine Invalidierung bereits ausgestellter Download-Tokens bei Passwortänderung, Security-Stamp-Wechsel, Benutzerdeaktivierung oder -löschung und kein Übergangskonzept für Alt-Tokens. | Bereits ausgestellte Tokens verlieren mit der Auslieferung pauschal ihre Wirkung, weil der Token-Zweig entfernt wird. | bestätigt (2026-12-12, durch die fachlichen Entscheidungen im Issue #660) |
| 3 | Keine Erweiterung oder Neukonzeption der früheren Token-Eigenschaften wie Lebensdauer, Standardwert oder Payload. | Die Token-Erzeugung wird ersatzlos entfernt. | bestätigt (2026-12-12, durch die fachlichen Entscheidungen im Issue #660) |
| 4 | Keine Änderung am Inhalt, Sanitizing oder an der Integritätsprüfung der Hilfeinhalte sowie keine funktionale Änderung an Upload, Liste, Update, Delete und Kategorien der Attachments. | Die Anforderung betrifft ausschließlich Autorisierung und Zugriffswege. | bestätigt (2026-12-12, durch die fachlichen Entscheidungen im Issue #660) |
| 5 | Kein funktionaler Ausbau des `StandardSymbolCatalog`. | Der Katalog bleibt nur als dokumentierter öffentlicher Sonderfall bestehen. | bestätigt (2026-12-12, durch die fachlichen Entscheidungen im Issue #660) |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| `GET api/attachments/{id}/download` | Der Endpunkt behält `[AllowAnonymous]` und prüft benutzerbezogene Downloads intern über `ICurrentUserService.IsAuthenticated`. Die Reihenfolge bleibt: erst `StandardSymbolCatalog.TryGetEntry`, dann Authentifizierungs-/Owner-Prüfung. | Minimalinvasive Lösung: Alle neun bestehenden Razor-/ViewModel-Renderpfade nutzen denselben relativen URL für Katalog- und Benutzer-Attachments. Ein separater Symbol-Endpunkt würde diese Renderpfade ohne fachlichen Mehrwert umbauen. Die öffentliche Ausnahme bleibt auf feste Katalog-GUIDs begrenzt. |
| Verweigerungscodes | Anonymer Zugriff auf Nicht-Katalog-GUIDs: `401 Unauthorized`; authentifizierter Fremdzugriff, fehlendes und gelöschtes Attachment: `404 NotFound`; fehlende Katalog-Datei: `404 NotFound`; entfernter Token-Endpunkt: `404 NotFound` durch fehlende Route. | `401` signalisiert anonymen Clients eindeutig die fehlende Authentifizierung, ohne zwischen existierenden und nicht existierenden Attachments zu unterscheiden. Nach erfolgreicher Authentifizierung verhindert ein einheitliches `404` ein Benutzer- oder Objekt-Oracle für Fremdzugriffe. |
| Entferntes Token-Query-Argument | Der Parameter `token` wird vollständig aus der Signatur von `DownloadAsync` entfernt. | Ein technisch weiterhin akzeptierter, aber wirkungsloser Parameter würde eine nicht mehr existierende API-Fähigkeit suggerieren. Zusätzliche Query-Werte alter Clients werden von ASP.NET Core ohnehin ignoriert und erhalten keine Sonderbehandlung. |
| Sicherheitsdokumentation | Die Entscheidungen werden vollständig in `Docs/development.md` dokumentiert. `Docs/maintenance/architecture-security-review-2026-12.md` wird nicht aus dem ungemergten Issue-635-Branch kopiert; die relevanten Befunde B-6/S-6 werden stattdessen als Kontext in `Docs/development.md` zusammengefasst. | Der Review-Bericht ist im aktuellen Branch nicht vorhanden und gehört zum noch offenen Review-Branch. Die verbindliche Betriebs-/Entwicklerdokumentation soll nicht von einem ungemergten Dokument abhängen. |

## Programmabläufe

### Anonymer oder authentifizierter Hilfezugriff

1. Ein Client ruft `GET api/help/{language}/{featureId}.html`, `GET api/help/markdown/{language}/{**helpPath}` oder `GET api/help/search-index/{language}.json` auf.
2. Der `HelpController` ist durch `[AllowAnonymous]` ausdrücklich als öffentlich gekennzeichnet; es findet keine Authentifizierungspflicht statt.
3. Die bestehende Pfadnormalisierung, Manifest-/Integritätsprüfung und Sanitizing-Logik wird unverändert ausgeführt.
4. Bei vorhandenem, vertrauenswürdigem Inhalt antwortet der Endpunkt mit `200`; bei fehlenden oder manipulierten Inhalten bleibt die bestehende `404`/`400`/`500`-Behandlung unverändert.

Beteiligte Klassen/Komponenten: `HelpController`, `IHelpContentRenderer`, `IHelpAssetIntegrityValidator`, `HelpDocumentPathResolver`, `HelpContentCatalog`

### Download eines öffentlichen Standardsymbols

1. Ein anonymer oder authentifizierter Client ruft `GET api/attachments/{id}/download` mit einer festen Katalog-GUID auf.
2. `AttachmentsController.DownloadAsync` ruft zuerst `StandardSymbolCatalog.TryGetEntry` auf.
3. Bei einem Katalog-Treffer wird der konfigurierte relative `AssetPath` unter `wwwroot` aufgelöst.
4. Existiert die Datei, wird sie mit dem bestehenden Content-Type-Mapping per `PhysicalFile` mit `200` zurückgegeben; fehlt sie, endet der Request mit `404`.
5. Es wird weder `IAttachmentService` noch `ICurrentUserService.UserId` für diesen öffentlichen Katalogpfad benötigt.

Beteiligte Klassen/Komponenten: `AttachmentsController`, `StandardSymbolCatalog`, `StandardSymbolEntry`, `IWebHostEnvironment`

### Download eines benutzerbezogenen Attachments durch den Owner

1. Ein authentifizierter Client ruft `GET api/attachments/{id}/download` mit einer Nicht-Katalog-GUID auf.
2. `AttachmentsController.DownloadAsync` erkennt über `ICurrentUserService.IsAuthenticated` den authentifizierten Kontext.
3. Der Controller ruft `IAttachmentService.DownloadAsync` mit `ICurrentUserService.UserId` und der Attachment-ID auf.
4. `AttachmentService` filtert weiterhin strikt auf `OwnerUserId`; Referenz-Attachments werden wie bisher auf das Master-Attachment desselben Owners aufgelöst.
5. Bei einem Treffer erzeugt die private Hilfsmethode `DownloadFile` das bestehende `FileResult` inklusive Content-Type-/nosniff-Verhalten und antwortet mit `200`.

Beteiligte Klassen/Komponenten: `AttachmentsController`, `ICurrentUserService`, `IAttachmentService`, `AttachmentService`

### Verweigerter oder veralteter Attachment-Zugriff

1. Ein anonymer Client ruft `GET api/attachments/{id}/download` mit einer Nicht-Katalog-GUID auf — mit oder ohne den früheren `token`-Query-Parameter.
2. Nach dem negativen Katalog-Short-Circuit ist `ICurrentUserService.IsAuthenticated` falsch; der Controller antwortet sofort mit `401 Unauthorized`, ohne `IAttachmentService` aufzurufen.
3. Ein authentifizierter Client ruft eine Nicht-Katalog-GUID auf. Liefert `IAttachmentService.DownloadAsync` wegen Fremdbesitz, Löschung oder Nichtexistenz `null`, antwortet der Controller einheitlich mit `404 NotFound`.
4. Ein Client ruft `POST api/attachments/{id}/download-token` auf. Da `CreateDownloadTokenAsync` und die Route entfernt sind, existiert kein Endpunkt; ASP.NET Core beantwortet den Request mit `404 NotFound`.
5. Ein anonymer Token aus Altbeständen wird nicht validiert und besitzt keine Sonderwirkung mehr.

Beteiligte Klassen/Komponenten: `AttachmentsController`, `ICurrentUserService`, `IAttachmentService`, ASP.NET-Core-Routing

## Neue Klassen

Keine.

## Änderungen an bestehenden Klassen

### `HelpController` (Controller)

- **Neue Eigenschaften:** Keine.
- **Neue Methoden:** Keine.
- **Geänderte Methoden:** Keine Methodenlogik; auf Klassenebene wird `[AllowAnonymous]` ergänzt. Die XML-Klassendokumentation wird um den Hinweis erweitert, dass die öffentliche Abrufbarkeit eine bewusste Sicherheitsentscheidung für statische, integritätsgeprüfte und sanitisierte Hilfeinhalte ist.
- **Neue Events:** Keine.
- **Neue Event-Handler:** Keine.

### `AttachmentsController` (Controller)

- **Neue Eigenschaften:** Keine.
- **Neue Methoden:** Keine.
- **Geänderte Methoden:**
  - `DownloadAsync` — Der Parameter `token` entfällt. Die Methode behält `[AllowAnonymous]` für den Katalogpfad, entfernt den anonymen Token-Validierungszweig und antwortet für anonyme Nicht-Katalog-GUIDs mit `401 Unauthorized`. Die Katalog-Auflösung vor der Authentifizierungsprüfung und die Owner-gefilterte Auslieferung über `_service.DownloadAsync(_current.UserId, id, ct)` bleiben erhalten. XML-Dokumentation und `ProducesResponseType`-Angaben werden auf `200`/`401`/`404` aktualisiert.
  - `CreateDownloadTokenAsync` — wird vollständig entfernt.
- **Entfernte Member:** `_protector`, `ProtectorPurpose`, Konstruktorparameter `IDataProtectionProvider dp`, die Protector-Erzeugung sowie nicht mehr benötigte `using`-Anweisungen.
- **Geänderte Klassendokumentation:** Der Hinweis „download (with optional short-lived token)“ wird entfernt und durch eine Beschreibung des öffentlichen Katalog-Sonderfalls sowie des authentifizierten Owner-Downloads ersetzt.
- **Neue Events:** Keine.
- **Neue Event-Handler:** Keine.

### `IApiClient` (Interface)

- **Neue Eigenschaften:** Keine.
- **Neue Methoden:** Keine.
- **Geänderte Methoden:** `Attachments_CreateDownloadTokenAsync` wird samt XML-Dokumentation entfernt.
- **Neue Events:** Keine.
- **Neue Event-Handler:** Keine.

### `ApiClient` in `ApiClient.Attachments.cs` (partielle Client-Klasse)

- **Neue Eigenschaften:** Keine.
- **Neue Methoden:** Keine.
- **Geänderte Methoden:** Die Implementierung `Attachments_CreateDownloadTokenAsync` wird entfernt. Alle übrigen Attachment-Clientmethoden bleiben unverändert.
- **Neue Events:** Keine.
- **Neue Event-Handler:** Keine.

### `AttachmentDownloadTokenDto` (DTO)

- **Geänderte Methoden:** Keine — die Datei `FinanceManager.Shared/Dtos/Attachments/AttachmentDownloadTokenDto.cs` wird vollständig gelöscht.

### `Docs/development.md` (Dokumentation)

- Der Abschnitt „Standardsymbole (globaler Datenpool)“ wird um die Autorisierungsabgrenzung ergänzt: feste Katalog-GUIDs sind der einzige anonyme Sonderfall des Download-Endpunkts; benutzerbezogene Attachments erfordern Authentifizierung und Ownership.
- Ein neuer oder erweiterter Abschnitt dokumentiert die drei Sicherheitsentscheidungen (`api/help` öffentlich, kein anonymer Token-Download, Katalog-GUIDs öffentlich), die exakten Antwortcodes, die Begründung und die akzeptierten Restrisiken.
- Der Entfernungsumstand des Endpunkts `POST api/attachments/{id}/download-token` und die Wirkungslosigkeit alter Tokens werden festgehalten; keine Konfigurations- oder Übergangsoption.

## Datenbankmigrationen

Keine.

## Validierungsregeln

Keine.

Die bestehenden Routen- und Eingabeprüfungen bleiben unverändert. Es werden keine neuen Eingaben eingeführt; der entfallene `validSeconds`-Wert und der entfallene `token`-Query-Parameter werden nicht mehr verarbeitet und benötigen daher auch keine Ersatzvalidierung.

## Konfigurationsänderungen

Keine.

Die Entscheidungen sind fest verdrahtete Sicherheitsentscheidungen. Insbesondere werden weder die Aufhebung der Token-Entfernung noch die Anonymität der Hilfe über `appsettings` oder Benutzereinstellungen konfigurierbar.

## Seiteneffekte und Risiken

- **Externe API-Integrationen:** Externe Nutzer von `POST api/attachments/{id}/download-token` oder anonymen Download-Links mit `token` verlieren diese Funktion. Das ist eine bewusste Breaking Change und sollte im PR-/Release-Kommentar kommuniziert werden; intern existiert kein Aufrufer.
- **Browser-Renderpfade:** Die bestehenden `<img>`- und `<a>`-Renderpfade bleiben unverändert. Authentifizierte Browser-Sessions funktionieren weiterhin über das Auth-Cookie, das der JWT-Handler als Token-Quelle akzeptiert.
- **CSRF-Kopplung:** Da `DownloadAsync` weiterhin `[AllowAnonymous]` trägt und `GET` eine safe method ist, ändert sich am CSRF-Verhalten nichts.
- **Data Protection:** `AddDataProtection` bleibt wegen `DataProtectionAlphaVantageSecretProtector` und `McpDownloadTicketService` erforderlich; nur der attachment-spezifische Protector entfällt.
- **Request-Logging:** Die generische Redaction eines Query-Parameters `token` bleibt sinnvoll, auch wenn das Attachment-Beispiel obsolet wird. Der Test bzw. Kommentar wird entkoppelt, damit keine nicht mehr existierende API-Fähigkeit dokumentiert wird.
- **Review-Dokumentation:** `Docs/maintenance/architecture-security-review-2026-12.md` ist im Branch nicht vorhanden. Die Inhalte von Befund B-6 und Empfehlung S-6 müssen daher in `Docs/development.md` nachgezogen werden; ein Abhängigkeitskonflikt mit dem offenen Issue-635-Branch ist zu vermeiden.
- **Sicherheitsrisiko öffentlicher Hilfe:** Hilfeinhalte werden bewusst öffentlich exposiert. Das Restrisiko bleibt gering, weil nur statische Inhalte ausgeliefert werden und Integritäts-/Sanitizing-Prüfungen bestehen; es wird dokumentiert.
- **Sicherheitsrisiko öffentlicher Symbole:** Die sechs festen Katalog-GUIDs sind öffentlich bekannt. Dies ist akzeptiert, weil ausschließlich statische, nicht benutzerbezogene `wwwroot`-Assets ausgeliefert werden und keine Pfadfreigabe außerhalb des Katalogs erfolgt.
- **Kein Einfluss auf Backup/Enum-Regeln:** Es werden keine persistierten Felder, Entitäten oder Enum-Mitglieder geändert; `BackupService`, `SetupImportService` und `EnumCoverageTests` bleiben unberührt.

### Querschnittsliste

| Fundstelle | Entscheidung | Begründung |
|------------|-------------|------------|
| `FinanceManager.Web/Controllers/AttachmentsController.cs:278` | Migriert | `[AllowAnonymous]` bleibt am Download-Endpunkt, wird aber als bewusste Katalog-Ausnahme dokumentiert; der anonyme Token-Zweig entfällt und anonyme Nicht-Katalog-Zugriffe enden in `401`. |
| `FinanceManager.Web/Controllers/WellKnownController.cs:28` | Bewusst unverändert | RFC-8615-Redirect für Passwort-Manager muss öffentlich bleiben und ist nicht Teil der Attachment-/Hilfe-Entscheidung. |
| `FinanceManager.Web/Controllers/SecurityTxtController.cs:30, 38, 46` | Bewusst unverändert | RFC-9116-Sicherheitskontakte sind üblicherweise öffentlich und wurden im Security-Review als fachlich korrekt bewertet. |
| `FinanceManager.Web/Controllers/HealthController.cs:10` | Bewusst unverändert | Health-Checks müssen für Monitoring ohne Benutzerkontext erreichbar bleiben. |
| `FinanceManager.Web/Controllers/UsersController.cs:70` | Bewusst unverändert | Die anonyme `exists`-Probe wird für Erstregistrierung/Setup benötigt und ist bereits durch einen Attribut-Test abgesichert. |
| `FinanceManager.Web/Controllers/HelpController.cs:14` | Migriert | Die bisher implizite Anonymität wird durch `[AllowAnonymous]`, XML-Dokumentation und Tests explizit und nachprüfbar. |
| `FinanceManager.Web/Controllers/AuthController.cs:18` | Bewusst unverändert | Login und Registrierung müssen anonym erreichbar bleiben; eine Authentifizierungspflicht würde den Anmeldeprozess unmöglich machen. |
| `FinanceManager.Web/Controllers/Controllers.cs` | Bewusst unverändert | Hilfs-/Partial-Datei ohne eigenes Autorisierungsmuster und ohne Bezug zur Anforderung. |
| `FinanceManager.Web/Controllers/ReturnAnalysisRequests.cs` | Bewusst unverändert | Hilfs-/Partial-Datei ohne eigenes Autorisierungsmuster und ohne Bezug zur Anforderung. |
| `FinanceManager.Web/ProgramExtensions.cs:433-441` | Bewusst unverändert | Es wird keine Fallback-Policy eingeführt, weil die Anforderung nur die genannten Endpunkte betrifft und die projektweite implizite Anonymität sonst eine große Verhaltensänderung auslösen würde. |
| `FinanceManager.Web/ProgramExtensions.cs:824-833` | Bewusst unverändert | Die explizite Autorisierung des Antiforgery-Endpunkts ist unabhängig vom Download-/Hilfe-Zugriff. |
| `FinanceManager.Web/Controllers/AttachmentsController.cs:248-267` | Migriert | `CreateDownloadTokenAsync` samt Route wird vollständig entfernt. |
| `FinanceManager.Web/Controllers/AttachmentsController.cs:311-331` | Migriert | Der anonyme Token-Validierungszweig wird vollständig entfernt; Tokens haben keine Wirkung mehr. |
| `FinanceManager.Web/Controllers/AttachmentsController.cs:40, 46, 68, 78` | Migriert | `_protector`, `ProtectorPurpose`, `IDataProtectionProvider`-Parameter und Protector-Erzeugung werden als ungenutzte Infrastruktur entfernt. |
| `FinanceManager.Web/Services/IAlphaVantageSecretProtector.cs:51-67` | Bewusst unverändert | Eigenständiger Secret-Schutz mit eigenem Purpose; kein Bezug zu Attachment-Download-Tokens. |
| `FinanceManager.Web/Mcp/McpDownloadTicketService.cs:32-36` | Bewusst unverändert | MCP-Download-Tickets sind ein separater, authentifizierter und fachlich eigenständiger Mechanismus und nicht Teil der Anforderung. |
| `FinanceManager.Web/ProgramExtensions.cs:156-157` | Bewusst unverändert | Die allgemeine DataProtection-Registrierung wird weiterhin von anderen Features benötigt. |
| `FinanceManager.Shared/IApiClient.cs:436` | Migriert | Interface-Methode `Attachments_CreateDownloadTokenAsync` wird entfernt. |
| `FinanceManager.Shared/ApiClient.Attachments.cs:187-193` | Migriert | Client-Implementierung des entfernten Token-Endpunkts wird gelöscht. |
| `FinanceManager.Shared/Dtos/Attachments/AttachmentDownloadTokenDto.cs:8` | Migriert | DTO wird vollständig gelöscht, weil kein Token-Vertrag mehr existiert. |
| Repoweite Aufrufersuche `Attachments_CreateDownloadTokenAsync` | Bewusst unverändert | Es existiert kein interner Aufrufer; nach Entfernung der Contract-Member erfolgt eine erneute Referenzprüfung, aber keine UI-Migration. |
| `FinanceManager.Web/Components/Shared/SymbolPreviewPanel.razor:6` | Bewusst unverändert | Der gemeinsame Download-Pfad bleibt der vorgesehene Renderweg für Katalog- und Benutzer-Symbole; authentifizierte Browser nutzen das Auth-Cookie. |
| `FinanceManager.Web/Components/Shared/StandardSymbolPickerPanel.razor:13` | Bewusst unverändert | Katalog-Auswahl soll weiterhin denselben öffentlichen Download-Pfad rendern. |
| `FinanceManager.Web/Components/Shared/CardInfoBoxes.razor:59` | Bewusst unverändert | Info-Boxen profitieren vom unveränderten gemeinsamen Renderpfad; keine UI-Änderung gefordert. |
| `FinanceManager.Web/Components/Shared/AttachmentsPanel.razor:113` | Bewusst unverändert | Download-Links werden nur in authentifizierten Detail-/Overlay-Kontexten angezeigt und funktionieren weiterhin über das Auth-Cookie. |
| `FinanceManager.Web/Components/Pages/ReportDashboard.razor:379, 430, 472` | Bewusst unverändert | Berichtssymbole nutzen denselben relativen Download-Pfad; kein UI-Umbau nötig. |
| `FinanceManager.Web/Components/Pages/GenericListPage.razor:88, 169, 216, 265` | Bewusst unverändert | Symbolzellen bleiben unverändert; Auth erfolgt browserseitig über das Cookie. |
| `FinanceManager.Web/Components/Pages/GenericCardPage.razor:187, 366` | Bewusst unverändert | Karten-Symbole bleiben unverändert; Auth erfolgt browserseitig über das Cookie. |
| `FinanceManager.Web/Components/Pages/BudgetReportPostingOriginCell.razor:8` | Bewusst unverändert | Symbolzelle nutzt weiterhin den gemeinsamen Pfad; keine fachliche Änderung. |
| `FinanceManager.Web/ViewModels/Common/CardInfoBox.cs:121` | Bewusst unverändert | XML-Verweis auf den gemeinsamen Download-Pfad bleibt korrekt; nur die Autorisierungsregeln werden dokumentiert. |
| `FinanceManager.Web/Infrastructure/CookieCsrfProtectionMiddleware.cs:60-74` | Bewusst unverändert | Da der Download ein `GET` ist und `[AllowAnonymous]` für die Katalog-Ausnahme bestehen bleibt, ergibt sich keine geänderte CSRF-Anforderung. |
| `FinanceManager.Web/ProgramExtensions.cs:312-377` | Bewusst unverändert | Die JWT-/Cookie-Authentifizierung inklusive Security-Stamp-, Aktiv- und Rollenprüfung bleibt die Grundlage und wird nicht verändert. |
| `FinanceManager.Web/Services/Help/HelpSecurityPolicy.cs` | Bewusst unverändert | CSP- und Pfadbehandlung der Hilfe sind bereits vorhanden und unabhängig von der expliziten Autorisierungsentscheidung. |
| `FinanceManager.Web/wwwroot/help/js/help-search.js:73` | Bewusst unverändert | Der relative Fetch des Suchindex muss weiter anonym funktionieren; das ist durch die bewusst öffentliche Hilfe abgedeckt. |
| `FinanceManager.Web/Controllers/HelpController.cs:48` | Migriert | Der Endpunkt bleibt anonym, wird aber über das neue Controller-Attribut explizit autorisiert und getestet. |
| `FinanceManager.Web/Controllers/HelpController.cs:91` | Migriert | Der Endpunkt bleibt anonym, wird aber über das neue Controller-Attribut explizit autorisiert und getestet. |
| `FinanceManager.Web/Controllers/HelpController.cs:156` | Migriert | Der Endpunkt bleibt anonym, wird aber über das neue Controller-Attribut explizit autorisiert und getestet. |

## Umsetzungsreihenfolge

1. **Token-Vertrag im Shared-Client entfernen**
   - Voraussetzungen: Keine.
   - Beschreibung: `Attachments_CreateDownloadTokenAsync` aus `IApiClient` und `ApiClient.Attachments.cs` entfernen und `AttachmentDownloadTokenDto.cs` löschen. Repoweite Suche nach `Attachments_CreateDownloadTokenAsync`, `AttachmentDownloadTokenDto` und `download-token` vorbereiten, aber noch keine Controller-Referenzen erwarten.

2. **`AttachmentsController` von Token-Infrastruktur befreien**
   - Voraussetzungen: Schritt 1, damit keine Shared-Referenzen mehr existieren.
   - Beschreibung: `CreateDownloadTokenAsync`, den Token-Zweig in `DownloadAsync`, den `token`-Parameter, `_protector`, `ProtectorPurpose`, `IDataProtectionProvider` aus dem Konstruktor und obsolet gewordene `using`-Anweisungen entfernen. XML-Dokumentation und Response-Metadaten aktualisieren.

3. **Download-Zugriffsregeln umsetzen**
   - Voraussetzungen: Schritt 2; vorhandene `ICurrentUserService`-Abhängigkeit und bestehender `StandardSymbolCatalog` sind bereits im Controller.
   - Beschreibung: In `DownloadAsync` die Reihenfolge Katalogauflösung → authentifizierter Owner-Download → anonyme `401`-Antwort implementieren. `[AllowAnonymous]` am Endpunkt bewusst beibehalten und im Kommentar/XML als Katalog-Ausnahme beschreiben.

4. **`HelpController` explizit anonym machen**
   - Voraussetzungen: Keine.
   - Beschreibung: `[AllowAnonymous]` auf Klassenebene ergänzen und die Klassendokumentation um die bewusste öffentliche Bereitstellung statischer, integritätsgeprüfter und sanitisierten Hilfeinhalte erweitern.

5. **Unit-Testinfrastruktur und Controller-Tests anpassen**
   - Voraussetzungen: Schritte 2–4; vorhandene Testmuster `UsersControllerTests_Authorization` und `WellKnownControllerTests`; vorhandene `AttachmentsControllerTests` und `HelpControllerSecurityTests`.
   - Beschreibung: `AttachmentsControllerTests.Create()` an den neuen Konstruktor anpassen, `TestCurrentUser.IsAuthenticated` steuerbar machen, neue Attribut- und Verweigerungstests ergänzen sowie `HelpControllerSecurityTests` um den `[AllowAnonymous]`-Nachweis erweitern.

6. **Integrationstests für die exakten HTTP-Antworten ergänzen**
   - Voraussetzungen: Schritte 2–5; vorhandene `TestWebApplicationFactory`, `TestJwtTokens` und Integrationstest-Muster für Bearer-Auth und anonyme Clients.
   - Beschreibung: Eine neue Testklasse für Attachment-Download-Autorisierung anlegen bzw. `ApiClientAttachmentsStandardSymbolTests` anpassen. Darin Owner-, Fremd-, anonyme, unbekannte, Token-Query- und entfernter Token-Endpunkt-Fälle mit exakten Statuscodes prüfen. Hilfe-Integrationstests für anonyme und authentifizierte `api/help`-Aufrufe ergänzen.

7. **E2E-Regression für den sichtbaren Attachment-Download ergänzen**
   - Voraussetzungen: Schritte 2–6; vorhandene E2E-Hilfsmuster aus `ConfirmationDialogE2ETests` (Login, Kontakt-Seeding, Multipart-Upload, Attachments-Overlay) und `StatementDraftExportE2ETests` (`RunAndWaitForDownloadAsync`).
   - Beschreibung: Einen Playwright-Test für den authentifizierten Owner-Download aus dem Attachments-Overlay ergänzen, inklusive BoundingBox-Prüfung des Overlay-Inhalts und inhaltlicher Prüfung der heruntergeladenen Datei.

8. **Dokumentation aktualisieren**
   - Voraussetzungen: Schritte 2–4, damit das dokumentierte Verhalten dem implementierten Verhalten entspricht.
   - Beschreibung: `Docs/development.md` um die drei Sicherheitsentscheidungen, exakten Antwortcodes, Begründungen, Restrisiken und die Entfernung des Token-Endpunkts erweitern. Veraltete Token-Hinweise in Kommentaren/Testbeschreibungen bereinigen.

9. **Referenzsweep und vollständige Verifikation**
   - Voraussetzungen: Schritte 1–8.
   - Beschreibung: Solution-weit nach `AttachmentDownloadTokenDto`, `Attachments_CreateDownloadTokenAsync`, `CreateDownloadTokenAsync`, `ProtectorPurpose`, `download-token` und tokenbezogenen Kommentaren suchen. Build sowie Unit-, Integrations- und relevante E2E-Tests ausführen.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `Class_AllowAnonymousAttribute_IsPresent` | `HelpControllerSecurityTests` | Reflection-Nachweis, dass `HelpController` ausdrücklich `[AllowAnonymous]` trägt. |
| `DownloadAsync_AllowAnonymousAttribute_RemainsForCatalogAssets` | `AttachmentsControllerTests` | Reflection-Nachweis, dass der Download-Endpunkt bewusst `[AllowAnonymous]` für die Katalog-Ausnahme behält. |
| `DownloadAsync_ShouldReturn_Unauthorized_WhenAnonymous` | `AttachmentsControllerTests` | Direkter Controller-Test: nicht authentifizierter Benutzer, Nicht-Katalog-GUID → `UnauthorizedResult`; `IAttachmentService` wird nicht aufgerufen. |
| `DownloadAsync_ShouldIgnore_LegacyTokenQuery_WhenAnonymous` | `AttachmentsControllerTests` | Ein im `HttpContext.QueryString` vorhandener Alt-`token` verändert die anonyme `401`-Antwort nicht. |
| `DownloadAsync_ShouldServe_CatalogSymbol_WhenAnonymous` | `AttachmentsControllerTests` | Katalog-Short-Circuit funktioniert auch mit `IsAuthenticated = false` und ohne Attachment-Service-Aufruf. |
| `DownloadAsync_ShouldReturn_NotFound_WhenCatalogAssetMissingAndAnonymous` | `AttachmentsControllerTests` | Fehlende Katalog-Datei liefert anonym weiterhin `404`. |
| `CreateTestUserAsync` / `CreateBearerClientAsync` | `AttachmentDownloadAuthorizationIntegrationTests` | Hilfsmethoden zum Anlegen weiterer Benutzer über `UserManager<User>` und zur Erzeugung authentifizierter HTTP-Clients mit `TestJwtTokens`. |
| `UploadUrlAttachmentAsync` | `AttachmentDownloadAuthorizationIntegrationTests` | Hilfsmethode, die über den bestehenden Upload-Endpunkt oder Servicepfad ein minimales URL-Attachment für einen Owner erzeugt und dessen ID zurückgibt. |
| `Download_UserAttachment_Anonymous_Returns401` | `AttachmentDownloadAuthorizationIntegrationTests` | Exakter HTTP-Nachweis für anonyme Nicht-Katalog-Zugriffe auf ein existierendes Attachment. |
| `Download_UnknownId_Anonymous_Returns401` | `ApiClientAttachmentsStandardSymbolTests` oder `AttachmentDownloadAuthorizationIntegrationTests` | Angepasster bestehender Test: unbekannte Nicht-Katalog-GUID anonym → `401`. |
| `Download_UserAttachment_Owner_ReturnsFile` | `AttachmentDownloadAuthorizationIntegrationTests` | Authentifizierter Owner erhält `200` und den erwarteten Inhalt/Content-Type. |
| `Download_UserAttachment_AuthenticatedForeignUser_Returns404` | `AttachmentDownloadAuthorizationIntegrationTests` | Authentifizierter Fremdzugriff wird einheitlich mit `404` beantwortet. |
| `Download_MissingAttachment_Authenticated_Returns404` | `AttachmentDownloadAuthorizationIntegrationTests` | Fehlende/gelöschte Attachment-ID wird authentifiziert mit `404` beantwortet. |
| `Download_UserAttachment_AnonymousWithLegacyToken_Returns401` | `AttachmentDownloadAuthorizationIntegrationTests` | Ein beliebiger `token`-Query-Wert hat keine Wirkung mehr. |
| `CreateDownloadToken_Endpoint_Returns404` | `AttachmentDownloadAuthorizationIntegrationTests` | `POST /api/attachments/{id}/download-token` existiert nicht mehr; Nachweis für anonyme und authentifizierte Aufrufe als `404`. |
| `HelpApi_Anonymous_ReturnsSuccess` | `HelpSecurityMiddlewareTests` oder neue `HelpEndpointAuthorizationIntegrationTests` | Repräsentative anonyme Aufrufe der drei `api/help`-Endpunktarten liefern `200` bei vorhandenem Inhalt. |
| `HelpApi_Authenticated_ReturnsSuccess` | `HelpSecurityMiddlewareTests` oder neue `HelpEndpointAuthorizationIntegrationTests` | Dieselben Hilfe-Endpunkte bleiben auch mit gültigem Bearer/Cookie erreichbar. |
| `AuthenticatedOwner_DownloadsAttachment_FromAttachmentsPanel` | `AttachmentDownloadPlaywrightTests` | E2E-Happy-Path: Benutzer lädt/seeedet ein Attachment, öffnet das Attachments-Overlay, klickt den Download-Link und erhält die Datei mit erwartetem Inhalt. |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `AttachmentsControllerTests.Create()` | Der Konstruktor verliert `IDataProtectionProvider`; die Hilfsmethode darf keine DataProtection-Instanz mehr übergeben. |
| `AttachmentsControllerTests.TestCurrentUser` | `IsAuthenticated` muss steuerbar werden, um anonyme Pfade direkt am Controller zu testen. |
| `AttachmentsControllerTests.DownloadAsync_ShouldServe_CatalogSymbol_FromWebRoot` | Ergänzung/Parametrisierung für anonymen Katalogzugriff; bestehender authentifizierter Fall bleibt als Regression relevant. |
| `ApiClientAttachmentsStandardSymbolTests.Download_UnknownId_Anonymous_Returns404` | Erwartung ändert sich von `404` auf `401`; Testname und XML-Dokumentation werden angepasst oder der Test in die neue Autorisierungsklasse überführt. |
| `HelpSecurityMiddlewareTests` | Bestehende anonyme Hilfeaufrufe bleiben gültig; die Klasse wird um explizite Auth-Zugriffsnachweise erweitert oder eine neue benachbarte Testklasse übernimmt diese Fälle. |
| `RequestLoggingMiddlewareTests` | Das Beispiel `/api/attachments/id/download?token=…` dokumentiert einen entfernten fachlichen Token-Pfad; URL/Kommentar werden neutralisiert, ohne die generische Redaction zu ändern. |
| bUnit-Tests `StandardSymbolPickerPanelTests`, `CardInfoBoxesTests`, `CardPageTests` | Keine Codeänderung erwartet; sie bleiben als Regression für unveränderte Renderpfade relevant. |

### E2E-Tests (primärer Funktionsnachweis)

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | Authentifizierter Owner öffnet das Attachments-Overlay und lädt eine eigene Datei über den sichtbaren Link herunter. | `FinanceManager.Tests.E2E/Tests/Attachments/AttachmentDownloadPlaywrightTests.cs` / `AuthenticatedOwner_DownloadsAttachment_FromAttachmentsPanel` | Owner-Download bleibt im realen Browser mit Auth-Cookie funktionsfähig (`200`/Dateiinhalt). | Der Fehler kann nur im Zusammenspiel von Browser-Cookie, relativer URL, Blazor-UI und HTTP-Endpunkt entstehen; Unit-/Integrationstests decken den tatsächlichen Benutzerfluss nicht vollständig ab. |
| Pflicht | Der Inhalt des Attachments-Overlays bleibt vollständig innerhalb der Dialoggrenzen. | Derselbe Test | Overlay bleibt im realen Layout benutzbar; keine Überlauf-Regression beim Download-Link. | Dialog-/Overlay-Regressionen sind geometrisch nur im Browser verlässlich prüfbar; BoundingBox-Vergleich ist projektweiter Standard. |

Welche bestehenden E2E-Tests müssen angepasst werden?

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `AccountCardUxPlaywrightTests` | Keine Anpassung erwartet; die vorhandenen Katalog-Symbol-Assertions dienen als Regression und müssen weiterlaufen. |
| `SecurityCategoryCardSymbolPlaywrightTests` | Keine Anpassung erwartet; die vorhandenen Upload-Symbol-Assertions prüfen weiterhin authentifizierte `<img>`-Downloads. |

Zusätzliche anonyme Verweigerungsfälle werden nicht als E2E-Tests geplant, weil keine neue oder geänderte Benutzerinteraktion im anonymen UI entsteht: Der Token-Download-Link wird in der Anwendung nirgendwo erzeugt oder angeboten. Diese sicherheitsrelevanten HTTP-Verträge werden stattdessen unmittelbar als Integrationstests mit exakten Statuscodes geprüft.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: anonyme Hilfe | Browser/API-Client ruft `GET /api/help/markdown/de/konten-und-buchungen` ohne JWT auf | Hilfedatei und Manifest existieren; keine Sitzung vorhanden | Routing erreicht `HelpController`; `[AllowAnonymous]` lässt den Zugriff zu; Integritätsprüfung und Rendering laufen | `200` mit sanitisiertem Hilfe-HTML | Integrationstest `HelpApi_Anonymous_ReturnsSuccess` |
| 2 | Happy Path: Owner-Download im Browser | Authentifizierter Benutzer klickt im Attachments-Overlay auf den Download-Link | Benutzer ist angemeldet; Attachment gehört diesem Benutzer; keine zusätzlichen Token nötig | Browser fordert `api/attachments/{id}/download`; Auth-Cookie wird als JWT-Quelle akzeptiert; Controller ruft Owner-gefiltert `IAttachmentService.DownloadAsync`; Datei wird ausgeliefert | Browser-Download der Datei mit erwartetem Namen/Inhalt | E2E-Test `AuthenticatedOwner_DownloadsAttachment_FromAttachmentsPanel` |
| 3 | Anonymer Zugriff auf Benutzer-Attachment | API-Client ruft `GET /api/attachments/{id}/download` ohne JWT auf | Attachment existiert und gehört einem Benutzer; keine Sitzung vorhanden | Katalogprüfung ist negativ; `IsAuthenticated` ist falsch; keine Service-Abfrage erfolgt | `401 Unauthorized`; kein Dateiinhalt | Integrationstest `Download_UserAttachment_Anonymous_Returns401` |
| 4 | Authentifizierter Fremdzugriff | Benutzer B ruft die Download-URL eines Attachments von Benutzer A auf | Beide Benutzer existieren; Attachment gehört A; B ist authentifiziert | Controller ruft Service mit Bs `UserId`; Owner-Filter liefert `null` | `404 NotFound`; keine Unterscheidung zu nicht existierenden IDs | Integrationstest `Download_UserAttachment_AuthenticatedForeignUser_Returns404` |
| 5 | Fehlendes oder gelöschtes Attachment | Authentifizierter Owner ruft eine nicht vorhandene oder gelöschte Attachment-ID auf | Attachment-Datensatz fehlt; er wird nicht erzeugt | Service liefert `null` | `404 NotFound` | Integrationstest `Download_MissingAttachment_Authenticated_Returns404` |
| 6 | Öffentliches Standardsymbol | Anonymer Browser/API-Client ruft eine feste Katalog-GUID auf | Symbol-Datei existiert unter `wwwroot/icons/symbols/`; keine Sitzung vorhanden | `StandardSymbolCatalog.TryGetEntry` trifft vor jeder Benutzerprüfung; Datei wird gelesen | `200` mit `image/svg+xml` | Bestehender/angepasster Integrationstest `Download_EveryCatalogSymbol_Anonymous_ReturnsSvg` |
| 7 | Veralteter Token-Pfad | Alter Client ruft `POST /api/attachments/{id}/download-token` oder `GET /api/attachments/{id}/download?token=alt` auf | Ein früher gültiges Token kann existieren, wird aber nicht mehr erkannt | Die POST-Route existiert nicht mehr; der Query-Wert wird nicht mehr ausgewertet | POST liefert `404`; anonyme GET-Anfrage liefert `401`; kein Dateizugriff | Integrationstests `CreateDownloadToken_Endpoint_Returns404` und `Download_UserAttachment_AnonymousWithLegacyToken_Returns401` |

## Offene Punkte

Keine.
