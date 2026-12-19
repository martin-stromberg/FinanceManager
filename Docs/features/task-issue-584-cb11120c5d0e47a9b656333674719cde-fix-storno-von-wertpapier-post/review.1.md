# Plan-Review

## Ergebnis

**Status:** Vollständig umgesetzt

## Umgesetzte Planelemente

- [x] `PostingsCardViewModel.ReverseAsync` (ViewModel, geänderte Methode) — zentrale `ConfirmationService.ConfirmAsync`-Prüfung nach dem `Posting == null`-Guard und vor `Loading = true`/Fehlerreset/API-Aufruf eingefügt; bei `false` sofortiger zustandsneutraler Return (`FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`:198–207); Request-Vertrag exakt wie geplant: `Confirmation_ReversePosting_Title`, `Confirmation_ReversePosting_Message`, `ContextId = $"ReversePosting:{Id}"`, `ConfirmationSeverity.Warning`; anschließender API-/Navigations-/Fehlerpfad unverändert
- [x] `AGENT.md` (Projektregel) — neuer erster Bullet im Abschnitt `Weitere projektspezifische Regeln` mit der verbindlichen Bestätigungsregel inkl. Verbot direkter API-Aufrufe ohne Prüfung, Verbot von Browser-`confirm()`, Schutz der `ShowConfirmations`-Option und MCP-Approval-Ausnahme (`AGENT.md`:36)
- [x] Ressourcen-Keys `Confirmation_ReversePosting_Title` und `Confirmation_ReversePosting_Message` in `Pages.de.resx` (Zeilen 3069–3070), `Pages.en.resx` (Zeilen 3069–3070) und `Pages.resx` (Zeilen 3069–3070) — Texte entsprechen den geplanten Formulierungen (de/neutral identisch, en übersetzt)
- [x] `PostingReversalConfirmationResourceTests` (Testklasse) — angelegt (`FinanceManager.Tests/ViewModels/PostingReversalConfirmationResourceTests.cs`); Test `ReversePostingConfirmationResources_Exist_DeAndEn` prüft beide Keys über den realen `PagesStringLocalizer` unter de/de-DE/en/en-US auf Vorhandensein, Nicht-Leere und Nicht-Gleichheit mit dem technischen Key
- [x] Hilfsmethode `CreateVm(..., Mock<IConfirmationService>? confirmations = null)` in `PostingsCardViewModelReversalTests` — optionaler Mock-Parameter mit ServiceProvider-Registrierung, ohne Parameter bisheriges Verhalten (`PostingsCardViewModelReversalTests.cs`:37–51)
- [x] Hilfsmethode `CreateVmWithRealConfirmationService` — echter `ConfirmationService` mit gemocktem `IApiClient` und `NullLogger` (`PostingsCardViewModelReversalTests.cs`:182–194)
- [x] Test `ReverseAsync_CancelledConfirmation_DoesNotCallReverseApi` — Regressionstest vorhanden; Rot-Nachweis vor dem Fix in `test-results.md` dokumentiert (`PostingsCardViewModelReversalTests.cs`:275–304)
- [x] Test `ReverseAsync_ConfirmedConfirmation_CallsReverseApiAndNavigates` — verifiziert Request-Vertrag (Keys, Severity, ContextId) per `It.Is<ConfirmationRequest>`, genau einen API-Aufruf und Navigation zur ersten Storno-ID (`PostingsCardViewModelReversalTests.cs`:312–352)
- [x] Test `ReverseAsync_ConfirmationsDisabled_ExecutesImmediatelyWithoutPendingRequest` — echter `ConfirmationService`, `ShowConfirmations == false`, kein `OnShow`, `CurrentRequest == null`, sofortiger API-Aufruf (`PostingsCardViewModelReversalTests.cs`:359–390)
- [x] Test `ReverseAsync_WhenPostingIsNotLoaded_DoesNotRequestConfirmation` — weder `ConfirmAsync` noch API-Aufruf bei `Posting == null` (`PostingsCardViewModelReversalTests.cs`:397–411)
- [x] Angepasste Bestandstests `ReverseAsync_ShouldRaiseNavigateToPostingAction_OnSuccess` und `ReverseAsync_ShouldSetLastError_WhenApiFails` — beide nutzen explizit `CreateConfirmedConfirmationMock()` und laufen damit bewusst über den bestätigten Pfad (`PostingsCardViewModelReversalTests.cs`:201–266)
- [x] Test `ConfirmDialog_RendersReversePostingRequest_WithWarningSeverity` in `ConfirmDialogTests` — bUnit-Rendering der storno-spezifischen Anfrage inkl. Resource-Keys und `confirm-severity-warning`-Klasse (`FinanceManager.Tests/Components/ConfirmDialogTests.cs`:88–103)
- [x] Hilfsmethode `OpenReverseConfirmationAsync` in `PostingReversalPlaywrightTests` — Interaktivitätswarten, genau ein `#Reverse`-Klick, Warten auf sichtbaren `.confirm-dialog` mit aussagekräftigem Timeout-Fehler (`PostingReversalPlaywrightTests.cs`:244–258)
- [x] Hilfsmethoden `ConfirmReverseDialogAsync` / `CancelReverseDialogAsync` — klicken `.confirm-dialog-actions button:not(.secondary)` bzw. `.secondary` und warten auf das Verschwinden des Dialogs (`PostingReversalPlaywrightTests.cs`:260–279)
- [x] Hilfsmethode `AssertConfirmationDialogGeometryAsync` — BoundingBox-Assertions für Dialog im Viewport sowie `#confirm-title`, `#confirm-message`, `.confirm-dialog-actions` und beide Buttons innerhalb der Dialoggrenzen (Toleranz 2 px, im geplanten Rahmen von 1–2 px) (`PostingReversalPlaywrightTests.cs`:281–316)
- [x] Hilfsmethode `CaptureAsync` — Full-Page-Screenshots im `acceptance-shots`-Ausgabemuster (`PostingReversalPlaywrightTests.cs`:318–328)
- [x] Hilfsmethode `SetShowConfirmationsAsync(Guid userId, bool enabled)` — lädt den Testbenutzer über den SQLite-`AppDbContext`, ruft `User.SetShowConfirmations(enabled)` (existiert in `FinanceManager.Domain` `User.cs`:273) und speichert (`PostingReversalPlaywrightTests.cs`:330–340)
- [x] Angepasster E2E-Test `ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates` — Dialoganzeige, Geometrie-Assertion, Screenshot, DB-Gegenprobe „keine Mutation vor Bestätigung", Bestätigungsklick, Navigation, Screenshot der Zielkarte, Persistenzasserts (`PostingReversalPlaywrightTests.cs`:84–152)
- [x] Angepasster E2E-Test `ReverseUngroupedSavingsPlanActualReport_ShowsValidationErrorWithoutPartialReversal` — Bestätigungsklick vor der erwarteten serverseitigen Fehlermeldung eingefügt (`PostingReversalPlaywrightTests.cs`:160–199)
- [x] Neuer E2E-Test `ReverseSecurityPosting_ConfirmationCancel_KeepsGroupUnchanged` — Abbrechen schließt Dialog, URL/Karte unverändert, keine Fehlermeldung, keine Storno-Marker, keine Gegenbuchungen (`PostingReversalPlaywrightTests.cs`:201–236)
- [x] Neuer E2E-Test `ReverseSecurityPosting_ConfirmationsDisabled_ExecutesWithoutDialog` — `ShowConfirmations == false` vorab persistiert, kein `.confirm-dialog`, direkte Stornierung mit Navigation und Persistenzwirkung (`PostingReversalPlaywrightTests.cs`:238–279)
- [x] Verifikation — gezielte E2E-Tests 4/4, Unit-Suite 3504/3504, Integrationstests 249/249, E2E-Gesamtsuite 311/312 (einziger Fehlschlag als unabhängiger, reproduzierbar grüner Flake eingeordnet), Screenshots sichtgeprüft; alles in `test-results.md` dokumentiert

## Hinweise

- Der einzige Fehlschlag der E2E-Gesamtsuite (`ListTableLayoutPlaywrightTests.BudgetPurposeCard_EmbeddedRulesTable_NoTableHorizontalOverflow`) ist in `test-results.md` als lastabhängiger Flake ohne Codeberührung zu dieser Änderung eingeordnet und beim isolierten Re-Lauf grün — keine Planlücke, aber beim Merge-/CI-Lauf beobachten.
- Im Deaktiviert-E2E-Test wird die Abwesenheit des Dialogs über ein festes `WaitForTimeoutAsync(1500)` plus Count-Assertion geprüft — funktional korrekt (ein nicht vorhandenes Element kann nicht per Event abgewartet werden), aber prinzipbedingt timing-sensitiv; die anschließende Navigationswartezeit von 15 s puffert langsame Systeme ausreichend ab.
- Alle Arbeiten liegen als uncommittete Änderungen im Working Tree vor (Produktivcode, Tests, resx, `AGENT.md`); das Review bewertet den tatsächlichen Dateiinhalt, nicht den Commit-Stand.
