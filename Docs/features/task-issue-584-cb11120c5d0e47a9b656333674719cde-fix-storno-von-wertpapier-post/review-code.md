# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### FinanceManager.Tests.E2E/Helpers/ListPageGateway.cs und FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs (E2E-Synchronisation)

- **Doppelter Code** — Die Stabilitätsprüfung eines DOM-Elements über Elementidentität und ein 400-ms-Quiet-Intervall ist nahezu identisch zweimal implementiert: `WaitForStableInteractiveListAsync` (`FinanceManager.Tests.E2E/Helpers/ListPageGateway.cs`:239–251) und `WaitForPostingCardLoadedAsync` (`FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs`:481–493). Beide Blöcke unterscheiden sich im Kern nur durch Selektor (`.generic-list-table-wrap` vs. `.card-view`) und dem Namen des `window`-Zwischenstands (`__e2eStableWrap` vs. `__e2eStableCard`); dieselbe Steuerlogik für `performance.now()`, Elementvergleich, Reset bei fehlendem Element und Rückgabe ab 400 ms ist dupliziert. Gerade weil diese fragile Synchronisationslogik zentrale Aussagen der E2E-Tests trägt, können spätere Korrekturen an nur einer Kopie zu divergierendem und wieder flake-anfälligem Verhalten führen.

  Empfehlung: Die Element-Stabilitätswarte einmal zentral in `BlazorServerSync` implementieren (z. B. `WaitForStableElementAsync(IPage page, string selector, string stateKey, string description, int quietMilliseconds = 400, int timeoutMilliseconds = 30_000)`) und sowohl aus `ListPageGateway` als auch aus `PostingReversalPlaywrightTests` parametrisiert aufrufen. Die selektorspezifischen Timeout- und Fehlermeldungen können als Parameter oder kleine fachliche Wrapper erhalten bleiben; die eigentliche JS-Statemachine darf nur noch einmal existieren.

## Projektregelbezogene Nachprüfungen

- **`RaiseUiActionRequested`-Handler:** kein fehlender Handler festgestellt. `Back` (`FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`:136) wird in `FinanceManager.Web/Components/Pages/CardPage.razor`:148–230 behandelt; `NavigateToPosting` (`PostingsCardViewModel.cs`:226) wird in `CardPage.razor`:253–258 behandelt. Die von Basismethoden ausgelösten Aktionen `OpenPostings` und `OpenAttachments` werden in `CardPage.razor` bzw. durch den eingebundenen `OverlayHost` verarbeitet.
- **Reentrancy-Nachprüfung:** Die atomare Sperre in `ReverseAsync` (`PostingsCardViewModel.cs`:203–244) wird vor dem ersten Aufenthalt im Bestätigungs- oder API-Pfad gesetzt und im äußeren `finally` zurückgesetzt. Die beiden neuen overlapping Unit-Tests decken sowohl den wartenden Bestätigungsfall als auch deaktivierte Bestätigungen mit noch laufendem API-Aufruf ab; ein zweiter Callback terminiert ohne zweite Bestätigung bzw. ohne zweiten mutierenden API-Aufruf.
- **Zentrale Bestätigung:** Der einzige produktive `Postings_ReverseAsync`-Aufruf in `FinanceManager.Web` liegt hinter `IConfirmationService.ConfirmAsync` (`PostingsCardViewModel.cs`:206–216). Ein natives Browser-`confirm()` wurde in den produktiven Dateien nicht gefunden.
- **Modalität/Hosting:** `ConfirmationDialogHost` wird auf `CardPage` außerhalb des `backdrop-filter`-Containers `.card-page-content` gerendert (`CardPage.razor`:35–92); der gezielte E2E-Lauf bestätigt die Modalitäts- und Geometrieassertions.
- **Ressourcen:** `Confirmation_ReversePosting_Title` und `Confirmation_ReversePosting_Message` sind in `Pages.resx`, `Pages.de.resx` und `Pages.en.resx` vorhanden. Eine XML-Auswertung ergab je 1508 Keys, keine Duplikate und identische Key-Mengen in allen drei Dateien.
- **Persistenz/Backup/Enums:** In diesem Diff wurden keine persistierten Felder, Entitäten, Collections, EF-Migrationen oder Enum-Mitglieder geändert; daher sind keine Backup- oder Enum-Coverage-Erweiterungen erforderlich.
- **Anwendungsrelative Pfade:** Im produktiven Diff wurden keine neuen root-absoluten internen `href`-/`src`- oder Navigationsziele eingeführt.
- **Querschnitt:** Die im Inventar als migriert markierte Storno-Aufrufstelle ist umgesetzt; die ausdrücklich ausgenommenen API-/MCP-Einstiegspunkte wurden nicht verändert.

## Kontrollausführungen

- `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --filter "FullyQualifiedName~PostingsCardViewModelReversalTests|FullyQualifiedName~PostingReversalConfirmationResourceTests|FullyQualifiedName~ConfirmDialogTests" --nologo --verbosity minimal` — **17/17 bestanden**.
- `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --filter "FullyQualifiedName~PostingReversalPlaywrightTests" --nologo --verbosity minimal` — **4/4 bestanden**.
- XML-Auswertung der drei `Pages*.resx` — **Key-Gleichstand bestätigt (je 1508 Keys, keine Duplikate)**.

## Geprüfte Dateien

Liste aller geprüften Dateien:
- `AGENT.md`
- `FinanceManager.Web/Components/Pages/CardPage.razor`
- `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`
- `FinanceManager.Web/Resources/Pages.resx`
- `FinanceManager.Web/Resources/Pages.de.resx`
- `FinanceManager.Web/Resources/Pages.en.resx`
- `FinanceManager.Tests.E2E/Helpers/BlazorServerSync.cs`
- `FinanceManager.Tests.E2E/Helpers/ListPageGateway.cs`
- `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs`
- `FinanceManager.Tests/Components/ConfirmDialogTests.cs`
- `FinanceManager.Tests/ViewModels/PostingsCardViewModelReversalTests.cs`
- `FinanceManager.Tests/ViewModels/PostingReversalConfirmationResourceTests.cs`

Kontextuell geprüft:
- `FinanceManager.Web/Components/Shared/ConfirmDialog.razor`
- `FinanceManager.Web/Components/Shared/ConfirmationDialogHost.razor`
- `FinanceManager.Web/Components/Shared/OverlayHost.razor`
- `FinanceManager.Web/Components/Shared/Ribbon.razor`
- `FinanceManager.Web/Components/Pages/GenericCardPage.razor`
- `FinanceManager.Web/Components/Pages/GenericListPage.razor`
- `FinanceManager.Web/Components/Pages/ListPage.razor`
- `FinanceManager.Web/Services/ConfirmationService.cs`
- `FinanceManager.Web/Services/IConfirmationService.cs`
- `FinanceManager.Web/Services/ConfirmationRequest.cs`
- `FinanceManager.Web/Services/NullConfirmationService.cs`
- `FinanceManager.Web/Services/LoadingBarService.cs`
- `FinanceManager.Web/Services/PagesStringLocalizer.cs`
- `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs`
- `FinanceManager.Web/ViewModels/Common/BaseListViewModel.cs`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/requirement.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/plan.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/inventory/querschnitt.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/review-code.4.md`
