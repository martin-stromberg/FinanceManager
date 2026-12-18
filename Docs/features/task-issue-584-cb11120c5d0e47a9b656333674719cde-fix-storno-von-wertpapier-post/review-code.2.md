# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### FinanceManager.Tests/ViewModels/PostingsCardViewModelReversalTests.cs (PostingsCardViewModelReversalTests)

- **Doppelter Code / Testqualität** — `ReverseAsync_ShouldRaiseNavigateToPostingAction_OnSuccess` (Zeilen 201–230) und `ReverseAsync_ConfirmedConfirmation_CallsReverseApiAndNavigates` (Zeilen 312–352) wiederholen denselben vollständigen Arrange/Act-Ablauf (bestätigter Confirmation-Mock, Posting laden, erfolgreiches Reversal-Ergebnis, Ribbon-Callback ausführen) und enden beide mit denselben Navigationsassertions. Dadurch ist der ältere Navigationstest in seiner jetzigen Form vollständig von der neueren Methode überdeckt; gleichzeitig prüft die neuere Methode mit Bestätigungsrequest, API-Aufruf und Navigation mehrere trennbare fachliche Aussagen in einem Test. Änderungen an diesem Ablauf müssen künftig an zwei nahezu identischen Testkörpern gepflegt werden.

  Empfehlung: Die Verantwortlichkeiten eindeutig trennen oder zusammenführen. Entweder den Bestandstest als reinen Navigationstest belassen und im Bestätigungstest nur den `ConfirmationRequest`-Vertrag sowie den anschließenden API-Aufruf verifizieren (die doppelte Navigationserfassung/-assertion entfernen) oder beide Aspekte bewusst in einem einzigen Test bündeln und den redundanten Test löschen. Gemeinsames Arrange/Act in eine kleine Hilfsmethode auslagern, wenn beide Tests bestehen bleiben.

### FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs (PostingReversalPlaywrightTests)

- **Doppelter Code / fehlende Kapselung** — Die drei Security-Szenarien wiederholen große, nahezu identische Ablaufblöcke: Session/Login/Seed/Seitenaufruf in Zeilen 87–93, 208–214 und 243–250; die Navigation-warten-und-Fehler-kontextualisieren-Logik in Zeilen 110–123 und 255–268; sowie die Gruppen-Datenbankassertions in Zeilen 132–143, 225–233 und 273–277. Die Blöcke unterscheiden sich nur in wenigen Parametern (Benutzerpräfix, Fehlermeldung, erwarteter Storno-Zustand). Dadurch entsteht copy-paste-empfindlicher Testcode; Korrekturen an Selektoren, Timeout-Strategie oder Persistenzprüfung müssen mehrfach synchron nachgezogen werden.

  Empfehlung: Die wiederholten Abläufe in fachlich benannte Hilfsmethoden auslagern, z. B. `OpenSeededSecurityPostingAsync(prefix)`, `WaitForReversalNavigationAsync(page, originalPostingId, failureContext)` sowie `AssertSecurityGroupReversedAsync(groupId)` / `AssertSecurityGroupUnchangedAsync(groupId)`. Die Tests sollten anschließend nur noch die spezifische Schrittfolge und die abweichenden Erwartungen enthalten.

## Projektregelbezogene Nachprüfungen

- **`RaiseUiActionRequested`-Handler:** kein fehlender Handler festgestellt. `Back` wird in `FinanceManager.Web/Components/Pages/CardPage.razor` ab Zeile 144 behandelt, `OpenPostings` ab Zeile 227 und `NavigateToPosting` ab Zeile 249. `OpenAttachments` wird als `UiOverlaySpec` vom in `CardPage.razor` eingebundenen `OverlayHost` verarbeitet (`FinanceManager.Web/Components/Shared/OverlayHost.razor`:87–94).
- **Zentrale Bestätigung:** Die produktive UI enthält weiterhin nur einen direkten `Postings_ReverseAsync`-Aufruf; dieser liegt in `PostingsCardViewModel.ReverseAsync` hinter `IConfirmationService.ConfirmAsync` (`FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`:201–211). Ein natives Browser-`confirm()` wurde in den produktiven UI-/Script-Dateien nicht gefunden.
- **Ressourcen:** `Confirmation_ReversePosting_Title` und `Confirmation_ReversePosting_Message` sind in allen drei Ressourcendateien vorhanden und nicht leer; die Key-Mengen von `Pages.resx`, `Pages.de.resx` und `Pages.en.resx` sind identisch (je 1508 Keys, kein Symmetrie-Diff).
- **Persistenz/Backup/Enums:** keine neuen persistierten Felder, Entitäten, Collections oder Enum-Mitglieder; daher keine Backup- oder Enum-Coverage-Erweiterung erforderlich.
- **Frühere Testrobustheitsbefunde:** unabhängig erneut geprüft und nicht erneut festgestellt. Der unerwartete `OnShow`-Fall im Unit-Test schließt die Anfrage jetzt sofort mit `SetResult(false)` ab (`PostingsCardViewModelReversalTests.cs`:377–381); im Deaktiviert-E2E-Test gibt es kein festes `WaitForTimeoutAsync` mehr, sondern eine positive Navigations-Synchronisation vor der Dialog-Count-Assertion (`PostingReversalPlaywrightTests.cs`:255–271).
- **Modalität:** Der bereits separat dokumentierte Usability-Befund zur Dialog-Modalität wurde hier nicht erneut als Usability-Befund gewertet. Die obigen Befunde betreffen ausschließlich zusätzliche Testcode-Qualitätsprobleme.
- **Kontrollausführung:** `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build --filter "FullyQualifiedName~PostingsCardViewModelReversalTests|FullyQualifiedName~PostingReversalConfirmationResourceTests|FullyQualifiedName~ConfirmDialogTests"` endete mit 16/16 bestandenen Tests. Die grünen Tests ändern nichts an den strukturellen Befunden oben.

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
- `AGENT.md`

Kontextuell geprüft:
- `FinanceManager.Web/Components/Pages/CardPage.razor`
- `FinanceManager.Web/Components/Shared/ConfirmDialog.razor`
- `FinanceManager.Web/Components/Shared/OverlayHost.razor`
- `FinanceManager.Web/Services/IConfirmationService.cs`
- `FinanceManager.Web/Services/ConfirmationService.cs`
- `FinanceManager.Web/Services/ConfirmationRequest.cs`
- `FinanceManager.Web/Services/PagesStringLocalizer.cs`
- `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/requirement.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/plan.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/inventory/querschnitt.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/review-code.1.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/review-usability.md`
- `.github/copilot-instructions.md`
