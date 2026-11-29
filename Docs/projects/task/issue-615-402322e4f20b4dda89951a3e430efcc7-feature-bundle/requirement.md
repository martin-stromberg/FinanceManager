# Projektanforderung – Feature-Bundle

**Quelle:** GitHub-Issues #615 (Feature-Bundle, martin-stromberg/FinanceManager) mit den Teil-Issues #594, #595, #596, #598, #625, #628; Auftrag via Issue-Kommentar: projektartige gebündelte Umsetzung, ein gemeinsamer PR gegen `staging` mit Closing-Tags, Statuskommentar je Teil-Issue bei Umsetzung. Querschnitt: Integration der offenen Dependabot-PRs #622, #623, #624 (alle base=staging).

**Branch:** `task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle` (Basis: `staging` inkl. des bereits gemergten Redesigns #590)

## Ziel

Sechs Issues werden in einem Projekt gebündelt umgesetzt; am Ende entsteht EIN gemeinsamer Pull Request gegen `staging`, der die gelösten Issues per Closing-Tag (`Closes #…`) schließt:

1. **#594 – Ansicht-Gruppe auf der Sparplankategorie-Übersicht:** Ribbon-Erweiterung um „Neu laden" und „Suche zurücksetzen".
2. **#595 – Ansicht-Gruppe auf der Benutzerübersicht:** Dasselbe Muster hinter der „Verwalten"-Gruppe.
3. **#596 – Suche zurücksetzen auf der KI-Zugänge-Übersicht:** Ergänzung der bereits vorhandenen „Ansicht"-Gruppe.
4. **#598 – Neu laden + Suche zurücksetzen auf Sparplan- und Wertpapier-Übersicht:** Ergänzung der bereits vorhandenen „Ansicht"-Gruppen.
5. **#625 – Bugfix Symbolbild Wertpapierkategorie:** Bildwahl muss Pending-Changes auslösen und beim Speichern hochgeladen/persistiert werden.
6. **#628 – Hilfeseiten ins Anwendungslayout integrieren:** Die Hilfe erscheint mit der Programm-Menüleiste als Teil der Anwendung.

Bereits erledigt (Kontext, nicht Teil der Umsetzung): #593 (Zurücksetzen-Aktion auf Detailansichten) und #597 (Kategorie-Link in Wertpapierkarte) sind einzeln umgesetzt und in `staging` gemergt; #599/#601 (Reparatur der Suche auf Sparplan-/Wertpapier-Übersicht) wurden vorab mit #614 erledigt und sind ebenfalls in `staging`.

## Fachliche Anforderungen (aus den Issues belegt)

### #594 – Sparplankategorie-Übersicht (`/list/savings-plans/categories`)

- `SavingsPlanCategoryListViewModel` erhält eine neue Ribbon-Gruppe „Ansicht" (`Ribbon_Group_View`, resx-Schlüssel existiert bereits).
- Aktion „Neu laden" (`Ribbon_Reload`, Icon `icons/sprite.svg#refresh`, `UiRibbonItemSize.Large`).
- Aktion „Suche zurücksetzen" (`Ribbon_ClearSearch`, Icon `icons/sprite.svg#clear`, `UiRibbonItemSize.Small`), nur aktiv wenn ein Suchbegriff gesetzt ist (`Disabled`-Bindung an `Search`).
- Referenzimplementierung: `ContactListViewModel` (Gruppe „Ansicht", `Sort: 30`).
- Bestehende Gruppen bleiben: „Navigation" (Zurück, `Sort: 0`) und „Verwalten" (Neu, `Sort: 10`).

### #595 – Benutzerübersicht (`/list/users`)

- `UserListViewModel` erhält eine neue Ribbon-Gruppe „Ansicht" hinter der „Verwalten"-Gruppe (`Ribbon_Group_Manage`, `Sort: 10`).
- Aktionen analog #594: „Neu laden" (Large) + „Suche zurücksetzen" (Small, nur aktiv bei gesetztem Suchbegriff).
- Hinweis: Die Benutzerliste filtert clientseitig über `Search` in `LoadAsync` — „Neu laden" und „Suche zurücksetzen" müssen mit diesem Ladezyklus funktionieren.

### #596 – KI-Zugänge-Übersicht (`/list/mcp-accesses`)

- `McpAccessListViewModel` erhält die Aktion „Suche zurücksetzen" (Aktions-ID `ClearSearch`, `Disabled` wenn `Search` leer).
- Die „Ansicht"-Gruppe existiert dort inzwischen bereits mit der Aktion „Reload" (`Sort: 30`) — die neue Aktion ist dort einheitlich einzureihen, keine neue/parallele Gruppe.

### #598 – Sparplan- und Wertpapier-Übersicht (`/list/savings-plans`, `/list/securities`)

- `SavingsPlansListViewModel` und `SecuritiesListViewModel` besitzen bereits eine „Ansicht"-Gruppe (`Ribbon_Group_View`, `Sort: 30`).
- Ergänzt werden in dieser Gruppe:
  - „Neu laden" (`Ribbon_Reload`, `#refresh`, Large) — der gesetzte Suchbegriff bleibt erhalten.
  - „Suche zurücksetzen" (`Ribbon_ClearSearch`, `#clear`, Small) — nur aktiv bei gesetztem Suchbegriff.
- Vorhandene Gruppen/Aktionen (u. a. `ToggleActive` in der Ansicht-Gruppe der Sparplan-Übersicht, „Berichte"-Gruppe der Wertpapier-Übersicht) bleiben erhalten.

### #625 – Symbolbild in der Wertpapierkategorie-Detailansicht (Bugfix)

- Ist-Zustand (`SecurityCategoryCardViewModel`): Das Auswählen einer neuen Symbolbild-Datei wird nicht als Änderung erkannt — der Speichern-Button bleibt deaktiviert (`Save` ist an `HasPendingChanges` gebunden) — und beim Speichern wird das gewählte Bild nicht hochgeladen/persistiert.
- Erwartet:
  - Die Bildwahl markiert Pending-Changes (Speichern wird aktiv).
  - Beim Speichern wird das Bild hochgeladen und anschließend als Symbol der Kategorie angezeigt.
  - `SymbolAttachmentId` der Kategorie wird persistiert (Upload über den bestehenden Symbol-Attachment-Pfad, `AttachmentEntityKind.SecurityCategory`).

### #628 – Hilfeseiten ins Anwendungslayout integrieren (Feature)

- Ist-Zustand: `HelpHub` (`/help`) und `HelpPageView` (`/help/view/{*HelpPath}`) verwenden `@layout HelpLayout` — ein losgelöstes Layout ohne Sidebar/Programm-Menüleiste, d. h. keine Rücknavigation in die App.
- Erwartet: Die Hilfeseiten werden in das Layout der Anwendung integriert; die Programm-Menüleiste (Navigationsleiste aus `MainLayout`, die bereits den Eintrag „Hilfe" enthält) ist auch dort verfügbar, sodass die Hilfe als Teil der Anwendung erscheint.
- Die hilfespezifischen Inhalte (Suche, Themenliste, Detailansicht, Breadcrumb) und der Skip-Link bleiben erhalten.

### Querschnitt – Dependabot-Integration

- Die drei offenen Dependabot-PRs werden in den Projekt-Basisbranch gemergt (deren Branches in den Task-Branch mergen):
  - #622 – test group (1 Update)
  - #623 – third-party group (2 Updates)
  - #624 – `Microsoft.Extensions.Hosting.Abstractions` 10.0.15 → 11.0.0
- Alle drei PRs haben `staging` als Basis; Konflikte in `*.csproj` sind beim Merge aufzulösen.

## Betroffene Bereiche

- `FinanceManager.Web/ViewModels/SavingsPlans/Categories/SavingsPlanCategoryListViewModel.cs` (#594)
- `FinanceManager.Web/ViewModels/Setup/UserListViewModel.cs` (#595)
- `FinanceManager.Web/ViewModels/Mcp/McpAccessListViewModel.cs` (#596)
- `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlansListViewModel.cs`, `FinanceManager.Web/ViewModels/Securities/SecuritiesListViewModel.cs` (#598)
- `FinanceManager.Web/ViewModels/Securities/Categories/SecurityCategoryCardViewModel.cs` (#625), ggf. `BaseCardViewModel` / Symbol-Upload-Pfad
- `FinanceManager.Web/Components/Layout/HelpLayout.razor`, `Components/Pages/HelpHub.razor`, `Components/Pages/HelpPageView.razor`, `Components/Layout/MainLayout.razor` (#628)
- `FinanceManager.Web/Resources/*.resx` (de/en — vorhandene Schlüssel `Ribbon_Group_View`, `Ribbon_Reload`, `Ribbon_ClearSearch` wiederverwenden; neue Texte nur bei Bedarf ergänzen)
- `FinanceManager.Tests` (ViewModel-Tests für alle neuen Ribbon-Aktionen; Tests zum Symbolbild-Fix)
- `*.csproj` der Projekte `FinanceManager.Web`, `FinanceManager.Tests`, `FinanceManager.Infrastructure` (Dependabot-Merges #622/#623/#624)
- `FinanceManager.Web/Components/Pages/ListPage.razor` — nur lesend relevant: generische Behandlung der UI-Aktionen `Reload`/`ClearSearch` ist bereits vorhanden und bleibt unverändert.

## Abläufe

- **Vorgehen:** Projektartige, gebündelte Bearbeitung mit dem project-Workflow (Anforderung → Bestandsaufnahme → Projektplan → Entwicklungsschritte → Abnahme → gemeinsamer PR).
- **Status-Dokumentation:** In jedem Teil-Issue wird bei Umsetzung ein Status-Kommentar hinterlegt.
- **Dependabot:** Die Branches der PRs #622/#623/#624 werden in den Projekt-Basisbranch gemergt; der gemeinsame PR enthält die Dependency-Updates mit.
- **Pull Request:** Ein gemeinsamer PR gegen `staging`; die gelösten Issues werden per Closing-Tag (`Closes #594`, `Closes #595`, `Closes #596`, `Closes #598`, `Closes #625`, `Closes #628`) geschlossen.

## Konventionen und verbindliche Entscheidungen (aus Issue-Kommentaren)

- **Gemeinsame Lösung für gleiche Problematiken:** einheitliche „Ansicht"-Gruppe, Position gemäß Ribbon-Konvention in `AGENT.md` (Navigation an Position 0, danach kategorisierte Gruppen: Verwalten → größere Aktionen → verknüpfte Informationen; die „Ansicht"-Gruppe folgt dem Bestandsmuster `Sort: 30`).
- **Einheitliche Aktions-IDs:** `"Reload"`, `"ClearSearch"`, `"Reset"`, `"Category"`. Bei widersprüchlichen Vorgaben gilt `"ClearSearch"` — es wird **keine** Parallelvariante `ClearFilter` für neue Aktionen eingeführt (Bestandscode wie `ContactListViewModel` bleibt unangetastet).
- **Gemeinsame Bezeichnungen** über vorhandene resx-Schlüssel (de/en): `Ribbon_Group_View`, `Ribbon_Reload`, `Ribbon_ClearSearch`. Keine hartkodierten UI-Texte.
- **Disabled-Bindung** an `Search` („Suche zurücksetzen" nur aktiv bei gesetztem Suchbegriff) bzw. `HasPendingChanges` (Speichern/Zurücksetzen auf Karten); `MobileShortcut` erhält die primäre Aktion.
- **ViewModel-Tests** für alle neuen Ribbon-Aktionen — einheitlich über alle Teil-Issues.
- **Basis** ist `staging` inklusive des bereits gemergten Redesigns #590 (kein Konflikt zu erwarten).
- Interne Links/Assets relativ referenzieren (AGENT.md-Regel zu `UsePathBase`/`<base href>`; Guard-Test `RazorRootAbsolutePathTests`); `@rendermode InteractiveServer` auf Blazor-Seiten explizit angeben.

## Akzeptanzkriterien (Kondensat der Issues)

- **#594:** Auf `/list/savings-plans/categories` existiert die Gruppe „Ansicht" mit „Neu laden" (Large) und „Suche zurücksetzen" (Small, deaktiviert ohne Suchbegriff); beide Aktionen funktionieren (Reload lädt neu, ClearSearch leert die Suche und lädt neu).
- **#595:** Auf `/list/users` existiert die Gruppe „Ansicht" hinter „Verwalten" mit denselben zwei Aktionen, gleiches Verhalten.
- **#596:** Auf `/list/mcp-accesses` existiert „Suche zurücksetzen" in der vorhandenen „Ansicht"-Gruppe; `Disabled` sobald `Search` leer ist.
- **#598:** Auf `/list/savings-plans` und `/list/securities` bietet die „Ansicht"-Gruppe „Neu laden" (Large; Suchbegriff bleibt erhalten) und „Suche zurücksetzen" (Small; nur aktiv bei gesetztem Suchbegriff).
- **#625:** In der Wertpapierkategorie-Detailansicht aktiviert die Auswahl einer neuen Symbolbild-Datei den Speichern-Button; nach dem Speichern ist das Bild hochgeladen, der Kategorie zugeordnet und als Symbol sichtbar.
- **#628:** Hilfe-Übersicht und Hilfe-Detailseiten rendern im Anwendungslayout inklusive Programm-Menüleiste; Navigation zurück in die App ist ohne Adresszeilen-Eingriff möglich.
- **Querschnitt:** Alle neuen Ribbon-Aktionen sind durch ViewModel-Tests abgesichert; UI-Texte kommen aus resx (de/en); Dependabot-Updates #622/#623/#624 sind im Branch enthalten; der PR schließt die sechs Issues per Closing-Tag; PR-Checks sind grün.

## Explizite Nicht-Ziele

- **#593, #597** (Zurücksetzen-Aktion auf Detailansichten, Kategorie-Link in Wertpapierkarte) — bereits einzeln umgesetzt und in `staging` gemergt.
- **#599/#601, #614** (Reparatur der Suche auf Sparplan-/Wertpapier-Übersicht) — bereits vorab erledigt und in `staging`.
- **Keine Änderung der Titel** der betroffenen Seiten/Issues.
- **Keine Änderungen an der generischen `ClearSearch`-Behandlung in `ListPage.razor`** (die UI-Aktionen `Reload`/`ClearFilter`/`ClearSearch` werden dort bereits generisch verarbeitet).
- Kein Umbau bestehender Ribbon-Aktionen außerhalb der genannten Übersichten (Bestands-IDs wie `ClearFilter` im `ContactListViewModel` bleiben unverändert).

## Offene Fragen

Keine. Alle in den Issues diskutierten Querschnitts-Entscheidungen (gemeinsamer PR, Aktions-IDs, resx-Schlüssel, Disabled-Bindung, MobileShortcut, Testumfang, Dependabot-Integration, Basis-Branch) wurden im Issue-Kommentarverlauf bereits getroffen und sind oben als verbindlich übernommen. Umsetzungsdetails (z. B. konkreter Upload-Pfad für #625, technische Form der Layout-Integration für #628) werden in der Bestandsaufnahme/Detailplanung festgelegt und im jeweiligen Status-Kommentar transparent gemacht.
