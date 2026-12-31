# Testergebnisse — Schritt 7 Phase-1-Pre-Release-Verifikation

Stand: 2026-12-31 23:00 UTC (Pre-Release generiert und Artefakt-verifiziert; produktiver Teil ausstehend — Update-Fenster 03:00 UTC).

Hinweis: Verifikationsschritt ohne Implementierung — es gibt keine neuen Unit-/Integrationstests; die „Testergebnisse" sind die maschinell reproduzierbaren Verifikationsergebnisse. Die CI-Gesamtsuite ist im CI-Gate des PR nachgewiesen (integration-evidence.md).

## unbewiesen

- **Produktive Verifikation über MCP `finance`**: Das produktive Testsystem läuft auf v1.40.0-rc.14 (Commit `ad3a1056`, Stand vor dem Merge). Die für die Verifikation gebauten MCP-Werkzeuge (`fm_postings_aggregate`, `fm_account_balance_history` — Schritt 4) existieren in rc.14 noch nicht; das automatische Update ist für das nächste Installationsfenster **03:00 UTC** konfiguriert (Update-Einstellungen produktiv gelesen: enabled, includePrereleases=true, Checkfenster 20:00–06:00). Erst danach sind Versionsnachweis, Reconciliations-Erstlauf und Referenzwerte produktiv prüfbar.
- Reconciliationsnachweis am produktiven Zielsystem (Erstlauf in der Update-Sequenz einer Bestandsinstallation) — lokale Generalprobe erbracht, produktiver Nachweis ausstehend.
- Watchdog-Dauerbetrieb (Stundentakt über Tage, 24h-Wiederholregel) — bewusst dem Dauerbetrieb vorbehalten, nicht Teil dieses Schritts.
- Restaufklärung der Kursperformance-Komponenten (FX-Konvention Jahresanfang ~429 EUR, NetFlow 61,42) und die Orion-Datenbestandsfrage — eskaliert (C6), keine Verifikationsleistung.

## kaputt

- **Frankfurter-API-Pfadumstellung bricht alle Live-FX-Abrufe des neuen #741-Codes** (HTTP 404 ohne `/v1`-Präfix; Produktivcode und Default-Konfiguration ohne `/v1`). Maschinell belegt, produktiv wirksam sobald der neue Stand installiert ist. Lokal belegter Konfigurations-Fix (`/v1` an BaseUrl) — danach arbeitet die Berechnung vollständig und korrekt. Eskalation C4; **Empfehlung: Schnellkorrektur vor Main-Promotion**, sonst wird ein produktiv wirkungsloses #741 ausgeliefert.
- Randfalllücke Reconciliation: Benutzer, die nach dem Bootstrap entstehen (insbesondere per Restore von Alt-Daten in eine frische Instanz), erhalten nie einen Reconciliationslauf — produktiver Hauptfall (Update mit Bestandsbenutzern) nicht betroffen. Eskalation C5.

## unbekannt

- Ob die produktive Update-Kette den neuen Pre-Release planmäßig um 03:00 UTC installiert (Nachweis erst danach möglich; wird zyklisch geprüft).
- Ob produktiv seit dem Referenzbackup (21.12.2026) neue Buchungen/Kurse eingegangen sind — wird bei der produktiven Verifikation über Datenstand/Stichtage aufgelöst.

## Verifikationsergebnisse lokale Dress-Rehearsal (Build = PR-Head, inhaltsidentisch mit Pre-Release-Baum; Datenstand = Referenzbackup 21.12.2026)

| # | Prüfung | Ergebnis | Beleg |
|---|---|---|---|
| 1 | Soll-Bestand STOXX 168,12989 | **BESTANDEN exakt** (openQuantity 168,12989) | verify_positions_byname.py, verification-prerelease.md |
| 2 | Soll-Bestand MSCI EM 61,30584 | **BESTANDEN exakt** (61,30584) | ebenso |
| 3 | Soll-Bestand Xtrackers 0 | **BESTANDEN exakt** (0,00000 — keine Phantomposition) | ebenso |
| 4 | Gegenprobe S&P 500 = 107,86266 (positive Kontrolle, keine Überelimination) | **BESTANDEN exakt** (107,86266) | ebenso |
| 5 | Nettodividenden 2026 +1.923,43 EUR | **BESTANDEN exakt** (1.923,43, FX-vollständig: EUR+GBP+USD-Anteile) | verify_report_values.py, Bericht 21:47 UTC |
| 6 | Nettoeinzahlungen 2026 = 21.421,80 EUR | **ABWEICHUNG eskaliert** — System 19.221,80, diff exakt −2.200 = eliminierte Storno-Paare; System folgt verbindlicher referenzdefinition.md Kap. 4; der Referenzwert steht selbst in der xlsx nicht (dort kanonisch 19.283,22); Restdiff 61,42 (Gebühren/Abrechnungskurs-Kandidaten) | C6, verification-prerelease.md |
| 7 | Kursperformance bereinigt 2026 +5.527,88 EUR | **ABWEICHUNG eskaliert** — System 6.170,23; centgenau zerlegt in Anfangswert +883,67 (davon 454,26 belegte Orion-Datenbestandsdifferenz, ~429 FX-Konvention eingegrenzt), Endwert −302,75 (FX-Zeitdrift als Teilerklärung), NetFlow −61,42 | C6, verification-prerelease.md |
| 8 | Reconciliation nicht blockierend | **BESTANDEN (Generalprobe)** — Hintergrundtask, Instanz währenddessen bedienbar | verification-reconciliation.md |
| 9 | Reconciliation persistent protokolliert | **BESTANDEN** — 11 Konten, alt/neu/diff je Konto persistent und per API lesbar | ebenso |
| 10 | Reconciliation Benachrichtigung | **BESTANDEN** — „Kontenabgleich abgeschlossen" benutzersichtbar zugestellt | ebenso |
| 11 | Restore-Sicherheitsmechanismen | **BESTANDEN** — Bearer-Pflicht, zentrale Bestätigung (confirmationText), Duplikatsschutz wirksam | verification-prerelease.md |
| 12 | Restore-Vollständigkeit Referenzbackup | **BESTANDEN** — 38.717 Postings, 42 Securities, 120.532 Kurse vollständig eingelesen; „Wiederherstellung abgeschlossen" ohne Fehler | ebenso |
| 13 | FX-Qualitätstransparenz | **BESTANDEN (als Mechanismus)** — fehlende Kurse werden ausgewiesen statt falsch gemischt (`fxQuality.isComplete/excludedPositionCount`); nach Konfigurationsfix `isComplete=true` | ebenso |

## Nachweis am originalen Pre-Release-Artefakt (v1.40.0-rc.15)

| # | Prüfung | Ergebnis |
|---|---|---|
| A1 | Workflow-Run 53041687385 completed/success 22:38 UTC | **BESTANDEN** |
| A2 | Tag `v1.40.0-rc.15` zeigt exakt auf Merge-Commit `ad631956` (targetCommitish deckungsgleich) | **BESTANDEN** |
| A3 | Assets vorhanden: linux-x64/win-x64 zip + update.json (Auto-Update-Kette) | **BESTANDEN** |
| A4 | Original-Artefakt gestartet, Bericht neu generiert (22:42:28 UTC): Positionen 4/4 exakt, Nettodividenden exakt 1.923,43, Nettoeinzahlungen 19.221,80 und Kursperformance 6.170,23 numerisch identisch zu L2 (eskalierte Werte) | **BESTANDEN** |
| A5 | Reconciliations-Protokoll + Benachrichtigung aus übernommener DB vom Artefakt ausgeliefert | **BESTANDEN** |

## CI-Gate (Integrationsnachweis)

PR #756 alle Checks pass (build & test 58m55s), Merge 21:32 UTC durch martin-stromberg, Merge-Commit `ad631956` — Details integration-evidence.md.

## Umgebungssnapshots

| Snapshot | Anwendung / Stand | Laufzeit | Daten | Revision/Zeitpunkt |
|---|---|---|---|---|
| L2 | Lokale Verifikationsinstanz, selbst publizierter win-x64-Build PR-Head `20b3e4f8`, Port 5003, `D:\temp\FinanceManager\verify-prerelease` | 2026-12-31 20:15–22:30 UTC | Referenzbackup 21.12.2026 (vollständig wiederhergestellt), FX-Kurse live von api.frankfurter.dev/v1 nachgeladen | Schritt-7-Verifikation Fortsetzung |
| L3 | **Originales Pre-Release-Artefakt** `FinanceManager-v1.40.0-rc.15-win-x64.zip` (80.425.263 Bytes, per gh release download), `D:\temp\FinanceManager\verify-rc15`, Port 5003, Kopie der L2-Datenbank | 2026-12-31 22:42 UTC | gleicher Datenstand wie L2 | Bericht 22:42:28 UTC — **alle Werte identisch zu L2 reproduziert** |
| P1 | Produktives Testsystem (Linux) über MCP `finance`: v1.40.0-rc.14, Commit `ad3a1056` — **noch VOR dem Merge-Stand**, Update auf rc.15 frühestens 03:00 UTC erwartbar | gelesen 2026-12-31 21:50 UTC | Produktivdaten (nur lesend) | fm_admin_status/fm_admin_settings |
