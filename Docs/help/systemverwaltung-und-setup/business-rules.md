← [Zurück zur Übersicht](index.md)

# Systemverwaltung und Setup — Business Rules

## JWTs sind kurzlebig und serverseitig widerrufbar

**Beschreibung:** JWTs laufen nach 30 Minuten ab und sind an den aktuellen
Identity-`SecurityStamp` des Benutzers gebunden.

**Bedingungen:**
- JWT enthaelt den Claim `security_stamp`.
- Benutzer existiert, ist aktiv und der gespeicherte SecurityStamp entspricht
  dem Token-Claim.
- Rollen im Token entsprechen dem aktuellen Rollenstand.

**Verhalten:**
- Gueltiger Benutzerzustand: Request-Authentifizierung und Refresh koennen
  fortgesetzt werden.
- Fehlender oder abweichender SecurityStamp, inaktiver Benutzer oder
  abweichender Rollenstand: Token wird abgelehnt und nicht erneuert.

**Umsetzung:** JWT-Validierung in `ProgramExtensions`, Refresh ueber
`JwtRefreshService`, Tokenausgabe ueber `JwtTokenService`.

## Sitzungen werden durch aktive Nutzung erhalten

**Beschreibung:** Die Anwendung verlängert eine Sitzung bei aktiver Nutzung geschützter Seiten. Echte Inaktivität verlängert die Sitzung nicht automatisch.

**Bedingungen:**
- Der Browser befindet sich auf einer geschützten Seite.
- Eine Benutzerinteraktion löst die Keepalive-Verarbeitung aus; Texteingaben in Quick-Edit-Feldern zählen auch dann, wenn der Fokus im Feld bleibt.

**Verhalten:**
- Bei aktiver Nutzung kann ein Token innerhalb des Erneuerungsfensters verlängert werden.
- Bei Inaktivität werden keine Keepalive-Anfragen und keine passiven Statusabfragen zur Sitzungserneuerung gestartet.
- Ist das Token abgelaufen, wird der Benutzer bei der nächsten geschützten Aktion zur Anmeldung geführt.
- Die produktive Token-Laufzeit bleibt standardmäßig 30 Minuten.

**Umsetzung:** `financeManager.js` löst Keepalives durch Interaktionen aus; `JwtRefreshMiddleware` prüft das Erneuerungsfenster und delegiert die Erneuerung an `JwtRefreshService`.

## Selbstregistrierung ist auf den ersten Benutzer begrenzt

**Beschreibung:** Der öffentliche Registrierungspfad dient der Ersteinrichtung; danach werden Konten administrativ angelegt.

**Bedingungen:**
- `UserAuthService.RegisterAsync` ermittelt `isFirst` unter einer prozessweiten Sperre.
- `Auth:AllowSelfRegistration` steuert, ob die Registrierung für Folgekonten offen ist.

**Verhalten:**
- `isFirst = true`: Registrierung wird angenommen, der Benutzer wird Administrator.
- `isFirst = false` und `AllowSelfRegistration = false`: Ablehnung mit `Err_RegistrationDisabled` → HTTP `403`; die Seite `/register` leitet auf `/login` um.
- `isFirst = false` und `AllowSelfRegistration = true`: Registrierung wird angenommen.
- Doppelte Benutzernamen werden weiterhin mit `409` (`Err_Conflict_UserAlreadyExists`) beantwortet; alle übrigen Fehler liefern ein generisches `400` (`Err_InvalidRegistration`).

**Umsetzung:** `UserAuthService.RegisterAsync`, `AuthOptions`, `AuthController.RegisterAsync`, `AuthErrorCodes`, `Register.razor`.

## Erstbenutzer-Admin-Zuweisung ist atomar

**Beschreibung:** Die Sequenz „kein Benutzer vorhanden → Erstbenutzer anlegen → Admin-Flag und Admin-Rolle zuweisen" läuft unter einer prozessweiten Sperre, damit parallele Registrierungen nicht beide als Erstbenutzer gewertet werden.

**Bedingungen:**
- Zwei oder mehr Registrierungen laufen zeitgleich gegen eine leere Benutzertabelle.

**Verhalten:**
- Genau eine Registrierung wird als Erstbenutzer gewertet und erhält `IsAdmin` sowie die Rolle `Admin`.
- Verlierer werden als normale Benutzer angelegt oder je nach Gate-Einstellung abgelehnt.
- Ein verbindlicher Re-Check nach dem Einfügen setzt das Admin-Flag zurück, falls zwischenzeitlich ein anderer Benutzer entstanden ist.

**Umsetzung:** `UserAuthService.RegisterAsync` (statisches `SemaphoreSlim`), `EnsureAdminRole` (unveränderte Start-Korrektur).

## Anonyme Authentifizierungs-Endpunkte werden ratenlimitiert

**Beschreibung:** Registrierung und die anonyme Existenz-Abfrage sind pro Quelladresse begrenzt, damit sie im Login-Fluss verfügbar bleiben, aber nicht unbegrenzt abfragbar sind.

**Bedingungen:**
- Request an `POST /api/auth/register` oder `GET /api/users/exists`.
- Partitionierung erfolgt über die Quell-IP-Adresse.

**Verhalten:**
- Innerhalb des Fensters (Standard 20 Aufrufe je 10 Sekunden): normale Verarbeitung.
- Bei Überschreitung: HTTP `429` ohne weitere Verarbeitung.

**Umsetzung:** `AddRateLimiter`/`UseRateLimiter`, Policy `RateLimitPolicies.AuthSensitive`, `[EnableRateLimiting]` auf `AuthController.RegisterAsync` und `UsersController.HasAnyUsersAsync`.

## Der anonyme Login-Endpunkt wird pro Client-IP ratenlimitiert

**Beschreibung:** `POST /api/auth/login` ist zusätzlich zum Sperrmechanismus der Anmeldung durch ein eigenes Rate-Limit pro Client-IP begrenzt, um Credential-Stuffing-/Bruteforce-Versuche frühzeitig zu drosseln, bevor Passwortprüfung oder Benutzerverarbeitung ausgeführt werden.

**Bedingungen:**
- Request erreicht `POST /api/auth/login`.
- Die Partitionierung erfolgt über die effektive Client-IP (`RemoteIpAddress` nach vertrauenswürdiger Forwarded-Headers-Auswertung); ohne ermittelbare IP wird die gemeinsame Fallback-Partition `unknown` verwendet.
- Standardkontingent: 30 Requests je 30 Sekunden, konfigurierbar über `RateLimiting:AuthLogin:PermitLimit` und `RateLimiting:AuthLogin:WindowSeconds`.

**Verhalten:**
- Jeder Login-Request verbraucht Kontingent — auch erfolgreiche Anmeldungen, ungültige Zugangsdaten (`401`) und fachlich ungültige Requests (`400`).
- Das Kontingent gilt pro Client-IP und Endpunkt; verschiedene IPs, Hostnamen/Pfade und die Policy `auth-sensitive` teilen kein Kontingent.
- Die Regel bremst Password-Spraying oder Credential-Stuffing von derselben Quell-IP. Angriffe, die zusätzlich über viele verschiedene Quell-IPs verteilt werden, sind ausdrücklich nicht Gegenstand dieser Maßnahme.
- Innerhalb des Fensters: normale Verarbeitung. Das Fixed-Window beginnt mit dem ersten Request und setzt das Kontingent nach Ablauf wieder auf den vollständigen Wert.
- Bei Überschreitung: HTTP `429` als JSON-`ApiErrorDto` mit `origin = API_Auth` und `Err_LoginRateLimited`; der Request wird vor Modellbindung, Authentifizierung und Passwortprüfung abgelehnt. Die Antwort ist bewusst generisch und zeitlich unbestimmt.
- Ungültige oder nicht positive Konfigurationswerte gelten als Fehlkonfiguration und verhindern den Betrieb statt das Limit still zu deaktivieren.

**Umsetzung:** `AuthLoginRateLimiterPolicy`, Policy `RateLimitPolicies.AuthLogin`, `[EnableRateLimiting]` auf `AuthController.LoginAsync`, lokalisierbare Fehlermeldung über Controller-Ressourcen und clientseitige Zuordnung in `Login.razor`/`js/auth.js`.

## Backup-Dateien liegen in benutzerbezogenen Verzeichnissen

**Beschreibung:** Physische Backup-Dateien werden pro Benutzer unter `backups/{userId}` abgelegt; Zugriff erfolgt ausschließlich über den Besitzer-Bezug des Backup-Eintrags.

**Bedingungen:**
- `BackupRecord.OwnerUserId` bestimmt das Ablageverzeichnis.
- `StoragePath` darf nur ein schlichter Dateiname sein (kein Pfad, kein `..`).

**Verhalten:**
- Erstellte Backups erhalten servergenerierte Dateinamen (`backup-{zeitstempel}-{8hex}.zip`), Uploads eine servergenerierte Ablagekennung (`upload-{guid}.zip`); der angezeigte Name bleibt der vom Benutzer gewählte `FileName`.
- Download, Restore und Löschen lösen `StoragePath` nur innerhalb des Besitzer-Verzeichnisses auf.
- Beim ersten Start nach dem Update verschiebt `SchemaPatcher.MigrateBackupStorageAsync` vorhandene Dateien aus dem gemeinsamen `backups`-Ordner in die Benutzerverzeichnisse (idempotent, non-fatal).

**Umsetzung:** `BackupService.GetRoot(userId)`, `BackupService.ResolveStoragePath`, `SchemaPatcher.MigrateBackupStorageAsync`.

## Alle Antworten tragen globale Sicherheits-Header

**Beschreibung:** Jede HTTP-Antwort erhält eine Basis-Sicherheitsausstattung; Help-Pfade behalten ihre strengere Richtlinie.

**Bedingungen:**
- Jeder Request durchläuft den Header-Block in `ConfigureMiddleware`.

**Verhalten:**
- Gesetzt werden `X-Content-Type-Options: nosniff`, `Referrer-Policy: strict-origin-when-cross-origin`, `X-Frame-Options: SAMEORIGIN`, eine restriktive `Permissions-Policy` und die `Content-Security-Policy` aus `SecurityHeadersPolicy`.
- Die globale `script-src`-Richtlinie erlaubt keine Inline-Scripts (`'unsafe-inline'` ist entfernt). Die von Blazor gerenderte Importmap wird ausschließlich über eine kryptografische Nonce derselben Response autorisiert; die Nonce wird in `HttpContext.Items` gehalten, bei Exception-Reexecution im selben Request wiederverwendet und zwischen Responses rotiert.
- `style-src 'unsafe-inline'` ist eine dokumentierte, zeitlich begrenzte Bestandsausnahme. Neue Inline-Styles sind durch den Ratchet-Guard nicht zulässig; der verbindliche Abbau erfolgt in Issue #672.
- Auf `/help`-Pfaden ersetzt `HelpSecurityPolicy.ContentSecurityPolicy` die globale CSP; diese Hilfe-Policy bleibt noncefrei und ohne `'unsafe-inline'`.
- Die globale CSP enthält bewusst kein `upgrade-insecure-requests`, damit direkter HTTP-Zugriff im LAN weiterhin funktioniert.
- Verbindliche Sicherheitsentscheidung, Restrisiko, Cache-/Reexecution-Randbedingungen und Neubewertungstermin: [security-csp-inline-decision.md](../../maintenance/security-csp-inline-decision.md).

**Umsetzung:** `SecurityHeadersPolicy.Apply`, `CspNonce`, `App.razor`, `HelpSecurityPolicy`, `ProgramExtensions.ConfigureMiddleware`, `CspInlineArtifactGuardTests`.

## Zustandsändernde Cookie-Requests benötigen ein Antiforgery-Token

**Beschreibung:** Requests mit unsicheren Methoden (`POST`/`PUT`/`DELETE`/`PATCH`), die per Auth-Cookie authentifiziert sind und einen autorisierten Endpunkt treffen, werden per Antiforgery-Validierung gegen CSRF abgesichert.

**Bedingungen:**
- Unsafe HTTP-Methode auf einem Endpunkt mit `[Authorize]`-Metadaten.
- Die Anfrage trägt kein `Authorization: Bearer`-Token.
- Der Endpunkt ist nicht per `[AllowAnonymous]` ausgenommen.

**Verhalten:**
- Mit gültigem Token: normale Verarbeitung.
- Ohne oder mit ungültigem Token: HTTP `403`.
- Bearer-authentifizierte Aufrufe (API-Clients, Blazor-Circuit-HttpClient) und anonyme Endpunkte (Login, Logout, Registrierung) sind ausgenommen.
- Das Token wird beim Prerender über `<meta name="fm-xsrf-token">` bereitgestellt; `attachments.js` sendet es beim Upload im `RequestVerificationToken`-Header.

**Umsetzung:** `CookieCsrfProtectionMiddleware`, `App.razor`, `attachments.js`, `AddAntiforgery` (Cookie `FinanceManager.Antiforgery`).

## Forwarded-Headers werden nur von vertrauenswürdigen Proxies berücksichtigt

**Beschreibung:** `X-Forwarded-For`/`X-Forwarded-Proto` gelten nur, wenn der unmittelbare Peer als vertrauenswürdiger Proxy konfiguriert ist.

**Bedingungen:**
- `ReverseProxy:KnownProxies` (IPs) und/oder `ReverseProxy:KnownNetworks` (CIDR) sind gesetzt; es wird nur der rechteste Hop ausgewertet (`ForwardLimit = 1`).

**Verhalten:**
- Peer ist vertrauenswürdig: Client-IP und Protokoll werden aus den Forwarded-Headers übernommen (Rate-Limit-Partitionen, IP-Sperren und `Secure`-Cookie-Markierung arbeiten mit den echten Werten).
- Peer ist nicht vertrauenswürdig oder keine Konfiguration: Forwarded-Headers werden ignoriert; die direkte Verbindung zählt.
- Direkter HTTP-Zugriff im LAN ist ohne Konfiguration funktionsfähig.

**Umsetzung:** `ProgramExtensions.ConfigureMiddleware` (`UseForwardedHeaders` mit leeren `KnownProxies`/`KnownNetworks`, befüllt aus `ReverseProxy:*`).

## Sicherheitsrelevante Benutzeränderungen invalidieren Tokens

**Beschreibung:** Deaktivierung, Aktivierung, Rollenwechsel und Passwortreset
aktualisieren den SecurityStamp und machen alte Tokens unwirksam.

**Bedingungen:**
- `Active` wird geaendert.
- Admin-Rollenmitgliedschaft wird hinzugefuegt oder entfernt.
- Passwort wird administrativ zurueckgesetzt.

**Verhalten:**
- Nach der Aenderung schlagen alte JWTs bei der naechsten Request-Validierung
  oder beim Refresh fehl.
- Deaktivierte Benutzer koennen sich nicht anmelden und erhalten beim Refresh
  kein neues Token.
- Nach Rollenentzug werden alte Rollenclaims nicht weiterverwendet.

**Umsetzung:** `UserAdminService.UpdateAsync`,
`UserAdminService.ResetPasswordAsync`, `UserAuthService.LoginAsync`.

## AlphaVantage API Keys werden geschuetzt gespeichert

**Beschreibung:** Benutzer- und Admin-Keys fuer AlphaVantage werden nicht als
verwendbarer Klartext persistiert.

**Bedingungen:**
- Ein Benutzer speichert im Profil einen neuen AlphaVantage API Key.
- Ein vorhandener gespeicherter Altwert ohne `dp:v1:`-Praefix wird erfolgreich
  fuer einen Kursabruf gelesen.
- Ein Benutzer loescht den gespeicherten Key.

**Verhalten:**
- Neue oder geaenderte Keys werden vor dem Speichern mit ASP.NET Core Data
  Protection geschuetzt und mit `dp:v1:`-Praefix abgelegt.
- Altwerte ohne Praefix werden nach erfolgreichem Lesen automatisch
  re-protected und in geschuetzter Form zurueckgeschrieben.
- Beim Loeschen wird der gespeicherte Wert entfernt.
- Fehler beim Entschluesseln erzeugen generische Fehlermeldungen ohne
  Klartext-Key und ohne geschuetzten Payload.

**Umsetzung:** `DataProtectionAlphaVantageSecretProtector`,
`UserSettingsController`, `AlphaVantageKeyResolver`.

## Admin-Key-Sharing legt keinen Klartext offen

**Beschreibung:** Administratoren koennen ihren AlphaVantage API Key weiterhin
als gemeinsamen Fallback bereitstellen, ohne dass andere Benutzer den Key sehen
oder aus der Profil-API lesen koennen.

**Bedingungen:**
- Ein Administrator hat einen AlphaVantage API Key gespeichert.
- `ShareAlphaVantageApiKey` ist beim Administrator aktiviert.
- Ein anderer Benutzer startet einen AlphaVantage-Kursabruf ohne eigenen Key.

**Verhalten:**
- Der Resolver waehlt deterministisch einen freigegebenen Admin-Key aus.
- Der Key wird nur fuer den unmittelbaren AlphaVantage-Aufruf entschluesselt.
- Strukturierte Logs dokumentieren Quelle `personal` oder `shared`, die
  anfragende User-ID und bei Shared-Nutzung die Admin-User-ID, aber keinen
  API-Key-Wert.

**Umsetzung:** `AlphaVantageKeyResolver`,
`DataProtectionAlphaVantageSecretProtector`.

## Import-Split-Einstellungen haben harte Grenzen

**Beschreibung:** Benutzerpräferenzen für Import-Splitting werden validiert.

**Bedingungen:**
- `ImportMaxEntriesPerDraft >= 1`
- `ImportMinEntriesPerDraft >= 1`
- `ImportMinEntriesPerDraft <= ImportMaxEntriesPerDraft`

**Verhalten:**
- Gültige Werte: Einstellungen werden gespeichert.
- Ungültige Werte: Fehler via `ArgumentOutOfRangeException`.

**Umsetzung:** `User.SetImportSplitSettings`.

## Massenimport-Dialogverhalten ist benutzerspezifisch

**Beschreibung:** Das Verhalten des Dialogs wird pro Benutzer persistiert.

**Bedingungen:**
- Policy-Wert liegt vor.

**Verhalten:**
- Gewählte Policy steuert Dialoganzeige bei Massenimport.

**Umsetzung:** `User.SetMassImportDialogPolicy`.

## Setup-Bereich ist in feste Sektionen gegliedert

**Beschreibung:** Die Setup-Navigation akzeptiert nur bekannte Sektionen.

**Bedingungen:**
- Schlüssel muss aus der statischen `SettingSections`-Liste stammen.

**Verhalten:**
- Gültiger Schlüssel: entsprechendes Panel wird geladen.
- Ungültiger/leer Schlüssel: keine Umschaltung.

**Umsetzung:** `SetupCardViewModel.TryGetSectionDefinition`.

## Ribbon-beitragende Section-ViewModels werden beim Laden vorab instanziiert

**Beschreibung:** Vier Section-ViewModels definieren Ribbon-Aktionen und müssen als Kind-ViewModels von `SetupCardViewModel` registriert sein, damit `BaseViewModel.GetRibbonRegisters()` ihre Aktionen aggregiert. Da die Setup-Seite ein Akkordeon-Layout verwendet, in dem Sektionen zu jedem Zeitpunkt zugeklappt sein können, darf die Ribbon-Sichtbarkeit nicht vom Aufklappzustand abhängen.

**Bedingungen:**
- `SetupCardViewModel.LoadAsync` wird aufgerufen.
- `_sectionViewModels.Count == 0` (Guard gegen Doppel-Registrierung bei Re-Navigation).

**Verhalten:**
- Beim ersten `LoadAsync`: `SetupProfileViewModel`, `SetupNotificationsViewModel`, `SetupBackupsViewModel` und `SetupStatementsViewModel` werden über `CreateSubViewModel<T>()` erzeugt und in `_childViewModels` eingetragen.
- Bei jedem folgenden `LoadAsync`: Guard greift, keine erneute Registrierung.
- `CreateSectionViewModel(key, sp)` gibt für diese vier Typen immer die gecachte Instanz zurück.

**Umsetzung:** `SetupCardViewModel.LoadAsync`, `SetupCardViewModel._sectionViewModels`.

## UploadBackup öffnet die Backup-Sektion automatisch

**Beschreibung:** Die `UploadBackup`-Ribbon-Aktion löst einen Datei-Picker in `SetupBackupTab.razor` aus. Dieser Handler ist nur registriert, wenn die Backup-Sektion im Akkordeon aufgeklappt und gerendert ist. Wird die Aktion bei zugeklappter Sektion ausgelöst, muss die Sektion zunächst geöffnet werden.

**Bedingungen:**
- `UploadBackup` wird aus dem Ribbon aufgerufen.
- Backup-Sektion ist zugeklappt (`_expandedSections` enthält `"backup"` nicht).

**Verhalten:**
- Wenn zugeklappt: `BeforeUploadCallback` löst `ExpandSectionRequested`-Event aus → `SetupSections.razor` klappt die Sektion auf und ruft nach dem Rendern `TriggerUploadRequest()` auf.
- Wenn aufgeklappt: `BeforeUploadCallback` ist ein No-Op; `TriggerUploadRequest()` wird nicht doppelt aufgerufen (der Callback feuert nur das Event; das Aufklappen selbst triggert kein weiteres Upload).

**Umsetzung:** `SetupBackupsViewModel.BeforeUploadCallback`, `SetupCardViewModel.ExpandSectionRequested`, `SetupSections.razor.OnExpandSectionRequested`, `SetupSections.razor.OnAfterRenderAsync`.

## Backup-Uploads akzeptieren nur validierte ZIP-Backups

**Beschreibung:** Hochgeladene Backup-Dateien werden vor dem Speichern vollständig als Backup-Container validiert.

**Bedingungen:**
- Upload-Datei ist ein ZIP-Container.
- ZIP enthält genau einen zulässigen NDJSON-Eintrag: `backup.ndjson` oder einen Namen mit Prefix `backup-`.
- Komprimierte Größe maximal 100 MB.
- Entpackte NDJSON-Größe maximal 250 MB.
- Maximal ein ZIP-Entry.
- Kompressionsverhältnis maximal 25.
- Erste NDJSON-Zeile enthält Backup-Metadaten mit `Type = "Backup"` und `Version = 3`.

**Verhalten:**
- Gültige ZIP-Backups werden gespeichert und in der Backup-Liste angezeigt.
- Raw-NDJSON-Dateien, leere Dateien, ZIPs mit mehreren Entries, falsche Entry-Namen, zu große Inhalte, zu stark komprimierte Inhalte oder falsche Backup-Metadaten werden mit einem fachlichen `400 ApiErrorDto` abgelehnt.
- Bei Ablehnung wird kein Backup-Eintrag persistiert.

**Umsetzung:** `BackupsController.UploadAsync`, `BackupService.UploadAsync`, zentrale Backup-Validierung in der Backup-Infrastruktur, Konfiguration `Backups:Security`.

## Restore validiert gespeicherte Backups erneut

**Beschreibung:** Gespeicherte Backup-Dateien gelten beim Restore nicht als vertrauenswürdig. Vor dem destruktiven Import wird derselbe ZIP-/NDJSON-Prüfpfad wie beim Upload ausgeführt.

**Bedingungen:**
- Backup existiert und gehört zum aktuellen Benutzer.
- Backup-Datei erfüllt die ZIP-, Größen-, Struktur-, Kompressions- und Versionsregeln.
- Restore-Bestätigung wurde serverseitig akzeptiert.

**Verhalten:**
- Bei bestandener Validierung ruft der Restore `SetupImportService.ImportAsync(..., replaceExisting: true, ...)` auf und ersetzt vorhandene Daten.
- Bei ungültiger Backup-Datei wird kein Import gestartet und es werden keine vorhandenen Daten gelöscht.
- Validierungs-, Import- und Bestätigungsfehler werden als kontrollierte fachliche Fehler gemeldet und auditierbar protokolliert.

**Umsetzung:** `BackupService.ApplyAsync`, `BackupsController.ApplyAsync`, `BackupsController.StartApplyAsync`, `BackupRestoreTaskExecutor`.

## Destruktiver Restore erfordert Dateinamen-Bestätigung

**Beschreibung:** Synchroner und asynchroner Restore benötigen ein Request-DTO mit einer expliziten Bestätigung.

**Bedingungen:**
- `BackupRestoreRequestDto.ConfirmationText` muss exakt dem gespeicherten Backup-Dateinamen entsprechen.
- Falls `ExpectedFileName` gesetzt ist, muss auch dieser Wert exakt dem gespeicherten Backup-Dateinamen entsprechen.
- Beim asynchronen Restore wird der Hintergrundtask erst nach erfolgreicher Bestätigung erzeugt.

**Verhalten:**
- Korrekte Bestätigung: Restore startet synchron oder als Hintergrundtask.
- Fehlende oder falsche Bestätigung: `400 ApiErrorDto` mit `Err_Backup_ConfirmationRequired`; es wird kein Import gestartet.
- Bereits aktiver Restore im Start-Pfad: `409 ApiErrorDto` mit `Err_Backup_RestoreActive`.

**Umsetzung:** `BackupRestoreRequestDto`, `BackupsController.ApplyAsync`, `BackupsController.StartApplyAsync`, `SetupBackupTab.razor`, `SetupBackupsViewModel.StartApplyAsync`.

## Benutzer-Backup deckt alle persistierten Benutzerdaten ab

**Beschreibung:** Jedes persistierte Feld muss im Benutzer-Backup enthalten sein, und jede von `ClearUserDataAsync` gelöschte Tabelle muss beim Restore wiederhergestellt werden — andernfalls würde ein Restore Daten vernichten. Die Vollständigkeit gilt als projektweite Invariante (siehe `AGENTS.md`).

**Bedingungen:**
- `BackupService.BuildBackupDataAsync` exportiert alle benutzerbezogenen Sektionen.
- `SetupImportService.ImportVersion3` importiert alle exportierten Sektionen, die beim Clear entfernt werden.

**Verhalten:**
- Neben den Stammdaten enthält das Backup die Kontoauszugs-Import-Historie (`StatementImports`/`StatementEntries`), `Notifications`, `AccountShares`, `AccountLinkedIbans` (Unter-IBANs von Sammelkonten) und `PortfolioKpiConfigurations` — alle werden beim Restore zurückgeschrieben.
- `BudgetRuleBackupDto` und `SecurityBackupDto` decken alle persistierten Felder ab, inklusive `PurposePattern`/`PurposePatternIsRegex` sowie der Preisfehler- (`HasPriceError`, `PriceErrorMessage`, `PriceErrorSinceUtc`) und Notified-Felder (`GoldenCrossNotifiedPhase`, `TrendReversalNotifiedStatus`).
- Die MCP-Sektionen (`McpAccesses`, `McpAccessScopes`, `McpAccessApprovalGrants`, `McpAuditEntries`, `McpAuditEntryChanges`, `AiActionRequests`) sind bewusst nur exportiert, nicht importiert — `ClearUserDataAsync` löscht sie nicht.

**Umsetzung:** `BackupService.BuildBackupDataAsync`, `SetupImportService.ImportVersion3`, `AppDbContext.ClearUserDataAsync`; abgesichert durch Round-Trip-Tests (`FinanceManager.Tests/Infrastructure/BackupRestoreCoverageTests.cs`, `BackupServiceFullExportTests.cs`).

## Neue Backup-Sektionen und -Felder bleiben abwärtskompatibel

**Beschreibung:** Alte Version-3-Backups müssen weiterhin einlesbar bleiben; `AllowedBackupVersions` bleibt `[3]`.

**Bedingungen:**
- Ein Backup wurde vor Einführung einer Sektion oder eines DTO-Felds erstellt.

**Verhalten:**
- Neue Sektionen (z. B. `AccountLinkedIbans`, `PortfolioKpiConfigurations`, `SavingsPlanAccountLinks`) werden nicht in `RequiredDataProperties` aufgenommen; der Import liest sie per `TryGetProperty`-Guard und behandelt eine fehlende Sektion als leere Liste.
- Neue DTO-Felder erhalten immer Default-Werte (z. B. `PurposePattern = null`, `PurposePatternIsRegex = false`, `HasPriceError = false`, `GoldenCrossNotifiedPhase = Far`, `TrendReversalNotifiedStatus = Intact`), damit die Deserialisierung alter Backups nicht fehlschlägt.

**Umsetzung:** `BackupService.RequiredDataProperties`, `SetupImportService.ImportVersion3`, optionale Positionsparameter in den `*BackupDto`-Records.

## Restore remapt IDs und toleriert Dubletten beim Merge-Import

**Beschreibung:** Beim Import werden neue IDs vergeben und Verweise über ID-Maps umgebogen. Ein Import mit `replaceExisting: false` auf einem System mit Bestandsdaten darf weder an Unique-Constraints noch an bereits vorhandenen Datensätzen scheitern.

**Bedingungen:**
- Import läuft mit `replaceExisting: true` (destruktiver Restore) oder `false` (Merge-Import).

**Verhalten:**
- `StatementImports`, `StatementEntries` und `AccountLinkedIbans` hängen an gemappten Verweisen; Einträge, deren Konto bzw. Import nicht im Backup enthalten ist, werden übersprungen.
- `Postings`, deren vier Zielreferenzen (`AccountId`, `ContactId`, `SavingsPlanId`, `SecurityId`) nach dem Remapping allesamt `null` sind, werden übersprungen und per `LogWarning` protokolliert — ein solcher Datensatz wäre nach dem Restore ein verwaistes Posting ohne Besitzerpfad (siehe Referenzinvariante in `konten-und-buchungen/business-rules.md`). Geskippte Postings erhalten keinen Eintrag in `postingMap`; der zweite Durchlauf (Apply-Block mit `AssignBackupDto`) über denselben Abschnitt lässt sie damit automatisch aus.
- `AccountShares` und `StatementEntry.SecurityTransactionId` besitzen keinen Fremdschlüssel — bei fehlendem Map-Treffer bleibt die Original-ID erhalten (auf derselben Instanz gültig).
- Dubletten werden vor dem Einfügen geprüft und übersprungen: `StatementEntries` über den globalen `RawHash`-Unique-Index, `Notifications` über die übernommene Backup-`Id`, `StatementImports` über `(AccountId, OriginalFileName, ImportedAtUtc)`, `AccountShares` über `(AccountId, UserId)` und `AccountLinkedIbans` über `(AccountId, Iban)`. Übersprungene Dubletten werden teilweise per `LogWarning` protokolliert.
- `Notifications` erhalten als `OwnerUserId` den wiederherstellenden Benutzer, damit sie nicht global sichtbar werden.
- Ein ungültiges `PurposePattern`-Regex führt nicht zum Importabbruch: Die `BudgetRule` wird ohne Muster importiert und der Fall per `LogWarning` vermerkt.

**Umsetzung:** `SetupImportService.ImportVersion3` (ID-Maps inkl. `statementImportMap`, Dublettprüfungen via `AnyAsync`, `SetPurposePattern`-Fallback).

## PortfolioKpiConfiguration wird per Upsert wiederhergestellt

**Beschreibung:** Pro Benutzer existiert genau eine Portfolio-KPI-Konfiguration (Unique-Index auf `OwnerUserId`). `ClearUserDataAsync` löscht die Tabelle bewusst nicht, damit alte Backups ohne diese Sektion die vorhandene Konfiguration nicht verlieren.

**Bedingungen:**
- Backup enthält die optionale Sektion `PortfolioKpiConfigurations` oder nicht.

**Verhalten:**
- Sektion vorhanden und Zeile existiert: Die vorhandene Zeile wird per `AssignBackupDto` ersetzt (inklusive `UpdatedUtc` aus dem Backup).
- Sektion vorhanden, keine Zeile: Eine neue Konfiguration wird angelegt.
- Sektion fehlt (altes Backup): Die vorhandene Konfiguration bleibt unverändert erhalten.

**Umsetzung:** `SetupImportService.ImportVersion3`, `PortfolioKpiConfiguration.AssignBackupDto`, `AppDbContext.ClearUserDataAsync`.

## ClearUserDataAsync entfernt alle Budgetregeln des Benutzers

**Beschreibung:** Vor dem destruktiven Import müssen alle benutzerbezogenen Daten entfernt werden, damit der Re-Import keine Duplikate erzeugt. Budgetregeln können an einen Budgetzweck (`BudgetPurposeId`) oder eine Budgetkategorie (`BudgetCategoryId`) gebunden sein.

**Bedingungen:**
- Restore läuft mit `replaceExisting: true`.

**Verhalten:**
- Alle `BudgetRules` mit `OwnerUserId == userId` werden gelöscht — unabhängig davon, ob sie zweck- oder kategoriegebunden sind.
- Der Löschfilter deckt sich damit mit dem Export-Filter in `BuildBackupDataAsync`.

**Umsetzung:** `AppDbContext.ClearUserDataAsync`.

## Background-Task-Statuspolling erfordert Authentifizierung

**Beschreibung:** Das Statuspanel für aktive Hintergrundtasks darf keine wiederkehrenden nicht autorisierten Statusabfragen erzeugen.

**Bedingungen:**
- Ein Benutzerkontext ist authentifiziert oder nicht authentifiziert.
- `BackgroundTaskStatusPanel` wird in einer Seite gerendert.
- Der API-Client erhält beim Statusabruf optional `401 Unauthorized`.

**Verhalten:**
- Authentifizierter Benutzer: Das Panel darf `GET /api/background-tasks/active` initial und anschließend im Polling-Intervall abrufen.
- Nicht authentifizierter Benutzer: Das Panel startet keine Polling-Schleife und ruft den Endpunkt nicht wiederkehrend auf.
- `401 Unauthorized` während einer laufenden Sitzung: Das Panel deaktiviert das Polling für seine aktuelle Lebensdauer, leert den lokalen Task-Zustand und löst keine Folgeabfragen durch Cancel- oder Remove-Aktionen aus.
- Andere technische Fehler gelten als transient; das autorisierte Polling bleibt aktiv.

**Umsetzung:** `BackgroundTaskStatusPanel`, `ICurrentUserService`, `BackgroundTasksController`.

## Self-Update ist eine Admin-Funktion

**Beschreibung:** Anzeige, Konfiguration, Updatepruefung, Installationsstart
und Lock-Reset sind auf Administratoren beschraenkt.

**Bedingungen:**
- Benutzer ist authentifiziert.
- Benutzer besitzt die Rolle `Admin`.

**Verhalten:**
- Admins sehen die Setup-Sektion `update` und koennen die Endpunkte unter
  `api/setup/update` verwenden.
- Nicht-Admins sehen die Sektion nicht beziehungsweise erhalten eine
  Admin-only-Hinweisansicht; API-Zugriffe werden serverseitig abgelehnt.

**Umsetzung:** `SetupCardViewModel`, `SetupUpdateTab.razor`,
`UpdateController`.

## Self-Update installiert nur validierte Release-Pakete

**Beschreibung:** Die Anwendung installiert nur ein zur aktuellen Runtime
passendes Release-Asset der konfigurierten Quelle (GitHub-Release oder
lokaler Ordner), das Manifest- und ZIP-Validierung besteht.

**Bedingungen:**
- Das Manifest (`update.json`) stammt aus der konfigurierten Quelle
  (`Updates:SourceType` = `Github` oder `LocalFolder`).
- Manifest-Version ist neuer als die installierte Version aus
  `release-metadata.json`.
- Es gibt genau ein passendes Asset fuer die aktuelle Runtime.
- Dateigroesse, SHA-256 und ZIP-Struktur sind gueltig.

**Verhalten:**
- Gueltiges neues Paket: Status wechselt nach Download und Validierung auf
  `Ready`.
- Fehlende installierte Version, unpassendes Manifest, falscher Hash,
  unsichere ZIP-Pfade oder fehlendes Runtime-Asset verhindern die
  Installation und setzen einen Fehlerstatus.

**Umsetzung:** `AutoUpdateOrchestrator.CheckForUpdateAsync` (aufgerufen ueber
`UpdateOrchestratorAdapter.CheckAsync`), `AutoUpdateGithubSource`/
`AutoUpdateLocalFolderSource`, `AutoUpdatePackageValidator`,
`AutoUpdatePlatformResolver`, `ReleaseMetadataInstalledVersionProvider`. Diese
Klassen werden aus der externen Bibliothek `msTools.Updater` eingebunden.

## Self-Update-Start erzeugt ein externes Installationsskript

**Beschreibung:** Die laufende Webanwendung ersetzt ihre Dateien nicht selbst,
sondern startet ein generiertes Plattformskript und beendet danach den Host
(sofern konfiguriert).

**Bedingungen:**
- Status ist `Ready`.
- Kein Update-Lock ist aktiv.
- Manuelle Starts enthalten `ConfirmDowntime = true`.
- Service- oder EXE-Ziel kann eindeutig aufgeloest werden.

**Verhalten:**
- Bei Erfolg wird ein Lock angelegt, der Status auf `Installing` gesetzt und
  ein Windows- (`.ps1`) oder Linux-Skript (`.sh`) gestartet. Nur wenn
  `Updates:StopHostAfterScriptStart` aktiviert ist, wird die Anwendung
  anschliessend beendet; standardmaessig bleibt der Host bis zum externen
  Prozessende laufen, so wie bisher.
- Fehler vor dem externen Skriptstart setzen den Status auf `Failed` und geben
  den Lock wieder frei.
- Bei fehlendem Paket, aktivem Lock oder unvollstaendiger Zielkonfiguration
  wird der Start mit fachlichem API-Fehler abgelehnt.

**Umsetzung:** `AutoUpdateOrchestrator.InstallAsync` (aufgerufen ueber
`UpdateOrchestratorAdapter.StartInstallAsync`), `AutoUpdateInstaller`,
`AutoUpdateServiceResolver`, `AutoUpdateScriptGenerator`. Diese Klassen liegen
in der externen Bibliothek `msTools.Updater`.

## Update-Lock-Reset loescht nur alte Locks

**Beschreibung:** Der administrative Lock-Reset ist fuer Haengefaelle gedacht,
in denen eine alte Lock-Datei nach einer unterbrochenen Installation
zurueckgeblieben ist.

**Bedingungen:**
- Benutzer ist Admin.
- Eine Lock-Datei ist vorhanden.
- Die Lock-Datei ist mindestens so alt wie das groessere aus konfiguriertem
  Health-Timeout und 60 Sekunden.

**Verhalten:**
- Wenn kein Lock vorhanden ist, antwortet der Reset mit Konflikt (`409`) und
  `Err_Update_Reset_NoLock`; es wird nichts geloescht.
- Wenn der Lock noch nicht alt genug ist, antwortet der Reset ebenfalls mit
  Konflikt (`Err_Update_Reset_LockNotStale`) und loescht den Lock nicht.
- Wenn die Lock-Datei nicht geloescht werden kann, antwortet der Reset mit
  Konflikt (`Err_Update_Reset_DeleteFailed`) und protokolliert die technische
  Ursache.
- Sonstige technische Reset-Fehler werden als `Err_Update_Reset_Failed`
  gemeldet. Reset-Fehler werden nicht pauschal als
  `Err_Update_InstallRunning` gemeldet.
- Bei einem ausreichend alten Lock wird die Lock-Datei geloescht, der
  Statussnapshot als entsperrt aktualisiert und optional der angegebene Grund
  im Statusfehler vermerkt.

**Umsetzung:** `UpdateController.ResetLock`, `UpdateOrchestratorAdapter.ResetLockAsync`,
`IAutoUpdatePackageStore.DeleteLockAsync`, `AutoUpdateStatusService.UpdateAsync`.

## security.txt Canonical priorisiert persistierte Admin-Konfiguration

**Beschreibung:** Die öffentliche `Canonical`-Direktive folgt vorrangig der administrativ gepflegten URL, damit Reverse-Proxy- und öffentliche Zieladressen korrekt veröffentlicht werden.

**Bedingungen:**
- `SecurityTxtSettings.Canonical` ist gesetzt oder leer.
- Öffentliche Ausgabe wird über `BuildContentAsync(...)` für `PlainText`, `Markdown` oder `Html` erzeugt.

**Verhalten:**
- Wenn `Canonical` gesetzt ist: genau dieser Wert wird in allen Ausgabeformaten verwendet.
- Wenn `Canonical` leer ist: als Fallback wird `<Api:BaseAddress>/.well-known/security.txt` erzeugt.
- Wenn `Contact` leer ist: es wird keine Ausgabe erzeugt (`null`), der Controller antwortet mit `503`.

**Umsetzung:** `SecurityTxtSettingsService.BuildContentAsync(...)`, `SecurityTxtSettingsService.BuildCanonical(...)`, `SecurityTxtController.RenderAsync(...)`.

## security.txt Canonical wird am API-Eingang strikt validiert

**Beschreibung:** Die Admin-API akzeptiert für `Canonical` nur öffentlich plausible URLs, um fehlerhafte oder interne Ziele in der veröffentlichten `security.txt` zu verhindern.

**Bedingungen:**
- Request `SecurityTxtSettingsUpdateRequest` enthält optional `Canonical`.

**Verhalten:**
- Leerer Wert ist zulässig.
- Nicht-leerer Wert muss absolute HTTPS-URL sein.
- Query-Strings und Fragmente sind unzulässig.
- `localhost` und Loopback-Adressen werden abgelehnt.
- Bei Verstoß liefert die API einen `400 ValidationProblem` und speichert keine Änderung.

**Umsetzung:** `SecurityTxtSettingsUpdateRequest.Validate(...)`, `SecurityTxtController.UpdateSettingsAsync(...)`.

## Well-Known-Redirect-Ziel akzeptiert lokale Pfade und absolute http/https-URLs

**Beschreibung:** Das Weiterleitungsziel von `/.well-known/change-password` wird in zwei Schichten validiert, um strukturell ungültige Werte (kein Schema, `javascript:` o. ä.) auszuschließen. Absolute URLs auf andere Hosts sind bewusst zulässig — die Konfiguration liegt in Admin-Hand, ein Open-Redirect-Schutz ist nicht vorgesehen.

**Bedingungen:**
- `WellKnownSettingsUpdateRequest.ChangePasswordUrl` wird über `PUT api/admin/well-known` gesetzt.
- `WellKnownSettings.Update` wird beim Speichern aufgerufen.

**Verhalten:**
- Lokaler Root-Pfad (beginnt mit `/`, nicht mit `//`): gültig.
- Absolute URI mit Schema `http` oder `https`: gültig.
- Leere, nicht-URL- oder sonstige Werte: `400 ValidationProblem` an der API beziehungsweise `ArgumentException` im Domain-Guard.

**Umsetzung:** `WellKnownUrlValidator.IsValidUrl`, `WellKnownSettingsUpdateRequest.Validate(...)`, `WellKnownSettings.Update(...)`.

## Well-Known-Redirect fällt auf das Standardziel zurück

**Beschreibung:** Der öffentliche Endpunkt `/.well-known/change-password` bleibt auch ohne explizite Admin-Konfiguration funktionsfähig.

**Bedingungen:**
- `WellKnownSettingsService.GetChangePasswordUrlAsync` liest die `WellKnownSettings`-Singleton-Zeile.
- Gespeicherter Wert ist leer oder erfüllt `WellKnownSettings.IsValidUrl` nicht.

**Verhalten:**
- Gültiger gespeicherter Wert: Redirect auf diesen Wert.
- Fehlende Zeile: `GetEntityAsync` legt die Standard-Row mit `/change-password` an.
- Ungültiger gespeicherter Wert: Redirect auf `WellKnownSettings.DefaultChangePasswordUrl` (`/change-password`).

**Umsetzung:** `WellKnownSettingsService.GetEntityAsync`, `WellKnownSettingsService.GetChangePasswordUrlAsync`, `WellKnownController.GetChangePasswordRedirectAsync`.

## Self-Service-Passwortänderung prüft das bisherige Passwort und erhält die Sitzung

**Beschreibung:** Benutzer können ihr eigenes Passwort über `PUT /api/user/settings/password` ändern, ohne dass ein Administrator eingreifen muss. Das bisherige Passwort wird geprüft; nach der Änderung bleibt die aktuelle Sitzung gültig, während andere Sitzungen desselben Benutzers ungültig werden.

**Bedingungen:**
- Request ist mit JWT-Bearer authentifiziert.
- `ChangePasswordRequest.CurrentPassword` stimmt mit dem gespeicherten Passwort-Hash überein.
- `ChangePasswordRequest.NewPassword` erfüllt die `Identity:Password`-Policy (`RequiredLength=8`, `RequireDigit=true`, `RequireNonAlphanumeric=false`).

**Verhalten:**
- Falsches aktuelles Passwort: `400` mit `Err_InvalidCurrentPassword`.
- Policy-Verletzung: `400` mit `Err_PasswordPolicyViolation`.
- Benutzer nicht gefunden: `404` beziehungsweise `Err_UserNotFound`.
- Erfolg: `UserManager.ChangePasswordAsync` rotiert den Security Stamp; der Controller stellt über `ReissueAuthCookieAsync` ein neues JWT aus und ersetzt das Cookie `FinanceManager.Auth`, damit die aktuelle Sitzung weiterläuft. JWTs anderer Geräte/Browser werden durch die Stamp-Rotation ungültig.

**Umsetzung:** `UserSettingsController.ChangePasswordAsync`, `UserAuthService.ChangePasswordAsync`, `UserSettingsController.ReissueAuthCookieAsync`, `ChangePassword.razor`, `fmAuthChangePassword` in `auth.js` (Browser-fetch, damit das ersetzte Auth-Cookie im Browser ankommt).

## Admin-Passwort-Reset bleibt vom Self-Service unverändert

**Beschreibung:** Der administrative Passwort-Reset (`AdminController.ResetPasswordAsync`, `SetPasswordOverlay` auf `/card/users/{id}`) fragt kein bisheriges Passwort ab und ist der Rolle `Admin` vorbehalten. Er bleibt durch die neue Self-Service-Route unverändert und funktionsfähig.

**Bedingungen:**
- Admin öffnet die Benutzerverwaltung und setzt ein Passwort zurück.
- Benutzer ändert sein Passwort selbst über `/change-password`.

**Verhalten:**
- Admin-Reset: kein bisheriges Passwort nötig, nur Rolle `Admin`; Security Stamp wird ebenfalls rotiert.
- Self-Service: bisheriges Passwort ist Pflicht, keine Admin-Rolle nötig.

**Umsetzung:** `AdminController.ResetPasswordAsync`, `UserSettingsController.ChangePasswordAsync`.
