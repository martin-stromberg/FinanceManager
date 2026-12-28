← [Zurück zur Übersicht](index.md)

# Benutzeroberfläche — Fehlerbehebung

## Es erscheint keine Nachfrage vor kritischen Aktionen

**Symptom:** Beim Löschen, Verbuchen oder Stornieren erscheint kein Bestätigungsdialog; eine ausführbare Aktion wird sofort ausgeführt.

**Ursache:** Die persönliche Einstellung „Bestätigungsdialoge anzeigen" ist deaktiviert.

**Lösung:**
1. Öffnen Sie im Menü „Einrichtung" den Bereich „Profil".
2. Aktivieren Sie „Bestätigungsdialoge anzeigen" und speichern Sie über „Speichern".
3. Wiederholen Sie die Aktion — die Nachfrage erscheint nun vor der Ausführung.

> **Hinweis:** Kann eine Buchung grundsätzlich nicht storniert werden, erscheint auch bei aktivierter Einstellung keine Bestätigungsabfrage. Stattdessen erklärt eine Meldung auf der Buchungskarte sofort den Ablehnungsgrund; das ist kein Hinweis auf eine deaktivierte Einstellung.

## Ein Bestätigungsdialog liegt hinter einem geöffneten Bereich

**Symptom:** Nach dem Auslösen einer kritischen Aktion (z. B. Löschen eines Anhangs in der geöffneten Anhangsliste) erscheint die Nachfrage verdeckt oder lässt sich nicht anklicken.

**Ursache:** In älteren Anwendungsständen konnte die Nachfrage hinter einem bereits geöffneten Bereich dargestellt werden; die Darstellung wurde korrigiert, sodass Nachfragen immer im Vordergrund erscheinen.

**Lösung:**
1. Laden Sie die Seite neu und starten Sie die Aktion erneut.
2. Prüfen Sie, ob die Anwendung auf dem aktuellen Stand ist.

## Liste konnte nicht geladen werden

**Symptom:** Am Ende einer Liste steht „Die Liste konnte nicht geladen werden.“ mit der Schaltfläche „Erneut laden“. Dies kann auch mitten in einer bereits gefüllten Liste erscheinen, wenn das automatische Nachladen weiterer Einträge scheitert.

**Ursache:** Der erste Ladevorgang oder ein Folgeabschnitt konnte nicht vollständig vom Server übernommen werden. Bereits angezeigte Einträge sind weiterhin gültig; ein fehlgeschlagener Folgeabschnitt bedeutet nicht, dass keine weiteren Einträge existieren.

**Lösung:**
1. Wählen Sie „Erneut laden“. Die Anwendung wiederholt nur den fehlgeschlagenen Ladevorgang beziehungsweise den fehlenden Folgeabschnitt.
2. Tritt der Fehler weiterhin auf, laden Sie die Seite neu oder prüfen Sie die Verbindung zum Server.
3. Besteht der Fehler danach fort, wenden Sie sich mit Zeitpunkt und geöffnetem Bereich an den Administrator beziehungsweise Betreiber.

## Wann Hilfe nötig ist

- Der Bestätigungsdialog bleibt trotz aktueller Anwendungsversion verdeckt oder nicht bedienbar.
- Die Einstellung „Bestätigungsdialoge anzeigen" lässt sich nicht speichern.

In diesen Fällen wenden Sie sich an den Administrator oder Betreiber der Anwendung.
