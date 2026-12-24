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
