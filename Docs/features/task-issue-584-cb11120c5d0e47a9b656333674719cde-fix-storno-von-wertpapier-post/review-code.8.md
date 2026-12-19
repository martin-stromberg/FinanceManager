# Code-Review

## Ergebnis

**Status:** Keine Befunde

## Projektregelbezogene Nachprüfungen

- **Basisbranch und Prüfumfang:** Der Reflog nennt `origin/staging` als Abzweig des aktuellen Branches. Geprüft wurde der aktuelle uncommittete Umsetzungsstand der fachlich relevanten Produktiv-, Test- und Regeldateien; der bestätigte Scope-Ausschluss zum transienten `statementDraft`-Link wurde nicht als Architekturverstoß gewertet.
- **Query-Validierung und Kontoauszug-Link:** `CardPage.razor`:454–461 übernimmt `statementDraft` nur bei erfolgreichem `Guid.TryParse` und zusätzlich bei `statementDraftId != Guid.Empty`; fehlende, malformed und leere Werte lassen `ReversalStatementDraftId` ungesetzt. Die Übergabe erfolgt vor `InitializeAsync` (`CardPage.razor`:456–463). `OpenStatementDraft` wird mit `Hidden = ReversalStatementDraftId == null` erzeugt (`PostingsCardViewModel.cs`:152); das Ribbon filtert `Hidden`-Aktionen generisch und entfernt leer werdende Gruppen (`Ribbon.razor`:190–218).
- **Deaktivierung und Tooltip von `Reverse`:** Die Aktion ist bei fehlendem Posting, laufendem Storno, bereits stornierter Buchung und Storno-Buchung deaktiviert (`PostingsCardViewModel.cs`:156–171). Die beiden temporären Zustände werden über die lokalisierten Schlüssel `Ribbon_Reverse_Tooltip_Loading` und `Ribbon_Reverse_Tooltip_InProgress` erklärt; permanente fachliche Sperren erhalten bewusst keinen Tooltip.
- **Zentrale Bestätigung und Reentrancy:** Der einzige produktive `Postings_ReverseAsync`-Aufruf in `FinanceManager.Web` liegt hinter `IConfirmationService.ConfirmAsync` mit den storno-spezifischen Ressourcen-Keys, `Warning`-Severity und postinggebundenem `ContextId` (`PostingsCardViewModel.cs`:230–240). Im Suchraum `FinanceManager.Web` (`*.cs`, `*.razor`, `*.js`) wurde kein nativer Browser-`confirm()`-Aufruf gefunden. Die atomare `Interlocked`-Sperre wird vor der Bestätigung gesetzt und im äußeren `finally` zurückgesetzt; die Freigabe erzwingt eine Ribbon-Aktualisierung (`PostingsCardViewModel.cs`:223–274).
- **Navigation und Pfadform:** Der Storno-Navigationspayload bleibt anwendungsrelativ (`PostingsCardViewModel.cs`:248–252; `CardPage.razor`:254–258). Die Linked-Navigation nutzt `RequestOpenLinkedCard("statement-drafts", …)` und damit ein anwendungsrelatives Kartziel (`PostingsCardViewModel.cs`:152; `BaseViewModel.cs`:361–383). In den geänderten Produktivdateien wurden keine neuen root-absoluten internen `NavigateTo("/`-, `href="/`- oder `src="/`-Ziele gefunden.
- **Modalität:** `ConfirmationDialogHost` wird auf der Kartenseite außerhalb des `backdrop-filter`-Containers `.card-page-content` gerendert (`CardPage.razor`:35–92), sodass die fixed Dialog-Schicht viewportweit wirken kann.
- **Ressourcen:** XML-Auswertung von `Pages.resx`, `Pages.de.resx` und `Pages.en.resx`: jeweils 1511 Keys, keine Duplikate, identische Key-Mengen. `Confirmation_ReversePosting_Title`, `Confirmation_ReversePosting_Message`, `Ribbon_OpenStatementDraft`, `Ribbon_Reverse_Tooltip_Loading` und `Ribbon_Reverse_Tooltip_InProgress` sind in allen drei Dateien vorhanden und nicht leer.
- **Navigationssichere E2E-Warte:** `CaptureElementBaselineAsync` speichert Elementinstanz und `innerHTML`-Fingerabdruck und schlägt bei fehlendem Treffer hart fehl (`BlazorServerSync.cs`:93–114). `WaitForStableElementAsync` verlangt bei vorhandener Baseline zunächst eines der drei Departure-Signale (detacht, andere Instanz oder geänderter `innerHTML`-Fingerabdruck) und wertet Selektor/State-Key als serialisierte Funktionsargumente über `window[stateKey]` aus (`BlazorServerSync.cs`:134–184). Die navigationsauslösenden Klickstellen besitzen die Baseline-Erfassung unmittelbar vor dem Klick: nicht umgehbar in `ConfirmReverseDialogAsync` (`PostingReversalPlaywrightTests.cs`:533–538), explizit vor `#Reverse` bei deaktivierten Dialogen (`PostingReversalPlaywrightTests.cs`:352–356) und explizit vor `#OpenStatementDraft` (`PostingReversalPlaywrightTests.cs`:166–169).
- **E2E-Testrefactoring:** Die kontrollierten Regressionstests der Stabilitätswarte sind nach den beiden Departure-Varianten getrennt (`BlazorServerSyncPlaywrightTests.cs`:93–145); Ressourcen- und Query-Negativtests sind datengetrieben bzw. nach Kulturen getrennt (`PostingReversalConfirmationResourceTests.cs`:33–109; `CardPageBackNavigationTests.cs`:247–287). Der frühere doppelte Happy-Path-ViewModel-Test ist nicht mehr vorhanden; die verbleibenden Tests decken getrennt Bestätigungspayload, fehlende Reversal-ID, deaktivierte Dialoge und Reentrancy ab (`PostingsCardViewModelReversalTests.cs`:275–636).
- **Persistenz/Backup/Enums:** Der uncommittete Umsetzungsdiff ändert keine persistierten Felder, Entitäten, EF-Migrationen oder Enum-Mitglieder; zusätzliche Backup- oder Enum-Coverage-Anpassungen sind nicht erforderlich.
- **Querschnitt:** `inventory/querschnitt.md` wurde geprüft. Die migrierte UI-Storno-Stelle ist hinter der zentralen Bestätigung umgesetzt; die ausdrücklich ausgenommenen API-/MCP-Einstiegspunkte wurden in diesem uncommitteten Diff nicht verändert.

## Kontrollausführungen

- `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --filter "FullyQualifiedName~PostingsCardViewModelReversalTests|FullyQualifiedName~PostingsCardViewModelLinkedTests|FullyQualifiedName~PostingReversalConfirmationResourceTests|FullyQualifiedName~ConfirmDialogTests|FullyQualifiedName~CardPageBackNavigationTests" --nologo --verbosity minimal` — **58/58 bestanden** (nur bereits bekannte NU1510-/BL-Warnungen).
- `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --filter "FullyQualifiedName~BlazorServerSyncPlaywrightTests" --nologo --verbosity minimal` — **6/6 bestanden** (nur bereits bekannte NU1510-/BL-Warnungen).
- `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --filter "FullyQualifiedName~PostingReversalPlaywrightTests" --nologo --verbosity minimal` — **6/6 bestanden** (nur bereits bekannte NU1510-/BL-Warnungen).
- XML-Auswertung der drei `Pages*.resx` — **Key-Gleichstand bestätigt (je 1511 Keys, keine Duplikate)**.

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
- `FinanceManager.Tests.E2E/Tests/Infrastructure/BlazorServerSyncPlaywrightTests.cs`
- `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs`
- `FinanceManager.Tests/Components/CardPageBackNavigationTests.cs`
- `FinanceManager.Tests/Components/ConfirmDialogTests.cs`
- `FinanceManager.Tests/ViewModels/PostingsCardViewModelLinkedTests.cs`
- `FinanceManager.Tests/ViewModels/PostingsCardViewModelReversalTests.cs`
- `FinanceManager.Tests/ViewModels/PostingReversalConfirmationResourceTests.cs`

Kontextuell geprüft:
- `FinanceManager.Web/Components/Shared/Ribbon.razor`
- `FinanceManager.Web/Components/Pages/GenericCardPage.razor`
- `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs`
- `FinanceManager.Web/ViewModels/Common/RibbonModels.cs`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/requirement.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/plan.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/plan-check.4.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/review-code.5.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/review-code.6.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/review-code.7.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/review-usability.7.md`
