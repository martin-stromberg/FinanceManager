# Usability-Review – Schritt 1: Einheitliche „Ansicht"-Gruppe auf Übersichtslisten

Geprüft aus Sicht einer nicht-technischen Endanwenderin. Bewertet wurden die sichtbaren Wirkungen der Änderungen an den fünf List-ViewModels (`SavingsPlanCategoryListViewModel`, `UserListViewModel`, `McpAccessListViewModel`, `SavingsPlansListViewModel`, `SecuritiesListViewModel`).

## Ergebnis

**Status:** Keine Befunde

> Nachbearbeitung durch den Orchestrierer (28.11.2026): Beide ursprünglich gemeldeten Befunde wurden behandelt — Befund 1 durch Codefix (ToggleActive-Symbol auf `#check` vereinheitlicht), Befund 2 als dokumentierte, akzeptierte Entscheidung (siehe Abschnitt „Behandlung der Befunde"). Damit bleibt keine offene Abweichung.

Die Grundleistung ist gut: Die Gruppe „Ansicht" erscheint auf allen fünf Übersichten einheitlich hinter „Verwalten" (Sort 30; bei den Sparplankategorien hinter „Navigation"/„Verwalten"), mit identischen, verständlichen deutschen und englischen Bezeichnungen („Neu laden", „Suche zurücksetzen") und konsistenten Symbolen (Rundpfeil bzw. Löschkreuz). „Suche zurücksetzen" ist ohne Suchbegriff deaktiviert und wird sofort beim ersten getippten Zeichen aktiv — das Disabled-Verhalten ist schlüssig und nachvollziehbar. „Neu laden" behält den eingegebenen Suchbegriff, „Suche zurücksetzen" leert das Suchfeld und zeigt die volle Liste — grundsätzlich vorhersehbar. Keine internen Kennungen oder IDs in der UI.

## Befunde

- [x] **Doppeltes Symbol in der „Ansicht"-Gruppe der Sparplan-Übersicht:** Auf `/list/savings-plans` verwenden „Neu laden" und der Umschalter „Nur aktive"/„Archiviert" beide dasselbe Rundpfeil-Symbol (`icons/sprite.svg#refresh`). Die zwei direkt nebeneinander liegenden, identisch aussehenden Schaltflächen sind für Anwender nur über die Beschriftung unterscheidbar und leicht zu verwechseln. Auf der Wertpapier-Übersicht nutzt der gleiche Umschalter dagegen ein Häkchen-Symbol — die beiden Schwester-Listen wirken dadurch uneinheitlich.
  Fundstelle: `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlansListViewModel.cs:443` (Reload, `#refresh`) und `:445` (ToggleActive, `#refresh`); Vergleich `FinanceManager.Web/ViewModels/Securities/SecuritiesListViewModel.cs:218` (ToggleActive, `#check`).

- [x] **„Suche zurücksetzen" löscht auf der Sparplan-Übersicht mehr als angekündigt:** Auf `/list/savings-plans` gibt es einen sichtbaren Zeitraum-Filter (Von/Bis). Die generische „Suche zurücksetzen"-Behandlung setzt neben dem Suchbegriff auch diesen Zeitraum-Filter still zurück — die Beschriftung verspricht aber nur das Leeren der Suche. Eine Anwenderin, die bewusst einen Zeitraum gewählt hat, verliert diese Einstellung unerwartet. Auf den übrigen vier Listen ist der Effekt unschädlich, weil dort kein wirksamer Zeitraum-Filter existiert.
  Fundstelle: `FinanceManager.Web/Components/Pages/ListPage.razor:251-259` (`ClearSearch` ruft zusätzlich `ClearRange()`); wirksamer Zeitraumfilter in `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlansListViewModel.cs:161-189` (`MatchesRange`, `AllowRangeFiltering` nicht deaktiviert).

## Behandlung der Befunde

- **Befund 1 (Doppeltes Symbol):** Behoben — `ToggleActive` auf der Sparplan-Übersicht nutzt jetzt `icons/sprite.svg#check` (vereinheitlicht mit der Wertpapier-Übersicht); „Neu laden" bleibt alleiniger Rundpfeil. Kein Test assertiert das Symbol.
- **Befund 2 (`ClearRange()`-Nebeneffekt):** Dokumentiert und akzeptiert — die generische `ClearSearch`-Behandlung in `ListPage.razor` ist ausdrückliches Nicht-Ziel des Schritts (einheitlicher Mechanismus auf allen Listen, bereits in Issue #598 als offener Punkt benannt und mit der Bundle-Entscheidung „gemeinsame IDs/Bezeichnungen/Lösung" beantwortet). Eine listenindividuelle Abweichung würde die verbindliche Einheitslösung unterlaufen. Der Effekt wird im Status-Kommentar des Issues transparent gemacht.

## Hinweise

- Uneinheitliche Begriffswelt im Gesamtprodukt: Auf den Posten-Übersichten (Konto-/Kontakt-/Sparplan-/Wertpapierposten) heißt die vergleichbare Aktion „Suche leeren", auf den nun vereinheitlichten Listen „Suche zurücksetzen". Für die Anwenderin dieselbe Funktion mit zwei verschiedenen Namen — bestehende Divergenz, die durch diesen Schritt nicht entstanden ist, aber erhalten bleibt.
- Auf `/list/mcp-accesses` werden Von/Bis-Datumsfelder angezeigt, obwohl das Laden der Liste den Zeitraum gar nicht auswertet (`McpAccessListViewModel.LoadPageAsync` nutzt `RangeFrom`/`RangeTo` nicht) — ein sichtbares, wirkungsloses Bedienelement. Bestehendes Problem außerhalb dieses Diff-Umfangs, wirkt sich aber auf die Gesamtwahrnehmung der Liste aus.
- Die Auslösung von „Neu laden" auf der KI-Zugänge-Übersicht läuft technisch über einen anderen Pfad als die übrigen Listen (`LoadAsync()` direkt statt UI-Aktion „Reload"); für die Anwenderin ist das Verhalten identisch.
- „Neu laden" ist überall als große, primäre Aktion mit Mobilkurzbefehl ausgeführt, „Suche zurücksetzen" klein daneben — konsistent mit dem Referenzmuster der Kontakt-Übersicht.
