# Aufgabenliste – Anforderungsbearbeitung

Branch: `fix/frankfurter-fx-v1-pfad`

Hinweis: Der Anwender hat für diesen Schnellkorrektur-Lauf ausdrücklich angeordnet, dass
Reviews IN-PROCESS (derselbe Agent, frische Lektüre) erfolgen und keine headless
CLI-Subprozesse/ Unteragenten gestartet werden. Alle Schritte werden daher vom
Lifecycle-Agenten selbst mit frischer Lektüre je Artefakt ausgeführt; die fachlichen
Prüfinhalte der Schritte bleiben unverändert verbindlich.

| Status | Schritt | Beschreibung | Artefakt |
|--------|---------|--------------|----------|
| [x] | 1 | Branch-Name ermitteln | – |
| [x] | 2 | Verzeichnisstruktur vorbereiten | `Docs/features/fix/frankfurter-fx-v1-pfad/` |
| [x] | – | Einstiegspunkt ermitteln | – |
| [x] | 3 | Anforderung übersetzen | `requirement.md` |
| [x] | 4 | Bestandsaufnahme | `inventory.md` |
| [x] | 5 | Umsetzungsplanung | `plan.md` |
| [x] | 5a | Offene Punkte prüfen und ggf. Planung wiederholen | `plan.md` |
| [ ] | 5b | Plan gegen Anforderung und Testbedarf prüfen | `plan-check.md` |
| [ ] | 5c | Planungscommit | – |
| [ ] | 6 | Implementierung testgetrieben (Fehlerbericht → fix-with-test) | Codeänderungen |
| [ ] | 7 | Plan-Review | `review.md` |
| [ ] | 8 | Usability-Review (bei UI-Änderungen) | `review-usability.md` |
| [ ] | 9 | Code-Review | `review-code.md` |
| [ ] | 9b | Lizenzprüfung der Abhängigkeiten | `license-check.md` |
| [ ] | 10 | Tests ausführen inkl. realer Abnahme der externen Schnittstelle | `test-results.md` |
| [ ] | – | Iteration oder Abschluss entscheiden | – |
| [ ] | 11 | Folgeaufgaben dokumentieren (bei Schleifenabbruch) | `continue.md` |
| [ ] | 12 | Dokumentation erstellen/aktualisieren | `Docs/help/` |
| [ ] | 12b | README aktualisieren | `README.md` |
| [ ] | 12c | Release Notes aktualisieren | `Docs/RELEASE_NOTES.md` |
| [ ] | – | Abschließendes Code-Review einschließlich Strukturprüfung des endgültigen Diffs | `review-code.md` |
| [ ] | – | Feature-Verzeichnis löschen | – |
| [ ] | – | Commit durchführen (lokal, KEIN Push — Anwender koordiniert PR) | – |
