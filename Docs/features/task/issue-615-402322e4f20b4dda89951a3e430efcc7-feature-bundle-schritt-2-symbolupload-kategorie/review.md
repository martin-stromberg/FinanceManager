# Umsetzungsreview – Schritt 2: Symbolbild-Upload Wertpapierkategorie (Issue #625)

Geprüfter Stand: uncommitted Änderungen im Arbeitsbaum des Branch
`task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-2-symbolupload-kategorie`
(`git status`/`git diff`, keine Commits). Geprüft gegen `plan.md` inkl. Korrekturauflage aus `plan-check.md` (Z. 28) und `requirement.md`.

## Urteil

**Vollständig umgesetzt.** Alle Planpunkte sind im Arbeitsbaum umgesetzt, inklusive der Korrekturauflage (SetSymbol-Block außerhalb des Persist-`try/catch`). Drei bewusste, in der Implementierung dokumentierte Abweichungen/Anpassungen sind unten aufgeführt — keine Lücken. Die Tests wurden im Rahmen dieses Reviews nicht ausgeführt (nur statische Prüfung).

## Planpunkte und Fundstellen

| Planpunkt | Status | Fundstelle |
|---|---|---|
| `ValidateSymbolAsync` überschreiben: Upload bei Auswahl, kein Eager-Assign, Pending-Markierung via `ValidateFieldValue` (Fallback: direkter `_pendingFieldValues`-Eintrag), Fehlerpfad `SetError` + `null` | Umgesetzt | `FinanceManager.Web/ViewModels/Securities/Categories/SecurityCategoryCardViewModel.cs` Z. 321–352 (Override), Z. 333–343 (Pending-Set) |
| `AssignNewSymbolAsync` bereinigen: `catch { // ignore }` und internes `LoadAsync` entfernen, Fehler propagieren, delegierende Pflicht-Implementierung | Umgesetzt | `SecurityCategoryCardViewModel.cs` Z. 300–310 (Doc-Kommentar Z. 294–299 begründet die neue Rolle) |
| `SaveAsync`: Pending-Symbol-Wert vor dem Persist-`try` lesen | Umgesetzt | `SecurityCategoryCardViewModel.cs` Z. 123–129 |
| `SaveAsync`: `SetSymbol`-Block **nach** dem Persist-`try/catch` in eigenem `try/catch` (Korrekturauflage plan-check Z. 28 — kein Baseline-Rollback bei Nicht-404-Exception) | Umgesetzt | `SecurityCategoryCardViewModel.cs` Z. 164–186 (Block steht hinter dem Persist-`catch` Z. 156–162 und vor dem Reload-`try` Z. 190); Kommentar Z. 164–166 dokumentiert den Grund |
| Fehlerpfad `SetSymbol`: `SetError` + `return false`, Pending bleibt erhalten (Retry, Save bleibt aktiv), kein Rollback des persistierten Namens | Umgesetzt | `SecurityCategoryCardViewModel.cs` Z. 172–178 (`false`-Rückgabe) und Z. 181–185 (Exception); `ClearPendingChanges` läuft erst Z. 199 nach erfolgreichem Pfad |
| Nachfolgender Ablauf unverändert (`LoadAsync` im eigenen `try`, `"Saved"`-Dispatch, `ClearPendingChanges`) | Umgesetzt | `SecurityCategoryCardViewModel.cs` Z. 188–200 |
| Nicht-Änderungen eingehalten: `BaseCardViewModel`, `GenericCardPage.razor`, Server-API, resx unverändert | Umgesetzt | `git status` zeigt nur die geplanten 5 Dateien; kein Razor-/resx-/Server-Diff |
| Unit-Tests: 6 Pflicht-Facts + optionaler Test 7 | Umgesetzt (7/7) | `FinanceManager.Tests/ViewModels/SecurityCategoryDetailViewModelTests.cs` Z. 371–566: `SymbolSelection_MarksPending_AndEnablesSave`, `SymbolSelection_UploadFailure_SetsError`, `Save_Edit_AssignsPendingSymbol`, `Save_New_AssignsSymbol_AfterCreate` (verifiziert `SetSymbolAsync(createdId, …)`), `Save_SymbolAssignFailure_ReportsError_AndKeepsPending`, `Reset_DiscardsPendingSymbol` (`Times.Never` nach Reset), `Save_WithoutSymbolSelection_DoesNotCallSetSymbol` |
| E2E-Test: Happy Path (Bestandskategorie) + Neuanlage, `acceptance-shots`-Konvention | Umgesetzt | `FinanceManager.Tests.E2E/Tests/Cards/SecurityCategoryCardSymbolPlaywrightTests.cs`: `SecurityCategoryCard_SymbolSelection_EnablesSave_AndPersistsOnSave` (Z. 28–84, Save-Disabled→Enabled-Nachweis Z. 49/54, `api/attachments/`-img, API-Gegenprobe `SymbolAttachmentId`) und `SecurityCategoryCardNew_SymbolSelection_PersistsAfterCreate` (Z. 91–159); Screenshots Z. 78/153 via `CaptureAsync` Z. 182–187 |
| `Docs/RELEASE_NOTES.md`: Eintrag en + de mit Issue-Bezug #625 | Umgesetzt | `Docs/RELEASE_NOTES.md` Z. 9 (en, „What's New") und Z. 34 (de, „Neuerungen") |
| `CHANGELOG.md`: Bugfix-Eintrag unter `## [Unreleased]` → `### Fixed` mit Issue-Bezug #625 | Umgesetzt | `CHANGELOG.md` Z. 70 (unter `### Fixed`, Z. 64) |

## Dokumentierte Abweichungen (bewusst, keine Lücken)

1. **`IsSymbolUploadAllowed()`-Aufruf im Override** (`SecurityCategoryCardViewModel.cs` Z. 325): plan.md Z. 37–67 sah den Aufruf nicht vor; plan-check Z. 32 nannte das einen „bewussten Vertragsbruch" und empfahl, den Check zu übernehmen oder zu kommentieren. Die Implementierung hat den Check übernommen — Verhaltensgleich (`=> true`, Z. 292), aber vertragssicherer.
2. **E2E-Waits angepasst:** Statt reinem `Expect(...).ToBeVisibleAsync` nach dem Save-Klick pollt der Bestandskategorie-Test die API in einer Schleife (`WaitForTimeoutAsync` 500 ms × 20, Z. 65–70) und der Neuanlage-Test wartet per `WaitForFunctionAsync` auf den URL-Wechsel `new`→Guid (Z. 125–134). Grund im Code kommentiert (Z. 62–63, 121–122): Der Save läuft über den Blazor-Server-Circuit ohne Browser-Navigation/`NetworkIdle`. Die vom Plan geforderten Nachweise (Save enabled, Symbol-img sichtbar, `SymbolAttachmentId` persistiert, Screenshot) bleiben vollständig erhalten.
3. **`### Fixed`-Abschnitt im CHANGELOG bereits vorhanden:** plan.md Z. 189 / plan-check Z. 56 gingen davon aus, dass `## [Unreleased]` nur `### Added` enthält und `### Fixed` neu anzulegen sei. Zwischenzeitlich enthält der Abschnitt bereits `### Added`/`### Changed`/`### Removed`/`### Fixed` (parallele Bundle-Schritte). Der Eintrag wurde korrekt an den bestehenden `### Fixed`-Abschnitt angehängt — inhaltlich wie geplant, kein neuer Abschnitt nötig.

## Zusatzfeststellungen

- Optionaler Planpunkt `BuildCardRecord` um `ApplyPendingValues` zu ergänzen (plan.md Z. 133, „optional") wurde nicht umgesetzt — zulässig, da explizit optional und durch das Pending-/SymbolId-Set funktional abgedeckt.
- `Save_New_AssignsSymbol_AfterCreate` ruft `vm.ApplyPendingValues(vm.CardRecord!)` auf — die Methode ist `public` (`BaseCardViewModel.cs` Z. 174), der Zugriff ist korrekt.
- Die gleiche Bauart bei `SavingsPlanCategoryCardViewModel` wurde wie geplant nicht angefasst (Nicht-Ziel, als Issue-Beobachtung vorgesehen).
- Offene Punkte außerhalb des Codes, die der Plan dem Commit/Issue-Kommentar zuweist: Commit-Message mit `Closes #625`, Status-Kommentar in Issue #625 (Variante (b), Trade-off unverlinkte Attachments, SavingsPlanCategory-Beobachtung, Help-Prüfung Z. 141 = kein Update nötig) sowie die tatsächliche Testausführung (`dotnet test`-Filter aus plan.md Z. 182–184) stehen noch aus.
