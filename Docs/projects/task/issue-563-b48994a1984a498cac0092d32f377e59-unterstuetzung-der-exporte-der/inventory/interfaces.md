# Interfaces — Bestandsaufnahme (Issue #563)

## `IStatementFile`
Datei: `FinanceManager.Infrastructure/Statements/Files/IStatementFile.cs`

Contract der Dateityp-Erkennung; Implementierungen liefern Zeilen-Content. Kein Encoding- oder Typ-Contract — Erkennung liegt bei jeder Implementierung.

| Member | Parameter | Rückgabewert | Zweck |
|--------|-----------|--------------|-------|
| `FileName` | — | `string` | Name der zugeordneten Datei. |
| `Load` | `string fileName`, `byte[] fileBytes` | `bool` | Erkennung + Laden: `true` = diese Implementierung beansprucht die Datei. |
| `ReadContent` | — | `IEnumerable<string>` | Textzeilen des geladenen Inhalts (leer bei keinem Inhalt). |

Implementierungen: `TextStatementFile` (Basis für `ING_Csv_StatementFile`, `Backup_JSON_StatementFile`), `PdfStatementFile` (Basis für `ING_PDF_`, `Sparkasse_PDF_`, `Barclays_PDF_`, `Wuestenrot_PDF_StatementFile`); private `InlineING_CsvStatementFile` innerhalb `ING_CSV_StatementFileParser`.

## `IStatementFileFactory`
Datei: `FinanceManager.Infrastructure/Statements/Files/IStatementFileFactory.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `Load` | `string fileName`, `byte[] fileBytes` | `IStatementFile?` | Erste passende registrierte `IStatementFile` oder `null`. |

## `IStatementFileParser`
Datei: `FinanceManager.Infrastructure/Statements/Parsers/IStatementFileParser.cs` (zugehörige Result-Typen in `FinanceManager.Application/Statements/IStatementFileParser.cs`)

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `Parse` | `IStatementFile statementFile` | `IReadOnlyList<StatementParseResult>?` | Standard-Parse; Liste kann mehrere Results enthalten (z. B. Sammelauszug je IBAN); **`null` = nicht erkannt** — bestehende Konvention, kein Teildatensatz, keine Exception. |
| `ParseDetails` | `IStatementFile statementFile` | `IReadOnlyList<StatementParseResult>?` | Detail-Parse (Wertpapier-Zusatzdaten bei ING; sonst Delegation an `Parse`). |

Implementierungen: `ING_CSV_`, `ING_PDF_`, `Sparkasse_PDF_`, `Barclays_PDF_`, `Wuestenrot_` (`TemplateStatementFileParser`-Basis) sowie `Backup_JSON_StatementFileParser`.

## `IStatementDraftService`
Datei: `FinanceManager.Application/Statements/IStatementDraftService.cs` (365 Zeilen — hier nur die für den Import relevanten Member)

| Methode | Parameter (Auswahl) | Rückgabewert | Zweck |
|---------|---------------------|--------------|-------|
| `CreateDraftAsync` | `ownerUserId, originalFileName, fileBytes, ct` | `IAsyncEnumerable<StatementDraftDto>` | Zentraler Import-Einstieg: Dateityp → Parser → Drafts inkl. Splitting und Klassifikation. |
| `AddStatementDetailsAsync` | `id (ownerUserId), fileName, fileData, ct` | `Task` | `ParseDetails`-Pfad zur Wertpapier-Nachreichung auf vorhandene Entwürfe. |
| `CreateEmptyDraftAsync` | `ownerUserId, originalFileName, ct` | `Task<StatementDraftDto?>` | Leeren Entwurf ohne Datei anlegen. |
| `CreatePreliminaryDraftAsync` | `ownerUserId, accountId, ct, description?` | `Task<StatementDraftDto?>` | Vormerk-Entwurf zu einem Konto. |
| `ClassifyAsync` | `draftId?, entryId?, ownerUserId, ct` | `Task<StatementDraftDto?>` | (Re-)Klassifikation. |
| `CommitAsync` | `draftId, ownerUserId, accountId, format, ct` | `Task<CommitResult?>` | Commit → `StatementImport`+`StatementEntry`; `ImportFormat` wird übergeben. |
| `SetAccountAsync` | `draftId, ownerUserId, accountId, ct` | `Task<StatementDraftDto?>` | Manuelle Kontozuordnung. |
| `BookAsync` / `ValidateAsync` / weitere Entry-Methoden | … | … | Buchung/Validierung/Editierung (nicht Teil der Format-Pipeline). |

## `IMassImportOrchestrator`
Datei: `FinanceManager.Application/Statements/IMassImportOrchestrator.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `ProcessAsync` | `ownerUserId, MassImportBatchRequestDto request, traceId, ct` | `Task<MassImportBatchResultDto>` | Batch-Analyse (+optionale Ausführung) für gemischte Uploads; nutzt `IStatementFileFactory` + alle `IStatementFileParser` zur Erkennung. |

## `IStatementImportQueryService`
Datei: `FinanceManager.Application/Statements/IStatementImportQueryService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `ListImportsAsync` | `ownerUserId, accountId?, from?, to?, skip, take, ct` | `Task<IReadOnlyList<StatementImportListItemDto>>` | Committed Imports listen (Besitzerfilter über `AccountId`→`OwnerUserId`). |
| `CountImportsAsync` | `ownerUserId, accountId?, ct` | `Task<int>` | Anzahl. |
| `GetImportAsync` | `ownerUserId, importId, ct` | `Task<StatementImportListItemDto?>` | Einzelner Import. |
| `ListEntriesAsync` | `ownerUserId, importId, skip, take, ct` | `Task<IReadOnlyList<StatementImportEntryDto>>` | `StatementEntry`-Zeilen eines Imports. |
| `CountEntriesAsync` | `ownerUserId, importId, ct` | `Task<int>` | Anzahl Einträge. |
