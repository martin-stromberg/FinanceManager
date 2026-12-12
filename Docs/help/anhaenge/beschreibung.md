← [Zurück zur Übersicht](index.md)

# Anhänge — Beschreibung

## Zweck

Der Bereich verwaltet Dateien und URLs als Anhänge zu Fachobjekten (z. B. Kontakte, Konten, Sparpläne, Wertpapiere, einzelne Buchungen). Die Anhangsliste eines Eintrags lässt sich jeweils aus dessen Detailansicht über die Aktion „Anhänge“ öffnen.

## Funktionsweise

Anhänge können als Datei, Link oder Referenz zu Buchungen und anderen Einträgen abgelegt werden. Neben Upload und Download sind Metadatenpflege, Kategorisierung und Symbolzuordnungen möglich. Symbolanhänge können als Bilddateien, einschließlich sicherer SVG-Dateien, hochgeladen und in der Oberfläche angezeigt werden. Als Alternative zum eigenen Upload steht bei der Symbolwahl (etwa auf der Bankkonto-Karte) ein fester Satz von Standardbildern bereit; Standardbilder werden nicht als eigene Anhänge gespeichert und tauchen daher nicht in der Anhangsliste des Eintrags auf. Beim Löschen eines Anhangs erscheint eine Sicherheitsabfrage („Löschen bestätigen"), die oberhalb der geöffneten Anhangsliste liegt und bestätigt oder abgebrochen werden kann.

## Beispiele

- Vertragsdokument als Anhang zu einem Sparplan.
- Symbolgrafik als spezieller Anhang für einen Kontakt oder ein Wertpapier.
- SVG-Datei als Kontaktsymbol, wenn sie keine unsicheren Inhalte enthält.
- Nachträgliche Zuordnung eines Anhangs zu einer Kategorie.

## Einschränkungen

- Ein Anhang benötigt Inhalt, URL oder eine Referenz auf einen anderen Anhang.
- Zugriff ist an Entität und Benutzerkontext gebunden: Anhänge können nur im angemeldeten Zustand und ausschließlich vom Besitzer heruntergeladen werden; anonym weitergegebene Download-Links sind nicht möglich.
- Unsichere SVG-Inhalte werden beim Upload serverseitig abgelehnt.
- Uploads sind größenbegrenzt (standardmäßig 10 MB); dasselbe Limit gilt für Symbol-Uploads und den Kurs-CSV-Import bei Wertpapieren und Sparplänen.
