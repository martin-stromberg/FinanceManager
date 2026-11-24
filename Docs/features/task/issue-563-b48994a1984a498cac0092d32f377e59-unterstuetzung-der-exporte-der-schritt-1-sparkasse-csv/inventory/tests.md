# Tests — Bestandsaufnahme (Schritt 1: Sparkasse-CSV)

## Test-Ausgangszustand vor der Umsetzung

- **Zeitpunkt (mit Zeitzone):** 2026-11-24, ~04:21–04:30 Uhr (UTC+0100, lokale Systemzeit)
- **Branch und Commit-ID:** `task/issue-563-b48994a1984a498cac0092d32f377e59-unterstuetzung-der-exporte-der-schritt-1-sparkasse-csv`, `git rev-parse HEAD` = `3309e1a6ef89bcea125a1d3f4c20047232bf5566` („chore: Schritt-Tracking angelegt, Schritt 1 in Arbeit")
- **Uncommittete Änderungen im getesteten Stand:** nur untracked — `Docs/features/task/issue-563-…-schritt-1-sparkasse-csv/` (diese Inventur) und `_scraptchpad/` (Beispiel-Exportdateien); **keine** Produktivcode- oder Teständerungen.
- **Testumgebung und Runtime-/SDK-Versionen:** Windows, `dotnet --version` = `11.0.100`; `global.json` aktiviert den `Microsoft.Testing.Platform`-Runner (kein VSTest); Zielframework der Testprojekte `net10.0`.
- **Ermittelte Testsuiten und Quellen der Testbefehle:** drei Suiten — `FinanceManager.Tests` (Unit), `FinanceManager.Tests.Integration`, `FinanceManager.Tests.E2E` (Playwright, in CI `continue-on-error`). Testbefehle aus `.github/workflows/{pr-staging-ci,staging-ci,release}.yml` und `CI-CD.md`. MTP-Runner: Runner-Argumente hinter `--`; Filter über Erweiterungsoption `--filter` (VSTest-Filter-Syntax) möglich.
- **Projektweite Baseline (referenziert):** `Docs/projects/task/issue-563-…-unterstuetzung-der-exporte-der/inventory/tests.md` — Lauf vom 2026-11-23 auf Commit `776ab2db`: Unit **2511/0/0**, Integration **179/0/0**, E2E **176 ausgeführt / 167 bestanden / 9 fehlgeschlagen** (dort dokumentiert; überwiegend Playwright-Timeouts, kein Fehlschlag in der Kontoauszugs-Pipeline). Seitdem nur Doku-Commits (`d92e1c6d`, `3309e1a6`) — keine Code-/Teständerung, daher keine Abweichung zu erwarten und festgestellt.

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| Statements-Teilsuite | `dotnet test FinanceManager.Tests --no-build --results-directory <feature>/inventory/test-results -- --filter "FullyQualifiedName~FinanceManager.Tests.Statements|FullyQualifiedName~StatementDraftClassificationTests" --report-xunit-trx --report-xunit-trx-filename test-results-statements.trx` | Repo-Root | `0` | 150 | 0 | 0 | [statements-console.log](test-results/statements-console.log), [test-results-statements.trx](test-results/test-results-statements.trx) (TRX-Counters: `total=150 executed=150 passed=150 failed=0`) |

Hinweis zum Filter: `FullyQualifiedName~FinanceManager.Tests.Statements` allein erfasst nur 131 Tests — `StatementDraftClassificationTests.cs` deklariert **keinen** Namespace (globale Klasse). Der OR-Zweig `|FullyQualifiedName~StatementDraftClassificationTests` ergänzt ihre 19 Tests; der Ausschnitt deckt damit alle 14 Testklassen-Dateien unter `FinanceManager.Tests/Statements/` ab.

### Nachgewiesene bestehende Testfehler

Im Statements-Ausschnitt **keine** (150/150 bestanden). Projektweit dokumentiert: 9 E2E-Fehlschläge im Vorgänger-Baseline-Lauf (siehe Verweis oben) — davon betroffen: `HomeMassImportPlaywrightTests.UploadIngCsvNewFormat_ViaUi_ShouldImportWithoutReviewDialog` (URL-Assertion, nicht Parser). Keine Aussage über nicht ausgeführte Tests außerhalb des Ausschnitts.

### Testlücken und Ausführungsprobleme

- **Nicht ausgeführte Suiten in dieser Inventur:** vollständiger Unit-Lauf, Integration, E2E — durch die dokumentierte Projektbaseline vom Vortag auf `776ab2db` abgedeckt (seitdem nur Doku-Commits); hier ausdrücklich keine neue Aussage.
- **Infrastruktur-Beobachtungen (keine Testfehler):**
  - `dotnet test FinanceManager.Tests -- --help` schlägt mit Exit-Code 12 fehl — der MTP-Testhost lehnt `--help` über den dotnet-test-Kanal ab („Ausführungsmodus 'help', aber 'dotnet test' 'run' erwartet"). Filter-/Report-Argumente hinter `--` funktionieren dagegen.
  - `dotnet test` ohne Projektargument führt auf diesem Stand **alle drei** Suiten (inkl. E2E/Playwright) aus — für Teilläufe immer das Projekt angeben.
- **Keine Sparkasse-CSV-Tests vorhanden** — die für diesen Schritt geforderten Parser-Tests existieren noch nicht (konsistent zur fehlenden Produktivfunktion). Vorlagen: die vier `_scraptchpad/*-umsatz-*.CSV`-Beispieldateien (untracked).

## Testklassen (`FinanceManager.Tests/Statements/`)

### `StatementParserAdapterTests` (349 Z., 9 `[Fact]`/`[Theory]` = 11 Testfälle)
Zentrale Parser-Konventions-Referenz für neue Parser-Tests.
- `Parse_ShouldReturnNull_WhenFileNotRecognized` — unbekannter Inhalt → `null` (kein Throw, keine leere Liste).
- `Parse_BackupJson_ShouldReturnSingleElementList_WhenValid` — gültiges Backup-NDJSON → genau 1 `StatementParseResult`.
- `Parse_ShouldReturnNull_ForTemplateParsers_WhenFileTypeDoesNotMatch` (`[Theory]`, 3 Dateiendungen) — alle 5 Parser gegen Fremdinhalt → `null`; **Endungsunabhängigkeit** ist ausdrücklich Testgegenstand.
- `Parse_IngCsv_ShouldReturnSingleElementList_WhenValidSingleBlockContent` / `…IngCsvNewFormat…` — Inline-CSV-Strings (`\r\n`), echtes `ING_Csv_StatementFile` + `Encoding.UTF8.GetBytes`, `Load` → `Parse` → Einzelresult; Feld-Assertions auf `BookingDate`, `ValutaDate`, `Counterparty`, `PostingDescription`, `Subject`, `Amount`, `CurrencyCode` (negatives Vorzeichen, Dezimalkomma).
- `Parse_ShouldReturnMultipleResults_ForCollectionAccountCSV` / `…IngCsvNewFormat…` — Sammeldatei mit zwei `IBAN;`-Blöcken → `result.Count > 1`.
- `Parse_IngPdfSparbriefTemplate_…` / `Parse_IngPdfLegacyTemplate_…` — PDF-Template-Regressionstests über Fake-`ReadContent`.

### `MassImportOrchestratorTests` (358 Z., 6 `[Fact]`)
- `ProcessAsync_ShouldSkipDialogAndImport_WhenPolicyIsOnMissingAndFileIsComplete` u. a. — Dialog-/Ausführungslogik des Massenimports; `CreateFixture`-Hilfsmethode (Z. 274) mit Moq-Stubs.

### `StatementDraftServiceTests` (677 Z., 19 `[Fact]`)
- `CreateDraftAsync_ShouldReturnEntries_AndAutoDetectAccount_WhenSingleAccount` u. a. — End-to-End `CreateDraftAsync` über Backup-JSON-Inline-Bytes; Setup-Konvention: In-Memory-SQLite + `ServiceCollection` mit manuell registrierten `IStatementFile`/`IStatementFileParser` (Z. 37–118).

### `StatementDraftClassificationTests` (19 `[Fact]`, **globaler Namespace**)
- Duplikaterkennung (`AlreadyBooked`), Kontakt-/Sparkassen-Konto-Autoerkennung, `IsAnnounced`-Status — referenziert für das Duplikat-Akzeptanzkriterium.

### `StatementDraftImportSplitTests` (7 `[Fact]`/`[Theory]` = 13 Fälle) / `StatementDraftUploadGroupSplitTests` (3)
- Draft-Splitting (`ImportSplitMode`-Modi, Schwellwerte, `(Teil n)`-Labels, `UploadGroupId`).

### Weitere Klassen (jeweils unveränderte Bestandslogik)
`StatementDraftBookingTests` (39), `StatementDraftLinkingTests` (9), `StatementDraftPersistenceTests` (4), `StatementDraftSavingsPlanLinkedAccountTests` (7), `StatementDraftSecurityClassificationTests` (3), `StatementDraftServiceTests_CollectionAccount` (3), `StatementDraftSplitLinkTests` (9), `BudgetImpactEvaluationServiceTests` (5).

## Hilfsmethoden und Testmuster

- **Inline-`IStatementFile`-Fakes** (`StatementParserAdapterTests.cs`:18–32): `FakeIngPdfStatementFile` (override `ReadContent`), `FakeLineStatementFile` (Zeilen + `Load => true`) — Muster für Parser-Tests ohne Datei-Bytes.
- **`CreateIngCsvBytes`** (Z. 34–35): `Encoding.UTF8.GetBytes` — für Encoding-Varianten (z. B. cp1252) analog `Encoding.GetEncoding(1252).GetBytes` nach `Encoding.RegisterProvider`.
- **Negativtest-Konvention:** Parser gegen Fremdinhalt → `Assert.Null(result)`; keine Exceptions erwartet.
- **Infrastruktur-Setup:** `new SqliteConnection("DataSource=:memory:")` + `AppDbContext` + `EnsureCreated`, Owner-`User` + `Contact(Self)` anlegen, `NullLogger<T>.Instance`, `TestCurrentUserService`, `StubAccountService` (`FinanceManager.Tests/TestHelpers/`), `StubStatementFileFactory`/`StubKnownContactCatalog` als lokale Stubs in den Testklassen.
- **Testdaten für Schritt 1:** `_scraptchpad/20261121-454091869-umsatz-{csv,camt52v2,camt52v8,mt940}.CSV` — drei Header-Varianten (17/16/11 Spalten), alle Felder quotiert, `;`-Trenner, `TT.MM.JJ`-Datumsformat, `Auftragskonto` = `DE60400501500454091869`.
