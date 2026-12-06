# Bestandsaufnahme: Tests und Test-Ausgangszustand

Stand der Faktenaufnahme: 2026-12-06, Commit `527aaaf781d61a88420700bb7c82b80b93d5a912`.

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt der Baseline: 2026-12-06, etwa 08:04-08:13 Uhr Mitteleuropäische Zeit (`date -Iseconds` während der Aufnahme: `2026-12-06T08:14:11+01:00`); TRX-Zeitstempel sind in UTC ausgewiesen.
- Branch: `task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview`
- Commit-ID: `527aaaf781d61a88420700bb7c82b80b93d5a912`
- Uncommittete Änderungen im getesteten Stand: keine nachweislich geänderten Produktiv- oder Testdateien. Das Feature-Verzeichnis `Docs/features/task/issue-635-.../` war als ungetrackter Arbeitsstand vorhanden und enthielt Anforderungs-/Inventory-Artefakte; die Testausführung erzeugte zusätzlich Logs/TRX-Dateien.
- Arbeitsverzeichnis: Repository-Wurzel `D:\Repositories\softwareschmiede\789a0d4c-d4ac-4d83-bf95-5b76eb1e0dfa`
- Testumgebung: Windows 11 (`OS Version 10.0.26300`), x64. Verwendetes .NET SDK: `11.0.100`; installierte SDKs `10.0.404` und `11.0.100`. Installierte relevante Runtimes: `Microsoft.NETCore.App`/`Microsoft.AspNetCore.App` jeweils `10.0.15` und `11.0.0` sowie ältere 8/9-Linien. `global.json` pinnt kein SDK.
- Ermittelte Testsuiten und Quellen der Testbefehle: Die CI-Workflows `.github/workflows/pr-staging-ci.yml` und `.github/workflows/staging-ci.yml` führen reguläre Tests mit Trait-Filter `Category=OsInterface`, Integrationstests und Playwright-E2E-Tests aus (`.github/workflows/pr-staging-ci.yml:150-181`). Diese drei Suiten wurden für die Inventory übernommen.

## Testprojekte und Technologien

| Projekt | Technologien/Pakete | Zweck im Ist-Zustand |
|---|---|---|
| `FinanceManager.Tests` | xunit v3, bunit, Moq, FluentAssertions, EF InMemory/Sqlite, Microsoft.Testing.Extensions.CodeCoverage | Unit-, Domain-, Service-, Controller- und Blazor-Komponententests |
| `FinanceManager.Tests.Integration` | xunit v3, `Microsoft.AspNetCore.Mvc.Testing`, FluentAssertions | HTTP-/API-/Middleware-Integrationstests über die Webanwendung |
| `FinanceManager.Tests.E2E` | xunit v3, `Microsoft.Playwright`, `Microsoft.AspNetCore.Mvc.Testing` | Browserbasierte End-to-End-Tests |

Die genauen Paketversionen stehen in [dependencies.md](dependencies.md). Die Projektverweise der Testprojekte sind in den jeweiligen `.csproj`-Dateien definiert.

## Umfang der Testdateien im untersuchten Stand

Die Inventur zählte C#-Dateien ohne `bin`/`obj`/`TestResults`:

- `FinanceManager.Tests`: 362 Dateien
- `FinanceManager.Tests.Integration`: 49 Dateien
- `FinanceManager.Tests.E2E`: 80 Dateien; in diesen Dateien wurden 261 `[Fact]`/`[Theory]`-Attribute gezählt.

Dies ist eine Dateimengenangabe, keine Aussage über Testfallqualität oder Coverage.

## Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|---|---|---|---:|---:|---:|---:|---|
| Build | `dotnet build FinanceManager.sln -c Debug --no-restore -p:TreatWarningsAsErrors=true -p:WarningsNotAsErrors=xUnit2000%3BxUnit2009%3BxUnit2012%3BxUnit2013%3BxUnit2029%3BxUnit2031%3BxUnit1031%3BNU1510%3BBL0005` | Repository-Wurzel | 0 | nicht anwendbar | nicht anwendbar | nicht anwendbar | [build-unit-integration.log](test-results/build-unit-integration.log) |
| Reguläre Tests | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build -c Debug --results-directory FinanceManager.Tests/TestResults -- --filter-not-trait "Category=OsInterface" --report-xunit-trx --report-xunit-trx-filename test-results-regular-tests.trx` | Repository-Wurzel | 0 | 3156 | 0 | 0 | [build-unit-integration.log](test-results/build-unit-integration.log), `FinanceManager.Tests/TestResults/test-results-regular-tests.trx` |
| Integrationstests | `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-build -c Debug --results-directory FinanceManager.Tests.Integration/TestResults -- --report-xunit-trx --report-xunit-trx-filename test-results-regular-integration.trx` | Repository-Wurzel | 0 | 203 | 0 | 0 | [build-unit-integration.log](test-results/build-unit-integration.log), `FinanceManager.Tests.Integration/TestResults/test-results-regular-integration.trx` |
| E2E-Tests | `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-build -c Debug --results-directory FinanceManager.Tests.E2E/TestResults -- --report-xunit-trx --report-xunit-trx-filename test-results-e2e-tests.trx` | Repository-Wurzel | zum Redaktionszeitpunkt noch nicht abgeschlossen | unbekannt | unbekannt | unbekannt | [e2e.log](test-results/e2e.log) |

TRX-Zeiträume der abgeschlossenen Läufe:

- Reguläre Tests: 2026-12-06T07:05:26Z bis 07:06:10Z; 3156 ausgeführt, 3156 bestanden, 0 fehlgeschlagen, 0 übersprungen.
- Integrationstests: 2026-12-06T07:06:12Z bis 07:12:49Z; 203 ausgeführt, 203 bestanden, 0 fehlgeschlagen, 0 übersprungen; im Log ausgewiesene Dauer 6m 39s.

## Nachgewiesene bestehende Testfehler

| Test-ID inkl. Testfall | Suite / Dateipfad | Fehlerbild / Fehlermeldung | Lauf und Nachweis |
|---|---|---|---|
| – | – | In den abgeschlossenen regulären und Integrationstestläufen wurden keine Testfehler nachgewiesen. | [build-unit-integration.log](test-results/build-unit-integration.log) |

Über nicht abgeschlossene bzw. nicht ausgeführte E2E-Tests wird keine Erfolgs- oder Fehlschlag Aussage getroffen.

## Testlücken und Ausführungsprobleme

- Der E2E-Lauf wurde gestartet (Testausführung ab ca. 08:14 Uhr), war jedoch auch nach über 20 Minuten beim Schreiben dieses Dokuments (ca. 08:35 Uhr) noch nicht abgeschlossen; die TRX-Datei wird erst am Laufende geschrieben und lag noch nicht vor. Die Suite umfasst 261 gezählte `[Fact]`/`[Theory]`-Attribute in 80 Dateien. Der aktuelle Nachweis ist [e2e.log](test-results/e2e.log); vor Abschluss liegen keine Gesamtzahlen vor.
- Im unvollständigen E2E-Log ist bisher genau eine Fehlschlagmeldung enthalten: `FinanceManager.Tests.E2E.AccountsOverviewStatisticsPlaywrightTests.AccountsOverview_StatisticsFailure_ShowsErrorAndLeavesTableUsable` schlug mit `System.TimeoutException: Timeout 10000ms exceeded` beim Warten auf `Locator(".accounts-statistics").Locator("button")` fehl (`FinanceManager.Tests.E2E/Tests/Accounts/AccountsOverviewStatisticsPlaywrightTests.cs:424`). Da der Lauf nicht abgeschlossen ist, ist unbekannt, ob dies der einzige Fehlschlag bleibt und ob der Test bei Wiederholung stabil fehlschlägt.
- Build und Testlauf zeigten Warnungen, aber keine Buildfehler: u. a. `NU1510` für `Microsoft.Extensions.Http` und `Microsoft.Extensions.Identity.Core` in `FinanceManager.Web` sowie xUnit-Analyzer-Warnungen. Diese Warnungstypen waren im Baseline-Kommando von `TreatWarningsAsErrors` ausgenommen.
- Im Integrationstest-Log erscheinen viele SchemaPatcher-/EF-Core-Kommandoausgaben. Die Meldungen zeigen wiederholte `ALTER TABLE`-Versuche für bereits vorhandene `AspNetUsers`-Spalten, gefolgt von SchemaPatcher-Informationen wie „Column ... already exists“.
- Das Integrationstest-Log ist sehr groß (rund 820 KiB) und enthält viele fachliche Informationslogs, insbesondere Statement-Booking- und Budgetplanungsmeldungen.
- Der gestartete E2E-Lauf gab zu Beginn einen Lizenz-Hinweis von Fluent Assertions/Xceed aus. Es handelt sich um eine Konsolenausgabe im Testlauf, nicht um eine Bewertung der Lizenzlage.

## Testklassen und sicherheitsrelevante Bereiche

Vorhandene sicherheitsnahe Testdateien umfassen unter anderem:

- JWT/Tokenkonfiguration: `FinanceManager.Tests/Infrastructure/Auth/JwtOptionsValidatorTests.cs`, `JwtTokenServiceTests.cs`, `JwtRefreshServiceTests.cs`, `JwtRenewalTimingTests.cs`
- Cookie-/Circuit-Tokenfluss: `JwtCookieAuthTokenProviderTests.cs`, `JwtCookieAuthTokenProviderTests_Circuit.cs`
- Passwort-Hashing und Login-Service: `FinanceManager.Tests/Auth/Pbkdf2PasswordHasherTests.cs`, `UserAuthServiceTests.cs`
- Redirect/Auth-Flow: `AuthenticationRedirectMiddlewareTests.cs`, `FinanceManager.Tests/Web/AuthReturnUrlTests.cs`
- Benutzer-/Autorisierungsverhalten: `FinanceManager.Tests/Controllers/UsersControllerTests_Authorization.cs`
- Security-Header/CSRF/Rate-Limiting: `FinanceManager.Tests.Integration/SecurityHeadersTests.cs`, `CookieCsrfProtectionTests.cs`, `AuthRateLimitingTests.cs`
- Help-/HTML-Absicherung: `FinanceManager.Tests/Controllers/HelpControllerSecurityTests.cs`, `FinanceManager.Tests.Integration/HelpSecurityMiddlewareTests.cs`
- Backup-/Restore-Verhalten und Abdeckung: `FinanceManager.Tests/Infrastructure/BackupServiceTests.cs`, `BackupServiceFullExportTests.cs`, `BackupRestoreCoverageTests.cs`, mehrere fachspezifische `*BackupRestoreTests.cs`
- Backup-Schema-Migration: `FinanceManager.Tests/Infrastructure/SchemaPatcherBackupMigrationTests.cs`
- Upload-/Anhangsprüfung: `FinanceManager.Tests/Controllers/UploadLimitAttributeTests.cs`, `AttachmentsControllerTests.cs`, `FinanceManager.Tests/Attachments/AttachmentServiceTests.cs`
- Root-absolute interne Links: `FinanceManager.Tests/Web/RazorRootAbsolutePathTests.cs`
- E2E-Auth- und Passwortflüsse: `FinanceManager.Tests.E2E/Tests/Auth/AuthenticationFlowPlaywrightTests.cs`, `ChangePasswordWellKnownPlaywrightTests.cs`

## Hilfsmethoden und Testinfrastruktur

- `FinanceManager.Tests.Integration/TestJwtTokens.cs` stellt Test-JWTs bzw. Token-Erzeugung für Integrationstests bereit.
- `FinanceManager.Tests.E2E/Helpers/AuthGateway.cs` und `TestAuthCookieHelper.cs` kapseln Authentifizierungs-/Cookie-Abläufe für Browser-Tests.
- `FinanceManager.Tests.E2E/Helpers/SessionExpiryProbe.cs` unterstützt die Prüfung von Session-Ablaufverhalten.
- Die E2E-Infrastruktur nutzt Playwright; die CI installiert Browser vor dem E2E-Lauf (`.github/workflows/pr-staging-ci.yml:133-139`).

## CI-Testausführung zum Vergleich

Die CI führt reguläre Tests mit demselben Trait-Ausschluss `Category=OsInterface`, Integrationstests und zusätzlich E2E-Tests aus (`.github/workflows/pr-staging-ci.yml:150-181`, `.github/workflows/staging-ci.yml:140-156`).
