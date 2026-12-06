# Inventar: Tests, Browser-Verifikation und Test-Ausgangszustand

Dieses Dokument erfasst sowohl die vorhandene Testinfrastruktur als auch die während der Bestandsaufnahme ausgeführten Baseline-Nachweise. Es beschreibt bewusst auch Lücken und einen verworfenen ersten E2E-Versuch, damit spätere Implementierungsnachweise nicht auf scheinbar vorhandene, aber nicht belastbare Abdeckung aufsetzen.

## 1. CI-Referenzbefehle

Die Windows-basierte CI in `.github/workflows/pr-staging-ci.yml` verwendet für die relevanten Gates im Wesentlichen:

```powershell
dotnet build FinanceManager.Tests/FinanceManager.Tests.csproj --no-restore -c Debug
dotnet build FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-restore -c Debug
dotnet build FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-restore -c Debug

dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build -c Debug --results-directory FinanceManager.Tests/TestResults -- --filter-not-trait "Category=OsInterface" --report-xunit-trx --report-xunit-trx-filename test-results-regular-tests.trx --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml

dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-build -c Debug --results-directory FinanceManager.Tests.Integration/TestResults -- --report-xunit-trx --report-xunit-trx-filename test-results-regular-integration.trx --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml

dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-build -c Debug --results-directory FinanceManager.Tests.E2E/TestResults -- --report-xunit-trx --report-xunit-trx-filename test-results-e2e-tests.trx
```

Die CI aktiviert für E2E zusätzlich `PLAYWRIGHT_TRACE=1` und `PLAYWRIGHT_ARTIFACTS=1`; der E2E-Job ist dort `continue-on-error: true`, während reguläre und Integrationstests blockierend sind. Die Coverage-Gate-Auswertung kombiniert reguläre und Integrations-Coverage mit einem 70%-Line-Coverage-Schwellenwert.

Das Projekt verwendet xunit v3 / Microsoft.Testing.Platform (`global.json` enthält `"test": { "runner": "Microsoft.Testing.Platform" }`). SDK auf dem Inventarisierungsrechner: .NET SDK `11.0.100`; Target-Framework der Projekte: `net10.0`.

## 2. Bestehende CSP-/Security-Tests

### `FinanceManager.Tests.Integration/SecurityHeadersTests.cs`

- `Responses_IncludeGlobalSecurityHeaders` (`SecurityHeadersTests.cs:21-35`): prüft Baseline-Header und zentrale CSP-Bestandteile.
- `Csp_HasNoUpgradeInsecureRequests` (`SecurityHeadersTests.cs:38-47`): pinnt den bewussten Verzicht auf `upgrade-insecure-requests`.
- `HelpPaths_KeepStricterCsp` (`SecurityHeadersTests.cs:50-61`): prüft auf `/help`, dass `script-src 'self'` enthalten und `'unsafe-inline'` nicht enthalten ist.

Lücke: Es gibt keinen Test, der die aktuelle globale `'unsafe-inline'`-Ausnahme positiv pinnt oder die zukünftige strict CSP der normalen Surface fordert. Das ist sinnvoll, weil die finale Policy noch nicht existiert, muss aber in der Umsetzung ergänzt werden.

### `FinanceManager.Tests.Integration/HelpSecurityMiddlewareTests.cs`

Relevante Absicherung der Hilfe-Schutzgrenze:

- `HelpRoutes_IncludeRestrictiveContentSecurityPolicy` (`HelpSecurityMiddlewareTests.cs:34-53`): Hilfe-UI, statische Assets und Help-API erhalten restriktive CSP ohne `'unsafe-inline'`.
- `HelpUi_RendersWithoutInlineScriptsUnderRestrictiveCsp` (`HelpSecurityMiddlewareTests.cs:61-81`): Hilfe-HTML enthält keine Importmap, kein `blazor.web.js` und keine Inline-Scripts.
- `HelpUi_RendersAppShell` (`HelpSecurityMiddlewareTests.cs:89-103`): App-Chrome ohne Circuit.
- `HelpUi_IncludesSearchAssetsAndFeedbackMarkup` (`HelpSecurityMiddlewareTests.cs:114-138`): externe Hilfesuche und erwartetes Markup.
- `HelpSurfaceDetection_IgnoresQueryString` (`HelpSecurityMiddlewareTests.cs:149-171`): Querystrings brechen die Hilfeerkennung nicht.
- `HelpUi_LogoutForm_PostsToRelativeAuthEndpoint` und `AuthLogout_FormPost_RedirectsToLogin` (`HelpSecurityMiddlewareTests.cs:179-226`): statisch funktionsfähiger Logout ohne Circuit.
- Integritätstests für unbekannte Erweiterungen, fehlendes Manifest und manipulierte Assets (ab `HelpSecurityMiddlewareTests.cs:248`).

Diese Tests sind ein sehr guter Präzedenzfall dafür, HTML und Header gemeinsam zu prüfen. Sie gelten aber nur für die Hilfe-Surface.

### `FinanceManager.Tests/Web/RazorRootAbsolutePathTests.cs`

Statischer Guard gegen root-absolute interne Pfade in Razor/CS/JS. Für diese Aufgabe relevant, weil Markup-/Script-Umbauten nicht erneut root-absolute `href`/`src`-Probleme einführen dürfen. Er ist kein CSP-Test.

## 3. Bestehende Browser-/E2E-Infrastruktur

`FinanceManager.Tests.E2E/Infrastructure/PlaywrightWebAppFixture.cs` startet einmal je Test-Collection eine echte `FinanceManager.Web.dll` mit temporärer SQLite-Datenbank und Playwright-Browser (`PlaywrightWebAppFixture.cs:11-17`, Serverstart `314-379`).

Wichtige Eigenschaften:

- Server läuft mit `ASPNETCORE_ENVIRONMENT=Development` (`PlaywrightWebAppFixture.cs:327-328`).
- HTTPS-Redirection wird durch `E2E:DisableHttpsRedirection=true` abgeschaltet (`PlaywrightWebAppFixture.cs:333`); die Pipeline nutzt deshalb nicht exakt den Produktivpfad, die Security-Header-Middleware läuft aber weiter.
- Der Browser ist Chromium-basiert: `BrowserChannel` ist standardmäßig `msedge` (`PlaywrightTestOptions.cs:16`), `LaunchBrowserAsync` verwendet `playwright.Chromium` mit optionalem Channel und fällt auf gebundeltes Chromium zurück (`PlaywrightWebAppFixture.cs:286-312`).
- Es gibt keine Firefox-/WebKit-Matrix im bestehenden E2E-Projekt.
- `PlaywrightBrowserSession` registriert bei aktivierter Artefakterfassung `Page.Console` und `Page.PageError` und schreibt sie beim Dispose als `.browser.log` (`PlaywrightBrowserSession.cs:40-44`, `57-75`).
- Diese Browser-Logs sind derzeit Diagnoseartefakte, **kein automatischer Testfehler**. Eine CSP-Verletzung in der Konsole schlägt einen erfolgreichen fachlichen Flow daher nicht automatisch fehl.
- Artefakte/Traces sind opt-in (`PLAYWRIGHT_ARTIFACTS`, `PLAYWRIGHT_TRACE`; `PlaywrightTestOptions.cs:44-51`).

## 4. Vorhandene fachliche E2E-Abdeckung

Unter `FinanceManager.Tests.E2E/Tests` liegen 59 Testdateien mit 257 `Fact`/`Theory`-Attributen; die TRX-Gesamtzahl ist wegen Theory-Datensätzen höher. Besonders relevant für den späteren CSP-Nachweis:

| geforderter Flow | vorhandene E2E-Abdeckung |
|---|---|
| Login/Logout/Session | `Tests/Auth/AuthenticationFlowPlaywrightTests.cs`: Registrierung, Login/Logout, mobile Variante, Expired Session, ReturnUrl, Keepalive |
| Blazor-Start/Navigation/LoadingBar | `Tests/Navigation/LoadingBarPlaywrightTests.cs`: Start/Stop, Viewport, Validation, interne Links, Budget-Report-Load |
| Listen-/Detailseiten | `Tests/Navigation/ListNavigationPlaywrightTests.cs`: Kontakte, Konten, Sparpläne, Wertpapiere, teils mobile |
| Ribbon | `Tests/Navigation/RibbonGroupOrderPlaywrightTests.cs` sowie viele seitenbezogene Aktionen |
| Quick-Edit | `Tests/StatementDrafts/StatementDraftQuickEditValueTakeoverE2ETests.cs`: Ctrl+Pfeile, F8/Ctrl+F8, Keepalive/Blur, Sperren |
| Export/Download | `Tests/StatementDrafts/StatementDraftExportE2ETests.cs`: CSV/XLSX per Ribbon |
| Upload/Import | `Tests/Import/HomeMassImportPlaywrightTests.cs`: Datei-Upload, Review-Dialog, Buchungen |
| Setup/Backup/Restore | `Tests/Setup/SetupBackupTabPlaywrightTests.cs`, `Tests/Reports/ReportingFlowPlaywrightTests.cs` (`CreateBackup_EditMasterData_AndRestoreBackup…`) |
| Berichte/Charts | `Tests/Reports/ReportingFlowPlaywrightTests.cs`, `Tests/Budget/BudgetChartLabelsPlaywrightTests.cs`, umfangreiche `Tests/Portfolio/PortfolioAnalysisReportE2ETests.cs` |
| Hilfe | `Tests/Help/HelpPagePlaywrightTests.cs` |
| PathBase | `Tests/PathBase/PathBasePlaywrightTests.cs` |

Damit existiert fachlich bereits fast der gesamte geforderte Smoke-Umfang. Die zentrale Lücke ist nicht die Anzahl der Flows, sondern dass **unerwartete CSP-Verletzungen nicht als Assertion ausgewertet werden** und keine strict finale Policy aktiv ist.

## 5. Zusätzlich erzeugte Inventur-Nachweise

Während der Bestandsaufnahme wurden erzeugt:

- `test-results/rendered-html/*.html` und `*.headers.txt` für `/login`, `/help`, `/missing-inventory-probe` in Development- und Production-Hostumgebung.
- `test-results/rendered-html/rendered-html-analysis.json` mit Script-/Style-/Attribut-Zählung.
- `test-results/static-inline-scan-runtime.json` mit allen Runtime-Quelltextfunden.
- `test-results/static-inline-scan-repowide.json` mit gruppierten projektweiten Funden.

Der Runtime-Probe nutzte `TestWebApplicationFactory` mit unverändertem Produktcode. Er ist kein neuer Regressionstest, sondern ein Inventurartefakt.

## 6. Ausgeführter Test-Ausgangszustand

### Build

Ergebnis: **bestanden**.

Nachweis: `test-results/build-baseline.log`.

- Solution/Projekt-Builds erfolgreich.
- 0 Fehler.
- Bekannte Warnungen: `NU1510` für `Microsoft.Extensions.Http` und `Microsoft.Extensions.Identity.Core`; im ersten Build zusätzlich xUnit/Analyzer-Warnungen gemäß bestehender CI-Beschreibung. Der anschließende Projektbuild endete mit 2 NU1510-Warnungen und 0 Fehlern.

### Reguläre Tests (`FinanceManager.Tests`)

Befund: **bestanden**.

```text
gesamt: 3156
fehlgeschlagen: 0
erfolgreich: 3156
übersprungen: 0
Dauer: ca. 59 s
```

Nachweise:

- `test-results/regular/test-results-regular-tests.trx`
- `test-results/regular/coverage.cobertura.xml.zip` (komprimiert, weil die XML-Rohdatei ca. 41 MB groß war)
- `test-results/regular-tests.log`

Cobertura-Metadaten der Datei vor Komprimierung: Line-Rate ca. 85,29 % (`202911/237911`), Branch-Rate ca. 58,20 %. Diese Einzeldatei ist nicht die offizielle kombinierte CI-Gate-Auswertung.

### Integrationstests (`FinanceManager.Tests.Integration`)

Befund: **bestanden**.

```text
gesamt: 203
fehlgeschlagen: 0
erfolgreich: 203
übersprungen: 0
Dauer: ca. 9 min 21 s
```

Nachweise:

- `test-results/integration/test-results-regular-integration.trx`
- `test-results/integration/coverage.cobertura.xml.zip` (komprimiert, weil die XML-Rohdatei ca. 51 MB groß war)
- `test-results/integration-tests.log`

Cobertura-Metadaten der Datei vor Komprimierung: Line-Rate ca. 61,83 % (`180768/292381`), Branch-Rate ca. 31,52 %. Auch dies ist nicht die offizielle kombinierte CI-Gate-Auswertung.

### E2E-Tests (`FinanceManager.Tests.E2E`)

Befund: **kein reproduzierbarer Produktfehler; ein instabiler Layout-Test wurde zusätzlich einzeln nachgeprüft.** Die Beweisführung ist ungewöhnlich und wird deshalb transparent dokumentiert.

Ein erster Gesamtlauf wurde während der Inventur versehentlich beeinflusst: Der Inventar-Agent beendete einen noch aktiven Webhost-Prozess (`FinanceManager.Web.dll`) manuell, weil er ihn zunächst irrtümlich für einen verwaisten Datei-Lock gehalten hatte. Der Lauf erreichte danach dennoch einen formalen Abschluss:

```text
gesamt: 273
fehlgeschlagen: 100
erfolgreich: 173
übersprungen: 0
Dauer: ca. 24 min 04 s
```

Die 100 Fehler dieses Laufs sind überwiegend `ERR_CONNECTION_REFUSED` auf den zuvor beendeten Port und damit keine Produktregression. Nachweise:

- `test-results/e2e-tests-invalid-first-attempt.log`
- `test-results/e2e-invalid-first-attempt/test-results-e2e-tests.trx`

Anschließend wurden alle 19 betroffenen Testklassen in einem frischen Prozess erneut ausgeführt. Dieser Nachlauf umfasste wegen Theory-/Datensatzaufzählung 112 Testergebnisse:

```text
gesamt: 112
fehlgeschlagen: 1
erfolgreich: 111
übersprungen: 0
Dauer: ca. 4 min 40 s
```

Nachweise:

- `test-results/e2e-retried-failed.log`
- `test-results/e2e-retried-failed/test-results-e2e-retried.trx`

Der einzige Fehler im Nachlauf war `FinanceManager.Tests.E2E.ListTableLayoutPlaywrightTests.AccountPostingsList_NarrowDesktopViewport_NoTableHorizontalOverflow` mit der Assertion „no .generic-list-table-wrap element found“. Derselbe Test war im ersten Gesamtlauf bereits erfolgreich gewesen. Die kombinierte TRX-Auswertung über beide Läufe ergab:

- 273 eindeutige Testfälle insgesamt,
- 273 eindeutige Testfälle mindestens einmal erfolgreich,
- 0 Testfälle, die in beiden Ausführungen fehlgeschlagen wären,
- 100 Fälle mit Muster `Failed` im gestörten Lauf → `Passed` im Nachlauf,
- 1 Fall mit Muster `Passed` im Gesamtlauf → `Failed` im Nachlauf.

Damit liegt kein reproduzierbarer E2E-Produktfehler vor, aber ein instabiler/flaky Layout-Test bzw. eine instabile Seitenladebedingung. Der anschließende isolierte Einzeltest des betroffen Falls war erfolgreich:

```text
gesamt: 1
fehlgeschlagen: 0
erfolgreich: 1
übersprungen: 0
Dauer: ca. 10 s
```

Nachweise:

- `test-results/e2e-flaky-rerun.log`
- `test-results/e2e-flaky-rerun/test-results-e2e-flaky-rerun.trx`

E2E-Gesamtbewertung der Inventur: **funktional grüner Ausgangszustand mit dokumentierter Instabilität**. Alle 273 eindeutigen Testfälle waren mindestens einmal erfolgreich; der einzige zusätzlich fehlgeschlagene Fall bestand eine isolierte Wiederholung. Es liegt jedoch kein einzelner ungestörter Vollauf mit 273/273 vor, weil der erste Vollauf durch den Inventarprozess beeinflusst wurde.

### Security-Scan

Befund: **bestanden / keine bekannten anfälligen Pakete**.

Befehl:

```bash
dotnet list FinanceManager.sln package --vulnerable --include-transitive
```

Ergebnis: Für alle Projekte der Solution meldet der Scan keine anfälligen Pakete. Nachweis: `test-results/vulnerable-packages-scan.log`.

## 7. Bewertung der Testlücken für die spätere Umsetzung

1. Es fehlt ein Integrationstest, der die finale normale CSP exakt assertiert (`script-src`/`style-src` ohne unerwünschte Inline-Ausnahmen oder mit gezielter Nonce/Hash-Form).
2. Es fehlt ein HTML-Regressionstest für die normale Surface, der Importmap-/Script-/Style-Artefakte mit der finalen Politik verknüpft.
3. Es fehlt eine automatische Auswertung der Browser-Konsole auf CSP-Verletzungen. Die Infrastruktur sammelt diese Meldungen optional bereits, wertet sie aber nicht aus.
4. Die Browsermatrix ist nur Chromium/Edge; Importmap-/CSP-Verhalten in Firefox/WebKit ist nicht automatisiert abgesichert.
5. E2E läuft in Development ohne HTTPS-Redirection und ohne den produktiven `/Error`-Exceptionhandler. Für Reexecution-/Error-Nachweise ist mindestens ein gezielter Integrationstest mit Production-Hostumgebung oder ein zusätzlicher E2E-Modus nötig.
6. Die Screenshot-Werkzeuge sind nicht Teil der E2E-Pipeline und müssen bei strict CSP separat betrachtet werden.
