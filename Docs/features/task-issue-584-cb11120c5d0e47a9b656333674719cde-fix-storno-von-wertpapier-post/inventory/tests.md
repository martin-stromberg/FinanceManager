# Tests

## Aktualisierung 2026-12-18: Zwischenstand mit uncommitteter Implementierung

Für die Aktualisierung dieser Bestandsaufnahme wurde die vollständige Baseline **nicht erneut ausgeführt** (freigegebene Vereinfachung; die Inventur ändert keinen Code). Der dokumentierte Ausgangslauf unten bleibt der verbindliche Preexisting-Nachweis. Den Zwischenstand der uncommitteten Implementierung belegen separate Läufe aus dem Lifecycle-Testschritt und dem Code-Review (Nachweise in `../test-results.md` und `../review-code.md`, nicht in `test-results/` dieser Inventur abgelegt):

| Lauf | Zeitpunkt/Stand | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|-----------------|-------------|----------------|--------------|----------|
| `dotnet test FinanceManager.Tests` Filter `PostingsCardViewModelReversalTests`/`PostingReversalConfirmationResourceTests`/`ConfirmDialogTests` | uncommitted, im Code-Review | 17 | 0 | 0 | `../review-code.md` |
| `dotnet test FinanceManager.Tests.E2E` Filter `PostingReversalPlaywrightTests` | uncommitted, im Code-Review | 4 | 0 | 0 | `../review-code.md` |
| `FinanceManager.Tests` Gesamt (mit Coverage) | uncommitted, Lifecycle-Testschritt 2026-12-17, vierter Lauf | 3505 | 0 | 0 | `../test-results.md` |
| `FinanceManager.Tests.Integration` Gesamt (mit Coverage) | uncommitted, Lifecycle-Testschritt 2026-12-17 | 249 | 0 | 0 | `../test-results.md` |
| `FinanceManager.Tests.E2E` Gesamtsuite | uncommitted, Lifecycle-Testschritt 2026-12-17, 33 min 46 s | 312 | 0 | 0 | `../test-results.md` |
| Node-Skripttests (`npm run test:release-version`) | uncommitted, Lifecycle-Testschritt 2026-12-17 | 78 | 0 | 0 | `../test-results.md` |
| Acceptance-Harness (reale Abnahme, 6 Szenarien, realer Server/Browser/SQLite, außerhalb des Repos) | 2026-12-17 | 6/6 Szenarien | 0 | – | `../test-results.md` inkl. Sichtprüfung von 7 Screenshots |

Getesteter Stand dieser Läufe: Planungscommit `60e093e2` plus uncommittete Implementierung. Diese Läufe decken den Stand **vor** der Korrekturanforderung ab; der Kontoauszug-Hinweis im Dialogtext und der Kontoauszug-Link sind darin noch nicht enthalten. Sie ersetzen nicht die Ausgangsbaseline, sondern ergänzen sie; Umgebungsabweichung: gleiche lokale Maschine wie die Ausgangsbaseline.

## Test-Ausgangszustand vor der Umsetzung (Erstinventur, unverändert)

- Zeitpunkt der Umgebungsaufnahme: 2026-12-16T19:01:43+01:00.
- Branch: `task/issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post`.
- Commit-ID: `4889d33c06d9d3c2005e645ef8ca971c8fa8a41d` (`fix: Storno kontoloser Buchungsposten absichern`, Commit-Zeit 2026-12-16T08:11:16+01:00).
- Uncommittete Änderungen im getesteten Stand: keine geänderten getrackten Dateien. Der Feature-Ordner `Docs/features/task-issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post/` war bereits uncommitted und enthielt `requirement.md` sowie `todo.md`; während der Bestandsaufnahme kamen ausschließlich Inventory-Dokumente und Testnachweise im selben Ordner hinzu. Produktivcode, Tests und Testkonfiguration wurden nicht verändert.
- Testumgebung: Windows (`OS Version 10.0.26300`), .NET SDK 11.101, MSBuild 18.12.4-1.26569.104, Node.js v24.15.0, npm 11.10.0. `global.json` fordert .NET 11.100 mit Roll-forward und aktiviert Microsoft.Testing.Platform. Die Testprojekte verwenden xunit.v3 4.0.4; das E2E-Projekt verwendet Microsoft.Playwright 1.66.0. Lokale Abweichung zur CI: der Workflow installiert Node.js 26, lokal war Node.js 24 vorhanden; die ausgeführten `dotnet test`-Läufe selbst benötigten kein `npm`. Nachweis: [environment.txt](test-results/environment.txt).
- Ermittelte Testsuiten und Quellen der Testbefehle: `FinanceManager.Tests`, `FinanceManager.Tests.Integration`, `FinanceManager.Tests.E2E` gemäß `.github/workflows/pr-staging-ci.yml` Zeilen 151–189. Die CI baut die drei Testprojekte zuerst und führt anschließend reguläre Tests, Integrationstests und best-effort E2E-Tests aus. Dieselben Projekt-Testbefehle wurden lokal verwendet. Die drei Testprozesse wurden nach dem erfolgreichen Build parallel gestartet; die Befehle selbst entsprechen den CI-Kommandos.
- Restore/Build: `dotnet restore FinanceManager.sln` sowie `dotnet build` der drei Testprojekte mit `--no-restore -c Debug` waren erfolgreich (0 Fehler). Es traten bekannte Analyzer-/Paketwarnungen auf, u. a. NU1510 und xUnit2012/xUnit2013/xUnit2031. Nachweise: [restore.log](test-results/restore.log), [build-regular.log](test-results/build-regular.log), [build-integration.log](test-results/build-integration.log), [build-e2e.log](test-results/build-e2e.log).

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| Reguläre Tests | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build -c Debug --results-directory FinanceManager.Tests/TestResults -- --filter-not-trait "Category=OsInterface" --report-xunit-trx --report-xunit-trx-filename test-results-regular-tests.trx --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml` | Repository-Stamm | 0 | 3498 | 0 | 0 | [Log](test-results/test-regular.log), [TRX](test-results/test-results-regular-tests.trx), [Coverage (gzip)](test-results/coverage-regular.cobertura.xml.gz) |
| Integrationstests | `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-build -c Debug --results-directory FinanceManager.Tests.Integration/TestResults -- --report-xunit-trx --report-xunit-trx-filename test-results-regular-integration.trx --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml` | Repository-Stamm | 0 | 249 | 0 | 0 | [Log](test-results/test-integration.log), [TRX](test-results/test-results-regular-integration.trx), [Coverage (gzip)](test-results/coverage-integration.cobertura.xml.gz) |
| E2E-Tests | `PLAYWRIGHT_TRACE=1 PLAYWRIGHT_ARTIFACTS=1 dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-build -c Debug --results-directory FinanceManager.Tests.E2E/TestResults -- --report-xunit-trx --report-xunit-trx-filename test-results-e2e-tests.trx` | Repository-Stamm | 0 | 310 | 0 | 0 | [Log](test-results/test-e2e.log), [TRX](test-results/test-results-e2e-tests.trx), [Artefakt-Manifest](test-results/e2e-artifacts-current-run.txt) |

Die TRX-Zeitstempel liegen in UTC; die lokale Inventurzeit ist UTC+1:

| Lauf | Start lokal | Ende lokal | Dauer laut Testprotokoll |
|------|-------------|------------|---------------------------|
| Reguläre Tests | 2026-12-16T19:01:33+01:00 | 2026-12-16T19:02:25+01:00 | 1m 00s 807ms |
| Integrationstests | 2026-12-16T19:01:34+01:00 | 2026-12-16T19:08:54+01:00 | 7m 27s 887ms |
| E2E-Tests | 2026-12-16T19:01:34+01:00 | 2026-12-16T19:37:17+01:00 | 35m 46s 931ms |

### Nachgewiesene bestehende Testfehler

In allen drei abgeschlossenen Testläufen wurden keine Testfehler nachgewiesen.

### Testlücken und Ausführungsprobleme

- Der reguläre Testlauf filtert `Category=OsInterface` aus. Ein Scan beider Nicht-E2E-Testprojekte fand keinen Test mit dieser Kategorie; die Anzahl ausgefilterter Tests ist damit 0.
- Der E2E-Lauf ist in der CI ausdrücklich best-effort (`continue-on-error: true`); lokal wurde er dennoch vollständig ausgeführt und ist bestanden.
- Playwright wurde mit `PLAYWRIGHT_TRACE=1` und `PLAYWRIGHT_ARTIFACTS=1` ausgeführt. Der Browserchannel ist nicht gesetzt; `PlaywrightTestOptions` verwendet dann standardmäßig `msedge` headless.
- Die Playwright-Session-Artefakte liegen wegen ihres Volumens im gitignored Quellverzeichnis `TestResults/E2E/artifacts`; der Lauf erzeugte 1218 Dateien mit zusammen etwa 388,5 MB. Die Inventory enthält ein vollständiges Manifest der Dateien dieses Laufs statt einer Kopie aller Traces/Screenshots.
- Die beiden Coverage-Cobertura-Dateien wurden wegen ihrer Größe als gzip-komprimierte Kopien abgelegt (42 MB bzw. 54 MB unkomprimiert; etwa 1,8 MB bzw. 2,3 MB komprimiert). Inhaltlich handelt es sich um die unveränderten Testlauf-Artefakte.
- Keine Build-, Setup- oder Infrastrukturfehler bei Restore/Build sowie allen drei Testläufen. Nach dem TRX wurden keine Tests ausgelassen oder übersprungen; der reguläre Trait-Filter hatte wegen fehlender `OsInterface`-Markierung keine ausfilternde Wirkung.

## Testklassen

### `PostingsCardViewModelReversalTests`
Datei: `FinanceManager.Tests/ViewModels/PostingsCardViewModelReversalTests.cs`

- `GetRibbonRegisters_ReverseAction_ShouldBeEnabled_ForNormalPosting` — `Reverse` ist für eine nicht stornierte Originalbuchung aktiviert.
- `GetRibbonRegisters_ReverseAction_ShouldBeDisabled_WhenPostingIsReversed` — `Reverse` ist für bereits stornierte Buchungen deaktiviert.
- `GetRibbonRegisters_ReverseAction_ShouldBeDisabled_WhenPostingIsReversal` — `Reverse` ist für Storno-Buchungen deaktiviert.
- `ReverseAsync_ShouldRaiseNavigateToPostingAction_OnSuccess` — erfolgreicher API-Aufruf löst `NavigateToPosting` mit der ersten `CreatedReversalIds`-ID aus.
- `ReverseAsync_ShouldSetLastError_WhenApiFails` — `null`-Ergebnis des API-Clients setzt `LastError` und löst keine Navigation aus.
- `GetRibbonRegisters_GroupOrder_PlacesLinkedLast` — Gruppenreihenfolge Navigation → Actions → Linked.

Wichtiger bestehender Testaufbau (Erstinventur): `CreateVm` registrierte keinen `IConfirmationService`; das ViewModel verwendete den No-op-Fallback.

Stand nach Implementierung (uncommitted): Die Testklasse wurde erweitert — `CreateVm` akzeptiert optional einen `IConfirmationService`-Mock; `CreateVmWithRealConfirmationService` baut den echten `ConfirmationService` gegen den ApiClient-Mock. Neue/umgebaute Tests:

- `ReverseAsync_CancelledConfirmation_DoesNotCallReverseApi` — Abbruch führt zu keinem API-Aufruf.
- `ReverseAsync_ConfirmedConfirmation_CallsReverseApiAndNavigates` — Bestätigung führt zu API-Aufruf und Navigation.
- `ReverseAsync_ConfirmationsDisabled_ExecutesImmediatelyWithoutPendingRequest` — deaktivierte Option führt sofort aus.
- `ReverseAsync_WhenPostingIsNotLoaded_DoesNotRequestConfirmation` — ohne geladene Buchung keine Bestätigung.
- `ReverseAsync_ShouldSetLastError_WhenApiFails` — `null`-Ergebnis setzt `LastError` (mit bestätigtem Dialog-Mock).
- `ReverseAsync_OverlappingRibbonCallbacks_WithConfirmation_CreatesSingleConfirmationAndBothComplete` (`PostingsCardViewModelReversalTests.cs`:365) — Reentrancy im Bestätigungspfad.
- `ReverseAsync_OverlappingRibbonCallbacks_WhenConfirmationsDisabled_CallsReverseApiOnceAndBothComplete` (`PostingsCardViewModelReversalTests.cs`:434) — Reentrancy mit deaktivierten Dialogen.

Hinweis zur Korrekturanforderung: Ein Test für die Auflösung/Anzeige eines Kontoauszug-Links existiert noch nicht; die Storno-Tests werten `ReversalResultDto.StatementDraftId` nicht aus.

### `PostingsCardViewModelLinkedTests`
Datei: `FinanceManager.Tests/ViewModels/PostingsCardViewModelLinkedTests.cs`

- Testet Linked-Ribbon-Aktionen (`OpenAccount`, `OpenContact`, `OpenSavingsPlan`, `OpenSecurity`, `OpenAttachments`), deren Enabled/Disabled-Zustand und URL-/Overlay-Payloads.

### `PostingReversalDomainTests`
Datei: `FinanceManager.Tests/Domain/PostingReversalDomainTests.cs`

- Prüft die Domänenmethoden `SetReversedBy`/`SetReversalFor`, abgeleitete Flags und Schutz vor Doppelmarkierung.

### `PostingBackupDtoReversalTests`
Datei: `FinanceManager.Tests/Domain/PostingBackupDtoReversalTests.cs`

- `ToBackupDto_AndAssignBackupDto_ShouldPreserveReversalFields` — sichert Backup/Restore der vorhandenen Storno-Felder.

### `BackupRestoreCoverageTests`, `PostingReferenceBackupRestoreTests`, `SavingsPlanLinkBackupRestoreTests`, `SetupImportServiceTests`
Dateien unter `FinanceManager.Tests/Infrastructure/`

- Enthalten vorhandene Abdeckung dafür, dass Storno-Referenzen und benachbarte Posting-Referenzen in Backup-/Restore-Pfaden erhalten bleiben. Für diese Anforderung sind sie Bestandsschutz, weil keine neuen persistierten Felder entstehen.

### `PostingReversalServiceTests`
Datei: `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs`

- Umfassende fachliche Storno-Tests: Erzeugung von Gegenbuchungen, Gruppenstorno, Doppelstorno/Teilstorno-Verbot, Besitzprüfung, Validierung, negierte Beträge, Storno-Verknüpfungen, StatementDraft-Erzeugung, Kontakt-/Sparplan-/Wertpapier-Zuordnungen, Portfolio-Cache-Invalidierung und Gruppen-/Konto-Verhalten.

### `PostingReversalServiceTests_Concurrency`
Datei: `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests_Concurrency.cs`

- `ReversePostingAsync_ConcurrentReversalsOfSamePosting_AllowsOnlyOneReversalGroup` — nur eine parallele Stornierung gewinnt.

### `PostingReversalServiceTests_ErrorClassification`
Datei: `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests_ErrorClassification.cs`

- Prüft maschinenlesbare Fehlerarten für nicht gefundene, bereits stornierte und fremde Buchungen sowie die spezialisierte `PostingAlreadyReversedException`.

### `PostingReversalServiceTests_OwnerConsistency`
Datei: `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests_OwnerConsistency.cs`

- Prüft fail-closed-Verhalten bei inkonsistenten Besitzern, nicht auflösbaren Referenzen und gelöschten referenzierten Entitäten.

### `PostingReversalServiceTests_OwnerlessPostings`
Datei: `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests_OwnerlessPostings.cs`

- Prüft produktionsnahe Buchungen ohne `AccountId` in Bankgruppen, nicht gruppierte SavingsPlan-Istmeldungen ohne Bankbuchung, Draft-Quelle aus der Bankbuchung und Portfolio-Cache-Invalidierung für direkte Security-Stornos.

### `PostingReversalServiceTests_RollbackReset`
Datei: `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests_RollbackReset.cs`

- Prüft, dass nach Abbruch/Rollback keine Teil-Stornos persistiert werden und der ChangeTracker-Zustand zurückgesetzt wird.

### `PostingsControllerReversalTests`
Datei: `FinanceManager.Tests/Web/PostingsControllerReversalTests.cs`

- Prüft HTTP-Mapping 409/400/404 sowie Normalisierung existenzklassifizierter Validierungsfehler.

### `ApiClientPostingsReversalTests`
Datei: `FinanceManager.Tests.Integration/ApiClient/ApiClientPostingsReversalTests.cs`

- Prüft den realen API-Pfad für erfolgreiche Stornos, Doppelstorno (409), fremde/fehlende Buchungen (404), fehlende Authentifizierung (401), Validierung und kontolose Security-Buchungen in Bankgruppen.

### MCP-Stornotests
Dateien: `FinanceManager.Tests/Mcp/FmPostingReverse*Tests*.cs`, `FmPostingReversalCheckHandlerTests*.cs`, `McpFinalToolsAndDelegatesTests.cs`, `McpApprovalDispatcherTests.cs` sowie `FinanceManager.Tests.Integration/McpPostingReverseEndToEndTests.cs`

- Prüfen den approval-pflichtigen MCP-Einstieg, Zugriffsklassifikation, Record-Scopes, Rollback-Konsistenz und End-to-end-Ausführung. Sie sind für die UI-Bestätigung nicht der zu ändernde Pfad, weil MCP laut Anforderung ausgenommen ist; sie dokumentieren aber den vorhandenen separaten Freigabemechanismus.

### Listen- und Detailanzeige der Storno-Merkmale
Dateien: `FinanceManager.Tests/ViewModels/PostingsListReversalColumnTests.cs`, `PostingsListMarksColumnTests.cs`, `PostingDetailViewModelTests.cs` sowie die postingspezifischen ListViewModel-Tests für Account/Contact/SavingsPlan/Security

- Prüfen Anzeige und Auflösung von Storno-/Markierungsinformationen in Listen bzw. Detailansichten. Sie betreffen nicht die Ribbon-Ausführung, sind aber nahe am sichtbaren Storno-Verhalten.

### `PostingReversalPlaywrightTests`
Datei: `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs`

- `ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates` — öffnet eine kontolose Security-Buchung, klickt `#Reverse` genau einmal und erwartet direkt die Navigation zur Storno-Buchung sowie vollständige persistierte Gegenbuchungen.
- `ReverseUngroupedSavingsPlanActualReport_ShowsValidationErrorWithoutPartialReversal` — erwartet nach demselben direkten Klick eine sichtbare Validierungsfehlermeldung ohne Partial Reversal.

Diese E2E-Tests enthalten derzeit keinen Schritt für einen Bestätigungsdialog; sie modellieren den aktuellen Direktausführungs-Pfad.

### `ConfirmationServiceTests`
Datei: `FinanceManager.Tests/Services/ConfirmationServiceTests.cs`

- `ConfirmAsync_ReturnsTrue_WhenShowConfirmationsIsFalse` — deaktivierte Dialoge liefern sofort `true`.
- `ConfirmAsync_RaisesOnShow_AndReturnsTrue_WhenUserConfirms` — aktivierte Dialoge warten auf Bestätigung.
- `ConfirmAsync_RaisesOnShow_AndReturnsFalse_WhenUserCancels` — Abbruch liefert `false`.
- `ConfirmAsync_DefaultsToEnabled_WhenApiThrows` — API-Fehler fallen auf aktivierte Dialoge zurück.
- `ConfirmAsync_UsesCachedValue_OnSecondCall` — Profil wird gecacht.
- `InvalidateCacheAsync_RefetchesProfile_OnNextConfirm` — Cache-Invalidierung erzwingt erneutes Lesen.
- `ConfirmAsync_SetsCurrentRequest_BeforeReturning` — `CurrentRequest` ist während des Dialogs verfügbar.
- `SeverityValues_AreDefined` — alle Severity-Werte sind definiert.

### `ConfirmDialogTests`
Datei: `FinanceManager.Tests/Components/ConfirmDialogTests.cs`

- `ConfirmDialog_ShouldRenderTitleAndMessage` — Titel/Nachricht aus den Resource-Keys werden gerendert.
- `ConfirmDialog_ShouldCallSetResultTrue_OnConfirm` — Bestätigen ruft `SetResult(true)`.
- `ConfirmDialog_ShouldCallCancel_OnCancel` — Abbrechen ruft `Cancel()`.
- `ConfirmDialog_RendersDedicatedLayerClass` — die Schicht trägt `confirm-dialog-layer` zur Overlay-Anhebung.

### `ConfirmationDialogHostTests`
Datei: `FinanceManager.Tests/Components/ConfirmationDialogHostTests.cs`

- `ConfirmAsync_RendersAndDismisseDialog` — Host rendert bei `ConfirmAsync` den Dialog und entfernt ihn nach `SetResult`.

### `ConfirmationDialogE2ETests`
Datei: `FinanceManager.Tests.E2E/Tests/Confirmation/ConfirmationDialogE2ETests.cs`

- `AccountDelete_RibbonAction_ShowsConfirmationAndDeletesOnConfirm` — Konto-Löschung über Ribbon: Abbruch behält Karte/Konto, Bestätigen löscht und navigiert zur Liste.
- `AttachmentDelete_OverlayOpen_ShowsConfirmationAboveOverlayAndDeletes` — Bestätigungsdialog ist über einem offenen Attachment-Overlay klickbar; Bestätigen löscht.
- `AttachmentDelete_OverlayOpen_CancelKeepsAttachmentAndOverlay` — Abbrechen erhält Anhang und Overlay.
- `AttachmentDelete_OverlayOpen_BackdropClickCancelsOnlyConfirmation` — Backdrop-Klick schließt nur den Bestätigungsdialog.

E2E-relevante Selektoren/Geometrie: `.confirm-dialog`, `#confirm-title`, `.confirm-dialog-actions button.secondary` für Abbrechen, `.confirm-dialog-actions button:not(.secondary)` für Bestätigen und `.split-center.confirm-dialog-layer` für den Backdrop.

### `AccountDetailViewModelTests`
Datei: `FinanceManager.Tests/ViewModels/AccountDetailViewModelTests.cs`

- `Save_TypeChangeToCreditCard_ShowsConfirmation` — Präzedenzfall: bestätigter regelgebundener Kontotypwechsel verifiziert Resource-Keys, Severity und API-Aufruf mit Confirm-Flag.
- `Save_TypeChangeToCreditCard_Cancelled_SkipsUpdate` — Abbruch verhindert den API-Aufruf und lässt Pending Changes bestehen.
- `Save_TypeChangeToSavings_NoConfirmation` — nicht regelgebundener Wechsel fragt nicht.

### `SavingsPlanCardLinkTests`
Datei: `FinanceManager.Tests/ViewModels/SavingsPlanCardLinkTests.cs`

- `RemoveAccountLinkAsync_ConfirmedViaService_CallsApi` — bestätigte Aktion ruft die API auf und verifiziert die Confirmation-Resource-Keys.
- `RemoveAccountLinkAsync_Cancelled_DoesNotCallApi` — Abbruch ruft die API nicht auf und lässt den Zustand unverändert.

## Hilfsmethoden

### `PostingsCardViewModelReversalTests`
- `CreateVm` (Zeile 37) — erzeugt ServiceProvider, API-Mock und `PostingsCardViewModel`; ohne `IConfirmationService`-Registrierung.
- `BuildPostingDto` (Zeile 48) — erzeugt einstellbare `PostingServiceDto`-Instanzen inklusive Storno-Flags.
- `FindReverseAction` (Zeile 86) — findet die Ribbon-Aktion `Reverse` über `GetRibbonRegisters`.

### `PostingReversalServiceTests`
- `CreateContext` (Zeile 27) — erzeugt den InMemory-DbContext der Service-Tests.
- `CreateService` (Zeile 36) — erzeugt `PostingReversalService` mit optionalen Nachbar-Services.
- `CreateAccount` (Zeile 45) und `CreatePosting` (Zeile 50) — erzeugen kontobezogene Testbuchungen mit kontrollierten IDs, Beträgen und Gruppen.

### `AccountDetailViewModelTests`
- `CreateVm` (Zeile 46) — akzeptiert optional einen `Mock<IConfirmationService>` und registriert ihn im ServiceProvider.
- `InvokeSaveAsync` (Zeile 66) — ruft den privaten Save-Pfad des Kontokarten-ViewModels testbar auf.

### `SavingsPlanCardLinkTests`
- `CreateVm` (Zeile 43) — akzeptiert optional einen `Mock<IConfirmationService>`.
- `NewAccount` (Zeile 63) und `SetupLoad` (Zeile 67) — erzeugen Kontodaten und konfigurieren die API-Antworten für verknüpfte/verknüpfbare Konten.

### `ConfirmationServiceTests`
- `CreateSut` (Zeile 187) — erzeugt den echten `ConfirmationService` mit gemocktem `IApiClient` und Logger.
- Die Tests steuern die Benutzeroption direkt über `UserSettings_GetProfileAsync` und beenden anstehende Dialoge in `OnShow`-Handlern synchron per `SetResult`/`Cancel`.

### `ConfirmDialogTests`
- `RegisterServices` (Zeile 87) — registriert den `IConfirmationService`-Mock und den testweiten Localizer.
- `PassthroughLocalizer<T>` (Zeile 98) — gibt Resource-Keys unverändert zurück, damit bUnit-Markup ohne reale resx-Übersetzungen geprüft werden kann.

### `ConfirmationDialogHostTests`
- `PassthroughLocalizer<T>` (Zeile 61) — wie in `ConfirmDialogTests`; der Test nutzt dagegen den echten scoped `ConfirmationService` mit gemocktem Profil-API-Zugriff.

### `PostingReversalPlaywrightTests`
- `SeedSecurityReversalGroupAsync` (Zeile 49) — seedet eine produktionsnahe Security-Buchungsgruppe direkt in SQLite.
- `ClickReverseOnceAsync` (Zeile 192) — wartet auf Blazor-Interaktivität und klickt `#Reverse` genau einmal.
- `WaitForBlazorInteractivityAsync` (Zeile 204) — erkennt das Verschwinden prerenderter Blazor-Kommentarmarker.
- `LoginNewUserAsync` (Zeile 236) — legt einen Testbenutzer an und meldet ihn über `AuthGateway` an.

### `ConfirmationDialogE2ETests`
- `OpenConfirmDialogForAttachmentDeleteAsync` (Zeile 140) — seedet Kontakt/Anhänge, öffnet Overlay und löst den Lösch-Dialog aus.
- `OpenAttachmentsOverlayAsync` (Zeile 164) — öffnet das Attachment-Overlay einer Kontaktkarte.
- `LoginNewUserAsync` (Zeile 178) — Testbenutzer-Anlage und Browser-Login.

### Gemeinsame E2E-Infrastruktur
- `PlaywrightWebAppFixture` — startet einmal pro Collection die echte Webanwendung mit temporärer SQLite-Datenbank und Playwright-Browser.
- `PlaywrightTestOptions` — steuert Browserchannel (`msedge` als Default), Headless-Modus, Timeouts, Traces und Artefakte über Umgebungsvariablen.
- `AuthGateway` und `TestUserSeeder` — Browser-Login bzw. direkte Testbenutzer-Erzeugung in der SQLite-Datenbank.

## Ergänzte Testklassen (Aktualisierung 2026-12-18)

### `PostingReversalConfirmationResourceTests`
Datei: `FinanceManager.Tests/ViewModels/PostingReversalConfirmationResourceTests.cs` (neu, uncommitted)

- `ReversePostingConfirmationResources_Exist_DeAndEn` — assertiert Vorhandensein der resx-Keys `Confirmation_ReversePosting_Title`/`_Message` in den deutschen und englischen Ressourcen. Der Test prüft die Key-Existenz, nicht den Textinhalt — der noch fehlende Kontoauszug-Hinweis wird durch diesen Test nicht erfasst.

### `ConfirmDialogTests` (erweitert, uncommitted)
Datei: `FinanceManager.Tests/Components/ConfirmDialogTests.cs`

- `ConfirmDialog_RendersReversePostingRequest_WithWarningSeverity` — bUnit-Darstellung der Storno-Anfrage mit `Warning`-Severity.

### `PostingReversalPlaywrightTests` (E2E, erweitert, uncommitted)
Datei: `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs`

- `ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates` — Bestätigen-Happy-Path inkl. Dialoggeometrie (BoundingBox), viewportweiter Modalität und DB-Gegenprobe.
- `ReverseUngroupedSavingsPlanActualReport_ShowsValidationErrorWithoutPartialReversal` — serverseitige Ablehnung nach Bestätigung ohne Teilstornierung.
- `ReverseSecurityPosting_ConfirmationCancel_KeepsGroupUnchanged` — Abbrechen-Pfad zustandsneutral.
- `ReverseSecurityPosting_ConfirmationsDisabled_ExecutesWithoutDialog` — deaktivierte Option ohne Dialog.

Hilfsmethode `WaitForPostingCardLoadedAsync` (`PostingReversalPlaywrightTests.cs`:477–503): lokale JS-Stabilitätswarte mit 400-ms-Quiet-Intervall und `window.__e2eStableCard`-Zustand. **Offener Review-Befund:** nahezu identisch dupliziert zu `ListPageGateway.WaitForStableInteractiveListAsync` (`ListPageGateway.cs`:236–251, `__e2eStableWrap`); die freigegebene Nacharbeitsiteration soll diese Logik zentral in `BlazorServerSync` auslagern — im Ist-Stand existiert dort keine solche Hilfe.

## Testlücken bezogen auf die Korrekturanforderung (Stand 2026-12-18)

- Kein Unit-/Komponenten-/E2E-Test prüft den Kontoauszug-Hinweis im Dialogtext.
- Kein Test prüft einen Kontoauszug-Link auf der Stornobuchungs-Detailkarte (weder Vorhandensein noch Entfallen noch anwendungsrelative Auflösung/PathBase-Verhalten).
- Kein Test wertet `ReversalResultDto.StatementDraftId` im ViewModel aus.
