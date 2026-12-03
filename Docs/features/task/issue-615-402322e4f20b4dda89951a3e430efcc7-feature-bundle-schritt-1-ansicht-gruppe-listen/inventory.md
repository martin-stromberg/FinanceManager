# Bestandsaufnahme – Schritt 1 (Ansicht-Gruppe auf Übersichtslisten)

Die projektweite Bestandsaufnahme wurde für das Feature-Bundle (#615) einmalig erstellt und deckt diesen Schritt vollständig ab. Sie liegt unter:

- `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/inventory.md`
- `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/inventory/ribbon-architektur.md` (Ribbon-Modell, Dispatch-Pfad, Ist-Stand je ViewModel, resx, Testmuster)
- `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/inventory/prozess-und-tests.md` (Build/Test/CI, Guards, Hooks)

## Kernaussagen für diesen Schritt

- Referenzmuster: `ContactListViewModel` (Ansicht-Gruppe `Sort: 30` mit `Reload` + `ClearFilter`-ID; für neue Aktionen gilt die Bundle-Entscheidung `"ClearSearch"`).
- Fehlende Teile je VM: `SavingsPlanCategoryListViewModel` (ganze Ansicht-Gruppe), `UserListViewModel` (ganze Ansicht-Gruppe), `McpAccessListViewModel` (`ClearSearch` in bestehender Gruppe), `SavingsPlansListViewModel` + `SecuritiesListViewModel` (`Reload`+`ClearSearch` in bestehender Gruppe neben `ToggleActive`).
- `ListPage.razor` behandelt `Reload`/`ClearSearch`/`ClearFilter` generisch — keine Seitenänderung.
- `BaseListViewModel<T>` liefert `Search`, `ClearSearch()`, `ResetAndSearch()`, `LoadAsync()`; `ResetAndSearch` erhält den Suchbegriff.
- Fallstrick: `UsersViewModelTests.GetRibbon_ShouldComposeGroups_ByState` assertiert das Fehlen der Ansicht-Gruppe und muss umgestellt werden.
- resx `Ribbon_Group_View`, `Ribbon_Reload`, `Ribbon_ClearSearch` vorhanden (de/en) — keine neuen Texte.
