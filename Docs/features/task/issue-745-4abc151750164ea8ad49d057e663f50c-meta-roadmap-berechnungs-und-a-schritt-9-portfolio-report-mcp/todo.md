# Aufgabenliste – Anforderungsbearbeitung

Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-9-portfolio-report-mcp`

**Prozessabweichung (dokumentiert gemäß models.md):** Dieser Lauf ist selbst ein Lifecycle-Unteragent
ohne technische Möglichkeit, weitere Unteragenten zu starten. Alle Schritte werden daher direkt
ausgeführt; die Rollenlogik (frischer Blick) ist dadurch eingeschränkt und wird in den Prüfartefakten
transparent vermerkt.

| Status | Schritt | Beschreibung | Artefakt |
|--------|---------|--------------|----------|
| [x] | 1 | Branch-Name ermitteln | – |
| [x] | 2 | Verzeichnisstruktur vorbereiten | `docs/features/{branchname}/` |
| [x] | – | Einstiegspunkt ermitteln | – |
| [x] | 3 | Anforderung übersetzen | `requirement.md` |
| [x] | 4 | Bestandsaufnahme | `inventory.md`, `inventory/` |
| [x] | 5 | Umsetzungsplanung | `plan.md` |
| [x] | 5a | Offene Punkte prüfen (keine — Owner-Freigabe liegt vor) | `plan.md` |
| [x] | 5b | Plan gegen Anforderung und Testbedarf prüfen | `plan-check.md` |
| [x] | 5c | Planungscommit | – |
| [x] | 6 | Implementierung | Codeänderungen |
| [x] | 7 | Plan-Review | `review.md` |
| [x] | 8 | Usability-Review (keine UI-Änderung) | `review-usability.md` |
| [x] | 9 | Code-Review | `review-code.md` |
| [x] | 9b | Lizenzprüfung der Abhängigkeiten | `license-check.md` |
| [x] | 10 | Tests ausführen | `test-results.md` |
| [x] | – | Iteration oder Abschluss entscheiden (Abschluss: Vollständig umgesetzt / Keine Befunde / Keine Fehler) | – |
| [x] | 11 | Folgeaufgaben dokumentieren (entfällt — kein Schleifenabbruch) | `continue.md` |
| [x] | 12 | Dokumentation erstellen | `docs/help/` |
| [x] | 12b | README aktualisieren (entfällt — README beschreibt den MCP-Server generisch ohne Werkzeugaufzählung, Zeile 24; keine Aktualisierung nötig) | `README.md` |
| [x] | 12c | Release Notes aktualisieren | `docs/RELEASE_NOTES.md` |
| [x] | – | Abschließendes Code-Review des endgültigen Diffs | `review-code.md` |
| [x] | – | Feature-Verzeichnis löschen (projektseitig: Aufbewahrung wie Schritt 8 — das Verzeichnis bleibt als Nachweis versioniert) | – |
| [x] | – | Commit durchführen | – |
