# Interfaces

## `ISetupImportService`

Datei: `FinanceManager.Application/Setup/ISetupImportService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---|---|---|---|
| `ImportAsync` | `Guid userId`, `Stream fileStream`, `bool replaceExisting`, `CancellationToken ct` | `Task` | Importiert eine Setup-/Backup-Datei für den angegebenen Besitzer; `replaceExisting` steuert, ob vorhandene Daten ersetzt werden dürfen. |

Implementierung: `SetupImportService` in `FinanceManager.Infrastructure/Setup/SetupImportService.cs`.

Registrierung: `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs:115` als scoped Service.

Das Interface enthält keinen iText- oder HTML-/PDF-spezifischen Vertrag und keine Events.