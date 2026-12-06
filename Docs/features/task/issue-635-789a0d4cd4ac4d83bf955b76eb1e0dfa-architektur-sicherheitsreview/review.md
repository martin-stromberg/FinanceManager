# Plan-Review

## Ergebnis

**Status:** Vollständig umgesetzt

Zweite Review-Iteration mit frischem Blick. Die Umsetzungsschritte 1–10 sind vollständig erfüllt; der Bericht `Docs/maintenance/architecture-security-review-2026-12.md` ist inzwischen committet (`ad2f2390`, „review: Architektur- und Sicherheitsreview 2026-12 durchgeführt (Issue #635)") und enthält alle Pflichtabschnitte. Einzig Umsetzungsschritt 11 (kurzer Kommentar in Issue #635) ist noch ausstehend — er liegt jedoch **definitionsgemäß außerhalb des Implementierungsscopes**: Laut Plan (Umsetzungsschritt 11) obliegt dieser Kommunikationsschritt dem orchestrierenden Lifecycle-Prozess bzw. SCM-Agenten und wird nach PR-Erstellung nachgeführt. Es handelt sich um **keinen Implementierungsmangel**, sondern um eine orchestratorseitig ausstehende Restaufgabe.

## Umgesetzte Planelemente

Da die Implementierung ein reines Dokumentationsartefakt ist (der Plan definiert ausdrücklich keine neuen Klassen, Methoden, Felder oder Tests), wird gegen die Umsetzungsschritte 1–10 und die Pflichtbestandteile des Berichts geprüft:

- [x] Umsetzungsschritt 1 (Baseline und Ablagekontext) — Bericht Abschnitt 1 dokumentiert ausdrücklich „keine Baseline gefunden" und verzichtet auf „neu seit"-Formulierungen (Akzeptanzszenario 2); Zielpfad korrekt, keine vorhandene Datei überschrieben
- [x] Umsetzungsschritt 2 (Evidenzmatrix Abhängigkeiten) — Bericht Abschnitte 2.1–2.4 konsolidieren direkte, transitive und vendored Pakete inkl. Scan-Einordnung und Scan-Grenzen (Akzeptanzszenario 4: keine absolute Sicherheitsgarantie behauptet)
- [x] Umsetzungsschritt 3 (externe Paket-/Plattformrecherche) — Bericht Abschnitt 9 listet externe Quellen (OWASP, Microsoft Learn, NuGet Gallery, itextpdf.com, Xceed) mit Recherchedatum 2026-12-06
- [x] Umsetzungsschritt 4 (AuthN/AuthZ-Bewertung) — Bericht Abschnitt 4: positive Feststellungen (JWT-Validierung, SecurityStamp-Rotation, Cookie-Flags, MCP-PAT, Owner-Modell, Forwarded-Headers-Härtung) plus Befunde B-1 bis B-6 inkl. Sonderendpunkte (`AttachmentsController.DownloadAsync`, `HealthController`, `SecurityTxtController`, `HelpController`, MCP-PAT)
- [x] Umsetzungsschritt 5 (Security-Basics/Betrieb) — Bericht Abschnitt 5 inkl. deploymentabhängiger Kennzeichnung (B-2, C-2) und Upload-/Backup-/Restore-Härtung (Akzeptanzszenario 3 erfüllt)
- [x] Umsetzungsschritt 6 (Architektur-/Wartbarkeits-/Testbarkeitsstichprobe) — Bericht Abschnitt 6 (D-1 bis D-3); E2E korrekt nur als Inventory-Momentaufnahme eingeordnet, ausdrücklich keine endgültige Testgesamtaussage (Akzeptanzszenario 5)
- [x] Umsetzungsschritt 7 (CI-/Automatisierungsbewertung) — Bericht Abschnitt 7: vorhandene Mechanismen (Dependabot gegen `staging`, Security-Scan-Gate mit hartem Fail, wiederkehrende Review-Issues) korrekt als vorhanden gewürdigt statt fälschlich als fehlend empfohlen; nur echte Lücken als Empfehlung (E-1 bis E-3)
- [x] Umsetzungsschritt 8 (Priorisierung) — Bericht Abschnitt 8: vier Prioritäten `kritisch`/`hoch`/`mittel`/`niedrig`, Übersichtstabelle 8.3 (0 kritisch / 3 hoch / 7 mittel / 9 niedrig)
- [x] Umsetzungsschritt 9 (Bericht schreiben) — alle Pflichtabschnitte vorhanden:
  - [x] Bewertungsstichtag 2026-12-06, Branch `task/issue-635-…` und Commit `527aaaf781d61a88420700bb7c82b80b93d5a912` eindeutig genannt (Abschnitt 1)
  - [x] Eigener, explizit benannter Abschnitt mit der Liste geprüfter direkter und relevanter transitiver Paketversionen inkl. direkt/transitiv/vendored-Kennzeichnung und Quelle der Versionsfeststellung (Abschnitt 2 „Geprüfte Paketversionen (Pflichtverzeichnis)")
  - [x] Priorisierte Empfehlungen mit allen Pflichtfeldern (Priorität, Begründung im Empfehlungstext, Komponente/Paket, Aufwand, Nutzen, Quelle/Beleg) in 8.1/8.2
  - [x] Eindeutige Trennung „sofort sicherheitsrelevant" (8.1, S-1 bis S-6) vs. „strategische Modernisierung" (8.2, M-1 bis M-13)
  - [x] Issue-reife Formulierung je Empfehlung (konkretes Ergebnis und Abgrenzung in jedem Empfehlungstext)
  - [x] Annahmen-/Bewertungslücken-Abschnitt (Abschnitt 10, sieben nummerierte Lücken) und Evidenz-/Quellenabschnitt (Abschnitt 9)
  - [x] Aussage „keine anfälligen Pakete" korrekt eingeordnet mit expliziten Scan-Grenzen (vendored Pakete, npm, Actions), keine Sicherheitsgarantie abgeleitet (Abschnitt 2.4)
- [x] Umsetzungsschritt 10 (Bericht bereinigen) — unbelegte Aussagen sind als Annahme/Bewertungslücke gekennzeichnet; Commit `ad2f2390` enthält ausschließlich Dokumentationsdateien (`Docs/maintenance/architecture-security-review-2026-12.md` plus Lifecycle-Artefakte), **keine** Produkt-, Projekt- oder Workflow-Dateien — Scope-Schutz (Akzeptanzszenario 6) eingehalten; `git log` bestätigt den Bericht als committed

### Verifikation gegen die erste Review-Iteration

Die in `review.1.md` stichprobenartig verifizierten Belege (PBKDF2-Iterationen 100.000, itext-using in `SetupImportService.cs:16`, ungenutzte Serilog-Referenzen, CSP `'unsafe-inline'`, fehlendes Rate-Limiting am Login, Kestrel `http://*:5003`, 183 Migrationsdateien u. a.) wurden in Iteration 1 bestätigt; der Produktcode hat sich seitdem nicht geändert (Commit `ad2f2390` enthält keine Produktcode-Dateien, danach keine weiteren Commits auf dem Branch). Die Beleglage gilt daher unverändert fort.

## Offene Aufgaben

Keine implementierungsseitigen offenen Aufgaben. Vermerk außerhalb des Implementierungsscopes:

- Umsetzungsschritt 11 (kurzer Kommentar in Issue #635 mit Verweis auf den Bericht) — **orchestratorseitig ausstehend, kein Implementierungsmangel**. Laut Plan obliegt dieser Schritt dem orchestrierenden Lifecycle-Prozess bzw. SCM-Agenten nach PR-Erstellung. Er bleibt in der Tasks-Datei als Aufgabe 36 mit Status `Offen` sichtbar, bis der Orchestrierer ihn ausführt.

## Hinweise

- Die Tasks-Datei (`docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview-tasks.md`) ist bereits aktuell: Aufgaben 1–35 `Erledigt` mit `Kein direkter Test` (Dokumentationsartefakt ohne Testcode), Aufgabe 36 `Offen` mit dem Orchestrator-Hinweis. Eine inhaltliche Änderung war in dieser Iteration nicht erforderlich.
- Es existiert eine inhaltlich identische Kopie der Tasks-Datei unter dem abweichenden Pfad `docs/features/task-issue-635-…-tasks.md` (ohne Unterverzeichnis `task/`). Diese Datei ist nicht im Git-Index und wirkt wie ein versehentliches Artefakt (vermutlich fehlerhafte Pfadzusammensetzung in einem früheren Lauf). Kein Planmangel, aber dem Orchestrierer zur Bereinigung empfohlen — die Löschung wurde in diesem Review bewusst nicht vorgenommen (nur prüfen, nicht korrigieren).
- Die Begründung der Empfehlungen ist nicht als eigene Tabellenspalte ausgeführt, sondern in den Empfehlungstext integriert (Ausgangslage, Maßnahme, Ergebnis). Das Pflichtfeld „Begründung" ist damit inhaltlich erfüllt.
- Externe Quellen (Abschnitt 9) sind mit URL, aber ohne archivierte Version zitiert; der Bericht kennzeichnet dies transparent („nach bestem Wissen zum Recherchezeitpunkt", Lücke 7 in Abschnitt 10). Angesichts des risikobasierten Aufwandsrahmens vertretbar.
- Im Arbeitsstand liegen umbenannte Lifecycle-Dateien vor (`review.md`/`review-code.md` gelöscht, `review.1.md`/`review-code.1.md` neu) — konsistent mit der Archivierung der ersten Iteration; dieses Dokument ist die neue `review.md` der zweiten Iteration.
