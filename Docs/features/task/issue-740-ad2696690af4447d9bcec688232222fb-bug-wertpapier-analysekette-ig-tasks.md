# Tasks: Storno-Semantik in der Wertpapier-Analysekette (Issue #740)

> **⛔ Implementierungssperre:** Keine Aufgabe beginnen, bevor der Anwender die Implementierung ausdrücklich freigegeben hat.

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Datenmodell | Enum `SecurityDataInconsistencyKind` anlegen | Offen | — |
| 2 | Datenmodell | Record `SecurityPostingSnapshot` anlegen (inkl. `IsPreliminary`) | Offen | — |
| 3 | Datenmodell | Record `SecurityPostingInconsistency` anlegen | Offen | — |
| 4 | Datenmodell | Record `EffectiveSecurityTransactions` anlegen | Offen | — |
| 5 | Datenmodell | Record `PortfolioEliminatedReversalCountDto` anlegen | Offen | — |
| 6 | Datenmodell | Record `PortfolioDataInconsistencyDto` anlegen | Offen | — |
| 7 | Datenmodell | Record `PortfolioDataQualityDto` anlegen | Offen | — |
| 8 | Datenmodell | `PortfolioAnalysisReportDto` um `DataQuality` erweitern | Offen | — |
| 9 | Datenmodell | `PortfolioCashflowDto.DividendsCurrentYear` in `NetDividendsCurrentYear` umbenennen | Offen | — |
| 10 | Datenmodell | `FifoCostBasisResult` um `DiscardedLots` und `HasPhantomLots` erweitern | Offen | — |
| 11 | Logik | `SecurityReversalResolver`: reguläre Storno-Paare eliminieren und zählen | Offen | — |
| 12 | Logik | `SecurityReversalResolver`: Kriterium für ersetzte vorläufige Buchungen umsetzen (Plan: „Designentscheidungen", Paarkriterien) | Offen | — |
| 13 | Logik | `SecurityReversalResolver`: verknüpfte Reste samt referenziertem Gegenstück ausschließen (Plan: „Storno-Regel anwenden", Schritt 2) | Offen | — |
| 14 | Logik | `SecurityReversalResolver`: unverknüpfte Storno-Käufe einem Kauf am oder vor dem Stornodatum zuordnen (Plan: „Storno-Regel anwenden", Schritte 3 und 4) | Offen | — |
| 15 | Logik | `SecurityReversalResolver`: Bestand je Buchungstag abgleichen, offene Stücke kürzen oder Käufe ausschließen (Plan: Schritt 5) | Offen | — |
| 16 | Logik | `SecurityReversalResolver`: noch offene Stornomenge einem späteren Kauf zuordnen und Bestandsabgleich neu starten (Plan: Schritt 6) | Offen | — |
| 17 | Logik | `SecurityReversalResolver`: Gebühren/Steuern entfallener Gruppen mit mindestens einer Hauptbuchung ausschließen (Plan: Schritt 7) | Offen | — |
| 18 | Logik | `SecurityCashflowHelper` implementieren | Offen | — |
| 19 | Logik | Phantomprüfung in `FifoCostBasisCalculator.Calculate` ergänzen | Offen | — |
| 20 | Logik | Interface `IEffectiveSecurityTransactionService` anlegen | Offen | — |
| 21 | Logik | `EffectiveSecurityTransactionService` implementieren | Offen | — |
| 22 | Logik | Ladedienst in `ServiceCollectionExtensions` registrieren | Offen | — |
| 23 | Logik | `ReturnAnalysisService.LoadPostingsAsync` auf den Ladedienst umstellen | Offen | — |
| 24 | Logik | Cashflow- und Dividendenregeln in `ReturnAnalysisService` durch `SecurityCashflowHelper` ersetzen | Offen | — |
| 25 | Logik | `PortfolioAnalysisReportService.LoadPositionsAsync` auf den Ladedienst umstellen | Offen | — |
| 26 | Logik | `LoadDepotCashBalanceAsync` auf Gruppen aktiver Buchungen beschränken | Offen | — |
| 27 | Logik | `ExternalCashflowInPeriod` auf `SecurityCashflowHelper` umstellen | Offen | — |
| 28 | Logik | `BuildCashflow` auf Netto-Dividenden und `SecurityCashflowHelper` umstellen | Offen | — |
| 29 | Logik | `BuildDepotDevelopment` auf `SecurityCashflowHelper` umstellen | Offen | — |
| 30 | Logik | `BuildDataQuality` ergänzen | Offen | — |
| 31 | Cache | `CacheSchemaVersion` auf `"8"` anheben und Kommentar ergänzen | Offen | — |
| 32 | UI | Dividendentexte in `Pages.de.resx`, `Pages.en.resx` und `Pages.resx` auf netto ändern | Offen | — |
| 33 | UI | Schlüssel `PortfolioReport_DataQuality_*` in `Pages.de.resx`, `Pages.en.resx` und `Pages.resx` ergänzen, inkl. der drei Erläuterungstexte im Wortlaut des Plans | Offen | — |
| 34 | UI | `PortfolioCashflowCard.razor` auf `NetDividendsCurrentYear` umstellen | Offen | — |
| 35 | UI | Komponente `PortfolioDataQualityNotice.razor` anlegen | Offen | — |
| 36 | UI | Hinweis in `PortfolioAnalysisReportPage.razor` einbinden | Offen | — |
| 37 | UI | Styles in `app.PortfolioReport.css` ergänzen | Offen | — |
| 38 | UI | Dark-Styles in `theme.Dark.PortfolioReport.css` ergänzen | Offen | — |
| 39 | Tests | Testhilfe `SecurityReversalTestData` anlegen (reguläre Paare, ersetzte vorläufige Buchungen, defekte Varianten) | Offen | — |
| 40 | Tests | Reproduzierenden Regressionstest `GetPortfolioAnalysisReportAsync_ShouldEqualReportWithoutFaultyBuy_WhenBuyWasReversedAndRebooked` schreiben (vor dem Fix rot) | Offen | — |
| 41 | Tests | Test: Verkauf nach storniertem Kauf | Offen | — |
| 42 | Tests | Test: stornierter Verkauf | Offen | — |
| 43 | Tests | Test: stornierte Dividendengruppe mit Steuer | Offen | — |
| 44 | Tests | Test: Netto-Kachel gleich Depotentwicklung | Offen | — |
| 45 | Tests | Test: Liquiditätsquote ohne Konto stornierter Gruppen | Offen | — |
| 46 | Tests | Test: Xtrackers-Muster mit abweichenden Vorzeichen | Offen | — |
| 47 | Tests | Test: konsistente Xtrackers-Kette ohne Position und ohne Warnung (T3) | Offen | — |
| 48 | Tests | Test: nur der Storno ist verknüpft (T1) | Offen | — |
| 49 | Tests | Test: nur das Original ist markiert (T1) | Offen | — |
| 50 | Tests | Test: unverknüpfter negativer Kauf mit Gebühr (T1) | Offen | — |
| 51 | Tests | Test: unverknüpfte Korrekturkette behält nur das Lot der Neubuchung, auch bei zwei Fehlkäufen mit gemeinsamer Neubuchung (T1) | Offen | — |
| 52 | Tests | Test: ersetzter vorläufiger Kauf zählt einmal und ohne Warnung (T2) | Offen | — |
| 53 | Tests | Test: Phantomposition im Bericht mit Anzahl und Zeitraum | Offen | — |
| 54 | Tests | Test: unverknüpfter Teilstorno mit nachfolgendem Verkauf im Bericht (Gegenbeispiel a) | Offen | — |
| 55 | Tests | Test: Verkauf vor unverknüpftem Storno mit späterem Kauf im Bericht (Gegenbeispiel b) | Offen | — |
| 56 | Tests | Theory: Soll-Bestände STOXX 168,12989 und MSCI EM 61,30584 | Offen | — |
| 57 | Tests | `SecurityReversalResolverTests_ConsistentPairs` schreiben | Offen | — |
| 58 | Tests | `SecurityReversalResolverTests_PreliminaryReplacement` (T2) schreiben | Offen | — |
| 59 | Tests | `SecurityReversalResolverTests_LinkedRemnants` (T1) schreiben | Offen | — |
| 60 | Tests | `SecurityReversalResolverTests_UnlinkedReversals` (T1) schreiben, inkl. der zwei Fälle mit früherem Verkauf (Neubuchung mit ursprünglichem Datum, Neubuchung am Korrekturtag) | Offen | — |
| 61 | Tests | Resolver-Test: späterer exakt passender Kauf bleibt aktiv, wenn frühere Käufe den Storno decken (`Resolve_ShouldKeepLaterExactBuy_WhenEarlierBuysCoverReversal`) | Offen | — |
| 62 | Tests | Resolver-Test: späterer exakt passender Kauf wird bei offener Stornomenge zugeordnet, inkl. `SharesHeldOnDate` in der Zwischenzeit; XML-Kommentar kennzeichnet die abweichenden Werte als bekannte Grenze (`Resolve_ShouldMatchLaterExactBuy_WhenReversalStaysOpen`) | Offen | — |
| 63 | Tests | Resolver-Test: mehrere offene Stornos werden nacheinander zugeordnet, inkl. `SharesHeldOnDate` an T2, T3 und T4; XML-Kommentar kennzeichnet die abweichenden Werte als bekannte Grenze (`Resolve_ShouldMatchEachReversalOnce_WhenSeveralReversalsStayOpen`) | Offen | — |
| 64 | Tests | Resolver-Test: Restgrenze bei teilweise verrechnetem Storno; XML-Kommentar nennt den tatsächlichen Bestand und das tatsächliche Kapital (`Resolve_ShouldKeepCurrentHolding_WhenPartlyOffsetReversalMatchesLaterBuy`) | Offen | — |
| 65 | Tests | Resolver-Test: exakt gleich große Neubuchung am Stornotag (`Resolve_ShouldMatchSameDayBuy_WhenQuantityIsExact`) | Offen | — |
| 66 | Tests | `SecurityReversalResolverTests_ControlBalance` schreiben (Gegenbeispiele a und b, exakter und offener Storno gemischt, Zusicherung je Buchungstag, ungekürzter Kauf bei positivem Kontrollbestand als bekannte Grenze mit den tatsächlichen Werten im XML-Kommentar) | Offen | — |
| 67 | Tests | `SecurityReversalResolverTests_GroupCompleteness` schreiben | Offen | — |
| 68 | Tests | `SecurityCashflowHelperTests` schreiben | Offen | — |
| 69 | Tests | `FifoCostBasisCalculatorTests_PhantomLots` schreiben | Offen | — |
| 70 | Tests | `EffectiveSecurityTransactionServiceTests` schreiben | Offen | — |
| 71 | Tests | `ReturnAnalysisServiceTests_Reversals`: Äquivalenztests inkl. KPI-Aufschlüsselung schreiben | Offen | — |
| 72 | Tests | Test: Brutto- und Netto-Jahresdividenden bei stornierter Dividende in der Einzelanalyse (T6) | Offen | — |
| 73 | Tests | Test: Dividendenrendite (brutto) bei stornierter Dividende in der Einzelanalyse (T6) | Offen | — |
| 74 | Tests | Test: einseitiger Storno in der Einzelanalyse (T1) | Offen | — |
| 75 | Tests | `SecurityAnalysisConsistencyTests` schreiben | Offen | — |
| 76 | Tests | Cache-Test für Einträge der Version `"7"` schreiben | Offen | — |
| 77 | Tests | `EnumCoverageTests` um `SecurityDataInconsistencyKind` ergänzen | Offen | — |
| 78 | Tests | `PortfolioDataQualityNoticeTests`: Zustände und relativen Link schreiben | Offen | — |
| 79 | Tests | `PortfolioDataQualityNoticeTests`: exakten Text, Anzahl und Zeitraum der reinen Phantommeldung sowie passende Erläuterungen je Art prüfen | Offen | — |
| 80 | Tests | Integrationstest `AnalysisReport_ShouldExcludeBuy_WhenReversedThroughApi` in `PortfolioReversalReportTests` schreiben | Offen | — |
| 81 | Tests | Integrationstest `AnalysisReport_ShouldCountBuyOnce_WhenPreliminaryBuyWasReplacedByStatement` schreiben (T2) | Offen | — |
| 82 | Tests | Konstruktoraufrufe in den bestehenden Portfolio-Servicetests anpassen | Offen | — |
| 83 | Tests | Konstruktoraufrufe in `ReturnAnalysisServiceTests` anpassen | Offen | — |
| 84 | Tests | DTO-Erzeugung in Controller-, Cache- und ViewModel-Tests anpassen | Offen | — |
| 85 | E2E-Tests | `SecurityReversalSeedHelper` anlegen: `SeedSecurityReversalGroupAsync` übernehmen, wählbares Datum, optionalen Kurs und weitere Szenarien ergänzen (T7) | Offen | — |
| 86 | E2E-Tests | `PostingReversalPlaywrightTests` auf `SecurityReversalSeedHelper` umstellen (T7) | Offen | — |
| 87 | E2E-Tests | `ReversedBuy_ShouldDisappearFromReport_WhenReversedInUi` schreiben | Offen | — |
| 88 | E2E-Tests | `Report_ShouldShowOnlyRebookedPosition_WhenCorrectionChainExists` schreiben | Offen | — |
| 89 | E2E-Tests | `Report_ShouldShowWarningWithoutPosition_WhenReversalIsInconsistent` inkl. BoundingBox-Prüfung schreiben | Offen | — |
| 90 | E2E-Tests | `CashflowTile_ShouldShowNetDividends_WhenTaxWasBooked` schreiben | Offen | — |
| 91 | E2E-Tests | `SecurityPerformance_ShouldMatchReportHolding_WhenCorrectionChainExists` schreiben | Offen | — |
| 92 | E2E-Tests | `Report_ShouldIgnoreStoredReport_WhenCalculatedByPreviousVersion` schreiben | Offen | — |
| 93 | E2E-Tests | `CashflowTile_ShouldIgnoreReversedDividend_WhenDividendGroupWasReversed` schreiben (T4) | Offen | — |
| 94 | E2E-Tests | `CashflowTile_ShouldShowRealizedGainOfActiveLots_WhenSellFollowsReversedBuy` schreiben (T5) | Offen | — |
| 95 | E2E-Tests | `Report_ShouldShowBuyOnceWithoutWarning_WhenPreliminaryBuyWasReplaced` schreiben (T2) | Offen | — |
