# Bestandsaufnahme: Architektur- & Sicherheitsreview 2026-12

Diese Bestandsaufnahme analysiert die bestehende FinanceManager-Codebase bezogen auf die übersetzte Anforderung zum Architektur- und Sicherheitsreview. Sie sammelt ausschließlich Fakten als Grundlage für die spätere Analyse und Planung; sie enthält keine Bewertung, keine Risiko-Priorisierung und keine Handlungsempfehlung.

## Zusammenfassung

Die wesentlichen Ist-Befunde sind: .NET-10-Zielplattform bei teilweise gemischten Paketlinien, JWT/Cookie-Auth mit PBKDF2 und SecurityStamp-Prüfung, SQLite/EF Core mit Migrationen plus SchemaPatcher, durchgehendes `OwnerUserId`-Modell, vorhandene Upload-/Backup-Absicherung, Security-Header/CSRF-Middleware sowie bereits vorhandene Dependabot-, Security-Scan- und CI-Automatisierung. Detailnachweise sind unten verlinkt.

Test-Ausgangszustand: Build sowie reguläre Unit-/Komponententests und Integrationstests wurden vor weiteren Änderungen ausgeführt und bestanden (3156/3156 bzw. 203/203 erfolgreich, keine Fehlschläge). Die Playwright-E2E-Suite wurde ebenfalls gestartet; der endgültige dokumentierte Stand inklusive etwaiger Ausführungsprobleme steht in [inventory/tests.md](inventory/tests.md).

## Snapshot

| Merkmal | Stand |
|---|---|
| Repository | FinanceManager |
| Branch | `task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview` |
| Geprüfter Commit | `527aaaf781d61a88420700bb7c82b80b93d5a912` (Commit-Zeit 2026-12-06 07:38:28 +0100, Subject „Backmerge from main to staging (#647)“) |
| Datum der Faktenaufnahme | 2026-12-06 |
| Primärer Prüfumfang | Produktivprojekte, Testprojekte, NuGet-/Plattformkonfiguration, Auth/Autorisierung, Betrieb, Security-Basics, CI/Automatisierung |
| Nicht Ziel dieser Datei | Bewertung gegen Microsoft-/Community-Empfehlungen, CVE-Einordnung, priorisierte Maßnahmen |

## Abgrenzung der Ist-Fakten

Die Anforderung beschreibt den späteren Review-Scope und benennt insbesondere NuGet-Abhängigkeiten, Framework-/Plattformfragen, Auth/Autorisierung, Betrieb, Wartbarkeit/Testbarkeit sowie Build-/CI-Automatisierung (`requirement.md:7-19`, `54-64`). Diese Bestandsaufnahme deckt dieselben Sachbereiche als Faktenlage ab. Sie nimmt die in der Anforderung genannten Scope-Ausschlüsse auf: kein vollständiger Code-Review aller Komponenten, keine Paketupdates, keine produktive Verhaltensänderung, keine automatische Erstellung von Folge-Issues (`requirement.md:27-34`).

Offene fachliche Fragen aus der Anforderung bleiben offen, insbesondere Quick-Wins-Umfang, Produktivbetrieb/TLS/Reverse-Proxy, Umfang der E2E-Bewertung, frühere Baseline und finaler Ablageort des späteren Review-Berichts (`requirement.md:70-78`). Für diese Inventory-Datei wurden keine Annahmen als Tatsachen ergänzt.

## Details

### Detailinventare

| Bereich | Datei | Inhalt |
|---|---|---|
| Abhängigkeiten und Plattform | [inventory/dependencies.md](inventory/dependencies.md) | Zielframework/SDK, Paketquellen, direkte PackageReferences, Versionsverteilung, Restore-/Vulnerability-/Outdated-/Deprecated-Scans |
| Authentifizierung/Autorisierung | [inventory/auth.md](inventory/auth.md) | JWT, SecurityStamp, Cookies, Passwort-Hashing, Lockout, Registrierung, Controller-/Owner-Autorisierung |
| Datenmodellklassen | [inventory/models.md](inventory/models.md) | User, BackupRecord, Attachment, IpBlock und systemweite Einstellungs-/Referenzmodelle |
| Logikklassen | [inventory/logic.md](inventory/logic.md) | Zentrale Auth-, Token-, Benutzer-, Upload- und Backup-Logik mit Methodenübersicht |
| Interfaces | [inventory/interfaces.md](inventory/interfaces.md) | Verträge für Auth, JWT, Passwort-Hashing, aktuellen Benutzer und IP-Blockierung |
| Architektur und Datenhaltung | [inventory/architektur.md](inventory/architektur.md) | Projektstruktur, DI/Startpfad, EF Core/SQLite, Migrationen/SchemaPatcher, OwnerUserId, Backup-/Restore-Struktur |
| Security-Basics | [inventory/security-basics.md](inventory/security-basics.md) | HTTP-Security-Header, HTTPS/HSTS, Forwarded Headers, CSRF, Upload-/ZIP-Validierung, Logging-/Secret-Fakten |
| Betrieb | [inventory/betrieb.md](inventory/betrieb.md) | Laufzeitmodell, Konfiguration, Datenbank/Dateien, Logging, Hintergrundprozesse, Update-Konfiguration |
| CI/Automatisierung | [inventory/ci.md](inventory/ci.md) | PR-/Staging-Gates, Security-Scan-Action, Dependabot, Review-Automatisierung, Release-/Branch-Prozess |
| Testlandschaft und Baseline | [inventory/tests.md](inventory/tests.md) | Testprojekte, sicherheitsrelevante Testbereiche, ausgeführter Build-/Testlauf, Ergebnisdateien |

## Zentrale Artefakte des Prüfumfangs

- Projektdateien: `FinanceManager.Application/FinanceManager.Application.csproj`, `FinanceManager.Domain/FinanceManager.Domain.csproj`, `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj`, `FinanceManager.Shared/FinanceManager.Shared.csproj`, `FinanceManager.Web/FinanceManager.Web.csproj`, Testprojekte und `tools/FinanceManager.HelpSearchIndexGenerator`.
- Paket-/Plattformdateien: `NuGet.config`, `global.json`, `Directory.Build.props`, `external/msTools.Web.Blazor`, `external/msTools.Updater`.
- Start-/DI-/Middleware: `FinanceManager.Web/Program.cs`, `FinanceManager.Web/ProgramExtensions.cs`, `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs`.
- Persistenz: `FinanceManager.Infrastructure/AppDbContext.cs`, `FinanceManager.Infrastructure/Migrations`, `FinanceManager.Infrastructure/Setup/SchemaPatcher.cs`.
- Auth: `FinanceManager.Infrastructure/Auth`, `FinanceManager.Web/Infrastructure/Auth`, `FinanceManager.Web/Controllers/AuthController.cs`.
- Betrieb/Sicherheit: `FinanceManager.Web/Services/SecurityHeadersPolicy.cs`, `FinanceManager.Web/Infrastructure/CookieCsrfProtectionMiddleware.cs`, `FinanceManager.Web/Infrastructure/Attachments`, `FinanceManager.Infrastructure/Backups`.
- Automatisierung: `.github/workflows`, `.github/actions/security-scan/action.yml`, `.github/dependabot.yml`.

## Wesentliche Fakten in komprimierter Form

1. Alle Produktiv- und Testprojekte targeten `net10.0`; die CI nutzt .NET `10.0.x`, während `global.json` kein SDK pinnt.
2. Microsoft-Pakete liegen überwiegend auf `10.0.15`, einzelne Extensions/KeyDerivation-Pakete auf `11.0.0`; zusätzlich sind zwei `2.3.14`-Paketlinien referenziert.
3. Der lokale Vulnerability-Scan mit transitiven Paketen meldete am 2026-12-06 keine anfälligen Pakete; der Outdated-Scan zeigte mehrere verfügbare neuere Versionen. Details und Rohnachweise liegen in [inventory/dependencies.md](inventory/dependencies.md).
4. JWTs werden symmetrisch mit HMAC-SHA256 signiert, haben standardmäßig 30 Minuten Lebensdauer und werden zusätzlich serverseitig anhand von Benutzer-/SecurityStamp-Zustand validiert.
5. Das Auth-Cookie ist `HttpOnly` und `SameSite=Lax`; das `Secure`-Flag wird aus `Request.IsHttps` abgeleitet.
6. Passwörter werden mit PBKDF2-HMACSHA256, 100.000 Iterationen, 16-Byte-Salt und 32-Byte-Key gehasht; Identity-Lockout ist konfiguriert.
7. Fachdaten sind stark um `OwnerUserId` herum modelliert; `AppDbContext` enthält zahlreiche Owner-Indizes und benutzerbezogene Löschpfade.
8. SQLite wird sowohl über `AddDbContext` als auch `AddDbContextFactory` verwendet; beim Start laufen EF-Migrationen plus ein zusätzlicher `SchemaPatcher`.
9. CSP erlaubt Inline-Scripts/Styles (`'unsafe-inline'`); produktiv ist Kestrel auf `http://*:5003` konfiguriert und `AllowedHosts` ist `*`.
10. Backup-Uploads sind als ZIP/NDJSON mit Größen-, Eintrags- und Kompressionsratenlimits implementiert; Restore läuft benutzerbezogen.
11. Dependabot, CI-Security-Scans und wiederkehrende Review-Issue-Workflows existieren bereits und werden in der CI-Faktenakte dokumentiert.
12. Die Testbasis besteht aus xunit-v3-Unit-/Komponententests, ASP.NET-Core-Integrationstests und Playwright-E2E-Tests; Build, reguläre Tests (3156/3156) und Integrationstests (203/203) wurden für diese Inventory ausgeführt und bestanden, die E2E-Suite war nach über 20 Minuten Laufzeit noch nicht abgeschlossen, Details stehen in [inventory/tests.md](inventory/tests.md).

## Erzeugte Nachweise/Rohdaten

Soweit für Nachvollziehbarkeit erforderlich, liegen Scan-/Testausgaben unter:

- [inventory/test-results/nuget-restore.log](inventory/test-results/nuget-restore.log)
- [inventory/test-results/nuget-vulnerable.log](inventory/test-results/nuget-vulnerable.log)
- [inventory/test-results/nuget-outdated.log](inventory/test-results/nuget-outdated.log)
- [inventory/test-results/nuget-deprecated.log](inventory/test-results/nuget-deprecated.log)
- [inventory/test-results/build-unit-integration.log](inventory/test-results/build-unit-integration.log)

Die Dateien wurden aus den im jeweiligen Detaildokument genannten Kommandos erzeugt. Kompakte Ergebnisangaben stehen in den Detaildokumenten; die Rohdaten sind nicht als Bewertung zu lesen.
