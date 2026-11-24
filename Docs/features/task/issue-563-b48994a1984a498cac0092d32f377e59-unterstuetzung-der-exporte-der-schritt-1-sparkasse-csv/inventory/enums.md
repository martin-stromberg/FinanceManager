# Enums — Bestandsaufnahme (Schritt 1: Sparkasse-CSV)

## `ImportFormat`
Datei: `FinanceManager.Shared/Dtos/Statements/ImportFormat.cs` (Z. 6–16)

| Wert | Bedeutung |
|------|-----------|
| `Csv = 0` | Comma-/Separator-separated values — **deckt die Sparkasse-CSV-Familie in Schritt 1 ab** |
| `Pdf = 1` | Portable Document Format |
| `Backup = 2` | Backup-NDJSON-Format |
| `Reversal = 3` | Storno/Umkehrung einer Buchung |

**Schritt-1-Bewertung (verifiziert):** Keine Erweiterung nötig — CSV nutzt `Csv`; `Mt940`/`Camt` sind den Schritten 2/3 des Projektplans vorbehalten. `EnumCoverageTests.ImportFormat_Values` (`FinanceManager.Tests/Common/EnumCoverageTests.cs`:243–248) pinnt genau diese vier Member; `.githooks/enum-coverage-check.py` fordert zusätzlich ≥1 Testreferenz je Member. AGENT.md-Regel „neue Enum-Mitglieder in `EnumCoverageTests`" greift hier also nicht.

## `MassImportFileType`
Datei: `FinanceManager.Shared/Dtos/Statements/MassImportDtos.cs` (Z. 24–37)

| Wert | Bedeutung |
|------|-----------|
| `Unknown = 0` | Nicht erkannt — „nicht erkannt"-Pfad des Massenimports |
| `AccountStatement = 1` | Kontoauszug — Ergebnis von `AnalyzeFile` bei erfolgreicher Parser-Probe |
| `SecurityPrices = 2` | Wertpapierkurse |

`EnumCoverageTests.MassImportFileType_Values` (`EnumCoverageTests.cs`:254–258) pinnt die drei Member.

## `StatementDraftStatus`
Datei: `FinanceManager.Shared/Dtos/Statements/StatementDraftStatus.cs` (Z. 6–16)

| Wert | Bedeutung |
|------|-----------|
| `Draft = 0` | Offener Entwurf (Initialstatus, `StatementDraft`-Konstruktor Z. 33) |
| `Committed = 1` | Gebucht (`MarkCommitted`) |
| `Expired = 2` | Abgelaufen (`Expire`) |

## `StatementDraftEntryStatus`
Datei: `FinanceManager.Shared/Dtos/Statements/StatementDraftEntryStatus.cs` (Z. 6–16)

| Wert | Bedeutung |
|------|-----------|
| `Open = 0` | Offen — Default ohne `IsAnnounced` |
| `Announced = 1` | Vorgemerkt — gesetzt bei `movement.IsPreview == true` (`StatementDraft.AddEntry` Z. 160) |
| `Accounted = 2` | Kontakt zugeordnet |
| `AlreadyBooked = 3` | Duplikatmarkierung durch `MarkAlreadyBooked()` aus `ClassifyInternalAsync` |

## `ImportSplitMode`
Datei: `FinanceManager.Shared/Dtos/Statements/ImportSplitMode.cs` (Z. 6–12)

| Wert | Bedeutung |
|------|-----------|
| `FixedSize = 0` | Feste Anzahl Entries je Draft |
| `Monthly = 1` | Split je Kalendermonat |
| `MonthlyOrFixed = 2` | Monatssplit ab Schwellwert (Default, `StatementDraftService.cs`:511) |

## `PdfStatementFile.LineParsingMode`
Datei: `Files/PdfStatementFile.cs` (Z. 32–46)

| Wert | Bedeutung |
|------|-----------|
| `TextOnly` | Nur Textzeilen |
| `TablesOnly` | Nur Tabellenzeilen |
| `TextAndTables` | Text + Tabellen (Default) |

Interner Parser-Enum, nicht importformatbezogen — nur der Vollständigkeit halber (PDF-Pfad bleibt unverändert).
