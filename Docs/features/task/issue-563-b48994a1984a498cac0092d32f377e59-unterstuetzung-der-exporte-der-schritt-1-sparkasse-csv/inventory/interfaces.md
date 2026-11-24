# Interfaces — Bestandsaufnahme (Schritt 1: Sparkasse-CSV)

## `IStatementFile`
Datei: `FinanceManager.Infrastructure/Statements/Files/IStatementFile.cs` (Z. 9–30)

Contract für die Dateiformat-Erkennung. Neue Typen leiten sich von `TextStatementFile` ab und überschreiben `Load`.

| Member | Parameter | Rückgabewert | Zweck |
|--------|-----------|--------------|-------|
| `FileName` (Property) | — | `string` | Originaldateiname (Logging/Metadaten; nicht erkennungsrelevant). |
| `Load(fileName, fileBytes)` | `string`, `byte[]` | `bool` | `true` = Datei gehört zu diesem Format und wurde geladen; `false` = anderer Typ darf probieren. Erkennungskriterium allein am Inhalt (bytes), nicht an der Endung. |
| `ReadContent()` | — | `IEnumerable<string>` | Zeilenlieferant für den Parser; leer, wenn kein Inhalt. |

## `IStatementFileFactory`
Datei: `FinanceManager.Infrastructure/Statements/Files/IStatementFileFactory.cs` (Z. 6–16)

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `Load(fileName, fileBytes)` | `string`, `byte[]` | `IStatementFile?` | Erste ladende `IStatementFile`-Implementierung in DI-Reihenfolge; `null` = nicht erkannt. |

## `IStatementFileParser`
Datei: `FinanceManager.Infrastructure/Statements/Parsers/IStatementFileParser.cs` (Z. 10–27)

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `Parse(statementFile)` | `IStatementFile` | `IReadOnlyList<StatementParseResult>?` | Ein Result je Konto (Sammeldatei-Konvention); `null` = Format nicht erkannt. |
| `ParseDetails(statementFile)` | `IStatementFile` | `IReadOnlyList<StatementParseResult>?` | Detail-Aufruf (z. B. Wertpapier-Details via `AddStatementDetailsAsync`); Konvention: auf `Parse` delegieren, wenn kein separates Detailformat. |

Aufrufkonventionen:
- `StatementFileFactory.Load` (`Files/StatementFileFactory.cs`:33–41): erster `IStatementFile` mit `Load == true` gewinnt.
- `StatementDraftService.CreateDraftAsync` (`StatementDraftService.cs`:474–480) und `MassImportOrchestrator.AnalyzeFile` (`MassImportOrchestrator.cs`:237–251): Probeschleife über **alle** Parser; Results werden aggregiert (`SelectMany`), nur `Movements.Any()` zählt; `null`-Rückgaben sind normaler „nicht mein Format"-Pfad.

## `IStatementDraftService` (Verwendungsstelle, unverändert)
Datei: `FinanceManager.Application/Statements/IStatementDraftService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `CreateDraftAsync` | `ownerUserId, originalFileName, fileBytes, ct` | `IAsyncEnumerable<StatementDraftDto>` | Einzel-Upload-Einstieg (Controller `UploadAsync` → `StatementDraftService` Z. 471). |
