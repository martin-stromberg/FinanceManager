# Querschnittsanalyse: divergente Berechnungspfade

Projektweite Suche nach parallelen Salden-, Aggregations-, Storno-, Positions-, FX- und Portfolio-Berechnungswegen. Jede Fundstelle mit Datei/Zeile und aktueller Semantik.

## 1. Kontosalden — drei nebeneinander existierende Wahrheiten

### `Account.CurrentBalance` (fortgeschriebener Saldo)

| Fundstelle | Semantik |
|---|---|
| `FinanceManager.Infrastructure/Statements/StatementDraftService.cs:2662` | Buchungspfad: `account.AdjustBalance(amount)` bei jeder Bankbuchung (auch vorläufigen) — innerhalb der Buchungstransaktion |
| `FinanceManager.Infrastructure/Statements/StatementDraftService.cs:3002` | Gleiche Anpassung im zweiten Buchungszweig (Parent-/Split-Pfad) |
| `FinanceManager.Infrastructure/Postings/PostingReversalService.cs` (gesamte Datei) | **Kein** `AdjustBalance` — der Einzelstorno (invertierte Beträge) korrigiert den Saldo nicht |
| `FinanceManager.Infrastructure/Statements/StatementDraftService.Preliminary.cs:65-117` | **Kein** `AdjustBalance` — die Ersetzung vorläufiger Buchungen nullt Beträge, ohne den bei der vorläufigen Buchung addierten Saldoanteil abzuziehen |
| `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs:222-237` | Nur der manuelle Rebuild rechnet Salden aus Rohpostings nach (`AdjustBalance(delta)` der Differenz) |

Aktuelle Umsetzung: Der Saldo ist ein akkumulierter Write-through-Cache, der ausschließlich im Buchungspfad gepflegt wird. Storno und Ersetzung erzeugen divergierende Stände — der dokumentierte Auslöser von #735.

### Rohsummen über Postings

| Fundstelle | Semantik |
|---|---|
| `FinanceManager.Infrastructure/Accounts/AccountService.cs:301` | `yearToDate`: `Σ Amount` aller Bank-Postings im Jahr, ohne Storno-Filterung |
| `FinanceManager.Infrastructure/Accounts/AccountService.cs:310` | `monthToDate`: analog je Monat |
| `FinanceManager.Infrastructure/Accounts/AccountService.cs:322` | `totalBalance` desselben Statistik-DTO: Summe der `CurrentBalance` — andere Quelle als die Zeilen darüber |
| `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs:226` | Rebuild-Saldo: `Σ Amount` gruppiert je Konto |

Aktuelle Umsetzung: Rohsummen enthalten invertierte Storno-Beträge (heben sich auf), aber genullte Ersetzungs-Originale tragen `0` bei — die Rohsumme entspricht damit weder zwingend dem fortgeschriebenen Saldo noch zwingend der Bankwahrheit bei Ersetzungsketten.

### Vorberechnete `PostingAggregates`

| Fundstelle | Semantik |
|---|---|
| `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs:33-110` | Rein additiver Upsert (`agg.Add(posting.Amount)`), kein Count, keine Korrektur nachträglicher Mutationen |
| `FinanceManager.Infrastructure/Postings/PostingReversalService.cs:182-185` | Storno schreibt die invertierten Beträge in die Aggregate — Paare netto 0 im Aggregat |
| `FinanceManager.Infrastructure/Statements/StatementDraftService.Preliminary.cs:108-109` | Ersetzung ruft Upsert für genullte Buchungen auf → wirkungslos (`Amount == 0` wird in `UpsertForPostingAsync` übersprungen); die ursprünglich addierten vorläufigen Beträge **verbleiben** im Aggregat |
| `FinanceManager.Infrastructure/Reports/PostingTimeSeriesService.cs:108,149` | Zeitreihen der UI/Reports lesen ausschließlich die Aggregate |
| `FinanceManager.Infrastructure/Reports/ReportAggregationService.cs:140,160,245` | Reportaggregation liest Aggregate (valuta/booking getrennt) |
| `FinanceManager.Infrastructure/Contacts/ContactService.cs:399-407` | Kontakt-Merge verschiebt Aggregatzeilen |

Aktuelle Umsetzung: Aggregate sind eine additive Rohsummenprojektion ohne Storno-/Vorläufigkeitsmodus. Leere Perioden existieren nicht als Zeilen. Es gibt keinen Integritätsmonitor, der Rohpostings, Aggregate und `Account.CurrentBalance` vergleicht.

## 2. Wertpapierpositionen — zwei inkompatible Positionsbegriffe

### Storno-blinde Mengenformel (`SecurityService`)

| Fundstelle | Semantik |
|---|---|
| `FinanceManager.Infrastructure/Securities/SecurityService.cs:38-48` | Listenabfrage: `Σ Qty × (Buy:+1/Sell:-1) × signum(Qty)` über **alle** Buy/Sell-Postings, keine Storno-Auswertung. Negative Storno-Mengen werden betragsmäßig positiv gewertet (erhöhen die Position) |
| `FinanceManager.Infrastructure/Securities/SecurityService.cs:238-245` | `ComputeOpenQuantityAsync`: identische Formel je Einzelwertpapier |
| `FinanceManager.Infrastructure/Securities/SecurityService.cs:150-156` | `ArchiveAsync` blockiert bei `openQuantity > 0` — ein storno-verfälschter Wert verhindert/ermöglicht Archivierung falsch |
| `FinanceManager.Web/Mcp/Tools/FmSecuritiesAnalysisTool.cs:196,251` | MCP exponiert denselben Wert als `openQuantity`; Positionsfilter `openQuantity != 0` für die Statistik |
| `FinanceManager.Web/Controllers/SecuritiesController.cs:109,134` (`GET /api/securities[/{id}]`) | REST/UI erhalten denselben Wert im `SecurityDto` — UI, REST und MCP sind hier aktuell konsistent, aber gemeinsam storno-blind |

### Wirksame Transaktionen nach Storno-Auflösung (#740-Kette)

| Fundstelle | Semantik |
|---|---|
| `FinanceManager.Infrastructure/Securities/ReturnAnalysis/EffectiveSecurityTransactionService.cs:24-75` | Gemeinsamer Lader: Owner-gefilterte Postings mit SubType → `SecurityReversalResolver` je Wertpapier |
| `FinanceManager.Application/Securities/ReturnAnalysis/SecurityReversalResolver.cs:39-66` | Pipeline: konsistente Paar-Elimination → verlinkte Reste ausschließen → unverlinkte Storno-Käufe matchen → Kontrollsalden-Walk → Gruppenvervollständigung; Abweichungen als `Inconsistencies` statt stiller Korrektur |
| `FinanceManager.Infrastructure/Securities/ReturnAnalysis/ReturnAnalysisService.cs:1272-1278` | Return-Analyse nutzt ausschließlich die wirksamen Transaktionen |
| `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportService.cs:85` | Depotbericht nutzt denselben Lader |
| `FinanceManager.Application/Securities/ReturnAnalysis/FifoCostBasisCalculator.cs` | FIFO-Positionsbegriff (`TotalSharesHeld`, `RemainingLots`) auf den wirksamen Transaktionen; `HasPhantomLots`-Erkennung |

Aktuelle Umsetzung: Die Analysekette (Rendite, FIFO, Depotbericht) und der Positionswert in Liste/Detail/MCP folgen **unterschiedlicher** Storno-Semantik. Die Resolver-Semantik eliminiert nur vollständig konsistente Paare; Paare mit Vorzeichenanomalien werden nicht als Ganzes eliminiert, sondern als Inkonsistenz ausgeschlossen bzw. gemeldet. Eine stichtagsbezogene Variante der einfachen `openQuantity` existiert nicht — Stichtagslogik lebt ausschließlich in FIFO/Depotentwicklung.

## 3. Storno-Prozesse — zwei verschiedene Storno-Konventionen

| Fundstelle | Semantik |
|---|---|
| `FinanceManager.Infrastructure/Postings/PostingReversalService.cs:479-506` | Einzelstorno: invertierter Betrag (`-original.Amount`), invertierte Menge, neue gemeinsame GroupId, Abstimmungs-Entwurf — Aggregate und Buchungen transaktional, Saldo unverändert |
| `FinanceManager.Infrastructure/Statements/StatementDraftService.Preliminary.cs:84-109` | Ersetzungsstorno: Betrag `0`, Menge `null`, Original per `ZeroAmount()` genullt — weder Aggregate noch Saldo werden effektiv korrigiert |

Aktuelle Umsetzung: Zwei fachlich unterschiedliche Storno-Kodierungen (invertiert vs. genullt) koexistieren; der #740-Resolver behandelt das genullte vorläufige Paar als eigenen Sonderfall (`IsConsistentPair`-Zweig in `SecurityReversalResolver.cs` ~Z. 100-109).

## 4. FX — ein Dienst, aber nur ein Verbraucher

| Fundstelle | Semantik |
|---|---|
| `FinanceManager.Infrastructure/Securities/FxRateService.cs` | Persistenter Kurszwischenspeicher (`CurrencyExchangeRates`, global ohne Owner), Provider-Fill mit Semaphore, Ersatzkurs-Logik ohne Staleness-Ausweis |
| `FinanceManager.Web/Services/FrankfurterFxRateProvider.cs` | Einzige Provider-Implementierung (Frankfurter-API) |
| `FinanceManager.Web/Mcp/Tools/FmSecuritiesAnalysisTool.cs` (~Z. 100-145, 236ff.) | Einziger fachliche Verbraucher: `includeEurValue` rechnet `openQuantity × close / fxRate` am Kursdatum; `includeStatistics` liefert `totalMarketValue` nur bei einheitlicher Währung und `totalMarketValueEur` null bei nicht konvertierbarer Position |
| `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportService.cs:69-73` | Depotbericht lädt Wertpapiere **ohne** `CurrencyCode` und verwendet `IFxRateService` nirgends — positionsübergreifende Summen addieren Fremdwährungen 1:1 (Struktur, Top-Positionen, Allokationen, Performance, Cashflow-Gegenüberstellung, Depotentwicklung, Liquiditätsquote) |
| `FinanceManager.Infrastructure/Setup/SetupImportService.cs:1649-1667` / `FinanceManager.Infrastructure/Backups/BackupService.cs:793` | FX-Pool ist Backup-/Restore-fähig und explizit als globaler Referenzdatenpool dokumentiert; kein benutzerspezifischer/manueller Kursbestand vorhanden |

## 5. Portfolio-/Reportpfade — Cache und Parallelstrukturen

| Fundstelle | Semantik |
|---|---|
| `FinanceManager.Web/Controllers/PortfolioAnalysisReportController.cs:48-51` | REST liest ausschließlich über `IPortfolioAnalysisReportCacheService` |
| `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportCacheService.cs:11` | Cache-Schemaversion `"8"` im `Parameter`-Feld; Gültigkeit bis Monatsende; Invalidierung bei Storno (`PostingReversalService` Z. 198-201, innerhalb der Transaktion), Buchung, Preisimport und manuellem Reset |
| `FinanceManager.Infrastructure/Reports/ReportAggregationService.cs` | Getrennte Report-Schicht (Berichtsfavoriten/Periodenberichte) auf Basis der `PostingAggregates` — fachlich andere Aggregationswahrheit als der Depotbericht |
| `FinanceManager.Web/Mcp/Tools/FmReportingAggregateTool.cs` | MCP-Aggregation über die Report-Schicht — kein abstimmungsorientierter Buchungs-Aggregationsvertrag vorhanden |
| `FinanceManager.Web/Mcp/Tools/FmAccountsOverviewTool.cs:108` | MCP-Kontoübersicht exponiert `currentBalance` direkt aus `CurrentBalance` — bei divergierendem Saldo zeigt MCP denselben (falschen) Wert wie die UI |

Aktuelle Umsetzung: Für die Bankabstimmung existiert kein serverseitig aggregierender, reversal-bewusster Endpunkt; verfügbar sind nur Rohpostings (`fm_postings_query`, seitenweise, ohne `totalCount`/`hasMore`) oder die aggregierte Report-Schicht auf den vorberechneten, derzeit nicht als konsistent nachgewiesenen `PostingAggregates`.
