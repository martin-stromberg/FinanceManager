← [Zurück zur Übersicht](index.md)

# Kontenintegrität — Ablauf für Anwender

## Voraussetzungen

Der Anwender ist angemeldet. Es gibt nichts einzurichten: Kontenabgleich und Integritätsmonitor arbeiten vollautomatisch im Hintergrund.

## Schritt-für-Schritt-Anleitung

### 1. Den Abschluss des Kontenabgleichs nach dem Update prüfen

1. Die Anwendung nach dem Update wie gewohnt starten und anmelden — der Abgleich läuft unsichtbar im Hintergrund und verzögert weder den Start noch die Arbeit.
2. Auf der Startseite den Hinweis **„Kontenabgleich abgeschlossen“** auf dem Benachrichtigungsbereich suchen. Er kann je nach Datenbestand einige Minuten nach dem Start erscheinen.
3. Den Hinweis lesen: Er nennt die Anzahl geprüfter Konten sowie die Anzahl berichtigter Kontostände und Periodenwerte. Steht dort „Es wurden keine Abweichungen gefunden“, ist alles in Ordnung und es ist nichts weiter zu tun.
4. Über die Schaltfläche **„Öffnen“** direkt zum Abgleichsprotokoll springen.

> **Hinweis:** Erscheint stattdessen „Kontenabgleich unterbrochen“ oder „Kontenabgleich fehlgeschlagen“, ist keine Aktion des Anwenders erforderlich — der Abgleich wird beim nächsten Anwendungsstart automatisch fortgesetzt. Details dazu stehen in der [Fehlerbehebung](fehlerbehebung-anwender.md).

### 2. Das Abgleichsprotokoll einsehen

1. Die Kontenübersicht öffnen.
2. Im Menüband in der Gruppe „Verknüpfte Informationen“ die Aktion **„Abgleichsprotokoll“** wählen.
3. Die Zusammenfassung über der Liste lesen: Sie nennt den Laufstatus, die Anzahlen geprüfter Konten, berichtigter Kontostände und Periodenwerte sowie — falls vorhanden — nicht abgleichbare Konten.
4. Die Liste prüfen: Konten mit Abweichungen stehen oben. Je Konto zeigen die Spalten den alten Kontostand, den neuen Kontostand und die Differenz. Eine Differenz von Null bedeutet: Das Konto war bereits korrekt.
5. Für Einzelheiten eine Zeile anklicken — die Detailansicht zeigt die berichtigten Periodenwerte des Kontos. Steht dort „Keine Periodenwerte berichtigt“, waren alle vorberechneten Werte bereits korrekt.

> **Hinweis:** Die im Protokoll gezeigten Ausgangs- und Zielwerte gelten zum Zeitpunkt der Erfassung. Spätere Buchungen verändern das Protokoll nicht — es ist ein dauerhafter Nachweis des Abgleichs, keine Live-Ansicht.

### 3. Auf einen Integritätshinweis reagieren

1. Erscheint auf der Startseite der Hinweis **„Kontenintegrität abweichend“**, zuerst den Hinweis lesen: Er nennt den Kontonamen, die Höhe der Abweichung zwischen gespeichertem Kontostand und Buchungssumme sowie die Anzahl abweichender Periodenwerte.
2. Über **„Öffnen“** das betroffene Konto aufrufen und den angezeigten Kontostand mit den Buchungen vergleichen.
3. Prüfen, ob die Abweichung eine Erklärung hat — etwa eine gerade laufende Wiederherstellung, einen Neuaufbau der Auswertungsdaten oder einen erst wenige Sekunden zurückliegenden größeren Import. In diesen Fällen kann sich der Hinweis von selbst erledigen; der Monitor meldet eine behobene Abweichung nicht erneut.
4. Bleibt die Abweichung ohne erkennbaren Grund bestehen, eine aktuelle Sicherungsdatei erstellen (Einstellungen → Abschnitt „Sicherung“) und den Hinweis mit Angabe von Konto und Abweichung an den Support melden — oder fachlich prüfen, ob eine Wiederherstellung aus einer älteren Sicherung angebracht ist.

> **Wichtig:** Der Monitor verändert niemals Daten. Ein Integritätshinweis bedeutet nicht, dass etwas „kaputt repariert“ wurde oder wird — er ist eine reine Information, damit Abweichungen frühzeitig auffallen, bevor sie sich auswirken.

### 4. Auf den Hinweis „Integritätsmonitor gestört“ reagieren (nur Administratoren)

1. Den Hinweis auf der Startseite lesen: Er nennt den Zeitpunkt der letzten erfolgreichen Prüfung.
2. Den Betrieb der Anwendung prüfen: Wurde sie neu gestartet? Läuft der Server ununterbrochen? Gibt es Hinweise auf technische Störungen?
3. Nach einem Neustart der Anwendung einige Minuten warten — die erste Prüfung erfolgt etwa zwei Minuten nach dem Start. Sobald wieder eine erfolgreiche Prüfung gelaufen ist, gilt die Störung als beendet.
4. Bleibt der Hinweis über Stunden bestehen, die Protokolle der Anwendung prüfen beziehungsweise den Betreiber der Installation oder den Support einbeziehen.

## Beispiele

- Nach dem Update erscheint „Kontenabgleich abgeschlossen — Geprüfte Konten: 4. Es wurden keine Abweichungen gefunden.“ — der Hinweis kann ausgeblendet werden, es ist nichts zu tun.
- Im Abgleichsprotokoll steht beim Girokonto eine Differenz von 12,47 — der bisherige Kontostand wich um diesen Betrag von der Buchungssumme ab und wurde berichtigt. Die Buchungen selbst wurden nicht verändert.
- Ein Konto steht im Protokoll als „nicht abgleichbar“ — eine Buchung ließ sich nicht lesen. Die Anwendung empfiehlt die Wiederherstellung einer Sicherungsdatei; danach wird der Abgleich für dieses Konto erneut ausgeführt.
- Während eines größeren Imports erscheint kurzzeitig ein Integritätshinweis — nach Abschluss des Imports und der nächsten Prüfung kehrt er nicht wieder.
