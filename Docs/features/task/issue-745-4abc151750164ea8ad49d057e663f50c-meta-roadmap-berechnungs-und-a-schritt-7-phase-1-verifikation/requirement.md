# Anforderung: Schritt 7 — Phase-1-Pre-Release-Verifikation und erster Phasenabschluss

Anforderungstyp: Verifikations- und Koordinationsschritt (kein Feature-Wunsch, keine Implementierung)
Quelle: Projektplan Meta-Projekt #745, Schritt 7 (`Docs/projects/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a/project-plan.md`, Zeilen 122–135) sowie `pending-verification.md` (registrierte ausstehende Verifikationen der Schritte 3, 5, 6).

## Auftrag

Nach den Korrekturen des Buchungskerns (Schritt 2), des Integritätsmonitors mit Reconciliationslauf (Schritt 3), der Wertpapierpositionen (Schritt 5) und der FX-Bewertung (Schritt 6) sowie unter Einbezug des bereits erledigten #740 ist die verbindliche Phase-1-Verifikation gegen die unabhängige Referenzrechnung des Anwenders durchzuführen — gegen den Pre-Release-Stand, nicht gegen einen rein lokalen Entwicklungsstand.

## Verbindliche Referenzwerte für 2026

| Wert | Soll |
|---|---|
| Kursperformance bereinigt | +5.527,88 EUR |
| Nettodividenden | +1.923,43 EUR |
| Nettoeinzahlungen | ~~21.421,80 EUR~~ **SUPERSEDED** — durch Anwenderentscheidung C6 (2026-12-31, siehe clarifications.md) verworfen: Der Wert steht nicht in der validierten xlsx, sondern stammte aus der naiven Programmreplikation. Kanonische Referenz: 19.283,22 EUR inkl. Gebühren (gebührenexklusiv 19.221,80 EUR) |
| Soll-Bestand STOXX | 168,12989 |
| Soll-Bestand MSCI EM | 61,30584 |
| Soll-Bestand Xtrackers | 0 |
| Gegenprobe S&P 500 (Bestand ohne Stornobuchungen, positive Kontrolle) | 107,86266 |

## Aufgaben (verbindlich aus Projektplan und Projektleiter-Auftrag)

1. Maschinell reproduzierbarer Abgleich der sechs Referenzwerte gegen den Pre-Release-Stand. Referenzartefakte `_scratchpad/Depotanalyse_2026.xlsx` und `_scratchpad/repliziere_bericht.py` sind maschinell zu nutzen (Python vorhanden), werden aber nicht ins Repository kopiert.
2. Verifikationsweg: Push der Branches, PR gegen `staging` (Draft PR #756), nach erfolgreichen Checks Admin-Merge, Prüfung der Pre-Release-Generierung sowie des Laufs im Testsystem über MCP `finance`. Der Merge erfolgt erst nach sauberer lokaler Vorverifikation; die Reihenfolge ist im Protokoll zu dokumentieren.
3. Reconciliationsnachweis: einmaliger Reconciliationslauf des Buchungskerns ist real gelaufen, hat den Start nicht blockiert, wurde persistent protokolliert und hat die Benachrichtigung ausgelöst (Präzisierung aus Schritt-3-Abnahme beachten: Completed-Status, Protokolleinträge mit alt/neu/Differenz je Konto, Watchdog-Beobachtung im Dauerbetrieb, EF-Migrationssperren-Risiko).
4. Blocker-Harmonisierung: Abweichung zwischen fachlich erledigtem #740 und formal offener GitHub-Blockerwirkung sowie fachliche Entblockung von #734/#741 dokumentieren — ohne #740 erneut zu implementieren und ohne Blocker-Beziehungen zu ändern.
5. Checkboxen in Issue #745 entsprechend dem integrierten Stand aktualisieren (autorisiert); Folgeissue zur FX-/Kurseffekt-Trennung nach #741 anlegen oder Zurückstellung dokumentieren — keine Implementierung in diesem Projekt.
6. Abweichungsdisziplin: Abweichungen werden nicht still korrigiert, sondern fachlich erklärt und dem Anwender zur Akzeptanz vorgelegt (Eskalation an Projektleiter, `clarifications.md`). Bei sechs übereinstimmenden Werten entfällt die externe Abnahme.

## Scope-Ausschlüsse

- Keine Änderung von Berechnungslogik, keine Korrektur realer Depotdaten.
- Keine erneute Implementierung von #740; keine Implementierung von #738 oder der Folgeissues.
- Keine Main-Promotion; der PR nach `main` bleibt Aufgabe des Anwenders.
- Keine produktiven Finanzdaten in Repository-Artefakten, Tickets oder Logs; nur bereinigte, nicht-sensitive Nachweiswerte.
