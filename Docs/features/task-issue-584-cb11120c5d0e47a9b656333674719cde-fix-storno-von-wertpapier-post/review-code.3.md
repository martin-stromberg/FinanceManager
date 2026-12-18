# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs (PostingReversalPlaywrightTests)

- **Testqualität / Prerender- und Interaktivitätsflakiness** — `OpenReverseConfirmationAsync` (Zeilen 357–364) und der Deaktiviert-Pfad (Zeilen 209–212) klicken `#Reverse`, sobald `WaitForBlazorInteractivityAsync` keine ausstehenden Prerender-Marker mehr findet. Das beweist nur die erste interaktive Render-Verankerung, nicht den abgeschlossenen Ladezustand der Posting-Karte: Blazor rendert bei unvollständigem `OnParametersSetAsync` zunächst nach dem synchronen Teil und nach Abschluss erneut. In diesem ersten interaktiven Render kann `PostingsCardViewModel.Posting` noch `null` sein, während das Ribbon mit `#Reverse` bereits vorhanden ist; der Klick läuft dann in den Guard `if (Posting == null) return` und wird ohne Dialog oder Fehler verworfen. Das vorherige `WaitForLoadStateAsync(NetworkIdle)` in `OpenPostingCardAsync` (Zeilen 252–256) schließt diese Lücke nicht, weil der serverseitige API-Aufruf und die spätere SignalR-Rerendering-Nachricht keine Browser-Navigations-/Netzwerkbedingung erfüllen. Damit ist die zentrale Flake-Ursache weiterhin vorhanden: Der Test kann genau einmal zu früh klicken und anschließend legitim auf den nie geöffneten Dialog bzw. die nie erfolgte Navigation warten.

  Empfehlung: Vor dem ersten `#Reverse`-Klick zusätzlich einen finalen fachlichen Ladezustand der Karte abwarten, z. B. nach der Interaktivitätsprüfung das Sichtbarwerden von `.card-view` oder eines konkreten geladenen Posting-Feldes. Diese Warte sollte in einer gemeinsamen Hilfsmethode sowohl im Bestätigungs- als auch im Deaktiviert-Pfad verwendet werden. `NetworkIdle` darf nicht als Ersatz für den datenbezogenen Ladezustand gelten.

### FinanceManager.Tests.E2E/Helpers/ListPageGateway.cs (ListPageGateway)

- **Testqualität / inkonsistente gemeinsame Wartelogik** — `OpenAccountsExpectingEmptyAsync` (Zeilen 36–40) verwendet die neue Interaktivitäts-/Stabilitätswartung nicht, obwohl dieselbe Prerender-Falle auch hier besteht. Die Methode kehrt bereits zurück, wenn die Statistik-Kachel sichtbar ist; diese kann aus dem finalen Prerender stammen. Beim anschließenden Aufbau des interaktiven Circuits wird der prerenderierte Inhalt zunächst entfernt und durch den Ladezustand ersetzt. Ein unmittelbar danach ausgeführtes negatives Row-Counting wie in `ConfirmationDialogE2ETests` kann daher im transienten interaktiven Leerzustand `0` messen und einen tatsächlich noch vorhandenen Eintrag übersehen (falsch-grünes Ergebnis). Damit ist die neue gemeinsame Wartelogik nicht auf alle öffentlichen Einstiegspunkte des Gateways angewendet.

  Empfehlung: Die Stabilitätswartung einstiegspunktneutral kapseln (z. B. `WaitForStableInteractiveListAsync`) und sowohl in `OpenAccountsAsync` als auch in `OpenAccountsExpectingEmptyAsync` aufrufen. Für den leeren Fall muss die Methode erst zurückkehren, wenn der interaktive Renderer angehängt ist und der endgültige leere Listen-/Statistikzustand stabil gerendert wurde; eine sichtbare Prerender-Kachel allein reicht nicht.

## Projektregelbezogene Nachprüfungen

- **`RaiseUiActionRequested`-Handler:** kein fehlender Handler festgestellt. `Back` (`PostingsCardViewModel.cs`:134) wird in `FinanceManager.Web/Components/Pages/CardPage.razor`:148–230 behandelt, `NavigateToPosting` (`PostingsCardViewModel.cs`:221) in `CardPage.razor`:253–258. Die indirekt erzeugte Navigation `OpenPostings` (`BaseViewModel.cs`:383) wird in `CardPage.razor`:231–233 behandelt; `OpenAttachments` (`BaseViewModel.cs`:351) wird als `UiOverlaySpec` vom eingebundenen `OverlayHost` (`FinanceManager.Web/Components/Shared/OverlayHost.razor`:87–94) verarbeitet.
- **Zentrale Bestätigung:** Der einzige produktive `Postings_ReverseAsync`-Aufruf in `FinanceManager.Web` liegt in `PostingsCardViewModel.ReverseAsync` hinter `IConfirmationService.ConfirmAsync` (`PostingsCardViewModel.cs`:201–211). Ein natives Browser-`confirm()` wurde in den produktiven Razor-, C#- und JavaScript-Dateien nicht gefunden.
- **Modalität:** `ConfirmationDialogHost` wird auf `CardPage` jetzt außerhalb des `backdrop-filter`-Containers `.card-page-content` gerendert (`CardPage.razor`:35–92). Der gezielte E2E-Lauf zeigt den Dialog im Abnahme-Screenshot viewportweit abgedunkelt.
- **Ressourcen:** `Confirmation_ReversePosting_Title` und `Confirmation_ReversePosting_Message` sind in `Pages.resx`, `Pages.de.resx` und `Pages.en.resx` vorhanden und nicht leer. Die Key-Mengen der drei Dateien sind weiterhin identisch (je 1508 Keys, keine Duplikate, kein Symmetrie-Diff).
- **Persistenz/Backup/Enums:** In diesem Diff wurden keine persistierten Felder, Entitäten, Collections, EF-Migrationen oder Enum-Mitglieder geändert; daher sind keine Backup- oder Enum-Coverage-Erweiterungen erforderlich.
- **Scope der neuen AGENT-Regel:** Die Bestandsumstellung anderer hochwirksamer Aktionen ist im Plan ausdrücklich ausgeschlossen; als Querschnittsprüfung wurden hier nur die Storno-Aufrufstelle und native Browser-Bestätigungen erneut kontrolliert.

## Kontrollausführungen

- `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --filter "FullyQualifiedName~PostingsCardViewModelReversalTests|FullyQualifiedName~PostingReversalConfirmationResourceTests|FullyQualifiedName~ConfirmDialogTests" --nologo --verbosity minimal` — **15/15 bestanden**.
- `dotnet build FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --nologo --verbosity minimal` — **0 Fehler** (nur bestehende NU1510-/Blazor-Analysewarnungen).
- `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-build --filter "FullyQualifiedName~PostingReversalPlaywrightTests" --nologo --verbosity minimal` — **4/4 bestanden**.
- `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-build --filter "FullyQualifiedName~ListTableLayoutPlaywrightTests" --nologo --verbosity minimal` — **5/5 bestanden**.
- `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build --filter "FullyQualifiedName~CardPage" --nologo --verbosity minimal` — **20/20 bestanden**.

Die grünen Kontrollläufe widerlegen die obigen Befunde nicht: Beide Befunde beschreiben Zeitfenster, die im lokalen Einzellauf typischerweise nicht getroffen werden.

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
- `FinanceManager.Web/Components/Pages/Home.razor`
- `FinanceManager.Web/Services/ConfirmationService.cs`
- `FinanceManager.Web/Services/IConfirmationService.cs`
- `FinanceManager.Web/Services/ConfirmationRequest.cs`
- `FinanceManager.Web/Services/NullConfirmationService.cs`
- `FinanceManager.Web/Services/PagesStringLocalizer.cs`
- `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs`
- `FinanceManager.Tests.E2E/Tests/Lists/ListTableLayoutPlaywrightTests.cs`
- `FinanceManager.Tests.E2E/Tests/Confirmation/ConfirmationDialogE2ETests.cs`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/requirement.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/plan.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/continue.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/review-code.1.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/review-code.2.md`
