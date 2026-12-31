# Code-Review — Schritt 5 (openQuantity-Stornokorrektur, Issue #734)

Datum: 2026-12-31
Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-5-openquantity-storno`
Geprüfter Stand: HEAD `fe21119f` (`docs: IIS-Sichtpruefung … nachgeholt`). Der fachliche Implementierungsstand steckt im direkten Vorgänger `29c850c9`; der Vergleich wurde gegen den Schritt-Ausgangsstand `71336f8f` geführt. `git status --short` war vor Erstellung dieses Berichts leer. Hinweis zur Auftragsannahme: Der Stand war entgegen der ursprünglichen Beschreibung bereits committed, nicht uncommittet.

## unbewiesen

- **Produktive Kontrollwerte aus #734** (`STOXX 168,12989`, `MSCI EM 61,30584`, `Xtrackers 0`, `S&P 500 107,86266`): nicht lokal nachgerechnet; laut Referenzdefinition und Schritt-Dokumentation sind sie der späteren produktiven Verifikation vorbehalten.
- **Große Datenbestände:** Die kanonische Auflösung lädt alle Wertpapierpostings eines Benutzers beziehungsweise einer Einzelposition in den Speicher und rechnet danach in-memory (`EffectiveSecurityTransactionService`). Das ist fachlich erforderlich, weil Paare und Gruppen nicht per SQL geraten werden dürfen. Für sehr große Postingzahlen existiert kein Laufzeit-/Speicherbeleg. Für das angenommene Einzelanwender-Datenvolumen ist die lineare Verarbeitung plausibel.
- **Volltest-Suiten:** Ich habe die Vollsuites nicht erneut ausgeführt, sondern die im Feature-Verzeichnis abgelegten finalen TRX-Artefakte gelesen (`4312/4312` Unit, `308/308` Integration, jeweils ohne Fehler) und zusätzlich die unten dokumentierten fokussierten Unit-/Integrationstests selbst ausgeführt.
- **Produktionsparität der Sichtprüfung:** Die nachgeholte IIS-Prüfung belegt Windows/IIS/localhost mit synthetischem Bestand. Linux-/TLS-/Reverse-Proxy-Topologie, echter Dauerbetrieb und produktive Daten sind weiterhin unbewiesen. Eine eigenständige Light-Mode-Aussage existiert nicht, weil die Anwendung laut `test-results.md` die Dark-Stylesheets aktuell unbedingt lädt.
- **SQL-Provider-Vielfalt:** Die EF-Übersetzbarkeit der neuen/veränderten Ladeabfragen ist durch Integrationstests der vorhandenen Provider-Linie plausibilisiert; ein separater SQL-Server-Produktivprofiltest existiert in diesem Repository nicht.

## kaputt

- Keine fachlichen oder Laufzeitdefekte der Implementierung gefunden. Der einzige offene Befund ist eine niedrigschwellige XML-Dokumentationsinkonsistenz (siehe Ergebnis).

## unbekannt

- Keine vertragsrelevanten offenen Unbekannten. Die Darstellung gemischter positiver/negativer Marktwerte in Portfolioanteilen folgt der vorzeichenbehafteten Division `Position / Gesamtmarktwert`; die Referenzdefinition verlangt hierzu keine Sonderbehandlung. Die IIS-Screenshots zeigen dadurch bei negativem Gesamtmarktwert gegenläufige Vorzeichen der Prozentanteile. Das ist mathematisch konsistent zur bestehenden Definition und wird nicht als Befund gewertet.

## Ergebnis

**Ein offener Befund (Schwere niedrig).** Die fachliche Storno-, Mengen-, FIFO-, Phantom-, Report-, MCP- und UI-Umsetzung entspricht nach den unten dokumentierten Prüfungen der Referenzdefinition. Kein kaputter Produktivpfad wurde gefunden.

| # | Befund | Schwere | Korrekturvorschlag | Datei + Zeile |
|---|--------|---------|--------------------|---------------|
| C1 | Die XML-Doku von `ISecurityService.ListAsync` beschreibt `onlyActive` als nullable Drei-Zustände-Logik („false = nur inaktive, null = alle“), obwohl die Signatur ein nicht-nullbarer `bool` ist und die Implementierung bei `false` überhaupt nicht filtert, also alle Wertpapiere zurückgibt. Die Doku wurde in diesem Schritt unmittelbar daneben um die kanonische `OpenQuantity`-Semantik erweitert, die falsche Parametervorgabe blieb stehen. | Niedrig (Vertrags-/Doku-Inkonsistenz, kein Laufzeitdefekt) | Parametertext an die tatsächliche Semantik angleichen, etwa: „`true`: nur aktive; `false`: keine Aktivfilterung/alle Wertpapiere“. | `FinanceManager.Application/Securities/ISecurityService.cs:14`, Signatur `:17`; tatsächliches Verhalten `FinanceManager.Infrastructure/Securities/SecurityService.cs:37-40` |

## Selbst geprüfte Kerninvarianten (mit Fundstellen)

| Invariante | Fundstelle / Bewertung |
|---|---|
| Nur isolierte, vollständig bidirektionale Paare werden eliminiert | `SecurityReversalResolver.cs:149-196`: Elimination nur bei exakt wechselseitiger Verknüpfung und jeweils genau einem verknüpften Gegenüber; zusätzliche ein- oder ausgehende Referenzen verhindern die Elimination. Damit werden Ketten und überlappende Cluster nicht transitiv aufgelöst. |
| Wertkonsistenz ist kein Eliminationskriterium | `SecurityReversalResolver.cs:168-177,205-217`: widersprüchliche, aber strukturell vollständige Paare werden eliminiert und zusätzlich als `CounterpartMismatch` diagnostiziert. Das entspricht Kapitel 2 und Matrix 2/3. |
| Enge vorläufige Ersetzung | `SecurityReversalResolver.cs:207-216`: vorläufiges Original mit Betrag 0 plus nicht vorläufige Gegenbuchung mit Betrag 0 und Menge `null`; Abweichungen fallen auf die reguläre Konsistenzprüfung zurück. Matrixtest 9 bestanden. |
| Reste bleiben wirksam und werden nicht geraten | `SecurityReversalResolver.cs:230-261,326-335`: keine Mengen-/Datums-/Betragssuche nach Gegenstücken, keine Vorzeichenumdeutung, keine Trim-Logik; wirksame Buchungen werden unverändert übernommen. |
| Negative unverknüpfte Buy-Mengen sind Reste | `SecurityReversalResolver.cs:240-247`: nur Buy mit negativer Menge ohne jede Verknüpfung erhält `UnlinkedReversal`; andere unverknüpfte Buchungen bleiben unmarkiert. Matrixtests 6/10/11/12 bestanden. |
| Fehlende/nicht reziproke Verknüpfungen werden unterschieden | `SecurityReversalResolver.cs:251-260,264-277`: `CounterpartMissing` nur, wenn die eigene Referenz ins Leere zeigt; `CounterpartNotLinkedBack` bei nicht korrekt zurückweisender Verknüpfung; reine Cluster/Widersprüche als `CounterpartMismatch`. |
| Gruppenregel für Fee/Tax | `SecurityReversalResolver.cs:284-308`: Fee/Tax wird genau dann gruppeninaktiv, wenn alle vorhandenen Buy/Sell/Dividend-Hauptbuchungen ihrer Gruppe durch vollständige Paare eliminiert wurden. Fee/Tax ohne Hauptbuchung oder ohne Gruppe bleibt wirksam; eigene vollständige Fee/Tax-Paare bleiben Kapitel-2-Fälle. |
| Determinismus | `SecurityReversalResolver.cs:59-63` sortiert nach Datum, Subtyp und Id; `FifoCostBasisCalculator.cs:42-46` und `SecurityValuationHelper.cs:41-46` verwenden dieselbe fachliche Ordnung. Die Report-Diagnose sortiert zusätzlich explizit (`PortfolioAnalysisReportService.cs:205-212`). |
| Kanonische Mengenlogik | `SecurityValuationHelper.cs:38-64`: Buy mit gespeichertem Vorzeichen, Sell mit absolutem Abgang, negative Nettomenge bleibt erhalten; Stichtag ist inklusive kalendertagsbezogen. |
| Phantompositionsregel | `SecurityValuationHelper.cs:61-63` und `FifoCostBasisCalculator.cs:118-128`: positive offene Lots bei nicht-positiver Nettomenge führen zur ausgewiesenen Menge `0`; ohne offene Lots bleibt die negative Menge sichtbar. Matrixtests 6/11/12 und `FifoCostBasisCalculatorTests_PhantomLots` bestanden. |
| Keine positionsbezogene Lot-Korrektur bei positiver Nettomenge | Matrixtest 10 assertiert Nettomenge `20` bei unveränderten Lots `10` und `20`; Implementierung legt negative Buys nicht als Lots an und kürzt keine Lots (`FifoCostBasisCalculator.cs:167-175`). |
| Betragsemantik der Auswertungen | `SecurityCashflowHelper.cs:18-64`: Buy/Fee betragsmäßig, Sell und Dividend mit gespeichertem Vorzeichen, Tax betragsmäßig in Netto-Dividenden. In der Einzelrendite nutzt `BuildIrrCashflows` die gespeicherten Vorzeichen und den vorzeichenbehafteten Terminalwert (`ReturnAnalysisService.cs:1347-1379`); TWR-Cashflows summieren die gespeicherten Sell-/Buy-Beträge (`:1544-1549`). Das ist ausdrücklich die Referenzsemantik, auch wenn inverse Reste dadurch wie Rückflüsse wirken können. |
| Negative Positionen bleiben in Rendite-/Zeitreihen sichtbar | `ReturnAnalysisService.cs:269-287` verwendet das letzte Sell-Datum nur bei exakt `sharesHeld == 0m`; `:498-510` und Portfolio-`GetSeriesYearRange` (`PortfolioAnalysisReportService.cs:464-477`) verwenden `!= 0m` positionsweise statt Verrechnung über das Gesamtdepot. |
| Gemeinsamer Lade- und Filterpfad | `EffectiveSecurityTransactionService.cs:32-83` lädt owner-gefiltert über den Security-Join, optional security-gefiltert, projiziert nur benötigte Felder und ruft je Wertpapier genau den kanonischen Resolver. `SecurityService` nutzt denselben Dienst (`SecurityService.cs:41,52-54,248-253`) statt einer separaten SQL-Summe. |
| Besitzerfilter/Mandantentrennung | Securities (`SecurityService.cs:37-38,70,154,174`), Kategorien (`:45-47`), effektive Postings (`EffectiveSecurityTransactionService.cs:32-44`) und Reportdaten (`PortfolioAnalysisReportService.cs:98-117`) sind owner-scoped. Depotverrechnungskonten werden ebenfalls owner-gefiltert (`PortfolioAnalysisReportService.cs:239-242`). |
| Kein EF-Parallelitätsproblem in `ListAsync` | Der alte Stand führte `MapToDtoAsync`-Tasks per `Task.WhenAll` auf demselben scoped `AppDbContext` parallel aus. Der neue Stand entfernt `Task.WhenAll` vollständig: Kategorien werden einmal gebatcht geladen und die DTOs sequenziell gemappt (`SecurityService.cs:40-56`). Die im Auftrag genannte Parallelitätsgefahr wird durch diese Änderung nicht verschärft, sondern beseitigt. |
| Batching/N+1 | `SecurityService.ListAsync` lädt Wertpapiere, effektive Buchungen und Kategorienamen je einmal (`SecurityService.cs:40-47`); `PortfolioAnalysisReportService.LoadPositionsAsync` lädt Securities, Kategorien, effektive Buchungen und Preise gebündelt (`PortfolioAnalysisReportService.cs:96-124`). Der Resolver selbst ist rein in-memory. |
| Archive-Semantik | `SecurityService.cs:152-164` blockiert positive und negative nicht-nullige kanonische Mengen; Phantompositionen mit ausgewiesener Menge `0` blockieren nicht. Die Referenzdefinition regelt Archivierung nicht; diese Produktentscheidung ist konsistent zur Sichtbarkeitsregel und durch Tests abgesichert. |
| API-Kompatibilität des neuen Felds | `PortfolioDataInconsistencyDto` ergänzt `RemainsEffective` als optionales boolesches Member mit Default `true` (`PortfolioDataInconsistencyDto.cs:22-31`); für JSON ist das additiv und fehlende alte Nutzdaten bleiben deserialisierbar. Der persistierte Reportcache wird zusätzlich versionsinvalidiert. |
| Cache-Schema | `PortfolioAnalysisReportCacheService.cs:18-25` erhöht die Schema-/Berechnungsversion auf `9`; die Trefferbedingung vergleicht exakt (`:50-52`), daher wird jeder ältere Stand als Miss behandelt. Der Versionskommentar nennt die Berechnungsänderung ausdrücklich. |
| Report-Diagnose unterscheidet Wirkungszustände | `PortfolioAnalysisReportService.cs:177-190` gruppiert nach `Kind` und `RemainsEffective`; Phantompositionen werden als positionsbezogene Regel mit `RemainsEffective: true` ausgewiesen. |
| UI zeigt die Referenzunterscheidung | `PortfolioDataQualityNotice.razor:17-24,79-104` unterscheidet wirksame Reste, nicht wirksame anomale Paare und Phantom-/Positionsregel; `:107-110` erzeugt relative Security-Links ohne Root-Absolutbezug. |
| MCP rechnet nicht parallel nach | `FmSecuritiesAnalysisTool.cs:28-34` dokumentiert die kanonische Semantik; `:172-180,196,251` verwendet das bereits im `SecurityDto` gelieferte `OpenQuantity` für Wert und Statistik (`!= 0`), ohne eigene Storno- oder Mengenlogik. |
| Keine Persistenz-/Backuppflicht | Der Schritt-Diff `71336f8f..HEAD` enthält keine Änderungen an `FinanceManager.Domain/` oder Migrationspfaden; damit gibt es keine neuen persistierten Felder, keine EF-Migration und keine Backupschema-Auswirkung. |
| Ressourcen und interne Links | Fokussierter Scan des geänderten Razor-Markups: keine root-absoluten `href`/`src`/`NavigateTo`/`fetch`-Literale. `PortfolioReport_DataQuality_*`: 34 Schlüssel in neutral/de/en mit identischer Schlüsselmenge. |
| IIS-Sichtprüfungsartefakte | Die drei Screenshots wurden selbst gelesen: Diagnosetabelle, Erklärdialog und negativer Breakdown-Text entsprechen den in `test-results.md` beschriebenen Beobachtungen; sichtbar sind nur `SYN-`-Testdaten. |

## Widerlegte oder nicht als Defekt bestätigte Verdachtspunkte

- **`Task.WhenAll` mit EF Core:** Der Parallelitätsverdacht traf den alten, nicht den neuen Code. Der neue Listenpfad ist sequentiell und batcht die zuvor je Element gelesenen Kategorien. Es verbleibt kein paralleler DbContext-Zugriff in diesem Pfad.
- **Cache-Test mit Version `7`:** Der Test ist trotz der älteren geseedeten Version aussagekräftig, weil die Produktivlogik keine „Vorgängerversion“ kennt, sondern exakt auf die aktuelle Konstante `9` prüft. Jede abweichende Version — ob `7` oder `8` — ist ein Miss. Die XML-Zeile ist historisch formuliert, aber kein fachlicher Defekt.
- **Testhelper-Gruppenform:** `SecurityReversalTestData.CreateLinkedPairWithFee` bildet die reale `PostingReversalService`-Form korrekt ab: Die Gegenbuchungen einer atomaren Stornierung teilen sich eine neue gemeinsame GroupId; Originalbuchungen behalten ihre ursprüngliche Gruppe.
- **Gespeicherte Vorzeichen in TWR/IRR:** Die teilweise kontraintuitive Wirkung inverser Reste ist keine Implementierungsabweichung. Die Referenzdefinition verlangt für Einzelrendite-IRR, TWR und Cashflow-Zeitreihe ausdrücklich gespeicherte Vorzeichen.
- **Falsch-positive Matrixtests:** Die kanonischen Matrixtests spiegeln nicht nur Resolver-Internals. Sie ziehen für positionsrelevante Fälle den echten FIFO-Calculator und `SecurityValuationHelper` hinzu und assertieren Nettomenge, offene/verworfene Lots und Phantom-Nullen gegen die Beispiele der Referenzdefinition.
- **Report-`RemainsEffective`:** Auf Resolver-Ebene sind aktive und eliminierte Befunde direkt assertiert; im Portfolio-Report ist der nicht wirksame anomale Paarfall explizit mit `false` assertiert. Aktive Report-Zeilen werden in mehreren Reporttests fachlich erzeugt, aber ihr `true`-Flag nicht jedes Mal erneut assertiert. Da die Aggregation den Gruppenschlüssel unmittelbar durchreicht, ist das eine geringe Testrestlücke, kein Produktivbefund.

## Testqualität

- `SecurityReversalResolverCanonicalMatrixTests` (12/12 bestanden) deckt alle zwölf Referenzbeispiele ab, einschließlich Phantompositionen, negativem Bestand ohne offene Lots, Cluster-Wirksamkeit, historisch positivem Sell und vorläufiger Ersetzung.
- `SecurityValuationHelperTests` (5/5), `FifoCostBasisCalculatorTests_PhantomLots` (3/3) und die übrigen Resolvertests prüfen Mengen-/Phantomsemantik getrennt von der Report-Oberfläche.
- `SecurityServiceOpenQuantityTests` (10/10) decken konsistente Paare, einseitige Reste, unverknüpfte negative Buys, negative Positionen, Phantom-Null, Archivierung und den gebatchten Listenpfad ab. Die Asserts sind fachliche Ergebniswerte, keine Implementierungsspiegel.
- `PortfolioAnalysisReportServiceTests_Reversals` (21/21) enthält starke Gegenproben, insbesondere den breiten Vergleich „storniert + neu gebucht“ gegen „sauber gebucht“ über Struktur, Performance, Cashflow, Risiko, Depotentwicklung, Positionen, Lots und Datenqualität. Das ist kein numerisch eingefrorener Ist-Zustand, sondern ein unabhängig erzeugter Referenzvergleich.
- `PortfolioAnalysisReportCacheServiceTests` (5/5) und `FmSecuritiesAnalysisStatisticsTests` (9/9) decken Cacheinvalidierung beziehungsweise negative/phantomkorrigierte Statistikzählung ab.
- Der selbst ausgeführte Wire-Level-Integrationstest `ToolsCall_SecuritiesAnalysis_UsesCanonicalReversalResolvedOpenQuantity` (1/1) prüft MCP-Protokollverhalten statt nur interner DTO-Werte.

## Selbst ausgeführte Nachweise

Die Tabelle enthält alle verifikationsartigen Kommandos, die ich selbst ausgeführt habe. Reine Lesebefehle zur Quelltextanzeige (`nl`, `sed`, `grep`, `git show` einzelner Dateien) sind keine Testnachweise; ihre Ergebnisse stehen in den Fundstellen oben.

| Befehl / Nachweis | Ergebnis |
|---|---|
| `git status --short` | keine Ausgabe; Arbeitsbaum vor diesem Bericht sauber |
| `git diff --check 71336f8f..HEAD` | Exit 0, keine Whitespace-/Konfliktmarkerfehler |
| `git diff 71336f8f..HEAD --name-only` plus Scan auf `(^|/)Migrations/|FinanceManager\.Domain/` | keine Migrationen, keine Domain-/Persistenzänderungen |
| Python-Scan der geänderten Razor-Datei auf root-absolute `href`/`src`/`NavigateTo`/`fetch` | PASS, 1 Razor-Datei, 0 Treffer |
| Python-Vergleich der `PortfolioReport_DataQuality_*`-Schlüssel in `Pages.resx`, `Pages.de.resx`, `Pages.en.resx` | PASS, je 34 Schlüssel, identische Schlüsselmenge |
| `dotnet build FinanceManager.sln --no-restore -v minimal` | Exit 0, 0 Fehler, 158 bestehende Warnungen; keine Warnung in den geänderten Produktivdateien dieses Schritts |
| `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build --no-restore --filter "FullyQualifiedName~SecurityReversalResolverCanonicalMatrixTests" -v minimal` | 12/12 bestanden |
| gleicher Befehl mit `--filter "FullyQualifiedName~SecurityValuationHelperTests"` | 5/5 bestanden |
| gleicher Befehl mit `--filter "FullyQualifiedName~SecurityServiceOpenQuantityTests"` | 10/10 bestanden |
| gleicher Befehl mit `--filter "FullyQualifiedName~PortfolioAnalysisReportServiceTests_Reversals"` | 21/21 bestanden |
| gleicher Befehl mit `--filter "FullyQualifiedName~PortfolioAnalysisReportCacheServiceTests"` | 5/5 bestanden |
| gleicher Befehl mit `--filter "FullyQualifiedName~FmSecuritiesAnalysisStatisticsTests"` | 9/9 bestanden |
| `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-build --no-restore --filter "FullyQualifiedName~ToolsCall_SecuritiesAnalysis_UsesCanonicalReversalResolvedOpenQuantity" -v minimal` | 1/1 bestanden |
| XML-Auslesen von `inventory/test-results/final/final-unit.trx` und `final-integration.trx` | Artefakte melden 4312/4312 beziehungsweise 308/308 bestanden; von mir nicht als Vollsuite erneut ausgeführt |
| Lesen der drei neuen PNG-Screenshots unter `Docs/screenshots/2026-12-31-step5-*.png` | Inhalte entsprechen den dokumentierten IIS-Beobachtungen; keine produktiven Datensätze sichtbar |

Ein zuvor versuchter kombinierter Filteraufruf mit zwei `FullyQualifiedName~…`-Teilen endete mit xUnit/Microsoft.Testing.Platform-Exitcode 5 ohne Testausführung, weil die Filteroption nur ein Argument akzeptiert. Das war ein Aufruffehler der Review-Seite, kein Produktiv- oder Testdefekt; die betroffenen Suites wurden danach einzeln ausgeführt und bestanden.

## Abschlussbewertung

Die fachliche Implementierung ist belastbar: Ich habe kein Gegenbeispiel gefunden, bei dem ein vollständiges Paar wirksam bleibt, ein Cluster eliminiert wird, ein Rest getrimmt/geraten wird, eine negative Buy-Menge betragsmäßig positiv wird, eine Sell-Menge nicht als Abgang zählt oder eine Phantomposition fälschlich als negative Position dargestellt wird. Die nichtfunktionalen Prüfungen ergaben keine Mandanten-, EF-Parallelitäts-, Migrations-, Backup-, Resx- oder Linkverletzung.

**Ergebnis: offene Befunde — genau ein niedrigschwelliger XML-Dokumentationsbefund (C1); keine offenen fachlichen oder Laufzeitbefunde.**
