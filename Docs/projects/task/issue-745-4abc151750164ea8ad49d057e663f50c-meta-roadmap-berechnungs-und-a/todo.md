# Projekt-Todo: Roadmap Berechnungs- und Aggregationsarchitektur (#745)

Basisbranch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a`
Issue: `#745`

## Checkliste

- [x] Branchprüfung
- [x] Verzeichnis/Tracking
- [x] Einstiegspunkt
- [x] Anforderung
- [x] Bestandsaufnahme
- [x] Projektplan
- [x] Offene Punkte
- [x] Planprüfung
- [x] Planungscommit
- [x] Entwicklungsschritte-Tracking
- [x] Integrationsziel/Upstream-Abgleich
- [x] Verifikationsregister
- [ ] Entwicklungsschleife
- [ ] Projektarchiv
- [ ] Aufräumen
- [ ] Abschlusscommit

## Laufende Notizen

- 2026-12-26: Neues Projekt auf dem aktuellen Aufgabenbranch gestartet. Keine bestehenden Projektartefakte gefunden.

- 2026-12-26: `requirement.md` durch Übersetzungs-Subagent erstellt und vom Projektleiter geprüft; offene Punkte sind dort in Abschnitt 8.2 dokumentiert.

- 2026-12-26: `inventory.md` samt Detaildateien und Testnachweisen durch Bestandsaufnahme-Subagent erstellt und vom Projektleiter stichprobenartig geprüft. Ausgangstests: 3754/3754 regulär, 264/264 Integration, 340/340 E2E, 54/54 Node nach `npm ci`.

- 2026-12-26: `project-plan.md` durch Planungs-Subagent erstellt und vom Projektleiter geprüft. Neun entscheidungsbedürftige offene Punkte werden gebündelt an den Anwender eskaliert; Planprüfung erfolgt erst nach Klärung bzw. ausdrücklichem Fortfahren mit Annahmen.

- 2026-12-26: Anwenderantworten zu allen neun offenen Punkten erhalten und in `clarifications.md` dokumentiert; Plan wird nun aktualisiert.

- 2026-12-26: Erste Planprüfung lückenhaft; Lücken im Plan geschlossen und Bericht als `project-plan-check.1.md` archiviert. Neue Prüfung folgt.

- 2026-12-26: Aktualisierter Projektplan nach zweiter unabhängiger Prüfung mit Status `Projektplan vollständig` bestätigt.

- 2026-12-26: Planungscommit `c71e1160` erstellt; Schritte-, Verifikations- und Status-Tracking initialisiert (lokaler Generator nicht vorhanden, `status.html` direkt erzeugt).

- 2026-12-26: Entwicklungsschritt 1 als ausführbar gewählt und auf `In Arbeit` gesetzt; Schritt-Branch wird vorbereitet.

- 2026-12-26: Abnahmedurchlauf 1 für Schritt 1 mit zwei Abweichungen abgeschlossen; Korrektur in Commit `942fbf6c`; Bericht als `acceptance-schritt-1.1.md` archiviert. Abnahmedurchlauf 2 folgt.

- 2026-12-26: Entwicklungsschritt 1 im zweiten Abnahmedurchlauf vollständig erfüllt, in den Projekt-Basisbranch gemergt und Schritt-Branch gelöscht. Integrationsbuild `dotnet build FinanceManager.sln --no-restore`: Exit 0, 0 Fehler, 150 Warnungen.

- 2026-12-26: Entwicklungsschritt 2 als nächster abhängigkeitsfreier Schritt auf `In Arbeit` gesetzt; Schritt-Branch wird vorbereitet.
- 2026-12-28: Entwicklungsschritt 2 lifecycle-seitig abgeschlossen; Abschlusscommit `5d870002` auf dem Schritt-Branch. Der erste unabhängige Abnahmelauf wurde wegen ausbleibenden Artefaktfortschritts als gestört eingestuft; ein frischer Ersatzlauf erstellte `acceptance-schritt-2.md` mit Status `Anforderung erfüllt – externe Verifikation ausstehend`; der verspätet zurückgekehrte Erstlauf lieferte anschließend eine breitere eigene Nachweislage mit demselben Status und wurde dokumentiert abgeglichen.

- 2026-12-28: Projektleiter-Entscheidung zur Fortsetzung trotz ausstehender Verifikation: Alle vier lokal prüfbaren Schritt-2-Akzeptanzkriterien sind erfüllt; die einzige benannte externe Verifikation ist das CI-Coverage-Gate beim ersten Push/PR. Sie war bereits als `offen` in `pending-verification.md` registriert und bleibt ausdrücklich unbewiesen. Daher wird Schritt 2 mit `Verifikation=ausstehend` integriert, ohne dies als abgeschlossene Verifikation darzustellen.
- 2026-12-28: Abgleich der beiden Abnahmeläufe abgeschlossen: Ersatzlauf und verspäteter Erstlauf kommen für HEAD `5d870002` zum selben Status. Die Endfassung von `acceptance-schritt-2.md` nutzt den breiteren eigenen Nachweisumfang des Erstlaufs und dokumentiert die Projektleiter-Entscheidung zum UI-/Listen-Härtungsumfang transparent im Bericht.
- 2026-12-28: Entwicklungsschritt 2 mit Merge-Commit `53718896` in den Projekt-Basisbranch integriert. Integrationsnachweis am Merge-Stand: Build Exit 0 mit 0 Fehlern; 27/27 fokussierte Unit-Tests, 1/1 MCP-Integrationstest und 1/1 Browser-E2E-Test bestanden. Schritt-Branch anschließend mit `git branch -d` gelöscht. Upstream-Abgleich: `origin/staging` nicht fortgeschritten (`HEAD...origin/staging` → `17 0`), kein Upstream-Merge erforderlich.
- 2026-12-28: Entwicklungsschritt 3 gemäß Nutzerpräferenz ausgewählt und auf `In Arbeit` gesetzt; Abhängigkeit Schritt 2 ist fertig, Upstream-Abgleich ohne Mergebedarf (`HEAD...origin/staging` → `22 0`). Der dokumentierte Schritt-Branch wird vorbereitet.
- 2026-12-28: Externe Schritt-2-Verifikation erfüllt: PR-Lauf `52378719328` auf `627c30ba` ist vollständig erfolgreich; Coverage-Gate 88,9 % gegen 70 %, Coverage-Artefakt mit fünf Produktivassemblies ohne `FinanceManager.Tests`. `steps.md` und `pending-verification.md` wurden entsprechend aktualisiert. Hinweis: Der bewusst nicht blockierende E2E-Schritt meldete einen bereits in `staging` vorhandenen sprachabhängigen Einzeltestfehler (340/341).
