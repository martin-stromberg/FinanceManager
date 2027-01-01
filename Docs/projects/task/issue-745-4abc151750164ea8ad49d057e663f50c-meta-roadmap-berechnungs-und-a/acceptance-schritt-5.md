# Abnahmeprüfung Schritt 5: openQuantity-Storno-Korrektur

**Datum:** 2026-12-31  
**Prüfer:** Unabhängiger Prüfagent  
**Quelle der Anforderung:** `Docs/features/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-5-openquantity-storno/requirement.md`, `plan.md` und `test-results.md`  
**Geprüfter Stand:** Branch `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-5-openquantity-storno`, HEAD `fe21119f1673a5dac03436424a1a9b7d49f20676` (`docs: IIS-Sichtpruefung der Datenqualitaetsanzeige nachgeholt`), Implementierungscommit `29c850c91c24eccd4b301836f3fd86ee9b3304a4` mit `Closes #734` im Body.

## unbewiesen

- **Produktive Referenzwerte aus #734:** STOXX `168,12989`, MSCI EM `61,30584`, Xtrackers `0` und die Gegenprobe S&P 500 `107,86266` wurden in dieser Abnahme bewusst nicht als lokale Produktivwerte behauptet. Die Schrittdefinition erklärt sie ausdrücklich zu Kontextwerten der späteren produktiven Verifikation; im Repository liegt kein produktiver Abgleich dieses Laufs vor.
- **Produktiver Realdatenbestand:** Das tatsächliche Gemisch aus vollständigen, anomalen, einseitigen, verketteten und unverknüpften Stornos sowie große produktive Datenmengen und damit reale Laufzeit/Parallelität sind lokal unbewiesen.
- **Produktionsparität:** Selbst ausgeführte Tests liefen unter Windows/.NET 11 mit der Integrationstest-`TestWebApplicationFactory`. Linux-SystemSQLite, IIS-/Reverse-Proxy-Konfiguration und produktive Worker-/Hintergrunddienst-Konkurrenz bleiben der CI- beziehungsweise Produktivumgebung vorbehalten.
- **Browser-E2E:** Die best-effort-E2E-Suite wurde nicht ausgeführt. Die UI-Wertgleichheit ist daher nicht browserautomatisiert, sondern über denselben öffentlichen API-Vertrag, die Wire-Level-Gleichheit der Berechnungswerte und die IIS-Screenshots belegt.

## kaputt

- Keine kaputte oder regressiv veränderte Schrittfunktion festgestellt.
- Kein Befund in den Verbrauchern Position, FIFO, Cashflow, Erträge, Depotbericht, Wertpapieranalyse, Archivierung, öffentlicher API oder MCP.

## unbekannt

- Ob produktive Altbestände zusätzliche, in den synthetischen Tests nicht vorkommende Verknüpfungsformen enthalten, ist ohne den produktiven Datenabgleich unbekannt. Für solche Fälle ist jedoch gerade die verlangte Nicht-Raten-/Diagnose-Semantik implementiert.
- Die langfristige Konsistenz produktiv bereits vorhandener, vor der Cache-Versionserhöhung geschriebener Berichtscaches ist nur insoweit bekannt, als Schemaversion 4 alte Ergebnisse verwirft und ein Wire-Level-Test Neu- und Invalidierungsverhalten prüft.

## Ergebnis

**Anforderung erfüllt – externe Verifikation ausstehend.**

Der lokale Implementierungsumfang erfüllt die Anforderung in allen prüfbaren Punkten. Entscheidend ist, dass nicht nur ein zusätzlicher Resolver existiert, sondern die aktuelle Position, die stichtagsbezogenen Bestände, FIFO, Cashflows, realisierte Ergebnisse, Dividenden, Steuern, Einzelanalyse, Depotbericht, öffentliche API und MCP denselben wirksamen Transaktionsbestand verwenden. Vollständige strikt bidirektionale Paare werden strukturell eliminiert; unvollständige, nicht reziproke oder mehrdeutige Verknüpfungen bleiben wirksam und werden diagnostiziert. Es gibt weder Betrags-/Positionsmatching noch Transitive-Gleichsetzung, Trimmen oder eine Short-Position-Unterstützung. Negative inkonsistente Bestände bleiben sichtbar, Phantompositionen werden positionsseitig als `0` ausgewiesen und die Archivierung wird für jeden von null abweichenden Bestand blockiert.

## Abweichungen

Keine anforderungsrelevante Abweichung festgestellt.

Die zwei im Implementierungsplan dokumentierten Abweichungen sind fachlich unbedenklich:

1. Nur `positionCount` zählt negative Bestände als offene Position; die laut Referenz nicht als Positionsmetriken definierten `securityCount`/`positionVsNoPosition`-Semantiken wurden nicht zusätzlich umgebaut.
2. Der Depotbericht verwendet bei `PhantomPosition` und `GroupPartiallyReversed` weiterhin den positionsweisen Spezialpfad zusätzlich zur kanonischen gemeinsamen Berechnung. Die Wire-Level- und Matrixnachweise zeigen keine abweichende Zähler- oder Positionswirkung.

## Externe Verifikation ausstehend

Die folgenden produktiven oder bereitgestellten Referenzdaten sind im späteren Verifikationsschritt gegen denselben Datenbestand und denselben Stichtag über die produktive Oberfläche beziehungsweise MCP zu bestätigen; Abweichungen müssen fachlich erklärt und akzeptiert werden:

| Position | Erwarteter Wert |
|---|---:|
| STOXX | `168,12989` |
| MSCI EM | `61,30584` |
| Xtrackers | `0` |
| S&P 500 (Gegenprobe ohne Stornobuchungen) | `107,86266` |

Diese Werte sind hier ausdrücklich **nicht** verifiziert und bilden den Grund für den Zusatz „externe Verifikation ausstehend“.

## Verifikationsnachweise

| Prüfbereich | Feststellung | Nachweis |
|---|---|---|
| Prüfstand und Diff | HEAD `fe21119f`; Implementierung `29c850c9`; der tatsächlich verwendete Schritt-5-Vergleichsstand ist `8c8eadfa` → `fe21119f`: 91 Dateien, +2866/−2046. Vor Erstellung dieses Berichts waren im Arbeitsbaum nur die unabhängigen Review-Dokumente `review.md` und `review-code.md` geändert; Produkt- und Testcode waren unverändert. | `git status --porcelain`, `git rev-parse HEAD`, `git diff --stat 8c8eadfa...HEAD` |
| Referenzsemantik Paare | `SecurityReversalResolver` sammelt eingehende und ausgehende Referenzen, prüft strikte Reprozität in beide Richtungen und eliminiert nur isolierte vollständige Paare. Wertanomalien verhindern die Eliminierung nicht, werden aber als nicht wirksame `CounterpartMismatch`-Diagnosen ausgewiesen. | `FinanceManager.Application/Securities/ReturnAnalysis/SecurityReversalResolver.cs:60-190` |
| Kein Raten/Trimmen | Fehlende, einseitige, nicht reziproke oder mehrdeutige Referenzen bleiben wirksam; der Resolver erzeugt genau eine Diagnose je betroffenem Posting und führt keine Betrags-/Mengen- oder Positionszuordnung durch. | `SecurityReversalResolver.cs:230-308`; Referenzdefinition Kapitel 4–6 |
| Unlinked negative Buys | Negative Käufe ohne vollständige Verknüpfung bleiben wirksam und werden als `UnlinkedReversal` diagnostiziert. | `SecurityReversalResolver.cs:285-302`; Matrixtest `SecurityReversalResolverCanonicalMatrixTests.cs:270-283` |
| Gruppenregel | Gebühren/Steuern werden nur dann gruppenbedingt inaktiv, wenn alle Hauptposten ihrer Gruppe als Paar eliminiert wurden; aktive Reste, unverknüpfte Stornos und reine Gebühren-/Steuergruppen bleiben wirksam. | `SecurityReversalResolver.cs:326-335`; `SecurityReversalResolverTests_GroupCompleteness.cs:16-167` |
| Kanonische Matrix | Die Matrixdatei enthält zwölf ausführbare Referenzentscheidungen. Sie rechnet nicht nur Resolver-intern, sondern über Resolver + FIFO + `SecurityValuationHelper` bis zur Positionsmenge. | `SecurityReversalResolverCanonicalMatrixTests.cs:17-349` |
| Positionssemantik | Käufe zählen mit gespeichertem Vorzeichen, Verkäufe betragsmäßig als Abgang; negative Netto-Bestände werden nicht geklemmt. Positive FIFO-Lots bei nicht positivem Netto-Bestand werden als Phantomposition behandelt und positionsseitig als `0` ausgewiesen. | `FifoCostBasisCalculator.cs:39-120,149-178`; `SecurityValuationHelper.cs:18-58`; `SecurityValuationHelperTests.cs:16-82` |
| Stichtagssemantik | `SharesHeldOnDate` filtert wirksame Postings bis einschließlich Stichtag und wendet danach dieselbe Vorzeichen-/Phantomregel an; spätere Korrekturen verbergen keine früher negative Position. | `SecurityValuationHelper.cs:51-58`; `SecurityValuationHelperTests.cs:44-55` |
| Unabhängiger Positionsprobe | Ein temporärer, außerhalb des Repositorys erzeugter Probe-Runner verglich FIFO-`TotalSharesHeld` und `SecurityValuationHelper.PositionQuantity` für 2000 deterministische Zufallsfälle: `mismatches=0`. Weiterhin ergaben eigene Sonden: einseitige Referenzen → beide aktiv/zwei Diagnosen; anomales vollständiges Paar → null aktiv/ein eliminiertes Paar/zwei nicht wirksame Diagnosen; negative Position vor dem Verkaufsstichtag `0`, ab Stichtag `-10`; Phantomfall mit positivem Bestand `10` vor dem späteren negativen Buy und danach `0` trotz positivem offenem Lot. | temporärer Pfad `C:\Users\Martin\AppData\Local\Temp\fm-step5-probe`; Ausgabe `random-position-equivalence: cases=2000 mismatches=0` u. a. |
| Gemeinsame wirksame Basis | `EffectiveSecurityTransactionService` erzwingt den Besitzer über den Join zu `Securities`, lädt Postings einmal je Sicherheitsmenge und ruft ausschließlich den kanonischen Resolver. | `FinanceManager.Infrastructure/Securities/ReturnAnalysis/EffectiveSecurityTransactionService.cs:55-94` |
| Security-API | Liste und Detail bilden `OpenQuantity` über denselben Effective-Service und `SecurityValuationHelper.PositionQuantity`; die Liste batcht die wirksamen Transaktionen statt N+1. | `FinanceManager.Infrastructure/Securities/SecurityService.cs:61-112,241-246,433-439` |
| Archivierung | Das Archivieren prüft denselben kanonischen `OpenQuantity`-Wert und blockiert bei jedem `!= 0m`, also auch bei negativen Inkonsistenzen. | `SecurityService.cs:194-204`; `SecurityServiceOpenQuantityTests` |
| Einzelanalyse | Die Einzel-Renditeanalyse lädt wirksame Postings über `LoadPostingsAsync`; daraus entstehen FIFO, Bestände, Cashflows, Gebühren/Steuern, Dividenden, IRR und TWR. Ein negatives Terminal besteht weiter und wird für IRR nicht auf null normalisiert. | `ReturnAnalysisService.cs:168-174,229-282` |
| Depotbericht | Der Depotbericht lädt wirksame Postings über denselben Service, aggregiert Inkonsistenzen positionsweise und verwendet `Fifo.TotalSharesHeld` für aktuelle Marktwerte sowie `SharesHeldOnDate` für Stichtagswerte. Die heutige Offenpositionsprüfung ist positionsweise `!= 0m` und summiert nicht mehrere Wertpapiere zu null. | `PortfolioAnalysisReportService.cs:182-199,268-270,321-334,383-388,528-532` |
| API/MCP-Wertgleichheit | MCP serialisiert `SecurityDto.OpenQuantity` unverändert und erkennt Positionen über `(OpenQuantity ?? 0m) != 0m`; es existiert keine zweite Storno- oder Clamping-Logik. | `FmSecuritiesAnalysisTool.cs:32-34,185-199,248-324` |
| Wire-Level-API/MCP | `ApiClientSecurityReturnCacheInvalidationTests` prüft an drei HTTP-Zuständen `TotalSharesHeld == OpenQuantity` (veralteter Cache, nach Storno, nach korrigierter Umbuchung). Der echte MCP-`tools/call`-Test zeigt ein eliminiertes Paar (`7` statt `12`), den negativen Wert `-5` und `positionCount=2`. | `FinanceManager.Tests.Integration/ApiClient/ApiClientSecurityReturnCacheInvalidationTests.cs:92-190`; `FinanceManager.Tests.Integration/McpSecuritiesAnalysisTests.cs:490-576` |
| UI-Datenqualität | Die Datenqualitätsanzeige unterscheidet wirksame Reste, eliminierte anomale Paare und gruppeninaktive Gebühren/Steuern über die neue Effect-Spalte; die Erklärungstexte sind lokalisiert und enthalten keine internen IDs oder technischen Fehlertexte. | `PortfolioDataQualityNotice.razor:27-105`; `Pages.de.resx`, `Pages.en.resx`; bUnit-Tests `PortfolioDataQualityNoticeTests` |
| Cache | Das neue DTO-Feld `RemainsEffective` wäre in alten JSON-Caches nicht enthalten; die Cache-Schemaversion wurde deshalb auf 4 erhöht. Integrationstests belegen Cacheverfall/Neuberechnung nach Storno und korrigierter Umbuchung. | `PortfolioAnalysisReportCacheService.cs:21-76`; Wire-Level-Cachetest oben |
| Fokussierte selbst ausgeführte Tests | 40/40 bestanden für Resolver-Matrix, Resolver-Spezialfälle, Valuation-Helper und OpenQuantity-Service; 2/2 bestanden für die fokussierten Integrations-Wire-Tests. | `dotnet test ... --filter "FullyQualifiedName~SecurityReversalResolverCanonicalMatrixTests\|FullyQualifiedName~SecurityReversalResolverTests\|FullyQualifiedName~SecurityValuationHelperTests\|FullyQualifiedName~SecurityServiceOpenQuantityTests"`; `dotnet test FinanceManager.Tests.Integration --filter "FullyQualifiedName~ApiClientSecurityReturnCacheInvalidationTests\|FullyQualifiedName~McpSecuritiesAnalysisTests.ToolsCall_SecuritiesAnalysis_UsesCanonicalReversalResolvedOpenQuantity"` |
| Vollständige Unit-Suite | Selbst ausgeführt und bestanden: 4312/4312, 0 Fehler, 0 übersprungen. | `TestResults/acceptance-step5/acceptance-unit.trx`; `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-restore -v minimal --logger "trx;LogFileName=acceptance-unit.trx" --results-directory TestResults/acceptance-step5` |
| Vollständige Integrationssuite | Selbst ausgeführt und bestanden: 308/308, 0 Fehler, 0 übersprungen, Dauer ca. 7:05. | `TestResults/acceptance-step5/acceptance-integration.trx`; `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-restore -v minimal --logger "trx;LogFileName=acceptance-integration.trx" --results-directory TestResults/acceptance-step5` |
| Statische Analyse | Der exakte CI-Gate-Befehl aus `.github/workflows/staging-ci.yml:93-99` wurde lokal ausgeführt: Exit 0, 41 kuratierte Warnungen, 0 Fehler. Ein vorheriger manueller Aufruf ohne die kuratierten `BL0012/BL0014/BL0016`-Ausnahmen ist nicht als Produktbefund gewertet, sondern als falscher Gate-Aufruf. | `dotnet build FinanceManager.sln -c Debug --no-restore "-p:TreatWarningsAsErrors=true" "-p:WarningsNotAsErrors=xUnit2000%3B...%3BBL0016"` |
| Format | Formatgate bestanden mit Exit 0. | `dotnet format FinanceManager.sln --verify-no-changes --no-restore --severity error` |
| NuGet-Sicherheitsscan | Maschineller Scan der Solution: Exit 0, neun Projekte, null vulnerability entries. | `dotnet list FinanceManager.sln package --vulnerable --include-transitive --format json --output-version 1` |
| Enum-/Architekturregeln | Das neue Enum `SecurityDataInconsistencyKind` ist vollständig in `EnumCoverageTests` erfasst. | `FinanceManager.Tests/Architecture/EnumCoverageTests.cs:697-704` |
| Fachliche Dokumentation | `business-rules.md` beschreibt dieselbe kanonische Basis, Paarstruktur, Anomalie-Diagnose, wirksame Reste, negative Netto-Menge, Phantomregel und Gruppenregel wie die Implementierung. | `Docs/business-rules.md`, Abschnitt „Storno-Auflösung vor der Berechnung (Issue #740/#734)“ |
| API-/MCP-Dokumentation | MCP-Toolbeschreibung und Hilfedokumentation erklären negative `openQuantity`-Werte als Buchungsinkonsistenz statt Short-Exposure, absolute Verkaufsmengen und Phantomposition `0`. | `FmSecuritiesAnalysisTool.cs:28-34`; `Docs/help/mcp-server/api.md`, Tabelle `fm_securities_analysis` |
| Release-/Änderungsdoku | Release Notes, `changes.log` und README benennen die Storno-/OpenQuantity-Korrektur und den Verbraucherschutz. | `Docs/RELEASE_NOTES.md`, `changes.log`, `README.md` |
| Screenshots | Die drei IIS-Screenshots wurden visuell geöffnet. Sie zeigen die Effect-Werte `Bleibt wirksam`, `Nicht wirksam` und `Positionsregel`, den Erklärungsdialog sowie den negativen Bestand `-25` mit Breakdown. Die Daten sind synthetisch (`SYN-…`); keine produktiven Geheimnisse erkennbar. | `Docs/screenshots/2026-12-31-step5-portfolio-data-quality.png`, `…-portfolio-data-quality-explanation.png`, `…-security-negative-breakdown.png` |
| Issue-Entblockung | Der Implementierungscommit enthält im Body `Closes #734`; der Branch wurde ausdrücklich nicht gepusht. Das Closing-Keyword ist damit korrekt, aber die automatische Issue-Schließung erfolgt erst nach Erreichen des Default-Branches. | `git log -1 --format=%B 29c850c9` |

## Hinweise

- **Bekannter, vorhandener TWR-Fehler außerhalb dieses Diffs:** `BuildTwrPeriods` verwendet an `ReturnAnalysisService.cs:1539` für `sharesAtEnd` weiterhin `ComputeSharesHeldOnDate(transactions, start)` statt `end`. Die Stelle wurde geprüft und ist in diesem Diff unverändert; sie ist keine Schritt-5-Regression, bleibt aber als separat zu behandelnder Bestandsfehler relevant.
- **Einziger dokumentierter Code-Review-Befund C1:** Die XML-Dokumentation von `ISecurityService.ListAsync` beschreibt den nicht-nullable Parameter `onlyActive` falsch (`false` angeblich „nur inaktive“, `null` angeblich „alle“); die Implementierung nutzt `false` als „nicht filtern/alle“. Das ist eine vorhandene Dokumentationsinkonsistenz außerhalb der Storno-Positionslogik und kein Laufzeitbefund dieses Schritts.
- **Nachweisqualität der Feature-Artefakte:** Die Feature-Dokumentation nennt an einer Stelle eine nicht im lokalen Objektbestand vorhandene Diff-Basis (`12e3134…`) und das Code-Review zitiert einen nicht vorhandenen Pfad `D:\FinanceManager\scripts\build.ps1`. Diese Artefaktnachweise wurden nicht als ausreichende Grundlage übernommen. Stattdessen wurden die Gates hier mit dem tatsächlichen Schritt-5-Vergleichsstand `8c8eadfa` und dem exakten CI-Befehl aus `.github/workflows/staging-ci.yml` selbst erneut ausgeführt.
- **Review-Prozess:** Der Implementierungscommit dokumentiert zunächst in-process durchgeführte Reviews; im Arbeitsbaum liegen inzwischen ersetzte unabhängige Review-Dokumente vor. Für diese Abnahme wurde ohnehin vollständig unabhängig geprüft.
- Die 41 Build-Warnungen im bestandenen Static-Analysis-Gate sind die im CI-Workflow kuratierten, bereits bekannten NU1510-/BL-/xUnit-Diagnosen. Sie sind nicht durch diesen Diff entstanden.

Diese Abnahme hat keine Produkt-, Test- oder Review-Dateien korrigiert und keinen Commit erstellt. Einziges angelegtes Artefakt ist dieser Abnahmebericht.
