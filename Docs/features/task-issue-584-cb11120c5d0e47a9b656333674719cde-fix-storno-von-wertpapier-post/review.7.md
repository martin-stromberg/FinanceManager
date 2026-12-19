# Plan-Review

## Ergebnis

**Status:** Offene Aufgaben vorhanden

## Umgesetzte Planelemente

### Nachschärfung: Dialogtexte (Aufgaben 53–55)

- [x] `Confirmation_ReversePosting_Message` in `Pages.de.resx` — alltagssprachlicher Text mit dreiteiliger Trennung (Unwiderruflichkeit / offener Kontoauszug mit verwerfen-oder-neu-zuordnen / Wegweiser über die Schaltfläche „Kontoauszug"), ohne „kontiert", „Gegenbuchungen", „Buchungsgruppe"; Schaltflächenname exakt wie `Ribbon_OpenStatementDraft` („Kontoauszug") (`FinanceManager.Web/Resources/Pages.de.resx:3073`, Label `Pages.de.resx:1293`).
- [x] `Confirmation_ReversePosting_Message` in `Pages.en.resx` — analoge englische Formulierung („discard", „reassign", Wegweiser „Statement draft"-Button exakt wie `Ribbon_OpenStatementDraft` en) (`Pages.en.resx:3073`, Label `Pages.en.resx:1293`).
- [x] `Confirmation_ReversePosting_Message` in der neutralen `Pages.resx` — identisch zum deutschen Fallback, Key-Gleichstand gewahrt (`Pages.resx:3073`).
- [x] Unabhängige Sichtkontrolle: Der um 2026-12-19 03:45 erneuerte Abnahme-Screenshot `posting-reversal-confirmation-dialog.png` zeigt im realen Browser exakt den neuen deutschen Text inklusive Schaltflächen-Wegweiser — direkter visueller Nachweis, dass der neue Text in der gerenderten Anwendung ankommt.

### Nachschärfung: `Guid.Empty`-Validierung (Aufgabe 56)

- [x] `CardPage.razor.OnParametersSetAsync` — die `statementDraft`-Übernahme fordert zusätzlich `statementDraftId != Guid.Empty`; fehlende, malformed und leere Werte führen einheitlich zu `ReversalStatementDraftId == null` (`FinanceManager.Web/Components/Pages/CardPage.razor:457-460`).

### Nachschärfung: Hidden statt Disabled (Aufgaben 57–58)

- [x] `PostingsCardViewModel.GetRibbonRegisterDefinition` — die Aktion `OpenStatementDraft` wird mit `Hidden = ReversalStatementDraftId == null` erzeugt; bei gesetzter ID ist sie sichtbar und aktiv (`Disabled = false`) (`FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs:152`).
- [x] Generische Hidden-Unterstützung des Ribbons verifiziert: `Ribbon.razor` überspringt `UiRibbonAction`s mit `Hidden == true` beim Rendering vollständig und entfernt dadurch leer werdende Gruppen (`FinanceManager.Web/Components/Shared/Ribbon.razor:193-196,217`).
- [x] Test `GetRibbonRegisters_OpenStatementDraft_Hidden_WhenNoStatementDraftId` — umbenannt/ausgerichtet, assertiert `Hidden == true` (`FinanceManager.Tests/ViewModels/PostingsCardViewModelLinkedTests.cs:345`).
- [x] Test `GetRibbonRegisters_OpenStatementDraft_Enabled_AndRaisesOpenPostingsUrl` — um Nicht-Hidden-Assertion ergänzt; URL-Pinning unverändert app-relativ (`PostingsCardViewModelLinkedTests.cs:368`).
- [x] bUnit `CardPage_MalformedStatementDraftQueryParam_IsIgnored` — Endzustand auf Ausblenden ausgerichtet: kein `button#OpenStatementDraft` im gerenderten Markup, kein Fehler, `ReversalStatementDraftId == null` (`FinanceManager.Tests/Components/CardPageBackNavigationTests.cs:254`).

### Nachschärfung: Tests der Validierung und Ressourcen (Aufgaben 59–60)

- [x] bUnit-Negativtest `CardPage_EmptyGuidStatementDraftQueryParam_IsIgnored` — `?statementDraft=00000000-…` wird ignoriert: Karte rendert ohne Fehler, Draft-ID bleibt `null`, Aktion nicht im Markup (`CardPageBackNavigationTests.cs:293`).
- [x] `ReversePostingConfirmationResources_ContainStatementDraftHint_DeAndEn` — auf den neuen Text ausgerichtet: deutsche Pflichtbestandteile „Kontoauszug"/„verwerfen"/„neu zuordnen"/„Schaltfläche", englische „statement draft"/„discard"/„reassign"/„button" plus exakter Button-Name `"Statement draft"`; Verbot von „kontiert"/„Gegenbuchungen"/„Buchungsgruppe"/„posting group" (`FinanceManager.Tests/ViewModels/PostingReversalConfirmationResourceTests.cs:64-90`).

### Nachschärfung: Navigationssichere, injektionssichere zentrale E2E-Stabilitätswarte (Aufgaben 61–62, 65)

- [x] `BlazorServerSync.WaitForStableElementAsync` — Baseline-/Departure-Semantik mit den drei OR-Signalen implementiert: Der unveränderte Vorgängerzustand (`el === state.baseline && state.baseline.isConnected && el.innerHTML === state.baselineHtml`) führt zu keinem Quiet-Fortschritt; Departure gilt bei detacht Baseline **oder** anderer Elementinstanz **oder** geändertem `innerHTML`-Fingerabdruck derselben Instanz (In-place-Patch-Fall); Inhaltswechsel vor Quiet-Ablauf setzt den Zeitstempel zurück; ohne Baseline entspricht das Verhalten der bisherigen Identitätswarte (`FinanceManager.Tests.E2E/Helpers/BlazorServerSync.cs`, Methode `WaitForStableElementAsync`).
- [x] Injektionssichere JS-Erzeugung — `selector`, `stateKey` und `quiet` werden als serialisierte Funktionsargumente an die ausgewertete Funktion übergeben (vom Plan ausdrücklich zugelassene Variante „als Argumente an die ausgewertete Funktion"), der Zustand wird über `window[key]`-Bracket-Zugriff adressiert; keine rohe Interpolation mehr (`BlazorServerSync.cs`, `stabilityScript` samt `WaitForFunctionAsync`-Argumenten).
- [x] `CaptureElementBaselineAsync` — erfasst den ersten `querySelector`-Treffer samt `innerHTML`-Fingerabdruck in den window-State und wirft bei leerem Treffer eine `XunitException` mit Selektor und aktueller URL (harter Testfehler) (`BlazorServerSync.cs`, Methode `CaptureElementBaselineAsync`).
- [x] `ListPageGateway.WaitForStableInteractiveListAsync` — weiterhin parametrisierte Hülle ohne Baseline-Pflicht, delegiert an die zentrale Methode und profitiert automatisch von deren Nachschärfung (`FinanceManager.Tests.E2E/Helpers/ListPageGateway.cs:236-244`).
- [x] `PostingReversalPlaywrightTests.WaitForPostingCardLoadedAsync` — delegiert parametrisiert (`.card-view`/`__e2eStableCard`) und bleibt baselinefrei für vollständige Seitenladevorgänge nutzbar; die Baseline-Erfassung liegt bei den navigationsauslösenden Klickstellen (`FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs:636-647`).

### Nachschärfung: Kontrollierte Regressionstests (Aufgaben 66–71)

- [x] Testklasse `BlazorServerSyncPlaywrightTests` — neu in `FinanceManager.Tests.E2E/Tests/Infrastructure/` mit browser-only Fixture und kontrolliertem DOM per `SetContentAsync` (`FinanceManager.Tests.E2E/Tests/Infrastructure/BlazorServerSyncPlaywrightTests.cs`).
- [x] `WaitForStableElementAsync_ApostropheSelector_CompletesWithoutScriptError` — Selektor `[data-kind='x']` ohne Script-Syntaxfehler (Zeile 36).
- [x] `WaitForStableElementAsync_NonIdentifierStateKey_CompletesWithoutScriptError` — State-Key `__e2e-stable-key` mit Bindestrichen ohne Script-Syntaxfehler (Zeile 57).
- [x] `WaitForStableElementAsync_UnchangedBaseline_DoesNotComplete` — deterministischer Negativnachweis: unveränderte Baseline, erwarteter Timeout (2,5 s) als Bestehenskriterium (Zeile 79).
- [x] `WaitForStableElementAsync_AfterDeparture_CompletesAfterQuietInterval` — Positivnachweis in beiden Varianten: Element-Ersatz (Signale a/b) und In-place-`innerHTML`-Patch (Signal c) (Zeile 99).
- [x] `CaptureElementBaselineAsync_NoMatchingElement_FailsTest` — pinnt die `XunitException` mit Selektor und URL bei leerem Treffer (Zeile 132).
- [x] **Unabhängige Ausführung durch dieses Review:** `dotnet test FinanceManager.Tests.E2E --filter "FullyQualifiedName~BlazorServerSyncPlaywrightTests"` — **5/5 bestanden** (4,6 s), kein Fehler.

### Nachschärfung: Navigierende Bestandstests und E2E-Assertions (Aufgaben 63–64, 72–73)

- [x] `ConfirmReverseDialogAsync` — erfasst intern als ersten Schritt die Baseline von `.card-view`/`__e2eStableCard` (Zeile 535), bevor der primäre Dialogbutton geklickt wird (Zeile 536); die Kopplung ist für alle dialogbestätigten Storno-Navigationen nicht umgehbar (`PostingReversalPlaywrightTests.cs:533-538`).
- [x] `ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates` — Dialogtext-Assertion auf den neuen Text inklusive Schaltflächen-Wegweiser (`verwerfen|discard`, `neu zuordnen|reassign`, `Schaltfläche|button`, Jargon-Verbot), geometrische Assertions, Sichtbarkeitsnachweis von `#OpenStatementDraft`, Screenshot (`PostingReversalPlaywrightTests.cs:96-142`).
- [x] `ReverseSecurityPosting_StatementDraftLink_NavigatesToCreatedDraft` — Baseline über die Bestätigungs-Hülle **und** explizit unmittelbar vor dem `#OpenStatementDraft`-Klick (Zeilen 167-168); zielspezifische Inhaltsassertion `ETF Kauf` auf der Kontoauszug-Karte (Zeilen 191-196); DB-Gegenprobe `REVERSAL_…` vorhanden.
- [x] `ReverseSecurityPosting_ConfirmationsDisabled_ExecutesWithoutDialog` — explizite Baseline-Erfassung unmittelbar vor dem `#Reverse`-Klick (Zeilen 353-355).
- [x] Direktaufruf-Test umbenannt zu `ReverseSecurityPosting_DirectAccessWithoutQueryParam_LinkIsHidden` — assertiert Nichtvorhandensein (`CountAsync() == 0`) von `button#OpenStatementDraft` und Fehlerfreiheit (Zeilen 217-238).
- [x] Nicht navigierende Tests unverändert vorhanden: `ReverseSecurityPosting_ConfirmationCancel_KeepsGroupUnchanged` (Abbruch, keine Navigation — kein Baseline-Bedarf) und `ReverseUngroupedSavingsPlanActualReport_ShowsValidationErrorWithoutPartialReversal` (serverseitiger Fehler ohne Navigation).
- [x] Screenshots erneuert: `posting-reversal-confirmation-dialog.png`, `posting-reversal-confirmed-card.png`, `posting-reversal-statement-draft.png`, `posting-reversal-cancelled-card.png` mit Dateizeitstempel 2026-12-19 03:45; der Dialog- und der Storno-Karten-Screenshot wurden durch dieses Review visuell geöffnet und zeigen den neuen Text bzw. die sichtbare Linked-Aktion „Kontoauszug" in der Gruppe VERKNÜPFTE INFORMATIONEN.
- [x] **Unabhängige Ausführung durch dieses Review (Unit/bUnit):** Gezielter Lauf der betroffenen Klassen `PostingsCardViewModelLinkedTests`, `CardPageBackNavigationTests`, `PostingReversalConfirmationResourceTests`, `PostingsCardViewModelReversalTests` — **43/43 bestanden**; die fünf Schlüsseltests der Nachschärfung (`CardPage_EmptyGuidStatementDraftQueryParam_IsIgnored`, `GetRibbonRegisters_OpenStatementDraft_Hidden_WhenNoStatementDraftId`, `GetRibbonRegisters_OpenStatementDraft_Enabled_AndRaisesOpenPostingsUrl`, `CardPage_MalformedStatementDraftQueryParam_IsIgnored`, `ReversePostingConfirmationResources_ContainStatementDraftHint_DeAndEn`) einzeln gefiltert **5/5 bestanden**.

## Offene Aufgaben

- [ ] Aufgabe 74 (Verifikation und Gesamttests inkl. Dokumentation in `test-results.md`) — teilweise umgesetzt: `test-results.md` dokumentiert unverändert die **Vor-Nachschärfung-Runde** (Stand 2026-12-19 02:45, im Plan-Commit `9f399b5d` committed): Sie nennt den inzwischen umbenannten Test `ReverseSecurityPosting_DirectAccessWithoutQueryParam_LinkStaysDisabled`, beschreibt den alten Dialogtext mit „erneut kontiert", weist 314/314 E2E-Tests aus (die nachgeschärfte Suite enthält mit den fünf `BlazorServerSyncPlaywrightTests` 319) und enthält keinerlei Erwähnung der neuen Infrastruktur-Testklasse, der Hidden-Umstellung oder der Baseline-Mechanik. Ein Ergebnis-Artefakt eines post-nachschärften Gesamtlaufs existiert nicht: `TestResults/rt-e2e/test-results-e2e-tests.trx` (02:37) enthält 314 Ergebnisse und **keinen** `BlazorServerSyncPlaywrightTests`-Eintrag; im gesamten Repository existiert kein TRX/Log mit einem Lauf nach 03:20 (nur ein einzelnes Session-Log — unvereinbar mit einer Gesamtsuite, vereinbar mit einem kleinen gezielten Lauf, der die erneuerten Screenshots erzeugte). Die in der Tasks-Datei behaupteten Gesamtnachweise (319/319 E2E, 3513/3513 reguläre Tests, dokumentiert in `test-results.md`) sind damit weder dokumentiert noch artefaktgestützt nachweisbar. Gezielte Teile sind dagegen belegt: erneuerte Screenshots mit korrektem neuem Inhalt (visuell durch dieses Review verifiziert) sowie die vom Review unabhängig ausgeführten grünen Läufe der betroffenen Unit-/Komponententests (43/43) und der `BlazorServerSyncPlaywrightTests` (5/5). Offen bleiben: die Ausführung bzw. der Nachweis der vollständigen E2E-Gesamtsuite sowie der regulären/Integrations-Gesamtläufe nach der Nachschärfung und die Aktualisierung von `test-results.md`.

## Hinweise

- Die Umsetzung der JS-Robustheit nutzt die vom Plan ausdrücklich zugelassene Argumentübergabe an die ausgewertete Funktion statt reiner `JsonSerializer.Serialize`-Interpolation — das ist eine plan konforme, sogar stärkere Variante, keine Abweichung.
- Die vier erneuerten Screenshots tragen Zeitstempel innerhalb von zehn Sekunden (03:45:17–03:45:27); zusammen mit dem einzelnen Session-Log nach 03:20 spricht das eher für einen kleinen gezielten Lauf oder eine Artefakt-Ablage als für die behauptete 34-minütige Gesamtsuite. Für die finale Verifikation sollte der Gesamtlauf mit TRX-Nachweis und dokumentierten Zählern nachgeholt werden.
- Die nicht navigierenden Bestandstests (`..._ConfirmationCancel_...`, `..._ShowsValidationError...`) benötigen plangemäß keine Baseline und sind unverändert — keine Lücke.
- Die um 03:23 neu gebaute E2E-Assembly und der einzelne Session-Lauf danach zeigen, dass zumindest ein realer Browserlauf gegen die nachgeschärfte Implementierung stattfand; die `ETF Kauf`-Inhaltsassertion und die Hidden-Assertions sind im Testcode verankert und wurden vom Review zeilenweise geprüft.
