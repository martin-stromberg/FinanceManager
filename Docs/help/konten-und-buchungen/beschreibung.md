← [Zurück zur Übersicht](index.md)

# Konten und Buchungen — Beschreibung

## Zweck

Der Bereich verwaltet Bankkonten und die daraus entstehenden Buchungen. Anwender können Konten pflegen, Buchungen nach Entität abrufen und Exporte erstellen.

## Funktionsweise

Konten werden als Stammdaten gepflegt und bilden die Grundlage für Buchungslisten, Exporte und Auswertungen. Die Bankübersicht zeigt zusätzlich Summen und Verteilungen für die aktuell sichtbaren Konten, darunter Gesamtwert sowie Veränderungen im laufenden Jahr und Monat. Buchungen können nach Konten, Kontakten, Sparplänen und Wertpapieren betrachtet werden. Sammelkonten können zusätzlich mehrere verknüpfte IBANs verwalten, etwa für Sparpläne oder Sparbriefe. Stornierungen erzeugen nachvollziehbare Gegenbuchungen.

Die Stornierung auf der Karte einer Buchung wirkt immer auf die gesamte zusammengehörige Buchungsgruppe: Enthält ein Vorgang neben der Bankbuchung weitere Kontakt-, Sparplan- oder Wertpapierposten, werden alle diese Posten gemeinsam umgekehrt. Die Gegenbuchungen tragen das umgekehrte Vorzeichen und erhalten im Verwendungszweck den erkennbaren Zusatz „REVERSAL“. Die ursprünglichen Posten bleiben als storniert nachvollziehbar und sind mit ihren Gegenbuchungen verknüpft; eine Teilstornierung einzelner Gruppenmitglieder ist nicht möglich.

Auch Wertpapier-, Kontakt- und Sparplanposten, die selbst kein Bankkonto tragen, können direkt geöffnet und storniert werden. Voraussetzung ist, dass dieselbe Buchungsgruppe eine Bankbuchung mit Konto enthält; der zur Abstimmung erzeugte Kontoauszugsentwurf spiegelt diese Bankbuchung. Fehlt eine solche Bankbuchung — typisch ist das bei einer einzeln stehenden Istmeldung eines Sparplans ohne Kontobewegung — wird die Aktion mit einer verständlichen Fehlermeldung abgelehnt und es entsteht keine Buchungsänderung.

Jedes Konto trägt einen von drei Kontotypen: „Girokonto" für Giro-/Kontokorrentkonten, „Sparkonto" für Sparkonten und „Kreditkartenkonto" für das Abrechnungskonto einer Kreditkarte. Der Typ wird bei der Neuanlage gewählt und kann auch nachträglich geändert werden. Wechselt der Typ von oder zu einem Typ mit besonderen Buchungsregeln — aktuell ist das ausschließlich das Kreditkartenkonto — erscheint vor dem Speichern die Sicherheitsabfrage „Kontotyp ändern", die den bisherigen und den neuen Typ beim Namen nennt und die Folgen erklärt; wird ein Kreditkartenkonto gewählt, weist außerdem ein Hinweistext unter dem Feld „Typ" auf die besonderen Buchungsregeln hin. Auszugsentwürfe eines Kreditkartenkontos werden niemals eigenständig gebucht, sondern ausschließlich indirekt als Aufteilung (Split) einer Eltern-Auszugszeile — typischerweise der Abbuchungszeile der Kartenabrechnung auf dem Girokonto (siehe [Kontoauszüge und Import](../kontoauszuege-und-import/beschreibung.md)).

Die Karte eines Bankkontos gliedert sich in drei Bereiche. Links steht das Stammdatenpanel, das die Felder in Zeilen mit ein bis zwei Angaben anordnet (Name und Typ nebeneinander, danach IBAN, Bankkontakt und Sparplanangabe je auf voller Breite sowie die beiden Schalter Wertpapierabwicklung und Sammelkonto); jede Angabe trägt ihr erklärendes Symbol am Anfang des Eingabefeldes selbst und kann einen kurzen Zusatztext unter dem Wert zeigen — beim Bankkontakt ist das die Beschreibung des verknüpften Kontakts. Der aktuelle Saldo ist kein Eingabefeld und erscheint ausschließlich in der Kennzahl-Box. Rechts daneben stehen zwei Info-Boxen:

- Die titellose Kennzahl-Box zeigt den aktuellen Saldo als groß dargestellten Hauptwert, darunter die Veränderung des Buchungssaldos zum Vormonat als Betrag und — wenn vergleichbar — mit Prozentangabe, sowie die Buchungssummen des laufenden und des vergangenen Kalendermonats in einem dunkel hinterlegten Eintragsblock.
- „Symbol" zeigt mittig das Kontobild oder, solange kein Bild gewählt ist, einen Platzhalter. Ein Klick auf das Bild öffnet ein kleines Menü mit den Aktionen „Anzeigen" (vergrößerte Ansicht in einem Dialog), „Bild hochladen" (eigene Bilddatei) und „Standardbild wählen" (Auswahl aus einem festen Katalog mit Motiven wie Bank, Kreditkarte oder Sparschwein).

Darunter liegt das Diagramm „Ergebnisse" in einem eigenen Panel mit Diagrammsymbol im Titel. Es zeigt für jeden der zwölf Monate des Kalenderjahres einen einzelnen Balken mit dem Netto-Buchungsergebnis (Einnahmen minus Ausgaben) des Kontos — ein positives Ergebnis als grüner Balken oberhalb, ein negatives als roter Balken unterhalb der Nulllinie. Ein Mouse-Over auf einen Balken nennt das Datum und die Einzelwerte der Einnahmen und Ausgaben. Unterhalb des Diagramms heben zwei eigenständige Kacheln mit Symbol die Jahressummen der Einnahmen und Ausgaben des gezeigten Kalenderjahres hervor — jeweils mit der prozentualen Veränderung gegenüber dem Vorjahr, sofern Vorjahresdaten vorliegen. Bei einem neuen, noch nicht gespeicherten Konto entfallen die Info-Boxen; auf kleinen Bildschirmen stehen Panel, Info-Boxen und Diagramm untereinander.

Jede Bankbuchung trägt eine Postenart: Eingang, Ausgang, Zinsen oder Steuer. Die Postenart wird beim Import des Kontoauszugs automatisch bestimmt und kann auf der Karte der Entwurfszeile korrigiert werden; sie erscheint in der Postenliste als eigene Spalte.

Über die Ribbon-Aktion „Kontierungsregeln" in der Gruppe „Buchungen" der Bankkonto-Karte lässt sich ein Dialog öffnen, der über dem Karteninhalt liegt und die Kontierungsregeln des Kontos verwaltet — Regeln, mit denen die Postenart automatisch bestimmt wird: Eine Regel verknüpft ein Textfeld (Verwendungszweck oder Buchungsbeschreibung) mit einem Suchtext und einer Ziel-Postenart. Enthält das gewählte Feld den Suchtext, erhält die Buchung die Postenart der Regel. Trifft mehrere Regeln zu, gewinnt die Regel mit der kleinsten Reihenfolge; trifft keine zu, entscheidet das Betragsvorzeichen (negativ = Ausgang, sonst Eingang). Regeln werden in der Tabelle des Dialogs angelegt, bearbeitet und entfernt; die Aktionen je Regelzeile (Bearbeiten, Entfernen) und in der Eingabezeile (Hinzufügen, Speichern, Abbrechen) stehen als Symbolschaltflächen mit Tooltip bereit, und die Eingabetaste im Suchtext-Feld speichert die Regel ebenfalls. Das leere Reihenfolge-Feld hängt eine neue Regel ans Ende. Der Dialog lässt sich über die Schließen-Schaltfläche in der Titelzeile oder einen Klick außerhalb des Dialogs wieder schließen; bei einem neuen, noch nicht gespeicherten Konto ist die Ribbon-Aktion deaktiviert und begründet dies per Tooltip.

Über die Ribbon-Aktion „Postenarten neu bewerten" auf der Bankkonto-Karte lassen sich alle bereits gebuchten Bankbuchungen des Kontos im Hintergrund neu bewerten — zum Beispiel nach dem Anlegen neuer Regeln. Fortschritt und Ergebnis erscheinen im Statusbereich der Karte; die Aktion kann jederzeit wiederholt werden und ändert ausschließlich die Postenart, nie Beträge oder Zuordnungen.

In der Detailansicht einer Buchung bietet die Ribbon-Gruppe „Verknüpfte Informationen“ direkte Sprünge zu den verknüpften Datensätzen: „Konto öffnen“, „Kontakt öffnen“, „Sparplan öffnen“ und „Wertpapier öffnen“ führen zur jeweiligen Detailkarte; von dort bringt die Zurück-Aktion zurück zur Buchung. Ist eine Verknüpfung am Eintrag nicht gesetzt, ist der zugehörige Eintrag deaktiviert. Über „Anhänge“ lässt sich die Anhangsliste der Buchung öffnen und dort Dateien und Links verwalten.

Auf der Bankkonto-Karte führt die Aktion „Bankkontakt" in derselben Gruppe zur Karte des zugeordneten Kontakts. Sie folgt der aktuell im Feld „Bankkontakt" eingestellten Auswahl — einschließlich einer gerade geänderten, noch nicht gespeicherten Auswahl — und ist ohne Bankkontakt sowie bei einem neuen, noch nicht gespeicherten Konto deaktiviert.

## Beispiele

- Ein Girokonto wird angelegt und mit einem Bankkontakt verknüpft.
- Die Bankübersicht zeigt auf einen Blick den Gesamtbestand und die Verteilung nach Kontotyp oder Bankkontakt.
- Ein Sammelkonto bündelt mehrere Unter-IBANs und ordnet importierte Auszüge automatisch zu.
- Eine Kontierungsregel „Verwendungszweck enthält ‚Zins' → Zinsen" ordnet Zinsgutschriften automatisch der Postenart Zinsen zu; eine zweite Regel „Kapitalertragssteuer → Steuer" erkennt Steuerbuchungen.
- Nach dem Anlegen dieser Regeln bewertet die Aktion „Postenarten neu bewerten" alle bereits gebuchten Buchungen des Kontos neu, sodass auch der Altbestand Zinsen und Steuer als Postenart trägt.
- Ein Kreditkartenkonto wird angelegt; seine Abrechnung wird über die Abbuchungszeile des Girokontos als Aufteilung gebucht.
- Ein versehentlich als Sparkonto angelegtes Konto wird nachträglich in ein Girokonto umgewandelt — ohne Sicherheitsabfrage, da beide Typen regelfrei sind; beim Wechsel zu einem Kreditkartenkonto wird die Abfrage bestätigt.
- Auf der Kontokarte wird über „Standardbild wählen" das Motiv „Sparschwein" als Symbol zugeordnet; später wird es über „Bild hochladen" durch ein eigenes Bild ersetzt.
- Für ein Konto wird eine Buchungsliste als CSV exportiert.
- Eine fehlerhafte Buchung wird storniert und als Reversal nachvollziehbar markiert.
- Ein Wertpapierkauf besteht aus einer Bankbuchung, dem Wertpapierposten sowie Gebühren- und Steuerposten. Wird der Wertpapierposten selbst geöffnet und storniert, werden alle zugehörigen Posten gemeinsam umgekehrt.
- Eine einzeln stehende Istmeldung eines Sparplans ohne Kontobewegung kann nicht storniert werden; die Ablehnung wird angezeigt und der Bestand bleibt unverändert.

## Einschränkungen

- Kontobezogene Aktionen sind benutzergebunden.
- Der Kontotyp lässt sich bei Bestandskonten ändern; ein Wechsel von oder zu einem regelgebundenen Typ (Kreditkartenkonto) erfordert eine ausdrückliche Bestätigung — in der Oberfläche über die Sicherheitsabfrage, bei direkten Aufrufen der Schnittstellen (etwa durch KI-Werkzeuge) über ein eigenes Bestätigungsfeld, ohne das die Änderung abgelehnt wird. Bestehende Buchungen und Auszugsentwürfe bleiben beim Wechsel unverändert; die Buchungsregeln des neuen Typs gelten erst für künftige Buchungsvorgänge.
- Das Kontobild kann erst nach dem ersten Speichern festgelegt werden; bei der Neuanlage erscheint die Box „Symbol" nicht.
- Ohne Buchungen im Vormonat zeigt die Kennzahl-Box statt einer Veränderung den Hinweis „Keine Vergleichsdaten"; war das Buchungssaldo des Vormonats null, erscheint die Veränderung ohne Prozentangabe. Fehlende Monatswerte werden mit „–" dargestellt.
- Das Diagramm der Kontokarte zeigt fest die zwölf Monate eines Kalenderjahres; eine Zeitraumauswahl gibt es dort nicht. Im Januar wird automatisch das abgeschlossene Vorjahr gezeigt, damit nicht elf leere Monate entstehen. Monate ohne Buchungen (auch künftige Monate) bleiben als Balken mit dem Wert null sichtbar. Auf schmalen Bildschirmen werden statt eines Scrollbalkens Monate ausgedünnt dargestellt — das volle Jahr bleibt im Ausschnitt.
- Der Vorjahresvergleich an den Jahressummen-Kacheln erscheint nur, wenn Buchungen aus dem Vorjahr vorliegen und deren Summe ungleich null ist.
- Der Standardbild-Katalog ist fest vorgegeben und kann nicht erweitert werden; Standardbilder werden nicht als eigene Anhänge geführt und erscheinen nicht in der Anhangsliste des Kontos.
- Kreditkartenkonten sind von der Sparplan-Verknüpfung ausgeschlossen — verknüpfbar sind ausschließlich Konten vom Typ „Sparkonto" (siehe [Sparpläne](../sparplaene/beschreibung.md)).
- Stornierung ist nur möglich, wenn die Buchung dem angemeldeten Benutzer gehört, noch nicht storniert wurde, selbst keine Gegenbuchung ist und keine Buchung derselben Gruppe bereits storniert wurde.
- Für eine erfolgreiche Stornierung muss die Buchungsgruppe eine Bankbuchung mit Konto enthalten. Buchungsgruppen ohne eine solche Bankbuchung werden vollständig und ohne Teilstorno abgelehnt.
- Die Aktion „Stornieren“ ist bei bereits stornierten Buchungen und bei Gegenbuchungen deaktiviert. Wird dieselbe Buchung gleichzeitig mehrfach storniert, kann nur ein Vorgang erfolgreich sein; der andere wird als bereits storniert abgelehnt.
- Kontierungsregeln gelten nur für Bankkonten und prüfen ausschließlich die Felder Verwendungszweck und Buchungsbeschreibung; eine Regel ist genau „Feld enthält Suchtext" — komplexe Bedingungen wie Platzhalter, Betragsgrenzen oder Kombinationen werden nicht unterstützt.
- Die Postenart einer bereits gebuchten Buchung kann nicht einzeln bearbeitet werden; Änderungen am gebuchten Bestand erfolgen ausschließlich über „Postenarten neu bewerten" am Konto.
- Neue oder geänderte Regeln wirken erst auf künftig klassifizierte Entwurfszeilen; bereits gebuchte Buchungen ändern sich nur über die Neubewertung.
- Im CSV-Export werden Zellwerte, die Tabellenprogramme als Formel interpretieren würden (z. B. führendes `=`, `+`, `-`, `@`), mit einem führenden Apostroph entschärft; der Text bleibt lesbar.
