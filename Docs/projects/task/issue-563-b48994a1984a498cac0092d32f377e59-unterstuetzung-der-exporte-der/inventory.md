# Bestandsaufnahme — Issue #563: Unterstützung der Exporte der Sparkasse

Faktische Inventur des Ist-Zustands der Kontoauszugs-Import-Pipeline vor Feature-Arbeit. Nur Analyse — keine Produktivcode- oder Teständerungen. Stand: Branch `task/issue-563-b48994a1984a498cac0092d32f377e59-unterstuetzung-der-exporte-der`, Commit `776ab2dbb53dd3d2cb1bec0bd18b8d87ea2c0017` (Details in [inventory/tests.md](inventory/tests.md)).

## Detaildokumente

- [inventory/models.md](inventory/models.md) — `StatementHeader`, `StatementMovement`, `StatementParseResult`, `StatementDraft`, `StatementDraftEntry`, `StatementImport`, `StatementEntry`, `Account`, `AccountLinkedIban`
- [inventory/logic.md](inventory/logic.md) — `StatementFileFactory`, `TextStatementFile`/`PdfStatementFile`, alle `*_StatementFile`, `TemplateStatementFileParser` + alle Parser, `StatementDraftService`, `MassImportOrchestrator`, DI-Registrierung, Upload-Strecken, ZIP/MT940/camt-Bestand
- [inventory/enums.md](inventory/enums.md) — `ImportFormat`, `MassImportFileType`, `ImportSplitMode`, Draft-/Entry-Status u. a.
- [inventory/interfaces.md](inventory/interfaces.md) — `IStatementFile`, `IStatementFileFactory`, `IStatementFileParser`, `IStatementDraftService`, `IMassImportOrchestrator`, `IStatementImportQueryService`
- [inventory/tests.md](inventory/tests.md) — Testkonventionen, Befehle, Baseline-Läufe + Testergebnis-Belege unter `inventory/test-results/`

## Kernarchitektur (Ist)

Pipeline `IStatementFile` → `IStatementFileParser` → `StatementParseResult` → `StatementDraft` → Klassifikation/Buchung:

1. **Upload** (Controller `StatementDraftsController.UploadAsync`, max. 10 MB, oder `MassImportOrchestrator.ProcessAsync` für Batches ≤50 Dateien à 10 MB / 100 MB gesamt): Datei kommt als `byte[]` an — Dateiendung und Content-Type spielen bei der Erkennung **keine** Rolle.
2. **Dateityp**: `StatementFileFactory.Load` iteriert DI-registrierte `IStatementFile` in fester Reihenfolge (`Barclays_PDF` → `Sparkasse_PDF` → `ING_PDF` → `ING_Csv` → `Wuestenrot_PDF` → `Backup_JSON`); erste Instanz mit `Load == true` gewinnt, sonst `null`.
3. **Parsing**: `StatementDraftService.CreateDraftAsync` bzw. `MassImportOrchestrator.AnalyzeFile` probieren **alle** registrierten `IStatementFileParser` (Reihenfolge: ING_CSV, ING_PDF, Barclays_PDF, Sparkasse_PDF, Wuestenrot, Backup_JSON) und nehmen das erste Result mit `Movements.Any()`. `null` = „nicht erkannt" ist die etablierte Rückgabekonvention.
4. **Drafts**: pro `StatementParseResult` ein `StatementDraft` (Splitting nach `ImportSplitMode`-User-Settings); `Header.IBAN` → Kontozuordnung über `Account.Iban`/`AccountLinkedIban` (owner-gefiltert); Entries via `AddEntry` aus `StatementMovement`-Feldern; Duplikaterkennung in `ClassifyInternalAsync` (BookingDate + Subject + Amount).
5. **Commit** (`CommitAsync`): `StatementImport` + `StatementEntry`; `ImportFormat` ist nur eine übergebene Metadaten-Marke (Csv/Pdf/Backup/Reversal).

## Was existiert

- Generische Parser-Engine `TemplateStatementFileParser` (XML-Templates, `keyvalue`/`table`/`dynTable`-Sektionen, Regex/Fixed-Width-Felder, de-DE-Datums-/Betragsparsing, `IsPreview`-Logik) — Basis aller Bank-Parser außer Backup.
- PDF-Erkennung/`-Extraktion` über `PdfStatementFile` (PdfPig, Pipe-getrennte Tabellenzeilen); Sparkasse hat mit `Sparkasse_PDF_StatementFile` + `Sparkasse_PDF_StatementFileParser` bereits einen **PDF**-Pfad.
- `TextStatementFile` mit BOM-/Encoding-Erkennung (UTF-8/16, CP1252/850/28591/437).
- Massenimport mit Typklassifikation (`AccountStatement`/`SecurityPrices`/`Unknown`) und Bankableitung aus dem `IStatementFile`-**Klassennamen** (`ResolveStatementService`: `Contains("Sparkasse")` → `"sparkasse"`).
- ZIP-Verarbeitung ausschließlich im `BackupService` (`ZipArchive`, harte Limits: 1 Eintrag, `backup.ndjson`/`backup-*`, 100 MB komprimiert, Kompressionsratio ≤25).

## Was fehlt (gegenüber Anforderung Issue #563)

- **Sparkasse-Transaktions-CSV** (17-Spalten mit `Kategorie`, 16-Spalten camt.052-v2, 16-Spalten camt.052-v8, MT940-as-CSV 11-Spalten): kein `IStatementFile`-Typ und kein Parser erkennt Sparkasse-CSV; die vorhandene Sparkasse-Erkennung greift nur für PDF. Ein CSV-Upload würde aktuell durch alle Typen fallen (`TextStatementFile` lädt ihn zwar, aber `ING_Csv_StatementFile` verlangt `Bank;ING`, `Backup_JSON_StatementFile` JSON-Header → `null` → „unbekannt").
- **MT940/SWIFT-Text** (`:20:`/`:25:`/`:61:`/`:86:`-Blöcke): kein Parser, keine Tag-Struktur-Behandlung, keine Mehrfach-Block-Iteration, keine `MREF/CRED/DEBT`-Referenzextraktion. Als Textdatei zwar von `TextStatementFile` ladbar, aber ohne erkennenden `IStatementFile`-Typ/Parser.
- **camt.052-XML in ZIP**: kein ZIP-fähiger `IStatementFile`-Container in der Statement-Pipeline (`TextStatementFile` lehnt Binärinhalte via NUL-Byte-Heuristik ab, PDF-Typen scheitern an `%PDF-`-Signatur), kein XML/ISO-20022-Parsing, kein NuGet dafür; Namespaces `camt.052.001.02`/`.08` unbekannt. ZIP existiert nur im Backup-Kontext mit Ein-Eintrag-Limit.
- **Enum**: `ImportFormat` kennt nur `Csv/Pdf/Backup/Reversal` — kein MT940-/camt-/ZIP-spezifischer Wert (reine Metadaten, kein Blocker für die Pipeline).
- `StatementDraftService`-Konstruktor-Fallback-Liste (ohne DI-Parser-Injektion) enthält keinen `Sparkasse_PDF_StatementFileParser` — relevant nur für direkt instanziierte Services.

## Testergebnisse (Baseline)

| Suite | Ergebnis | Beleg |
|-------|----------|-------|
| `FinanceManager.Tests` | 2511 / 0 / 0 (bestanden/fehlgeschlagen/übersprungen), Exit 0 | [tests.md §4.1](inventory/tests.md) |
| `FinanceManager.Tests.Integration` | 179 / 0 / 0, Exit 0 | [tests.md §4.2](inventory/tests.md) |
| `FinanceManager.Tests.E2E` | 176 ausgeführt: 167 bestanden / 9 fehlgeschlagen (Playwright-Timeouts/Assertions, Details [tests.md §4.3](inventory/tests.md)) | `test-results/e2e/test-results-e2e.trx` |
