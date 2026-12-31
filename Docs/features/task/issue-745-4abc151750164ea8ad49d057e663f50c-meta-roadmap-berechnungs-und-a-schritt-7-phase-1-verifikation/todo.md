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
| [~] | 7 | PR #756: Checks erfolgreich (alle pass 20:37 UTC); Admin-Merge BLOCKIERT — Berechtigung eskaliert (clarifications.md C3) | `integration-evidence.md` |
| [ ] | 8 | Pre-Release-Generierung und Testsystem-Stand prüfen | `integration-evidence.md` |
| [ ] | 9 | Pre-Release-Verifikation: sechs Referenzwerte + Gegenprobe über MCP/Testsystem | `verification-prerelease.md` |
| [ ] | 10 | Reconciliationsnachweis (nicht blockierend, persistent, Benachrichtigung) | `verification-reconciliation.md` |
| [x] | 11 | Blocker-Harmonisierung #740/#734/#741 dokumentieren | `blocker-harmonisierung.md` |
| [ ] | 12 | Checkboxen in #745 aktualisieren | `github-koordination.md` |
| [x] | 13 | Folgeissue FX-/Kurseffekt-Trennung angelegt: #762 | `github-koordination.md` |
| [ ] | 14 | Review der Protokolle (in-process) | `review.md` |
| [ ] | 15 | Projektartefakte nachführen (pending-verification.md, steps.md, integration.md) | Projekt-Docs |
| [ ] | 16 | Abschlussbericht an Projektleiter | – |
