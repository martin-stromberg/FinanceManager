# Bestandsaufnahme: Autorisierung für Hilfe- und Attachment-Endpunkte (Issue #660)

Bestandsaufnahme der Autorisierungslage der Endpunkte `api/help` (`HelpController`), `api/attachments` (`AttachmentsController`, Download mit `[AllowAnonymous]`, tokenbasiertem anonymem Download, `StandardSymbolCatalog`) bezogen auf die übersetzte Anforderung in `requirement.md` — inklusive projektweiter Querschnittsanalyse des Auth-Musters.

## Zusammenfassung

- **Der tokenbasierte anonyme Download ist vollständig implementiert und soll entfernt werden:** `POST api/attachments/{id}/download-token` (`AttachmentsController.CreateDownloadTokenAsync`, Z. 248–267), Token-Validierungszweig in `DownloadAsync` (Z. 311–331), `IDataProtectionProvider`-Abhängigkeit mit Purpose `"AttachmentDownloadToken"`, Client-Methode `Attachments_CreateDownloadTokenAsync` (`IApiClient.cs:436`, `ApiClient.Attachments.cs:187–193`) und `AttachmentDownloadTokenDto`. **Es existiert kein einziger interner Aufrufer** der Client-Methode bzw. des Endpunkts — weder in UI noch in Tests.
- **`HelpController` ist implizit anonym**, weil er kein `[Authorize]` trägt und **keine Fallback-Policy** existiert: `AddAuthorization` konfiguriert nur die MCP-Policy, `MapControllers()` erfolgt ohne `RequireAuthorization()`. Die Anonymität ist undokumentiert — genau der Befund B-6/Empfehlung S-6 des Security-Reviews.
- **Der öffentliche Symbolpfad funktioniert über denselben Endpunkt:** `StandardSymbolCatalog.TryGetEntry` wird vor jeder Auth-/Token-Prüfung aufgelöst (Z. 287–301); Integrationstests belegen die anonyme Erreichbarkeit aller 6 Katalog-Symbole. Neun Razor-Renderpfade nutzen `api/attachments/{id}/download` einheitlich für Katalog- und Benutzer-Attachments (Browser authentifiziert sich über das Auth-Cookie, das der JWT-Handler als Token-Quelle akzeptiert).
- **Owner-Filterung ist bereits vorhanden:** `AttachmentService.DownloadAsync` filtert strikt auf `OwnerUserId`; Fremdzugriffe enden heute in 404. Die aktuelle Verweigerungsantwort ist durchgängig 404 (`NotFound()` in allen Zweigen), die Festlegung der künftigen exakten Codes ist in der Anforderung offen.
- **Wichtiger Dokumentationsbefund:** `Docs/maintenance/architecture-security-review-2026-12.md` existiert **nicht** im aktuellen Branch — die Datei liegt nur auf dem ungemergten Review-Branch `origin/task/issue-635-…` (Commits `ad2f2390`/`61a85a2a`). Befund B-6 und Empfehlung S-6 sind dort dokumentiert (Inhalte in [Dokumentation](inventory/dokumentation.md) wiedergegeben).
- **Der anonyme Token-Pfad ist heute ungetestet:** kein Unit-Test mit `IsAuthenticated = false`, kein Test für `CreateDownloadTokenAsync`. Die Controller-Tests nutzen ein fest auf `true` verdrahtetes `TestCurrentUser` und instanziieren den Controller direkt mit `IDataProtectionProvider` — der Konstruktor-Aufruf bricht bei der Entfernung und muss angepasst werden. Reflection-basierte Attribut-Tests als Muster-Vorbild existieren bereits (`UsersControllerTests_Authorization`, `WellKnownControllerTests`).

Test-Ausgangszustand: Die beiden blockierenden Suiten sind **vollständig fehlerfrei** durchgelaufen — `FinanceManager.Tests` 3156/3156 und `FinanceManager.Tests.Integration` 203/203 bestanden, 0 Fehlschläge. Die best-effort-E2E-Suite (Playwright) war zum Dokumentationszeitpunkt noch im Lauf; Details und Nachweise in [Tests](inventory/tests.md).

## Details

- [Datenmodell](inventory/models.md)
- [Logik](inventory/logic.md)
- [Interfaces](inventory/interfaces.md)
- [Querschnitt](inventory/querschnitt.md) — alle `[AllowAnonymous]`-Stellen, Fallback-Policy-Konfiguration, Data-Protection-/Token-Verwendungen, API-Client, Renderpfade, CSRF-Kopplung
- [Dokumentation](inventory/dokumentation.md) — Stand `Docs/development.md`, Befund B-6 / Empfehlung S-6 des Security-Reviews
- [Tests](inventory/tests.md)
