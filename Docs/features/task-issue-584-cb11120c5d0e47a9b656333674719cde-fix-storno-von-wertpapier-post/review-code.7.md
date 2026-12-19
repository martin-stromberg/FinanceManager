# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### FinanceManager.Tests.E2E/Tests/Infrastructure/BlazorServerSyncPlaywrightTests.cs (BlazorServerSyncPlaywrightTests)

- **Testqualität / Multi-Case-Test** — `WaitForStableElementAsync_AfterDeparture_CompletesAfterQuietInterval` prüft in einer einzigen Testmethode nacheinander zwei unabhängige Departure-Fälle (`BlazorServerSyncPlaywrightTests.cs`:98–124): erst die Ersetzung durch eine neue Elementinstanz, danach den In-place-`innerHTML`-Patch derselben Instanz. Schlägt die erste Variante, wird die zweite überhaupt nicht mehr ausgeführt; ausgerechnet die für Blazor-In-place-Patches zentrale Departure-Variante (Signal c) kann dann ungeprüft bleiben bzw. im Fehlerbericht hinter dem ersten Fehler verschwinden. Die beiden Fälle besitzen eigene Arrange-/Act-Schritte und keine fachliche Abhängigkeit voneinander.

  Empfehlung: Die beiden Departure-Varianten in getrennte `[Fact]`-Tests bzw. eine datengetriebene `[Theory]` mit unabhängigem Setup aufteilen. Jede Variante soll einen eigenen Browser-Kontext/eine eigene Seite deterministisch aufbauen und schließen, damit ein Fehler vollständig und isoliert diagnostizierbar bleibt.

### FinanceManager.Tests/ViewModels/PostingReversalConfirmationResourceTests.cs (PostingReversalConfirmationResourceTests)

- **Testqualität / Multi-Case-Tests** — Mehrere neue Testmethoden bündeln unabhängige Kultur-/Key-Fälle in Schleifen oder hintereinander ausgeführten Blöcken: `ReversePostingConfirmationResources_Exist_DeAndEn` prüft vier Kulturen × zwei Keys in einem Test (`PostingReversalConfirmationResourceTests.cs`:39–54), `ReversePostingConfirmationResources_ContainStatementDraftHint_DeAndEn` prüft die deutsche und englische Textvariante in einem Test (`PostingReversalConfirmationResourceTests.cs`:64–88), und `ReversePostingRibbonResources_Exist_DeAndEn` bündelt erneut zwei Kulturen (`PostingReversalConfirmationResourceTests.cs`:92–104). Die erste fehlende oder falsch übersetzte Ressource beendet den Test sofort; alle folgenden unabhängigen Kultur-/Key-Kombinationen werden dann nicht mehr ausgeführt.

  Empfehlung: Die Existenzprüfungen als `[Theory]` mit getrennten `[InlineData]`-Fällen für Kultur und Key modellieren. Die inhaltlichen Textprüfungen für Deutsch und Englisch ebenfalls in getrennte Tests oder datengetriebene Fälle zerlegen, sodass jede Kultur unabhängig rot/grün wird.

### FinanceManager.Tests/ViewModels/PostingsCardViewModelReversalTests.cs (PostingsCardViewModelReversalTests)

- **Doppelter Code / redundanter Test** — `ReverseAsync_ConfirmedConfirmation_NavigatesWithStatementDraftQueryParam` (`PostingsCardViewModelReversalTests.cs`:325–358) wiederholt Arrange, Act und die zentrale Payload-Assertion von `ReverseAsync_ConfirmedConfirmation_CallsReverseApiAndNavigates` (`PostingsCardViewModelReversalTests.cs`:277–316) nahezu vollständig. Beide Tests bestätigen denselben erfolgreichen Reversal-Fall und assertieren jeweils exakt `${reversalId}?statementDraft=${statementDraftId}` als `NavigateToPosting`-Payload; der zweite Test prüft entgegen seiner XML-Dokumentation nicht den Fall ohne Reversal-ID — dieser ist bereits in `ReverseAsync_ConfirmedConfirmation_WithoutReversalId_DoesNotNavigate` separat abgedeckt. Der zweite Test fügt daher kein zusätzliches Verhalten hinzu und erhöht nur den Änderungs- und Wartungsaufwand bei Payload-Anpassungen.

  Empfehlung: Den redundanten Test entfernen oder die Verantwortlichkeiten sauber aufteilen (z. B. ein Test für Bestätigungs-Request und API-Aufruf, ein Test für die Navigations-Payload mit gemeinsamer Arrange-Hilfsmethode). Die irreführende Dokumentationspassage zum Fall ohne Reversal-ID darf nicht an dem doppelten Happy-Path-Test hängen bleiben.

### FinanceManager.Tests/Components/CardPageBackNavigationTests.cs (CardPageBackNavigationTests)

- **Doppelter Code / nahezu identische Testblöcke** — `CardPage_MalformedStatementDraftQueryParam_IsIgnored` und `CardPage_EmptyGuidStatementDraftQueryParam_IsIgnored` (`CardPageBackNavigationTests.cs`:254–322) bestehen bis auf den konkreten Query-Wert aus demselben API-Mock, demselben Posting-DTO, derselben Navigation, demselben Rendering und denselben Assertions. Die beiden neuen Negativfälle sind damit als dauerhaft auseinanderlaufende Kopien angelegt; spätere Korrekturen am Aufbau oder an den Hidden-/Fehler-Assertions müssen doppelt gepflegt werden.

  Empfehlung: Die gemeinsame Arrange-/Assert-Logik in eine `[Theory]` mit den beiden Query-Werten (`not-a-guid`, Empty-GUID) oder zumindest in eine lokale Hilfsmethode auslagern. Die fachlich getrennten Eingabefälle können dabei als eigene Theory-Datensätze erhalten bleiben.

## Projektregelbezogene Nachprüfungen

- **Query-Validierung:** `CardPage.razor`:454–461 übernimmt `statementDraft` nur bei erfolgreichem `Guid.TryParse` und zusätzlich `!= Guid.Empty`; fehlende, malformed und leere Werte lassen `ReversalStatementDraftId` ungesetzt. Die Übergabe erfolgt vor `InitializeAsync` (`CardPage.razor`:456–463).
- **Hidden-Link-Verhalten:** `OpenStatementDraft` erhält `Hidden = ReversalStatementDraftId == null` (`PostingsCardViewModel.cs`:152). Das Ribbon filtert `Hidden`-Aktionen generisch und entfernt dadurch leer werdende Gruppen (`Ribbon.razor`:190–218). Die Ziel-URL wird über `RequestOpenLinkedCard("statement-drafts", …)` anwendungsrelativ erzeugt (`PostingsCardViewModel.cs`:152; `BaseViewModel.cs`:361–383).
- **Navigation und Pfadform:** Der Storno-Navigationspayload bleibt anwendungsrelativ (`PostingsCardViewModel.cs`:235; `CardPage.razor`:254–258). Im geänderten Produktivcode wurden keine neuen root-absoluten internen `NavigateTo`-, `href`- oder `src`-Ziele gefunden (Suchmuster `NavigateTo("/`, `href="/`, `src="/` in den geänderten Produktivdateien).
- **Zentrale Bestätigung:** Der einzige produktive `Postings_ReverseAsync`-Aufruf in `FinanceManager.Web` liegt hinter `IConfirmationService.ConfirmAsync` mit den storno-spezifischen Ressourcen-Keys, `Warning`-Severity und `ContextId` (`PostingsCardViewModel.cs`:214–224). Im Suchraum `FinanceManager.Web` (`*.cs`, `*.razor`, `*.js`) wurde kein nativer Browser-`confirm()`-Aufruf gefunden. Die `Interlocked`-Reentrancy-Sperre wird vor der Bestätigung gesetzt und im äußeren `finally` zurückgesetzt (`PostingsCardViewModel.cs`:211–253).
- **Baseline-/Departure-Warte:** Die drei vorgesehenen navigationsauslösenden Klickstellen besitzen die Baseline-Erfassung unmittelbar vor dem Klick: nicht umgehbar in `ConfirmReverseDialogAsync` (`PostingReversalPlaywrightTests.cs`:533–538), explizit vor `#Reverse` im Deaktiviert-Test (`PostingReversalPlaywrightTests.cs`:352–356) und explizit vor `#OpenStatementDraft` (`PostingReversalPlaywrightTests.cs`:166–169). `WaitForStableElementAsync` prüft die drei OR-Signale inklusive `innerHTML`-Fingerabdruck (`BlazorServerSync.cs`:153–163) und adressiert Selektor/State-Key als serialisierte Funktionsargumente mit `window[stateKey]` (`BlazorServerSync.cs`:142–177).
- **Modalität:** `ConfirmationDialogHost` wird auf der Kartenseite außerhalb des `backdrop-filter`-Containers `.card-page-content` gerendert (`CardPage.razor`:35–92), sodass die fixed Dialog-Schicht viewportweit wirken kann.
- **Ressourcen:** XML-Auswertung von `Pages.resx`, `Pages.de.resx` und `Pages.en.resx`: jeweils 1509 Keys, keine Duplikate, identische Key-Mengen. `Confirmation_ReversePosting_Title`, `Confirmation_ReversePosting_Message` und `Ribbon_OpenStatementDraft` sind in allen drei Dateien vorhanden und nicht leer.
- **Persistenz/Backup/Enums:** Der uncommittete Umsetzungsdiff ändert keine persistierten Felder, Entitäten, EF-Migrationen oder Enum-Mitglieder; zusätzliche Backup- oder Enum-Coverage-Anpassungen sind nicht erforderlich.
- **Querschnitt:** `inventory/querschnitt.md` wurde geprüft. Die migrierte UI-Storno-Stelle ist hinter der zentralen Bestätigung umgesetzt; die ausgenommenen API-/MCP-Einstiegspunkte wurden nicht verändert.

## Kontrollausführungen

- `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --filter "FullyQualifiedName~PostingsCardViewModelReversalTests|FullyQualifiedName~PostingsCardViewModelLinkedTests|FullyQualifiedName~PostingReversalConfirmationResourceTests|FullyQualifiedName~ConfirmDialogTests|FullyQualifiedName~CardPageBackNavigationTests" --nologo --verbosity minimal` — **48/48 bestanden** (nur bereits bekannte NU1510-/BL-Warnungen).
- `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --filter "FullyQualifiedName~BlazorServerSyncPlaywrightTests" --nologo --verbosity minimal` — **5/5 bestanden** (nur bereits bekannte NU1510-/BL-Warnungen).
- XML-Auswertung der drei `Pages*.resx` — **Key-Gleichstand bestätigt (je 1509 Keys, keine Duplikate)**.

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
- `FinanceManager.Web/Components/Shared/ConfirmDialog.razor`
- `FinanceManager.Web/Components/Shared/ConfirmationDialogHost.razor`
- `FinanceManager.Web/Services/ConfirmationService.cs`
- `FinanceManager.Web/Services/NullConfirmationService.cs`
- `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs`
- `FinanceManager.Web/Extensions/HttpClientExtensions.cs`
- `FinanceManager.Web/Extensions/NavigationManagerExtensions.cs`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/plan.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/correction-request.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/inventory/querschnitt.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/review-code.6.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/review-usability.6.md`
