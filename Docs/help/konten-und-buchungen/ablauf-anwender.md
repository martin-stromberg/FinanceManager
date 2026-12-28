← [Zurück zur Übersicht](index.md)

# Konten und Buchungen — Ablauf für Anwender

## Voraussetzungen

Der Anwender ist angemeldet und besitzt ein bestehendes Bankkonto. Für die Vergleichswerte in der Kennzahl-Box und für das Diagramm müssen Buchungen auf dem Konto vorliegen.

## Schritt-für-Schritt-Anleitung

### 1. Kontotyp eines bestehenden Kontos ändern

1. Die Karte des Kontos öffnen (Kontenübersicht → Konto anklicken).
2. Im Stammdatenpanel das Feld „Typ" auf den gewünschten Kontotyp stellen („Girokonto", „Sparkonto" oder „Kreditkartenkonto").
3. „Speichern" im Menüband wählen.
4. Wird von oder zu einem Typ mit besonderen Buchungsregeln gewechselt — aktuell nur das Kreditkartenkonto — erscheint die Sicherheitsabfrage „Kontotyp ändern". Sie nennt den bisherigen und den neuen Typ und erklärt die Folgen; mit „Bestätigen" wird die Änderung gespeichert, mit „Abbrechen" bleibt alles unverändert.
5. Bei allen anderen Typwechseln wird ohne Rückfrage direkt gespeichert.

> **Hinweis:** Der Hinweistext unter dem Feld „Typ" zeigt bereits beim Auswählen an, ob der gewählte Typ besondere Buchungsregeln mit sich bringt. Wer in den Programmeinstellungen unter „Profil" die Option „Bestätigungsdialoge anzeigen" ausgeschaltet hat, speichert ohne Zwischenabfrage — die Änderung gilt dann wie still bestätigt. Beim Wechsel zu einem Kreditkartenkonto lassen sich offene Auszugsentwürfe auf diesem Konto danach nur noch als Aufteilung eines Elterneintrags eines Girokontos buchen; bestehende Buchungen bleiben unverändert.

### 2. Kontobild festlegen oder ändern

1. Die Karte des Kontos öffnen — die Box „Symbol" steht rechts neben dem Stammdatenpanel (nur bei bereits gespeicherten Konten); das Bild liegt mittig in der Box.
2. Auf das Bild bzw. den Platzhalter in der Box klicken — ein Menü mit den Aktionen „Anzeigen", „Bild hochladen" und „Standardbild wählen" öffnet sich. Ein kleines Bearbeiten-Symbol an der Ecke des Bildes und der Hinweis „Symbol bearbeiten — Klick für Optionen" (Tooltip) zeigen an, dass sich hinter dem Bild ein Menü verbirgt.
3. Gewünschte Aktion wählen:
   - „Anzeigen": öffnet das Kontobild vergrößert in einem Dialog (nur sichtbar, wenn bereits ein Bild gesetzt ist).
   - „Bild hochladen": eine eigene Bilddatei auswählen; sie ersetzt das bisherige Bild.
   - „Standardbild wählen": ein Auswahldialog zeigt den festen Katalog der Standardbilder (Bank, Kreditkarte, Sparschwein, Geldbörse, Münzen, Tresor); ein Klick auf ein Motiv übernimmt es sofort als Kontobild.
4. Das Bild erscheint anschließend in der Box, auf der Kontokarte und überall dort, wo das Kontosymbol angezeigt wird.

> **Hinweis:** Für den Upload gelten Bildformate und die übliche Größenbegrenzung von 10 MB. Schlägt der Upload fehl (etwa weil die Datei zu groß ist), erscheint eine Fehlermeldung in der Fehlerzeile der Karte — dann ein anderes oder kleineres Bild wählen.

### 3. Kennzahlen und Diagramm lesen

1. Die titellose Kennzahl-Box zeigt den „Aktuellen Saldo" groß an; darunter steht die Veränderung des Buchungssaldos zum Vormonat („Buchungssaldo … gg. Vormonat") als Betrag und mit Prozentangabe. Die dunkel hinterlegten Zeilen „Buchungssaldo {Monatsname}" listen die Betragssummen (Einnahmen minus Ausgaben) des laufenden und des vergangenen Kalendermonats.
2. Das Diagramm-Panel „Ergebnisse" darunter zeigt für jeden der zwölf Monate des Kalenderjahres einen einzelnen Balken mit dem Netto-Buchungsergebnis: ein positives Ergebnis als grüner Balken oberhalb, ein negatives als roter Balken unterhalb der Nulllinie. Im Januar zeigt das Diagramm das abgeschlossene Vorjahr.
3. Ein Mouse-Over auf einen Balken nennt Datum, Einnahmen und Ausgaben des Monats; unter dem Diagramm stehen die Jahressummen der Einnahmen und Ausgaben als zwei Kacheln mit Symbol — jeweils mit der prozentualen Veränderung gegenüber dem Vorjahr, sofern Vorjahresdaten vorliegen.

> **Hinweis:** Ohne Vergleichsdaten aus dem Vormonat steht in der Box „Keine Vergleichsdaten"; einzelne Monatswerte ohne Buchungen erscheinen als „–". Monate ohne Buchungen zeigen im Diagramm einen Balken mit dem Wert null; auf schmalen Bildschirmen werden weniger Monatsbalken eingeblendet, damit kein Scrollbalken entsteht. Positive und negative Werte sind farblich gekennzeichnet.

### 4. Eine Buchung stornieren

1. Die Karte der gewünschten Buchung öffnen — zum Beispiel aus der Postenliste eines Kontos, Kontakts, Sparplans oder Wertpapiers.
2. Im Menüband in der Gruppe „Aktionen“ die Aktion „Stornieren“ wählen. Die Anwendung prüft nun zuerst, ob diese Buchung storniert werden kann.
3. Kann sie nicht storniert werden, bleibt die Karte geöffnet und eine verständliche Meldung nennt den Grund — etwa dass die Buchung bereits storniert wurde, selbst eine Stornobuchung ist, ein Teil der zusammengehörenden Buchungen bereits storniert wurde oder kein Bankkonto für die Abwicklung vorhanden ist. Es erscheint keine Bestätigungsabfrage, und es entsteht weder eine Gegenbuchung noch ein Teilstorno.
4. Kann die Buchung storniert werden, erscheint bei eingeschalteten Bestätigungsdialogen die Abfrage „Stornierung bestätigen“. Sie erklärt die unwiderrufliche Stornierung und den neu entstehenden offenen Kontoauszug.
5. „Bestätigen“ führt die Stornierung aus. „Abbrechen“, das Schließen-Symbol oder ein Klick neben den Dialog verwirft den Vorgang; die Buchung bleibt dann vollständig unverändert. Ist die persönliche Einstellung „Bestätigungsdialoge anzeigen“ ausgeschaltet, entfällt diese Zwischenabfrage und eine stornierbare Buchung wird sofort storniert.
6. Bei Erfolg öffnet die Anwendung die Karte der erzeugten Gegenbuchung. Die ursprüngliche Buchung und alle weiteren Posten derselben Buchungsgruppe sind storniert; zu jedem Posten existiert eine Gegenbuchung mit umgekehrtem Vorzeichen. Die Karten zeigen die Merkmale „Storniert“ beziehungsweise „Stornobuchung“.
7. Auf dieser Gegenbuchung über „Kontoauszug“ in der Gruppe „Verknüpfte Informationen“ den neu entstandenen offenen Kontoauszug öffnen. Dort kann die ursprüngliche Buchung verworfen oder neu zugeordnet und erneut gebucht werden. Der Entwurf trägt einen lesbaren Storno-Namen aus Buchungsdatum und — wenn vorhanden — Verwendungszweck oder Empfänger.

> **Hinweis:** Endet die bestätigte Stornierung mit „Die Aktion stand in Konflikt mit einer gleichzeitigen Datenbankänderung und kann wiederholt werden.“, wurde der Vorgang vollständig verworfen. Kontosalden, Buchungen und Auswertungssummen bleiben in diesem Fall unverändert; die Stornierung kann nach kurzer Wartezeit erneut gestartet werden. Eine Meldung „bereits storniert“ ist dagegen eine Endlage und kein Grund zur Wiederholung.

Der vollständige Dialogtext lautet:

> Die Buchung und alle dazugehörigen Buchungen werden storniert. Die Stornierung kann nicht rückgängig gemacht werden. Die ursprüngliche Buchung geht aber nicht verloren: Es wird ein offener Kontoauszug für sie erstellt. Dort können Sie sie verwerfen oder neu zuordnen und erneut buchen. Nach der Stornierung gelangen Sie über die Schaltfläche „Kontoauszug“ zu diesem Kontoauszug. Fortfahren?

**Hinweis:** „Stornieren“ bleibt auch bei bereits stornierten Buchungen und bei Gegenbuchungen sichtbar und aktiv; der Klick liefert in diesen Fällen die verständliche Ablehnung. Nur solange noch keine Buchung geladen ist oder bereits eine Prüfung beziehungsweise Stornierung läuft, ist die Aktion vorübergehend gesperrt. Die Schaltfläche „Kontoauszug“ erscheint nur unmittelbar nach der erfolgreichen Stornierung beziehungsweise beim erneuten Laden derselben gültigen Adresse; beim späteren direkten Öffnen der Gegenbuchung ohne diese Angabe ist sie nicht vorhanden. Wertpapier-, Kontakt- und Sparplanposten ohne eigenes Bankkonto können storniert werden, wenn ihre Buchungsgruppe eine Bankbuchung enthält. Eine einzeln stehende Istmeldung eines Sparplans ohne Kontobewegung erfüllt diese Voraussetzung nicht und wird daher abgelehnt.

## Ergebnis

Der Anwender sieht die Kontokarte mit Stammdatenpanel, der titellosen Kennzahl-Box und der Box „Symbol" sowie dem Diagramm „Ergebnisse" mit den Jahressummen-Kacheln; Typwechsel und Bildzuordnung sind gespeichert und wirken überall, wo das Konto auftaucht. Nach einer erfolgreichen Stornierung sind Original- und Gegenbuchungen nachvollziehbar miteinander verknüpft, und die geöffnete Gegenbuchung bietet im unmittelbaren Storno-Übergang die Schaltfläche „Kontoauszug“ zur Nachbearbeitung des offenen Kontoauszugs.

## Barrierefreiheit

- Alle Schaltflächen — Menüeinträge der Symbol-Box, Dialog-Buttons, Katalog-Motive — sind per Tastatur erreichbar.
- Das Menü der Symbol-Box und die Dialoge lassen sich per Klick auf die abgedeckte Fläche bzw. die Schließen-Schaltfläche wieder schließen.
- Die Diagrammbalken tragen beschriftete Alternativtexte mit Datum und Wert, sodass die Werte auch ohne Grafik erfassbar sind.
