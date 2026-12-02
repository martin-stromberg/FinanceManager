# Testbestand und Baseline – MCP-Zugangskarte

## 1. Testinfrastruktur

- Testprojekte:
  - `FinanceManager.Tests` – Unit-/ViewModel-/Service-Tests, xunit.v3
  - `FinanceManager.Tests.Integration` – API-/Integrationtests
  - `FinanceManager.Tests.E2E` – Playwright-Browser-Tests
- Test-Runner: Microsoft.Testing.Platform, repo-weit über `global.json` (`{"test":{"runner":"Microsoft.Testing.Platform"}}`)
- Zielframework der Testassemblys: `net10.0`
- Lokale SDK-Information: .NET SDK 11.0.100; installiert sind außerdem SDK 10.0.404 und Runtime 10.0.15 (`inventory/test-results/dotnet-info.txt`)
- Lokale Node-Version: `v24.15.0`; npm `11.10.0` (`inventory/test-results/node-version.txt`, `npm-version.txt`). Die CI verwendet Node 26.
- Die lokale Ausführung erfolgte mit `--no-build` nach erfolgreichem Restore/Build.

## 2. CI-Referenzkommandos

`.github/workflows/pr-staging-ci.yml` führt im Job `build-and-test` aus:

```powershell
dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build -c Debug --results-directory FinanceManager.Tests/TestResults -- --filter-not-trait "Category=OsInterface" --report-xunit-trx --report-xunit-trx-filename test-results-regular-tests.trx --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml
dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-build -c Debug --results-directory FinanceManager.Tests.Integration/TestResults -- --report-xunit-trx --report-xunit-trx-filename test-results-regular-integration.trx --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml
dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-build -c Debug --results-directory FinanceManager.Tests.E2E/TestResults -- --report-xunit-trx --report-xunit-trx-filename test-results-e2e-tests.trx
```

E2E ist in CI `continue-on-error: true`; regular und integration sind blockierend. Die Coverage-Schwelle ist 70 % Line Coverage über regular + integration.

## 3. Lokale Baseline vor der Implementierung

### Restore/Build

Artefakte: `inventory/test-results/restore.log`, `inventory/test-results/build.log`

| Schritt | Ergebnis | Hinweise |
|---|---|---|
| `dotnet restore FinanceManager.sln` | Exit 0 | 2 × NU1510 in `FinanceManager.Web.csproj` |
| Build `FinanceManager.Tests` | Exit 0 | NU1510-Warnungen |
| Build `FinanceManager.Tests.Integration` | Exit 0 | NU1510 + xUnit2029-Warnung |
| Build `FinanceManager.Tests.E2E` | Exit 0 | NU1510-Warnungen |

### Regular tests

Kommando:

```bash
dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build -c Debug --results-directory Docs/features/task/issue-617-e12b1270016e4b34a6c811a874ff3138-ki-zugangsansicht-persistenzve/inventory/test-results/regular -- --filter-not-trait "Category=OsInterface" --report-xunit-trx --report-xunit-trx-filename test-results-regular-tests.trx
```

Ergebnis (`inventory/test-results/regular-tests.log`):

- Exit-Code: 0
- gesamt: **2818**
- erfolgreich: **2818**
- fehlgeschlagen: **0**
- übersprungen: **0**
- Dauer: ca. 49 s
- TRX: `inventory/test-results/regular/test-results-regular-tests.trx`

### Integration tests

Kommando:

```bash
dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-build -c Debug --results-directory Docs/features/task/issue-617-e12b1270016e4b34a6c811a874ff3138-ki-zugangsansicht-persistenzve/inventory/test-results/integration -- --report-xunit-trx --report-xunit-trx-filename test-results-regular-integration.trx
```

Ergebnis (`inventory/test-results/integration-tests.log`):

- Exit-Code: 0
- gesamt: **203**
- erfolgreich: **203**
- fehlgeschlagen: **0**
- übersprungen: **0**
- Dauer: ca. 6 min 27 s
- TRX: `inventory/test-results/integration/test-results-regular-integration.trx`

### E2E tests

Kommando:

```bash
dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-build -c Debug --results-directory Docs/features/task/issue-617-e12b1270016e4b34a6c811a874ff3138-ki-zugangsansicht-persistenzve/inventory/test-results/e2e -- --report-xunit-trx --report-xunit-trx-filename test-results-e2e-tests.trx
```

Ergebnis (`inventory/test-results/e2e-tests.log`):

- Exit-Code: 0
- gesamt: **252**
- erfolgreich: **252**
- fehlgeschlagen: **0**
- übersprungen: **0**
- Dauer: ca. 24 min 50 s (Lauf 17:08:16–17:33:03 UTC)
- TRX: `inventory/test-results/e2e/test-results-e2e-tests.trx`

Hinweis: Beim Lauf wurden die Playwright-Session-Artefakte des WebApp-Fixtures unter `TestResults/E2E/` abgelegt (Session-API-Log `session-api-1820fcfdc35c4cb2988aceca4d9a9278.log` inkl. `.timeline` sowie zwei PNG-Screenshots unter `artifacts/`). Diese sind Laufzeitartefakte des Fixtures und nicht Teil des Inventar-Ordners.

## 4. Bestehende fachlich relevante Unit-/ViewModel-Tests

### 4.1 `FinanceManager.Tests/ViewModels/McpAccessCardViewModelTests.cs` (365 Zeilen)

Die Testdatei beschreibt aktuell vor allem Master-Data-Save-Bestätigungen und Reset-Semantik.

Vorhandene Tests:

- `SaveAsync_LevelUpgradeWithPreApproved_RequestsCriticalConfirmation` (`:89-118`)
  - kombinierte Änderung Level Analyse→Buchhalter und ApprovalMode→PreApproved löst Critical-Bestätigung aus, weil das resultierende Profil Book/Delete enthält.
- `SaveAsync_PreApprovedWithoutWriteRights_NoConfirmation` (`:124-141`)
  - ohne Write-Rechte keine Bestätigung.
- `SaveAsync_PreApprovedConfirmationCancelled_SkipsUpdate` (`:147-165`)
  - Abbruch verhindert API-Aufruf.
- `SaveAsync_SwitchToIndividual_SeedsEffectiveScopes` (`:172-197`)
  - Wechsel nach Individuell seedet bisher effektive Scopes per `Mcp_SetScopesAsync`.
- `SaveAsync_SwitchToStandardLevel_DoesNotSeed` (`:203-218`)
  - kein Seeding bei Standardstufen.
- `SaveAsync_SwitchToIndividualWithPreApproved_RequestsCriticalConfirmation` (`:225-248`)
  - Seed-/Wechselfall wird in der PreApproved-Prüfung berücksichtigt.
- `Ribbon_ContainsReset_AfterSave_InManageGroup` (`:269-290`)
  - Reset liegt direkt hinter Save, klein, Undo-Icon, kein Mobile Shortcut, initial disabled.
- `Reset_DiscardsPendingChanges` (`:296-315`)
  - Reset verwirft Karten-Pending ohne erneuten GET.
- `Reset_DoesNotTouchScopesFiltersOrGrants` (`:322-345`)
  - **aktueller Sonderfall**: Reset ruft keine Set-APIs und kein Update auf. Der Test dokumentiert damit explizit das alte Sofortpersistenzmodell und muss für Issue #617 fachlich angepasst/ersetzt werden.
- `Reset_WithoutAccess_DisabledAndNoThrow` (`:351-364`)

Testlücke für Zielbild: keine Tests für Matrix-/Filter-/Grant-Pending im zentralen `HasPendingChanges`, keine zentrale Save-Orchestrierung, keine Teilerfolge, keine Bestätigungsreihenfolge über Bereiche hinweg, kein zentrales Reset der Unterbereiche.

### 4.2 `FinanceManager.Tests/ViewModels/CardResetRibbonConsistencyTests.cs` (112 Zeilen)

Der Test sichert die kartentypübergreifende Ribbon-Form von Reset:

- Reset liegt direkt hinter Save in `Ribbon_Group_Manage` (`:91-102`)
- klein, Undo-Icon, Label `Ribbon_Reset`, kein Mobile Shortcut, initial disabled (`:103-110`)
- `McpAccessCardViewModel` ist ausdrücklich in der MemberData enthalten (`:63-72`)

Dieser Test bleibt voraussichtlich gültig, aber die Disabled-Bedingung wird durch den Gesamt-Pending-Zustand beeinflusst.

### 4.3 `FinanceManager.Tests/Mcp/McpAccessServiceTests.cs` (1022 Zeilen)

Relevante Server-Verträge:

- Create/Token/Name/Scopes:
  - `Create_ReturnsPlaintextToken_OnlyOnce_AndStoresOnlyHash`
  - `Create_DuplicateName_ThrowsNameInUse`
  - `Create_InvalidScopeTuple_ThrowsInvalidScope`
  - `Create_ScopesOnNonIndividualLevel_ThrowsInvalidScope`
- Scopes:
  - `SetScopes_IndividualLevel_AppliesAndFilters` (`:232`)
  - `SetScopes_InvalidTuple_ThrowsInvalidScope` (`:263`)
  - `SetScopes_NonIndividualLevel_ThrowsInvalidScope` (`:282`)
  - `SetScopes_WriteWithoutRead_ThrowsInvalidScope` (`:302`)
  - `SetScopes_UnknownEnumValue_ThrowsInvalidScope` (`:330`)
  - `SetScopes_ForeignOwner_ReturnsFalse` (`:349`)
  - `SetScopes_WritesScopeDelta_AddedChangedRemoved` (`:366`)
  - `SetScopes_RemovedScope_WithdrawsUncoveredRequests` (`:616`)
- Filter/Audit:
  - `SetFilters_WritesFilterDelta_PerDimension` (`:418`)
  - `Update_WritesFieldDelta_IncludingScopeRemovalOnLevelSwitch` (`:454`)
  - `AccessEvents_DeltaContainsNoSecrets` (`:497`)
- Status/Approval-Nebenwirkungen:
  - `Revoke_WithdrawsOpenApprovalRequests_WithAudit` (`:539`)
  - `Deactivate_WithdrawsOpenApprovalRequests` (`:580`)
  - `Update_LevelSwitch_WithdrawsUncoveredRequests` (`:661`)
- Admin/Options:
  - `GetLevels_ContainsAllLevels_WithDefaultProfiles` (`:696`)
  - `SetScopes_AdministrationTuple_NonAdmin_ThrowsAdminRequired` (`:711`)
  - `SetScopes_AdministrationTuple_AdminOwner_Applies` (`:727`)
  - `Create_IndividualAdministrationScope_NonAdmin_ThrowsAdminRequired` (`:748`)
  - `Create_StandardLevel_EffectiveProfile_FiltersAdministrationByOwnerRole` (`:764`)
  - `GetOptions_AdministrationRow_OnlyForAdminOwners` (`:785`)
  - `GetLevels_NonAdmin_OmitsAdministrationTuples` (`:804`)
- Grants:
  - `SetApprovalGrants_ShouldPersistAndReturnInDetail` (`:828`)
  - `SetApprovalGrants_NonGrantableRight_ShouldThrow` (`:856`)
  - `SetApprovalGrants_InvalidCombination_ShouldThrow` (`:876`)
  - `SetApprovalGrants_DuplicateTuple_ShouldThrow` (`:892`)
  - `SetApprovalGrants_AdministrationForNonAdmin_ShouldThrow` (`:910`)
  - `SetApprovalGrants_AdministrationForAdmin_ShouldPersist` (`:926`)
  - `SetApprovalGrants_ForeignOwner_ShouldReturnFalse` (`:943`)
  - `SetApprovalGrants_ShouldAuditDelta` (`:959`)
  - `SetApprovalGrants_Removal_ShouldWithdrawGrantPreapprovedRequests` (`:986`)

Diese Tests sichern die serverseitige Wahrheit und müssen bei einer reinen UI-Orchestrierung weitgehend unverändert bleiben. Bei einer neuen kombinierten Server-API sind zusätzliche Tests nötig.

### 4.4 Enum-Tests

`FinanceManager.Tests/Common/EnumCoverageTests.cs` deckt alle fachlich relevanten MCP-Enums ab:

- `McpAccessLevel` (`:417-423`)
- `McpDataType` (`:429-449`)
- `McpRightKind` (`:455-463`)
- `McpApprovalMode` (`:469-473`)
- `McpAccessStatus` (`:489-493`)

### 4.5 Weitere MCP-Tests

Es existieren umfangreiche, aber nicht direkt von der Pending-Umstellung betroffene Suiten unter `FinanceManager.Tests/Mcp`, u. a.:

- `McpScopeEvaluatorTests.cs` – Filter-/Rechte-Laufzeit
- `McpApprovalGateTests.cs`, `McpApprovalServiceTests.cs`, `McpApprovalDispatcherTests.cs`
- `McpAudit*Tests.cs`
- zahlreiche Tool-Tests für Read/Write/Final/Administration

Diese sind wichtig als Regressionsschutz, aber keine primären Zieltests für das UI-Pending-Modell.

## 5. E2E-Testbestand

`FinanceManager.Tests.E2E/Tests/Cards/CardResetPlaywrightTests.cs` enthält drei kartentypübergreifende Reset-Tests und einen MCP-Spezialfall:

- `ContactCard_Reset_RestoresPersistedValues` (`:33-68`)
- `ContactCardNew_Reset_RestoresInitialState` (`:75-101`)
- `SavingsPlanCard_Reset_RestoresPersistedValues` (`:107-138`)
- `McpAccessCard_Reset_KeepsScopes` (`:144-206`)

Der MCP-Test dokumentiert ausdrücklich den alten Sonderfall:

> Reset only discards the card fields — the scope profile persisted immediately through its own endpoint must be left untouched (`:140-143`).

Er prüft nach Reset serverseitig, dass die Scope-Zeile erhalten bleibt (`:193-197`). Für Issue #617 ändert sich die Erwartung nicht daran, dass bereits persistierte Serverdaten nicht rückgängig gemacht werden; wohl aber daran, was mit **nicht persistierten** Matrix-/Filter-/Grant-Entwürfen geschieht. Der vorhandene Test deckt diese neue Dimension noch nicht ab.

## 6. Komponententestbestand

`FinanceManager.Tests/Components/McpAccessCreateWizardTests.cs` betrifft die Anlage und ist laut Requirement ausdrücklich außerhalb des Scopes. Es gibt aktuell keinen eigenen Komponententest für `McpRightsEditor.razor`; die interne Draft-Logik ist damit nur indirekt über ViewModel-/E2E-Verhalten abgesichert.

## 7. Zu erwartende Testanpassungen für Issue #617

Aus dem Ist-Bestand ergeben sich konkrete Änderungs-/Neuentwicklungsbedarfe:

1. `McpAccessCardViewModelTests.Reset_DoesNotTouchScopesFiltersOrGrants` beschreibt das alte Modell und muss ersetzt oder neu ausgerichtet werden: Reset muss ungespeicherte Entwürfe aller Bereiche verwerfen, aber keine bereits persistierten Serverdaten zurücksetzen.
2. `CardResetPlaywrightTests.McpAccessCard_Reset_KeepsScopes` muss mindestens fachlich kommentar-/erwartungsseitig geprüft werden; der persistierte Serverzustand bleibt zwar unverändert, aber zusätzliche lokale Entwürfe müssen sichtbar verworfen werden.
3. Neue Unit-Tests sollten im ViewModel oder einer neuen Draft-State-Abstraktion prüfen:
   - Dirty bei Matrix-, Filter- und Grant-Änderung,
   - Gesamt-`HasPendingChanges`,
   - zentrales Reset aller Bereiche,
   - Save-Reihenfolge und aufgerufene `IApiClient`-Methoden,
   - keine Persistenz bei abgelehnter sicherheitsrelevanter Bestätigung,
   - Teilerfolg-Verhalten.
4. Neue Tests für `StartIndividualEditAsync`:
   - Kartenfeldübernahme bleibt bestehen,
   - Umgang mit offenen Matrix-/Filter-/Grant-Entwürfen entsprechend der noch zu treffenden Entscheidung.
5. Falls eine kombinierte Server-API gewählt wird: Controller-/Service-Tests für atomare oder dokumentierte Teiltransaktion, Validierung und Audit-Nebenwirkungen.
6. Komponententests für `McpRightsEditor` sind sinnvoll, wenn Draft-State weiter in der Razor-Komponente liegt; bei vollständiger Verlagerung ins ViewModel können ViewModel-Tests den Großteil abdecken.
7. Mindestens ein E2E- oder UI-naher Test sollte die Sichtbarkeit der Dirty-Badges und das Entfernen der Sektions-Speicherbuttons absichern.
