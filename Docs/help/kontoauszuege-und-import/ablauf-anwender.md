← [Zurück zur Übersicht](index.md)

# Kontoauszüge und Import — Ablauf für Anwender

## Voraussetzungen

Ein Konto muss vorhanden sein. Für Wertpapierimporte sollte das betroffene Wertpapier bereits angelegt sein.

## Schritt-für-Schritt-Anleitung

### 1. Datei importieren

Öffnen Sie den Importbereich und laden Sie eine oder mehrere Dateien hoch.

> **Hinweis:** Beim Massenimport müssen alle Dateien vollständig klassifizierbar sein.

Die Umsatz-CSV-Exporte der Sparkasse („CSV", „camt.052 als CSV" und „MT940 als CSV") können unverändert hochgeladen werden — Format, Bank und Konto werden automatisch erkannt. Es werden nur bereits gebuchte Umsätze übernommen; vorgemerkte Umsätze bleiben unberücksichtigt. Enthält die Datei Umsätze mehrerer Konten, entsteht je Konto ein eigener Entwurf.

Auch die MT940-Textdatei der Sparkasse (SWIFT-Tag-Format, `.TXT`) kann unverändert hochgeladen werden — Format, Bank und Konto werden ebenfalls automatisch erkannt. Alle Tagesblöcke der Datei werden zu einem einzigen Entwurf zusammengeführt; auch hier werden nur gebuchte Umsätze übernommen.

Ebenso kann der camt.052-Export der Sparkasse hochgeladen werden — ein ZIP-Archiv, das je Buchungstag ein XML-Dokument enthält. Das Archiv wird unverändert hochgeladen, ein Entpacken ist nicht erforderlich; Format, Bank und Konto werden automatisch erkannt. Enthält das Archiv Umsätze mehrerer Konten, entsteht je Konto ein eigener Entwurf; auch hier werden nur bereits gebuchte Umsätze übernommen. Lose XML-Dateien und andere ZIP-Archive werden derzeit nicht erkannt.

Wenn eine Datei nicht automatisch zugeordnet werden kann, erscheint der Dialog „Massenimport prüfen". Dort wird jede Datei mit ihrem erkannten Typ und — falls der Import nicht möglich ist — dem Grund dafür angezeigt (z. B. „Der Dateityp konnte nicht erkannt werden."). Sie können Dateien aus dem Import ausschließen oder bei Wertpapierkursdateien das zugehörige Wertpapier auswählen. Die abschließende Sicherheitsfrage „Die Aktion kann nicht rückgängig gemacht werden." erscheint nur, wenn tatsächlich mindestens eine Datei importiert wird.

### 2. Entwurf prüfen

Kontrollieren Sie die vorgeschlagenen Zuordnungen (Kontakt, Sparplan, Wertpapier, Kostenneutralität). Die Ribbon-Aktion „Prüfen" zeigt das Ergebnis in einem Panel unterhalb des Menübands: bei einem fehlerfreien Entwurf „Keine Probleme gefunden.", sonst die Hinweise unter „Es liegen Prüfhinweise vor.". Hinweise zu einzelnen Entwurfszeilen desselben Entwurfs werden direkt an den markierten Zeilen der Liste beziehungsweise auf der Karte der jeweiligen Zeile angezeigt; Hinweise zu einem zugeordneten Split-Entwurf können im Panel mit „Datensatz öffnen" erscheinen.

Muss das Bankkonto eines Entwurfs manuell zugeordnet werden, wählen Sie es möglichst direkt aus der Trefferliste des Kontofeldes. Frei eingetippter Text wird beim Speichern nur übernommen, wenn er eindeutig einem Kontonamen oder einer IBAN entspricht; IBANs dürfen dabei mit oder ohne Leerzeichen eingegeben werden. Bei mehrdeutigem oder nicht passendem Text erscheint „Bitte wählen Sie ein Bankkonto aus der Trefferliste aus. Frei eingegebener Text wird nur übernommen, wenn er eindeutig einem Kontonamen oder einer IBAN entspricht.“

Prüfen Sie außerdem die automatisch ermittelte Postenart in der gleichnamigen Spalte der Eintragsliste. Sie wird aus den Kontierungsregeln des Bankkontos oder — ohne Regeltreffer — aus dem Betragsvorzeichen bestimmt. Die Kontierungsregeln pflegen Sie auf der Karte des Bankkontos über die Ribbon-Aktion „Kontierungsregeln" in der Gruppe „Buchungen", die einen Dialog über dem Karteninhalt öffnet. Weicht die Postenart ab, öffnen Sie die Karte der Entwurfszeile und wählen Sie im Feld „Postenart" die passende Art (Eingang, Ausgang, Zinsen oder Steuer).

> **Hinweis:** Bei Warnungen zuerst die betroffenen Zeilen bearbeiten.
>
> Eine manuell gewählte Postenart ist geschützt: Sie bleibt auch dann erhalten, wenn die Zeile später erneut klassifiziert wird.

Bleibt eine Entwurfszeile wegen mehrerer passender Kontakte ohne Kontakt und „Offen", lösen Sie die Zuordnung manuell auf:

1. Öffnen Sie die Karte der Entwurfszeile.
2. Fokussieren Sie das leere Auswahlfeld „Kontakt". Die Auswahl zeigt die erkannten Kontaktkandidaten statt der allgemeinen Kontaktliste; bei Bedarf können Sie in einer langen Liste scrollen.
3. Nutzen Sie die Zusatzangaben der Trefferzeile — etwa Kontakttyp, „Namens-Treffer", „Alias-Treffer", Kategorie oder Beschreibung — und wählen Sie den zutreffenden Kontakt.
4. Speichern Sie die Entwurfszeile. Danach ist sie „Kontiert".

> **Hinweis:** Sobald Sie im Feld „Kontakt" Text eingeben, wird wieder die normale Kontaktsuche verwendet. Die manuell gewählte Kontaktzuordnung bleibt bei einer späteren Ausführung von „Neu klassifizieren" erhalten.

### 3. Aufteilung (Split) zuordnen

Sofern die Zeile einen als Zahlungsvermittler gekennzeichneten Kontakt trägt, können Sie ihr einen anderen Entwurf als Aufteilung (Split) zuordnen — typischerweise die Kreditkartenabrechnung der Abbuchungszeile des Girokontos.

1. Öffnen Sie die Karte der Entwurfszeile und wählen Sie die Ribbon-Aktion „Aufteilungsaufzug zuordnen".
2. Wählen Sie im Auswahl-Overlay den passenden Entwurf aus — angeboten werden offene eigene Entwürfe ohne Bankkontozuordnung oder mit einem Kreditkartenkonto. Der aktuelle Auszug und Auszüge anderer Kontotypen werden nicht angeboten. Bestätigen Sie mit „Zuordnen“.
3. Prüfen Sie anschließend auf der Zeilenkarte die Felder „Zugeordneter Betrag" und „Differenz": Sie zeigen die Summe der zugeordneten Split-Gruppe im Abgleich zum Betrag der Zeile.
4. Über die Ribbon-Aktion „Zugeordneter Kontoauszug" springen Sie zum zugeordneten Entwurf; „Kontoauszugzuordnung entfernen" löst die Zuordnung wieder auf.

> **Hinweis:** Ohne als Zahlungsvermittler gekennzeichneten Kontakt auf der Zeile steht keine Split-Aktion bereit. Weicht die Summe der Split-Gruppe vom Betrag der Zeile ab, warnt die Validierung. Eine bereits anderweitig verwendete Zuordnung kann weiterhin abgelehnt werden, auch wenn der Auszug in der Auswahl erscheint. Wird eine ältere Zuordnung wegen eines unzulässigen Bankkontos beanstandet, entfernen Sie sie über „Kontoauszugzuordnung entfernen“ und wählen Sie einen passenden Auszug. Prüfen Sie danach erneut; der Kontotypfehler verhindert die Buchung auch bei Freigabe von Warnungen.

### 4. Mehrere Zeilen gemeinsam bearbeiten

Aktivieren Sie bei Bedarf den Massenänderungsmodus für die Entwurfszeilen.

- Bearbeiten Sie bestehende editierbare Zeilen direkt in der Tabelle.
- Löschen Sie editierbare Zeilen über die Zeilenaktion. Die Zeile verschwindet sofort aus der Tabelle, wird aber erst beim Speichern tatsächlich gelöscht.
- Erfassen Sie neue Zeilen über die leere Eingabezeile am Tabellenende. Nach einer Eingabe wird automatisch wieder eine neue leere Zeile bereitgestellt.

Speichern Sie die Massenänderung, um Bearbeitungen, Löschungen und neue Zeilen gemeinsam zu übernehmen. Brechen Sie den Massenänderungsmodus ab, um alle noch nicht gespeicherten Änderungen zu verwerfen.

> **Hinweis:** Bereits gebuchte Zeilen können im Massenänderungsmodus nicht gelöscht werden. Angekündigte Zeilen bleiben nicht editierbar, können aber zum Löschen vorgemerkt werden.

### 5. Schnellbearbeitung per Tastatur verwenden

Im Schnellbearbeitungsmodus können Sie den Fokus innerhalb derselben Feldspalte zeilenweise verschieben:

- `Strg + Pfeil hoch` springt zum gleichen Eingabefeld in der unmittelbar vorherigen sichtbaren Zeile.
- `Strg + Pfeil runter` springt zum gleichen Eingabefeld in der unmittelbar nächsten sichtbaren Zeile.

Am Anfang oder Ende der Liste bleibt der Fokus im aktuellen Eingabefeld. Die Tastenkombinationen wirken nur in den Eingabefeldern des Schnellbearbeitungsmodus.

### 6. Mobile Ansicht prüfen

Auf mobilen Geräten erscheinen die Kontoauszugseinträge als Karten. Prüfen Sie dort pro Eintrag:

- Datum und Betrag stehen nebeneinander.
- Bereits gebuchte Einträge sind optisch abgeschwächt.
- Ein abweichender Kontakt wird angezeigt; ohne Kontakt wird stattdessen ein vorhandener Empfänger angezeigt.
- Zugeordnete Sparpläne werden angezeigt.
- Zugeordnete Wertpapiere werden zusammen mit der Buchungsart in Klammern angezeigt.
- Lange Dateinamen und lange Textwerte brechen innerhalb der Karte um.

### 7. Einträge exportieren

Öffnen Sie in der Detailansicht eines Kontoauszugs die Ribbon-Gruppe „Export" und wählen Sie „CSV exportieren" oder „Excel exportieren". Der Download startet direkt im Browser; die Datei enthält alle Einträge des Entwurfs in der Reihenfolge des Auszugs.

> **Hinweis:** Haben Sie in der Eintragsliste eine Suche oder einen Datumsbereich gesetzt, werden nur die gefilterten Zeilen exportiert. Der Export enthält grundsätzlich auch bereits gebuchte und angekündigte Zeilen sowie den Verarbeitungsstatus und die zugeordneten Kontakte, Sparpläne und Wertpapiere als lesbare Namen. Bei sehr großen Entwürfen kann der Server den Export wegen einer Mengenbeschränkung ablehnen.

### 8. Verbuchen

Starten Sie die Verbuchung für den gesamten Entwurf oder einzelne Zeilen. Während der Aktion zeigt das Menüband „Buchung läuft" mit Ladesymbol und sperrt eine erneute Auslösung.

- Nach der Buchung des gesamten Entwurfs öffnet die Anwendung den nächsten offenen Entwurf desselben Uploads; ist keiner mehr vorhanden, kehrt sie zurück.
- Nach der Buchung einer einzelnen Zeile öffnet sie bevorzugt die nächste offene Zeile, sonst die nächste oder vorherige vorhandene Zeile; ohne weitere Zeile kehrt sie zurück.
- Angekündigte Zeilen bleiben ausgeschlossen, bis die Bank sie ausgeführt hat. Ein als Aufteilung zugeordneter Kind-Entwurf wird nicht direkt, sondern zusammen mit dem zugeordneten Posten gebucht.
- Erscheint ein Prüfpanel mit Warnungen, entscheiden Sie bewusst: „Schließen" lässt alles unverändert; „Fortfahren" gibt die Warnungen frei und wiederholt die Buchung. Bei Fehlern steht kein „Fortfahren" zur Verfügung.
- Erscheint „Eine Buchung läuft bereits. Warten Sie deren Abschluss ab und wiederholen Sie die Aktion erst danach.“, wurde keine Teilbuchung ausgeführt. Warten Sie den Abschluss ab und starten Sie die Aktion erneut. „Die Buchung wurde bereits verarbeitet und kann nicht erneut ausgelöst werden.“ bedeutet dagegen, dass der Vorgang bereits verarbeitet ist und nicht wiederholt werden darf.

## Ergebnis

Die importierten Zeilen werden als reguläre Buchungen im Konto und in den abhängigen Auswertungen sichtbar. Kontosalden und Auswertungssummen werden gemeinsam mit den Buchungen fortgeschrieben; bei einem abgebrochenen Buchungsversuch bleiben sie ebenfalls gemeinsam unverändert.
