# Review der Verifikationsprotokolle (in-process) — Schritt 7

Hinweis gemäß todo.md: Reviews erfolgen in-process (Projektleiter-Vorgabe), da keine Subagenten-Spawn-Möglichkeit in diesem Kontext besteht. Dieses Review prüft die Verifikationsartefakte auf Vollständigkeit, maschinelle Reproduzierbarkeit und Konsistenz mit den verbindlichen Vorgaben (project-plan.md Schritt 7, plan.md dieses Schritts, AGENTS.md-Prozessregeln).

Status: vorbereitet — Endfassung nach Abschluss der Verifikationsläufe.

## Prüfpunkte (Checkliste)

| # | Prüfpunkt | Artefakt | Ergebnis |
|---|---|---|---|
| 1 | Sind alle sechs Referenzwerte maschinell reproduzierbar (Befehl + Ausgabe) abgeglichen? | verification-prerelease.md | offen |
| 2 | Ist die Gegenprobe S&P 500 = 107,86266 bestätigt und zugleich als Nicht-Phantom geprüft? | verification-prerelease.md | offen |
| 3 | Ist jede Abweichung entweder nicht vorhanden oder fachlich erklärt und zur Anwenderakzeptanz eskaliert (keine stille Korrektur)? | verification-prerelease.md / clarifications.md | offen |
| 4 | Reconciliationsnachweis vollständig: nicht blockierend, persistent protokolliert (alt/neu/diff je Konto), Benachrichtigung ausgelöst? | verification-reconciliation.md | offen |
| 5 | Ist die Verifikation gegen den tatsächlichen Pre-Release-Stand geführt (Tag/Commit-Zuordnung) und mit dem PR-Integrationsnachweis verknüpft? | integration-evidence.md | offen — blockiert durch C3 (Merge-Berechtigung) |
| 6 | Blocker-Harmonisierung #740/#734/#741 dokumentiert ohne erneute Implementierung/Blocker-Manipulation? | blocker-harmonisierung.md | erfüllt (Dokument vorhanden, konsistent mit Projektartefakten) |
| 7 | Checkboxen in #745 aktualisiert, Folgeissue FX-/Kurseffekt angelegt/zurückgestellt? | github-koordination.md | Folgeissue #762 angelegt; Checkboxen nach Verifikationsabschluss |
| 8 | Keine produktiven Finanzdaten in Repo-Artefakten (Snapshot-/Backup-Hygiene)? | alle | zu prüfen |
| 9 | MCP-Ausfall und Merge-Blocker als Zugangs-/Berechtigungsprobleme von Produktproblemen getrennt und eskaliert? | clarifications.md | erfüllt (C3, MCP-Hinweise) — Eskalation an Anwender offen |
| 10 | Lokale Vorverifikation vor dem Merge abgeschlossen und sauber? | verification-local.md | erfüllt |

## Feststellungen im Review

(werden bei der Endfassung eingetragen)
