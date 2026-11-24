# Enums — Bestandsaufnahme (Issue #563)

Import-relevante Aufzählungen. Neue Enum-Mitglieder müssen laut `AGENT.md` in `FinanceManager.Tests/Common/EnumCoverageTests.cs` ergänzt werden (der Test assertiert die vollständige Memberliste).

## `ImportFormat`
Datei: `FinanceManager.Shared/Dtos/Statements/ImportFormat.cs`

Nur Commit-Metadaten (`StatementImport.Format`); steuert keine Parser-Logik.

| Wert | Bedeutung |
|------|-----------|
| `Csv = 0` | Komma-/Semikolon-getrennte Werte |
| `Pdf = 1` | PDF |
| `Backup = 2` | Backup-NDJSON |
| `Reversal = 3` | Storno/Korrektur einer Buchung |

## `MassImportFileType`
Datei: `FinanceManager.Shared/Dtos/Statements/MassImportDtos.cs` (Z. 24–40)

| Wert | Bedeutung |
|------|-----------|
| `Unknown = 0` | Dateityp nicht erkannt → Prüf-Dialog |
| `AccountStatement = 1` | Kontoauszugsdatei |
| `SecurityPrices = 2` | Wertpapierkursdatei |

## `MassImportDialogPolicy`
Datei: `FinanceManager.Shared/Dtos/Statements/MassImportDtos.cs` (Z. 8–19)

| Wert | Bedeutung |
|------|-----------|
| `AlwaysConfirm = 0` | Dialog immer anzeigen |
| `OnMissingInformation = 1` | Dialog nur bei fehlenden Angaben |

## `MassImportFileExecutionStatus`
Datei: `FinanceManager.Shared/Dtos/Statements/MassImportDtos.cs` (Z. 45–66)

| Wert | Bedeutung |
|------|-----------|
| `Pending = 0` | wartet auf Bestätigung |
| `Skipped = 1` | ausgeschlossen/nicht importierbar |
| `Imported = 2` | erfolgreich importiert |
| `Failed = 3` | Import fehlgeschlagen |

## `MassImportDecisionSource`
Datei: `FinanceManager.Shared/Dtos/Statements/MassImportDtos.cs` (Z. 71–82)

| Wert | Bedeutung |
|------|-----------|
| `AutoDetected = 0` | automatisch erkannt |
| `UserConfirmed = 1` | vom Anwender gesetzt |

## `ImportSplitMode`
Datei: `FinanceManager.Shared/Dtos/Statements/ImportSplitMode.cs`

Steuert die Draft-Aufteilung in `StatementDraftService.CreateDraftAsync` (User-Settings `ImportMaxEntriesPerDraft`/`ImportMonthlySplitThreshold`/`ImportMinEntriesPerDraft`).

| Wert | Bedeutung |
|------|-----------|
| `FixedSize = 0` | feste Satzzahl je Entwurf |
| `Monthly = 1` | ein Entwurf je Kalendermonat |
| `MonthlyOrFixed = 2` | monatsweise, solange die Satzzahl den Schwellwert nicht überschreitet |

## `StatementDraftStatus`
Datei: `FinanceManager.Shared/Dtos/Statements/StatementDraftStatus.cs`

| Wert | Bedeutung |
|------|-----------|
| `Draft = 0` | offen/bearbeitbar |
| `Committed = 1` | committed (verbucht) |
| `Expired = 2` | verfallen |

## `StatementDraftEntryStatus`
Datei: `FinanceManager.Shared/Dtos/Statements/StatementDraftEntryStatus.cs`

| Wert | Bedeutung |
|------|-----------|
| `Open = 0` | offen, klassifikationsbedürftig |
| `Announced = 1` | vorgemerkt (aus `StatementMovement.IsPreview`) |
| `Accounted = 2` | Kontakt zugeordnet |
| `AlreadyBooked = 3` | als Duplikat erkannt (`MarkAlreadyBooked`) |

## `StatementEntryStatus`
Dateien: `FinanceManager.Domain/Enums.cs` (Z. 27) und DTO-Spiegel `FinanceManager.Shared/Dtos/Statements/StatementEntryStatus.cs` — gleiche Memberliste.

| Wert | Bedeutung |
|------|-----------|
| `Pending = 0` | offen |
| `Booked = 1` | gebucht |
| `IgnoredDuplicate = 2` | als Duplikat erkannt/ignoriert |

## `AccountType`
Datei: `FinanceManager.Shared/Dtos/Accounts/AccountType.cs`

| Wert | Bedeutung |
|------|-----------|
| `Giro = 0` | Girokonto |
| `Savings = 1` | Sparkonto |
| `CreditCard = 2` | Kreditkartenabrechnungskonto — darf nicht standalone committed werden (`CommitAsync` wirft `InvalidOperationException`) |

## `PdfStatementFile.LineParsingMode`
Datei: `FinanceManager.Infrastructure/Statements/Files/PdfStatementFile.cs` (Z. 32–46, nested in `PdfStatementFile`)

| Wert | Bedeutung |
|------|-----------|
| `TextOnly` | nur Textzeilen |
| `TablesOnly` | nur Tabellenzeilen (Pipe-getrennt) |
| `TextAndTables` | beides (Default aller PDF-Dateitypen) |

## `TemplateStatementFileParser.ParseMode` / `VariableMode`
Datei: `FinanceManager.Infrastructure/Statements/Parsers/TemplateStatementFileParser.cs` (Z. 130–186, `protected` nested)

Interne Zustände der Template-Engine: `ParseMode` = `None`, `Ignore`, `KeyValue`, `Table`, `TableHeader`, `DynamicTable`; `VariableMode` = `Always` (immer überschreiben), `OnlyWhenEmpty` (nur bei leerem Ziel setzen).
