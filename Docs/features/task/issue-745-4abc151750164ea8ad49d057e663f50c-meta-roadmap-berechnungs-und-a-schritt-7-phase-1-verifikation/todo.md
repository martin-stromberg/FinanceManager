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
| [x] | 8 | Pre-Release v1.40.0-rc.15 generiert (Run 53041687385, 22:38 UTC), Tag=Merge-Commit ad631956, Assets+update.json vorhanden; Testsystem-Stand: noch rc.14, Auto-Update-Fenster 03:00 UTC | `integration-evidence.md` |
| [~] | 9 | Pre-Release-Verifikation: lokale Dress-Rehearsal + **originales Release-Artefakt rc.15** abgeschlossen (Positionen 4/4 exakt, Nettodividenden exakt; Nettoeinzahlungen/Kursperformance eskaliert C6; Frankfurter-Defekt C4); produktiver Teil wartet auf Update (03:00 UTC-Fenster) | `verification-prerelease.md` |
| [~] | 10 | Reconciliationsnachweis: Generalprobe lokal ERBRACHT (alle 3 Kriterien); produktiver Erstlauf-Nachweis wartet auf Update; Randfalllücke C5 eskaliert | `verification-reconciliation.md` |
| [x] | 11 | Blocker-Harmonisierung #740/#734/#741 dokumentieren | `blocker-harmonisierung.md` |
| [x] | 12 | Checkboxen in #745 aktualisiert: #735/#734 erledigt, #741 integriert mit Klärungsvorbehalt (C4/C6), #762-Verweis | `github-koordination.md` |
| [x] | 13 | Folgeissue FX-/Kurseffekt-Trennung angelegt: #762 | `github-koordination.md` |
| [x] | 14 | Review der Protokolle (in-process) — Endfassung mit 6 Feststellungen | `review.md` |
| [x] | 15 | Projektartefakte nachgeführt: pending-verification.md (Status+Nachweise), integration.md (Merge-Doku, neuer Draft-PR ab Schritt 8), step-progress.md (Zwischenstand) | Projekt-Docs |
| [ ] | 16 | Abschlussbericht an Projektleiter | – |
