# Aufgabenliste – Anforderungsbearbeitung

Branch: `task/issue-652-19005dbca473420d965a9f7d494b191d-security-pbkdf2-iterationszahl`

Hinweis zur Ausführungsumgebung: Die in lifecycle.md referenzierten Slash-Kommandos (`/translate-requirements` u. a.) existieren in dieser Devin-CLI-Umgebung nicht als eigenständige Skills; die Schritte werden daher vom Hauptagenten inhaltlich ausgeführt. Für die unvoreingenommenen Prüfschritte (Plan-Check, Plan-Review, Code-Review) werden frische Subagenten eingesetzt. Diese Abweichung ist im Ergebnisbericht dokumentiert.

| Status | Schritt | Beschreibung | Artefakt |
|--------|---------|--------------|----------|
| [x] | 1 | Branch-Name ermitteln | – |
| [x] | 2 | Verzeichnisstruktur vorbereiten | `Docs/features/{branchname}/` |
| [x] | – | Einstiegspunkt ermitteln | – |
| [x] | 3 | Anforderung übersetzen | `requirement.md` |
| [x] | 4 | Bestandsaufnahme | `inventory.md` |
| [x] | 5 | Umsetzungsplanung | `plan.md` |
| [x] | 5a | Offene Punkte prüfen und ggf. Planung wiederholen | `plan.md` (aktualisiert) |
| [ ] | 5b | Plan gegen Anforderung und Testbedarf prüfen (Unteragent) | `plan-check.md` |
| [ ] | 5c | Planungscommit | – |
| [ ] | 6 | Implementierung | Codeänderungen |
| [ ] | 7 | Plan-Review (Unteragent, bedingt) | `review.md` |
| [ ] | 8 | Usability-Review (bei UI-Änderungen) | `review-usability.md` |
| [ ] | 9 | Code-Review (Unteragent) | `review-code.md` |
| [ ] | 9b | Lizenzprüfung der Abhängigkeiten | `license-check.md` |
| [ ] | 10 | Tests ausführen | `test-results.md` |
| [ ] | – | Iteration oder Abschluss entscheiden | – |
| [ ] | 11 | Folgeaufgaben dokumentieren (bei Schleifenabbruch) | `continue.md` |
| [ ] | 12 | Dokumentation erstellen | `Docs/help/` |
| [ ] | 12b | README aktualisieren | `README.md` |
| [ ] | 12c | Release Notes aktualisieren | `Docs/RELEASE_NOTES.md` |
| [ ] | – | Feature-Verzeichnis löschen | – |
| [ ] | – | Commit durchführen | – |
