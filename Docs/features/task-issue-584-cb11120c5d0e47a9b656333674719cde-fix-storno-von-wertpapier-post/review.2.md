# Plan-Review

## Ergebnis

**Status:** Vollständig umgesetzt

## Umgesetzte Planelemente

### Zentraler Bestätigungsdialog und ursprünglicher Storno-Umfang

- [x] `PostingsCardViewModel.ReverseAsync` (geänderte ViewModel-Methode) — zentrale `ConfirmationService.ConfirmAsync`-Prüfung nach dem `Posting == null`-Guard und vor `Loading = true`, Fehlerreset und API-Aufruf vorhanden; bei `false` erfolgt ein zustandsneutraler Return ohne API-Aufruf, Reload oder Navigation. Der Request verwendet exakt `Confirmation_ReversePosting_Title`, `Confirmation_ReversePosting_Message`, `ContextId = $"ReversePosting:{Id}"` und `ConfirmationSeverity.Warning`; Reentrancy wird zusätzlich per `Interlocked` verhindert (`FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs:208-255`).
- [x] `ConfirmationDialogHost` auf Kartenseiten — weiterhin außerhalb von `.card-page-content` gehostet, sodass der viewportweite Dialog nicht durch `backdrop-filter` beschnitten wird (`FinanceManager.Web/Components/Pages/CardPage.razor:88-92`).
- [x] Projektregel für irreversible/hochwirksame UI-Aktionen — verbindliche `IConfirmationService.ConfirmAsync`-Regel inklusive Verbot direkter UI-Aufrufe ohne Prüfung und Verbot nativem Browser-`confirm()` in `AGENT.md` vorhanden (`AGENT.md`, Abschnitt „Weitere projektspezifische Regeln"). Im Produktivcode von `FinanceManager.Web` wurde kein Browser-`confirm()` gefunden.
- [x] Ressourcen `Confirmation_ReversePosting_Title` und `Confirmation_ReversePosting_Message` — in allen drei Ressourcendateien vorhanden; die Message wurde im Korrekturumfang verständlich umformuliert, enthält den Kontoauszug-/statement-draft-Hinweis und weder „Buchungsgruppe" noch „posting group" (`FinanceManager.Web/Resources/Pages.de.resx:3073`, `Pages.en.resx:3073`, `Pages.resx:3073`).
- [x] `PostingsCardViewModelReversalTests.CreateVm(..., Mock<IConfirmationService>? confirmations = null)` — optionale Mock-Registrierung vorhanden (`FinanceManager.Tests/ViewModels/PostingsCardViewModelReversalTests.cs:37`).
- [x] `CreateVmWithRealConfirmationService` — echte `ConfirmationService`-Instanz für den deaktivierten Dialogpfad vorhanden (`PostingsCardViewModelReversalTests.cs:182`).
- [x] Regressionstest `ReverseAsync_CancelledConfirmation_DoesNotCallReverseApi` — vorhanden; er prüft Abbruch ohne API-Aufruf, Fehlerreset, Reload oder Navigation (`PostingsCardViewModelReversalTests.cs:239`).
- [x] Test `ReverseAsync_ConfirmedConfirmation_CallsReverseApiAndNavigates` — vorhanden; prüft Request-Vertrag, Severity, ContextId, API-Aufruf und Navigation inklusive `statementDraft=`-Suffix (`PostingsCardViewModelReversalTests.cs:277`).
- [x] Test `ReverseAsync_ConfirmationsDisabled_ExecutesImmediatelyWithoutPendingRequest` — vorhanden und nutzt den echten Service mit `ShowConfirmations == false` (`PostingsCardViewModelReversalTests.cs:402`).
- [x] Test `ReverseAsync_WhenPostingIsNotLoaded_DoesNotRequestConfirmation` — vorhanden (`PostingsCardViewModelReversalTests.cs:583`).
- [x] Bestehender API-Fehlertest `ReverseAsync_ShouldSetLastError_WhenApiFails` — auf explizit bestätigten Dialog ausgerichtet (`PostingsCardViewModelReversalTests.cs:201`). Der frühere reine Erfolgs-/Payload-Pinning-Test wurde durch den dedizierten neuen Query-Parameter-Test ersetzt; genau diese Alternative erlaubt der Plan ausdrücklich.
- [x] `ConfirmDialog_RendersReversePostingRequest_WithWarningSeverity` — bUnit-Test für die storno-spezifische Warning-Darstellung vorhanden (`FinanceManager.Tests/Components/ConfirmDialogTests.cs:88`).

### Kontoauszug-Verknüpfung nach erfolgreichem Storno

- [x] Feld/Eigenschaft `ReversalStatementDraftId` in `PostingsCardViewModel` — öffentlich setzbar vorhanden und steuert den Enabled-Zustand der Linked-Aktion (`PostingsCardViewModel.cs:32-37`).
- [x] Navigations-Payload nach erfolgreichem Storno — hat die Form `{reversalId}?statementDraft={draftId}`; bei fehlender Storno-ID erfolgt weiterhin Reload statt Navigation (`PostingsCardViewModel.cs:230-240`).
- [x] Ribbon-Aktion `OpenStatementDraft` — in der Linked-Gruppe vorhanden, mit Resource-Key `Ribbon_OpenStatementDraft`, Icon `icons/sprite.svg#external`, Größe `Small`, deaktiviert bei fehlender Draft-ID und Callback `RequestOpenLinkedCard("statement-drafts", ReversalStatementDraftId)` (`PostingsCardViewModel.cs:146-153`). Das Icon existiert im Sprite (`FinanceManager.Web/wwwroot/icons/sprite.svg:23`).
- [x] Ribbon-Gruppenreihenfolge und Mobile-Shortcut — Rückgabe bleibt Navigation → Actions → Linked; `MobileShortcut = true` ist weiterhin nur bei `Back` gesetzt (`PostingsCardViewModel.cs:141-164`).
- [x] Ressource `Ribbon_OpenStatementDraft` — in allen drei resx-Dateien vorhanden; deutsch „Kontoauszug", englisch/neutral „Statement draft" (`Pages.de.resx:1293`, `Pages.en.resx:1293`, `Pages.resx:1293`).
- [x] Query-Parameter `statementDraft` in `CardPage.razor` — `[SupplyParameterFromQuery(Name = "statementDraft")]` vorhanden (`CardPage.razor:104`).
- [x] GUID-Validierung und Übergabe — nur ein per `Guid.TryParse` parsebarer Wert wird vor `InitializeAsync` an `postingsVm.ReversalStatementDraftId` übergeben; fehlende oder malformed Werte werden ohne Fehler ignoriert (`CardPage.razor:454-462`).
- [x] `NavigateToPosting`-Handler — unverändert app-relative Zusammensetzung `card/postings/{payload}`, wodurch das Query-Suffix ohne Handleränderung transportiert wird (`CardPage.razor:254-258`).

### Unit-, bUnit- und Ressourcentests des Korrekturumfangs

- [x] Test `ReverseAsync_ConfirmedConfirmation_NavigatesWithStatementDraftQueryParam` — prüft die vollständige neue Payload-Form (`PostingsCardViewModelReversalTests.cs:325`).
- [x] Test `ReverseAsync_ConfirmedConfirmation_WithoutReversalId_DoesNotNavigate` — prüft Reload ohne Navigation bei leerer Storno-ID (`PostingsCardViewModelReversalTests.cs:365`).
- [x] Test `GetRibbonRegisters_OpenStatementDraft_Disabled_WhenNoStatementDraftId` — vorhanden (`FinanceManager.Tests/ViewModels/PostingsCardViewModelLinkedTests.cs:344`).
- [x] Test `GetRibbonRegisters_OpenStatementDraft_Enabled_AndRaisesOpenPostingsUrl` — prüft aktivierte Aktion und app-relativen Payload `card/statement-drafts/{draftId}` ohne führenden Slash (`PostingsCardViewModelLinkedTests.cs:367`).
- [x] Test `GetRibbonRegisters_GroupOrder_PlacesLinkedLast_WithOpenStatementDraft` — Gruppenreihenfolge mit neuer Aktion abgesichert (`PostingsCardViewModelReversalTests.cs:605`).
- [x] bUnit-Negativtest `CardPage_MalformedStatementDraftQueryParam_IsIgnored` — malformed Wert erzeugt keinen Fehler, setzt keine Draft-ID und lässt die Linked-Aktion deaktiviert (`FinanceManager.Tests/Components/CardPageBackNavigationTests.cs:254`).
- [x] Ressourcentest `ReversePostingConfirmationResources_Exist_DeAndEn` — vorhanden (`FinanceManager.Tests/ViewModels/PostingReversalConfirmationResourceTests.cs:39`).
- [x] Ressourcentest `ReversePostingConfirmationResources_ContainStatementDraftHint_DeAndEn` — prüft Kontoauszug/statement-draft-Hinweis, Verwerfen/erneutes Kontieren und Abwesenheit des Modelljargons (`PostingReversalConfirmationResourceTests.cs:62`).
- [x] Ressourcentest `ReversePostingRibbonResources_Exist_DeAndEn` — prüft `Ribbon_OpenStatementDraft` in de/en (`PostingReversalConfirmationResourceTests.cs:85`).

### Zentrale E2E-Stabilitätswarte

- [x] Methode `BlazorServerSync.WaitForStableElementAsync` — zentrale parametrisierte Element-Stabilitätswarte mit Selektor, State-Key, Beschreibung, `quietMilliseconds = 400` und `timeoutMilliseconds = 30_000` vorhanden; Timeout-Fehlermeldungen enthalten Beschreibung und Zeitwert (`FinanceManager.Tests.E2E/Helpers/BlazorServerSync.cs:94`).
- [x] `ListPageGateway.WaitForStableInteractiveListAsync` — delegiert an die zentrale Methode mit `.generic-list-table-wrap` und `__e2eStableWrap`; die frühere lokale JS-Duplikatimplementierung ist entfernt (`FinanceManager.Tests.E2E/Helpers/ListPageGateway.cs:236-244`).
- [x] `PostingReversalPlaywrightTests.WaitForPostingCardLoadedAsync` — delegiert die Stabilitätswarte mit `.card-view` und `__e2eStableCard` an die zentrale Methode (`FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs:610-619`); die zentrale Hülle wird im Linknavigationstest zusätzlich für die Kontoauszug-Karte verwendet (`PostingReversalPlaywrightTests.cs:175`).

### E2E-Hilfsmethoden und Szenarien

- [x] Hilfsmethode `OpenReverseConfirmationAsync` — vorhanden und öffnet den Dialog über genau einen `#Reverse`-Klick (`PostingReversalPlaywrightTests.cs`, Helper-Bereich).
- [x] Hilfsmethoden `ConfirmReverseDialogAsync` und `CancelReverseDialogAsync` — vorhanden; beide warten nach dem Klick auf das Verschwinden des Dialogs (`PostingReversalPlaywrightTests.cs`, Helper-Bereich).
- [x] Hilfsmethode `AssertConfirmationDialogGeometryAsync` — BoundingBox-Assertions für Dialog, Titel, Nachricht, Aktionsbereich und beide Buttons vorhanden (`PostingReversalPlaywrightTests.cs`, Helper-Bereich).
- [x] Hilfsmethode `CaptureAsync` — legt Full-Page-Abnahme-Screenshots unter `acceptance-shots/` ab (`PostingReversalPlaywrightTests.cs`, Helper-Bereich).
- [x] Hilfsmethode `SetShowConfirmationsAsync(Guid userId, bool enabled)` — persistiert die Benutzeroption direkt in der SQLite-Testdatenbank (`PostingReversalPlaywrightTests.cs`, Helper-Bereich).
- [x] Erweiterter Happy-Path-E2E-Test `ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates` — enthält Dialogtext-Assertion auf den Kontoauszug-Hinweis, geometrische Assertions, Datenbank-Gegenprobe vor Bestätigung, Bestätigungsklick, Assertion des `statementDraft`-Query-Parameters in der URL, Enabled-Nachweis von `#OpenStatementDraft` und Screenshot `posting-reversal-confirmed-card.png` (`PostingReversalPlaywrightTests.cs:85`).
- [x] E2E-Linknavigationstest `ReverseSecurityPosting_StatementDraftLink_NavigatesToCreatedDraft` — klickt `#OpenStatementDraft`, prüft app-relative Kontoauszug-URL, wartet über die zentrale Stabilitätshülle und gleicht den angezeigten Entwurf per `OriginalFileName` `REVERSAL_…` gegen die SQLite-Datenbank ab; Screenshot `posting-reversal-statement-draft.png` (`PostingReversalPlaywrightTests.cs:146`).
- [x] Direktaufruf-E2E-Test `ReverseSecurityPosting_DirectAccessWithoutQueryParam_LinkStaysDisabled` — ohne Query-Parameter bleibt `#OpenStatementDraft` deaktiviert und es tritt kein Fehler auf (`PostingReversalPlaywrightTests.cs:195`).
- [x] Bestehender Serverfehler-E2E-Test `ReverseUngroupedSavingsPlanActualReport_ShowsValidationErrorWithoutPartialReversal` — nutzt den Bestätigungsklick und prüft weiterhin serverseitige Fehlermeldung ohne Teilstornierung (`PostingReversalPlaywrightTests.cs:247`).
- [x] Abbruch-E2E-Test `ReverseSecurityPosting_ConfirmationCancel_KeepsGroupUnchanged` — weiterhin vorhanden und zustandsneutral (`PostingReversalPlaywrightTests.cs:301`).
- [x] Deaktiviert-E2E-Test `ReverseSecurityPosting_ConfirmationsDisabled_ExecutesWithoutDialog` — weiterhin vorhanden; zusätzlich ist der Link nach sofortiger Stornierung aktiviert (`PostingReversalPlaywrightTests.cs:324`).
- [x] Abnahme-Screenshots — `posting-reversal-confirmation-dialog.png`, `posting-reversal-cancelled-card.png`, `posting-reversal-confirmed-card.png` und `posting-reversal-statement-draft.png` existieren im erwarteten Ausgabeverzeichnis `FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/`; die drei neuen Pflicht-Screenshots wurden am 2026-12-19 erzeugt und in `test-results.md` sichtgeprüft dokumentiert.

### Verifikation und Scope-Beschränkungen

- [x] Gezielte Verifikation des Korrekturumfangs — in `test-results.md` dokumentiert: `PostingReversalPlaywrightTests` 6/6, `ListTableLayoutPlaywrightTests` 5/5 sowie die gezielten Ribbon-/Linked-/Dialog-/Ressourcen-Tests grün (`Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/test-results.md:511-551`).
- [x] Vollverifikation — in `test-results.md` dokumentiert: reguläre Tests 3512/3512, Integrationstests 249/249, E2E-Gesamtsuite 314/314 ohne Fehlschlag (`test-results.md:521-523`). Zeitlich passende Build-, Log- und Screenshot-Artefakte vom 2026-12-19 sind vorhanden.
- [x] Keine Datenbankmigrationen, neuen persistierten Modelle, Backup-Änderungen, Konfigurationsänderungen oder Paketänderungen — im uncommitted Diff sind ausschließlich die geplanten UI-/Ressourcen-/Test-/Dokumentationsänderungen enthalten; damit bleiben Backup/Restore, Schema und externe Schnittstellen unberührt.
- [x] Keine root-absoluten internen Navigations-Payloads im neuen Linkpfad — Unit-Test pinnt `card/statement-drafts/{draftId}` ohne führenden Slash; `CardPage` navigiert die Storno-Route ebenfalls app-relativ (`card/postings/...`).

## Hinweise

- Der Plan erlaubte für den früheren Test `ReverseAsync_ShouldRaiseNavigateToPostingAction_OnSuccess` ausdrücklich entweder Ausrichtung oder Ersatz durch den neuen dedizierten Test. Umgesetzt ist die zulässige Ersatzvariante durch `ReverseAsync_ConfirmedConfirmation_NavigatesWithStatementDraftQueryParam`; daher ist das Fehlen des alten Testnamens keine Planlücke.
- Die vollständigen Suite-Zählerstände sind in `test-results.md` dokumentiert. Für die Vollsuites liegen keine zusätzlichen TRX-Dateien vor, weil die dokumentierten CI-artigen Kommandos keine TRX-Erzeugung enthalten; die Angaben werden durch zeitlich passende Assemblies, Integrationslogs, E2E-Session-/Screenshot-Artefakte und die erzeugten Abnahme-Screenshots gestützt.
- Im Review wurden zusätzlich unabhängige Stichproben erneut ausgeführt: `PostingReversalPlaywrightTests` 6/6 grün, `ListTableLayoutPlaywrightTests` 5/5 grün und die gezielten Unit-/bUnit-Tests 47/47 grün. Dadurch beruht die positive Bewertung nicht nur auf den Behauptungen in `test-results.md`.
- Die Aufgabenliste wurde in diesem Review vollständig neu geschrieben; die zuvor fehlerhaft verschobenen Zellen der Zeilen 30-52 sind korrigiert. Die Tasks-Datei enthält jetzt für alle 52 Aufgaben die Spalten `#`, `Bereich`, `Aufgabe`, `Status` und `Testnachweis` sowie den jeweils verifizierten Nachweis.
- Alle geprüften Produktiv- und Teständerungen liegen weiterhin uncommittet im Working Tree; dieses Review bewertet den tatsächlichen Dateiinhalt, nicht den Commit-Stand. Es wurden im Review keine Produktiv- oder Testdateien verändert, sondern nur die Tasks-Datei aktualisiert und dieses Review geschrieben.
