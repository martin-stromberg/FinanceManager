← [Zurück zur Übersicht](index.md)

# Benutzeroberfläche — Ablauf für Anwender

## Voraussetzungen

- Der Anwender ist angemeldet und hat Zugriff auf die gewünschten Bereiche.
- Für die Schritte zur mobilen Ansicht wird die Anwendung auf einem kleinen Display bzw. schmalen Browserfenster geöffnet.

## Schritt-für-Schritt-Anleitung

### 1. Navigation öffnen

Auf dem Desktop steht links eine schmale Symbol-Leiste mit allen Bereichen zur Verfügung; die Beschriftung eines Eintrags erscheint als Tooltip über dem Symbol.
Auf kleinen Displays wird oben eine mobile Leiste angezeigt.  
Über das Menü-Symbol (`aria-label="Menu"`) kann die Navigation ein- und ausgeblendet werden.

> **Hinweis:** Beim Öffnen der Navigation erscheint eine Overlay-Fläche, über die das Menü wieder geschlossen werden kann.

### 2. Ladezustand bei Navigation, Formularen und Aktionen

Beim Auswählen eines internen Links erscheint sofort eine schmale Ladeleiste. Sie bewegt sich sichtbar über den oberen Seitenrand. Auf mobilen Displays befindet sie sich direkt unterhalb der mobilen Topbar.

Auch beim Absenden eines Formulars oder bei länger laufenden Aktionen innerhalb einer Seite kann die Ladeleiste erscheinen, wenn dadurch Inhalte geladen oder neu berechnet werden. Nach dem Seitenwechsel oder dem Abschluss des Vorgangs wird sie ausgeblendet. Bei mehreren schnellen Klicks bleibt es bei einer einzigen Ladeleiste, die neu gestartet und farblich aktualisiert wird.

### 3. Seite auswählen und Inhalte bedienen

Nach dem Seitenwechsel stehen Listen, Karten und Berichte in mobiler Darstellung bereit.  
Datentabellen in Listen-Übersichten passen sich der verfügbaren Breite vollständig an und erzeugen in der Desktop-Ansicht keine horizontale Scrollleiste. Zu breite Zellinhalte werden einzeilig mit „…“ gekürzt; der vollständige Inhalt erscheint als Mouse-Over-Text der Zelle.

Steht am Listenende „Die Liste konnte nicht geladen werden.“, wählen Sie „Erneut laden“. Bereits sichtbare Einträge bleiben dabei erhalten; bei einem Fehler beim automatischen Nachladen wiederholt die Anwendung nur den noch fehlenden nächsten Abschnitt. Ein solcher Fehler bedeutet nicht, dass die Liste zu Ende ist.

> **Hinweis:** Auf sehr schmalen Displays werden Inhalte spaltenreicher Tabellen mit „…“ gekürzt — der Volltext bleibt per Mouse-Over abrufbar. Eingabetabellen (z. B. die Schnellerfassung von Kontoauszugsposten) können weiterhin horizontales Scrollen innerhalb des Tabellencontainers erfordern.

### 4. Aktionen ausführen

Aktionsleisten (Ribbon), Dialoge und Formulare bleiben verfügbar und werden auf kleinen Breiten umgebrochen bzw. gestapelt.  
Das gilt u. a. für Home, Berichte, Setup und Wertpapier-Performance.

Bei geschlossenen Ribbon-Gruppen können rechts im Gruppen-Header zusätzliche Symbol-Schaltflächen erscheinen. Diese Shortcuts führen die jeweilige Aktion direkt aus, ohne die Gruppe zu öffnen. Wird die Gruppe aufgeklappt, verschwinden die Header-Shortcuts und alle Aktionen stehen wie gewohnt in der geöffneten Gruppe zur Verfügung.

Die Gruppen der Aktionsleiste folgen je Ansicht einer festen Reihenfolge — etwa „Navigieren" (Zurück), „Verwalten" (Neu, Speichern, Löschen) und anschließend fachliche Gruppen wie „Ansicht" oder „Analyse". Auf einigen Ansichten erscheint „Zurück" nur, wenn die Seite aus einem Kontext heraus geöffnet wurde, zu dem eine Rückkehr sinnvoll ist; der reguläre Aufruf über die Hauptnavigation zeigt dann keine Zurück-Schaltfläche.

### 5. Verhalten bei Anmeldung und aktiver Nutzung

Solange Sie aktiv in der Anwendung navigieren, klicken, tippen oder Eingaben bearbeiten, hält die Anwendung die Anmeldung im Hintergrund aufrecht. Dafür wird bei Bedarf ein stiller Serverkontakt ausgeführt; Sie sehen dabei keine zusätzliche Meldung und die aktuelle Seite wird nicht neu geladen.

Wenn die Anmeldung während einer längeren Inaktivität abläuft und anschließend geschützte Inhalte geladen werden, erkennt die Anwendung den fehlenden Anmeldestatus. Die Anwendung öffnet dann automatisch die Login-Seite, anstatt eine geschützte Seite dauerhaft leer oder veraltet anzuzeigen.

Nach erfolgreicher erneuter Anmeldung kehrt die Anwendung zu der ursprünglich angeforderten Seite zurück. Dabei bleiben auch die ausgewählte Ansicht sowie vorhandene Filter oder andere Angaben in der Adresse erhalten. Wird die Login-Seite direkt geöffnet, führt die Anmeldung weiterhin zur Startseite.

> **Hinweis:** Bei längerer Inaktivität oder einer serverseitig ungültig gewordenen Anmeldung bleibt eine erneute Eingabe der Zugangsdaten erforderlich.

### 6. Kritische Aktionen bestätigen

Bei Aktionen wie dem Löschen eines Eintrags — zum Beispiel eines Anhangs über die Löschen-Schaltfläche in der geöffneten Anhangsliste — erscheint ein Bestätigungsdialog wie „Löschen bestätigen". Der Dialog liegt im Vordergrund, auch wenn bereits ein Bereich geöffnet ist, und bleibt dadurch sichtbar und bedienbar.

- Mit „Bestätigen" wird die Aktion ausgeführt.
- Mit „Abbrechen", dem Schließen-Symbol oder einem Klick auf die abgedunkelte Fläche neben dem Dialog wird sie verworfen. Der geöffnete Bereich dahinter bleibt erhalten und wird nicht geschlossen.

> **Hinweis:** Erscheint keine Nachfrage, ist die Einstellung „Bestätigungsdialoge anzeigen" unter „Einrichtung" → „Profil" deaktiviert — die Aktion wird dann sofort ausgeführt.

### 7. Hilfe durchsuchen

Über den Eintrag „Hilfe" in der Symbol-Leiste (Desktop) bzw. im eingeblendeten Seitenmenü (mobil) öffnen Sie den Hilfebereich. Geben Sie im Suchfeld mindestens zwei Zeichen ein — die Suche läuft bereits während der Eingabe; alternativ lösen Sie sie per Eingabetaste oder über die Schaltfläche „S" aus.

- Bei Treffern erscheint eine Liste der gefundenen Themen; ein Eintrag öffnet das Thema direkt.
- Ohne Treffer weist ein Hinweis darauf hin.
- Kürzen oder leeren Sie die Eingabe unter zwei Zeichen, erscheint wieder die vollständige Themenliste.

> **Hinweis:** Bereitet die Anwendung die Suche beim ersten Aufruf noch vor, zeigt ein Ladezeichen neben der Schaltfläche den Vorgang an. Lässt sich die Suche nicht vorbereiten, erscheint eine Meldung mit „Erneut versuchen", über die Sie den Vorgang wiederholen.

## Ergebnis

Kernabläufe (Anmeldung, Navigation, Rückkehr nach abgelaufener Sitzung, Favoriten/Reporting, Import) bleiben auch im mobilen Viewport nutzbar und wurden zusätzlich per E2E geprüft.

## Barrierefreiheit

- Der mobile Menü-Trigger ist über `aria-label="Menu"` gekennzeichnet.
- Diagramme und Tabellen verwenden in mehreren Bereichen zusätzliche `aria-label`-Attribute.
- Die Treffer- und Hinweisausgabe der Hilfesuche ist als Live-Bereich gekennzeichnet und wird Bildschirmlesern automatisch angesagt.

