# Bestandsaufnahme: Logikklassen

## 1. Buchungs-/Aggregationskern

### `PostingReversalService`
Datei: `FinanceManager.Infrastructure/Postings/PostingReversalService.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ReversePostingAsync(postingId, userId, ct)` | public | Führt Einzelstorno einer Buchungsgruppe durch |
| `CanReverseAsync(postingId, userId, ct)` | public | Validierung mit maschinenlesbaren `ReversalValidationErrorKind`s |
| `GetPostingGroupAsync` | public | Gruppenauflösung (für MCP-Prüfwerkzeug genutzt) |
| `SnapshotTrackedEntities` / `ResetUnitOfWorkAfterRollback` | private | Unit-of-Work-Synchronisation des geteilten scoped DbContext bei Rollback |
| `CreateReversalPosting` | private | Storno-Buchung mit **`amount: -original.Amount`** (invertiertes Vorzeichen, Z. 492) und negierter `Quantity`; Subject-Präfix `REVERSAL:` |
| `ClaimOriginalPostingForReversalAsync` | private | Atomarer, guardeter `ExecuteUpdateAsync` (ReversedByPostingId == null) als einziges Concurrency-Primitive |
| `CreateReversalStatementDraftAsync` | private | Erzeugt Abstimmungs-Entwurf für die Stornierung |

Transaktionsgrenzen: explizite Transaktion mit `IsolationLevel.ReadCommitted` (Z. 116). Innerhalb der Transaktion: Reversal-Inserts, atomares Claimen, `SaveChanges`, Erstellung des Abstimmungs-Statement-Drafts, **`IPostingAggregateService.UpsertForPostingAsync` je Storno-Buchung** (Z. 182-185), Portfolio-Cache-Invalidierung (DB-basiert, vor dem Commit). Der Commit ist bewusst die letzte Operation im try-Block; bei Fehler Rollback mit `CancellationToken.None` plus Tracker-Reset.

**Zentraler Befund für #735:** `ReversePostingAsync` aktualisiert `Account.CurrentBalance` **nirgends** — die invertierten Storno-Beträge fließen in die `PostingAggregates`, nicht aber in den Kontosaldo. Ein Storno hinterlässt den Saldo unverändert auf dem Stand inklusive der ursprünglichen Buchung.

**Massenstorno:** Es existiert kein dedizierter Massenstorno-Endpunkt oder -Service. Stornos laufen einzeln über `POST api/postings/{id}/reverse` (`PostingsController` Z. 173) oder MCP `fm_posting_reverse` (`FmPostingReverseTool` Z. 142) — beide über denselben `ReversePostingAsync`-Pfad.

### `PostingAggregateService`
Datei: `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `UpsertForPostingAsync(posting, ct)` | public | Additiver Upsert der Aggregatzeilen je Buchung für alle vier Perioden (Month/Quarter/HalfYear/Year) × zwei DateKinds (Booking/Valuta); Beträge `0` werden übersprungen |
| `RebuildForUserAsync(userId, progressCallback, ct)` | public | Vollständiger Neuaufbau: set-basiertes Löschen (`ExecuteDeleteAsync`), In-Memory-Verdichtung der Rohpostings und — wesentlich — **Neuberechnung der Kontosalden aus den Rohpostings** (Z. 222-237: `Balance = Σ Amount` der Bank-Postings, Differenz per `acc.AdjustBalance(delta)` nachgezogen) |

Befunde: Der Rebuild summiert die Rohpostings (inklusive invertierter Storno-Beträge; genullte Ersetzungs-Originale tragen `0` bei). `UpsertForPostingAsync` ist rein additiv — es existiert kein Mechanismus, der eine nachträgliche Mutation einer bereits aggregierten Buchung (z. B. `ZeroAmount` bei Ersetzung) korrigiert; die Ersetzungslogik ruft `UpsertForPostingAsync` zwar für Original und Storno auf, doch beide haben dann `Amount = 0` und werden übersprungen (die ursprünglich addierten Beträge verbleiben im Aggregat, siehe querschnitt.md).

### Buchungsprozess `StatementDraftService.BookAsync`/`BookCoreAsync`
Datei: `FinanceManager.Infrastructure/Statements/StatementDraftService.cs`

- Explizite Datenbanktransaktion um den gesamten Buchungslauf (Z. 2454-2465), außer beim InMemory-Provider (Tests). Buchungs-Guard (`StatementDraftBookingGuard`, 2-Minuten-Lease) verhindert Doppelbuchung.
- Pro Entwurfszeile werden Bank- und Kontaktbuchung (ggf. Sparplan-/Wertpapierbuchungen) angelegt, jeweils gefolgt von `UpsertAggregatesAsync` (Z. 2649-2651, 2684-2693); `account.AdjustBalance(amount)` bei `amount != 0` (Z. 2662 und 3002). Saldo, Buchungen und Aggregate entstehen damit **in derselben Transaktion** — dieser Pfad ist buchungsbegleitend konsistent.
- `CreateSecurityPostingsAsync` (ab Z. ~2672): Verkaufs-`Quantity` wird negativ gespeichert (`-Math.Abs`), Gebühren/Steuern als eigene Buchungen mit SubType Fee/Tax; `tradeAmount` aus Betrag ± Fee/Tax.
- Nach dem Commit: Invalidierung der Return-Analysis-Caches (memory-backed) je betroffenem Wertpapier.

### Ersetzung vorläufiger Buchungen — `ReversePreliminaryPostingsAsync`
Datei: `FinanceManager.Infrastructure/Statements/StatementDraftService.Preliminary.cs` (Z. 65-117)

Beim Buchen eines nicht-vorläufigen Entwurfs werden alle unumkehrten vorläufigen Bankbuchungen des Kontos samt Gruppenmitgliedern ersetzt: Storno-Buchung mit **`amount: 0m`** und `quantity: null`, das Original wird per `ZeroAmount()` genullt und beidseitig verlinkt (`SetReversedBy`/`SetReversalFor`). `UpsertForPostingAsync` wird für beide aufgerufen, ist aber wegen `Amount == 0` wirkungslos.

**Zentraler Befund für #735:** Weder die Nullung des Originals noch die neue Buchung korrigieren `Account.CurrentBalance` um den vorläufigen Betrag — `AdjustBalance` fehlt in dieser Datei vollständig. Der bei der vorläufigen Buchung addierte Betrag bleibt im Saldo, die finale Buchung addiert erneut. Ebenso verbleibt der ursprüngliche Betrag in den bereits additiv fortgeschriebenen `PostingAggregates` (die Nullung wird nicht nachgetragen).

### `AccountService`
Datei: `FinanceManager.Infrastructure/Accounts/AccountService.cs`

- `GetStatisticsAsync` (Z. ~280): `yearToDate`/`monthToDate` als **Rohsummen über die Bank-Postings** (`SumAsync(p => p.Amount)`, Z. 301/310, ohne Storno-Filterung — die invertierten Storno-Beträge heben sich hier rechnerisch auf, genullte Ersetzungs-Originale nicht), `totalBalance` dagegen als Summe der `CurrentBalance`-Werte (Z. 322) — zwei unterschiedliche Berechnungsquellen in einem DTO.
- Kontolisten/-details liefern `Account.CurrentBalance` direkt (Z. 100, 177).

### Integrität/Reconciliation
Es existiert **kein** Integritätsmonitor und kein automatischer Reconciliationslauf. Einzige Bestandteile in dieser Richtung: der manuelle `RebuildForUserAsync` (Salden-Neuabgleich als Reparaturwerkzeug), die Datenqualitätsdiagnose des Depotberichts (`PortfolioDataQualityDto`, nur Wertpapierseite) und der `McpPostingRecordScopeGuard`. Ein Vergleich Rohpostings ↔ Aggregate ↔ `CurrentBalance` ist im Produktivcode nicht vorhanden.

## 2. Wertpapierberechnung

### `SecurityService` — `OpenQuantity`
Datei: `FinanceManager.Infrastructure/Securities/SecurityService.cs`

- `ListAsync` (Z. 25-48): Gruppensumme je Wertpapier über **alle** Buy/Sell-Postings mit der Formel `Σ (Quantity ?? 0) × (Buy:+1/Sell:-1) × signum(Quantity)` — „sign-robust" per Kommentar: gespeicherte negative Sell-Mengen werden betragsmäßig positiv als Verkauf gewertet. **Keinerlei Storno-Berücksichtigung**: weder `ReversedByPostingId`/`ReversalForPostingId` noch der #740-Resolver werden verwendet.
- `ComputeOpenQuantityAsync` (Z. 238-245): identische Formel für Einzelabfragen; genutzt in `MapToDtoAsync` (Z. 271) und in `ArchiveAsync` (Z. 150: Archivieren nur bei `openQuantity <= 0` möglich — negative Werte blockieren nicht).
- Es gibt **keine stichtagsbezogene Positionsberechnung** im `SecurityService`; stichtagsbezogene Bestände existieren nur implizit über FIFO/Depotentwicklung in der Analysekette.

### `SecurityReversalResolver` (#740-Ergebnis)
Datei: `FinanceManager.Application/Securities/ReturnAnalysis/SecurityReversalResolver.cs`

Statischer Einstieg `Resolve(IReadOnlyList<SecurityPostingSnapshot>)` mit deterministischer Verarbeitungsreihenfolge (Date, Id). Pipeline:

1. `EliminateConsistentPairs` — bidirektional verlinkte Paare mit exakt inversem Betrag (`reversal.Amount == -original.Amount`) und entgegengesetzten Mengen werden vollständig eliminiert; Sonderfall: vorläufiges Original mit Amount 0 + nicht-vorläufiges Storno mit Amount 0/Quantity null. Zählung je SubType in `EliminatedPairCounts`.
2. `ExcludeLinkedRemnants` — einseitige/widersprüchliche Verlinkungen werden als Inkonsistenzen (`CounterpartMissing`, `CounterpartNotLinkedBack`, `CounterpartMismatch`) ausgeschlossen, **nicht** still geraten.
3. `CollectUnlinkedReversalBuys` — negative Buy-Mengen ohne Verlinkung (`UnlinkedReversal`) als Storno-Kandidaten.
4. `MatchReversalsToEarlierBuys` / 5./6. `RunControlBalanceWithLaterRebooking` — Matching gegen frühere/spätere Käufe, Kontrollsalden-Walk mit FIFO-Lot-Ledger (`OpenLotLedger`), Entfernung von Phantom-Anteilen (`RemovePhantomShares`), Trim-Markierung der Lots.
7. `CompleteGroups` — Gruppenvervollständigung (`GroupPartiallyReversed`).

Ergebnis: `EffectiveSecurityTransactions` mit `ActiveTransactions`, `EliminatedPairCounts`, `Inconsistencies`. Wichtig: Der Resolver eliminiert nur **konsistente** Paare; Paare mit Vorzeichenanomalien (z. B. nicht invertierte Beträge) fallen in Schritt 2 als Inkonsistenz heraus, werden also nicht als Ganzes eliminiert.

### `EffectiveSecurityTransactionService` (#740-Ergebnis)
Datei: `FinanceManager.Infrastructure/Securities/ReturnAnalysis/EffectiveSecurityTransactionService.cs`

`LoadAsync(ownerUserId, securityId?, ct)`: lädt alle Wertpapierpostings mit SubType des Benutzers (optional je Wertpapier) über Join mit owner-gefilterten Securities, projiziert auf `SecurityPostingSnapshot` (BookingDate als Date) und wendet je Wertpapier `SecurityReversalResolver.Resolve` an. Inkonsistenzen werden per `ILogger` als Warning protokolliert. Besitzerfilterung über `s.OwnerUserId == ownerUserId`.

### `FifoCostBasisCalculator`
Datei: `FinanceManager.Application/Securities/ReturnAnalysis/FifoCostBasisCalculator.cs`

Klassisches FIFO über die **aktiven** Transaktionen: Buy erzeugt Lots (mit Fee-Assoziation über GroupId), Sell konsumiert sie (Oversell-Warnung statt negativer Lots), Dividend/Tax ohne FIFO-Wirkung. Standalone-Fees werden pauschal der Cost Basis zugeschlagen (Design-Entscheidung „Option A"). Phantom-Positionserkennung (#740): verbleibende Lots bei netto-null/negativer Position werden als `DiscardedLots` mit `HasPhantomLots` ausgewiesen und nicht als Position gezeigt.

### `ReturnAnalysisService`
Datei: `FinanceManager.Infrastructure/Securities/ReturnAnalysis/ReturnAnalysisService.cs`

KPI-/Renditeberechnung je Wertpapier (Summary, Sparkline, Detailed Metrics, Periodic Returns, Cashflow Timeline, Performance Chart, Benchmark, KPI-Breakdowns). `LoadPostingsAsync` (Z. 1272-1278) nutzt bereits `IEffectiveSecurityTransactionService` — die Analysekette ist damit storno-bereinigt (#740-Ergebnis). Caching über `IReturnAnalysisCache` (memory-backed, `MemoryReturnAnalysisCache`) mit `InvalidateCacheAsync(securityId, ownerUserId)`; Invalidierung nach Buchung/Storno. Dividenden-Cashflow nutzt `SecurityCashflowHelper.NetDividends` (netto, #740).

### `PortfolioAnalysisReportService`
Datei: `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportService.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `GetPortfolioAnalysisReportAsync(ownerUserId, ct)` | public | Vollständiger Bericht: Struktur, Performance, Cashflow, unbefülltes Risk, Depotentwicklung, Datenqualität |
| `LoadPositionsAsync` | private | Lädt Wertpapiere, wirksame Transaktionen über `IEffectiveSecurityTransactionService`, Kurse; `currentPrice` = letzter gespeicherter Close in **Originalwährung** |
| `LoadDepotCashBalanceAsync` | private | Depotverrechnungskonten-Saldo als Summe der `CurrentBalance` der Konten, die Bankbuchungen zu aktiven Wertpapier-GroupIds haben |
| `BuildStructure` | private | TotalMarketValue, Allokationen, Top-/Alle-Positionen — **ohne jede FX-Umrechnung** |
| `BuildPerformance` / `GetPortfolioValueOnDate` / `ComputePeriodMetrics` | private/static | Zeitgewichtete/periodische Renditen über historische Kurse in Originalwährung |
| `BuildCashflow` | private | NetDeposits/NetDividends (netto) des laufenden Jahres, realized gains als FIFO-Delta |
| `BuildDepotDevelopment` | private | Jahresreihe mit Stichtags-Marktwerten und kumuliertem investiertem Kapital |

**Zentraler Befund für #741:** Die Wertpapier-Stammdaten werden ohne `CurrencyCode` geladen (Select in `LoadPositionsAsync`, Z. 69-73); `IFxRateService` wird im gesamten Berichtspfad nicht referenziert. Alle aggregierten Werte summieren Positionen verschiedener Währungen 1:1. `PositionSnapshot` enthält weder Währung noch Kursdatum des verwendeten Preises.

### `PortfolioAnalysisReportCacheService`
Datei: `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportCacheService.cs`

DB-basierter Cache (`ReportCacheEntries`, Tabelle in `AppDbContext`) mit `CacheSchemaVersion = "8"` im `Parameter`-Feld (die mit #740 erhöhte Schemaversion); Gültigkeit bis `CacheValidUntilUtc` (Monatsende, `EndOfMonthUtc`). `InvalidateCacheAsync` löscht den Eintrag. REST-Endpunkt `GET /api/portfolio/analysis-report` (`PortfolioAnalysisReportController` Z. 48) liest ausschließlich über diesen Cachepfad; `POST /api/portfolio/cache/reset` invalidiert.

## 3. FX

### `FxRateService`
Datei: `FinanceManager.Infrastructure/Securities/FxRateService.cs`

`GetRateAsync(currencyCode, date, ct)`: EUR → hart `1m` (Source `Fixed`). Sonst: neueste gespeicherte Rate `<= date` aus `CurrencyExchangeRates`; bei Fehlen Provider-Abruf unter per-Währungs-Semaphore (`FillGates`, ConcurrentDictionary), Persistenz des Ergebnisses mit Unique-Index-Race-Behandlung. Letzter Fallback: **früheste** gespeicherte Rate der Währung, wenn der Provider nichts liefert; `null` nur bei völlig leerem Bestand. Es gibt keine Staleness-Kennzeichnung in der Rückgabe — `FxRate` ist nur `(Date, RatePerEur, Source)` (`FinanceManager.Application/Securities/FxRate.cs`); das Kursdatum lässt das Alter aber grundsätzlich erkennen. Semantik `RatePerEur` = Fremdwährung je 1 EUR, Umrechnung nach EUR per Division (belegt in `FmSecuritiesAnalysisTool`: `openQuantity × close / fxRate`).

### `FrankfurterFxRateProvider`
Datei: `FinanceManager.Web/Services/FrankfurterFxRateProvider.cs`

`IFxRateProvider`-Implementierung gegen die Frankfurter-API (`{base}/{date}?from=EUR&to={ccy}`), konfigurierbar über `FxOptions` (`Enabled`, `BaseUrl`), ein Retry bei transienten Fehlern, `null` bei Fehlschlag. Quellname `Frankfurter`. Registrierung als named HttpClient `Frankfurter` (`HttpClientExtensions.cs`). Es existiert **kein** manueller Kurseingabe-Mechanismus und kein benutzereigener FX-Bestand — der Persistenzpool ist global.

### Verwendung
Aktuell einziger fachlicher Verbraucher außerhalb der Infrastruktur: `FmSecuritiesAnalysisTool` (`includeEurValue`, `includeStatistics` mit `marketValueEur`/`totalMarketValueEur`). Der Depot-Analysebericht und die Security-Listen nutzen FX nicht.

## 4. Kontoauszug-Entwürfe

### `StatementDraftService.SaveEntryAllAsync`
Datei: `FinanceManager.Infrastructure/Statements/StatementDraftService.cs` (ab Z. 214)

Patch-Semantik über `StatementDraftSaveEntryAllRequest` (null = löschen/nicht ändern je Feld): `ContactId`, `IsCostNeutral`, `SavingsPlanId` (mit umfangreicher Domänenvalidierung: Self-Kontakt, Kontoeignung, kein verlinktes Konto — `DomainValidationException` mit Fehlercodes), `ArchiveOnBooking`, `SecurityId`/`TransactionType`/`Quantity`/`FeeAmount`/`TaxAmount`, `SplitDraftId`/`ClearSplit`, `PostingType`. **Kernfelder (BookingDate, ValutaDate, Amount, Subject, RecipientName, CurrencyCode, BookingDescription) sind im SaveEntryAll-Request nicht enthalten** — dafür existiert separat `UpdateEntryCoreAsync` (`IStatementDraftService` Z. 236), das vom MCP-Tool `fm_statement_draft_edit` (Operation `updateEntry`) mit Merge-Semantik genutzt wird.

Auto-Klassifizierung: `ClassifyInternalAsync`/`ClassifyHeader` in `StatementDraftService.Classification.cs` (Z. 153/464) — Pipeline-Klassifikation des Entwurfs; `assignAccount` im MCP-Tool stößt eine Reklassifizierung an. Der Buchungsprozess validiert vor Ausführung (`ValidateCoreAsync`).

## 5. MCP-Infrastruktur

- Vertragsstruktur: je Tool eine Descriptor-Klasse (`McpToolDescriptorBase` mit JSON-Schema, `Name`, `Description`, `SecurityClass`, `RequiredScopes`) plus Handler (`IMcpToolHandler.InvokeAsync`). Dispatch über `McpToolDispatcher` (Z. 156: Auflösung per `IEnumerable<IMcpToolHandler>`), synchron oder als Queue-Execution (`IAiActionExecutionEngine`).
- Berechtigungen: Scope-System `McpDataType` × `McpRightKind` (z. B. `(Buchungen, Lesen)`), Record-Level-Filterung über `McpRecordScopeFilter` (dimensionsabhängig: AccountType, ContactCategory, SecurityCategory, SavingsPlanCategory), Owner immer aus dem Auth-Kontext (`context.Access.OwnerUserId`).
- Untrusted-Data-Konvention: freie/importierte Texte stehen in einem `untrusted_data`-Wrapper (in 34 der 38 Tool-Dateien verwendet); numerische Werte, IDs, Datumswerte und Systemmetadaten sind strukturierte Top-Level-Felder (Konvention mit Verweis auf sicherheitskonzept.md §5.2).
- `fm_securities_analysis` (`FmSecuritiesAnalysisTool`): read-only, bereits mit opt-in FX-Bewertung (`includeEurValue`) und Statistik ohne währungsübergreifende Fehlsumme (`totalMarketValue` nur bei einheitlicher Währung). `openQuantity` kommt unverändert aus dem storno-blinden `SecurityService`.
- `fm_postings_query` (`FmPostingsQueryTool`): liefert `{ postings = [...] }` — **ohne** `totalCount`/`hasMore`; die Record-Filterung läuft nach der DB-Abfrage in-memory über die bereits gepagte Menge (skip/take vor dem Filter).
- `fm_statement_draft_edit` (`FmStatementDraftEditTool`): Operationen `updateEntry` (Merge der Kernfelder mit Plausibilitätsprüfung `McpStatementDraftGuards.ValidateEntryCore` und Audit-Feldänderungen), `addEntry`, `deleteEntry`, `resetDuplicate`, `assignAccount` (mit Pipeline-Reklassifizierung). Zuordnungsfelder (Kontakt, Sparplan, Wertpapier, Gebühren etc.) sind über das Tool **nicht** editierbar — sie existieren nur im REST-Pfad (`SaveEntryAllAsync`).
- Es existiert kein Aggregations-Endpunkt für Buchungssummen (`fm_postings_aggregate` o. ä.) und kein MCP-Tool für den Depot-Analysebericht. Nächstliegende vorhandene Tools: `fm_reporting_aggregate` (`FmReportingAggregateTool`, report-/favoritenbasiert) und `fm_accounts_overview` (Salden je Konto aus `CurrentBalance`, Z. 108).
