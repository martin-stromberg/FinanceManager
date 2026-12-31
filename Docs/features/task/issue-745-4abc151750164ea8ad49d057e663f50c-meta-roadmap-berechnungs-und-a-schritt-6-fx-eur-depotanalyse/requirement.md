# Anforderung: Depotanalyse positionsweise währungsrichtig in EUR bewerten

## Ausgangslage

Der Depot-Analysebericht aggregiert aktuelle und historische Marktwerte unterschiedlicher Heimatwährungen derzeit unzureichend: Wertpapierkurse werden in der Heimatwährung des jeweiligen Wertpapiers gespeichert, aber positionsübergreifend ohne EUR-Umrechnung summiert. Dadurch sind Struktur, Top-Positionen, Allokationen, Performance, Cashflow-Gegenüberstellung und Depotentwicklung bei Fremdwährungspositionen falsch.

Issue #741 und Schritt 6 des Meta-Projekts #745 verlangen eine verbindliche Korrektur auf Basis der bereits vorhandenen FX-Infrastruktur.

## Fachliche Zielsetzung

Alle positionsübergreifend aggregierten Berichtswerte werden einheitlich in EUR ausgewiesen. Die Umrechnung erfolgt positionsweise vor jeder Aggregation. Nirgends wird still 1:1 über Währungen hinweg summiert.

Die vorhandene Kurskonvention ist verbindlich: `RatePerEur` bedeutet Fremdwährungseinheiten je 1 EUR. Die Umrechnung eines nativen Positionswerts nach EUR erfolgt daher durch Division durch `RatePerEur`. EUR hat Faktor 1. Es wird keine parallele Kursquelle, kein paralleler globaler Cache und keine abweichende Kurskonvention eingeführt.

## Verbindliche Anforderungen

1. **Positionssnapshots** enthalten Währung, verwendeten Wertpapierkurs und dessen Kursdatum.
2. **Aktuelle Marktwerte** sind Schätzungen zum Berichtstag: letzter bekannter Wertpapierkurs multipliziert mit dem Bestand und durch den FX-Kurs am Berichtstag beziehungsweise den letzten verfügbaren FX-Kurs davor nach EUR umgerechnet.
3. **Historische Marktwerte** verwenden analog den Wertpapierkurs und FX-Kurs zum jeweiligen historischen Stichtag beziehungsweise den letzten verfügbaren FX-Kurs davor.
4. **Alle Aggregationen** — Struktur, Top-Positionen, Allokationen, Performance, Cashflow-Gegenüberstellung und Depotentwicklung — arbeiten auf den positionsweise nach EUR umgerechneten Werten.
5. **Buchungsbeträge** (`Posting.Amount`) sind bei Wertpapiergeschäften bereits EUR-Abrechnungs- oder Kontobeträge. Cost-Basis, investiertes Kapital, Cashflows, Dividenden, Gebühren, Steuern und realisierte Gewinne werden nicht erneut umgerechnet.
6. **FX-Kurse werden während einer Berichtsberechnung je Währung und Datum zwischengepuffert**, damit wiederholte Stichtage keine redundanten Auflösungen oder Providerzugriffe verursachen.
7. **Fehlende tagesgenaue FX-Kurse** werden ausschließlich durch ältere Ersatzkurse ersetzt und sichtbar gekennzeichnet. Kursdatum, Quelle und Alter/Staleness müssen erkennbar sein.
8. **Ein stiller 1:1-Fallback und stilles Auslassen sind verboten.**
9. Wenn für eine Währung überhaupt kein verwendbarer Kurs existiert, wird die betroffene Position aus EUR-Summen ausgenommen und der Bericht als unvollständig markiert.
10. **Ergebnisqualität** ist maschinell im DTO und sichtbar in der Benutzeroberfläche auszuweisen — positionsweise oder mindestens berichtsweise. Dazu gehören Ersatzkurse, deren Alter/Staleness, manuelle Kurse und Unvollständigkeitsmarkierungen.
11. Das **Wertpapierkursdatum je Position** ist sichtbar.
12. Der bestehende Depotberichtscache wird für die geänderte Berechnung versioniert oder invalidiert. Die aus #740 erhöhte Schemaversion ist Ausgangsbasis; veraltete 1:1-summierte Cachestände dürfen nicht ausgeliefert werden.
13. Für nicht providerseitig abrufbare Währungen ist eine **manuelle FX-Kurseingabe** vorzusehen. Manuelle Kurse sind benutzerbezogen, persistent, korrigierbar und backup-/restore-fähig. Sie dürfen den globalen Referenzdatenpool nicht verfälschen oder benutzerübergreifend ungeprüft überschreiben.
14. Nach dem Speichern eines manuellen FX-Kurses muss der benutzereigene Berichtscache so behandelt werden, dass die neue Information in der nächsten Berichtsanzeige wirksam werden kann.

## Akzeptanzkriterien und Verifikationen

- Ein definierter Testbestand mit 10 Anteilen à 100 USD und einem Kurs von 1,25 USD je EUR ergibt 800 EUR.
- Gemischte EUR/USD/GBP/CHF-Portfolios entsprechen in automatisierten Tests einer unabhängigen positionsweisen Nachrechnung.
- Transaktionsbeträge werden nicht doppelt umgerechnet.
- Aktuelle und historische Marktwerte werden vor allen Aggregationen positionsweise in EUR umgerechnet.
- Ersatzkurse zeigen Kursdatum, Quelle und Alter/Staleness.
- Positionen ohne jeden verwendbaren Kurs werden aus EUR-Summen ausgenommen und führen zu einer sichtbaren Unvollständigkeitsmarkierung.
- Manuelle FX-Kurse sind persistent und backup-/restore-fähig.
- Die Ergebnisqualität ist im DTO und in der UI sichtbar.
- Ein vor der Korrektur erzeugter Cachestand wird nach der Umstellung nicht mehr ausgeliefert; der Neuberechnungspfad liefert korrigierte EUR-Werte.

## Nicht-Ziele

- Keine allgemein konfigurierbare Berichtswährung.
- Keine Fremdwährungskonten.
- Keine vollständige Mehrwährungs-Buchhaltung.
- Keine zusätzlichen Live-Kursabfragen über den vorhandenen Lazy-Fill-Pfad hinaus und keine zusätzlichen FX-Provider.
- Keine getrennte Ausweisung von FX- und Kurseffekt; dies ist ein Folgeissue.
- Keine Änderung der in Schritt 5/#740 etablierten kanonischen Storno- und Positionsemantik.

## Verbindliche fachliche Entscheidungen aus Issue #741

- Bewertungssemantik: Berichtstagsschätzung mit sichtbarem Wertpapierkursdatum.
- Fehlende tagesgenaue Kurse: älterer Ersatzkurs mit deutlicher Kennzeichnung.
- `Posting.Amount` ist bei Wertpapierbuchungen die Abrechnungs-/Kontowährung EUR.
- Manuelle Kurseingabe ist die Leitplanke für nicht abrufbare Währungen.
- FX-/Kurseffekt-Trennung erfolgt in einem Folgeissue.
