# Ausstehende externe Verifikationen

| Schritt | Akzeptanzkriterium | Fehlende Voraussetzung | Verantwortlicher Verifikationsschritt | Status | Nachweis / Entscheidung |
|---------|--------------------|------------------------|----------------------------------------|--------|--------------------------|
| 3 | Der einmalige Reconciliationslauf ist im ersten bereitgestellten Zielstand tatsächlich gelaufen, hat den Start nicht blockiert und Protokoll- sowie Benachrichtigungsergebnisse sind am realen Lauf geprüft. | Integrierter Pre-Release-Stand mit echten Bestandsdaten sowie Server-/Testsystemzugriff | 7 | offen |  |
| 5 | Referenzbestände STOXX 168,12989, MSCI EM 61,30584 und Xtrackers 0 sowie Gegenprobe ohne Storno 107,86266 sind bestätigt oder Abweichungen sind erklärt und akzeptiert. | Produktive oder bereitgestellte Referenzdaten und Pre-Release-Stand | 7 | offen |  |
| 6 | Die EUR-Berichtswerte der realen Referenzrechnung sind bestätigt oder Abweichungen sind fachlich erklärt und akzeptiert. | Produktive oder bereitgestellte Referenzdaten und Pre-Release-Stand | 7 | offen |  |
| 7 | Die Phase-1-Verifikation läuft gegen den tatsächlich im Pre-Release verfügbaren Stand; zugehörige PR-Integrationsnachweise gegen `staging` sind verknüpft. | Push, PRs gegen `staging`, erfolgreiche Checks, Admin-Merge, Pre-Release-Generierung sowie MCP-/Testsystemzugriff | 7 | offen |  |
| 7 | Nur falls Abweichungen auftreten: Jede Abweichung ist vom Anwender ausdrücklich akzeptiert. | Ausdrückliche Anwenderentscheidung im Abweichungsfall | 7 | offen |  |
| 7 | Checkboxen in #745 sind entsprechend dem integrierten Stand aktualisiert und das Folgeissue zur FX-/Kurseffekt-Trennung ist angelegt oder bewusst zurückgestellt. | GitHub-Schreibzugriff auf Issue #745 und Issue-Anlage | 7 | offen |  |
| 8 | End-to-end-Entdeckbarkeit, reale MCP-Aufrufbarkeit, Berechtigungsdurchgriff und numerische Gleichheit mit dem öffentlichen REST-Ergebnis werden erst nach Aktivierung abgenommen. | Aktivierungs- und Veröffentlichungsfreigabe nach #741 | 9 | offen |  |
| 9 | Die #742-Aktivierung erfolgt nur mit positiver erneuter Owner-Freigabe; sonst ist die Nicht-Aktivierung dokumentiert. | Erneute ausdrückliche Owner-Freigabe nach Nachweis zu #741 in `staging` und erfolgreicher oder akzeptierter Phase-1-Verifikation | 9 | offen |  |
| 10 | Der Stakeholder-Status in #745 ist entsprechend dem tatsächlich integrierten Phase-2-Stand aktualisiert. | GitHub-Schreibzugriff auf Issue #745 | 10 | offen |  |
| 10 | Für Phase-2-Artefakte ist dokumentiert, welche Umsetzungen in `staging` integriert und im Pre-Release verfügbar sind und welche Integration noch aussteht. | Remote-Stand von `staging`, PR-Integrationen und Pre-Release-Generierung | 10 | offen |  |
| 12 | Alle freigegebenen Umsetzungsumfänge sind jeweils mit PR gegen `staging` nachweisbar in das Pre-Release eingeflossen. | Remote-Stand von `staging` und erfolgreiche Pre-Release-Generierung | 12 | offen |  |
| 12 | Die Checkboxen in #745 spiegeln den tatsächlich integrierten Stand oder alle Abweichungen sind erklärt. | GitHub-Schreibzugriff auf Issue #745 | 12 | offen |  |
| 12 | Das Folgeissue zur Duplikat-Heuristik ist separat angelegt oder dokumentiert zurückgestellt; das Folgeissue zur FX-/Kurseffekt-Trennung ist nachverfolgt. | GitHub-Issue-Anlage und Issue-Nachverfolgung | 12 | offen |  |
| 12 | Es wurde kein Main-Merge als Projektaufgabe ausgeführt und keine Main-Promotion als Meta-Abnahmevoraussetzung behandelt. | Remote-Verlauf von `main` und `staging` über GitHub-Zugriff | 12 | offen |  |
