# Interfaces

## `IConfirmationService`
Datei: `FinanceManager.Web/Services/IConfirmationService.cs`

| Methode / Member | Parameter | Rückgabewert | Zweck |
|------------------|-----------|--------------|-------|
| `OnShow` | `EventHandler<ConfirmationRequest>?` | Ereignis | Wird ausgelöst, wenn ein Bestätigungsdialog angezeigt werden soll (Zeilen 9–12). |
| `OnChanged` | `EventHandler?` | Ereignis | Signalisiert jede Änderung der anstehenden Anfrage; Dialog-Hosts aktualisieren daraufhin ihre Anzeige (Zeilen 14–18). |
| `CurrentRequest` | — | `ConfirmationRequest?` | Aktuell anstehende Bestätigungsanfrage (Zeilen 20–23). |
| `ConfirmAsync(ConfirmationRequest request, CancellationToken ct = default)` | `request`, `ct` | `Task<bool>` | Zentrale Bestätigungsprüfung. Liefert sofort `true`, wenn Dialoge deaktiviert sind; `true` bei Bestätigung, `false` bei Abbruch (Zeilen 25–33). |
| `SetResult(bool confirmed)` | `confirmed` | `void` | UI-Rückmeldung für Bestätigen/Abbrechen (Zeilen 35–39). |
| `Cancel()` | — | `void` | Abbruch der aktuellen Bestätigung, äquivalent zu `SetResult(false)` (Zeilen 41–44). |
| `InvalidateCacheAsync()` | — | `Task` | Verwirft den Cache der Benutzeroption (Zeilen 46–49). |

## `IPostingReversalService`
Datei: `FinanceManager.Application/Postings/IPostingReversalService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `ReversePostingAsync` | `postingId`, `userId`, `ct` | `Task<ReversalResultDto>` | Storniert eine Buchung transaktional samt aller Buchungen derselben Gruppe und aktualisiert Aggregate (Zeilen 12–37). |
| `CanReverseAsync` | `postingId`, `userId`, `ct` | `Task<ReversalValidationDto>` | Validiert Besitz, Storno-Zustand, Gruppenintegrität und Vorhandensein einer Bankbuchung als Entwurfsbasis (Zeilen 39–49). |
| `GetRelatedPostingsAsync` | `postingId`, `ct` | `Task<IReadOnlyList<Posting>>` | Liefert Gruppenmitglieder ohne die angefragte Buchung (Zeilen 51–58). |
| `GetPostingGroupAsync` | `postingId`, `ct` | `Task<IReadOnlyList<Posting>>` | Liefert die vollständige Buchungsgruppe einschließlich der angefragten Buchung (Zeilen 60–68). |

## `IApiClient` (storno-relevante Ausschnitte)
Datei: `FinanceManager.Shared/IApiClient.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `Postings_ReverseAsync` | `id`, `ct` | `Task<ReversalResultDto?>` | Ruft den Storno-Endpunkt auf; bei nicht erfolgreichem Status liefert die Implementierung `null` und setzt Fehlerinformationen (Zeilen 821–825; Implementierung `FinanceManager.Shared/ApiClient.Postings.cs` Zeilen 134–143). |
| `Postings_ValidateReversalAsync` | `id`, `ct` | `Task<ReversalValidationDto?>` | Ruft die serverseitige Storno-Validierung ab (Zeilen 826–829; Implementierung `ApiClient.Postings.cs` Zeilen 151–156). |
| `UserSettings_GetProfileAsync` | `ct` | Profil-DTO | Wird von `ConfirmationService` gelesen, um `ShowConfirmations` zu bestimmen (Aufruf in `ConfirmationService.cs` Zeile 149). |

## `IRibbonProvider`
Datei: `FinanceManager.Web/ViewModels/ViewModelBase.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetRibbonRegisters` | `localizer` | `IReadOnlyList<UiRibbonRegister>?` | Liefert die Ribbon-Struktur einer Seite/eines ViewModels (Zeilen 14–21). |
| `GetActiveTab<TTabEnum>` | — | `TTabEnum?` | Liest den aktiven Ribbon-Tab. |
| `SetActiveTab<TTabEnum>` | `id` | `void` | Setzt den aktiven Ribbon-Tab. |
