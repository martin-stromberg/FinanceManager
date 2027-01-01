← [Zurück zur Übersicht](index.md)

# Kontoauszüge und Import — Beschreibung

## Zweck

Der Bereich importiert Kontoauszugsdateien, erstellt daraus Entwürfe und verbucht die finalen Ergebnisse in das Buchungssystem. Sammelauszüge werden dabei in mehrere Entwürfe aufgeteilt, wenn die Datei mehrere IBANs enthält.

## Funktionsweise

Dateien werden hochgeladen und als Entwürfe vorbereitet. Danach folgen Klassifizierung, Validierung und optionale Nachbearbeitung pro Zeile, zum Beispiel Kontakt, Sparplan, Wertpapier, Split oder Kostenneutralität. Abschließend werden einzelne oder mehrere geprüfte Entwurfszeilen verbucht.

Schlägt der Upload selbst fehl, bleibt der Grund auch nach einer Aktualisierung der Kontoauszugsliste sichtbar, bis eine neue Auswahl oder ein neuer Importversuch ihn ersetzt. Zu große Dateien melden „Die ausgewählte Datei ist zu groß."; andere Upload-Störungen werden als verständlicher Importfehler statt als technische Serverantwort angezeigt. Ein abgebrochener Upload wird nicht als fehlgeschlagener Import gewertet.

Ein offener Entwurf kann auch durch die Stornierung einer Buchung entstehen. Er bildet dann die Bankbuchung des stornierten Vorgangs zur Nachbearbeitung ab: Die ursprüngliche Buchung kann darin verworfen oder neu zugeordnet und erneut gebucht werden. Unmittelbar nach der Stornierung führt die Schaltfläche „Kontoauszug“ auf der geöffneten Gegenbuchung direkt zu diesem Entwurf. Dieser Direkteinstieg ist bewusst nur im unmittelbaren Storno-Übergang beziehungsweise beim erneuten Laden derselben gültigen Adresse sichtbar; danach wird der Entwurf wie andere offene Kontoauszüge im Kontoauszugsbereich gesucht und geöffnet (siehe [Konten und Buchungen](../konten-und-buchungen/ablauf-anwender.md)).

Als Kontoauszugsdateien werden unter anderem die Umsatz-CSV-Exporte der Sparkasse erkannt — die Varianten „CSV", „camt.052 als CSV" und „MT940 als CSV" können unverändert hochgeladen werden; Format, Bank und Konto werden automatisch zugeordnet. Enthält eine solche Datei Umsätze mehrerer Konten, entsteht je Konto ein eigener Entwurf. Ebenso wird die MT940-Textdatei der Sparkasse (SWIFT-Tag-Format, `.TXT`) erkannt; ihre Tagesblöcke werden zu einem einzigen Entwurf zusammengeführt. Auch der camt.052-Export der Sparkasse wird erkannt — ein ZIP-Archiv, das je Buchungstag ein ISO-20022-XML-Dokument enthält (Exporte `camt52v2Booked`/`camt52v8Booked`); das Archiv wird unverändert hochgeladen, und je im Archiv enthaltenem Konto entsteht ein eigener Entwurf.

Eine Entwurfszeile kann als Eltern-Zeile einen anderen Entwurf als Aufteilung (Split) referenzieren, der dann nicht eigenständig, sondern indirekt über diese Zeile mitgebucht wird. Voraussetzung ist ein als Zahlungsvermittler gekennzeichneter Kontakt auf der Zeile; die Zuordnung erfolgt über die Ribbon-Aktion „Aufteilungsaufzug zuordnen", die ein Auswahl-Overlay mit den geeigneten Kandidaten öffnet. Die Auswahl enthält offene eigene Auszüge ohne Bankkontozuordnung sowie Auszüge eines Kreditkartenkontos. Der aktuelle Auszug und Auszüge anderer Kontotypen stehen nicht zur Auswahl. Die Zulässigkeit wird beim Zuordnen und vor dem Buchen erneut geprüft. Typischer Fall ist die Kreditkartenabrechnung als Split der Abbuchungszeile auf dem Girokonto — die Buchungen des Kind-Entwurfs landen dabei auf dem Konto des Eltern-Entwurfs.

Bei der Klassifizierung erhält jede Entwurfszeile außerdem eine Postenart: Eingang, Ausgang, Zinsen oder Steuer. Die Postenart wird zuerst über die am zugeordneten Bankkonto hinterlegten Kontierungsregeln bestimmt (siehe [Konten und Buchungen](../konten-und-buchungen/beschreibung.md)); trifft keine Regel zu, entscheidet das Betragsvorzeichen — negative Beträge gelten als Ausgang, alle anderen als Eingang. Die ermittelte Postenart steht als eigene Spalte in der Eintragsliste und ist auf der Karte der Entwurfszeile über das Feld „Postenart" vor dem Buchen manuell korrigierbar. Eine manuell gewählte Postenart bleibt bei späteren Klassifizierungsläufen erhalten und wird nicht überschrieben. Beim Buchen wird die Postenart der Zeile auf den entstehenden Bankposten übertragen.

Der Verarbeitungsstatus einer Entwurfszeile steht in der Spalte „Status" der Eintragsliste und wird in der Normalansicht sowie im Schnellbearbeitungsmodus als lesbarer Text angezeigt: „Offen", „Angekündigt", „Kontiert" oder „Bereits gebucht". Der Entwurfsstatus in der Kontoauszugsliste wird ebenfalls sprachlich aufbereitet angezeigt („Entwurf", „Gebucht" oder „Abgelaufen").

Die Ribbon-Aktion „Prüfen" öffnet das Panel „Prüfergebnis" unterhalb des Menübands. Bei Hinweisen lautet der Status „Es liegen Prüfhinweise vor."; bei einem fehlerfreien Ergebnis erscheinen „Alle Einträge sind buchbar." und „Keine Probleme gefunden.". Hinweise zu Zeilen desselben Entwurfs werden auf der Entwurfskarte nicht noch einmal vollständig im Panel wiederholt; stattdessen erscheint „Die Prüfungshinweise werden an den markierten Posten in der Liste angezeigt." und die betroffenen Zeilen in der Liste sind markiert. Hinweise zu einem zugeordneten Split-Entwurf können dagegen im Panel stehen und über „Datensatz öffnen" zum jeweiligen Entwurf führen; solche Aufteilungshinweise erhalten den sichtbaren Zusatz „Aufteilung:". Schweregrade und Meldungstexte werden sprachlich aufbereitet angezeigt. Auf der Karte einer einzelnen Entwurfszeile werden die zugehörigen Hinweise direkt im Panel gezeigt. Das Panel kann immer mit „Schließen" geschlossen werden. Die Aktion „Fortfahren" erscheint nur, wenn die Buchung ausschließlich an freigebbaren Warnungen scheitert; bei mindestens einem Fehler bleibt die Buchung gesperrt. Beim direkten Buchen wird dasselbe Panel geöffnet, sobald die Buchung wegen Warnungen oder Fehlern nicht ausgeführt wurde.

Die Buchung eines Entwurfs oder einer Zeile ist gegen Mehrfachauslösung gesperrt. Während sie läuft, zeigt die Ribbon-Aktion „Buchung läuft" mit einem drehenden Ladesymbol und bleibt deaktiviert. Deaktivierte Buchungsaktionen erklären ihren Grund direkt am Ribbon-Eintrag: „Die Buchung wurde bereits verarbeitet." bei bereits verarbeiteten Vorgängen, „Dieser Kontoauszug wird zusammen mit dem zugeordneten Posten gebucht." bei einem als Aufteilung zugeordneten Kind-Entwurf und „Angekündigte Posten können erst gebucht werden, wenn die Bank sie ausgeführt hat." bei vorgemerkten Zeilen. Angekündigte Zeilen werden bei der Buchung des gesamten Entwurfs nicht mitgebucht; eine direkte Buchung dieser Zeile ist erst möglich, wenn sie nicht mehr angekündigt ist. Bei erfolgreicher Buchung werden die neuen Posten, die Kontosalden und die Summen der Auswertungen gemeinsam fortgeschrieben; sie können daher nicht dauerhaft voneinander abweichen. Konkurriert der Vorgang mit einer anderen Buchung oder Datenbankänderung, erscheint „Eine Buchung läuft bereits. Warten Sie deren Abschluss ab und wiederholen Sie die Aktion erst danach.“ — die angeforderte Buchung wurde dann nicht teilweise ausgeführt.

Die automatische Kontaktzuordnung erfolgt nur bei einem eindeutigen Treffer. Passen bei einer auszuwertenden Entwurfszeile mehrere Kontakte oder Alias-Muster gleichermaßen zum Empfänger oder — bei Zahlungsvermittlern — zum Verwendungszweck, übernimmt die Klassifizierung keinen Kontakt; die Zeile bleibt „Offen". Vorgemerkte Zeilen werden erst ausgewertet, wenn der Umsatz endgültig vorliegt. Auf der Karte der Entwurfszeile zeigt das Auswahlfeld „Kontakt" beim Fokussieren ohne eigene Sucheingabe genau diese zutreffenden Kontakte an. Zur besseren Unterscheidung können Kontakttyp, „Namens-Treffer", „Alias-Treffer" mit dem gefundenen Muster sowie Kategorie und Beschreibung in der Trefferzeile stehen. Sobald Sie Text eingeben, erscheint wieder die normale Kontaktsuche; bei langen Trefferlisten können Sie in der Auswahl scrollen.

Wählen Sie einen der angebotenen Kontakte aus und speichern die Zeile, wird sie kontiert. Diese bewusst gewählte Kontaktzuordnung ist anschließend geschützt: Sie bleibt auch erhalten, wenn der Entwurf später über die Ribbon-Aktion „Neu klassifizieren" erneut ausgewertet wird. Automatisch zugeordnete Kontakte dürfen dagegen bei einer späteren erneuten Klassifizierung weiterhin angepasst oder bei neuer Mehrdeutigkeit wieder entfernt werden.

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
- Ein Sparkasse-Umsatzexport wird hochgeladen; je enthaltenem Konto entsteht ein eigener Entwurf, nur die gebuchten Umsätze werden übernommen.
- Eine MT940-Textdatei der Sparkasse wird hochgeladen; alle Tagesblöcke der Datei werden zu einem Entwurf zusammengeführt.
- Ein camt.052-ZIP-Archiv der Sparkasse wird hochgeladen; je enthaltenem Konto entsteht ein eigener Entwurf, nur die gebuchten Umsätze werden übernommen.
- Ein unbekannter Händler wird anhand der bekannten Kontakte automatisch als Benutzerkontakt angelegt.
- Ein Sammelauszug erzeugt mehrere Entwürfe, die später einzeln zugeordnet werden können.
- Einzelne Entwurfszeilen werden vor der Verbuchung manuell korrigiert.
- Ein Empfänger wie „otto westlotto zahlung" passt zu zwei Kontakten; die Zeile bleibt zunächst offen, und die Karte bietet beide Kontakte im leeren Feld „Kontakt" zur Auswahl an.
- Die Kreditkartenabrechnung wird der Abbuchungszeile des Girokontos als Aufteilung zugeordnet und dadurch indirekt gebucht.
- Eine Zeile mit Verwendungszweck „Zinsgutschrift" wird per Kontierungsregel als Postenart „Zinsen" vorbelegt; der Anwender stellt sie auf der Zeilenkarte auf „Steuer" um, und die manuelle Wahl bleibt bei erneuter Klassifizierung erhalten.
- Mehrere Entwurfszeilen werden in einer Massenänderung bearbeitet, einzelne Zeilen zum Löschen vorgemerkt und neue Zeilen ergänzt.
- Mehrere Dateien werden als Massenimport mit Sicherheitszuordnung verarbeitet.
- Auf dem Smartphone zeigt eine Entwurfszeile Datum und Betrag nebeneinander sowie Kontakt, Sparplan und Wertpapier inklusive Buchungsart untereinander.
- Die Einträge eines Kontoauszug-Entwurfs werden als CSV- oder Excel-Datei exportiert, um sie extern auszuwerten.

## Einschränkungen

- Verbuchung ist an den Benutzer- und Kontokontext gebunden.
- Entwürfe eines Kreditkartenkontos können nicht eigenständig gebucht werden, sondern nur indirekt als Split einer Eltern-Auszugszeile; die Split-Zuordnung setzt einen als Zahlungsvermittler gekennzeichneten Kontakt auf der Eltern-Zeile voraus.
- Der Massenimport ist größenbegrenzt: maximal 50 Dateien je Vorgang, maximal 10 MB pro Datei und maximal 100 MB Gesamtinhalt. Sehr große Upload-Anfragen können zusätzlich insgesamt abgelehnt werden.
- Mehrdeutige Treffer in der bekannten-Kontakte-Liste erzeugen keine automatische Kontaktanlage.
- Bei mehreren passenden Kontakten gibt es keine zusätzliche Kennzeichnung in der Eintragsliste oder im Menüband; sichtbar ist der Status „Offen" sowie die Kandidatenauswahl auf der Karte der Entwurfszeile.
- Die angebotenen Kontaktkandidaten werden jeweils aktuell aus den vorhandenen Kontakten und Alias-Mustern bestimmt. Änderungen an Kontakt-Stammdaten oder Alias-Mustern können die angebotene Auswahl daher verändern.
- Vorgemerkte Entwurfszeilen werden bei der erneuten Klassifizierung nicht in ihrer Kontaktzuordnung verändert; die Auswertung erfolgt, sobald der Umsatz endgültig vorliegt.
- Validierungswarnungen können das Buchen blockieren, wenn nicht explizit freigegeben.
- Die Postenart ist in der Schnellbearbeitung und im Massenänderungsmodus nur lesend sichtbar; die manuelle Korrektur erfolgt ausschließlich über die Karte der Entwurfszeile. Bereits gebuchte Zeilen lassen sich dort nicht mehr ändern.
- Aus den Sparkasse-CSV-Exporten werden ausschließlich gebuchte Umsätze übernommen; vorgemerkte Umsätze bleiben unberücksichtigt. Enthält eine solche Datei keinen einzigen gebuchten Umsatz, entsteht kein Entwurf.
- Aus der MT940-Textdatei der Sparkasse werden ausschließlich gebuchte Umsätze (Transaktionscodes mit `N`-Kennung) übernommen; vorgemerkte Umsätze sowie Salden- und Metazeilen erzeugen keine Einträge. Enthält die Datei keinen einzigen gebuchten Umsatz, entsteht kein Entwurf.
- Aus dem camt.052-ZIP-Archiv der Sparkasse werden ausschließlich gebuchte Umsätze (Einträge mit dem Status `BOOK`) übernommen; vorgemerkte Umsätze sowie Salden- und Metainformationen erzeugen keine Einträge. Enthält das Archiv keinen einzigen gebuchten Umsatz, entsteht kein Entwurf. Enthält das Archiv Umsätze mehrerer Konten, entsteht je Konto ein eigener Entwurf.
- camt.052-Archive unterliegen beim Entpacken Schutzlimits (Archivgröße, Anzahl und Größe der Einträge, Kompressionsverhältnis); ein Archiv, das eine Grenze verletzt oder beschädigt ist, gilt als nicht erkannt.
- Andere Sparkasse-Exportformate — lose XML-Dateien und andere ZIP-Archive — werden derzeit nicht erkannt; für den Import sind die CSV-Umsatzexporte, die MT940-Textdatei oder das camt.052-ZIP-Archiv zu verwenden.
- In Sparkasse-CSV- und MT940-Exporten stehen die Jahreszahlen zweistellig in der Datei; Buchungstage ab dem Jahr 2050 würden der festen Interpretationsregel folgend ins 20. Jahrhundert gelegt.
- Die Anzahl exportierbarer Entwurfszeilen ist begrenzt (standardmäßig 50.000 Zeilen); bei Überschreitung wird der Export abgelehnt.
- Im CSV-Export werden Zellwerte, die Tabellenprogramme als Formel interpretieren würden (z. B. führendes `=`, `+`, `-`, `@`), mit einem führenden Apostroph entschärft; der Text bleibt lesbar.
