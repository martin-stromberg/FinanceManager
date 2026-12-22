# Aufgabenliste – Anforderungsbearbeitung

Branch: `task/issue-740-ad2696690af4447d9bcec688232222fb-bug-wertpapier-analysekette-ig`

| Status | Schritt | Beschreibung | Artefakt |
|--------|---------|--------------|----------|
| [x] | 1 | Branch-Name ermitteln | – |
| [x] | 2 | Verzeichnisstruktur vorbereiten | `docs/features/{branchname}/` |
| [x] | – | Einstiegspunkt ermitteln | – |
| [x] | 3 | Anforderung übersetzen (Unteragent) | `requirement.md` |
| [x] | 4 | Bestandsaufnahme (Unteragent) | `inventory.md`, `inventory/` |
| [x] | 5 | Umsetzungsplanung (Unteragent) | `plan.md` |
| [x] | 5a | Offene Punkte prüfen und ggf. Planung wiederholen | `plan.md` (aktualisiert) |
| [x] | 5b | Plan gegen Anforderung und Testbedarf prüfen (Unteragent) | `plan-check.md` (7 Durchläufe, zuletzt „vollständig") |
| [ ] | 5c | Planungscommit | – |
| [ ] | 6 | Implementierung (Unteragent) | Codeänderungen |
| [ ] | 7 | Plan-Review (Unteragent, bedingt) | `review.md` |
| [ ] | 8 | Usability-Review (Unteragent, bei UI-Änderungen) | `review-usability.md` |
| [ ] | 9 | Code-Review (Unteragent) | `review-code.md` |
| [ ] | 9b | Lizenzprüfung der Abhängigkeiten (Unteragent) | `license-check.md` |
| [ ] | 10 | Tests ausführen inkl. Sichtprüfung der Abnahme-Screenshots (Unteragent) | `test-results.md` |
| [ ] | – | Iteration oder Abschluss entscheiden | – |
| [ ] | 11 | Folgeaufgaben dokumentieren (bei Schleifenabbruch) | `continue.md` |
| [ ] | 12 | Dokumentation erstellen (Unteragent) | `docs/help/` |
| [ ] | 12b | README aktualisieren (Unteragent) | `README.md` |
| [ ] | 12c | Release Notes aktualisieren (Unteragent) | `docs/RELEASE_NOTES.md` |
| [ ] | – | Feature-Verzeichnis löschen | – |
| [ ] | – | Commit durchführen | – |

## Hinweis zur Anforderung

Der Anwender hat in der Anforderung ausdrücklich festgehalten: "Noch keine Implementierung beginnen. Die Umsetzung erfolgt erst nach ausdrücklicher Bestätigung durch den Anwender." Vor Schritt 6 (Implementierung) ist daher zwingend eine ausdrückliche Freigabe des Anwenders einzuholen — zusätzlich zur ohnehin vorgesehenen Bestätigung offener Punkte/Scope-Ausschlüsse in Schritt 5a.
