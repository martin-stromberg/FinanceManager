# Tasks: Architektur- & Sicherheitsreview 2026-12

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Vorbereitung | Baseline-Suche in `Docs/` und Issue-Verlauf durchführen und Ergebnis festhalten | Offen | — |
| 2 | Vorbereitung | Zielpfad `Docs/maintenance/architecture-security-review-2026-12.md` bestätigen (keine vorhandene Datei überschreiben) | Offen | — |
| 3 | Evidenz | Detailinventare inkl. `inventory/models.md` und Rohlogs unter `inventory/test-results/` konsolidieren, Lücken markieren | Offen | — |
| 4 | Abhängigkeiten | Evidenzmatrix zu direkten, transitiven und vendored Paketversionen erstellen | Offen | — |
| 5 | Abhängigkeiten | Externe Paket- und Plattformrecherche (Microsoft-`10.0.x`/`11.0.x`, `2.3.14`-Linie, JWT/IdentityModel, Serilog, `PdfPig`, `itext`, `Portable.BouncyCastle`, `msTools.*`) mit Quellen und Datum durchführen | Offen | — |
| 6 | Abhängigkeiten | CVE-, Versionskonsistenz- und Obsoleszenzbefunde formulieren und in sicherheitsrelevant/strategisch aufteilen | Offen | — |
| 7 | AuthN/AuthZ | JWT, SecurityStamp, Refresh, Cookie-Flags, PBKDF2, Lockout, Rate-Limiting, Registrierungs-Gate, MCP-PAT und serverseitige Owner-Filter bewerten | Offen | — |
| 8 | Betrieb | Security-Basics und Betrieb bewerten (Header/CSP, HTTPS/HSTS, Forwarded Headers, AllowedHosts, Upload/Backup, Logging, Secrets, Health, Hintergrundprozesse, Updatekonfiguration); deploymentabhängige Punkte kennzeichnen | Offen | — |
| 9 | Architektur | Schichtung, EF-Migrationen/`SchemaPatcher`, Erweiterungspunkte, Service-Lebenszeiten und Testpyramide stichprobenartig bewerten | Offen | — |
| 10 | CI/Automatisierung | Dependabot, Security-Scan-Action, CI-Gates und wiederkehrende Review-Workflows bewerten; Lücken nur als Empfehlung formulieren | Offen | — |
| 11 | Bericht | Befunde nach `kritisch`/`hoch`/`mittel`/`niedrig` priorisieren und Pflichtfelder je Empfehlung ausfüllen | Offen | — |
| 12 | Bericht | Empfehlungen issue-reif formulieren und in „sofort sicherheitsrelevant" vs. „strategische Modernisierung" gruppieren | Offen | — |
| 13 | Bericht | Eigenen Berichtsabschnitt mit der Liste der geprüften direkten und relevanten transitiven Paketversionen erstellen | Offen | — |
| 14 | Bericht | Review-Bericht `Docs/maintenance/architecture-security-review-2026-12.md` vollständig schreiben (Stichtag, Branch/Commit, Quellen, Annahmen, Lücken, Evidenzverweise) | Offen | — |
| 15 | Abnahme | Bericht gegen Akzeptanzkriterien und Validierungsregeln prüfen, unbelegte Aussagen entfernen/kennzeichnen, `git diff --check` ausführen | Offen | — |
| 16 | Kommunikation | Kurzen Kommentar in Issue #635 mit Verweis auf den Bericht über die GitHub-Anbindung absetzen (durch SCM-Agenten/orchestrierenden Prozess) | Offen | — |
