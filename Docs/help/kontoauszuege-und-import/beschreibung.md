← [Zurück zur Übersicht](index.md)

# Kontoauszüge und Import — Beschreibung

## Zweck

Der Bereich importiert Kontoauszugsdateien, erstellt daraus Entwürfe und verbucht die finalen Ergebnisse in das Buchungssystem. Sammelauszüge werden dabei in mehrere Entwürfe aufgeteilt, wenn die Datei mehrere IBANs enthält.

## Funktionsweise

Dateien werden hochgeladen und als Entwürfe vorbereitet. Danach folgen Klassifizierung, Validierung und optionale Nachbearbeitung pro Zeile, zum Beispiel Kontakt, Sparplan, Wertpapier, Split oder Kostenneutralität. Abschließend werden einzelne oder mehrere geprüfte Entwurfszeilen verbucht.

Eine Entwurfszeile kann als Eltern-Zeile einen anderen Entwurf als Aufteilung (Split) referenzieren, der dann nicht eigenständig, sondern indirekt über diese Zeile mitgebucht wird. Voraussetzung ist ein als Zahlungsvermittler gekennzeichneter Kontakt auf der Zeile; die Zuordnung erfolgt über die Ribbon-Aktion „Aufteilungsaufzug zuordnen", die ein Auswahl-Overlay mit den geeigneten Kandidaten öffnet. Typischer Fall ist die Kreditkartenabrechnung als Split der Abbuchungszeile auf dem Girokonto — die Buchungen des Kind-Entwurfs landen dabei auf dem Konto des Eltern-Entwurfs.

Bei der Klassifizierung erhält jede Entwurfszeile außerdem eine Postenart: Eingang, Ausgang, Zinsen oder Steuer. Die Postenart wird zuerst über die am zugeordneten Bankkonto hinterlegten Kontierungsregeln bestimmt (siehe [Konten und Buchungen](../konten-und-buchungen/beschreibung.md)); trifft keine Regel zu, entscheidet das Betragsvorzeichen — negative Beträge gelten als Ausgang, alle anderen als Eingang. Die ermittelte Postenart steht als eigene Spalte in der Eintragsliste und ist auf der Karte der Entwurfszeile über das Feld „Postenart" vor dem Buchen manuell korrigierbar. Eine manuell gewählte Postenart bleibt bei späteren Klassifizierungsläufen erhalten und wird nicht überschrieben. Beim Buchen wird die Postenart der Zeile auf den entstehenden Bankposten übertragen.

Im Massenänderungsmodus können editierbare Entwurfszeilen gemeinsam bearbeitet, zum Löschen vorgemerkt oder über die letzte leere Tabellenzeile neu ergänzt werden. Diese Änderungen bleiben zunächst lokal und werden erst beim Speichern des Massenänderungsmodus gemeinsam übernommen.

Im Schnellbearbeitungsmodus einer Kontoauszugdetailansicht können Werte aus der darüberliegenden Zeile übernommen werden, um aufeinanderfolgende, ähnliche Buchungen schneller zu erfassen: Die Taste `F8` im aktuellen Eingabefeld übernimmt den Wert dieses Feldes aus der Zeile darüber. Die Tastenkombination `Strg+F8` übernimmt alle editierbaren Werte der darüberliegenden Zeile in die aktuelle Zeile und überschreibt dabei vorhandene Werte.

Beim Verlassen eines Eingabefelds im Schnellbearbeitungsmodus hält die Anwendung die Anmeldung im Hintergrund aktiv. Nicht gespeicherte Eingaben bleiben dabei unverändert im Feld; es wird kein Entwurf neu geladen und keine zusätzliche Oberfläche angezeigt.

Zusätzlich kann der Fokus im Schnellbearbeitungsmodus zeilenübergreifend in derselben Feldspalte bewegt werden. `Strg+Pfeil hoch` fokussiert das gleiche Eingabefeld in der unmittelbar vorherigen sichtbaren Zeile, `Strg+Pfeil runter` das gleiche Eingabefeld in der unmittelbar nächsten sichtbaren Zeile. Gibt es in der jeweiligen Richtung keine Nachbarzeile, bleibt der aktuelle Fokus erhalten. Die Navigation gilt ausschließlich für Eingabefelder im Schnellbearbeitungsmodus.

Wenn die Klassifizierung keinen vorhandenen Kontakt findet, kann sie die mitgelieferte Liste bekannter Kontakte prüfen. Bei genau einem Treffer wird für den Benutzer automatisch ein Kontakt mit den hinterlegten Alias-Mustern angelegt und der Entwurfszeile zugeordnet. Die Funktion kann in den Einstellungen für den Kontoauszugsimport deaktiviert werden.

Auf mobilen Geräten werden Kontoauszugseinträge als Karten dargestellt. Datum und Betrag stehen dort in einer zweispaltigen Zeile. Bereits gebuchte Einträge erscheinen abgeschwächt, damit offene und erledigte Zeilen unterscheidbar bleiben. Lange Datei- und Textwerte brechen innerhalb der verfügbaren Breite um und erzeugen keine horizontale Seitenverschiebung.

Die mobile Karte zeigt die fachlich relevanten Zuordnungen direkt am Eintrag: einen abweichenden Kontakt oder, falls kein Kontakt gesetzt ist, den Empfänger, außerdem einen zugeordneten Sparplan und ein zugeordnetes Wertpapier. Bei Wertpapierzeilen steht die Buchungsart direkt neben dem Wertpapier in Klammern.

Über die Ribbon-Gruppe „Export" in der Detailansicht eines Kontoauszugs können die Entwurfszeilen als CSV- oder Excel-Datei (`.xlsx`) heruntergeladen werden. Der Export enthält alle Einträge des Entwurfs — einschließlich bereits gebuchter und angekündigter Zeilen — in der Reihenfolge des Auszugs. Zugeordnete Kontakte, Sparpläne und Wertpapiere werden dabei zu lesbaren Namen aufgelöst; Verarbeitungsstatus und Wertpapierdetails werden als eigene Spalten ausgegeben. Gesetzte Such- und Datumsfilter der Eintragsliste werden in den Export übernommen.

Die Ribbon-Gruppe „Verknüpfte Informationen" bietet auf den Detailkarten direkte Sprünge zu den zugeordneten Datensätzen: Auf der Kontoauszugs-Karte führt „Bankkonto" zur Karte des zugeordneten Kontos, auf der Karte einer Entwurfszeile führen „Kontakt", „Sparplan" und „Wertpapier" zu den jeweiligen Karten. Die Aktionen folgen dabei der aktuell im jeweiligen Auswahlfeld eingestellten Zuordnung — einschließlich einer gerade geänderten, noch nicht gespeicherten Auswahl. Ohne Zuordnung ist die jeweilige Aktion deaktiviert.

## Beispiele

- Ein CSV-Kontoauszug wird importiert und automatisch klassifiziert.
- Ein unbekannter Händler wird anhand der bekannten Kontakte automatisch als Benutzerkontakt angelegt.
- Ein Sammelauszug erzeugt mehrere Entwürfe, die später einzeln zugeordnet werden können.
- Einzelne Entwurfszeilen werden vor der Verbuchung manuell korrigiert.
- Die Kreditkartenabrechnung wird der Abbuchungszeile des Girokontos als Aufteilung zugeordnet und dadurch indirekt gebucht.
- Eine Zeile mit Verwendungszweck „Zinsgutschrift" wird per Kontierungsregel als Postenart „Zinsen" vorbelegt; der Anwender stellt sie auf der Zeilenkarte auf „Steuer" um, und die manuelle Wahl bleibt bei erneuter Klassifizierung erhalten.
- Mehrere Entwurfszeilen werden in einer Massenänderung bearbeitet, einzelne Zeilen zum Löschen vorgemerkt und neue Zeilen ergänzt.
- Mehrere Dateien werden als Massenimport mit Sicherheitszuordnung verarbeitet.
- Auf dem Smartphone zeigt eine Entwurfszeile Datum und Betrag nebeneinander sowie Kontakt, Sparplan und Wertpapier inklusive Buchungsart untereinander.
- Die Einträge eines Kontoauszug-Entwurfs werden als CSV- oder Excel-Datei exportiert, um sie extern auszuwerten.

## Einschränkungen

- Verbuchung ist an den Benutzer- und Kontokontext gebunden.
- Entwürfe eines Kreditkartenkontos (`CreditCard`) können nicht eigenständig gebucht werden, sondern nur indirekt als Split einer Eltern-Auszugszeile; die Split-Zuordnung setzt einen als Zahlungsvermittler gekennzeichneten Kontakt auf der Eltern-Zeile voraus.
- Der Massenimport ist größenbegrenzt (Konfiguration `MassImport`): maximal 50 Dateien pro Batch, maximal 10 MB pro Datei und maximal 100 MB Gesamtinhalt; der Request-Body ist auf ca. 143 MB begrenzt.
- Mehrdeutige Treffer in der bekannten-Kontakte-Liste erzeugen keine automatische Kontaktanlage.
- Validierungswarnungen können das Buchen blockieren, wenn nicht explizit freigegeben.
- Die Postenart ist in der Schnellbearbeitung und im Massenänderungsmodus nur lesend sichtbar; die manuelle Korrektur erfolgt ausschließlich über die Karte der Entwurfszeile. Bereits gebuchte Zeilen lassen sich dort nicht mehr ändern.
- Die Anzahl exportierbarer Entwurfszeilen ist serverseitig begrenzt (Konfigurationsschlüssel `Exports:MaxRows`, Standard 50.000 Zeilen); bei Überschreitung wird der Export abgelehnt.
- Im CSV-Export werden Zellwerte, die Tabellenprogramme als Formel interpretieren würden (z. B. führendes `=`, `+`, `-`, `@`), mit einem führenden Apostroph entschärft; der Text bleibt lesbar.
