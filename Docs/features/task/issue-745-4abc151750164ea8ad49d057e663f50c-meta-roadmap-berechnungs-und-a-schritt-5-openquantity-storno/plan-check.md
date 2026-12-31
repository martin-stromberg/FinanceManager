# Planprüfung: openQuantity-Stornokorrektur

## unbewiesen

- Die in `plan.md` vorgeschlagene Änderung von `FifoCostBasisResult.TotalSharesHeld` von „Summe offener Lots“ auf „kanonische Positionsmenge“ ist noch nicht gegen alle bestehenden Verwendungen verifiziert; sie ist zwar fachlich aus Referenz Kapitel 4.1 abgeleitet, muss aber im Implementierungs- und Code-Review erneut geprüft werden.
- Die exakte Diagnoseklassifikation nicht isolierter Cluster (insbesondere Mischung aus `CounterpartNotLinkedBack` und `CounterpartMismatch`) ist noch nicht implementiert und muss anhand der kanonischen Matrix belegt werden.
- Die E2E-Baseline läuft zum Zeitpunkt dieser Planprüfung noch bzw. ist noch nicht ausgewertet.

## kaputt

- Keine neue Planungslücke als bereits kaputt bekannt.
- Bekannter Ausgangsbestand außerhalb des Planscopes: Der erste nicht-CI-konforme Testversuch mit klassischem `--logger` funktioniert unter Microsoft.Testing.Platform nicht; die späteren Läufe müssen daher die exakte MTP/CI-Syntax verwenden.

## unbekannt

- Ob die lokale IIS-Installation ohne produktive Backupdaten eine fachlich aussagekräftige visuelle Prüfung der kompakten Diagnose erlaubt, ist noch unbekannt und wird in der Testphase entschieden/dokumentiert.
- Ob produktive Storno-Restkonstellationen über die im Issue genannten Paare hinaus weitere Mischformen enthalten, ist nicht Teil der lokalen Implementierungsgewissheit; dafür ist die spätere produktive Verifikation vorgesehen.

## Ergebnis

Der Plan deckt die übersetzte Anforderung vollständig ab und ist zur Implementierung geeignet, sofern die unten genannten Prüfpunkte während der Umsetzung verbindlich beachtet werden.

## Prüfung gegen die Anforderung

| Anforderung | Planabdeckung | Bewertung |
|---|---|---|
| Gemeinsamer Transaktionspfad statt Ad-hoc-SQL in `SecurityService` | Arbeitspaket 3 | Erfüllt |
| Vollständige Paare nur aufgrund isolierter bidirektionaler Struktur eliminieren | Arbeitspaket 1 | Erfüllt |
| Anomale vollständige Paare eliminieren und zusätzlich diagnostizieren | Arbeitspaket 1 + Tests | Erfüllt |
| Reste wirksam, nicht geraten/getrimmt/ausgeschlossen | Arbeitspaket 1 + Matrixtests | Erfüllt |
| Unverknüpfte negative Buy-Mengen als negative Mengenbeiträge | Arbeitspaket 1/2 + Tests | Erfüllt |
| Sell-Vorzeichen als eigene Kompatibilitätsregel | Arbeitspaket 2 | Erfüllt |
| Aktuelle und stichtagsbezogene Berechnungen mit gleicher Semantik | Arbeitspaket 2 + Stichtagstests | Erfüllt, Implementierung muss Phantomregel wirklich teilen |
| Negative Nettopositionen nicht klemmen | Arbeitspaket 2 + Tests | Erfüllt |
| Phantompositionsregel | Arbeitspaket 2 + Tests | Erfüllt |
| Gebühren/Steuern-Gruppenregel | Arbeitspaket 1 + Tests | Erfüllt |
| Kompakte bestehende Diagnose statt neuer Anwendung | Arbeitspaket 4 | Erfüllt |
| UI/API/MCP-Konsistenz | Arbeitspakete 2/3/5 | Erfüllt; Beweis über ReturnSummary/SecurityDto/MCP erforderlich |
| Archivierung, Statistik, Marktwert, `valueEur`, Positionsfilter quergeprüft | Arbeitspaket 5 | Erfüllt als Testpflicht |
| Kein #738, keine #740-Neuimplementierung | Scope/Arbeitspakete | Erfüllt; Resolverkorrektur ist zwingend gemeinsame Basiskorrektur, keine Report-Neuimplementierung |
| Entblockung von #734 dokumentieren ohne Blockeränderung | Arbeitspaket 6 | Erfüllt, genaue Form noch offen |

## Prüfung des Testbedarfs

Der Plan enthält ausreichenden Testbedarf für:

1. kanonische Beispielmatrix,
2. Paar-/Rest-/Clustersemantik,
3. negative Nettoposition und Phantomposition,
4. Stichtagsgleichheit,
5. SecurityService/OpenQuantity und Archivierung,
6. Portfolio-/Einzelanalyse-Pipeline,
7. MCP-Statistik und EUR-Bewertung,
8. UI-Diagnosetexte über Komponententests,
9. CI-Static-Gates und MTP-konforme Testausführung.

Kritische Ergänzung für die Implementierung: Bei der SecurityService-Einführung muss ein Test die gebündelte `ListAsync`-Berechnung mit mindestens zwei Wertpapieren prüfen, damit keine Vermischung oder N+1-/Missing-Key-Fehlinterpretation entsteht.

## Betriebsvertrag-Prüfung

Die Pflichtstufenbewertung ist nachvollziehbar: Es entsteht kein neuer Dienst, keine Hintergrundkette und keine eigene Wiederanlaufverantwortung. Stufe 3 ist daher vertretbar. Die Abnahme muss trotzdem eine Stabilitätsbilanz, Umgebungs-Snapshot-Referenz und ehrliche `unbewiesen`/`kaputt`/`unbekannt`-Abschnitte enthalten.

## Empfohlene Planpräzisierungen

1. Vor Implementierung in den Tests ausdrücklich festhalten, dass `TotalSharesHeld` künftig Positionsmenge und nicht Lotsumme ist; die Lotsumme bleibt nur über `RemainingLots` beobachtbar.
2. In den Resolver-Tests die kanonische Beispielmatrix nummerieren oder eindeutig benennen, damit Review und spätere Produktverifikation sie der Referenz zuordnen können.
3. Bei der Diagnoseklärung darauf achten, dass anomale eliminierte Paare sowohl in `EliminatedPairCounts` als auch in `Inconsistencies` erscheinen; das ist kein doppelter fachlicher Befund, sondern die geforderte Unterscheidung nach Kapitel 7.
