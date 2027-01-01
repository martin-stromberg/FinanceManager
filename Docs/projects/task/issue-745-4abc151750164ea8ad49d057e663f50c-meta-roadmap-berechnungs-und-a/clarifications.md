# Klärungen der offenen Projektpunkte

Stand: 2026-12-26, Antworten des Anwenders im Dialog. Diese Datei dokumentiert die verbindlichen Entscheidungen zur Weiterverarbeitung im Projektplan.

## Verbindliche Antworten

1. **#734-Altbestands-/Filtersemantik:** Die Empfehlung aus dem Projektplan wird übernommen: Vollständig bidirektional verlinkte Paare werden auch bei Vorzeichenanomalien als Ganzes eliminiert und zusätzlich als Dateninkonsistenz ausgewiesen, wenn ihre Werte anomal sind. Einseitige, unvollständige oder nicht eindeutig zuzuordnende Reste werden nicht ausgeschlossen oder geraten, sondern zunächst wie aktive Buchungen behandelt und sichtbar als Inkonsistenz markiert. Historische Verkaufsvorzeichen werden separat als Kompatibilitätsregel dokumentiert.
2. **Checkbox-Pflege in #745:** Der ausführende Agent hakt die abgeschlossenen Themen in #745 ab.
3. **Backups je Phase:** Die zuvor angenommene Backup-Pflicht entfällt. Ein Backup mit dem aktuellen Stand genügt. Nur wenn im Verlauf ein Teststand ins Testsystem eingespielt und mit dessen Daten ein neues Backup erstellt werden muss, gilt: Der Agent fragt den Anwender oder — bevorzugt — nutzt selbst den MCP-Zugriff des Servers, steuert das Update auf ein neues Pre-Release, das durch den Merge nach `staging` entsteht, und holt selbst ein frisches Backup. Neue Features oder Bugfixes dürfen nach `staging` gelangen, auch wenn sie noch nicht vollständig sind; der PR nach `main` wird ausschließlich vom Anwender abgeschlossen.
4. **Referenzdateien:** `Depotanalyse_2026.xlsx` und `repliziere_bericht.py` liegen im nicht versionierten lokalen Bereich `D:\Repositories\softwareschmiede\4abc1517-5016-4ea8-ad49-d057e663f50c\_scratchpad` und können für die Verifikation genutzt werden.
5. **#740-Blocker und Erledigungsdefinition:** #734/#741 werden fachlich als entblockt behandelt. Die Erledigung von Themen gilt nach Abschluss des fertigen PR nach `staging` und erfolgreicher Generierung des Pre-Release.
6. **#742-Aktivierung:** Die konservative Empfehlung wird bestätigt: Aktivierung erst nach ausdrücklicher erneuter Owner-Freigabe, nachdem #741 in `staging` verfügbar ist und die Phase-1-Referenzverifikation erfolgreich war oder Abweichungen akzeptiert wurden.
7. **Autorisierungen:** Der Agent darf Branches pushen, PRs gegen `staging` erstellen und nach erfolgreichen Checks einen Admin-Merge durchführen. Er darf Korrektur-Issues anlegen, falls Befunde nicht zum aktuellen Issue passen. Er darf die Checkboxen in #745 setzen.
8. **#735-Benachrichtigungskanal:** Die Empfehlung wird übernommen: kein neuer externer Kanal; vorhandenen benutzersichtbaren Audit-/Benachrichtigungsmechanismus verwenden, persistent nachvollziehbar und mit Verweis auf protokollierte Kontodifferenzen.
9. **#734-Dateninkonsistenzen:** Die bestehende #740-Diagnose soll verwendet werden. Es entsteht keine neue separate Datenqualitätsanwendung.

## Nicht versionierte Referenzartefakte

Die Dateien `_scratchpad/Depotanalyse_2026.xlsx` und `_scratchpad/repliziere_bericht.py` wurden am 2026-12-26 im Repository-Arbeitsverzeichnis vorgefunden. Sie werden als externe, nicht versionierte Verifikationsartefakte behandelt und nicht ins Repository übernommen.
