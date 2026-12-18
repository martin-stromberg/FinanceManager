# Bestandsaufnahme: Bestätigungsdialog für die Stornierung einer Buchung mit Kontoauszug-Hinweis und Kontoauszug-Link

## Status und Abgrenzung

- Branch: `task/issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post`
- Aktualisiert am: 2026-12-18T22:14+01:00 (zweite Bestandsaufnahme nach Korrekturanforderung); die Erstaufnahme bezog sich auf Commit `4889d33c06d9d3c2005e645ef8ca971c8fa8a41d` vom 2026-12-16.
- Untersuchter Arbeitsstand: Planungscommit `60e093e2` bzw. `760a086d` **plus uncommittete Implementierung** (13 geänderte getrackte Dateien, +824/−128 Zeilen). Produktiv betroffen: `PostingsCardViewModel.cs`, `CardPage.razor`, die drei `Pages*.resx` und `AGENT.md`; übrige Änderungen sind Tests und Lifecycle-Dokumente.
- Produktcode, Testcode und Konfiguration wurden für diese Bestandsaufnahme nicht geändert.
- Diese Inventur ist eine Faktensammlung des Ist-Zustands. Sie enthält keine Implementierung und keine Bewertung alternativer Umsetzungen.
- Die Anforderung wurde nachträglich korrigiert/erweitert (`correction-request.md`, freigegeben am 2026-12-18): Der Dialogtext soll den Hinweis enthalten, dass ein **offener Kontoauszug** für die Originalbuchung erstellt wird, und die nach der Stornierung angezeigte **Stornobuchung soll einen Link zum Kontoauszug** anbieten. Zusätzlich sind zwei Review-Nacharbeiten freigegeben: Dialogtext-Verständlichkeit und Zentralisierung duplizierter E2E-Stabilitätslogik.
- Scope-Ausschlüsse der Anforderung sind im Ist-Stand bestätigt: Der API-Endpunkt hat kein Confirm-Flag, und das MCP-Tool `fm_posting_reverse` besitzt einen eigenen Approval-Mechanismus; beide sind keine UI-Bestätigungspfade. Die serverseitige Storno-Fachlogik darf nicht geändert werden.

## Detaildokumente

1. [Datenmodell und DTOs](inventory/models.md)
2. [Interfaces](inventory/interfaces.md)
3. [Enums](inventory/enums.md)
4. [Logik und UI-Infrastruktur](inventory/logic.md)
5. [Querschnitt der zentralen Bestätigungsinfrastruktur und der Kontoauszug-Link-Konventionen](inventory/querschnitt.md)
6. [Testausgangszustand und bestehende Tests](inventory/tests.md)

## Zentrale Feststellungen

### Umsetzungsstand der ursprünglichen Anforderung (uncommitted)

1. `ReverseAsync()` in `PostingsCardViewModel` ruft inzwischen vor dem API-Call `ConfirmationService.ConfirmAsync` mit `ConfirmationRequest` auf (`TitleResourceKey: "Confirmation_ReversePosting_Title"`, `MessageResourceKey: "Confirmation_ReversePosting_Message"`, `ContextId: $"ReversePosting:{Id}"`, `Severity: Warning`). Bei `false` endet die Methode ohne API-Aufruf; `Loading` wird erst nach Bestätigung gesetzt (`FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`:199–244).
2. Eine `Interlocked.CompareExchange`-Sperre (`_reverseInProgress`) verhindert überlappende Storno-Ausführungen; sie wird vor der Bestätigung gesetzt und im äußeren `finally` zurückgesetzt.
3. Die resx-Keys `Confirmation_ReversePosting_Title`/`Confirmation_ReversePosting_Message` existieren in `Pages.resx`, `Pages.de.resx` und `Pages.en.resx` mit identischer Key-Menge (je 1508 Keys, keine Duplikate — Kontrollauszählung im Code-Review).
4. `ConfirmationDialogHost` wurde auf `CardPage.razor` **aus** `.card-page-content` **herausverlegt** (Ende des äußeren Containers), weil das dortige `backdrop-filter` einen Containing-Block für `position:fixed` bildet und den Abdunkelungs-Layer auf die Panel-Grenzen beschnitten hätte (`CardPage.razor`:88–92 mit erläuterndem Kommentar).
5. `AGENT.md` enthält inzwischen die geforderte dauerhafte Regel: Aktionen mit Lösch-/Storno-/Archivierungs-/Massenverarbeitungs-/irreversiblem Charakter dürfen aus der UI erst nach zentraler Bestätigung über `IConfirmationService.ConfirmAsync` ausgeführt werden; Browser-`confirm()` ist unzulässig; `ShowConfirmations` darf nicht umgangen werden; MCP-Approvals bleiben zulässig (uncommitted, erster Punkt unter „Weitere projektspezifische Regeln").

### Feststellungen zur Korrekturanforderung (Kontoauszug-Hinweis und Kontoauszug-Link)

6. **Der Kontoauszug-Hinweis fehlt im aktuellen Dialogtext.** Der derzeitige deutsche Text lautet: „Die Buchung und alle Buchungen ihrer Buchungsgruppe werden storniert. Dabei werden Gegenbuchungen erzeugt; die ursprünglichen Buchungen bleiben als storniert erhalten. Dieser Vorgang kann nicht rückgängig gemacht werden. Fortfahren?" (englisch analog). Weder „Kontoauszug" noch das Verwerfen/erneute Kontieren und Buchen werden erwähnt — in keiner der drei resx-Dateien.
7. **`ReversalResultDto.StatementDraftId` ist bereits heute Teil des API-Vertrags** (`FinanceManager.Shared/Dtos/Postings/ReversalResultDto.cs`:13, nicht-nullable `Guid`). `ApiClient.Postings_ReverseAsync` deserialisiert das vollständige DTO (`FinanceManager.Shared/ApiClient.Postings.cs`:134–146). Das ViewModel hat die ID also **unmittelbar nach dem bisherigen API-Aufruf verfügbar** — sie wird aktuell einfach nicht ausgewertet; nur `CreatedReversalIds.FirstOrDefault()` wird verwendet.
8. **Der `StatementDraftId`-Wert ist bei erfolgreicher Stornierung garantiert vorhanden:** `CanReverseAsync` lehnt Gruppen ohne Bankbuchung mit Konto mit `ReversalValidationErrorKind.NoBankDraftSource` ab, und `ReversePostingAsync` wirft im selben Fall eine `InvalidOperationException` — ein erfolgreicher Storno erzeugt daher immer genau einen Auszugsentwurf (`FinanceManager.Infrastructure/Postings/PostingReversalService.cs`:162–169, 366–371, 495–572).
9. **Die Detailkarte wird nach der Navigation vollständig neu aufgebaut — der In-Memory-Wert geht verloren:** `NavigateToPosting` navigiert zu `card/postings/{reversalId}` (`CardPage.razor`:253–258). Da Route und Seitenkomponente identisch bleiben, läuft `OnParametersSetAsync` erneut, erzeugt über `ActivatorUtilities.CreateInstance` eine **komplett neue ViewModel-Instanz** und lädt diese über `InitializeAsync(Id)` → `LoadAsync` → `Postings_GetByIdAsync` (`CardPage.razor`:438–458). Der `StatementDraftId` aus dem Storno-Ergebnis steht dieser neuen Instanz nicht mehr zur Verfügung.
10. **`PostingServiceDto` enthält keinen Kontoauszug-Bezug** — weder `StatementDraftId` noch eine vergleichbare Referenz. Die Serverseite liefert ihn bei `Postings_GetByIdAsync` folglich nicht. Auch `StatementDraftEntry` besitzt **keine Rückreferenz auf Postings**; der Entwurf trägt lediglich den schwachen Hinweis `OriginalFileName = $"REVERSAL_{draftSource.Id}"` auf die ursprüngliche Bankbuchung (nicht auf die Storno-Buchung). Eine serverseitige Ableitung des Entwurfs aus der geladenen Storno-Buchung ist im Ist-Stand über den bestehenden Vertrag nicht möglich.
11. **Übergabe über die Navigations-URL ist ein etabliertes Projekt-Muster:** `CardPage.razor` liest bereits die Query-Parameter `back` und `prefill` über `[SupplyParameterFromQuery]` (`CardPage.razor`:102–103); das Zusammensetzen von Zielen mit Query-Teil ist Präzedenzfall (`BankAccountCardViewModel.cs`:616 — `card/statement-drafts/{draftId}?quickEdit=true`; `BuildCardPath` mit `?back=` in `CardPage.razor`:115–121). Ob der Link auf diesem Weg ohne API-Vertragsumbau realisiert wird oder der Vertrag erweitert wird, ist eine Planungsentscheidung; beide Faktenlagen sind dokumentiert.
12. **Navigation zu Kontoauszügen ist projektweit einheitlich anwendungsrelativ:** `card/statement-drafts/{id}` (Liste/Detail), `card/statement-drafts/entries/{entryId}?draftId={draftId}` (Entwurfsposten). Beispiele: `Home.razor`:52 (`<a href="@($"card/statement-drafts/{_vm.FirstDraftId}")"`), `StatementDraftsListViewModel.cs`:61, `NavigationManagerExtensions.cs`:78, `BankAccountCardViewModel.cs`:616–617 über die UI-Aktion `OpenStatementDraft`, deren Handler in `CardPage.razor`:234–236 das Payload direkt an `NavigateTo` übergibt. Der Guard-Test `RazorRootAbsolutePathTests` lehnt root-absolute interne Pfade ab; Merge-Commit `f3b477e5` (#703) ist der unmittelbare Präzedenzfall für anwendungsrelative Kontoauszug-Hinweislinks inklusive Validierung des Linkziels.
13. **Entitätsbezogene Links folgen der Ribbon-Konvention:** verknüpfte Informationen liegen in der Gruppe `Ribbon_Group_Linked` (im Posting-Card-ViewModel z. B. `OpenAccount`/`OpenContact`/`OpenSavingsPlan`/`OpenSecurity`/`OpenAttachments` über `RequestOpenLinkedCard`, siehe `PostingsCardViewModel.cs` Linked-Tab). Daneben existiert das Muster inhaltlicher Karten-Links (`Home.razor`:52 `alert-link`). Die Reihenfolge Navigation → Actions → Linked ist im Ist-Stand eingehalten.
14. **Review-Nacharbeiten sind noch offen:** Der Usability-Befund (unverständlicher Modellbegriff „Buchungsgruppe", fehlende Transparenz über Anzahl betroffener Buchungen; Empfehlung: `MessageArgs`-Platzhalter) und der Code-Review-Befund (duplizierte Stabilitätswarte `WaitForStableInteractiveListAsync` in `ListPageGateway.cs`:236–251 vs. `WaitForPostingCardLoadedAsync` in `PostingReversalPlaywrightTests.cs`:477–503, beide mit 400-ms-Quiet-Intervall und `window.__e2eStable*`/`__e2eStableCard`-Zustandsmaschine) sind im aktuellen Arbeitsstand unverändert vorhanden. Eine zentrale `WaitForStableElementAsync`-Hilfe existiert in `BlazorServerSync.cs` noch nicht.

### Unveränderte Kernfeststellungen der Erstaufnahme

15. Der zentrale Bestätigungsmechanismus existiert vollständig: `IConfirmationService`, scoped `ConfirmationService`, `ConfirmationRequest` (mit `MessageArgs`-Unterstützung), `ConfirmationSeverity` (`Default`/`Warning`/`Critical`), `ConfirmationDialogHost` und `ConfirmDialog`. `ShowConfirmations` steuert, ob `ConfirmAsync` wartet oder sofort `true` liefert; Fallback bei unlesbarer Option ist `true`.
16. Die Ribbon-Aktion `Reverse` liegt in `Ribbon_Group_Actions`, Label `Ribbon_Reverse`, Icon `undo`, deaktiviert bei `IsReversed`/`IsReversal`; nur `Back` trägt `MobileShortcut = true`.
17. Der HTTP-Endpunkt `POST api/postings/{id}/reverse` führt serverseitig ohne UI-Confirm-Flag aus; das MCP-Tool `fm_posting_reverse` ist approval-pflichtig. Beide außerhalb des UI-Umfangs.
18. Der produktive Querschnitt zählt 44 zentrale `ConfirmAsync`-Verwendungen; die Storno-Ribbon-Aktion war der einzige relevante unbestätigte destruktive UI-Pfad und ist inzwischen migriert.
19. Die Storno-Felder (`ReversedByPostingId`, `ReversalForPostingId`, `ReversedByUserId`, `ReversedAtUtc`) sind Teil von Entität, DTO, Backup und Restore. Auch die Korrekturanforderung erzeugt nach Ist-Stand keine neuen persistierten Felder (der Kontoauszug-Bezug wird nicht persistiert, sondern aus dem Storno-Ergebnis bzw. der Navigation abgeleitet).

## Testausgangszustand in Kurzform

Ursprüngliche Baseline (Erstinventur, Commit `4889d33c`, 2026-12-16):

| Lauf | Ergebnis |
|------|----------|
| Reguläre Tests | 3498 erfolgreich, 0 fehlgeschlagen, 0 übersprungen, Exit-Code 0 |
| Integrationstests | 249 erfolgreich, 0 fehlgeschlagen, 0 übersprungen, Exit-Code 0 |
| E2E-Tests | 310 erfolgreich, 0 fehlgeschlagen, 0 übersprungen, Exit-Code 0 |

Nachweise über den Zwischenstand mit Implementierung (uncommitted, dokumentiert in `../test-results.md` und `../review-code.md`; nicht Teil der Inventur-Testartifacts):

| Lauf | Ergebnis |
|------|----------|
| `FinanceManager.Tests` gezielt (Reversal/Confirm-Filter) | 17/17 bestanden |
| `FinanceManager.Tests` Gesamt | 3505/3505 bestanden |
| `FinanceManager.Tests.Integration` Gesamt | 249/249 bestanden |
| `FinanceManager.Tests.E2E` gezielt `PostingReversalPlaywrightTests` | 4/4 bestanden |
| `FinanceManager.Tests.E2E` Gesamtsuite | 312/312 bestanden (33 min 46 s) |
| Node-Skripttests | 78/78 bestanden |

Für diese Aktualisierung der Bestandsaufnahme wurde die vollständige Baseline **nicht** erneut ausgeführt (freigegebene Vereinfachung, da Produktivcode durch die Inventur unverändert bleibt); der dokumentierte Ausgangslauf der Erstinventur bleibt der Preexisting-Nachweis, die späteren Läufe sind separat ausgewiesen. Details, Befehle, Umgebung und Nachweise stehen in [tests.md](inventory/tests.md).

## Für die Umsetzung relevante Ist-Fakten

- `ConfirmationRequest` unterstützt `MessageArgs` — die vom Usability-Review empfohlenen Platzhalter (z. B. Anzahl betroffener Buchungen) erfordern keine Infrastrukturänderung. Die Anzahl wäre allerdings vor dem Storno nur über einen zusätzlichen Aufruf (`api/postings/{id}/validate-reversal` liefert keine Anzahl; Gruppenmitglieder sind clientseitig aktuell nicht abrufbar) oder eine Schätzung ermittelbar — der Ist-Stand kennt clientseitig keine Gruppengröße.
- Der Bestätigungsdialog erhält seine Texte ausschließlich über Resource-Keys; die Korrektur des Erklärungstextes ist eine reine resx-Änderung in drei Dateien, sofern keine Platzhalter hinzukommen.
- `ReverseAsync` navigiert zur **ersten** erzeugten Storno-Buchung (`CreatedReversalIds.FirstOrDefault()`); bei Gruppen mit mehreren Buchungen entstehen mehrere Storno-Buchungen. Der Kontoauszug ist gruppeneinheitlich (ein Entwurf pro Storno-Vorgang).
- Der `OpenStatementDraft`-UI-Aktionshandler in `CardPage.razor` navigiert das Payload ungeprüft direkt (`CardPage.razor`:234–236); der `Back`-Handler validiert dagegen gegen `IsSameOriginUri` und eine geschlossene Präfix-Whitelist (`card/`, `list/`, `reports/`).
- Statement-Draft-Karten besitzen einen eigenen Router-Eintrag `[CardRoute("statement-drafts")]` (`StatementDraftCardViewModel.cs`:13); Entwurfsposten `[CardRoute("statement-drafts", "entries")]` (`StatementDraftEntryCardViewModel.cs`:25).

## Gesondert markierte Unsicherheiten

- Ob der Kontoauszug-Link über einen Query-Parameter der Navigations-URL, über eine Erweiterung von `PostingServiceDto`/Endpunkt oder über einen anderen bestehenden Mechanismus realisiert wird, ist eine Planungsentscheidung; die Inventur dokumentiert nur, dass der Ist-Stand nach dem Neuladen der Karte keinen serverseitigen Bezug kennt.
- Die konkrete Formulierung der korrigierten Dialogtexte (de/en) und die endgültige Platzierung des Links (Ribbon-Gruppe `Linked` vs. Karten-Link) sind Planungs-/Umsetzungsentscheidungen.
- Die neutrale `Pages.resx` ist historisch nicht konsistent englisch; die bisherige Praxis wurde bei den neuen Keys fortgeführt (neutral = deutscher Text).
