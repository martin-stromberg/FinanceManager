# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs (PostingsCardViewModel)

- **Fehlerbehandlung / Reentrancy im mehrstufigen Bestätigungsablauf** — `ReverseAsync` (Zeilen 198–211) besitzt keine In-progress-Sperre. Bis `ConfirmationService.ConfirmAsync` zurückkehrt, bleibt die Ribbon-Aktion aus Sicht des ViewModels ausführbar: `Loading` wird bewusst erst nach der Bestätigung gesetzt, und bis zum Rendern des modalen Dialogs gibt es keinerlei Sperre. Ein Doppelklick oder ein zweiter, bereits vor dem Dialogrendering ausgelöster bzw. eingereihter Klick ruft `ReverseAsync` daher erneut auf. Der zentrale `ConfirmationService` überschreibt bei jedem Aufruf `_pendingRequest` und `_taskCompletionSource` (`FinanceManager.Web/Services/ConfirmationService.cs`:61–65); nur die jeweils letzte `TaskCompletionSource` kann durch `SetResult` aufgelöst werden. Die ältere `ReverseAsync`-Ausführung bleibt in diesem Fall dauerhaft am ersten `await` hängen. Da `Ribbon.razor` den Callback in `LoadingBar.RunAsync` ausführt (`FinanceManager.Web/Components/Shared/Ribbon.razor`:316–320), erreicht diese hängende Ausführung auch das `finally` mit `StopAsync` nicht mehr — die globale Ladeleiste kann nach einem Doppelklick permanent sichtbar bleiben, zusätzlich bleibt der nicht endende Event-Callback erhalten. Bei deaktivierten Bestätigungen gibt es dieselbe fehlende Sperre ohne Dialogfenster: Zwei schnelle Auslösungen können parallel in den mutierenden API-Pfad laufen und werden erst durch die serverseitige Storno-Atomik entschärft.

  Empfehlung: Die komplette Storno-Aktion inklusive Bestätigung und API-Aufruf reentrant-sicher serialisieren, z. B. durch eine im ViewModel vor dem ersten `await` gesetzte und in einem äußeren `finally` zurückgesetzte In-progress-Sperre oder durch eine zentrale Serialisierung/Ablehnung überlappender Bestätigungsanforderungen im `ConfirmationService` plus Schutz des hochwirksamen Aufrufers. Die Sperre darf nicht erst nach der Bestätigung greifen. Ergänzend einen Unit-Test mit zwei overlapping Ribbon-Callback-Ausführungen hinzufügen, der sicherstellt, dass nur eine Bestätigung/ein API-Aufruf entsteht und beide Callbacks terminieren; für deaktivierte Bestätigungen ist ebenfalls genau ein `Postings_ReverseAsync`-Aufruf zu belegen.

## Projektregelbezogene Nachprüfungen

- **`RaiseUiActionRequested`-Handler:** kein fehlender Handler festgestellt. `Back` (`PostingsCardViewModel.cs`:134) wird in `FinanceManager.Web/Components/Pages/CardPage.razor`:148–230 behandelt, `NavigateToPosting` (`PostingsCardViewModel.cs`:221) in `CardPage.razor`:253–258. Die indirekt erzeugte Navigation `OpenPostings` (`BaseViewModel.cs`:383) wird in `CardPage.razor`:231–233 behandelt; `OpenAttachments` (`BaseViewModel.cs`:351) wird als `UiOverlaySpec` vom eingebundenen `OverlayHost` (`FinanceManager.Web/Components/Shared/OverlayHost.razor`:87–94) verarbeitet.
- **Zentrale Bestätigung:** Der einzige produktive `Postings_ReverseAsync`-Aufruf in `FinanceManager.Web` liegt in `PostingsCardViewModel.ReverseAsync` hinter `IConfirmationService.ConfirmAsync` (`PostingsCardViewModel.cs`:201–211). Ein natives Browser-`confirm()` wurde in den produktiven Razor-, C#- und JavaScript-Dateien nicht gefunden.
- **Modalität:** `ConfirmationDialogHost` wird auf `CardPage` außerhalb des `backdrop-filter`-Containers `.card-page-content` gerendert (`CardPage.razor`:35–92). Der gezielte E2E-Lauf bestätigt weiterhin die Modalitäts- und Geometrieassertions.
- **Ressourcen:** `Confirmation_ReversePosting_Title` und `Confirmation_ReversePosting_Message` sind in `Pages.resx`, `Pages.de.resx` und `Pages.en.resx` vorhanden und nicht leer. Die Key-Mengen der drei Dateien sind identisch (je 1508 Keys, keine Duplikate, kein Symmetrie-Diff).
- **Persistenz/Backup/Enums:** In diesem Diff wurden keine persistierten Felder, Entitäten, Collections, EF-Migrationen oder Enum-Mitglieder geändert; daher sind keine Backup- oder Enum-Coverage-Erweiterungen erforderlich.
- **Anwendungsrelative Pfade:** Im Diff wurden keine neuen root-absoluten internen `href`-/`src`- oder Navigationsziele eingeführt.
- **Erneut geprüfte Testrobustheitsbefunde:** Die beiden zuletzt gemeldeten Befunde sind im aktuellen Stand nicht erneut festzustellen. `OpenReverseConfirmationAsync` wartet vor `#Reverse` über `WaitForPostingCardLoadedAsync` auf den sichtbaren, stabilen `.card-view`-Endzustand (`PostingReversalPlaywrightTests.cs`:357–360 und 477–503); derselbe Ladezustand wird auch im Deaktiviert-Pfad vor dem Klick abgewartet (`PostingReversalPlaywrightTests.cs`:209–210). `OpenAccountsExpectingEmptyAsync` verwendet jetzt dieselbe `WaitForStableInteractiveListAsync`-Warte wie `OpenAccountsAsync` (`ListPageGateway.cs`:26–45 und 236–261).
- **Scope der neuen AGENT-Regel:** Die Bestandsumstellung anderer hochwirksamer Aktionen ist im Plan ausdrücklich ausgeschlossen; als Querschnittsprüfung wurden hier nur die Storno-Aufrufstelle und native Browser-Bestätigungen kontrolliert.

## Kontrollausführungen

- `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --filter "FullyQualifiedName~PostingsCardViewModelReversalTests|FullyQualifiedName~PostingReversalConfirmationResourceTests|FullyQualifiedName~ConfirmDialogTests" --nologo --verbosity minimal` — **15/15 bestanden**.
- `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --filter "FullyQualifiedName~PostingReversalPlaywrightTests" --nologo --verbosity minimal` — **4/4 bestanden**.
- `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-build --filter "FullyQualifiedName~ListTableLayoutPlaywrightTests|FullyQualifiedName~ConfirmationDialogE2ETests" --nologo --verbosity minimal` — **9/9 bestanden**.

Die grünen Kontrollläufe widerlegen den Reentrancy-Befund nicht: Die vorhandenen Tests klicken die Aktion jeweils nur einmal und erst nach dem stabilen Ladezustand; sie erzeugen keine überlappenden Bestätigungsaufrufe.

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
- `FinanceManager.Web/Services/ConfirmationService.cs`
- `FinanceManager.Web/Services/IConfirmationService.cs`
- `FinanceManager.Web/Services/ConfirmationRequest.cs`
- `FinanceManager.Web/Services/NullConfirmationService.cs`
- `FinanceManager.Web/Services/LoadingBarService.cs`
- `FinanceManager.Web/Services/PagesStringLocalizer.cs`
- `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs`
- `FinanceManager.Tests.E2E/Tests/Confirmation/ConfirmationDialogE2ETests.cs`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/plan.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/review-code.2.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/review-code.3.md`
