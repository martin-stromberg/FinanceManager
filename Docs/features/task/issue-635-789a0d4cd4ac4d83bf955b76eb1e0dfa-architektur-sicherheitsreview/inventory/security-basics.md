# Bestandsaufnahme: Security-Basics

Stand der Faktenaufnahme: 2026-12-06, Commit `527aaaf781d61a88420700bb7c82b80b93d5a912`.

## HTTP-Sicherheitsheader

`SecurityHeadersPolicy.Apply` setzt für Responses folgende Header (`FinanceManager.Web/Services/SecurityHeadersPolicy.cs:32-40`):

- `X-Content-Type-Options: nosniff`
- `Referrer-Policy: strict-origin-when-cross-origin`
- `X-Frame-Options: SAMEORIGIN`
- `Permissions-Policy` mit deaktiviertem accelerometer, camera, geolocation, gyroscope, magnetometer, microphone, payment und usb (`FinanceManager.Web/Services/SecurityHeadersPolicy.cs:20-26`)
- `Content-Security-Policy` mit `default-src 'self'`, `object-src 'none'`, `base-uri 'self'`, `frame-ancestors 'self'`, `form-action 'self'`; Scripts und Styles erlauben zusätzlich `'unsafe-inline'`, Bilder/Fonts erlauben `data:` und WebSockets `ws:`/`wss:` (`FinanceManager.Web/Services/SecurityHeadersPolicy.cs:8-14`).

Der Quellcodekommentar begründet `'unsafe-inline'` mit Blazor-Import-Map/Komponentenmarkup und dem bewussten Verzicht auf `upgrade-insecure-requests` für HTTP-Zugriff in lokalen Netzen (`FinanceManager.Web/Services/SecurityHeadersPolicy.cs:8-12`).

## HTTPS, HSTS und Host-Verarbeitung

- `UseHttpsRedirection` wird grundsätzlich aktiviert, außer in Development bei gesetztem `E2E:DisableHttpsRedirection`; HSTS und der allgemeine Exception-Handler werden nur außerhalb von Development aktiviert (`FinanceManager.Web/ProgramExtensions.cs:704-720`).
- Die Produktivkonfiguration bindet Kestrel an `http://*:5003` (`FinanceManager.Web/appsettings.Production.json:10-15`).
- `AllowedHosts` ist in Produktion auf `*` gesetzt; die Konfigurationskommentare beschreiben, dass damit LAN-/Reverse-Proxy-Zugriff funktioniert und dass eine Einschränkung auf tatsächliche Hostnamen möglich ist (`FinanceManager.Web/appsettings.Production.json:49-53`).
- Forwarded Headers für `X-Forwarded-For` und `X-Forwarded-Proto` werden verarbeitet (`FinanceManager.Web/ProgramExtensions.cs:655-689`). Die Standardkonfiguration enthält keine vertrauenswürdigen Proxys/Netzwerke.

## CSRF-Schutz bei Cookie-Authentifizierung

- `CookieCsrfProtectionMiddleware` prüft unsichere Methoden (`POST`, `PUT`, `DELETE`, `PATCH`) bei autorisierten Endpunkten ohne Bearer-Header und verlangt den Header `RequestVerificationToken`; andernfalls wird mit 403 abgelehnt (`FinanceManager.Web/Infrastructure/CookieCsrfProtectionMiddleware.cs:31-45`, `48-74`).
- Bearer-authentifizierte Requests und `[AllowAnonymous]`-Endpunkte sind von dieser Prüfung ausgenommen (`FinanceManager.Web/Infrastructure/CookieCsrfProtectionMiddleware.cs:59-73`).
- Der Kommentar beschreibt die Prüfung als Header-Presence-Check ohne benutzergebundene Tokenvalidierung, weil Prerender-/Circuit-Wechsel den Tokenzustand beeinflussen (`FinanceManager.Web/Infrastructure/CookieCsrfProtectionMiddleware.cs:33-37`).
- Die Middleware ist nach `UseAuthentication`/`UseAuthorization` registriert (`FinanceManager.Web/ProgramExtensions.cs:801-810`).

## Uploads: Anhänge

- `AttachmentContentPolicy` validiert Uploads serverseitig und normalisiert MIME-Typen (`FinanceManager.Web/Infrastructure/Attachments/AttachmentContentPolicy.cs:9-19`, `51`).
- Erlaubte MIME-Typen sind PDF, PNG, JPEG, SVG, Icon, Text, CSV und ZIP (`FinanceManager.Web/Infrastructure/Attachments/AttachmentUploadOptions.cs:56-67`).
- Die Normalisierung erkennt Inhalte anhand von Magic Bytes bzw. Text/SVG-Prüfung und nicht allein am clientseitigen MIME-Typ (`FinanceManager.Web/Infrastructure/Attachments/AttachmentContentPolicy.cs:99-165`).
- SVG wird nur akzeptiert, wenn ein SVG-Wurzelelement vorhanden ist und keine aktiven Inhalte erkannt werden; die Regex prüft u. a. `<script`, `on*`-Attribute und externe/javascript/data-URLs in href/xlink:href (`FinanceManager.Web/Infrastructure/Attachments/AttachmentContentPolicy.cs:35-36`, `199-200`).
- Zulässigkeit wird abschließend über `AllowedMimeTypes` geprüft (`FinanceManager.Web/Infrastructure/Attachments/AttachmentContentPolicy.cs:203`).

## Uploads und Restore: Backups

Standardwerte bzw. Produktivkonfiguration:

- `MaxUploadBytes`: 100 MiB (`FinanceManager.Infrastructure/Backups/BackupService.cs:875-876`; `FinanceManager.Web/appsettings.json:159-162`)
- `MaxCompressedZipBytes`: 100 MiB (`BackupService.cs:877-878`; `appsettings.json:162`)
- `MaxUncompressedNdjsonBytes`: 250 MiB (`BackupService.cs:879-880`)
- `MaxZipEntries`: 1 (`BackupService.cs:881-882`; `appsettings.json:164`)
- `MaxCompressionRatio`: 25 (`BackupService.cs:883-884`; `appsettings.json:165`)
- `AllowedBackupVersions`: `[3]` (`BackupService.cs:890`)

Die Validierung umfasst:

- Upload-Kopie wird mit Größenbegrenzung kopiert (`FinanceManager.Infrastructure/Backups/BackupService.cs:181`).
- ZIP-Datei muss gültig und nicht leer sein und darf maximal die konfigurierte Eintragszahl enthalten (`FinanceManager.Infrastructure/Backups/BackupService.cs:372-402`).
- Der einzelne Eintrag wird validiert; komprimierte und unkomprimierte Größen sowie die Kompressionsrate werden begrenzt (`FinanceManager.Infrastructure/Backups/BackupService.cs:407`, `435-450`).
- Eintragsnamen müssen reine Dateinamen sein und entweder exakt in `AllowedEntryNames` enthalten sein oder mit einem erlaubten Präfix beginnen und auf `.ndjson` enden; konfiguriert sind `backup.ndjson` bzw. Präfix `backup-` (`FinanceManager.Infrastructure/Backups/BackupService.cs:423-470`, `FinanceManager.Web/appsettings.json:166-171`).
- Die Backup-Version muss in `AllowedBackupVersions` enthalten sein (`FinanceManager.Infrastructure/Backups/BackupService.cs:501`).
- Datei- und Speicherpfade werden auf reine Dateinamen eingeschränkt (`Path.GetFileName`) und in Owner-Verzeichnissen kombiniert (`FinanceManager.Infrastructure/Backups/BackupService.cs:99-105`, `165-174`).
- Restore ist benutzerbezogen: Datensätze werden mit `OwnerUserId == userId` geladen (`FinanceManager.Infrastructure/Backups/BackupService.cs:225`, `240`, `261`, `277`, `300`).

## Weitere dateibasierte Importe

- Die globale Kestrel-Standardbegrenzung `MaxRequestBodySize` liegt bei 20 MiB (`FinanceManager.Web/appsettings.json:16-19`).
- Die MassImport-Konfiguration enthält `MaxRequestBytes` 150 MB, `MaxFiles` 50, `MaxBytesPerFile` 10 MB und `MaxTotalContentBytes` 100 MB (`FinanceManager.Web/appsettings.json:68-72`).
- Der Sparkasse-CAMT-Import begrenzt ZIP-Größe auf 10 MB, maximal 400 Einträge, 10 MB unkomprimiert pro Eintrag, 50 MB unkomprimiert insgesamt und eine Kompressionsrate von 25 (`FinanceManager.Infrastructure/Statements/Files/SparkasseCamtFormat.cs:21-51`).
- Die Dokumentation im Code nennt zusätzlich Eintragsnamen-Validierung; XML-Reader-Einstellungen setzen `MaxCharactersFromEntities = 0` (`FinanceManager.Infrastructure/Statements/Files/SparkasseCamtFormat.cs:84-93`, `124-129`, `138-182`).

## Logging und Geheimnisse im Repository

- Die Serilog-Pakete (u. a. `Serilog.AspNetCore`) sind zwar referenziert, werden im Produktivcode jedoch nicht verwendet (kein einziges `using Serilog` im Produktivcode). Das tatsächliche Logging läuft über `Microsoft.Extensions.Logging` mit Konsole und einem eigenen File-Logger; produktiv ist Datei-Logging aktiviert mit Pfadformat `logs/app-{date}.log`, zehn retained files und 10 MiB Dateigrößenlimit (`FinanceManager.Web/ProgramExtensions.cs:64-76`, `FinanceManager.Web/appsettings.Production.json:54-63`). *Korrigiert am 2026-12-06 nach Code-Review-Befund: ursprünglich fälschlich als Serilog-Konfiguration beschrieben.*
- In `appsettings.json` ist `Jwt:Key` leer; in `appsettings.Development.json` steht der Platzhalter `PLEASE_REPLACE_WITH_LONG_RANDOM_256BIT_SECRET_BASE64` (`FinanceManager.Web/appsettings.json:21-22`, `FinanceManager.Web/appsettings.Development.json:8-9`). `appsettings.Production.json` enthält keinen JWT-Key (`FinanceManager.Web/appsettings.Production.json:17-21`).
- Ein patternbasierter Repository-Scan am 2026-12-06 nach privaten Schlüsseln, Passwörtern, Tokens und API-Keys fand keine produktiven Private Keys oder echte Zugangsdaten in Konfigurationsdateien. Treffer waren Test-/Demopasswörter wie `Secret123`, `DemoTest!123`, `ProbeTest!123` und `Iter5-Pass!` in Unit-/E2E-Tests und Screenshot-/Probe-Skripten sowie synthetische Tokens in Parser-/MCP-Tests; ein weiterer Treffer war eine Token-Display-Komponente mit Variable, kein hartcodierter Token. Der Scan ist eine heuristische Bestandsaufnahme, keine Bewertung.
- `Portable.BouncyCastle` ist als Paket referenziert; bei der Quellcodesuche wurde keine direkte Verwendung im Produktivcode gefunden. Für `itext` wurde im Produktivcode nur die using-Direktive `using iText.StyledXmlParser.Jsoup.Nodes;` in `FinanceManager.Infrastructure/Setup/SetupImportService.cs:16` gefunden; eine weitere direkte API-Verwendung wurde bei dieser Suche nicht identifiziert.

## IP-Blockierung und Verzeichnis-Well-knowns

- Login-Fehlversuche unbekannter Benutzer und Identity-Lockouts können IP-Blockierung auslösen (`FinanceManager.Infrastructure/Auth/UserAuthService.cs:257-265`, `277-285`).
- `IpBlockMiddleware` ist früh in der Pipeline registriert (`FinanceManager.Web/ProgramExtensions.cs:690-691`).
- Es existieren Endpunkte für `security.txt` und Well-known-Dateien; diese sind bewusst anonym erreichbar (`FinanceManager.Web/Controllers/SecurityTxtController.cs`).
