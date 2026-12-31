# Verifikationsplan — Schritt 7 Phase-1-Pre-Release-Verifikation

## Systemform und Pflichtstufe

Verifikations- und Koordinationsschritt ohne Produktivcode-Änderung. Bewertung der vier Dienstkriterien: (1) unbeaufsichtigter Dauerbetrieb — Nein, dieser Schritt erzeugt keinen neuen Betrieb; (2) zeitliche Korrektheit — Nein für den Schritt selbst; der zu prüfende Reconciliationslauf/Watchdog ist Gegenstand der Verifikation, nicht neuer Scope; (3) Wiederanlauf — Nein; (4) mehrgliedrige Kette über Verantwortungsgrenzen — Ja, der Verifikationsnachweis selbst läuft über GitHub-CI → Release-Generierung → Testsystem, jedoch ohne neuen Dauerbetrieb. Einstufung: Stufe 3 (Verifikations-/Dokumentationsschritt) — die Kettenmatrix wird für die Verifikationskette selbst einmalig im Protokoll geführt; Kalenderzeit-Gatter entfallen, da kein neuer Dauerbetrieb geschaffen wird; der Watchdog-Dauerbetrieb des Buchungskerns bleibt als registriertes Alt-/Folgeglied der Schritt-3-Präzisierung sichtbar unbewiesen (Beobachtungsumfang dieses Schritts: der reale Erstlauf, nicht der mehrtägige Dauerbetrieb).

## Offene Punkte

Keine. Scope-Ausschlüsse: siehe requirement.md (keine Implementierung, keine Main-Promotion, keine Datenkorrektur).

## Verifikationsreihenfolge (verbindlich, wird im Protokoll dokumentiert)

1. **Lokale Vorverifikation (vor Merge):** maschineller Abgleich soweit lokal möglich — Oracle-Auswertung der Referenzartefakte und unabhängige Positionsgegenprobe (bereits ausgeführt, siehe inventory.md/verification-local.md). Merge erst nach sauberer Vorverifikation.
2. **CI-Gate:** PR-Checks #756 vollständig erfolgreich (spaltengenaues Polling, kein --watch).
3. **Admin-Merge** PR #756 nach `staging` (hochwirksamer Schritt; danach läuft der Reconciliationslauf produktiv — ausdrücklich vom Anwender am 2026-12-26 autorisierter Weg).
4. **Pre-Release-Nachweis:** Generierung eines neuen Pre-Release aus `staging` prüfen (Tag/Commit-Zuordnung).
5. **Testsystem-Verifikation über MCP `finance`:** Stand des Systems (Version/Commit), Reconciliationslauf-Nachweis, Positionswerte via `fm_securities_analysis`.
6. **Berichtswerte:** Depotbericht gegen die drei EUR-Referenzwerte — primär über den Pre-Release-Build mit realem Datenbestand (lokale IIS-Installation mit identischem Release-Artefakt + produktivem Backup als dokumentierter, sanktionierter Weg; alternativ MCP-sofern ein Berichtspfad existiert). Gegenprobe der vier Positionswerte am selben Stand.
7. **Gegenprobe-Replikation:** `repliziere_bericht.py` gegen ein frisches Backup des neuen Stands — die fehlerhafte Replikation muss nun von den Programmwerten in Richtung der Soll-Werte abweichen (Erfolgsnachweis laut Skript-Header).
8. **Koordination:** Blocker-Harmonisierung dokumentieren, Checkboxen in #745 setzen, Folgeissue FX-/Kurseffekt-Trennung anlegen oder Zurückstellung dokumentieren.
9. **Abweichungsdisziplin:** jede Abweichung Ist≠Soll stoppt den Abschluss und wird in clarifications.md eskaliert — keine stille Korrektur.

## Akzeptanzszenarien

- Happy Path: alle sechs Referenzwerte stimmen am Pre-Release-Stand überein (Toleranz: exakt auf die dokumentierten Nachkommastellen; Geldbeträge ±0,01 EUR Rundung), die Gegenprobe S&P 500 bestätigt 107,86266, der Reconciliationslauf ist nachweisbar gelaufen (nicht blockierend, persistent, Benachrichtigung), Checkboxen/Folgeissue erledigt — externe Abnahme entfällt.
- Abweichungspfad: mindestens ein Wert weicht ab → fachliche Erklärung, Eskalation in clarifications.md/continue.md, kein Abschluss ohne Anwenderakzeptanz.

## Stabilitätsbilanz

Berührte Bestandsfunktionen: keine — der Schritt ändert keinen Code. Indirekt wirksam: der Merge aktiviert erstmals produktiv die Schritt-2/3/5/6-Logik; Regressionsschutz sind die vollständigen CI-Suiten (4.339 Unit/308 Integration laut Schritt-6-Abnahme) plus der Reconciliationslauf selbst als Konsistenzherstellung. Restlücke: mehrtägiger Watchdog-Dauerbetrieb und 24h-Wiederholregel bleiben dem Dauerbetrieb vorbehalten und werden als unbewiesen ausgewiesen.

## Interferenz

Gemeinsam genutzter Desktop, keine parallelen dotnet-Builds geplant; der Merge und das Pre-Release sind sequenziell; MCP-Zugriffe rein lesend mit Ausnahme der ausdrücklich autorisierten Update-Steuerung. Keine Fehler-Injektionen in Produktion.
