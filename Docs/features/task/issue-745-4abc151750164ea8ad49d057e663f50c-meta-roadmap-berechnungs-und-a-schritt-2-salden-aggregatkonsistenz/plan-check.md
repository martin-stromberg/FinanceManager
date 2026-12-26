# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|---|---|---|---|
| 1. Buchung → Storno → Neubuchung: Saldo und Aggregate nach jedem Schritt ohne Rebuild korrekt | Szenario 1 und 2; Programmablauf „Einzelstorno mit Salden- und Aggregatfortschreibung" sowie „Wiederholte Storno-/Neubuchungskette"; Umsetzungsschritt 4 (Einzelstorno atomar korrigieren) | `ReversePostingAsync_BankPosting_AdjustsCurrentBalanceByInvertedAmount`, `ReversePostingAsync_ReversalChain_MatchesRawBankSumWithoutRebuild` in `PostingReversalServiceTests_BalanceConsistency` (SQLite) | Abgedeckt |
| 2. Massen-Rückabwicklung von 82 Buchungen ohne divergierende Salden/Aggregate | Szenario 3 (82 Buchungen vom 29.05.2026, 82-mal vorhandene Einzelstorno-Operation, kein Rebuild, keine Massen-API); Umsetzungsschritte 3–4 | `ReversePostingAsync_EightyTwoSingleReversals_LeavesZeroBalanceAndAggregates` | Abgedeckt |
| 3. Ersetzung vorläufiger Buchungen ohne doppelte/fehlende Beträge in `CurrentBalance` und Aggregaten | Szenario 4; Programmablauf „Ersetzung vorläufiger Buchungen" (Originalbetrag vor `ZeroAmount()` erfassen, negatives Aggregatdelta via `ApplyAmountDeltaAsync`, negatives Salden-Delta via `AccountBalanceDeltaApplier`, Zero-Marker neutral, alles in der `BookAsync`-Transaktion); Umsetzungsschritt 5 | `BookAsync_PreliminaryReplacement_NetsOriginalAndFinalAmountExactlyOnce` in `StatementDraftBookingTests_PreliminaryConsistency` | Abgedeckt |
| 4. Erzwungene Abbrüche hinterlassen keine persistent teilaktualisierten Salden/Aggregate | Szenarien 5 und 6; explizite SQLite-Pflicht statt InMemory für Transaktionsbeweise (Abschnitt „Seiteneffekte und Risiken"); Umsetzungsschritte 4–6 | `ReversePostingAsync_AggregateFailure_RollsBackPostingsBalanceAndAggregates`, `BookAsync_PreliminaryReplacementFailure_RollsBackOriginalBalanceAndAggregates`, `ReportActualBalanceAsync_AggregateFailure_RollsBackPostingAndAggregate` | Abgedeckt |
| 5. UI-Übersicht, UI-Detail und MCP liefern denselben aktuellen Kontosaldo | Szenario 7; Programmablauf „Konsistente Lesepfade (unverändert)"; Umsetzungsschritt 7 | E2E: `ReverseSecurityPosting_AfterReversal_AccountOverviewAndCardShowSameBalance` (`PostingReversalPlaywrightTests` bzw. neue Topic-Klasse); Integration: `FmPostingReverse_CompletedReversal_AccountsOverviewShowsRawBankSum` (`McpPostingReverseEndToEndTests`) | Abgedeckt |
| 6. Rohsummen-Semantik inkl. invertierter Storno-Vorzeichen durch Regressionstests belegt | Rohsumme als kanonische Wahrheit in Übersicht, Scope und allen Szenario-Erwartungen festgeschrieben; expliziter Vergleich Rohsumme/`CurrentBalance`/Aggregate im Ketten- und Massenablauf | `ReversePostingAsync_ReversalChain_MatchesRawBankSumWithoutRebuild`, `ReversePostingAsync_EightyTwoSingleReversals_LeavesZeroBalanceAndAggregates`, `FmPostingReverse_CompletedReversal_AccountsOverviewShowsRawBankSum` | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

Nicht ausgefüllt — Status `Plan vollständig`.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|---|---|---|
| Storno über Browser, danach UI-Übersicht `/list/accounts` und UI-Detail `/card/accounts/{id}` mit identischem persistentem Saldo (Kriterien 1 und 5) | `PostingReversalPlaywrightTests` bzw. fokussierte neue Topic-Klasse in `FinanceManager.Tests.E2E/Tests/Postings/`, mit produktionsäquivalentem Seed über korrigierten `SecurityReversalSeedHelper` | Abgedeckt |
| MCP-Lesepfad `fm_accounts_overview` nach echtem `fm_posting_reverse`-Approvalflow ohne Rebuild (Kriterien 5 und 6) | `McpPostingReverseEndToEndTests` bzw. benachbarte MCP-Topic-Klasse (Integrationstest auf Protokollebene) | Abgedeckt |

## Fehlende oder unvollständige Planbestandteile

Nicht ausgefüllt — Status `Plan vollständig`.

## Hinweise

- Die Pflichtbestandteile sind vollständig vorhanden: deltaorientierte Aggregat-API (`ApplyAmountDeltaAsync` in Interface und Implementierung, `UpsertForPostingAsync` als kompatibler Wrapper), exactly-once Kontosalden-Deltas (`AccountBalanceDeltaApplier` mit Netting, Zero-Skip, fail-closed Kontenladung, höchstens ein `AdjustBalance` je Konto, kein eigener Speichervorgang), atomare Preliminary-Ersetzung innerhalb der bestehenden `BookAsync`-Transaktion, atomare SavingsPlan-Istmeldung mit genau einem Speichervorgang in einer übergreifenden relationalen Transaktion, 82-Einzelstorno-Nachweis vom 29.05.2026 und SQLite-basierte Rollback-Nachweise für alle drei Abbruchpfade.
- Scope-Ausschlüsse tragen die Nicht-Ziele der requirement.md exakt und vollständig (kein Integritätsmonitor/Reconciliationslauf, keine Wertpapier-/FIFO-Änderung, keine Aggregations-API aus #739, kein MCP-Vertragsausbau, keine Migration/Datenänderung, keine Massen-Storno-API, kein Merge/Push/PR, kein `_scratchpad`). Es wurden keine spekulativen Extras gefunden; die einzige neue Produktivklasse ist der interne `AccountBalanceDeltaApplier`, der in der Anforderung ausdrücklich als zulässige interne Hilfslogik benannt ist.
- Formale Kleinigkeit ohne inhaltliche Lücke: Die Szenarien 2, 5, 6 und 7 haben keinen eigenständig überschriebenen „Ablauf"-Abschnitt; der Ablauf ist jedoch jeweils im Ausgangszustand bzw. in den detaillierten Programmabläufen (inkl. beteiligter Klassen) vollständig beschrieben. Bei einer Planüberarbeitung kann der Implementierer die Ablauf-Schritte direkt aus dem Abschnitt „Programmabläufe" übernehmen.
- Implementierungsrelevant: Transaktions- und Rollbacknachweise dürfen nicht mit dem EF-InMemory-Provider erfolgen (keine echten relationalen Transaktionen); der Plan schreibt SQLite zwingend vor — das ist in den Tests konsequent einzuhalten. Ebenso ist die Entfernung der Konstruktor-Optionalität des Aggregatservices im `SavingsPlanService` ein Breaking Change für bestehende Testinstanzen, die der Plan im Abschnitt „Betroffene bestehende Tests" bereits einpreist.
