← [Zurück zur Übersicht](index.md)

# Kontoauszüge und Import — Fehlerbehebung

## Entwurfszeile bleibt offen, obwohl der Empfänger bekannt ist

**Symptom:** Die Klassifizierung ordnet keinen Kontakt zu; die Entwurfszeile bleibt im Status „Offen", obwohl Empfänger oder — bei Zahlungsvermittlern — der Verwendungszweck zu vorhandenen Kontakten passen.

**Ursache:** Mehrere Kontakte oder Alias-Muster treffen gleichermaßen zu. In diesem Fall trifft die automatische Klassifizierung bewusst keine Auswahl und legt auch keinen neuen bekannten Kontakt automatisch an. Eine zuvor automatisch gesetzte, nicht eindeutige Kontaktzuordnung kann bei einer erneuten Klassifizierung entfernt worden sein.

**Lösung:**
1. Öffnen Sie die Karte der Entwurfszeile.
2. Fokussieren Sie das leere Feld „Kontakt". Die Auswahl zeigt die aktuell zutreffenden Kontaktkandidaten mit ihren Unterscheidungsangaben.
3. Wählen Sie den zutreffenden Kontakt und speichern Sie die Zeile.

> **Hinweis:** Erscheinen keine Kandidaten, liegt keine aktuelle Mehrdeutigkeit mehr vor — etwa weil Kontakt-Stammdaten oder Alias-Muster geändert wurden. Nutzen Sie dann die normale Kontaktsuche. Eine bewusst ausgewählte Kontaktzuordnung bleibt bei späterer erneuter Klassifizierung erhalten.

## Export wird mit „Export limit exceeded" abgelehnt

**Symptom:** Der Export der Entwurfszeilen endet mit HTTP 400 und der Meldung „Export limit exceeded".

**Ursache:** Der Entwurf enthält (nach den aktiven Filtern) mehr Einträge, als das serverseitige Zeilenlimit `Exports:MaxRows` (Standard 50.000) erlaubt.

**Lösung:**
1. Grenzen Sie den Export über die Such- und Datumsfilter der Eintragsliste ein.
2. Alternativ kann ein Administrator den Konfigurationsschlüssel `Exports:MaxRows` erhöhen.

## Export schlägt mit „Invalid format" fehl

**Symptom:** Der Export-Endpunkt `GET /api/statement-drafts/{draftId}/export` antwortet mit HTTP 400 „Invalid format".

**Ursache:** Der Query-Parameter `format` enthält einen anderen Wert als `csv` oder `xlsx`.

**Lösung:**
1. Den Parameter `format` auf `csv` oder `xlsx` setzen — oder weglassen, dann gilt `csv` als Standard.

> **Hinweis:** Der Fehler tritt nur bei direkten API-Aufrufen auf; die Ribbon-Aktionen „CSV exportieren" und „Excel exportieren" setzen stets gültige Formate.

## Alte Kontoauszugzuordnung verhindert die Buchung

**Symptom:** Beim Prüfen wird gemeldet, dass der zugeordnete Kontoauszug nur ohne Bankkonto oder mit einem Kreditkartenkonto verwendet werden darf. Die Buchung bleibt gesperrt.

**Ursache:** Der zugeordnete Auszug, ein verschachtelter Auszug oder ein mitverarbeiteter Auszug derselben Gruppe trägt ein unzulässiges Konto. Dies wird auch für ältere Zuordnungen erneut geprüft.

**Lösung:**

1. Öffnen Sie die betroffene Entwurfszeile und bei Bedarf den „Zugeordneten Kontoauszug“.
2. Entfernen Sie die unzulässige Zuordnung über „Kontoauszugzuordnung entfernen“.
3. Wählen Sie über „Aufteilungsaufzug zuordnen“ einen passenden Auszug ohne Bankkonto oder mit Kreditkartenkonto.
4. Prüfen Sie den übergeordneten Kontoauszug erneut. Die Freigabe von Warnungen hebt diese Buchungssperre nicht auf.

Eine Auswahl kann zwischen Anzeige und Zuordnung unzulässig werden; öffnen Sie die Auswahl dann erneut. Bereits anderweitig verknüpfte Auszüge können angezeigt werden, bleiben aber gegen eine erneute Zuordnung geschützt.

## Buchung läuft bereits

**Symptom:** Beim Buchen erscheint „Eine Buchung läuft bereits. Warten Sie deren Abschluss ab und wiederholen Sie die Aktion erst danach.“

**Ursache:** Für denselben Entwurf läuft bereits eine Buchung, oder die Datenbank ist vorübergehend durch eine andere gleichzeitige Schreibänderung belegt. Der neue Versuch wurde nicht teilweise ausgeführt; Buchungen, Kontosalden und Auswertungen bleiben gemeinsam unverändert.

**Lösung:**
1. Einen kurzen Moment warten und prüfen, ob der Entwurf oder die Zeile inzwischen gebucht wurde.
2. Nur wenn er weiterhin offen ist, die Buchung erneut starten.
3. Bei wiederholter Meldung später erneut versuchen oder den Administrator beziehungsweise Betreiber kontaktieren.

## Buchung wurde bereits verarbeitet

**Symptom:** Die Buchung ist deaktiviert beziehungsweise endet mit „Die Buchung wurde bereits verarbeitet und kann nicht erneut ausgelöst werden.“

**Ursache:** Derselbe Entwurf oder dieselbe Entwurfszeile wurde bereits erfolgreich gebucht. Das ist eine Endlage und keine Störung der Datenbank.

**Lösung:** Die Aktion nicht wiederholen. Prüfen Sie stattdessen die erzeugten Buchungen. Falls die Buchung fachlich falsch war, verwenden Sie den regulären Storno- und Nachbearbeitungsablauf.

## Kind-Entwurf oder angekündigter Posten lässt sich nicht direkt buchen

**Symptom:** Die Buchung ist deaktiviert beziehungsweise wird abgelehnt. Am Ribbon steht „Dieser Kontoauszug wird zusammen mit dem zugeordneten Posten gebucht.“ oder „Angekündigte Posten können erst gebucht werden, wenn die Bank sie ausgeführt hat.“

**Ursache:** Ein als Aufteilung zugeordneter Kind-Entwurf ist bewusst nicht eigenständig buchbar. Eine angekündigte Entwurfszeile ist eine vorgemerkte Bankposition und darf erst als ausgeführter Umsatz gebucht werden.

**Lösung:**
1. Bei einem Kind-Entwurf den übergeordneten Kontoauszug beziehungsweise die zugeordnete Entwurfszeile öffnen und die Buchung dort ausführen.
2. Bei einer angekündigten Zeile einen späteren Kontoauszug mit dem ausgeführten Umsatz abwarten. Beim Buchen des gesamten Entwurfs werden angekündigte Zeilen ohnehin ausgelassen.

## Upload ist zu groß oder scheitert

**Symptom:** Nach der Dateiauswahl erscheint „Die ausgewählte Datei ist zu groß." oder ein allgemeiner Importfehler, obwohl die Liste anschließend aktualisiert wurde.

**Ursache:** Die Datei überschreitet die Upload-Begrenzung von 10 MB, die Übertragung wurde unterbrochen oder der Server konnte die Anfrage nicht verarbeiten. Ein Upload-Fehler bleibt sichtbar, damit er nicht durch die automatische Listenaktualisierung verloren geht.

**Lösung:**
1. Bei einer zu großen Datei den Export beim Bankportal zeitlich oder fachlich einschränken und eine kleinere Datei erzeugen.
2. Bei anderen Fehlern die Datei erneut auswählen und den Upload wiederholen.
3. Besteht der Fehler fort, die Datei nicht umbenennen oder manuell umschreiben, sondern dem Administrator beziehungsweise Betreiber im Original zur Verfügung stellen.

## Prüfpanel zeigt Warnungen, aber kein „Fortfahren“

**Symptom:** Das Prüfpanel erscheint, die Buchung wird aber nicht fortgesetzt; zugleich fehlt die Schaltfläche „Fortfahren“.

**Ursache:** Mindestens ein Hinweis ist ein Fehler. „Fortfahren“ gibt ausschließlich Warnungen frei und kann keine fachlichen Fehler übergehen. Hinweise zu einzelnen Zeilen stehen an den markierten Zeilen der Liste beziehungsweise auf der Karte dieser Zeile.

**Lösung:** Die genannten Zeilen und Kontozuordnungen korrigieren, erneut prüfen und danach buchen.
