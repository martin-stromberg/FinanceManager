# Bestandsaufnahme: Storno-Semantik in der Wertpapier-Analysekette (Issue #740)

Analysiert wurde der Bestand von Portfoliobericht (`PortfolioAnalysisReportService`), Einzelwertpapier-Renditeanalyse (`ReturnAnalysisService`), FIFO-Berechnung (`FifoCostBasisCalculator`), Bestandsermittlung (`SecurityValuationHelper`), Cashflow-/Dietz-Logik, Dividenden-Kachel, Portfolio-Cache sowie die Storno-Erzeugung (`PostingReversalService`, `StatementDraftService.Preliminary.cs`) bezogen auf die Anforderung in [requirement.md](requirement.md). Ergänzt am 2026-12-22 nach der Planprüfung um den zweiten Storno-Erzeuger. Es wurden nur Fakten erfasst; nichts wurde bewertet, geplant, geändert oder committet.

## Zusammenfassung

**Laden und Filtern von Wertpapierbuchungen**
- Der Portfoliobericht lädt alle Wertpapierbuchungen ohne Storno-Filter und reduziert sie auf `SecurityTransaction` (`PortfolioAnalysisReportService.LoadPositionsAsync`, L82–137; Mapping L114–116). `SecurityTransaction` enthält keine Storno-Felder (`ReturnAnalysisInputTypes.cs` L32). → [logic.md §1](inventory/logic.md), [models.md](inventory/models.md)
- Die Einzelwertpapier-Analyse besitzt den einzigen vorhandenen Storno-Filter (`ReturnAnalysisService.LoadPostingsAsync`, L1272–1299, Bedingung L1287–1288): `ReversedByPostingId == null && ReversalForPostingId == null`. Der Filter entfernt beide Seiten auf Posting-Ebene und prüft keine Konsistenz; er liefert keine Diagnose. Er wird in acht Methoden aufgerufen (L189–824). → [logic.md §1](inventory/logic.md)
- Ein gemeinsames Lade-/Filterprinzip für beide Pfade existiert nicht.

**Storno-Datenmodell und Erzeugung**
- `ReversedByPostingId`, `ReversalForPostingId`, `ReversedByUserId`, `ReversedAtUtc` sind auf `Posting` definiert (`Domain/Postings/Posting.cs` L318 ff.). Setter `SetReversedBy` (L408) und `SetReversalFor` (L432). → [models.md](inventory/models.md)
- Storno-Buchungen entstehen an **zwei** Stellen. Erstens `PostingReversalService.ReversePostingAsync` (L53–248): gruppenweites All-or-nothing (L136–151), Storno-Buchungen mit negiertem `Amount` und `Quantity` (L492, L497), gleichem `SecuritySubType` (L496) und **neuer** `GroupId` (L155, L500). Original und Storno sind nur über die Storno-Felder verknüpft, nicht über `GroupId`.
- Zweitens `StatementDraftService.ReversePreliminaryPostingsAsync` (`StatementDraftService.Preliminary.cs` L65–115): Beim Buchen eines echten Auszugs werden alle noch aktiven vorläufigen Buchungsgruppen des Kontos automatisch storniert, auch Wertpapierbuchungen. Der Originalbetrag wird auf 0 gesetzt, die Originalmenge **bleibt erhalten**; die Gegenbuchung hat Betrag 0, Menge `null` und eine eigene `GroupId` je Buchung. Beide Seiten sind gegenseitig verknüpft, die Mengen von Kauf und Verkauf aber nicht negiert. → [logic.md §2a](inventory/logic.md)
- Einseitige Verknüpfungen erzeugt keiner der beiden Wege. Der Backup-Import setzt jedoch jeden nicht auflösbaren Storno-Verweis einzeln auf `null` (`SetupImportService.cs` L1467–1468).
- Die Wertpapier-Storno-Buchung behält den Subtyp; Vorzeichenkonventionen je Subtyp sind in [models.md](inventory/models.md) dokumentiert.

**FIFO und Bestand (beobachtet, nicht durch Tests belegt)**
- `FifoCostBasisCalculator.ProcessBuy` (L128–155) überspringt Buchungen mit `Quantity <= 0`; das Original-Lot bleibt bestehen. → Phantomlot-Mechanik wie in der Anforderung beschrieben.
- `ProcessSell` (L157–225) nutzt `Math.Abs(Quantity)`; ein Storno-Verkauf (positive Quantity) wird wie ein weiterer Verkauf verbucht.
- `ProcessFee` (L227–255): Storno-Gebühr trägt eine neue `GroupId` und wird als `StandaloneFee` addiert.
- `SecurityValuationHelper.SharesHeldOnDate` (L17–27): Storno-Kauf wird signbasiert neutralisiert; Storno-Verkauf wird wegen `Math.Abs` erneut abgezogen.
- Ersetzter vorläufiger Kauf: Das Original bildet im Portfoliobericht ein Lot mit voller Menge und Kosten 0, und auch `SharesHeldOnDate` gleicht es nicht aus, weil die Gegenbuchung keine Menge hat. Zusammen mit der echten Buchung zählt der Bestand doppelt. → [logic.md §2a](inventory/logic.md)
- Der Portfoliobericht verwendet für den Marktwert `TotalSharesHeld` aus FIFO (`BuildStructure` L209), für die Zeitreihe `SharesHeldOnDate` (`GetPortfolioValueOnDate` L345). Beide Bestandsdefinitionen können auseinanderlaufen. → [logic.md §3–4](inventory/logic.md)

**Cashflow, Dietz und Dividenden**
- `ExternalCashflowInPeriod` (`PortfolioAnalysisReportService` L360–373) zählt `Buy` und `Fee` als `+Math.Abs(Amount)`, `Sell` als `−Amount`. Storno-Rückerstattungen erscheinen damit als Zufluss. Die Einzelwertpapier-Dietz-Logik (`ReturnAnalysisService.ComputeModifiedDietz` L557–601) ist eine zweite, gleichartige Implementierung. → [logic.md §5](inventory/logic.md)
- Die Kachel „Dividenden (dieses Jahr)" zeigt `DividendsCurrentYear`, berechnet in `BuildCashflow` (L464) als **Brutto**-Summe. Die Erklärung im Razor-Komponenten-Text lautet „brutto, vor Steuern" (`Pages.de.resx` L891–892). Komponente: `Web/Components/Pages/Portfolio/PortfolioCashflowCard.razor` L21–26.
- Netto-Dividenden existieren bereits in der Depotentwicklung (`BuildDepotDevelopment` L514–519) und in der Einzelwertpapier-Analyse (`ReturnAnalysisService` L210–217, L851–853, L943–961).
- `BuildCashflow` führt die Netto-Einzahlungen ohne `Fee`, `ExternalCashflowInPeriod` mit `Fee` → zwei Definitionen derselben Größe im Portfolio-Service (Fakt).
- Steuer-Summen nutzen überall `Math.Abs` (z. B. L517–519, L852, L1707–1709): Eine Steuer-Storno-Buchung würde bei diesen Summen erneut als Abzug zählen, nicht neutralisieren (aus Code abgeleitet, nicht durch Tests belegt).

**Cache**
- Portfolioberichte werden datenbankbasiert in `ReportCacheEntries` gehalten (`PortfolioAnalysisReportCacheService`, Schlüssel `portfolio-analysis-report-{userId:N}`). Ein **Versionsmechanismus existiert bereits**: `CacheSchemaVersion = "7"` wird in `ReportCacheEntry.Parameter` gespeichert, Abweichung → Cache-Miss (Test `CacheHit_EntryFromOlderDtoSchema_TreatedAsMissAndRecalculated`). → [logic.md §7](inventory/logic.md)
- Invalidierung erfolgt bei Storno (`PostingReversalService` L198–201, vor Commit), bei Buchungen (`StatementDraftService` L185, L2763, L2806; nur wenn Wertpapierposten entstehen oder das Konto `SecurityProcessingEnabled` gesetzt hat) und über `SecurityPriceService` (Konstruktor-Parameter, Verwendung nicht im Detail geprüft).
- Der Einzelwertpapier-Cache ist speicherbasiert (`MemoryReturnAnalysisCache`), TTL 1 Stunde (`ReturnAnalysisService` L15), ohne Versionsfeld.

**Tests**
- Unit-Suite: **3600 bestanden, 0 fehlgeschlagen**, Exit-Code 0 (mit CI-Filter `Category=OsInterface` ausgeschlossen). Integrationssuite: **250 bestanden, 0 fehlgeschlagen**, Exit-Code 0. E2E-Lauf unvollständig: 309 bestanden, 5 fehlgeschlagen (Playwright-Browserabbrüche, nicht fachlich), 7 Fälle nicht gemeldet (Harness-Timeout). → [tests.md](inventory/tests.md)
- Storno-Abdeckung in den Analysepfaden: nur ein Einzelwertpapier-Test (`ReturnAnalysisServiceTests.GetReturnSummaryAsync_WithReversedPostings_UsesOnlyActiveTransactions`). **Keine** Storno-Tests in `FifoCostBasisCalculatorTests`, `PortfolioAnalysisReportServiceTests`, `PortfolioAnalysisReportServiceTests_DepotDevelopment` und keine Storno-Tests für den Dividenden-Cashflow oder Sell-Storno.
- Für die Storno-Erzeugung existieren Tests (`PostingReversalServiceTests*`, `PostingReversalDomainTests`, MCP- und ViewModel-Tests); diese prüfen die Analysepfade nicht.
- Das Ersetzen vorläufiger Buchungen ist in `StatementDraftBookingTests` und `PreliminaryStatementDraftE2ETests` getestet, seine Wirkung auf die Analysepfade nicht.

**Fehlend / offen (Befund, keine Bewertung)**
- Kein gemeinsames Lade-/Filterprinzip für Portfolio- und Einzelwertpapieranalyse; kein Diagnose-Typ für Storno-Reste.
- `SecurityTransaction` trägt keine Storno-Information.
- Die Storno-Gebühr wird nicht über `GroupId` mit ihrem Original verknüpft (neue Gruppe je Storno).
- Keine Konfiguration von Storno-Verhalten vorhanden (nicht gefordert).
- Die Datei für die Cashflow-Logik ist jetzt lokalisiert: `PortfolioAnalysisReportService` (Privat-Methoden `ExternalCashflowInPeriod`, `BuildCashflow`, `ComputePeriodMetrics`).

## Details

- [Datenmodell](inventory/models.md) – `Posting` (Storno-Felder), `SecurityTransaction`, `FifoCostBasisResult`, Portfolio-DTOs, `ReportCacheEntry`, Vorzeichenkonventionen.
- [Logik](inventory/logic.md) – Lade-Stellen, Storno-Erzeugung, FIFO, Bestand, Cashflow/Dietz, Depotentwicklung, Cache, Netto/Brutto-Regeln.
- [Enums](inventory/enums.md) – `SecurityPostingSubType`, `SecurityTransactionType`, `PostingKind`, `ReversalValidationErrorKind`, `ChartTimeRange`.
- [Interfaces](inventory/interfaces.md) – `IFifoCostBasisCalculator`, `IReturnCalculationService`, `IPortfolioAnalysisReportService`, `IPortfolioAnalysisReportCacheService`, `IReturnAnalysisService`, `IReturnAnalysisCache`, `IPostingReversalService`.
- [Tests](inventory/tests.md) – Testbefehle, Ausgangslauf, Testklassen, Lücken; Nachweise unter [inventory/test-results/](inventory/test-results/).
- Querschnitt: nicht angelegt. Die Anforderung ändert keine projektweite Konvention im Sinne des Skills (keine Pfad-, Routing-, Auth-, Serialisierungs- oder Konfigurations-Änderung).

## Hinweise zur Bestandsaufnahme

- Verzeichnisschreibweise: Die Anforderung nennt `docs/features/…`; das Repository führt den Ordner als `Docs/features/task/…` (Groß-D). Unter Windows sind beide Schreibweisen identisch; die Dateien liegen unter `Docs/`.
- Wiederholung der Tests nach späteren Änderungen ist nicht erfolgt; der Ausgangslauf ist unverändert erhalten.
- Keine Commits, keine Codeänderungen, keine Testkorrekturen.
