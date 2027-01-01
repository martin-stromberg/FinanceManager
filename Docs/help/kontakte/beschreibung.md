← [Zurück zur Übersicht](index.md)

# Kontakte — Beschreibung

## Zweck

Kontakte dienen als Stammdaten für Zahlungsbeziehungen, Gruppierungen und automatische Zuordnungen aus Kontoauszügen.

## Funktionsweise

Kontakte und Kontaktkategorien werden in der Kontaktverwaltung gepflegt. Zusätzlich können Aliase pro Kontakt verwaltet, Kontakte zusammengeführt und Symbole hinterlegt werden.

Ein Kontaktsymbol wird als spezieller Anhang gespeichert und in den Kontaktansichten angezeigt. Unterstützte Bildanhänge schließen SVG-Symbole ein, sofern die Datei den Sicherheitsanforderungen entspricht.

Beim Kontoauszugsimport kann die Anwendung fehlende Kontakte aus einer mitgelieferten Programmliste bekannter Unternehmen und Alias-Muster automatisch anlegen. Die automatisch angelegten Kontakte werden als normale Benutzerkontakte gespeichert und erhalten die Aliasse aus der Definition.

Namen und Aliase steuern die automatische Kontakterkennung von Kontoauszugszeilen. Eine automatische Zuordnung erfolgt nur bei genau einem zutreffenden Kontakt. Passen mehrere Kontakte oder Alias-Muster gleichermaßen zum Empfänger oder — bei Zahlungsvermittlern — zum Verwendungszweck, bleibt die Entwurfszeile offen; die zutreffenden Kontakte werden dann auf der Karte der Entwurfszeile im leeren Feld „Kontakt" zur manuellen Auswahl angeboten. In diesem Fall wird auch kein bekannter Kontakt automatisch angelegt (siehe [Kontoauszüge und Import](../kontoauszuege-und-import/beschreibung.md)).

Auf der Kontaktkarte kann ein Kontakt über das Feld „Zahlungsvermittler" gekennzeichnet werden — etwa der Kreditkartenherausgeber. Nur Entwurfszeilen mit einem so gekennzeichneten Kontakt können einem anderen Entwurf als Eltern-Zeile einer Aufteilung (Split) zugeordnet werden (siehe [Kontoauszüge und Import](../kontoauszuege-und-import/beschreibung.md)).

Beim Zusammenführen zweier Kontakte werden vorhandene Zuordnungen auf den Zielkontakt übertragen. Der Schutz einer manuell gewählten Kontaktzuordnung in Kontoauszugszeilen bleibt dabei vor automatischer Reklassifizierung erhalten.

## Beispiele

- Ein Händler wird als Kontakt mit Kategorie angelegt.
- Ein Alias wird hinterlegt, damit eindeutig passende Importzeilen automatisch erkannt werden.
- Ein SVG-Logo wird als Symbol für einen Kontakt hochgeladen und in der Oberfläche angezeigt.
- Ein bekannter Händler wird beim Kontoauszugsimport automatisch aus der Programmliste angelegt, sofern die Zuordnung eindeutig ist.
- Mehrere passende Kontakte werden in einer offenen Kontoauszugszeile manuell unterschieden und einer davon ausgewählt.
- Zwei doppelte Kontakte werden zusammengeführt.

## Einschränkungen

- Aliaslisten sind kontakt- und benutzergebunden.
- Die zentrale Liste bekannter Kontakte ist eine Programmdaten-Datei und keine benutzerspezifische Pflegeoberfläche.
- Zusammenführungen wirken auf abhängige Zuordnungen und sollten nur gezielt eingesetzt werden.
