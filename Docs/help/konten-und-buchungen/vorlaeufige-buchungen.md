# Vorläufige Buchungen für Sparkonten

Für Sparkonten liegen echte Kontoauszüge oft erst mit deutlicher Verzögerung vor. Mit der Funktion **Vorläufige Buchungen** können bereits bekannte Umsätze vorab erfasst werden, bevor der tatsächliche Kontoauszug verfügbar ist.

## Aktion starten

Auf der Detailseite eines Bankkontos steht im Ribbon die Aktion **Vorläufige Buchungen erfassen** zur Verfügung. Sie erzeugt einen neuen, leeren Kontoauszug mit dem Merkmal **Vorläufige Buchungen** und öffnet ihn im Schnellbearbeitungsmodus.

## Merkmale

- Der Kontoauszug trägt die Beschreibung **Vorl. Buchungen vom {Datum}**.
- Beim Buchen werden die daraus entstehenden Posten als **Vorläufig** gekennzeichnet.
- Die Vorläufigkeit wird in den Postenübersichten **Bankkonten**, **Kontakte**, **Sparpläne** und **Wertpapiere** sichtbar dargestellt.

## Automatische Stornierung

Wird später ein echter Kontoauszug ohne Merkmal **Vorläufige Buchungen** für dasselbe Bankkonto gebucht, werden alle vorläufigen Posten automatisch storniert und ihre Beträge neutralisiert. Die stornierten Posten bleiben in den Übersichten als Storno erkennbar.

Diese Ersetzung gehört vollständig zur Verbuchung des echten Kontoauszugs: Die neuen Buchungen, die Neutralisierung der vorläufigen Beträge, die Kontosalden und die Summen der Auswertungen werden gemeinsam fortgeschrieben oder bei einem Fehler gemeinsam verworfen. Versuchen zwei Buchungsvorgänge gleichzeitig, dieselben vorläufigen Posten zu ersetzen, kann nur ein Vorgang gewinnen; der andere endet ohne Doppelstorno und kann nach Abschluss des ersten Vorgangs erneut ausgeführt werden.
