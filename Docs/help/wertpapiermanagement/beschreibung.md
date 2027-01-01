← [Zurück zur Übersicht](index.md)

# Wertpapiermanagement — Beschreibung

## Zweck

Der Bereich verwaltet Wertpapierstammdaten, Kurszeitreihen und Performance-Auswertungen inklusive Benchmark-Vergleich.

## Funktionsweise

Wertpapiere und Kategorien werden in der Wertpapierverwaltung gepflegt. Kurse können abgerufen, importiert und nachbefüllt werden. Die Analyse zeigt Zusammenfassungen, Renditekennzahlen, Zahlungsflüsse und Benchmark-Vergleiche.

AlphaVantage-Kursabrufe verwenden den im Benutzerprofil gespeicherten API Key.
Ist kein persoenlicher Key vorhanden, kann ein von einem Administrator
freigegebener Key als Fallback genutzt werden. Gespeicherte Keys liegen in der
Datenbank verschluesselt vor und werden nur unmittelbar fuer den externen
AlphaVantage-Aufruf entschluesselt.

Die Wertpapierkarte zeigt unterhalb der Box „Gesamtrendite" das Statistikfeld
**Goldenes Kreuz** (siehe [Statistikfeld „Goldenes Kreuz"](goldenes-kreuz.md)):
Es vergleicht den 50-Tage- mit dem 200-Tage-Kursdurchschnitt und erscheint nur,
wenn der kurzfristige Durchschnitt den langfristigen überschritten hat oder
sich ihm bis auf 3 % angenähert hat. Über ein Info-Symbol öffnet sich – wie bei
den Rendite-Kennzahlen – ein Seitenpanel mit Bedeutung, Kreuzungsdatum,
Einstiegsszenarien, Retest-Analyse und Trendstruktur. Erreicht ein Wertpapier
die Phase „Nähert sich" oder „Erreicht", wird einmal pro Zyklus ein Hinweis auf
der Startseite erzeugt; dieser lässt sich in den Benachrichtigungseinstellungen
abschalten.

Auf der Wertpapierkarte führt die Aktion „Kategorie" in der Ribbon-Gruppe
„Verknüpfte Informationen" — sie steht dort an erster Stelle vor „Buchungen",
„Anhänge" und „Kurse" — direkt zur Karte der zugeordneten Wertpapierkategorie.
Die Aktion folgt dabei der aktuell im Feld „Kategorie" eingestellten Auswahl,
auch wenn diese gerade erst geändert und noch nicht gespeichert wurde. Ohne
zugeordnete Kategorie sowie bei einem neuen, noch nicht gespeicherten
Wertpapier ist die Aktion deaktiviert.

Zusätzlich zur Performance-Ansicht je einzelnem Wertpapier gibt es den
**Depot-Analysebericht**: eine konsolidierte Auswertung über alle Wertpapiere
eines Benutzers hinweg. Der Bericht wird über den Ribbon-Button
"Depot-Bericht" (Gruppe "Berichte") auf der Wertpapierübersicht
(`/list/securities`) aufgerufen und öffnet die Seite
`/portfolio/analysis-report`. Er zeigt die aggregierten Kennzahlen des
Gesamtdepots in visuell aufbereiteten Kacheln ("Tiles") — mit Diagrammen
(Ring- und Balkendiagramme) statt reiner Zahlenlisten. Viele Kennzahlen bieten
zusätzlich über ein Info-Symbol eine Erklärung als Overlay-Panel an, z. B.
listet die Erklärung zum Gesamtmarktwert die zugrunde liegenden
Einzelpositionen samt Marktwert auf:

- **Depotstruktur** — Gesamtmarktwert, investiertes Kapital, unrealisierte
  Gewinne/Verluste, Asset Allocation nach Kategorie, regionale Verteilung,
  Sektorverteilung sowie die Top-10-Positionen nach Marktwert.
- **Performance** — Zeitgewichtete Rendite (Modified Dietz, verkettet über
  alle Jahre) seit dem ersten Wertpapiergeschäft, Jahr-zu-Datum-Rendite sowie
  jährliche Renditen.
- **Cashflow** — Netto-Einzahlungen, Netto-Dividenden (Dividenden abzüglich
  aller im laufenden Jahr gebuchten Steuern) und realisierte
  Gewinne/Verluste des laufenden Jahres sowie die aktuelle
  Liquiditätsquote. Die Liquiditätsquote setzt den aktuellen Saldo der aus
  Wertpapier-Buchungsgruppen abgeleiteten Verrechnungskonten ins Verhältnis
  zu Depot-Marktwert plus diesem Cash-Bestand. Das Info-Panel der Kennzahl
  zeigt Bedeutung und Herleitung mit den aktuell berechneten Werten. Bei
  negativem Cash-Bestand, fehlendem Marktwert oder nicht positivem Nenner
  wird keine Quote berechnet und `n/a` angezeigt.
- **Depotentwicklung Jahreswechsel** — ein kombiniertes Diagramm mit
  einer Linie für den Depotwert zum Jahresende und Balken für die
  vereinnahmten Netto-Dividenden je Kalenderjahr, darunter eine
  Jahrestabelle mit den Spalten Jahreswechsel, Depotwert, Veränderung
  (absolut und prozentual zum Vorjahr), Netto-Dividende und Rendite.
  Zwei Auswahlfelder steuern die Anzeige: Über "Zeitraum"
  lässt sich die Historie auf "Gesamte Historie", "Letzte 5 Jahre" oder
  "Letzte 10 Jahre" eingrenzen; über "Rendite-Basis" wird zwischen
  "Jahresanfangswert" und "Eingezahltes Kapital (Yield on Cost)"
  gewählt. Im Modus "Eingezahltes Kapital" zeigt die Kachel ein
  Balkendiagramm mit je zwei Balken pro Jahr (Ein-/Auszahlungen und
  Dividenden) und eine reduzierte Tabelle mit der Summe der
  Ein-/Auszahlungen bis zum jeweiligen Jahr, der Netto-Dividende und der
  Rendite auf das eingezahlte Kapital. Beide Umschaltungen wirken
  sofort, ohne die Seite neu zu laden; die Auswahl von Zeitraum und
  Rendite-Basis wird im LocalStorage des Browsers gespeichert und beim
  nächsten Aufruf wiederhergestellt. Eine Fußnote erläutert die jeweils
  verwendete Berechnungsgrundlage; das laufende, noch nicht
  abgeschlossene Jahr ist mit "*" markiert. Reicht die Kachelbreite
  nicht aus (unter ~560 px, z. B. auf schmalen Bildschirmen), reduziert
  sich die Jahrestabelle automatisch auf vier Spalten — Jahr,
  Dividende/Depotwert, Veränderung €/% und Rendite —, ohne dass
  horizontal gescrollt werden muss oder kann.
- **Risikoanalyse** — als Kachel bereits vorhanden, die eigentlichen
  Kennzahlen (Volatilität, Max. Drawdown, Sharpe Ratio, Beta, Value at Risk)
  sind für eine spätere Phase vorgesehen und werden aktuell nicht berechnet
  (Kachel zeigt einen entsprechenden Hinweis).

Alle positionsübergreifenden Marktwerte des Depot-Analyseberichts werden in
EUR ausgewiesen. Die Umrechnung erfolgt positionsweise vor jeder Aggregation:
Der letzte bekannte Wertpapierkurs in der Heimatwährung wird mit dem Bestand
multipliziert und anschließend durch den zum Stichtag verwendbaren FX-Kurs
(`RatePerEur`, Fremdwährungseinheiten je 1 EUR) geteilt. Historische Werte der
Performance- und Depotentwicklungsberechnung verwenden analog den jeweiligen
historischen Stichtag. Fehlt der exakte Kurs, darf nur ein älterer Ersatzkurs
verwendet werden; Kursdatum, Quelle und Alter werden sichtbar ausgewiesen. Ein
stiller 1:1-Fallback findet nicht statt. Gibt es für eine Währung aktuell gar
keinen verwendbaren Kurs, wird die betroffene Position aus den
EUR-Marktwert-Aggregaten ausgenommen und der Bericht als unvollständig
gekennzeichnet. Buchungsbeträge (Käufe, Verkäufe, Dividenden, Gebühren,
Steuern, FIFO-Kosten und realisierte Ergebnisse) werden nicht erneut
umgerechnet, weil sie bereits als EUR-Abrechnungs- oder Kontobeträge
gespeichert sind.

Oberhalb der Kacheln zeigt der Bericht die **FX-Bewertungsqualität** an. Der
Hinweis nennt unvollständige Bewertungen und macht in aufklappbaren Details je
Position Währung, Wertpapierkursdatum, nativen Wert, verwendeten FX-Kurs,
EUR-Wert und Status sichtbar. Eine zweite Tabelle listet die verwendeten
FX-Kurse je Stichtag mit Quelle, Kursdatum und Alter; stichtagsgenaue,
Ersatz-, manuelle und fehlende Kurse sind unterscheidbar.

Für Währungen ohne objektiven Referenzkurs bietet die Berichtsseite das Panel
**Manuelle FX-Kurse**. Dort kann ein benutzerbezogener Kurs je Währung und
Datum als Fremdwährungseinheiten je 1 EUR gespeichert werden; ein vorhandener
Eintrag mit demselben Schlüssel wird korrigiert. Manuelle Kurse werden nur als
Fallback verwendet, wenn kein verwendbarer objektiver Referenzkurs am oder vor
dem Stichtag existiert, verändern also den globalen Referenzdatenpool nicht.
Nach dem Speichern wird der eigene Berichts-Cache verworfen und der Bericht
neu geladen. Manuelle Kurse sind Bestandteil der benutzerbezogenen Sicherung
und Wiederherstellung.

Für die regionale Verteilung und die Sektorverteilung wurden dem Wertpapier
zwei neue optionale Felder hinzugefügt: `Region` und `Sector` (je max. 255
Zeichen). Diese können über die Wertpapier-Bearbeitungsmaske gepflegt werden,
analog zu Beschreibung und Kategorie. Positionen ohne gepflegte Region/Sektor
werden im Bericht unter "Unbekannt" zusammengefasst.

Über den Ribbon-Button "Bearbeiten" auf der Berichtsseite kann jeder Benutzer
festlegen, welche Kacheln sichtbar sind und in welcher Reihenfolge sie
erscheinen (Auf-/Ab-Buttons je Kachel, kein Drag & Drop). Die Konfiguration
wird pro Benutzer gespeichert; beim Speichern wird der Berichts-Cache
verworfen, sodass der Bericht beim nächsten Aufruf mit der neuen Konfiguration
neu berechnet wird. Kacheln, die erst nach dem Speichern einer eigenen
Konfiguration zur Verfügung gekommen sind, werden automatisch am Ende der
Reihenfolge ergänzt und eingeblendet; einmal bewusst ausgeblendete Kacheln
bleiben ausgeblendet.

Der Bericht wird pro Benutzer bis Monatsende zwischengespeichert.
Der Cache wird automatisch verworfen, wenn sich
Wertpapierkurse ändern (Kursimport/-eingabe), eine Wertpapierbuchung
storniert wird oder ein manueller FX-Kurs gespeichert wird. Beim Buchen von
Kontoauszugsentwürfen wird der Cache
ebenfalls verworfen, wenn das betroffene Konto Wertpapierverarbeitung erlaubt
oder beim Buchen Wertpapier-Postings entstehen. Manuell kann der Cache über
den Ribbon-Button "Aktualisieren" oder nach dem Speichern der
Kachel-Konfiguration verworfen werden. Cache-Einträge aus Programmversionen
vor der EUR-Umrechnung werden über eine erhöhte Schemaversion nicht mehr
ausgeliefert.

Vollständig und eindeutig verknüpfte Storno-Paare fließen in keine Kennzahl
des Berichts ein — rechnerisch so, als hätte es die stornierte Buchung nie
gegeben. Unvollständige oder widersprüchliche Storno-Reste werden dagegen
nicht geraten oder ausgeschlossen: Sie bleiben wirksam und werden als
Dateninkonsistenz sichtbar gemacht. Bleibt bei einem Wertpapier trotz
rechnerisch nicht vorhandenem Bestand noch ein Lot offen, liegt eine
Phantomposition vor. In diesen Fällen zeigt der Bericht oberhalb der Kacheln
einen kompakten Hinweis: Eine neutrale Infozeile nennt, wie viele
vollständige Storno-Paare automatisch herausgerechnet wurden; eine Warnung
mit Tabelle listet zusätzlich jedes Wertpapier mit einer verbleibenden
Unklarheit auf (Art, Anzahl betroffener Buchungen, Wirkung, Zeitraum) und verlinkt
direkt auf die jeweilige Wertpapierkarte. Ein Info-Symbol erklärt die
angezeigten Arten im Klartext. Liegt weder eine automatische Bereinigung
noch eine verbleibende Unklarheit vor, erscheint kein Hinweis.

## Beispiele

- Ein Wertpapier wird mit ISIN/WKN, Währung und Kategorie angelegt.
- Historische Kurse werden importiert.
- Für ein Wertpapier wird die Performance-Ansicht über mehrere Tabs aufgerufen.
- Ein Benutzer ohne eigenen AlphaVantage API Key ruft Kurse ueber einen
  freigegebenen Admin-Key ab, ohne dessen Klartext sehen zu koennen.
- Ein Benutzer ruft über den Ribbon-Button "Depot-Bericht" der
  Wertpapierübersicht den Depot-Analysebericht auf und sieht Gesamtmarktwert,
  Asset Allocation und Top-10-Positionen über alle Wertpapiere hinweg.
- Bei einem Wertpapier hat der 50-Tage-Durchschnitt den 200-Tage-Durchschnitt
  überschritten; auf der Wertpapierkarte erscheint die Box „Goldenes Kreuz" mit
  Kreuzungsdatum, und auf der Startseite wird ein Hinweis angezeigt.
- Ein Benutzer blendet in der Bearbeitungsansicht des Depot-Analyseberichts
  die Cashflow-Kachel aus und sortiert die verbleibenden Kacheln neu; nach dem
  Speichern zeigt der Bericht sofort die neue Auswahl und Reihenfolge.
- Ein Benutzer verfolgt in der Kachel „Depotentwicklung Jahreswechsel" den
  Depotwert-Verlauf und die Dividenden der vergangenen Jahre und schaltet
  die Rendite-Basis auf „Eingezahltes Kapital" um, um die
  Ausschüttungsrendite auf seine historischen Anschaffungskosten zu sehen.
- Ein Depot enthält 10 Anteile eines US-Wertpapiers zu je 100 USD; bei einem
  Kurs von 1,25 USD je EUR trägt die Position mit 800 EUR zum Gesamtmarktwert
  bei.
- Für eine nicht providerseitig abrufbare Währung speichert ein Benutzer im
  Depot-Bericht einen manuellen FX-Kurs; nach dem Speichern erscheint die
  zuvor unvollständig markierte Position mit EUR-Wert und der manuellen
  Kursquelle in der FX-Bewertungsqualität.

## Einschränkungen

- Fehlerhafte Kursabfragen markieren das Wertpapier als Preisfehlerzustand.
- Symbol-Uploads und der Kurs-CSV-Import sind auf die Anhang-Größenbegrenzung (standardmäßig 10 MB) beschränkt.
- Renditeberechnungen hängen von vorhandenen Buchungs- und Kursdaten ab.
- AlphaVantage-Abrufe benötigen entweder einen persönlichen API Key oder
  einen durch einen Administrator freigegebenen Key.
- Die Risikoanalyse-Kachel des Depot-Analyseberichts liefert noch keine
  Werte (Volatilität, Max. Drawdown, Sharpe Ratio, Beta und Value at Risk
  werden derzeit nicht berechnet); sie ist als Platzhalter für eine
  spätere Phase angelegt.
- Die Liquiditätsquote ordnet den vollständigen aktuellen Saldo eines
  gefundenen Verrechnungskontos dem Depot zu. Bei gemischt genutzten Konten
  kann die Quote deshalb auch nicht depotbezogene Liquidität enthalten. Ist
  der abgeleitete Cash-Bestand negativ, wird die Quote nicht berechnet, weil
  dies auf unvollständig gepflegte Kontosalden oder eine nicht belastbare
  Cash-Datenbasis hinweisen kann.
- Bei sehr großen Depots (mehr als ca. 1000 Positionen) kann die
  Neuberechnung bei Cache-Miss spürbar dauern, da alle Positionen,
  Buchungen und Kurse pro Aufruf geladen werden.
- Die Goldenes-Kreuz-Analyse benötigt mindestens 200 Kurse; Kreuzungsdatum,
  Einstiegsszenarien, Retest und Trendstruktur nur, wenn die Kreuzung innerhalb
  der zuletzt 600 geladenen Kurse liegt.
- Die Auflistung von Positionen und FIFO-Kauf-Lots im Depot-Analysebericht
  ist auf jeweils 200 Einträge gedeckelt; bei Überschreitung wird dies mit
  einem „und N weitere"-Hinweis angezeigt.
- Der Depotwert in der Kachel „Depotentwicklung Jahreswechsel" umfasst
  ausschließlich den Marktwert der Wertpapierpositionen — der Saldo von
  Verrechnungskonten fließt nur in die Liquiditätsquote der Cashflow-Kachel
  ein.
- Die Auswahl der Auswahlfelder in der Kachel „Depotentwicklung
  Jahreswechsel" (Zeitraum und Rendite-Basis) wird im LocalStorage des
  Browsers gespeichert und beim nächsten Aufruf wiederhergestellt; ein
  geleerter oder blockierter LocalStorage führt zum Standard
  („Gesamte Historie" bzw. „Jahresanfangswert").
- Kann eine Storno-Buchung nicht eindeutig zugeordnet werden (z. B. bei
  älteren, unvollständig verknüpften Buchungen), bleibt sie in der Berechnung
  wirksam statt geraten oder ausgeschlossen zu werden. Dadurch können
  Bestand, investiertes Kapital, Netto-Einzahlungen und realisierter Gewinn
  des betroffenen Wertpapiers bewusst von der beabsichtigten korrigierten
  Buchungslage abweichen; der Hinweis oberhalb der Kacheln macht dies
  sichtbar. Reale Buchungen werden dabei nicht verändert.
- Negative Positionsmengen werden nicht ausgeblendet, sondern als sichtbare
  Buchungsinkonsistenz ausgewiesen. Eine Phantomposition bildet die einzige
  Ausnahme: Sie wird mit Positionsmenge `0` dargestellt.
- Die Diagnose zu eliminierten und wirksam gebliebenen inkonsistenten
  Storno-Buchungen erscheint nur im Depot-Analysebericht, nicht auf der
  Performance-Ansicht des einzelnen Wertpapiers.
- FX-Ersatzkurse dürfen ausschließlich älter sein als der angefragte Stichtag;
  spätere Kurse werden im Bericht nicht rückwirkend verwendet. Für Zeiträume
  vor dem ersten verfügbaren objektiven oder manuellen Kurs bleibt die
  betreffende historische Bewertung unvollständig.
- Manuelle FX-Kurse wirken erst ab ihrem eigenen Datum. Wer historische
  Zeiträume einer nicht abrufbaren Währung vollständig bewerten möchte, muss
  entsprechend frühere manuelle Kurse je Datum erfassen.
- Manuelle FX-Kurse können korrigiert, aber nicht einzeln gelöscht werden;
  sie werden nur beim vollständigen Ersetzen oder Leeren der Benutzerdaten
  entfernt.
