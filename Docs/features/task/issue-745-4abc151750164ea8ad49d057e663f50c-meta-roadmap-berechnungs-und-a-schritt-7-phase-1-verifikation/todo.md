# Aufgabenliste – Anforderungsbearbeitung (Verifikationsschritt, angepasster Lifecycle)

Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-7-phase-1-verifikation`

Hinweis: Dies ist ein Verifikations- und Phasenabschluss-Schritt ohne Implementierung. Der Lifecycle ist sinngemäß angepasst: Planung, Durchführung der Verifikation, Review der Protokolle, Dokumentation. Reviews erfolgen in-process (Projektleiter-Vorgabe), da keine Subagenten-Spawn-Möglichkeit in diesem Kontext besteht.

| Status | Schritt | Beschreibung | Artefakt |
|--------|---------|--------------|----------|
| [x] | 1 | Branch-Name ermitteln | – |
| [x] | 2 | Verzeichnisstruktur vorbereiten | Feature-Verzeichnis |
| [x] | 3 | Anforderung übersetzen (aus Projektplan Schritt 7 übernommen) | `requirement.md` |
| [x] | 4 | Bestandsaufnahme (Projektartefakte, Referenzartefakte, CI-/PR-Stand) | `inventory.md` |
| [x] | 5 | Verifikationsplanung | `plan.md` |
| [x] | 6 | Lokale Vorverifikation: Referenzartefakte maschinell ausgewertet (Oracle), Positionen unabhängig bestätigt | `verification-local.md` |
| [x] | 7 | PR #756: Checks erfolgreich; Admin-Merge durch Anwender 21:32 UTC (C3 erledigt), Merge-Commit ad631956 | `integration-evidence.md` |
| [x] | 8 | Pre-Release v1.40.0-rc.15 generiert (Run 53041687385, 22:38 UTC), Tag=Merge-Commit ad631956, Assets+update.json vorhanden; Testsystem-Stand inzwischen: produktiv rc.15 installiert (02:01 UTC) | `integration-evidence.md` |
| [x] | 9 | Pre-Release-Verifikation: lokale Dress-Rehearsal, **originales Release-Artefakt rc.15** und produktiver rc.15-Nachweis abgeschlossen (Update 02:01 UTC, Positionen 4/4 exakt, Security-Aggregate driftfrei, neue MCP-Werkzeuge live); Nettoeinzahlungen/Kursperformance fachlich zerlegt/eskaliert C6/C7; Frankfurter-Defekt C4 | `verification-prerelease.md` |
| [x] | 10 | Reconciliationsnachweis: Generalprobe lokal und produktiver Erstlauf nach rc.15-Update ERBRACHT (Completed-Task, persistente Benachrichtigung, 11/11 Salden exakt); MCP-Protokoll-Endpunktbeschränkung dokumentiert; Randfalllücke C5 eskaliert/entschieden | `verification-reconciliation.md` |
| [x] | 11 | Blocker-Harmonisierung #740/#734/#741 dokumentieren | `blocker-harmonisierung.md` |
| [x] | 12 | Checkboxen in #745 aktualisiert: #735/#734 erledigt, #741 integriert mit Klärungsvorbehalt (C4/C6), #762-Verweis | `github-koordination.md` |
| [x] | 13 | Folgeissue FX-/Kurseffekt-Trennung angelegt: #762 | `github-koordination.md` |
| [x] | 14 | Review der Protokolle (in-process) — Endfassung mit 6 Feststellungen | `review.md` |
| [x] | 15 | Projektartefakte nachgeführt: pending-verification.md (Status+Nachweise inkl. produktivem rc.15-Nachweis), integration.md (Merge-/Update-Doku, neuer Draft-PR ab Schritt 8), step-progress.md (Endstand) | Projekt-Docs |
| [x] | 16 | Abschlussbericht an Projektleiter | Gesprächsabschluss |
