# Testergebnisse – Schritt 1 (Ansicht-Gruppe auf Übersichtslisten)

## Ergebnis

**Status:** Keine Fehler

## Automatisierte Tests

- `dotnet build FinanceManager.Web` — 0 Fehler.
- `dotnet test FinanceManager.Tests --filter "FullyQualifiedName~ViewModel|FullyQualifiedName~Ribbon"` — 488/488 bestanden (inkl. umgeschriebener `UsersViewModelTests.GetRibbon_ShouldComposeGroups_ByState`, erweiterter `RibbonConfigTests`, `SavingsPlanCategoriesViewModelTests`, `McpAccessListNewActionTests`, `SavingsPlansViewModelTests`, `SecuritiesListViewModelTests`).
- `dotnet build FinanceManager.Tests.E2E` — 0 Fehler.
- E2E (Playwright, lokale Lane, Browser installiert):
  - `ListViewRibbonPlaywrightTests` — 1/1 bestanden (~16 s): `list/securities` — ClearSearch deaktiviert ohne Suchbegriff, aktiv mit Begriff, Reload erhält Begriff, ClearSearch leert + lädt neu.
  - `RibbonGroupOrderPlaywrightTests` — 8/8 bestanden (~25 s, inkl. umgeschriebener `UsersList_RendersManageThenViewGroup`).

## Reale End-to-End-Abnahme

Die geplanten E2E-Szenarien wurden real gegen die selbst-gehostete Anwendung (`PlaywrightWebAppFixture`, SQLite, echter Browser) durchgespielt und bestanden — Happy Path: Übersicht öffnen → Suchbegriff eingeben → „Suche zurücksetzen" aktiviert → „Neu laden" behält Begriff → „Suche zurücksetzen" leert Feld und lädt ungefilterte Liste. Abgedeckt durch `ListViewRibbonPlaywrightTests` (visuell belegt durch die drei Abnahme-Screenshots) und `RibbonGroupOrderPlaywrightTests`.

## Sichtprüfung der Abnahme-Screenshots

Drei Screenshots (`FinanceManager.Tests.E2E/bin/Debug/net10.0/acceptance-shots/s1-securities-view-ribbon-{unfiltered,filtered,cleared}.png`) einzeln geöffnet und geprüft:

1. `unfiltered`: Ansicht-Gruppe mit „Neu laden" (groß) und „Suche zurücksetzen" (sichtbar deaktiviert, kein Suchbegriff); Gruppen Verwalten/Ansicht/Berichte sauber getrennt; keine abgeschnittenen Texte/Icons.
2. `filtered`: Suchbegriff „alphasec" eingetragen, Liste auf 1 Treffer gefiltert, „Suche zurücksetzen" aktiviert dargestellt.
3. `cleared`: Suchfeld wieder leer, beide Einträge zurück, „Suche zurücksetzen" wieder deaktiviert.

Keine Layout-Defekte festgestellt (kein Überstand über Container/Gruppenränder, keine abgeschnittenen Texte oder Icons, Lesbarkeit gegeben).

## Fehlgeschlagene Tests

Keine.
