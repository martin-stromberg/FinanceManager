# Tasks: Status-Spalte der Kontoauszug-Eintragstabelle (Issue #641)

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | UI / ViewModel | Status-Zelle in `StatementDraftEntriesListViewModel.BuildRecords()` von `i.Status.ToString()` auf `BuildStatusText(i.Status, L)` umstellen (`Muted: isMuted` beibehalten) | Offen | — |
| 2 | UI / ViewModel | XML-Doc-Kommentar an `BuildStatusText` ergänzen (Vorbild `BuildPostingTypeText`) | Offen | — |
| 3 | UI / ViewModel | Öffentlichen Accessor `GetStatusText(StatementDraftEntryItem)` mit XML-Doc-Kommentar in `StatementDraftEntriesListViewModel` anlegen (delegiert an `BuildStatusText(item.Status, _localizer)`, analog `GetPostingTypeText`) | Offen | — |
| 4 | UI / Quick-Edit | Statuszelle in `QuickEditTable.razor` (Zeile 485–487) auf `@vm.GetStatusText(item)` umstellen | Offen | — |
| 5 | UI / Quick-Edit | CSS-Klasse `qe-status` an der Statuszelle in `QuickEditTable.razor` ergänzen (ohne Style-Regel, analog `qe-posting-type`) | Offen | — |
| 6 | Tests | Testklasse `StatementDraftEntriesListStatusTextTests` in `FinanceManager.Tests/ViewModels/` anlegen (Klassen-Doc-Kommentar) | Offen | — |
| 7 | Tests | Private Klasse `MapLocalizer<T>` (unbekannte Schlüssel melden `ResourceNotFound`, nur für Fallback-Test) | Offen | — |
| 8 | Tests | Hilfsmethode `CreateServiceProvider(IStringLocalizer<Pages>)` (übergebener Localizer für `Pages`, `TestStringLocalizer<>` für übrige Typen, `ICurrentUserService`, `NavigationManager`, `IApiClient`) | Offen | — |
| 9 | Tests | Hilfsmethode `WithCultureAsync(string, Func<Task>)` (setzt `CurrentUICulture`/`CurrentCulture`, stellt im `finally` wieder her) | Offen | — |
| 10 | Tests | Hilfsmethoden `Entry(...)` und `DraftDetail(...)` für `StatementDraftEntryDto`/`StatementDraftDetailDto` mit wählbarem Status | Offen | — |
| 11 | Tests | Hilfsmethode `LoadAsync(...)` (Fake-HTTP-Handler, `StatementDraftCardViewModel.LoadAsync`, Rückgabe von `Records`, `Columns` und eingebettetem `StatementDraftEntriesListViewModel`) | Offen | — |
| 12 | Tests | Hilfsmethode `StatusCell(...)` (Zelle über Index der Spalte `status`) und statische Erwartungs-Map je Kultur (`de-DE`, `en-US`) | Offen | — |
| 13 | Tests | Theory `DesktopStatusCell_ShowsLocalizedText_ForEveryStatus` mit `PagesStringLocalizer` für alle Paare aus Kultur (`de-DE`, `en-US`) und Status | Offen | — |
| 14 | Tests | Theory `QuickEditStatusText_ShowsLocalizedText_ForEveryStatus` (`GetStatusText`) mit `PagesStringLocalizer` für alle Paare aus Kultur und Status | Offen | — |
| 15 | Tests | Wächtertest `StatusTestData_CoversAllEnumMembers` (Erwartungs-Map je Kultur deckt `Enum.GetValues<StatementDraftEntryStatus>()` ab) | Offen | — |
| 16 | Tests | Test `DesktopStatusCell_AlreadyBooked_StaysMuted` (gedämpft bei `AlreadyBooked`, nicht bei `Open`) | Offen | — |
| 17 | Tests | Test `DesktopStatusCell_And_QuickEditStatusText_FallBackToEnumName_WhenResourceMissing` | Offen | — |
| 18 | Tests | Test `MobileStatusRow_Open_ShowsLocalizedText` (mobile Statuszeile „Offen“, `de-DE`) | Offen | — |
| 19 | Tests | Theory `MobileStatusRow_NotShown_ForNonOpenStatus` für `Announced`, `Accounted`, `AlreadyBooked` | Offen | — |
| 20 | Tests | Neue Testklasse gezielt und danach Unit-Suite `FinanceManager.Tests` mit CI-Filter ausführen; keine neuen Fehlschläge (Ausgangszustand 3126 bestanden) | Offen | — |
| 21 | E2E-Tests | Testklasse `StatementDraftEntriesStatusColumnE2ETests` in `FinanceManager.Tests.E2E/Tests/StatementDrafts/` anlegen (`[Collection(PlaywrightCollection.CollectionName)]`, Klassen-Doc-Kommentar) | Offen | — |
| 22 | E2E-Tests | Hilfsmethode `BuildIngCsv(...)` (ING-Layout, vier Umsätze mit eindeutigen Empfängern, einer mit Buchungsdatum in der Zukunft) und `CreateUniqueIban()` | Offen | — |
| 23 | E2E-Tests | Hilfsmethode `CreateDraftWithAllStatusesAsync(...)`: Benutzer/Eigenkontakt/Konto anlegen, CSV hochladen, Kontakt zuordnen (`Accounted`), Batch-Update `AlreadyBooked` | Offen | — |
| 24 | E2E-Tests | API-Vorbedingungsprüfung in `CreateDraftWithAllStatusesAsync` (je Eintrag `Open`, `Announced`, `Accounted`, `AlreadyBooked`; klare Fehlermeldung bei Abweichung) | Offen | — |
| 25 | E2E-Tests | Lokator-Hilfsmethoden `DesktopStatusCell(page, recipient)` (`.card-embedded-list table.fm-table`, letzte Zelle) und `QuickEditStatusCell(page, entryId)` (`#qe_row_{id} td.qe-status`) | Offen | — |
| 26 | E2E-Tests | Theory `EntriesTable_StatusColumn_ShowsLocalizedStatusTexts` (`de-DE`, `en-US`): exakte Statustexte, kein Enum-Name, Kopfzelle „Status“, `muted-row` nur bei bereits gebucht | Offen | — |
| 27 | E2E-Tests | Theory `QuickEdit_StatusColumn_ShowsLocalizedStatusTexts` (`de-DE`, `en-US`): exakte Statustexte in `td.qe-status`, kein Enum-Name, `muted-row` bei bereits gebucht | Offen | — |
| 28 | E2E-Tests | Gezielter E2E-Lauf `--filter-class "FinanceManager.Tests.E2E.StatementDraftEntriesStatusColumnE2ETests"` plus Regressionslauf `StatementDraftQuickEditValueTakeoverE2ETests`; Ergebnis bzw. Grund für Nichtausführbarkeit dokumentieren | Offen | — |
