# Bestandsaufnahme – Feature-Bundle (#615)

Basisbranch: `task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle`
Basis-Stand: `staging` inkl. Redesign #590, `#618` (Zurücksetzen-Aktion auf Karten), `#621` (Kategorie-Link Wertpapierkarte)
Ziel-Artefakte: siehe `requirement.md`; diese Bestandsaufnahme beschreibt ausschließlich den Ist-Stand.

## Übersicht der Teil-Issues und betroffenen Bereiche

| Issue | Thema | Hauptdateien | Detaildatei |
|-------|-------|--------------|-------------|
| #594 | Ansicht-Gruppe auf Sparplankategorie-Übersicht | `FinanceManager.Web/ViewModels/SavingsPlans/Categories/SavingsPlanCategoryListViewModel.cs` | [inventory/ribbon-architektur.md](inventory/ribbon-architektur.md) |
| #595 | Ansicht-Gruppe auf Benutzerübersicht | `FinanceManager.Web/ViewModels/Setup/UserListViewModel.cs` | [inventory/ribbon-architektur.md](inventory/ribbon-architektur.md) |
| #596 | Suche zurücksetzen auf KI-Zugänge-Übersicht | `FinanceManager.Web/ViewModels/Mcp/McpAccessListViewModel.cs` | [inventory/ribbon-architektur.md](inventory/ribbon-architektur.md) |
| #598 | Neu laden + Suche zurücksetzen auf Sparplan-/Wertpapier-Übersicht | `SavingsPlansListViewModel.cs`, `SecuritiesListViewModel.cs` | [inventory/ribbon-architektur.md](inventory/ribbon-architektur.md) |
| #625 | Symbolbild-Upload Wertpapierkategorie (Bugfix) | `SecurityCategoryCardViewModel.cs`, `BaseCardViewModel.cs`, `GenericCardPage.razor` | [inventory/symbol-upload.md](inventory/symbol-upload.md) |
| #628 | Hilfeseiten ins Anwendungslayout integrieren | `HelpHub.razor`, `HelpPageView.razor`, `HelpLayout.razor`, `MainLayout.razor`, `App.razor` | [inventory/hilfe-layout.md](inventory/hilfe-layout.md) |
| Querschnitt | Dependabot #622/#623/#624 | `*.csproj` | siehe unten |
| Prozess | Build/Test/CI/Guards | – | [inventory/prozess-und-tests.md](inventory/prozess-und-tests.md) |

## 1. Ribbon-Architektur und Listen-ViewModels (Ist-Stand)

Details: [inventory/ribbon-architektur.md](inventory/ribbon-architektur.md)

- Ribbon-Modell in `FinanceManager.Web/ViewModels/Common/RibbonModels.cs`: `UiRibbonAction` (Id, Label, IconSvg, Size, Disabled, Tooltip, Callback; init-only `FileCallback`, `MobileShortcut`, `Hidden`), `UiRibbonTab` (Title, Items, `Sort`, Default 0), `UiRibbonRegister` (Kind, Tabs). Gruppierung/Sortierung via `RibbonExtensions.ToUiRibbonGroups` (`RibbonExtensions.cs:36`).
- Ribbon-Infrastruktur in `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs`: `UiActionRequested`-Event (~Z. 264), `RaiseUiActionRequested` (~Z. 284–301), `GetRibbonRegisters` aggregiert eigenes `GetRibbonRegisterDefinition` + aktive Kind-ViewModels (~Z. 688–704), Kompatibilitäts-Shim `GetRibbon` (~Z. 718).
- Generische Aktionsbehandlung in `FinanceManager.Web/Components/Pages/ListPage.razor`: `case "Reload"` (Z. 244–250) ruft `_provider.ResetAndSearch()` + `LoadAsync()` — `ResetAndSearch` leert nur `Items`/`CanLoadMore` (`BaseListViewModel.cs:211–215`), der **Suchbegriff bleibt erhalten** (relevant für #598). `case "ClearFilter"/"ClearSearch"` (Z. 251–260) ruft `ClearSearch()` + `ClearRange()` + `ResetAndSearch()` + `LoadAsync()`. **Keine Änderung hier nötig/vorgesehen.**
- Suche in `GenericListPage.razor`: Eingabefeld `@oninput="OnSearchInput"` (Z. 17) → `SetSearch` + `ResetAndSearch` + `LoadAsync` (~Z. 386–393); Range-UI nur bei `Provider.AllowRangeFiltering`.
- Referenzimplementierung „Ansicht"-Gruppe: `ContactListViewModel.cs:108–125` (Manage `Sort:10`, View `Sort:30` mit `Reload` Large+MobileShortcut und `ClearFilter` Small mit `Disabled = string.IsNullOrWhiteSpace(Search)`; die Aktion löst die UI-Aktion `"ClearSearch"` aus).

### Lücken pro Übersicht (Ist vs. Soll)

| Liste (Route) | ViewModel | Vorhandene Gruppen | Fehlend (Issue) |
|---|---|---|---|
| `/list/savings-plans/categories` | `SavingsPlanCategoryListViewModel` (Z. 83–103) | Navigation `Sort:0` (Back), Manage `Sort:10` (New) | komplette Ansicht-Gruppe: `Reload` + `ClearSearch` (#594) |
| `/list/users` | `UserListViewModel` (Z. 118–136) | Manage `Sort:10` (New) | komplette Ansicht-Gruppe `Sort:30`: `Reload` + `ClearSearch` (#595) |
| `/list/mcp-accesses` | `McpAccessListViewModel` (Z. 176–262) | Manage `Sort:10` (New), **View `Sort:30` (Reload)**, Linked `Sort:55` (Approvals/AuditLog/Security) | nur `ClearSearch`-Aktion in bestehender View-Gruppe (#596) |
| `/list/savings-plans` | `SavingsPlansListViewModel` (Z. 433–456) | Manage `Sort:10` (New, Categories), View `Sort:30` (nur `ToggleActive`) | `Reload` + `ClearSearch` in View-Gruppe (#598) |
| `/list/securities` | `SecuritiesListViewModel` (Z. 168–230) | Manage `Sort:10`, View `Sort:30` (nur `ToggleActive`), Reports `Sort:70` (`PortfolioAnalysisReport`) | `Reload` + `ClearSearch` in View-Gruppe (#598) |

- resx-Schlüssel `Ribbon_Group_View` (Ansicht/View), `Ribbon_Reload` (Neu laden/Reload), `Ribbon_ClearSearch` (Suche zurücksetzen/Clear search) existieren in `FinanceManager.Web/Resources/Pages.{de,en}.resx` und `Pages.resx` — keine neuen Schlüssel nötig.
- Aktions-ID-Konvention für neue Aktionen: `"Reload"` und `"ClearSearch"` (bindend lt. `requirement.md`); die historische ID `ClearFilter` in `ContactListViewModel` bleibt unangetastet, `ListPage.razor` behandelt beide Fälle identisch.
- McpAccessListViewModel-Besonderheit: `Reload` ruft `LoadAsync()` direkt im Callback (Z. 197–205), nicht über `RaiseUiActionRequested` — funktional äquivalent, für `ClearSearch` ist `RaiseUiActionRequested("ClearSearch")` der konsistente Weg.
- Suche-Semantik je Liste: `UserListViewModel` und `SecuritiesListViewModel` filtern clientseitig in `LoadAsync` über `Search`; `McpAccessListViewModel` reicht `Search` serverseitig an `Mcp_ListAccessesAsync` weiter; `SavingsPlanCategoryListViewModel` nutzt `Search` serverseitig nicht.
- **Test-Fallstrick:** `FinanceManager.Tests/Web/UsersViewModelTests.cs:265–278` (`GetRibbon_ShouldComposeGroups_ByState`) assertiert aktuell `Assert.Equal(1, groups.Count)` und `Assert.DoesNotContain(tabs, t => t.Title == "Ribbon_Group_View")` — dieser Test muss mit #595 angepasst werden.
- Vorlage für ViewModel-Tests: `CardResetRibbonConsistencyTests` (MemberData über VMs, Gruppen-/Aktionsreihenfolge, Size, Icon, Disabled, MobileShortcut), `ContactsViewModelTests.cs:168–232`, `McpAccessListNewActionTests` (Moq `IApiClient` + TestLocalizer + `GetRibbonRegisters`).

## 2. #625 – Symbol-Upload Wertpapierkategorie (Ist-Stand des Bugs)

Details: [inventory/symbol-upload.md](inventory/symbol-upload.md)

- Vertrag: `ISymbolAssignableCard.ValidateSymbolAsync(stream, fileName, contentType)` → `Task<Guid?>`. Implementierung in `BaseCardViewModel.cs:257–281`: **sofortiger** Upload via `Attachments_UploadFileAsync(AttachmentEntityKind, ParentId, …, AttachmentRole.Symbol)` + danach `AssignNewSymbolAsync(dto.Id)` — der Upload/Assign umgeht komplett den Pending-Changes-/Save-Fluss.
- `GenericCardPage.razor:~351–370` (`OnInputFileChangeAsync`): ruft `ValidateSymbolAsync` und setzt `f.SymbolId = newId` **direkt** am Feld — ohne `ValidateFieldValue`/`_pendingFieldValues` → `HasPendingChanges` bleibt `false` → `Save` (Disabled an `!canSave` gebunden, `SecurityCategoryCardViewModel.cs:222–226`) bleibt deaktiviert. Das ist die vom Issue beschriebene Symptomatik Teil 1.
- `SecurityCategoryCardViewModel.cs`: `GetSymbolParent` (Z. 253–254) liefert `(SecurityCategory, Id)` — bei Neuanlage `Guid.Empty` → Upload/SetSymbol läuft ins Leere bzw. wird vom stillen `catch` in `AssignNewSymbolAsync` (Z. 266–284, `catch { // ignore }`) verschluckt. `SaveAsync` (Z. 109–169) übernimmt `symField.SymbolId` ins Modell, sendet aber nur `SecurityCategoryRequest { Name }` (Z. 127/139) — das Symbol wird per Save nie persistiert.
- Erwartetes Zielbild lt. Anforderung: Dateiauswahl markiert Pending-Changes; Upload + `SetSymbol` erfolgen **beim Speichern** über den bestehenden Attachment-Pfad (`AttachmentEntityKind.SecurityCategory`, `AttachmentRole.Symbol`).
- Vergleichs-VM: `PostingsCardViewModel.cs:157–186` implementiert den Symbol-Vertrag bewusst als No-op (`IsSymbolUploadAllowed() => false`, leeres Parent, `ValidateSymbolAsync` → `null`).
- Tests: `SecurityCategoryDetailViewModelTests` (13 Facts) decken Save/Reset/Pending-Baseline ab, **kein** Symbol-Upload-Test vorhanden.

## 3. #628 – Hilfeseiten im Anwendungslayout (Ist-Stand)

Details: [inventory/hilfe-layout.md](inventory/hilfe-layout.md)

- `HelpHub.razor` (`@page "/help"`) und `HelpPageView.razor` (`@page "/help/view/{*HelpPath}"`) setzen beide `@layout HelpLayout`; `HelpLayout.razor` ist ein 7-zeiliges Standalone-Layout (`<main class="help-layout">` + Skip-Link `href="help#helpSearch"` mit resx `Help_SkipToSearch`) **ohne** Sidebar/Topbar.
- `App.razor:108–118`: Flag `_isHelpSurface` für Pfade `help`/`help/*` — auf Hilfeseiten werden `<ImportMap/>`, `<LoadingBar/>`, `<AuthRedirect/>`, `auth.js`, `scroll.js` und **`blazor.web.js` nicht geladen**; stattdessen `help/js/help-search.js` (Z. 92). Die Hilfeseiten laufen damit komplett außerhalb der Blazor-Circuit-/Interaktivitäts-Infrastruktur (statisches SSR, keine `@rendermode`-Deklaration auf den Hilfeseiten).
- `MainLayout.razor`: `UpdateChrome` (Z. 230–303) kennt `"help"` bereits beim Sektionstitel (`L["Nav_Help"]`, Z. 285), aber **`_useFullWidth` (Z. 294–302) enthält `"help"` nicht** — die Hilfe würde im normalen `.inner`-Container (max-width 1200px, `app.css:313`) gerendert. Gast-Modus `_isGuest` (Z. 291) blendet für nicht-authentifizierte Besucher Rail/Topbar aus; `.app-shell.guest .inner` begrenzt auf 440px (`app.css:332`) — Designentscheidung nötig, da `/help` explizit öffentlich ist.
- `AuthReturnUrl.IsPublicPath` (`AuthReturnUrl.cs:97–110`) lässt `/help` und `/help/*` ohne Authentifizierung zu; `IsBlockedPath` (Z. 155–166) verhindert help/login als Return-URL.
- Hilfesuche: `wwwroot/help/js/help-search.js` (`HelpPageManager`) lädt `api/help/search-index/{lang}.json` (relative URL — PathBase-konform) und bindet `#helpSearch`/`#searchBtn`; Backend: `HelpController.cs` (`[Route("api/help")]`, Endpunkte `GetHelpPage`, `GetMarkdown`, `GetSearchIndex`).
- Hilfe-CSS: `wwwroot/help/css/help-page.css` (`.help-layout`, `.help-shell` mit `width: min(1120px, …)`, Hero-/Topic-Card-/Detail-Styles) wird global in `App.razor:35` eingebunden.
- E2E-Bestand: `FinanceManager.Tests.E2E/HelpPagePlaywrightTests.cs` erwartet 13 `.help-topic-card`s und navigiert `/help` → `/help/view/konten-und-buchungen` → zurück über „Hilfeuebersicht"-Link — Layout-Assertions müssen ergänzt werden.
- Integrationsoffene Punkte: `@layout` auf `MainLayout` umstellen bzw. `DefaultLayout` nutzen (`Routes.razor:5`), `_isHelpSurface`-Ausnahmen in `App.razor` prüfen (statisches SSR vs. Blazor-Circuit; `LoginStatus` ist `@rendermode InteractiveServer`-Island und bräuchte `blazor.web.js`), Guest-Shell-Breite für öffentliche Hilfe.

## 4. Projekt- und Prozess-Stand

Details: [inventory/prozess-und-tests.md](inventory/prozess-und-tests.md)

- Branch-Stand: HEAD = `36e6989a`; die drei Dependabot-PRs #622/#623/#624 sind **bereits in den Task-Branch gemergt** (Merge-Commits `9f91cf34` test-Gruppe, `aeefe2fb` third-party-Gruppe, `36e6989a` `Microsoft.Extensions.Hosting.Abstractions` 10.0.15→11.0.0).
- `.NET SDK 11.0.100`, `TargetFramework net10.0`; `global.json` aktiviert `Microsoft.Testing.Platform` für `dotnet test`.
- Pre-Commit-Hook `.githooks/pre-commit`: blockierend u. a. Translation-Check, resx-/XML-Doc-Checks, Razor-L10n, `no-replacement-char`, SecretScan, MarkdownLinkCheck.
- CI `.github/workflows/pr-staging-ci.yml`: `static-checks` (Format-Verify, Security-Scan, `TreatWarningsAsErrors`-Build) parallel zu `build & test` (inkl. Playwright 1.64.1).
- Guard-Tests: `EnumCoverageTests` (komplette Enum-Memberlisten — hier nicht betroffen, keine neuen Enums), `RazorRootAbsolutePathTests` (verbietet root-absolute `href`/`src` — Hilfeseiten müssen relative Links behalten).
- E2E-Infrastruktur: `PlaywrightWebAppFixture` startet echtes `FinanceManager.Web` mit Throwaway-SQLite; `AuthGateway.LoginAsync`/`TestUserSeeder`; Vorlage für Listen-E2E: `ListFilterPlaywrightTests`.

## 5. Erkannte Risiken / Punkte für die Planung

1. `UsersViewModelTests.GetRibbon_ShouldComposeGroups_ByState` schlägt nach #595 fehl, wenn nicht angepasst (assertiert explizit „keine Ansicht-Gruppe").
2. #625: Entscheidung Eager-Upload → Pending-Upload; dabei ist der Neuanlage-Fall (`Id == Guid.Empty`, Parent `Guid.Empty`) explizit zu behandeln — Symbol kann erst nach dem Create zugeordnet werden (Upload bei Save, `SetSymbol` mit frischer `created.Id`).
3. #628: Hilfe ist bewusst öffentlich (`IsPublicPath`); Integration in `MainLayout` muss den Gast-Fall berücksichtigen (Guest-Shell zeigt nur 440px-Breite, keine Navigation — Abklärung, ob Hilfe für Gäste weiterhin standalone bleiben soll oder Gast-Chrome angepasst wird). Außerdem: Ohne `blazor.web.js` ist `LoginStatus`/Interaktivität im MainLayout eingeschränkt — `_isHelpSurface` ggf. nur teilweise aufheben.
4. McpAccessListViewModel: vorhandenes `Reload` ruft `LoadAsync()` direkt — bei `ClearSearch` via `RaiseUiActionRequested` verhält sich der Pfad konsistent zur generischen `ListPage.razor`-Behandlung.
5. Wording-Divergenz in seitenlokalen resx (`Resources/Components/Pages/*.resx`: „Suche leeren" vs. `Pages.de.resx` „Suche zurücksetzen") — betroffene ViewModels binden `FinanceManager.Web.Pages`-resx; neue Aktionen sollen die `Pages.*`-Schlüssel nutzen.
