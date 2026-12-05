# Übersetzte Anforderung: Status-Spalte der Kontoauszug-Eintragstabelle (Issue #641)

## Fachliche Zusammenfassung

Die Desktop-Ansicht der Eintragstabelle eines Kontoauszugs (StatementDraft) zeigt in der Spalte „Status" den rohen Enum-Namen von `StatementDraftEntryStatus` an (z. B. `AlreadyBooked`). Die Spalte ist auf die bereits vorhandene, lokalisierende Hilfsmethode `BuildStatusText(...)` umzustellen, sodass in der Desktop-Ansicht der lokalisierte Text aus den Ressourcenschlüsseln `EnumType_StatementDraftEntryStatus_*` angezeigt wird. Zusätzlich ist die mobile Kartenansicht hinsichtlich der Status-Zeile für Nicht-`Open`-Werte zu prüfen.

## Fachlicher Scope

- **Verarbeitungseinheit:** Eine Eintragszeile (Posten) eines Kontoauszug-Entwurfs (`StatementDraftEntryItem`) in der Eintragstabelle.
- **Auslösende Ereignisse:** Anzeige der Eintragstabelle (Desktop-Ansicht) eines Kontoauszugs. Kein Nutzereingriff erforderlich.
- **Erwartete Wirkung:** In der Spalte „Status" erscheint für jeden Eintrag der lokalisierte Statustext (de: z. B. „Bereits gebucht"; en: z. B. „Already booked") statt des Enum-Namens. Für alle vier Werte von `StatementDraftEntryStatus` (`Open`, `Announced`, `Accounted`, `AlreadyBooked`) gilt dies.
- **Umgang mit fehlenden Objekten:** Nicht zutreffend. Die Anforderung betrifft ausschließlich die Darstellung vorhandener Statuswerte; es werden keine Objekte erzeugt, aktiviert oder verworfen.
- **Scope-Ausschlüsse:**
  - Keine Änderung an den Statuswerten, deren Ermittlung oder Persistenz.
  - Keine Änderung an der Sortierung der Eintragstabelle (die Sortierung nach Status existiert bereits und bleibt unverändert).
  - Keine Änderung an der Postenart-Spalte oder an anderen Spalten.
  - Keine Änderung an den Ressourcenschlüsseln selbst, sofern die vorhandenen Einträge in `Pages.resx`, `Pages.de.resx` und `Pages.en.resx` ausreichen (Annahme, vom Umsetzungsschritt zu verifizieren).

## Betroffene Klassen und Komponenten

- **Datenmodellklassen:** Keine Änderung erwartet.
- **Logikklassen / Services:** Keine Änderung erwartet.
- **Interfaces:** Keine.
- **Enums:** `StatementDraftEntryStatus` (`FinanceManager.Shared/Dtos/Statements/StatementDraftEntryStatus.cs`), nur lesend verwendet.
- **UI-Komponenten / ViewModels:**
  - `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntriesListViewModel.cs`
    - Desktop-Zelle der Status-Spalte (Zeile 615): `new ListCell(ListCellKind.Text, Text: i.Status.ToString(), Muted: isMuted)`
    - Hilfsmethode `BuildStatusText(...)` (Zeile 742), bisher nur in der mobilen Ansicht genutzt.
    - Mobile Statuszeile in `BuildMobileRows` (Zeile 682), aktuell nur für `StatementDraftEntryStatus.Open`.
  - Referenzmuster: Postenart-Spalte in derselben Datei (Zeile 614, `BuildPostingTypeText(...)`).
- **Ressourcen:** `Pages.resx`, `Pages.de.resx`, `Pages.en.resx` (Schlüssel `EnumType_StatementDraftEntryStatus_*`, bereits vorhanden laut Anforderung).
- **Tests:** Regressionstest, der für alle `StatementDraftEntryStatus`-Werte prüft, dass die Desktop-Zelle den lokalisierten Text statt des Enum-Namens enthält. Ort und Testklasse sind noch festzulegen (Annahme: bestehende ViewModel-Tests für StatementDrafts).

## Implementierungsansatz

- Relevanter Erweiterungspunkt ist die Zellen-Erzeugung in der Methode, die die `ListRecord`-Zellen der Eintragstabelle baut (Zeilen ca. 603–615).
- Die Desktop-Zelle wird analog zur Postenart-Zelle direkt darüber auf `BuildStatusText(i.Status, L)` umgestellt.
- Die bestehende Methode `BuildStatusText` wird wiederverwendet; keine neue Klasse oder Interface notwendig.
- Mobile Ansicht: Die Bedingung `if (item.Status == StatementDraftEntryStatus.Open)` in `BuildMobileRows` ist eine Entscheidung, die vor der Umsetzung zu treffen ist (siehe offene Fragen).
- Abhängigkeiten: `EnumDisplayTexts.GetText` und die Ressourcenschlüssel. Keine bekannten Abhängigkeiten zu weiteren Komponenten.

## Konfiguration

Nicht zutreffend. Die Anforderung verlangt ein festes Anzeigeverhalten und keine Konfigurierbarkeit.

## Offene Fragen

1. Soll die mobile Kartenansicht die Status-Zeile auch für `Announced`, `Accounted` und `AlreadyBooked` anzeigen, oder bleibt die Einschränkung auf `Open` bestehen? Die Anforderung nennt dies als zu prüfen, legt aber keine Entscheidung fest.
2. Soll der Status in der Mobilansicht bei `AlreadyBooked` gedämpft (`Muted`) dargestellt werden, analog zu den übrigen Zellen?
3. Wo soll der Regressionstest angesiedelt werden (bestehende Testklasse für die StatementDraft-ViewModels oder neue Klasse)?
4. Bestätigen, dass für `Accounted` ein lokalisierter Ressourcenschlüssel vorhanden ist (die Anforderung nennt explizit alle vier Statuswerte als vorhanden; dies ist im Umsetzungsschritt zu verifizieren).
