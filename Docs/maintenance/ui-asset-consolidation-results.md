# UI-/Asset-Konsolidierung #711 – Umsetzung und Nachweise

Status: Freigegebene Umzüge und Verifikation abgeschlossen. E1/E5 werden ausschließlich für die nachgewiesenen QuickEdit-/Root-JS-Teilbereiche eingeengt. PR gegen staging: https://github.com/martin-stromberg/FinanceManager/pull/716.

- Entscheidungsvorlage v1: https://github.com/martin-stromberg/FinanceManager/issues/711#issuecomment-7872933688; unveränderte lokale Kopie in `ui-asset-consolidation-proposal.md`.
- Freigabe des Repository-Inhabers im Bearbeitungsdialog: „ist freigegeben“. Im Issue dokumentiert: https://github.com/martin-stromberg/FinanceManager/issues/711#issuecomment-7873021982.
- Umsetzungbaseline nach Fast-forward auf staging: `d10478908f161efe8d0cd04c06fad2e2111fd21d`.
- Bei Beginn der Umsetzung war #714 offen, Head `aca8badf4da402200c62b5d15e76811a67227b30`; #701 war die Promotion staging → main. Es gab keine weiteren offenen PRs.
- Zur zunächst unabhängigen Bearbeitung wurde ausschließlich die freigegebene Regelmigration aus #714 übernommen: identische AGENTS.md, Entfernen der alten AGENT-/Copilot-Regeldateien und der AGENTS-Ignore-Zeile sowie dieselben aktuellen Dokumentations-/Razor-Kommentarverweise. K1–K3 wurden zunächst nicht übernommen. E1/E5 blieben bis zum erfolgreichen Nachweis unverändert. Die spätere Integration des gemergten #714 ist unten getrennt dokumentiert.
- Eigenständige ES-Modul-Entscheidung einschließlich Konventionsergänzung: https://github.com/martin-stromberg/FinanceManager/issues/715; lokaler Issue-Text in `javascript-es-modules-issue.md`.

## Freigegebener Umfang

1. QuickEditTable nach Components/StatementDrafts, using und CSS-Pfadkommentar.
2. Klassische auth.js/scroll.js nach wwwroot/js, relative Script-Einbindungen und aktueller Hilfeverweis; Byteinhalt und Ladereihenfolge bleiben erhalten.
3. E1/E5 erst nach erfolgreicher Verifikation ausschließlich für konsolidierte Teile einengen.

Keine CSS-/Ressourcenmigration, Änderungen unter external/ oder neue Strukturautomatisierung. Bestehende Tests/Guards bleiben maßgeblich; kein direkter QuickEdit-bUnit-Test vorhanden.

## Verifikation

Alle folgenden Ergebnisse wurden in diesem Arbeitsbranch selbst ausgeführt und anhand der Logs beziehungsweise TRX-Dateien geprüft. Lokale Rohbelege liegen unter dem ignorierten `artifacts/issue-711/`.

| Prüfung | Befehl / Auswahl | Ergebnis / Beleg |
|---|---|---|
| Solution-Build mit Restore | `dotnet build FinanceManager.sln --nologo -v minimal` | Exit 0, 0 Fehler, 158 Warnungen; `build.log` |
| Unit/bUnit/CSP-/Pfad-Guards | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build -c Debug --results-directory artifacts/issue-711/unit --` mit je `--filter-class '*<Klasse>'` für die zehn unten genannten Klassen sowie `--report-xunit-trx --report-xunit-trx-filename unit.trx` | Exit 0, 94 gesamt / 94 bestanden / 0 fehlgeschlagen / 0 übersprungen; `unit.log`, `unit/unit.trx` |
| Integration | `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-build -c Debug --results-directory artifacts/issue-711/integration --` mit je `--filter-class '*<Klasse>'` für die acht unten genannten Klassen sowie `--report-xunit-trx --report-xunit-trx-filename integration.trx` | Exit 0, 79 gesamt / 79 bestanden / 0 fehlgeschlagen / 0 übersprungen; `integration.log`, `integration/integration.trx` |
| Vollständige E2E-Testentdeckung | `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-build --list-tests` | Exit 0, 321 Fälle; `e2e-discovery.log` |
| Vollständige E2E-Ausführung | `PLAYWRIGHT_ARTIFACTS=1`, `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-build -c Debug --results-directory artifacts/issue-711/e2e -- --report-xunit-trx --report-xunit-trx-filename e2e.trx` | Exit 0, 321 gesamt / 321 bestanden / 0 fehlgeschlagen / 0 übersprungen; 36m 04s; `e2e.log`, `e2e/e2e.trx` |
| Zusätzlicher Root-/PathBase-Asset-Smoke | Temporärer Helfer auf Basis von PlaywrightWebAppFixture und PathBaseWebAppFixture; `dotnet build artifacts/issue-711/asset-smoke/AssetSmoke.csproj --no-restore -p:BuildProjectReferences=false`, danach mit `PLAYWRIGHT_BROWSER_CHANNEL=chromium` `dotnet artifacts/bin/Debug/net11.0/AssetSmoke.dll` | Exit 0; je Root und /finance liefern js/auth.js und js/scroll.js HTTP 200 / text/javascript; relative Auflösung, klassische Scripts und benötigte globale APIs bestätigt, keine erfassten CSP-/404-/Undefined-API-Meldungen. `asset-smoke.log` |

Unit-Testklassen und tatsächliche TRX-Fallzahlen: `GenericCardPageRowsTests` (3), `BackgroundTaskStatusPanelTests` (6), `StatementDraftCardViewModelTests` (21), `StatementDraftEntriesListStatusTextTests` (30), `StatementDraftEntriesListViewModelTests` (4), `ApiClientStatementDraftsBatchUpdateTests` (1), `FmWidthTokensAndPaletteTests` (9), `RazorRootAbsolutePathTests` (6), `CspInlineArtifactGuardTests` (11), `CspNonceTests` (3). Die Summe ist 94. Es gibt weiterhin keinen direkten QuickEdit-bUnit-Test; der Elternrenderer und ViewModels ersetzen nicht die Browserfälle.

Integrations-Testklassen: `CspRenderTests`, `SecurityHeadersTests`, `HelpSecurityMiddlewareTests`, `HelpEndpointAuthorizationIntegrationTests`, `ReconnectModalRenderTests`, `ApiClientAuthTests`, `ApiClientStatementDraftsTests`, `ApiClientStatementDraftValidationTests`.

## Statische Prüfung und Review

- Commit `6ead4cd3`: QuickEdit-Umzug als 100%-Rename, ein using und ein CSS-Pfadkommentar; `6b687982`: beide Scripts als 100%-Renames, zwei relative Einbindungen und ein aktueller Hilfeverweis. Regelmigration separat in `63492d8f`.
- `git hash-object` der drei Zielartefakte stimmt mit `git rev-parse origin/staging:<alter Pfad>` überein: auth `bec1be78bbef4f12ebb47cf72e5ac4458d2f2ac6`, scroll `3d371943813f16a0ba8df03932184d1a9bb10d95`, QuickEdit `98d70213e6d373343153e08843a61379b25c66f5`. Referenz ist die oben genannte staging-Baseline; keine Skript-/Komponentenlogik geändert.
- `git grep -n -E 'FinanceManager\.Web\.Shared\.QuickEdit|Shared/QuickEdit/QuickEditTable|src="(auth|scroll)\.js"' HEAD -- FinanceManager.Web FinanceManager.Tests FinanceManager.Tests.Integration FinanceManager.Tests.E2E`: 0 produktive/verwendete Altverweise. Historische Belege und dokumentierte Ausnahmezeilen sind bewusst separat behandelt.
- `git grep -n -E 'src="/[^/"]' HEAD -- FinanceManager.Web/Components/App.razor`: 0 root-absolute Script-Einbindungen. Die bestehenden RazorRootAbsolutePathTests prüfen zusätzlich sämtliche Razor-Dateien.
- Erzeugtes `FinanceManager.Web.staticwebassets.endpoints.json` enthält `js/auth.js` und `js/scroll.js`. Keine manuelle Manifeständerung.
- `git diff --name-status origin/staging HEAD -- external FinanceManager.Web/Resources FinanceManager.Web/wwwroot/js/financeManager.js`: leer. Unter `wwwroot/css` genau 1 eingefügte / 1 entfernte Kommentarzeile in app.ListDetail.css, keine Styleänderung.
- `git diff --check origin/staging HEAD`: erfolgreich. Commit-Hooks für alle drei Commits erfolgreich. Vollständiger Pre-push-Check erfolgreich: Stub-/Razor-/Enum-/Replacement-Character-Prüfung sowie dotnet format --verify-no-changes --no-restore --severity error; erster Push der drei Commits erfolgreich.

## Browserbelege und Abschluss

QuickEdit-Sichtprüfung: `TestResults/E2E/artifacts/session-20261219-191013-73f6c99f0247479ea2691774cacaf263.png` einzeln geöffnet. QuickEdit-Tabelle, drei persistierte Eingabezeilen und Platzhalter werden gerendert; der breite Tabellen-/Scroll-Fallback entspricht der ausdrücklich beibehaltenen Bestandsstruktur. Kein CSS-Umbau aus diesem Befund abgeleitet.

TRX-Auswertung bestätigt alle 321 entdeckten Fälle als ausgeführt und bestanden, einschließlich AccountsOverview_InfiniteScroll_DoesNotChangeStatisticsTotal, QuickEditValueTakeover/SessionExpiry, Login-/Passwortwechsel-/PathBase-/Reverse-Proxy-Szenarien, CSP-Smoke für Chromium/Firefox/WebKit sowie PersistentDisconnect_ReachesFailedStateWithReloadPrompt. Kein Test wurde herausgefiltert oder übersprungen. Der lange Reconnect-Fall wartet absichtlich ungefähr sechs Minuten auf das Framework-Retry-Budget; eine lokale Async-Diagnose bestätigte diesen regulären Wartezustand. Die Session-Fälle wurden mit ihrer bestehenden realen Tokenlaufzeit ausgeführt. Die Testquellen und ihre Zeitlimits wurden nicht verändert.

Der zusätzliche Asset-Smoke prüft ein sichtbares Loginfeld, die Browser-Auflösung der relativen Script-URLs und Login-/Passwortwechsel-/Authstatus-, Scroll-/Infinite- sowie QuickEdit-applyValues-APIs. base href ist `/` beziehungsweise `/finance/`; beide Dateien liefern jeweils HTTP 200 mit `text/javascript`. Die Aufnahmen unter `artifacts/issue-711/asset-smoke-{root,pathbase}.png` wurden geöffnet; beide Dateien sind byteidentisch (SHA-256 `D4AC9E5D795111944318BAA42CA554B7BD583D92A6F3B64E4D07FF9595F6DBE4`) und zeigen dieselbe sichtbare Loginmaske ohne abgeschnittene Eingaben oder Buttons. Die finale Aufnahme verwendet installiertes Playwright-Chromium; die vollständige E2E-Suite verwendet ihre unveränderten Browseroptionen und enthält insbesondere die expliziten Chromium-/Firefox-/WebKit-Theorien.

Nach den erfolgreichen funktionalen Nachweisen entfällt in E1 ausschließlich Shared/QuickEdit; die Ausnahme für bestehende Pages-Komponenten bleibt bestehen. In E5 entfallen ausschließlich die beiden Root-JS-Dateien; CSS-/Localizer-/Ressourcenverteilung bleibt ausdrücklich dokumentiert. E2–E4/E6–E7 bleiben unverändert. Die Scripts sind weiterhin klassisch; #715 behandelt die technische ES-Modul-Entscheidung und die Konventionsergänzung separat.

Upstream-Abgleich beim ursprünglichen Abschluss: staging stand auf `d10478908f161efe8d0cd04c06fad2e2111fd21d`, #714 war offen bei `aca8badf4da402200c62b5d15e76811a67227b30`. Deshalb wurde dessen Regelmigration zunächst unabhängig übernommen. Der anschließende Merge von #714 und die Konfliktauflösung sind unten dokumentiert. Kein Merge dieses PRs nach staging/main wurde ausgeführt; CI- und menschlicher Review bleiben PR-Gates.

Umgebungsbefunde: Der erste sandbox-interne Build konnte NuGet.Config nicht lesen; der erneute autorisierte Build außerhalb der Sandbox war erfolgreich. Ein zusätzlicher Smoke-Helfer versuchte zunächst einen abhängigen Rebuild während laufender E2E-Webserver und scheiterte am Windows-Dateilock (MSB3027/MSB3021); danach wurde nur der Helfer mit `BuildProjectReferences=false` kompiliert und nach dem Gesamtlauf ausgeführt. Seine Ausgabeverzeichnistiefe wurde an die bestehende Fixture-Auflösung angepasst. Für aussagekräftige Login-Aufnahmen wurde regulär ein Testbenutzer angelegt und vorhandene Blazor-Interaktivitätssynchronisierung genutzt; eine leere Datenbank leitet sonst zur Erstregistrierung um. Ein Screenshot-Zeitlimit wurde ausschließlich im temporären Capture-Helfer angepasst, ohne funktionale Assertions oder bestehende Tests zu ändern. Keine dieser Korrekturen verändert Produktdateien oder die erfolgreiche vollständige E2E-Suite. Der Helfer und Diagnoseausgaben bleiben ignorierte lokale Prüfartefakte, keine neue Strukturautomatisierung.

## Konfliktauflösung nach Merge von #714

Am 19.12.2026 wurde staging nach Merge von #714 (`b8fba1948468e4ae4c6647a6d528f7c752b59f5d`) in den Taskbranch integriert. Vorheriger Task-Head: `3bb547d5151346a62189350993a534070c8d4d59`. Einziger Konflikt war ein Add/Add-Konflikt in AGENTS.md: staging enthielt die ursprünglichen E1/E5-Zeilen, der Taskbranch die bereits verifiziert eingeschränkten Ausnahmen und deren Nachweisabsatz. Die Fassung aus dem Taskbranch wurde nach Vergleich beider Dateien erhalten; alle übrigen Konventionen sind identisch.

Die sieben weiteren übernommenen Dateien stammen unverändert aus staging: Ergänzung der beiden Transcript-Ignore-Einträge, Bootstrap-Dokumentation und die freigegebenen Löschungen K1–K3. Diese Bereinigungen sind damit Bestandteil der neuen Basis, keine zusätzliche Konsolidierung aus #711. Der PR-Diff gegen staging enthält sie nicht erneut.

Prüfung des Integrationsstands: `git diff --cached --name-only 3bb547d5 -- FinanceManager.sln FinanceManager.Application FinanceManager.Domain FinanceManager.Infrastructure FinanceManager.Shared FinanceManager.Web FinanceManager.Tests FinanceManager.Tests.Integration FinanceManager.Tests.E2E` war leer. Die Solution, alle aktiven Produktprojekte sowie Unit-, Integrations- und E2E-Testquellen sind gegenüber dem vollständig verifizierten Stand unverändert. Daher wurde die 321-Fälle-E2E-Suite für diesen reinen Konventions-/Bestandsbereinigungsabgleich nicht wiederholt; die oben dokumentierten Ergebnisse bleiben dem damaligen Lauf zugeordnet.

Frischer Solution-Build nach Integration: `dotnet build FinanceManager.sln --nologo -v minimal`, Exit 0, 0 Fehler / 158 Warnungen; lokaler Beleg `artifacts/issue-711/merge-staging/build.log`. Zusätzlich `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-build -c Debug --results-directory artifacts/issue-711/merge-staging/tests -- --filter-class '*ApiClientBudgetReportUnbudgetedMirrorTests' --report-xunit-trx --report-xunit-trx-filename budget.trx`: Exit 0, 4 gesamt / 4 bestanden / 0 fehlgeschlagen / 0 übersprungen; `budget.log` und `tests/budget.trx` im selben Belegverzeichnis. Kein ungelöster Indexeintrag, keine Konfliktmarker in AGENTS.md; `git diff --cached --check` erfolgreich.
