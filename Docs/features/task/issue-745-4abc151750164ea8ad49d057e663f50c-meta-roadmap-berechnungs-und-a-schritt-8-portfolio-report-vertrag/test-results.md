# Testergebnisse — Schritt 8 (MCP-Portfoliobericht, Issue #742)

Datum: 2027-01-01
Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-8-portfolio-report-vertrag`
Arbeitsstand: finaler Feature-Stand oberhalb des Planungscommits `5edef72f`

## Gesamtergebnis

**Die für Schritt 8 relevanten Unit-, Integrations-, Vertrags-, Format-, Build- und Security-Nachweise sind grün.** Die vollständige Unit-/Komponenten-/Guard-Suite ist **4361/4361 grün**, die vollständige Integrationssuite **309/309 grün**. Der neue Integrationstest belegt auf der echten produktiven `/mcp`-Strecke, dass `fm_portfolio_analysis_report` weder in `tools/list` erscheint noch über `tools/call` aufrufbar ist und stattdessen `Err_Mcp_UnknownTool` liefert.

Ein E2E-/Browser- oder IIS-Nachweis ist in diesem Schritt nicht erforderlich: Es gibt keine UI-Änderung, keine produktive MCP-Aktivierung und damit bewusst keine positive Browser-/Endbenutzerinteraktion. Der verbindliche positive End-to-end-Nachweis des aktivierten Tools bleibt Schritt 9 vorbehalten.

## Automatisierte Suites

| Suite / Lauf | Ergebnis | Artefakte | Einordnung |
|---|---:|---|---|
| Unit-/Komponenten-/Guardtests vollständig | **4361/4361 grün**, 0 fehlgeschlagen, 0 übersprungen, Exit 0, 3m53s | `inventory/test-results/final/final-unit.trx`, `unit-final.exit`, `unit-final.txt` | Endgültig grün |
| Integrationstests vollständig | **309/309 grün**, 0 fehlgeschlagen, 0 übersprungen, Exit 0, 9m48s | `inventory/test-results/final/final-integration.trx`, `integration-final.exit`, `integration-final-tail.txt` | Endgültig grün |
| Publication-Integrationstest `PortfolioAnalysisReport_IsNotListedOrCallable_BeforeActivation` | **Passed** im vollständigen Integrationslauf | `inventory/test-results/final/final-integration.trx`; maschineller Scan in `review/nonfunctional-scan.txt` | Belegt keine `tools/list`-Sichtbarkeit und `Err_Mcp_UnknownTool` bei `tools/call` |
| Node-/Workflow-/Playwright-Guards | **54/54 grün**, Exit 0 | `inventory/test-results/npm-guard-tests.txt`, `npm-guard-tests.exit` | Unverändert grün |

## Neue/erweiterte Testabdeckung im fachlichen Fokus

| Bereich | Abdeckung |
|---|---|
| Direkte Handler-/Projektionstests | 19 Fälle/Ausprägungen in `FmPortfolioAnalysisReportToolTests`: Descriptor, Vollbericht, Bereichsauswahl, kanonische Reihenfolge, Cache-/Refresh-Metadaten, Force-Refresh-Delegation, sechs invalide Argumente, fail-closed-Vollsicht inklusive OR-Semantik, Empty-Depot, explizites `ValuationDate`, vollständige FIFO-Lots |
| Cachepfad | 9 Fälle/Ausprägungen in `PortfolioAnalysisReportCacheServiceTests`, darunter alte Schemaversionen `"7"`, `"9"`, `"10"` als Cache-Miss sowie Cachehit, erzwungene Neuberechnung und Wiederverwendung des gemeinsam aktualisierten Eintrags |
| Produktive Nichtveröffentlichung | 1 Integrationstest in `McpPortfolioAnalysisReportPublicationTests` gegen die echte Webanwendung |
| Kalenderstabilität | Die vier Jahreswechsel-/Kalenderfehler wurden als Testdatenprobleme korrigiert; aktuelle UTC-Kalendertage bzw. konsistente Buchungs-/Kursdaten ersetzen zukünftige feste oder ins Vorjahr fallende relative Daten |

## CI-Profil lokal repliziert

| Prüfung | Ergebnis | Artefakt |
|---|---|---|
| Restore `dotnet restore FinanceManager.sln` | Exit 0; nur bekannte NU1510-Hinweise | `inventory/test-results/restore-final.txt`, `restore-final.exit` |
| Static analysis / warnings-as-errors mit der `pr-staging-ci.yml`-Ausnahmeliste (`xUnit2000;2009;2012;2013;2029;2031;1031`, `NU1510`, `BL0005;BL0012;BL0014;BL0016`) | **Exit 0, 0 Fehler**; 158 ausschließlich freigegebene Bestandswarnungen | `inventory/test-results/build-warnings-as-errors-tail.txt`, `build-warnings-as-errors.exit` |
| `dotnet format FinanceManager.sln --verify-no-changes --no-restore --severity error` | **Exit 0**; nur harmlose Arbeitsbereich-Warnung | `inventory/test-results/format-final.txt`, `format-final.exit` |
| NuGet-Sicherheitsscan `dotnet list FinanceManager.sln package --vulnerable --include-transitive --format json --output-version 1` | **Exit 0, 9 Projekte, 0 Vulnerability-Einträge, stderr leer** | `inventory/test-results/nuget-vulnerability-scan.json`, `nuget-vulnerability-scan-summary.txt`, `nuget-scan.exit` |
| `git diff --check` | **Exit 0**; nur CRLF-Hinweise, keine Whitespace-/Konfliktmarkerfehler | `inventory/test-results/git-diff-check.log`, `git-diff-check.exit` |

## Coverage

Die Cobertura-Datei des vollständigen Unit-Laufs liegt als `FinanceManager.Tests/TestResults/final-step8/coverage.cobertura.xml` im Build-Ausgabebereich; wegen ihrer Größe wird sie nicht in das Feature-Verzeichnis kopiert. Die kuratierte Zusammenfassung ist versioniert:

- Artefakt: `inventory/test-results/coverage-summary.txt`
- Gesamt-Line-Coverage: **86,3 %**
- Gesamt-Branch-Coverage: **61,9 %**
- CI-Schwelle 70 % Line-Coverage: **bestanden** bereits auf Basis der Unit-Coverage; eine zusätzlich gemergte Integrationscoverage kann die Vereinigungsmenge nicht senken.
- Relevante Kerndateien: `McpPortfolioAnalysisReportProjection` 100 % Line-Coverage, `PortfolioAnalysisReportCacheResult` 100 %, die zentralen Cache-Service-Pfade ca. 96–100 %, der MCP-Tool-Handler ca. 90 %+; Details siehe `coverage-summary.txt`.

Der lokale Integrationslauf wurde ohne zusätzliche Coverage-Instrumentierung ausgeführt. Das ist eine dokumentierte Abweichung von der exakten CI-Kommandozeile, aber keine Lücke im funktionalen Nachweis: Alle 309 Integrationstests liefen vollständig, und das Coverage-Gate ist durch die vollständige Unit-Coverage unabhängig erfüllt.

## Nicht erforderliche Nachweisarten

| Nachweis | Begründung |
|---|---|
| E2E-/Browser-Suite | Kein UI-Anteil; keine neue sichtbare Benutzerinteraktion. Der vorbereitete MCP-Vertrag ist produktiv nicht aktivierbar. |
| IIS-Abnahme / Migrationstest | Keine EF-Migration, keine Schemaänderung, keine Veränderung des Hosting-/Startup-Verhaltens. |
| Screenshots / mobile Sichtprüfung | Keine visuelle Änderung. |
| Backup-/Restore-Fokustest | Kein neues persistiertes Benutzerdatenfeld; die Cachezeile ist kein Backup-Benutzerdatenbestand. |

## Umgebungssnapshot

Maschinell erfasst in `inventory/test-results/environment-snapshot.txt`:

- Windows: `Microsoft Windows NT 10.0.26300.0`
- .NET SDK: `11.0.101` (einzige installierte SDK-Zeile)
- Node.js: `v24.15.0`
- npm: `11.10.0`
- Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-8-portfolio-report-vertrag`
- Ausgangspunkt vor dem Abschlusscommit: Planungscommit `5edef72f6abf3e46fc48d4abdcf06afa125e6924`
- Verbindliche externe Umgebungsbeschreibung: `Y:\Development\Entwicklungsumgebung\FinanceManager.md`, **Stand r2**; der Inhalt wird nicht in das Repository kopiert.

Hinweis: Die lokalen Node-Guards liefen auf Node 24 erfolgreich. CI verwendet Node 26; die Guard-Suite ist eine reine Node-Prüfung und hatte hier keine versionsbedingte Abweichung.

## unbewiesen

- Positive produktive `tools/call`-Ausgabe des registrierten Tools: bewusst unbewiesen und in diesem Schritt verboten; Schritt 9.
- Laufzeitverhalten bei sehr großen Depots/externer Providerlatenz während `forceRefresh`: nicht lastgetestet; keine neue Finanzmathematik eingeführt.
- Exakt gemergte CI-Coverage aus Unit plus Integration: nicht erzeugt; funktionale Suites und das 70-%-Coverage-Gate sind dennoch nachgewiesen.

## kaputt

- Keine bekannten kaputten Produktivpfade oder offenen Testfehler.

## unbekannt / abschlussrelevante Präzisierung

- Die gemeinsame Cache-Schemaversion wurde von `"10"` auf `"11"` erhöht, damit alte, technisch noch gültige Cachepayloads ohne das neue verbindliche `ValuationDate` nicht ausgeliefert werden. Das ist keine MCP-eigene Cacheversion und keine Umgehung des gemeinsamen Cachepfads, aber eine bewusste Präzisierung der ursprünglichen Scope-Formulierung „bestehende Schemaversion 10“. Die Erhöhung ist in `review.md`, `review-code.md`, den Release Notes und der Fachdokumentation transparent dokumentiert.
- Keine weiteren unbekannten Punkte.

## Artefaktnachweis

Die kuratierten Testartefakte liegen unter `inventory/test-results/`. `.log`-Dateien sind repositoryweit durch `.gitignore` ausgenommen; im Commit werden die maschinellen Nachweise (`.trx`, `.exit`, `.json`) sowie die lesbaren `.txt`-Kurzartefakte aufgenommen. Die vollständigen lokalen Logs bleiben im Feature-Arbeitsstand zur Prüfung vorhanden, werden aber nicht versioniert.

## Korrekturrunde 1 — Abweichung A1 (Dokumentationskorrektur, keine Code-Änderung)

Auslöser: Die unabhängige Abnahme bestätigte, dass `Docs/help/mcp-server/api.md` die Bereichsfeldnamen von `structure`/`cashflow`/`depotDevelopment` des vorbereiteten `fm_portfolio_analysis_report`-Vertrags ohne `Eur`-Suffix dokumentierte und explizit behauptete, die Feldnamen erhielten „kein zusätzliches `Eur`-Suffix" — die implementierte und getestete Projektion vergibt dagegen durchgehend `Eur`-Suffixe. Projektleiter-Entscheid: Die implementierte Konvention ist verbindlich; die Dokumentation wird an die Implementierung angeglichen.

Geänderte Dokumentationsartefakte (keine Code-Änderung):

| Datei | Korrektur |
|---|---|
| `Docs/help/mcp-server/api.md` | Bereichsfelder auf die implementierten Namen korrigiert (`totalMarketValueEur`, `investedCapitalEur`, `unrealizedGainLossEur`, `valueEur`, `marketValueEur`, `costPerUnitEur`, `totalCostEur`, `netDepositsCurrentYearEur`, `netDividendsCurrentYearEur`, `realizedGainsCurrentYearEur`, `liquidityCashBalanceEur`, `liquidityTotalMarketValueEur`, `yearStartValueEur`, `yearEndValueEur`, `netDividendsEur`, `cumulativeInvestedCapitalEur`, `netFlowEur`); die falsche „kein Eur-Suffix"-Behauptung durch die verbindliche Namensregel ersetzt (EUR-Betragsfelder tragen das `Eur`-Suffix; native Werte nur in `fxQuality`, ausdrücklich als nativ gekennzeichnet). |
| `Docs/planung/mcp-integration/scope-und-toolkatalog.md` | Verbindliche `Eur`-Suffix-Regel am Vertragsabschnitt ergänzt (der Katalog nannte die Bereichsfeldnamen nicht einzeln, war aber ohne die Regel unvollständig). |
| `review.md`, `review-code.md` (dieses Verzeichnis) | Korrekturvermerke an den damals falschen Feststellungen (F2) angebracht; der historische Wortlaut bleibt als Prozessbeleg erhalten. |

Geprüft und nicht betroffen: `Docs/help/mcp-server/business-rules.md` (dortige `totalMarketValue`/`marketValue`-Nennungen gehören zu `fm_securities_analysis`, nicht zum Report-Vertrag), `requirement.md`/`plan.md` (enthalten nur korrekte `fxQuality`-Feldnamen).

Konsistenzprobe (maschinell, Stichproben): Alle 17 implementierten EUR-Betragsfeldnamen sowie die nicht monetären Feldnamen (`liquidityRatio`, `percentage`, `purchaseDate`, `quantity`, `timeWeightedReturn`, `ytdReturn`) wurden aus `McpPortfolioAnalysisReportProjection.cs` extrahiert und in der korrigierten `api.md` exakt wiedergefunden; im Vertragsabschnitt verbleibt kein unsuffizierter Betragsfeldname und keine „kein Eur-Suffix"-Behauptung. Da keine Code-Änderung erfolgte, bleiben die obigen Suite-Ergebnisse (Unit 4361/4361, Integration 309/309) unverändert gültig; die dokumentierten Feldnamen entsprechen exakt denen, die die grünen Handler-/Projektionstests (`FmPortfolioAnalysisReportToolTests`) assertieren.
