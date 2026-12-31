# Bestandsaufnahme: openQuantity-Stornokorrektur (Schritt 5, #734)

Detaildokumente:

- [inventory/implementierung.md](inventory/implementierung.md) — bestehende Resolver-, FIFO-, Positions-, Diagnose-, API- und MCP-Pfade
- [inventory/tests.md](inventory/tests.md) — Testbestand, obsolete #740-Erwartungen, Baseline und CI-Gates

## Kernfakten

1. Die kanonische Zielsemantik ist in `Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md` Kapitel 1 bis 8 vollständig definiert. Kapitel 9 beschreibt ausdrücklich die implementierte #740-Baseline und ihre Abweichungen; Kapitel 11 ordnet die Korrektur dieser Abweichungen #734 zu.
2. `SecurityService.OpenQuantity` ist heute ein eigener storno-blind SQL-Pfad und wertet negative Buy-Mengen betragsmäßig positiv. Das reproduziert exakt den #734-Fehler „doppelt gezählte Stornomenge“.
3. Der gemeinsame Lade- und Filterpfad existiert bereits als `IEffectiveSecurityTransactionService` + `SecurityReversalResolver` und wird von Depotbericht und Einzelwertpapieranalyse verwendet. Er muss deshalb nicht neu erfunden, sondern kanonisch korrigiert und zusätzlich im `SecurityService` verwendet werden.
4. Der bestehende Resolver implementiert noch nicht die Zielsemantik: Er schließt Reste aus, matcht unverknüpfte negative Buy-Mengen, trimmt Käufe über Kontrollsalden und eliminiert anomale Paare nicht. Diese Teile sind durch die Referenzdefinition ausdrücklich verboten.
5. Negative Buy-Mengen legen im FIFO bereits keine Lots an. Die Positionsmenge wird jedoch teils als Summe offener Lots ausgegeben und stichtagsbezogen auf mindestens null geklemmt; beides weicht von der kanonischen Nettomenge ab.
6. Die kompakte Diagnose aus #740 existiert bereits und kann die geforderte Sichtbarkeit tragen. Ihre Texte/XML-Beschreibungen müssen von „ausgeschlossen/teilweise eingerechnet“ auf „wirksamer inkonsistenter Rest“ bzw. „anomal eliminiertes Paar“ korrigiert werden.
7. API und MCP verwenden bereits denselben `SecurityDto.OpenQuantity`; nach der SecurityService-Korrektur stimmen sie überein. Die UI-Renditeanalyse muss über `TotalSharesHeld` denselben kanonischen Positionswert erhalten.
8. Die Archivierungsprüfung muss eine negative, von null verschiedene Inkonsistenzmenge nicht als „keine Position“ behandeln; die Prüfung ist von `> 0` auf `!= 0` zu korrigieren.
9. Keine neue Enum-Werte sind zwingend erkennbar; die bestehenden `SecurityDataInconsistencyKind`-Kategorien reichen für die kanonische Unterscheidung aus. Falls sich das im Plan ändert, ist `EnumCoverageTests` Pflicht.
10. Baseline: Build erfolgreich; regulärer Unit-Testbestand vor Änderung 4317/4317 grün. Integrations- und E2E-Baselines sind separat abzuschließen und in `test-results.md` ehrlich zu dokumentieren.

## Arbeitshypothese für die Umsetzung

- `SecurityReversalResolver` auf eine strukturreine Paarauflösung vereinfachen: nur isolierte, vollständig bidirektionale Paare eliminieren; Reste wirksam lassen und diagnostisch markieren; Matching-, Ausschluss- und Trim-Maschinerie entfernen.
- `SecurityService` mit `IEffectiveSecurityTransactionService` verbinden und `OpenQuantity` als kanonische Positionsmenge über dieselbe wirksame Basis berechnen.
- `FifoCostBasisCalculator.TotalSharesHeld` als kanonische Positionsmenge (Nettomenge mit Phantompositionsregel) statt Lotsumme ausgeben; Lots und Kostenbasis unverändert lassen.
- `SecurityValuationHelper.SharesHeldOnDate` ohne negative Klemme und mit derselben Phantompositionsregel implementieren.
- Alte Tests nicht kosmetisch reparieren, sondern gegen die kanonische Beispielmatrix und die benannten Consumer-Beweise neu ausrichten.
