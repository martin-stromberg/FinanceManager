# Inventardetail: bestehende Implementierung der Wertpapier-Storno- und Positionspfade

## Zentrale Befunde

1. `SecurityService` berechnet `OpenQuantity` derzeit unabhängig vom #740-Pfad direkt in SQL:
   - `ListAsync`: `FinanceManager.Infrastructure/Securities/SecurityService.cs:35-48`
   - `ComputeOpenQuantityAsync`: `SecurityService.cs:238-244`
   - Die Formel multipliziert Buy mit `+1`, Sell mit `-1` und zusätzlich jede negative gespeicherte Menge mit `-1`. Dadurch wird eine negative Buy-Menge betragsmäßig positiv — genau der #734-Fehler.
   - Verknüpfungen (`ReversedByPostingId`, `ReversalForPostingId`) werden überhaupt nicht ausgewertet.
2. Die Archivierungsprüfung verwendet denselben falschen Wert und blockiert nur bei `openQuantity > 0` (`SecurityService.cs:150-155`). Eine negative Inkonsistenzmenge würde als archivierbar behandelt.
3. Der gemeinsame effektive Pfad existiert bereits:
   - Vertrag `FinanceManager.Application/Securities/ReturnAnalysis/IEffectiveSecurityTransactionService.cs`
   - Implementierung `FinanceManager.Infrastructure/Securities/ReturnAnalysis/EffectiveSecurityTransactionService.cs`
   - DI-Registrierung `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs:189`
   - Die Implementierung lädt owner-scharf alle Security-Postings inklusive beider Storno-Referenzen und ruft je Wertpapier `SecurityReversalResolver.Resolve`.
4. `SecurityReversalResolver` ist noch die #740-Baseline und widerspricht der kanonischen Zielsemantik:
   - anomale Paare werden nicht eliminiert, sondern ausgeschlossen (`SecurityReversalResolver.cs:75-168`),
   - verknüpfte Reste werden ausgeschlossen (`118-168`),
   - unverknüpfte negative Buy-Mengen werden über exakte Menge, Betrag und Datum Käufen zugeordnet (`174-272`),
   - eine Kontrollsalden-/Trim-Logik kürzt oder entfernt Käufe (`278-486`),
   - gruppierte Gebühren/Steuern werden auch dann ausgeschlossen, wenn Hauptbuchungen nur als Rest ausgeschlossen wurden (`492-512`).
5. `FifoCostBasisCalculator` legt negative oder null-quantitative Buy-Buchungen bereits nicht als Lot an (`FifoCostBasisCalculator.cs:164-170`) und erkennt Phantompositionen über die Nettomenge (`113-153`). `TotalSharesHeld` ist jedoch die Summe offener Lots (`90-137`) und kann damit von der kanonischen vorzeichenrichtigen Nettomenge abweichen.
6. `SecurityValuationHelper.SharesHeldOnDate` berechnet Buy-Mengen vorzeichenrichtig und Sell-Mengen betragsmäßig, klemmt negative Nettomenge aber auf `0` (`SecurityValuationHelper.cs:17-27`). Die Phantompositionsregel ist dort nicht berücksichtigt.
7. `SecurityCashflowHelper` entspricht bereits weitgehend der kanonischen Betragsbewertung: Buy/Fee betragsmäßig, Sell mit gespeichertem Vorzeichen, Tax betragsmäßig in Netto-Dividenden (`SecurityCashflowHelper.cs:17-63`).
8. `PortfolioAnalysisReportService` und `ReturnAnalysisService` nutzen bereits denselben effektiven Transaktionspfad; eine Änderung des Resolvers wirkt deshalb zwingend auf beide. Das ist ausdrücklich gewünscht, weil #734 die gemeinsame Semantik korrigiert und #740 nicht neu implementiert.

## Mengen- und Positionspfade

- Einzelwertpapier-Rendite: `ReturnAnalysisService` lädt ausschließlich über `_effectiveTransactions.LoadAsync` (`ReturnAnalysisService.cs:1272ff`). Für die aktuelle Positionsmenge nutzt die Zusammenfassung `fifoResult.TotalSharesHeld` (`ReturnAnalysisService.cs:200-217`); Stichtagswerte laufen über `SecurityValuationHelper.SharesHeldOnDate` (`u. a. 681, 1533-1662`).
- Depotbericht: `PortfolioAnalysisReportService` lädt dieselbe Basis (`PortfolioAnalysisReportService.cs:113-144`), nutzt `Fifo.TotalSharesHeld` für Marktwerte (`263`) und `SharesHeldOnDate` für historische Marktwerte (`399`).
- FIFO-Kostenbasis und Lot-Diagnose bleiben fachlich relevant, müssen aber von der auszuweisenden Positionsmenge unterschieden werden: Lots werden nicht getrimmt; die Positionsmenge ist Nettomenge mit Phantompositions-Sonderregel.

## Diagnosepfad

- `EffectiveSecurityTransactions` enthält bereits `ActiveTransactions`, `EliminatedPairCounts` und `Inconsistencies` (`EffectiveSecurityTransactions.cs`).
- `PortfolioAnalysisReportService.DataQualityAccumulator` aggregiert diese Daten unverändert in `PortfolioDataQualityDto` (`PortfolioAnalysisReportService.cs:152-211`).
- `PortfolioDataQualityNotice.razor` stellt die Daten bereits kompakt dar; Texte und Glossar sagen aber noch „ausgeschlossen/teilweise eingerechnet“ statt „wirksamer inkonsistenter Rest“.
- Enum `SecurityDataInconsistencyKind` hat bereits ausreichende Kategorien (`CounterpartMissing`, `CounterpartNotLinkedBack`, `CounterpartMismatch`, `GroupPartiallyReversed`, `UnlinkedReversal`, `PhantomPosition`); neue Enum-Mitglieder sind nicht zwingend nötig. Die XML-Bedeutung von `CounterpartMismatch`/`UnlinkedReversal` muss angepasst werden.

## API-, MCP- und UI-Konsistenz

- Die öffentliche API liefert `SecurityDto.OpenQuantity` direkt aus `ISecurityService` (`SecuritiesController.cs:111,137-141`).
- MCP `fm_securities_analysis` projiziert denselben DTO-Wert (`FmSecuritiesAnalysisTool.cs:196`) und nutzt ihn für Positionen, Marktwerte und `valueEur` (`172-183,251-321`). Nach der SecurityService-Korrektur sind API und MCP daher automatisch konsistent.
- Die Wertpapierliste zeigt `OpenQuantity` nicht direkt. Die UI-Positionsanzeige der Renditeanalyse verwendet `ReturnSummaryDto.TotalSharesHeld`; diese muss denselben kanonischen Positionswert wie `OpenQuantity` liefern.
- `fm_securities_analysis` dokumentiert negative `openQuantity` bereits als Inkonsistenz (`FmSecuritiesAnalysisTool.cs:32`), aber ohne Bezug zur wirksamen Restsemantik; der Text muss präzisiert werden.

## Risiken / Nebenwirkungen

1. Die Resolverkorrektur verändert bewusst Portfolio- und Einzelanalyse. Bestehende #740-Tests sichern teilweise ausdrücklich die alte Ausschluss-/Trim-Semantik und müssen fachlich ersetzt werden.
2. Da wirksame negative Buy-Reste keine Lots anlegen und nicht kürzen, können FIFO-Lotsumme und Positionsmenge auseinanderlaufen. Das ist kanonisch; Invested Capital folgt den unveränderten Lots, Positionsmenge der Nettomenge.
3. Negative Marktwerte können bei negativer Nettomenge ohne offene Lots auftreten. Das ist Sichtbarkeit der Inkonsistenz, kein Short-Feature.
4. Die Phantompositionsregel benötigt für stichtagsbezogene Werte dieselbe Lot-Simulation wie FIFO; sonst driftet die Zeitreihe vom aktuellen Stand ab.
