# Clarifications — Schritt 7

## C1: Gegenprobe-Semantik 107,86266 (Interpretationsklärung, nicht blockierend)

Die Projektleiter-Weisung „Der vorherige Ausreißerwert 107,86266 darf nicht mehr auftreten" steht im Widerspruch zu den verbindlichen Projektartefakten:

- `Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md`, Zeile 235: „S&P 500 (Gegenprobe: Bestand ohne Stornobuchungen) | 107,86266"
- Issue #734: „Bei einer reinen Nachbuchung vom 03.10.2022 ohne Storno liefert MCP den korrekten Wert 107,86266. Der Fehler tritt daher nicht generell bei Mengenaggregationen auf, sondern konkret in Verbindung mit Stornierungen."
- Projekt-`requirement.md`, Zeile 69: „die Gegenprobe ohne Storno bleibt 107,86266"
- `pending-verification.md`, Zeile 6: „Gegenprobe ohne Storno 107,86266 [sind] bestätigt oder Abweichungen sind erklärt"
- Die manuell validierte `Depotanalyse_2026.xlsx` weist den S&P-500-Bestand selbst mit 107,86266 als korrekt aus.

Fachliche Lesart: 107,86266 ist der KORREKTE S&P-500-Bestand. Die Position ist nicht stornobetroffen (0 eliminierte Paare in der unabhängigen Gegenprobe); der Wert ist eine positive Kontrolle — er muss nach dem Fix unverändert bestehen bleiben. Ein Abweichen von 107,86266 würde beweisen, dass die Korrektur überzogen eliminiert. Die Referenzdefinition ist vom Anwender verbindlich bestätigt und hat Vorrang vor der kürzeren Projektleiter-Formulierung. Die Verifikation prüft daher: S&P 500 = 107,86266 MUSS bestätigt werden; zugleich darf der Wert nirgendwo als Phantom-/Fehlbetrag einer anderen Position auftreten.

Eskalationsbedarf: nur falls die Pre-Release-Verifikation für S&P 500 einen von 107,86266 abweichenden Wert zeigt oder der Projektleiter auf der wörtlichen Lesart besteht — dann Anwender-Entscheidung einholen.

## C2: Berichtswerte-Zeitabhängigkeit (Verfahrenshinweis, nicht blockierend)

Die Referenzwerte wurden am 21.12.2026 validiert. Kursperformance bereinigt ist kursstandsabhängig; Nettoeinzahlungen/Nettodividenden sind kalenderjahresbezogen und damit innerhalb 2026 stabil, sofern keine neuen Buchungen eingehen. Die Pre-Release-Verifikation muss deshalb die Kurs-Stichtage der verwendeten Preise und etwaige Buchungen nach dem 21.12.2026 festhalten; legitimerweise zeitbedingte Abweichungen sind fachlich zu erklären statt als Fehler zu werten — oder der Abgleich erfolgt datenstandsgenau gegen den Referenzdatenbestand (Backup 21.12.2026) im identischen Pre-Release-Build.
