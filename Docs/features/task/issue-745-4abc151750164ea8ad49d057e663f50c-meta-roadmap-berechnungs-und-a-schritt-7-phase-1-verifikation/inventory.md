# Bestandsaufnahme — Schritt 7 Phase-1-Verifikation

Stand: 2026-12-31 (UTC). Umgebungsbeschreibung r2 geprüft am 2026-12-31 (Y:-NAS erreichbar, keine VPN-Störung).

## Ausgangszustand (selbst geprüft)

- Branch `task/…-schritt-7-phase-1-verifikation` ausgecheckt; einziger Zusatzcommit gegenüber dem Projekt-Basisbranch: `01867296` (projektinterne Buchführung „Schritt 7 in Arbeit"), keine Codeänderung.
- Projekt-Basisbranch remote (`origin/task/…-meta-roadmap-berechnungs-und-a`) steht auf `20b3e4f8` und enthält die vollständigen Schritte 1–6 (Nachweis: `git ls-remote`, `git log origin/staging..<base>`).
- Draft-PR #756 (Head: Basisbranch → `staging`) existiert; CI-Lauf `53026619756` seit 2026-12-31T19:37Z in progress. Der vorherige Lauf `52997424912` schlug ausschließlich am bekannten UserMaintenanceGate-Threading-Flake fehl (`AcquireAsync_ShouldSerializePerUser_WhenCalledConcurrently`), der mit `3facc3bb` bereits im aktuellen Head gehärtet ist; Lauf `53023839630` wurde durch Neu-Push abgebrochen (cancelled). Kein ungeklärter CI-Fehler offen.
- `origin/staging` steht auf `ad3a1056` (Dependabot). Letztes Pre-Release: `v1.40.0-rc.14` (2026-12-29) — enthält die Phase-1-Korrekturen noch nicht.
- Die Integration in `staging` ist noch nicht erfolgt: sämtliche Schritt-1–6-Commits erscheinen in `git log origin/staging..<base>`.

## Referenzartefakte (nicht versioniert, `_scratchpad/`, gitignore-bestätigt)

- `Depotanalyse_2026.xlsx` — maschinell ausgelesen (openpyxl). Bestätigt die validierten Bestände STOXX 168,12989, MSCI EM 61,30584, S&P 500 107,86266; Xtrackers ist in den Positionszeilen nicht enthalten (Nullbestand durch Abwesenheit belegt, konsistent mit acceptance-schritt-1.1.md). Summenzeilen: Kursperformance bereinigt 5.527,88 (gesamt, in allen Währungszeilen wiederholt), Dividenden-Summen 1.596,08 + 18,21 + 309,14 = 1.923,43 (netto).
- `repliziere_bericht.py` — ausgeführt gegen das lokale Referenzbackup `backup-20261221210831.ndjson` (Stichtag 2026-12-21). Die Replikation bildet die dokumentierte fehlerhafte Vor-Fix-Logik ab: Xtrackers-Phantomposition 60 × 152,16 = 9.129,60, STOXX 169,904, MSCI EM 79,0293, S&P 500 107,863 (unverändert korrekt), Netto-Einzahlungen 21.421,80, Dividenden brutto 2.197,62. Damit ist das Oracle funktionsfähig und die erwartete Abweichungsrichtung dokumentiert: Der korrigierte Pre-Release-Stand MUSS von diesen Replikationswerten in Richtung der Soll-Werte abweichen.
- Backup-Datenstand: 38.717 Postings, 42 Securities, 120.532 Kurse (`C:\Users\Martin\AppData\Local\Temp\fm-backup\backup-20261221210831.ndjson`, lokal vorhanden).

## Unabhängige Orakel-Gegenprobe (lokale Vorverifikation)

- `_scratchpad/verify_reference_positions.py` (vom Agenten erstellt, nicht versioniert) implementiert unabhängig die kanonische Semantik: Elimination vollständig bidirektional verlinkter Storno-Paare, Kauf mit Vorzeichen, Verkauf minus Betrag — geprüft gegen `SecurityValuationHelper.PositionQuantity`/`SecurityReversalResolver` (Anwendungscode, nur gelesen).
- Ergebnis gegen das reale Referenzbackup: STOXX 168,12989 (1 Paar eliminiert), MSCI EM 61,30584 (1 Paar), Xtrackers 0 (2 Paare), S&P 500 107,86266 (0 Paare) — ALLE VIER POSITIONEN EXAKT BESTÄTIGT. Die kanonische Semantik ist damit auf den realen Daten maschinell nachvollzogen; die Erwartungswerte für die Pre-Release-Verifikation sind unabhängig abgesichert.

## Verifikationswege

- MCP-Server `finance` ist in der Session registriert, aber beim ersten Zugriff nicht erreichbar (connect failure) — Zugangsproblem, kein Produktionsbeweis; Wiederholung zyklisch. Laut Umgebungsbeschreibung kann der MCP-Zugang zeitlich befristet sein/rotieren; anhaltender Ausfall ist Eskalationspunkt.
- Depotberichtswerte (Kursperformance bereinigt, Nettodividenden, Nettoeinzahlungen) sind über MCP nicht maschinell abrufbar — der MCP-Portfoliovertrag (#742) ist bewusst noch nicht aktiviert (Schritt 9). Sanktionierter Ausweichweg laut Umgebungsbeschreibung: lokale IIS-Installation mit dem Pre-Release-Build (win-x64 aus der Release-Generierung) plus produktivem Backup — dasselbe Build-Artefakt wie der Server, reale Daten.
- Positionswerte (STOXX/MSCI EM/Xtrackers/S&P 500) sind zusätzlich direkt über `fm_securities_analysis` am Testsystem prüfbar (sobald MCP erreichbar).

## Gegenprobe-Semantik (Klärungsbedarf dokumentiert)

Die Projektleiter-Weisung „Der vorherige Ausreißerwert 107,86266 darf nicht mehr auftreten" steht im Widerspruch zu den verbindlichen Projektartefakten (referenzdefinition.md Zeile 235, Issue #734: „liefert MCP den korrekten Wert 107,86266", requirement.md Zeile 69: „die Gegenprobe ohne Storno bleibt 107,86266"). Danach ist 107,86266 der KORREKTE S&P-500-Bestand (reine Nachbuchung ohne Storno) und eine positive Kontrolle: Der Wert muss nach dem Fix unverändert bestehen bleiben; ein Abweichen würde eine überzogene Storno-Elimination beweisen. Die Verifikation folglich: S&P 500 = 107,86266 MUSS bestätigt werden. Die Interpretation wird in `clarifications.md` festgehalten.

## relevante Schritt-5/6-Belege

- `acceptance-schritt-5.md` / Schritt-5-Featurebelege: Referenzwerte sind ausdrücklich der produktiven Verifikation in Schritt 7 vorbehalten.
- `acceptance-schritt-6.md` bzw. Schritt-6-Featurebelege: EUR-Referenzrechnung produktiv in pending-verification.md registriert; Nicht-Ziel „FX-/Kurseffekt-Trennung" ist Folgeissue (requirement.md Schritt 6, Zeilen 50/59).
