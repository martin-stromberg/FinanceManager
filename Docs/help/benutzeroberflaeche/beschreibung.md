← [Zurück zur Übersicht](index.md)

# Benutzeroberfläche — Beschreibung

## Zweck

Die Anwendung stellt zentrale Seiten auf kleinen Displays (z. B. Smartphone-Breiten) so dar, dass die Bedienung ohne horizontales Gesamtseiten-Scrollen möglich bleibt. Zusätzlich sichert sie kritische Aktionen wie das Löschen über einheitliche Bestätigungsdialoge ab.

## Funktionsweise

Die Anwendung nutzt auf dem Desktop eine schmale Symbol-Leiste am linken Rand als Hauptnavigation. Die Leiste enthält die Bereiche in fester Reihenfolge (Start, Konten, Kontakte, Sparpläne, Wertpapiere, Kontoauszüge, Budget, Berichte sowie – für Administratoren – Benutzerverwaltung, KI-Zugänge, Einrichtung, Hilfe und Abmelden); die Beschriftung erscheint als Tooltip, wenn der Mauszeiger auf einem Symbol ruht. Oberhalb des Inhalts zeigt eine Leiste den Titel des aktuellen Bereichs.
Auf kleinen Displays ersetzt eine mobile Leiste mit Menü-Schalter die Symbol-Leiste; das Menü klappt dann als einblendbares Seitenmenü mit sichtbaren Beschriftungen auf und lässt sich über eine abdeckende Fläche wieder schließen.
Die Datentabellen der Übersichts- und eingebetteten Listen (z. B. Konten, Kontakte, Sparpläne, Wertpapiere, Kontoauszüge, Budget, Buchungen, Benutzerverwaltung, KI-Zugänge sowie die Regel-Tabelle auf der Budgetzweck-Karte) passen sich in der Desktop-Ansicht immer vollständig der verfügbaren Breite an — sie erzeugen keine horizontale Scrollleiste. Beim Verkleinern des Fensters werden die Spalten proportional schmaler; Spalten mit fester Breite (z. B. schmale Symbol- und Statusspalten) behalten ihre Festbreite. Passt ein Zellinhalt nicht mehr in seine Spalte, wird er einzeilig abgeschnitten und mit „…“ ergänzt; der vollständige Inhalt erscheint dann als Mouse-Over-Text (Tooltip) der Zelle — ebenso der vollständige Text der Spaltenüberschriften. Auf kleinen Displays (bis 900 px) zeigt sich statt der Tabelle unverändert die mobile Kartenansicht. Lediglich Eingabetabellen (z. B. die Schnellerfassung von Kontoauszugsposten) und wenige Sonderbereiche dürfen bei Bedarf weiterhin horizontal scrollen.

Kann eine Liste nicht geladen werden, erscheint im Listenfuß die Meldung „Die Liste konnte nicht geladen werden." zusammen mit „Erneut laden". Dies gilt auch, wenn nur das automatische Nachladen weiterer Einträge scheitert: Bereits angezeigte Einträge bleiben erhalten, der Fehler wird nicht als Ende der Liste behandelt und die Wiederholung lädt genau den noch fehlenden nächsten Abschnitt. Eine neue Suche, ein geänderter Datumsfilter oder ein vollständiges Neuladen ersetzt den vorherigen Ladefehlerzustand; Ergebnisse eines inzwischen überholten Ladevorgangs überschreiben die aktuell angeforderte Ansicht nicht.
Zusätzlich gibt es seitenbezogene Anpassungen für Startseite, Berichte, Budgetreport, Einrichtung und Wertpapier-Auswertung auf schmalen Bildschirmen.
Das Ribbon wird auf mobilen Breiten als Gruppe dargestellt. Geschlossene Gruppen können rechts im Gruppen-Header kompakte Symbol-Shortcuts anzeigen, wenn eine Aktion als mobiler Shortcut vorgesehen ist oder die Gruppe genau eine sichtbare und aktivierte Aktion enthält. Diese Shortcuts führen dieselbe Aktion wie der normale Ribbon-Eintrag aus, ohne die Gruppe zu öffnen. Sobald die Gruppe geöffnet ist, werden die Header-Shortcuts ausgeblendet.

Das Ribbon folgt je Ansicht einer verbindlichen Standardkonfiguration: Welche Gruppen in welcher Reihenfolge erscheinen und ob eine Aktion als großes oder kleines Symbol dargestellt wird, ist pro Übersichts-, Detail-, Berichts- und Einstellungsansicht festgelegt. Die Gruppe „Navigieren" mit der Zurück-Aktion steht — sofern vorhanden — ganz vorne, gefolgt von der Gruppe „Verwalten" (Neu, Speichern, Zurücksetzen, Löschen, Archivieren). Danach ordnen sich weiterführende Gruppen ein — etwa „Ansicht" (Neu laden, Suche zurücksetzen, Anzeigefilter), „Filter", fachliche Gruppen wie „Analyse", „Buchungen", „Regeln", „Berichte" oder „Export". Die Gruppe „Verknüpfte Informationen" — etwa für Anhänge oder zugehörige Datensätze — bildet stets den Abschluss des Ribbons. Die primäre Aktion einer Ansicht erscheint mit großem Symbol, ergänzende Aktionen mit kleinem Symbol.

Ein deaktivierter Ribbon-Eintrag kann seinen Grund zusätzlich als kurzen sichtbaren Text unter der Beschriftung anzeigen; Symbol und Beschriftung wirken dabei abgeschwächt, die Begründung bleibt lesbar. Der gleiche Text steht weiterhin als Tooltip beziehungsweise für assistive Technologien zur Verfügung. Muss das Ribbon bei wenig Platz Beschriftungen verdichten oder ausblenden, kann auch diese sichtbare Begründung entfallen; die Aktion bleibt dann weiterhin deaktiviert und der Grund ist als Tooltip verfügbar. Laufende Aktionen können außerdem ein drehendes Ladesymbol zeigen — etwa „Buchung läuft" auf der Kontoauszugskarte.

Auf den Karten-Detailansichten verwirft die Aktion „Zurücksetzen" in der Gruppe „Verwalten" alle noch nicht gespeicherten Feldänderungen und stellt den zuletzt geladenen bzw. zuletzt erfolgreich gespeicherten Zustand wieder her — ohne den Datensatz erneut zu laden. Die Aktion ist nur aktiviert, solange ungespeicherte Änderungen vorliegen; auf einer Neuanlage-Karte stellt sie den initialen Zustand (leer bzw. vorbelegt) wieder her. Die KI-Zugangskarte folgt demselben Modell, gilt dort aber übergreifend für vier Bereiche: Neben den Kartenfeldern bleiben auch Änderungen am Rechteprofil (Scope-Matrix), an Filtern und an vorab erteilten Freigaben zunächst lokale Entwürfe und werden erst über das zentrale Ribbon-„Speichern" persistiert; Bereiche mit offenen Entwürfen kennzeichnen kleine Badges („Ungespeicherte Änderungen"), und „Zurücksetzen" verwirft alle ausstehenden Entwürfe der vier Bereiche gemeinsam. Sofort wirksam bleiben dort nur die Einzelaktionen Token rotieren, Aktivieren/Deaktivieren und Zugang widerrufen sowie der Übergang „Von Vorlage anpassen" auf die Stufe Individuell.

Die Aktionen der Gruppe „Verknüpfte Informationen" auf den Karten-Detailansichten öffnen direkt die Karte des zugeordneten Datensatzes — zum Beispiel „Kategorie" auf der Wertpapierkarte und der Budgetzweck-Karte, „Bankkontakt" auf der Bankkonto-Karte, „Bankkonto" auf der Kontoauszugs-Karte sowie „Kontakt", „Sparplan" und „Wertpapier" auf der Karte einer Kontoauszugszeile. Entspricht die Verknüpfung einem Auswahlfeld auf der Karte, folgt die Aktion stets der dort aktuell eingestellten Auswahl — einschließlich einer gerade geänderten, noch nicht gespeicherten Auswahl. Ist keine Verknüpfung gesetzt oder der Datensatz neu und noch nicht gespeichert, ist die Aktion deaktiviert; sie wird frühestens nach dem ersten Speichern aktiv.

Auf der Kontenübersicht und im Budgetbericht erscheint die Gruppe „Navigieren" mit der Zurück-Aktion nur, wenn die Ansicht aus einem Kontext heraus geöffnet wurde, der eine Rückkehr vorsieht — beim regulären Öffnen über die Hauptnavigation entfällt sie. In allen Fällen führt „Zurück" ausschließlich zu Zielen innerhalb der Anwendung. Die Aktion „Suche zurücksetzen" ist auf Übersichtsseiten nur aktiviert, solange ein Suchbegriff eingegeben ist.

Übersichtsseiten besitzen wie die Detailansichten ein eigenes Inhaltspanel, sodass Listen und Karten beim Wechsel zwischen Übersicht und Detailansicht an derselben Stelle mit denselben Abständen stehen und kein Layout-Sprung auftritt.

Karten-Detailansichten können ihre Felder in Zeilen mit ein bis zwei Angaben gruppieren; jede Angabe kann ein erklärendes Symbol am Anfang des Eingabefeldes und einen kurzen Zusatztext unter dem Wert tragen. Rechts neben dem Stammdatenpanel können außerdem Info-Boxen weitere Kennzahlen oder das Symbol des Eintrags zeigen — auf der Bankkonto-Karte sind das eine titellose Kennzahl-Box mit dem aktuellen Saldo und die Box „Symbol". Auf schmalen Bildschirmen rücken Panel, Info-Boxen und ein eventuelles Diagramm untereinander.

Auf der Einstellungsseite heißen die Ribbon-Gruppen „Programmversion" (bisher „Aktualisierungen", gleichzeitig Titel des zugehörigen Abschnitts) und „Sicherungen" (bisher „Datensicherungen"). Weitere Gruppen sind „Daten" (Aggregatposten neu berechnen, Cache zurücksetzen), „Profil" (Zeitzone neu ermitteln) und „KI" (Genehmigungen, Protokoll, Sicherheit). In der Sicherungs-Tabelle wird das Löschen-Symbol lesbar dargestellt — schwarz auf dem roten Button, im Hover-Zustand in dunklem Rot.

Als Programmsymbol (Favicon) verwendet die Anwendung ein F-Monogramm mit Chart-Trendlinie im Teal-Violett-Verlauf auf dunkler Kachel — passend zur Farbgestaltung der Oberfläche.

Bei Navigationen, bei Formularen und bei länger laufenden Aktionen, die Inhalte nachladen, zeigt die Oberfläche eine globale, schmale Ladeleiste. Sie liegt auf Desktopgeräten am oberen Rand und auf mobilen Breiten direkt unterhalb der mobilen Leiste. Die animierte Leiste verwendet bei jedem Neustart eine neue Farbe und bleibt sichtbar, bis die Zielseite erreicht oder der Vorgang abgeschlossen ist. Mehrere schnelle Interaktionen aktualisieren dieselbe Leiste, sodass höchstens eine Ladeleiste sichtbar ist.

Über den Eintrag „Hilfe" in der Symbol-Leiste öffnet sich der Hilfebereich mit einer Übersicht aller freigegebenen Anwender-Themen. Die Suche dort startet live während der Eingabe sowie per Eingabetaste oder über die Schaltfläche „S" und berücksichtigt Begriffe ab zwei Zeichen. Bei Treffern erscheint eine Liste der gefundenen Themen, die sich per Klick direkt öffnen lassen; findet die Suche nichts, weist ein Hinweis darauf hin. Wird die Eingabe unter zwei Zeichen gekürzt oder geleert, erscheint wieder die vollständige Themenliste. Solange die Anwendung die Suche beim ersten Aufruf vorbereitet, zeigt ein Ladezeichen neben der Schaltfläche den Vorgang an; lässt sich die Suche nicht vorbereiten, erscheint eine Meldung, über die sich der Vorgang per „Erneut versuchen" wiederholen lässt.

### Bestätigungsdialoge

Vor kritischen Aktionen — etwa dem Löschen eines Eintrags oder dem Stornieren einer Buchung — erscheint ein Bestätigungsdialog (z. B. „Löschen bestätigen" oder „Stornierung bestätigen"). Der Dialog liegt immer oberhalb bereits geöffneter Bereiche, zum Beispiel der geöffneten Anhangsliste, und ist dadurch sichtbar und bedienbar.
Über „Bestätigen" wird die Aktion ausgeführt; „Abbrechen", das Schließen-Symbol oder ein Klick auf die abgedunkelte Fläche neben dem Dialog verwirft sie. Der darunterliegende geöffnete Bereich bleibt dabei erhalten und wird nicht versehentlich geschlossen.

Ob solche Nachfragen erscheinen, steuert die Einstellung „Bestätigungsdialoge anzeigen" im Menü „Einrichtung" im Bereich „Profil". Ist sie deaktiviert, werden grundsätzlich ausführbare Aktionen ohne Nachfrage sofort ausgeführt.

## Beispiele

- Auf Listen-Seiten füllt die Tabelle die verfügbare Breite ohne Scrollleiste; ein zu langer Kontaktname erscheint gekürzt mit „…“, und der vollständige Name wird sichtbar, wenn der Mauszeiger auf der Zelle ruht.
- Auf Karten-Seiten werden Feldtitel und Feldwerte bei kleinen Breiten untereinander dargestellt.
- Auf der Berichtsseite werden Filtergruppen und Dialogaktionen auf mobile Breiten gestapelt.
- In der Wertpapier-Performance bleiben Tabs nutzbar, da die Tab-Leiste horizontal scrollbar ist.
- In geschlossenen mobilen Ribbon-Gruppen können häufige Aktionen wie Speichern, Neu laden oder Zurück direkt über das Symbol im Header ausgelöst werden.
- Auf der Kontaktkarte stellt „Zurücksetzen" nach einer Feldänderung den zuletzt gespeicherten Stand wieder her; ohne ungespeicherte Änderungen ist die Schaltfläche deaktiviert.
- Auf der Sparplanübersicht bietet das Ribbon die Gruppen „Verwalten" (Neu, Kategorien) und „Ansicht" (Neu laden, Suche zurücksetzen, Nur aktive/Archiviert) in dieser Reihenfolge.
- Vom Budgetbericht führt „Zurück" zur Budgetübersicht, wenn der Bericht von dort aus geöffnet wurde; beim direkten Aufruf über die Hauptnavigation fehlt die Schaltfläche.
- Auf der Wertpapierkarte führt „Kategorie" in der Gruppe „Verknüpfte Informationen" direkt zur Karte der zugeordneten Kategorie — auch dann, wenn die Kategorie gerade erst im Auswahlfeld geändert und noch nicht gespeichert wurde.
- Bei einem Seitenwechsel oder beim Nachladen größerer Berichte zeigt die globale Ladeleiste unmittelbar den laufenden Vorgang an.
- Beim Löschen eines Anhangs in der geöffneten Anhangsliste erscheint die Sicherheitsabfrage im Vordergrund und lässt sich bestätigen oder abbrechen.
- In der Hilfe liefert die Eingabe „Konto" bereits während des Tippens eine Trefferliste; ein Klick auf ein Ergebnis öffnet das Thema direkt.

## Einschränkungen

- In der Desktop-Ansicht werden zu breite Zellinhalte mit „…“ gekürzt (Volltext per Mouse-Over); bei sehr schmalen Fenstern können dadurch in spaltenreichen Tabellen auch kurze Inhalte wie Datumsangaben gekürzt erscheinen. Eingabetabellen (Schnellerfassung von Kontoauszugsposten) und die Anhangs-Tabellen behalten eine Mindestbreite und können bei Bedarf horizontal scrollen.
- Einige Visualisierungen setzen auf eine Mindestbreite (z. B. 540–560px) und verwenden dafür interne Scroll-Container.
- Ist „Bestätigungsdialoge anzeigen" deaktiviert, erfolgt keine Nachfrage; kritische Aktionen werden sofort ausgeführt.
