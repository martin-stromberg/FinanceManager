# Tasks: Buchungs-, Salden- und Aggregatfortschreibung atomar konsistent machen

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Tests | `PostingAggregateServiceTests_Delta` mit Rot-Tests für negative, positive und Zero-Deltas anlegen | Offen | — |
| 2 | Tests | `AccountBalanceDeltaApplierTests` mit Rot-Tests für Netting, Zero-Skip und fehlende Konten anlegen | Offen | — |
| 3 | Tests | `PostingReversalServiceTests_BalanceConsistency` mit SQLite-Rot-Tests für Einzelstorno, Storno-/Neubuchungskette und 82 Einzelstornos vom 29.05.2026 anlegen | Offen | — |
| 4 | Tests | SQLite-Rollback-Rot-Test für erzwungenen Aggregatfehler im Storno ergänzen | Offen | — |
| 5 | Tests | `StatementDraftBookingTests_PreliminaryConsistency` mit Rot-Tests für exakt einmalige Kompensation/Finaleinrechnung und Rollback anlegen | Offen | — |
| 6 | Tests | `SavingsPlanServiceActualReportTests` um Rot-Nachweis für vollständigen Rollback bei Aggregatfehler erweitern | Offen | — |
| 7 | Logik | `ApplyAmountDeltaAsync` in `IPostingAggregateService` deklarieren | Offen | — |
| 8 | Logik | Delta-Kernlogik in `PostingAggregateService` implementieren und `UpsertForPostingAsync` als kompatiblen Wrapper erhalten | Offen | — |
| 9 | Logik | `AccountBalanceDelta` und `AccountBalanceDeltaApplier` in `FinanceManager.Infrastructure/Accounts` anlegen | Offen | — |
| 10 | Logik | Netting, Zero-Skip, fail-closed Kontenladung und exactly-once `AdjustBalance` im `AccountBalanceDeltaApplier` absichern | Offen | — |
| 11 | Logik | `PostingReversalService.ReversePostingAsync` um gesammelte Salden-Deltas für Bank-Stornopostings innerhalb der bestehenden Transaktion erweitern | Offen | — |
| 12 | Logik | Sicherstellen, dass Storno-Saldenänderungen gemeinsam mit Stornopostings, Aggregaten und Draft committen bzw. zurückrollen | Offen | — |
| 13 | Logik | `ReversePreliminaryPostingsAsync` Originalbeträge vor `ZeroAmount()` erfassen lassen | Offen | — |
| 14 | Logik | Negative Aggregatdeltas für genullte vorläufige Originalpostings anwenden | Offen | — |
| 15 | Logik | Negative Kontosalden-Deltas für genullte vorläufige Bankpostings über `AccountBalanceDeltaApplier` anwenden | Offen | — |
| 16 | Logik | Zero-Marker der vorläufigen Ersetzung aggregat- und saldenneutral belassen | Offen | — |
| 17 | Logik | Finale Buchungen und vorläufige Kompensation in derselben `BookAsync`-Transaktion belassen und gemeinsam committen | Offen | — |
| 18 | Logik | `SavingsPlanService.ReportActualBalanceAsync` für relationale Provider in eine übergreifende Transaktion mit einem gemeinsamen Speichervorgang umstellen | Offen | — |
| 19 | Logik | `IPostingAggregateService` im `SavingsPlanService` als produktiv verbindliche Abhängigkeit behandeln und Testinstanzen produktionsäquivalent anpassen | Offen | — |
| 20 | Tests | Direkte Aggregatdeltatests grün machen | Offen | — |
| 21 | Tests | Reversal-Salden-, Ketten-, Massen- und Rollbacktests grün machen | Offen | — |
| 22 | Tests | Preliminary-Replacement-Tests grün machen | Offen | — |
| 23 | Tests | Savings-Plan-Atomaritätstests grün machen | Offen | — |
| 24 | Testinfrastruktur | `SecurityReversalSeedHelper` für kontoführende produktionsförmige Seeds um konsistente Salden- und Aggregatfortschreibung ergänzen | Offen | — |
| 25 | Testinfrastruktur | Lokale MCP-Integrationstestseeds für reversal-fähige Gruppen produktionsäquivalent um Saldo und Aggregate ergänzen | Offen | — |
| 26 | Integrationstests | MCP-Nachweis in `McpPostingReverseEndToEndTests` oder neuer MCP-Topic-Klasse ergänzen: nach echtem `fm_posting_reverse` zeigt `fm_accounts_overview` die Rohsumme ohne Rebuild | Offen | — |
| 27 | E2E-Tests | Browser-Nachweis ergänzen: nach Storno zeigen `/list/accounts` und `/card/accounts/{id}` denselben persistenten Saldo | Offen | — |
| 28 | E2E-Tests | Durch korrigierte Seeds betroffene E2E-Erwartungen prüfen und nur unrealistische Altannahmen anpassen | Offen | — |
| 29 | Regression | Bestehende Aggregat-, Buchungs-, Storno-, Security- und Sparplantests nach der Umstellung ausführen und unbeabsichtigte Brüche beheben | Offen | — |
| 30 | Abschlussvorbereitung | Implementierungsergebnisse und Testnachweise für die Lifecycle-Reviews und `run-tests` bereitstellen | Offen | — |
