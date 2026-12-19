# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### FinanceManager.Web/Components/Pages/CardPage.razor (CardPage)

- **Fehlerbehandlung / Validierung** — Die `statementDraft`-Validierung akzeptiert `Guid.Empty` als gültige GUID (`CardPage.razor`:454–460). Eine URL wie `card/postings/{id}?statementDraft=00000000-0000-0000-0000-000000000000` setzt dadurch `ReversalStatementDraftId` auf die leere GUID, aktiviert die Linked-Aktion `OpenStatementDraft` und erzeugt genau die im Plan ausgeschlossene scheinbar aktive, aber fachlich tote Navigation auf einen nicht existierenden Kontoauszug. In dieser Codebasis ist `Guid.Empty` durchgehend das Sentinel für „kein Datensatz“; eine Entitäts-ID mit diesem Wert ist kein zulässiger Verweis.

  Empfehlung: Die Query-Validierung um `statementDraftId != Guid.Empty` ergänzen und einen Komponententest für den leeren GUID-Wert hinzufügen. Fehlende, malformed und leere Werte müssen gleichermaßen zu `ReversalStatementDraftId == null` und damit zu einer deaktivierten Aktion führen.

### FinanceManager.Tests.E2E/Helpers/BlazorServerSync.cs (BlazorServerSync)

- **Testqualität / falsche Stabilitätsaussage über Navigationen hinweg** — `WaitForStableElementAsync` speichert die Elementidentität in einem page-globalen `window`-Schlüssel (`BlazorServerSync.cs`:102–117). Dieser Zustand überlebt Blazor-Client- bzw. Enhanced-Navigationen im selben Dokument. Die aktuellen Aufrufer verwenden `__e2eStableCard` sowohl für die ursprüngliche Posting-Karte als auch nach der Storno-Navigation und erneut nach der Kontoauszug-Navigation (`PostingReversalPlaywrightTests.cs`:172–176, 610–618). Direkt nach dem URL-Wechsel ist das alte `.card-view`-Element typischerweise noch sichtbar, bis die serverseitige Parameterverarbeitung den Ladezustand rendert. Der vorhandene State erfüllt dann `state.el === el` bereits seit weit mehr als 400 ms, sodass die Warte sofort bzw. aufgrund des Vorgängerelements erfolgreich endet, ohne den Aufbau der Zielkarte nachzuweisen. Selbst ein Zurücksetzen des Zeitstempels zu Beginn würde das Problem nicht deterministisch lösen, weil das alte Element weiterhin unverändert im DOM stehen kann. Damit ist die zentrale Stabilitätslogik gerade in den neuen navigationsbasierten Testflüssen nicht navigationssicher und kann false-green bzw. flake-anfällig sein.

  Empfehlung: Die Stabilitätswarte navigationsbewusst machen. Beispielsweise muss vor der Navigation ein Element-/Generationsbezug erfasst und nach der Navigation der Nachweis verlangt werden, dass der Vorgängerzustand verlassen wurde (detachtes/ersetztes Element, eindeutige Zielmarkierung oder eine von der Zielseite gesetzte Render-Generation), bevor das Quiet-Intervall gilt. Alternativ kann die Warte mit einer expliziten Navigationsgeneration bzw. Circuit-Quiescence nach der Navigation kombiniert werden. Der reine Vergleich einer page-globalen Elementidentität darf nicht als Nachweis des Zielkartenzustands nach einer Blazor-Navigation verwendet werden.

- **Fehlende Eingabevalidierung / fragile JS-Erzeugung** — `selector` und `stateKey` werden unmaskiert per String-Interpolation in JavaScript eingesetzt (`BlazorServerSync.cs`:102–111). Der öffentliche Hilfsmethodenvertrag akzeptiert beliebige Strings, dokumentiert aber keine Einschränkung: Ein gültiger CSS-Selektor mit Apostroph (z. B. `[data-kind='x']`) bricht das erzeugte Script syntaktisch; ein `stateKey`, der kein gültiger JavaScript-Identifier ist (z. B. mit Bindestrich), erzeugt ebenfalls ungültiges JavaScript. Die zentrale Hilfsmethode ist damit für zulässige Eingaben ihres eigenen Contracts fehlerhaft und zukünftige Aufrufer erhalten schwer diagnostizierbare Playwright-Syntaxfehler.

  Empfehlung: Selektor und State-Key nicht roh interpolieren. Entweder Werte als Argumente an die ausgewertete Funktion übergeben bzw. mit `JsonSerializer.Serialize` sicher einbetten und den State über `window[stateKey]` adressieren, oder den Contract explizit validieren und unzulässige Werte früh mit einer klaren Ausnahme ablehnen.

## Projektregelbezogene Nachprüfungen

- **Query-Parameter und Navigation:** Der Happy-Path-Aufbau `NavigateToPosting` → `card/postings/{id}?statementDraft={draftId}` ist anwendungsrelativ und ohne führenden Slash (`PostingsCardViewModel.cs`:235, `CardPage.razor`:254–258). Die Linked-Navigation nutzt `RequestOpenLinkedCard("statement-drafts", …)` und damit ebenfalls ein anwendungsrelatives Ziel (`PostingsCardViewModel.cs`:152, `BaseViewModel.cs`:361–383). Keine neuen root-absoluten internen `NavigateTo`-, `href`- oder `src`-Ziele wurden im produktiven Diff gefunden (Suchraum: die geänderten Produktivdateien; Muster `NavigateTo("/`, `href="/`, `src="/`).
- **Handler-Verkettung:** Alle im geänderten `PostingsCardViewModel` ausgelösten bzw. über Basismethoden ausgelösten Aktionen besitzen eine Behandlung: `Back` (`CardPage.razor`:149–231), `OpenPostings` (`CardPage.razor`:232–234; von `RequestOpenLinkedCard` verwendet), `NavigateToPosting` (`CardPage.razor`:254–259) und `OpenAttachments` (`CardPage.razor`:308–310 bzw. `OverlayHost`). Die Ribbon-Aktion `OpenStatementDraft` selbst ruft `RequestOpenLinkedCard` und benötigt daher keinen gleichnamigen direkten Raise; der vorhandene gleichnamige Handler wird weiterhin von `BankAccountCardViewModel` verwendet.
- **Zentrale Bestätigung und Reentrancy:** Der einzige produktive `Postings_ReverseAsync`-Aufruf in `FinanceManager.Web` liegt hinter `IConfirmationService.ConfirmAsync` (`PostingsCardViewModel.cs`:214–224). Es wurde kein produktiver nativer Browser-`confirm()`-Aufruf gefunden. Die atomare `Interlocked`-Sperre wird vor der Bestätigung gesetzt und im äußeren `finally` zurückgesetzt (`PostingsCardViewModel.cs`:211–253).
- **Modalität:** `ConfirmationDialogHost` wird auf der Kartenseite außerhalb des `backdrop-filter`-Containers `.card-page-content` gerendert (`CardPage.razor`:88–92); dadurch kann die fixed Dialog-Schicht viewportweit wirken.
- **Ressourcen:** XML-Auswertung von `Pages.resx`, `Pages.de.resx` und `Pages.en.resx`: je 1509 Keys, identische Key-Mengen, keine Duplikate. `Confirmation_ReversePosting_Title`, `Confirmation_ReversePosting_Message` und `Ribbon_OpenStatementDraft` sind in allen drei Dateien vorhanden und nicht leer. Im neuen produktiven Diff wurden keine hartcodierten neuen UI-Anzeigetexte gefunden.
- **Persistenz/Backup/Enums:** Der uncommitted Umsetzungsdiff ändert keine persistierten Felder, Entitäten, EF-Migrationen oder Enum-Mitglieder; zusätzliche Backup- oder Enum-Coverage-Anpassungen sind daher nicht erforderlich.
- **Querschnitt:** `inventory/querschnitt.md` wurde geprüft. Die als migriert beschriebene UI-Storno-Stelle ist hinter der zentralen Bestätigung umgesetzt; die ausgenommenen API-/MCP-Einstiegspunkte wurden nicht verändert.

## Kontrollausführungen

- `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --filter "FullyQualifiedName~PostingsCardViewModelReversalTests|FullyQualifiedName~PostingsCardViewModelLinkedTests|FullyQualifiedName~PostingReversalConfirmationResourceTests|FullyQualifiedName~ConfirmDialogTests|FullyQualifiedName~CardPageBackNavigationTests" --nologo --verbosity minimal` — **47/47 bestanden** (nur bereits bekannte NU1510-/BL-Warnungen).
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
- `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs`
- `FinanceManager.Tests/Components/CardPageBackNavigationTests.cs`
- `FinanceManager.Tests/Components/ConfirmDialogTests.cs`
- `FinanceManager.Tests/ViewModels/PostingsCardViewModelLinkedTests.cs`
- `FinanceManager.Tests/ViewModels/PostingsCardViewModelReversalTests.cs`
- `FinanceManager.Tests/ViewModels/PostingReversalConfirmationResourceTests.cs`

Kontextuell geprüft:
- `FinanceManager.Web/Components/Shared/ConfirmDialog.razor`
- `FinanceManager.Web/Components/Shared/ConfirmationDialogHost.razor`
- `FinanceManager.Web/Services/ConfirmationService.cs`
- `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs`
- `FinanceManager.Web/Extensions/NavigationManagerExtensions.cs`
- `FinanceManager.Web/Components/Pages/GenericCardPage.razor`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/plan.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/correction-request.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/inventory/querschnitt.md`
- `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/review-code.5.md`
