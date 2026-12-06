# Bestandsaufnahme: Betrieb und Konfiguration

Stand der Faktenaufnahme: 2026-12-06, Commit `527aaaf781d61a88420700bb7c82b80b93d5a912`.

## Laufzeitmodell

- Die Anwendung ist ein ASP.NET-Core-/Blazor-Server-Prozess. Es wurde kein Dockerfile oder docker-compose-File im Repository gefunden.
- Produktiv lauscht Kestrel auf `http://*:5003`; TLS-Terminierung ist in dieser Konfiguration nicht enthalten (`FinanceManager.Web/appsettings.Production.json:10-15`).
- `UseHttpsRedirection` wird grundsätzlich aktiviert, außer in Development bei gesetztem `E2E:DisableHttpsRedirection`; HSTS wird nur außerhalb von Development aktiviert (`FinanceManager.Web/ProgramExtensions.cs:704-720`).
- Forwarded Headers werden für Reverse-Proxy-Szenarien verarbeitet; interne Links sind projektseitig relativ zu halten, damit `UsePathBase()`/Reverse-Proxy-Unterordner funktionieren (`FinanceManager.Web/ProgramExtensions.cs:655-689`, `AGENT.md`).

## Konfigurationsdateien

- `appsettings.json` enthält allgemeine Standardwerte, leeren `Jwt:Key`, Backup-Limits, AlphaVantage-Einstellungen, Identity-Passwort-/Lockout-Werte und weitere Feature-Optionen.
- `appsettings.Development.json` enthält einen ausdrücklich als Platzhalter erkennbaren JWT-Key (`PLEASE_REPLACE_WITH_LONG_RANDOM_256BIT_SECRET_BASE64`) (`FinanceManager.Web/appsettings.Development.json:8-9`).
- `appsettings.Production.json` enthält keinen JWT-Key; Issuer/Audience/Lifetime sind gesetzt (`FinanceManager.Web/appsettings.Production.json:17-21`).
- `AllowedHosts` ist produktiv `*`; der Kommentar verweist auf mögliche Einschränkung über Hostnamen/IPs oder die `AllowedHosts`-Umgebungsvariable (`FinanceManager.Web/appsettings.Production.json:49-53`).
- Backup-Limits stehen unter `Backups` (`FinanceManager.Web/appsettings.json:159-172`).

## Datenbank und Dateien

- SQLite ist die konfigurierte Datenbanktechnologie. Fallback ist `Data Source=financemanager.db`, sofern kein ConnectionString `Default` gesetzt ist (`FinanceManager.Infrastructure/ServiceCollectionExtensions.cs:72-80`).
- EF-Migrationen werden beim Prozessstart ausgeführt, danach laufen Schema-Patches (`FinanceManager.Web/ProgramExtensions.cs:849-860`).
- Backup-Dateien werden im Dateisystem unter benutzerspezifischen Verzeichnissen abgelegt; Metadaten liegen in der Datenbank (`FinanceManager.Infrastructure/Backups/BackupService.cs:99-141`).

## Logging und Diagnose

- Das Logging wird über `builder.ConfigureLogging()` eingerichtet — dies nutzt `Microsoft.Extensions.Logging` mit Konsole und eigenem File-Logger, **nicht** die referenzierten aber ungenutzten Serilog-Pakete (`FinanceManager.Web/Program.cs:23-25`, `FinanceManager.Web/ProgramExtensions.cs:64-76`). *Korrigiert am 2026-12-06 nach Code-Review-Befund: ursprünglich fälschlich als Serilog-Einrichtung beschrieben.*
- Produktiv ist Datei-Logging aktiviert: `logs/app-{date}.log`, 10 Dateien, 10 MiB je Datei, Roll-on-file-size, keine Scopes, lokale Zeit (`FinanceManager.Web/appsettings.Production.json:54-63`).
- `RequestLoggingMiddleware` ist registriert; in Produktion ist dessen LogLevel auf Warning gesetzt (`FinanceManager.Web/ProgramExtensions.cs:689-691`, `FinanceManager.Web/appsettings.Production.json:2-8`).
- `HealthController` stellt einen anonymen Health-Endpunkt bereit (`FinanceManager.Web/Controllers/HealthController.cs`).

## Hintergrundprozesse und Updates

- `BackgroundTasks.Enabled` und `Workers.SecurityPriceWorker.Enabled` sind produktiv `true` (`FinanceManager.Web/appsettings.Production.json:28-35`).
- AlphaVantage ist auf 8 Symbole je Lauf und 4 Requests/Minute konfiguriert (`FinanceManager.Web/appsettings.Production.json:22-27`).
- `Updates.Enabled` ist produktiv `false`, `HostedServicesEnabled` dagegen `true`; Repository, Manifestname, Arbeitsverzeichnis, Health-Timeout und MaxAssetBytes sind konfiguriert (`FinanceManager.Web/appsettings.Production.json:36-48`).
- Persistierte Update-Einstellungen werden vor dem Start der Auto-Update-Hosted-Services angewendet (`FinanceManager.Web/Program.cs:32-33`).

## Lokale NuGet-/Toolchain-Aspekte

- Zwei lokale Paketquellen werden über `NuGet.config` eingebunden (`NuGet.config:1-10`).
- Die CI nutzt .NET `10.0.x`; `global.json` pinnt kein SDK. Daher hängt die lokal verwendete SDK-Hauptversion von der Maschine ab (im Inventurlauf wurde SDK 11.0.100 gewählt).
