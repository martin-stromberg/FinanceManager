# Anforderung – Schritt 2: Symbolbild-Upload in der Wertpapierkategorie-Detailansicht (Issue #625)

## Quelle

Issue https://github.com/martin-stromberg/FinanceManager/issues/625: „fix: Symbolbild bei Wertpapierkategorien nicht änderbar"

## Fehlerbeschreibung (aus dem Issue)

In der Wertpapierkategorie-Detailansicht (Karte):

1. Die Auswahl einer neuen Bilddatei für das Symbol wird **nicht als Änderung erkannt** — der Speichern-Button bleibt deaktiviert.
2. Umgeht man die Prüfung (z. B. durch Neueintragen des Namens) und speichert, wird **nur der Name persistiert — der Upload des Bildes erfolgt nicht**.

Erwartetes Verhalten: Die ausgewählte Bilddatei wird als Symbol der Wertpapierkategorie hinterlegt und angezeigt; die Dateiauswahl aktiviert den Speichern-Button.

## Ziel

- Die Dateiauswahl für das Symbol gilt als Änderung und aktiviert den Speichern-Button (Dirty-Tracking/Änderungserkennung der Karte).
- Beim Speichern wird die ausgewählte Bilddatei tatsächlich hochgeladen/persistiert und das Symbol anschließend angezeigt.
- Verhalten konsistent zu anderen Karten mit Symbol-Upload (z. B. Wertpapiere) — gleiche Problematik, gleiche Lösung.

## Nicht-Ziele

- Keine Änderung am Symbol-Upload anderer Entitäten, sofern sie korrekt funktionieren (Referenzverhalten: Wertpapier-Karte).
- Kein Umbau des Upload-Mechanismus (bestehende Infrastruktur `AssignNewSymbolAsync` o. ä. bleibt das Mittel).

## Akzeptanzkriterien

- Dateiauswahl aktiviert den Speichern-Button ohne weitere Eingabe.
- Speichern persistiert das Symbol; nach dem Speichern wird das neue Symbol angezeigt.
- Name-Änderung und Symbol-Änderung können unabhängig voneinander gespeichert werden.
- Unit-Tests (Dirty-Flag/Änderungserkennung + Speicherpfad) und E2E-/Abnahme-Nachweis (Screenshot mit neuem Symbol nach Upload).

## Status-Dokumentation

Status der Aufgabe wird im Issue #625 dokumentiert (Bundle-Regel).
