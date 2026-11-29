# Abnahme – Schritt 1: Einheitliche „Ansicht"-Gruppe auf Übersichtslisten (#594, #595, #596, #598)

**Datum:** 28.11.2026
**Schritt-Branch:** `task/issue-615-…-feature-bundle-schritt-1-ansicht-gruppe-listen`
**Commits:** `b42502ef` (Planung), `f0cc0c4a` (Implementierung)

## Abnahme-Checkliste

- [x] **Planung vollständig geprüft** — `Docs/features/…/plan-check.md`: „Plan vollständig"
- [x] **Implementierung gemäß Plan** — `review.md`: „Vollständig umgesetzt"; alle 5 ViewModels mit Ansicht-Gruppe (Reload + ClearSearch, einheitliche IDs, resx-Labels, Größen, Disabled-Bindung, Sort 30)
- [x] **Code-Review ohne Befunde** — `review-code.md`: „Keine Befunde" (1 niedriger Doku-Befund behoben: CHANGELOG-Wortlaut präzisiert)
- [x] **Usability-Review ohne offene Befunde** — `review-usability.md`: „Keine Befunde" (Icon-Duplikat behoben: ToggleActive → `#check`; `ClearRange()`-Nebeneffekt als dokumentierte Bundle-Entscheidung akzeptiert)
- [x] **Build sauber** — 0 Fehler in `FinanceManager.Web`, `FinanceManager.Tests`, `FinanceManager.Tests.E2E`
- [x] **Unit-Tests grün** — 488/488
- [x] **E2E-Tests grün** — `ListViewRibbonPlaywrightTests` 1/1, `RibbonGroupOrderPlaywrightTests` 8/8
- [x] **UI-Nachweis** — 3 Abnahme-Screenshots sichtgeprüft (`acceptance-shots/s1-securities-view-ribbon-{unfiltered,filtered,cleared}.png`): Gruppe sichtbar, Disabled-/Filter-/Cleared-Verhalten korrekt, kein Layout-Defekt
- [x] **Dokumentation** — `Docs/RELEASE_NOTES.md` (de/en) + `CHANGELOG.md` ergänzt
- [x] **Projektregeln** — resx für neue UI-Texte, keine root-absoluten Pfade, `RazorRootAbsolutePathTests` und Pre-Commit-Hooks grün (inkl. U+FFFD-Guard)

## Bekannte/akzeptierte Punkte

- `ClearSearch` setzt über den generischen `ListPage`-Handler zusätzlich `ClearRange()` zurück — bewusste Bundle-Entscheidung (einheitlicher Mechanismus, gemeinsame IDs/Lösung); wird im Issue-Status-Kommentar dokumentiert.
- `/list/mcp-accesses`: bestehender `Reload` ohne `MobileShortcut` (Plan-Ausschluss, bewusst byte-identisch); in CHANGELOG präzisiert.
- `/list/savings-plans/categories`: Suche filtert serverseitig ohnehin nicht (pre-existing); ClearSearch dort rein kosmetisch, kein Regress.

**Ergebnis:** Schritt 1 **angenommen**.
