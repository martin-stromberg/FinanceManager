# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### FinanceManager.Tests/ViewModels/PostingsCardViewModelReversalTests.cs (PostingsCardViewModelReversalTests)

- **Testqualität** — `ReverseAsync_ConfirmationsDisabled_ExecutesImmediatelyWithoutPendingRequest` (Zeilen 376–389) registriert beim echten `ConfirmationService` einen `OnShow`-Handler, der nur `showCount` erhöht. Sollte eine Regression entgegen der Erwartung doch einen Dialog anfordern, wartet `ConfirmAsync` anschließend dauerhaft auf `SetResult`/`Cancel`; der Test hängt dann im `await reverseAction!.Callback!()` (Zeile 384), statt zeitnah und eindeutig fehlzuschlagen.

  Empfehlung: Im `OnShow`-Handler die unerwartete Anfrage sofort abschließen (z. B. `showCount++; confirmations.SetResult(false);`, analog dem vorhandenen Muster in `ConfirmationServiceTests`) oder den Callback mit einem expliziten kurzen Timeout versehen. Dadurch bleibt der Test auch im Fehlerfall beendbar und die Assertion `showCount == 0` entscheidet über den Fehlschlag.

### FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs (PostingReversalPlaywrightTests)

- **Testqualität** — `ReverseSecurityPosting_ConfirmationsDisabled_ExecutesWithoutDialog` nutzt mit `await page.WaitForTimeoutAsync(1500)` (Zeile 256) ein festes Zeitintervall für eine negative Assertion. Das entspricht einem `Thread.Sleep` im Browser-Test, verlängert jeden Lauf und macht die Prüfung von einem willkürlich gewählten Zeitpunkt abhängig, obwohl der Test unmittelbar danach bereits eine positive Synchronisation auf die erwartete Navigation durchführt.

  Empfehlung: Das feste Warten entfernen und die Abwesenheit des Dialogs nach der positiven Navigationserwartung prüfen. Zeigt eine fehlerhafte Implementierung einen blockierenden Dialog, schlägt bereits die Navigationswartezeit fehl; wird zusätzlich dennoch navigiert, bleibt der Dialog sichtbar und wird von der anschließenden Count-Assertion erkannt.

## Projektregelbezogene Nachprüfungen

- **`RaiseUiActionRequested`-Handler:** kein fehlender Handler festgestellt. `Back` wird in `FinanceManager.Web/Components/Pages/CardPage.razor` ab Zeile 144 behandelt, `NavigateToPosting` ab Zeile 249. Die indirekt aus dem Posting-Ribbon erzeugten Aktionen `OpenPostings` und `OpenAttachments` sind ebenfalls abgedeckt (`OpenPostings` in `CardPage.razor` ab Zeile 227; `OpenAttachments` als `UiOverlaySpec` über den in `CardPage.razor` eingebundenen `OverlayHost`).
- **Produktivcode:** Die neue Bestätigungsprüfung in `PostingsCardViewModel.ReverseAsync` erfolgt vor dem API-Aufruf, nutzt den zentralen `IConfirmationService` und enthält keinen Browser-`confirm()`-Umweg. Es wurden keine Produktivbefunde festgestellt.
- **Persistenz/Backup/Enums:** keine neuen persistierten Felder, Entitäten, Collections oder Enum-Mitglieder; daher keine Backup- oder Enum-Coverage-Erweiterung erforderlich.
- **Ressourcen:** `Confirmation_ReversePosting_Title` und `Confirmation_ReversePosting_Message` sind in `Pages.resx`, `Pages.de.resx` und `Pages.en.resx` vorhanden und nicht leer; die Key-Mengen der drei Ressourcendateien sind identisch.
- **Querschnitt:** Die produktive UI enthält weiterhin nur einen direkten `Postings_ReverseAsync`-Aufruf (die geprüfte ViewModel-Stelle); ein natives Browser-`confirm()` wurde nicht gefunden.
- **Gezielte Kontrollausführung:** `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build --filter "FullyQualifiedName~PostingsCardViewModelReversalTests|FullyQualifiedName~PostingReversalConfirmationResourceTests|FullyQualifiedName~ConfirmDialogTests"` endete mit 16/16 bestandenen Tests. Dies ändert nichts an den oben genannten Testrobustheitsbefunden.

## Geprüfte Dateien

Liste aller geprüften Dateien:
- `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`
- `FinanceManager.Web/Resources/Pages.resx`
- `FinanceManager.Web/Resources/Pages.de.resx`
- `FinanceManager.Web/Resources/Pages.en.resx`
- `FinanceManager.Tests/ViewModels/PostingsCardViewModelReversalTests.cs`
- `FinanceManager.Tests/ViewModels/PostingReversalConfirmationResourceTests.cs`
- `FinanceManager.Tests/Components/ConfirmDialogTests.cs`
- `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs`

Kontextuell geprüft:
- `FinanceManager.Web/Components/Pages/CardPage.razor`
- `FinanceManager.Web/Components/Shared/ConfirmDialog.razor`
- `FinanceManager.Web/Components/Shared/ConfirmationDialogHost.razor`
- `FinanceManager.Web/Components/Shared/OverlayHost.razor`
- `FinanceManager.Web/Services/IConfirmationService.cs`
- `FinanceManager.Web/Services/ConfirmationService.cs`
- `FinanceManager.Web/Services/ConfirmationRequest.cs`
- `FinanceManager.Web/Services/NullConfirmationService.cs`
- `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs`
- `FinanceManager.Tests/Services/ConfirmationServiceTests.cs`
- `AGENT.md`
