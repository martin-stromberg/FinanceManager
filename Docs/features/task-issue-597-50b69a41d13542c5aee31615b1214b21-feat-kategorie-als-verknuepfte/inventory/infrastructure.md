# Bestandsaufnahme: Infrastruktur

Querschnittliche Bausteine für die Linked-Aktionen: Ribbon-Modelle und Gruppierung, Pending-Value-Mechanismus (`_pendingFieldValues`/`ValueId`), UI-Action-Behandlung in `CardPage.razor`, Kartenfeld-Modelle, Ressourcen und Icons.

## Ribbon-Modelle
Datei: `FinanceManager.Web/ViewModels/Common/RibbonModels.cs`

| Typ | Form | Relevante Member |
|-----|------|------------------|
| `UiRibbonItemSize` (Z. 6–12) | enum | `Small`, `Large` |
| `UiRibbonRegisterKind` (Z. 17–29) | enum | `QuickAccess`, `Actions`, `LinkedInfo`, `Reports`, `Custom` |
| `UiRibbonAction` (Z. 42–76) | record | `Id`, `Label`, `IconSvg`, `Size`, `Disabled`, `Tooltip`, `Callback`; Alias `Action => Id` (Z. 55); init-only `FileCallback`, `MobileShortcut`, `Hidden` |
| `UiRibbonTab` (Z. 85) | record | `Title`, `Items`, `Sort = 0` |
| `UiRibbonRegister` (Z. 93–108) | record | `Kind`, `Tabs`; Kompatibilitäts-Properties `Title`/`Items` (erster Tab) |
| `UiRibbonItem` / `UiRibbonGroup` (Z. 121–137) | records | Legacy-Flattening für `RibbonExtensions.ToUiRibbonGroups` |

## Ribbon-Gruppen-Schema (Ist-Stand, vgl. AGENT.md)

- Gruppen = `UiRibbonTab`; Reihenfolge über `UiRibbonTab.Sort` (`Ribbon.razor` Z. 253: `groups.OrderBy(g => g.Sort)`).
- Beobachtete Sort-Werte: `Ribbon_Group_Navigation` = 0, `Ribbon_Group_Manage` = 10, `Ribbon_Group_Analysis` = 40, `Ribbon_Group_Bookings` = 45, `Ribbon_Group_Fields` = 47, `Ribbon_Group_Linked` = 55, `Ribbon_Group_Reports` = 70. Einige VMs setzen kein `Sort` (Default 0) — `Ribbon.razor` sortiert sie dann vor die explizit sortierten Gruppen; die beobachtete Reihenfolge entsteht dort über die Tab-Erzeugungsreihenfolge (Merge erfolgt in `groupOrder`-Reihenfolge, sortiert erst danach stabil — `PostingsCardViewModel`, `StatementDraft*CardViewModel`, `BankAccountCardViewModel`).
- Tabs ohne `Items` bzw. deren Aktionen alle `Hidden` sind, werden in `Ribbon.razor` nicht gerendert (Z. 220–221); Gruppen mit identischem Titel werden gemergt (Z. 185–191), erster `Sort` gewinnt.
- Ribbon-DOM-Ids der Aktionen = `UiRibbonAction.Id` (vgl. E2E-Selektoren `#OpenAccount`, `#Back` in `PostingsCardLinkedActionsPlaywrightTests`).
- `Ribbon_Group_Linked`-Ressource: de „Verknüpfte Informationen", en „Linked data" (`Resources/Pages.de.resx` Z. 291, `Resources/Pages.en.resx` Z. 291).

## `IRibbonProvider` und Ribbon-Aggregation

- `FinanceManager.Web/ViewModels/ViewModelBase.cs` Z. 14–36: `IRibbonProvider` (`GetRibbonRegisters(IStringLocalizer)`, `GetActiveTab<TTabEnum>()`, `SetActiveTab<TTabEnum>(id)`).
- `BaseViewModel` (`FinanceManager.Web/ViewModels/Common/BaseViewModel.cs` Z. 55) — Basisklasse aller Card-VMs (via `BaseCardViewModel<T>`) — implementiert `GetRibbonRegisters` (Z. 688–704): lokale `GetRibbonRegisterDefinition` (protected virtual, Z. 711) + aggregierte Register aktiver Child-VMs; `GetRibbon(localizer)` ist Kompatibilitäts-Shim (Z. 714–718).
- Parallele, ältere Basisklasse `ViewModelBase` (`ViewModels/ViewModelBase.cs` Z. 42) mit eigener `UiActionEventArgs`-Definition — verwendet von `HomeViewModel`, `ReportDashboardViewModel`, `ReportsHomeViewModel`; für Karten-VMs irrelevant, aber bei `UiActionEventArgs`-Referenzen (z. B. in Tests) auf den korrekten Typ (`BaseViewModel.UiActionEventArgs`) achten.
- `Ribbon.razor` (`Components/Shared/Ribbon.razor`) ruft `Provider.GetRibbonRegisters(Localizer)` bei jedem Render neu (Z. 164–171) → `Disabled`-Zustände werden dynamisch aktualisiert.

## Kartenfeld-Modell und Pending-Value-Mechanismus

- `CardField` (`FinanceManager.Web/ViewModels/Common/ListRendering.cs` Z. 147–253): `LabelKey`, `Kind` (`CardFieldKind` Z. 116–142: `Text`, `Date`, `Boolean`, `Symbol`, `Currency`), `Text`, `SymbolId`, `Amount`, `BoolValue`, `Editable`, `LookupType`, `LookupField`, `LookupFilter`, `Hint`, `ValueId` (Z. 207 — Lookup-Auswahl/Symbol-Id), `AllowAdd`, `RecordCreationNameSuggestion`. `ValueId` ist **mutable** (`set`), wird von `GenericCardPage.OnSelectLookupAsync` direkt gesetzt.
- `CardRecord` (Z. 261): `Fields`, `Item` (rohes DTO).
- `BaseCardViewModel<T>` (`FinanceManager.Web/ViewModels/Common/BaseCardViewModel.cs`):
  - `_pendingFieldValues` (Z. 75, `protected readonly Dictionary<string, object?>`), `PendingFieldValues` (Z. 88), `HasPendingChanges` (Z. 93).
  - `ValidateFieldValue` (Z. 105–110): schreibt `_pendingFieldValues[field.LabelKey] = newValue`.
  - `ValidateLookupField` (Z. 117–129): `item == null` → Entfernen des Keys, sonst `LookupItem` als Pending-Wert; **virtual** — VMs überschreiben zur Model-Synchronisation (`SavingsPlanCardViewModel` Z. 773, `BudgetPurposeCardViewModel` Z. 382, `BudgetRuleCardViewModel` Z. 465, `ContactCardViewModel` Z. 202).
  - `ApplyPendingValues` (Z. 143–188): mergt Pending-Werte in `CardRecord.Fields` — `LookupItem` → `ValueId` + `Text`, `Guid` → `ValueId`, String-Guid → `ValueId`, sonst `Text`. Da `BuildCardRecord*` i. d. R. `ApplyPendingValues` aufruft, enthält `CardField.ValueId` bereits den effektiven Wert.
  - `ClearPendingChanges` (Z. 134–135).
- `GenericCardPage.razor` `OnSelectLookupAsync` (Z. 458–467): setzt `f.ValueId`/`f.Text` direkt **und** ruft `Provider.ValidateLookupField` → Feld-`ValueId` und Pending-Eintrag sind nach Lookup-Auswahl synchron.
- Effektivwert-Muster im Bestand:
  - `GetFieldGuidValue` — lokale Funktion in `SecurityCardViewModel.BuildRequestFromModel` (Z. 285–306): Pending (`Key`-Property/`Guid`/String) → `CardField.ValueId` → Fallback.
  - `SavingsPlanCardViewModel.ValidateLookupField` (Z. 773–793): synchronisiert `Model.CategoryId`.
  - `BankAccountCardViewModel.EffectiveIsCollectionAccount` (Z. 84–87): Pending-Bool → DTO-Fallback.
  - `BudgetPurposeCardViewModel.BuildDto` (Z. 418–438): liest `CardField.ValueId` aus dem gemergten Record.

## UI-Action-Infrastruktur

- `BaseViewModel.UiActionEventArgs` (`BaseViewModel.cs` Z. 203–239): `Action`, `Payload` (string), `PayloadObject` (z. B. `UiOverlaySpec`, `EmbeddedPanelSpec`).
- `RaiseUiActionRequested(action[, payload])` (Z. 284–301), `RaiseUiEmbeddedPanelRequested` (Z. 308–309).
- `RequestOpenAttachments` (Z. 338–347): `UiOverlaySpec(typeof(AttachmentsPanel))` → `"OpenAttachments"`.
- `RequestOpenLinkedCard(route, linkedId)` (Z. 356–379): baut `card/{route}/{linkedId}` + `?back=<aktuelle Uri>` (wenn `NavigationManager` auflösbar) und feuert `"OpenPostings"` mit der URL als Payload; `linkedId == null` → keine Aktion.
- `CardViewModelResolver` (`ViewModels/Common/CardViewModelResolver.cs`): mappt `kind`/`subKind` via `[CardRoute]`-Attribut auf VM-Typen; `[CardRoute("securities","categories")]` → `SecurityCategoryCardViewModel` (Route `card/securities/categories/{id}` existiert bereits).

## `CardPage.razor` — UI-Action-Behandlung
Datei: `FinanceManager.Web/Components/Pages/CardPage.razor`, `OnUiActionRequested` Z. 123–375

| Action | Verhalten (Zeilen) |
|--------|---------------------|
| `Back` | Z. 133–198: Payload-URL mit `/`-/`http`-Prefix + same-origin → `NavigateTo(payload)`; sonst `?back=` Query-Param; sonst Guid-Payload → Parent-Draft-Karte; sonst Komma-Syntax `card,{id}`/`list,{sub}`; Einzel-Payload → `list/{Kind}/{payload}` |
| `OpenPostings` | Z. 199–201: `NavigateTo(payload)` — generischer URL-Handler (u. a. von `RequestOpenLinkedCard` genutzt) |
| `OpenStatementDraft` | Z. 202–204: `NavigateTo(payload)` |
| `Prev`/`Next` | Z. 205–220: StatementDraft-spezifisch |
| `NavigateToPosting` | Z. 221–226: `card/postings/{payload}` |
| `OpenPrices` / `OpenPerformance` | Z. 227–232: `NavigateTo(payload)` |
| `OpenBankContact` | Z. 233–243: Payload `kind,{guid}` → `card/{kind}/{id}?back=<aktuelle Karte>` |
| `OpenAccountDetails` | Z. 244–256: Guid-Payload **oder** VM-Fallback `StatementDraftCardViewModel.Draft.DetectedAccountId` → `card/accounts/{id}?back=<aktuelle Karte>` |
| `OpenCategory` | Z. 257–259: `NavigateTo(payload)` — **bereits generisch vorhanden**, keine VM-Bindung; wird aktuell nur von `SavingsPlanCardViewModel` verwendet |
| `OpenAttachments`, `OpenMerge`, `ClearEmbeddedPanel` | Z. 260–265, 310–312: explizit kein Fallback (Overlay-Hosts) |
| `ViewOriginal`, `DownloadOriginal`, `ExportCsv`/`ExportXlsx` | Z. 266–309: StatementDraft-Downloads |
| `Delete`/`Deleted`/`Saved` | Z. 313–346 |
| `NewRule` | Z. 348–372: Budget-Regel-Prefill |

Hinweis: Das UI-Action-Event ist `async void` auf Blazor-Ebene; Aktionen ohne `case` werden ignoriert (kein `default`).

## Ressourcen und Icons

- `Ribbon_Category`: de „Kategorie" (`Resources/Pages.de.resx` Z. 633), en „Category" (`Resources/Pages.en.resx` Z. 633) — vorhanden.
- `Ribbon_BudgetCategory`: de „Kategorie", en „Category" (Z. 2070) — vom `BudgetPurposeCardViewModel` genutzt.
- `Ribbon_Group_Linked`: de „Verknüpfte Informationen", en „Linked data" (Z. 291).
- `Ribbon_OpenContact`/`Ribbon_OpenSavingsPlan`/`Ribbon_OpenSecurity`/`Ribbon_OpenAccount`/`Ribbon_OpenPostings`/`Ribbon_OpenBankContact`/`Ribbon_AccountDetails`: von den Linked-Aktionen genutzt (in den resx vorhanden, Verwendung s. ViewModel-Tabelle).
- Sprite `FinanceManager.Web/wwwroot/icons/sprite.svg`: `#groups`, `#tag`, `#external`, `#bank`, `#postings`, `#attachment`, `#link`, `#unlink` u. a. vorhanden (`#groups` = Icon der Referenz-`Category`-Aktion im Sparplan).
