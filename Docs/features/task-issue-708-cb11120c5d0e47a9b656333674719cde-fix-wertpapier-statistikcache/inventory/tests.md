# Tests — Bestandsaufnahme

## Testklassen

### `StatementDraftBookingTests`
Datei: `FinanceManager.Tests/Statements/StatementDraftBookingTests.cs`

- `Booking_CreatesSecurityTradeFeeTaxPostings_WithSixDecimalQuantity_AndSumsToEntryAmount_ForBuy` (Zeile 822) — Security-Buchung erzeugt Trade/Fee/Tax-Postings mit korrekten Beträgen
- `Booking_CreatesSecurityPostings_ForSell_WithExpectedSigns_AndSumsToEntryAmount` (Zeile 869) — Vorzeichenkonvention beim Verkauf
- `Booking_CreatesSecurityPostings_ForDividend_QuantityOptional_AndSumsToEntryAmount` (Zeile 915) — Dividendenbuchung
- `Booking_Fails_ForSecurityMissingTransactionType` / `...MissingQuantity` / `...WhenSecurityProcessingDisabledForAccount` / `...WhenSecurityFeePlusTaxExceedsAmount` (Zeilen 701–790) — Validierungsfälle
- `BookAsync_SecurityPosting_InvalidatesPortfolioAnalysisReportCache` (Zeile 1092) — **bestehender Mock-Verify-Test: Portfolio-Cache wird bei Security-Buchung invalidiert (`Times.Once`, Verify um Zeile 1124)**
- `BookAsync_NormalPostingOnNonSecurityAccount_DoesNotInvalidatePortfolioAnalysisReportCache` (Zeile 1134) — Negativfall ohne Security-Bezug (`Times.Never`, Verify um Zeile 1168)

Diese beiden Cache-Tests sind das direkte Muster für die zu erwartenden Return-Cache-Tests: `StatementDraftService` wird dort mit gemocktem `IPortfolioAnalysisReportCacheService` instanziiert (optionale Konstruktorabhängigkeit).

### `PostingReversalServiceTests`
Datei: `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs`

- `ReversePostingAsync_StatementDraftEntry_ShouldAssignSecurity_WithFeesAndTaxes` (Zeile 847) — Storno von Security-Buchungen inkl. Gebühren/Steuern
- `ReversePostingAsync_ShouldInvalidatePortfolioCache_WhenReversalIncludesSecurityPosting` (Zeile 898) — Portfolio-Cache-Invalidierung beim Security-Storno (Verify um Zeile 926)
- `ReversePostingAsync_ShouldNotInvalidatePortfolioCache_WhenReversalHasNoSecurityPosting` (Zeile 934) — Negativfall (Verify um Zeile 951)
- `ReversePostingAsync_ShouldNotThrow_WhenPortfolioCacheServiceIsNull` (Zeile 959) — Optionalitätsfall der Cache-Abhängigkeit
- `CanReverseAsync_ShouldReturnInvalid_When...` (Zeilen 298–391) — Validierungsfälle (nicht gefunden, nicht Besitzer, bereits storniert, selbst Storno, Gruppe teilweise storniert)

### `ReturnAnalysisCacheTests`
Datei: `FinanceManager.Tests/Securities/ReturnAnalysisCacheTests.cs` (21 Facts)

- `GetOrCreateAsync_Should_CallFactory_On_CacheMiss` / `..._ReturnCachedValue_On_CacheHit` — Cache-Grundverhalten
- `InvalidateAsync_Should_RemoveCachedEntries_WithMatchingPrefix` — **präfixbasierte Invalidierung (Kernmechanik der selektiven Invalidierung)**
- `InvalidateAsync_Should_NotRemoveEntries_WithDifferentPrefix` — **Selektivitätsnachweis: fremde Einträge bleiben erhalten**
- `GetOrCreateAsync_Should_NotCacheResult_When_FactoryReturnsNull` — null wird nicht gecacht
- `GetOrCreateAsync_Should_CallFactoryAgain_When_EntryHasExpired` — TTL-Verhalten
- `InvalidateAsync_Should_NotThrow_When_CacheIsEmpty`, `GetOrCreateAsync_Should_NotThrow_When_CalledConcurrently` — Robustheit

### `ReturnAnalysisServiceTests`
Datei: `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs` (56 Testmethoden)

- Umfassende Berechnungstests für KPIs, TWR, Sparkline, Benchmark, Cashflows
- Regressionstest zur Sell-Vorzeichenkonvention (Zeilen 1792–1840): Verkäufe werden mit negativer Menge gespeichert

### `PostingReversalDomainTests`
Datei: `FinanceManager.Tests/Domain/PostingReversalDomainTests.cs` — Domänenregeln von `SetReversedBy`/`SetReversalFor` (Doppelstorno wirft etc.)

### `SecurityPriceServiceUpsertTests` (Querschnitt)
Datei: `FinanceManager.Tests/Infrastructure/Securities/SecurityPriceServiceUpsertTests.cs` — Zeilen 207/236/288 verifizieren, dass Kurs-Upserts nur den Portfolio-Cache invalidieren; bestehendes Verhalten festgezurrt.

## Hilfsmethoden

### `TestReturnAnalysisLocalizer`
Datei: `FinanceManager.Tests/TestHelpers/TestReturnAnalysisLocalizer.cs` — Lokalisierungs-Testdouble für Return-Service-Tests.

### Testinfrastruktur allgemein
- Unit-Tests (`FinanceManager.Tests`): SQLite/In-Memory-EF-Core bzw. Mocks; `StatementDraftService` wird in den Buchungstests direkt mit gemockten optionalen Abhängkeiten instanziiert.
- Integrations-Tests (`FinanceManager.Tests.Integration`): `WebApplicationFactory` mit In-Memory-SQLite, 7 min Laufzeit.
- E2E-Tests (`FinanceManager.Tests.E2E`): Playwright 1.66.0 (NuGet `Microsoft.Playwright`), Best-effort in CI (`continue-on-error: true`).

## Baseline-Testläufe (2026-12-19)

Evidenzdateien: `inventory/test-results/` (`restore.log`, `build-*.log`, `unit-tests.log`/`.trx`, `integration-tests.log`/`.trx`, `e2e-tests.log`).

| Teststufe | Ergebnis | Dauer | Evidenz |
|-----------|----------|-------|---------|
| Unit (`FinanceManager.Tests`) | **3423 bestanden, 0 fehlgeschlagen, 0 übersprungen** | ~56 s | `test-results/unit-tests.log`, `unit-tests.trx` |
| Integration (`FinanceManager.Tests.Integration`) | **245 bestanden, 0 fehlgeschlagen, 0 übersprungen** | 7 m 10 s | `test-results/integration-tests.log` (Zusammenfassung am Dateiende), `integration-tests.trx` |
| E2E (`FinanceManager.Tests.E2E`) | siehe unten | — | `test-results/e2e-tests.log` |

**Aussage zum Baseline-Stand:** Es gibt keine vorhandenen Testfehler — Unit- und Integrations-Suite sind auf dem Ausgangsstand vollständig grün.

### E2E-Hinweis

Der E2E-Baseline-Lauf konnte in dieser Umgebung **nicht** erfolgreich durchgeführt werden: Zwei Versuche (12:20 und 12:33) starteten den Testhost, der sich jedoch jeweils nach wenigen Minuten ohne Ergebnisausgabe und ohne TRX-Datei beendete bzw. der `dotnet test`-Prozess blieb ohne jede weitere Ausgabe hängen (`test-results/e2e-tests.log` enthält nur die Startrampe). Eine Ursache konnte im Rahmen der Bestandsaufnahme nicht ermittelt werden (lokal existieren Playwright-Chromium-Browser mehrerer Revisionen unter `%LOCALAPPDATA%/ms-playwright`; das NuGet-Paket `Microsoft.Playwright` 1.66.0 benötigt eine passende Revision).

Einordnung:

- E2E-Tests sind in der CI (`pr-staging-ci.yml`/`staging-ci.yml`) bewusst **nicht blockierend** (`continue-on-error: true`, Best-effort-Kommentar Zeilen 176–184).
- Als indirekte Referenz existieren projektseitig ältere E2E-Ergebnisse vom 16./17.12. (`FinanceManager.Tests.E2E/TestResults/test-results-e2e-tests.trx`: 310/310 bestanden) — diese stammen jedoch **nicht** vom aktuellen Baseline-Stand und sind nicht Teil der Evidenz.
- `package.json` fordert Node `>=26.13` (CI nutzt Node 26), lokal steht Node 24 zur Verfügung — für die E2E-Ausführung ist jedoch das NuGet-Paket `Microsoft.Playwright` maßgeblich, nicht das npm-Paket.
- Da die Anforderung ausschließlich Backend-Invalidierungslogik betrifft, liegt die maßgebliche Teststufe ohnehin auf Unit-/Integrationsebene; die fehlende E2E-Baseline ist als Umgebungsbefund, nicht als fachliches Risiko zu werten. Vor dem Implementierungsabschluss (Lifecycle-Schritt 10) sollte der E2E-Lauf ggf. erneut bzw. in der CI verifiziert werden.

## Testlücken bezogen auf die Anforderung

1. **Kein Test verifiziert eine Return-Cache-Invalidierung durch Buchung** — weder vollständig noch partiell. Das etablierte Muster (`BookAsync_SecurityPosting_InvalidatesPortfolioAnalysisReportCache`) existiert für den Return-Cache nicht.
2. **Kein Test verifiziert eine Return-Cache-Invalidierung durch Storno** — analog zu `ReversePostingAsync_ShouldInvalidatePortfolioCache_WhenReversalIncludesSecurityPosting` fehlt das Return-Cache-Gegenstück vollständig.
3. **Kein Test zur Selektivität**: Es existiert kein Nachweis, dass Caches unbeteiligter Wertpapiere nach Buchung/Storno erhalten bleiben (Anforderungspunkt 4). `ReturnAnalysisCacheTests.InvalidateAsync_Should_NotRemoveEntries_WithDifferentPrefix` deckt nur die Rohmechanik des Caches ab, nicht die Aufruflogik der Services.
4. **Keine Mehrfach-Invalidierungs-/Deduplizierungstests**: Das Akzeptanzszenario „jede `SecurityId` genau einmal, auch bei mehreren Zeilen desselben Wertpapiers" ist testseitig unabgedeckt.
5. **Integration/E2E:** In `FinanceManager.Tests.Integration` und `FinanceManager.Tests.E2E` existieren **keinerlei** Referenzen auf `IReturnAnalysisService` oder `InvalidateCacheAsync` — der gesamte Return-Cache ist auf diesen Stufen ungetestet.
