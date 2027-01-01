# Testergebnisse — Schritt 7 Phase-1-Pre-Release-Verifikation

Stand: 2027-01-01 02:10 UTC (Pre-Release generiert, Artefakt verifiziert und produktives rc.15-Update nachgewiesen).

Hinweis: Verifikationsschritt ohne Implementierung — es gibt keine neuen Unit-/Integrationstests; die „Testergebnisse" sind die maschinell reproduzierbaren Verifikationsergebnisse. Die CI-Gesamtsuite ist im CI-Gate des PR nachgewiesen (integration-evidence.md).

## unbewiesen

- Direkter produktiver Live-Abruf der DepotDevelopment-/Kursperformance über MCP — im rc.15-Werkzeugumfang existiert kein Berichtsendpunkt. Der Wert ist am originalen Pre-Release-Artefakt nachgewiesen und vollständig zerlegt; produktiv sind dagegen Positionsbestände, Security-Cashflowaggregate und Kontosalden nachgewiesen.
- Watchdog-Dauerbetrieb (Stundentakt über Tage, 24h-Wiederholregel) — bewusst dem Dauerbetrieb vorbehalten, nicht Teil dieses Schritts.
- Orion-Datenbestandsfrage (xlsx 350 vs. systemseitig belegbar 149) — fachlich nur durch den Anwender anhand der Belege klärbar, keine Verifikationsleistung. Die übrigen früheren Restaufklärungen (FX-Konvention Jahresanfang, NetFlow 61,42, Endwert) sind seit 2026-12-31 23:45 UTC vollständig zerlegt; daraus folgt der neue Produktbefund C7.

## kaputt

- **Frankfurter-API-Pfadumstellung bricht alle Live-FX-Abrufe des neuen #741-Codes** (HTTP 404 ohne `/v1`-Präfix; Produktivcode und Default-Konfiguration ohne `/v1`). Maschinell belegt, produktiv wirksam seit der Installation von rc.15. Lokal belegter Konfigurations-Fix (`/v1` an BaseUrl) — danach arbeitet die Berechnung vollständig und korrekt. Eskalation C4; **Empfehlung: Schnellkorrektur vor Main-Promotion**, sonst wird ein produktiv wirkungsloses #741 ausgeliefert.
- Randfalllücke Reconciliation: Benutzer, die nach dem Bootstrap entstehen (insbesondere per Restore von Alt-Daten in eine frische Instanz), erhalten nie einen Reconciliationslauf — produktiver Hauptfall (Update mit Bestandsbenutzern) nicht betroffen. Eskalation C5.
- **FX-Lazy-Fill verwendet historisch veraltete Cache-Kurse dauerhaft** (C7): Sobald ein älterer gespeicherter Kurs vor dem Stichtag existiert, lädt `FxRateService` keinen neueren stichtagsnahen Kurs nach. Belegt an der Anfangswertbewertung 31.12.2025 mit USD-Cache 31.12.2020 und GBP-Cache 31.12.2021; erklärt exakt 429,41 der Anfangswertdifferenz. Unabhängig vom C4-Pfaddefekt.

## unbekannt

- Keine unbekannte Update- oder Buchungsdrift mehr für die MCP-prüfbaren Referenzwerte: Die rc.15-Nachherwerte sind exakt die rc.14-Baseline. Kursdrift ist für die hier geprüften Mengen- und Buchungskennzahlen ohne Einfluss; die produktive DepotDevelopment-Kursperformance ist über MCP nicht direkt abrufbar (siehe unbewiesen).

## Verifikationsergebnisse lokale Dress-Rehearsal (Build = PR-Head, inhaltsidentisch mit Pre-Release-Baum; Datenstand = Referenzbackup 21.12.2026)

| # | Prüfung | Ergebnis | Beleg |
|---|---|---|---|
| 1 | Soll-Bestand STOXX 168,12989 | **BESTANDEN exakt** (openQuantity 168,12989) | verify_positions_byname.py, verification-prerelease.md |
| 2 | Soll-Bestand MSCI EM 61,30584 | **BESTANDEN exakt** (61,30584) | ebenso |
| 3 | Soll-Bestand Xtrackers 0 | **BESTANDEN exakt** (0,00000 — keine Phantomposition) | ebenso |
| 4 | Gegenprobe S&P 500 = 107,86266 (positive Kontrolle, keine Überelimination) | **BESTANDEN exakt** (107,86266) | ebenso |
| 5 | Nettodividenden 2026 +1.923,43 EUR | **BESTANDEN exakt** (1.923,43, FX-vollständig: EUR+GBP+USD-Anteile) | verify_report_values.py, Bericht 21:47 UTC |
| 6 | Nettoeinzahlungen 2026 gegen kanonische xlsx-Nettoinvestition 19.283,22 EUR | **VOLLSTÄNDIG ERKLÄRT / Systemkennzahl exakt** — System 19.221,80; Differenz exakt −61,42 = Gebührenbuchungen der 2026er-Transaktionen. Quellcodevertrag und Tests definieren `NetDepositsCurrentYear`/`NetFlow` ausdrücklich gebührenexklusiv; die xlsx-Nettoinvestition ist gebühreninklusiv. xlsx 19.283,22 − Gebühren 61,42 = **19.221,80 exakt**. Kein Zahlenfehler; offen nur die Produktfrage, ob eine externe-Cashflow-Kennzahl inklusive Gebühren zusätzlich ausgewiesen/geändert werden soll. Der frühere Referenzwert 21.421,80 ist per Anwenderentscheidung entfallen. | C6, verification-prerelease.md |
| 7 | Kursperformance bereinigt 2026 +5.527,88 EUR | **ABWEICHUNG vollständig erklärt** — System-Rohvergleich 6.170,23; nach Bereinigung des Cashflow-Metrikunterschieds vergleichbarer Systemwert **6.108,81**. Restdifferenz +580,93 centgenau zerlegt: Anfangswert +883,67 = Orion-Datenbestand 454,26 + FX-Lazy-Fill-Defekt 429,41 (C7); Endwert −302,75 = Orion −455,27 + legitime FX-Zeitdrift +152,50. Die 61,42 Gebühren sind ein Metrikvergleichsartefakt, kein Implementierungsbefund. | C6/C7, verification-prerelease.md |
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

## Produktive Baseline vor dem rc.15-Update (nur lesend, 2027-01-01 ca. 00:10 UTC; Installationszeit 03:00 Serverlokalzeit)

Die Baseline wurde vor dem Installationsfenster am noch laufenden rc.14-Stand erhoben. Sie dient als Vorher/Nachher-Kontrolle, damit das Update selbst — und nicht nur der neue Datenbestand — nachweisbar wird. Die Rohantworten liegen ausschließlich unversioniert im Scratchpad; hier stehen nur aggregierte Werte.

| Prüfung | rc.14-Ist produktiv | Referenz/Erwartung | Einordnung |
|---|---:|---:|---|
| STOXX openQuantity | 171,67713 | 168,12989 | erwartete Vor-Fix-Abweichung +3,54724 |
| MSCI EM openQuantity | 96,75284 | 61,30584 | erwartete Vor-Fix-Abweichung +35,44700 |
| Xtrackers openQuantity | 120,00000 | 0,00000 | erwartete Phantompositions-Vor-Fix-Abweichung |
| S&P 500 openQuantity | 107,86266 | 107,86266 | positive Kontrolle bereits korrekt |
| Nettodividenden 2026 (Dividend+Tax) | 1.989,91 | 1.923,43 am Backup-Stand | +66,48 legitime Buchungsdrift nach dem Referenzbackup |
| Nettoeinzahlungen Systemkonvention 2026 | 19.221,80 | 19.221,80 erwartet stabil | keine Tradedrift nach dem Referenzbackup |
| Nettoinvestition xlsx-Konvention inkl. Gebühren | 19.283,22 | 19.283,22 | bestätigt die Gebührenzerlegung exakt |

Hinweis zur Messweise: `fm_reporting_aggregate` produktiv mit `postingKind=Security`, `interval=Year`, `year=2026`; die Jahresaggregatpunkte wurden maschinell nach `postingType` summiert. `from`/`to` sind in diesem Werkzeug keine Filterparameter; die korrekte Jahresbegrenzung erfolgt über `year`.

Driftkontrolle der vier Positionsfächer (2027-01-01 ca. 01:20 UTC, noch rc.14): `fm_postings_query` für STOXX, MSCI EM, Xtrackers und S&P 500 im Zeitraum 2026-12-21 bis 2027-01-01 liefert jeweils eine leere Trefferliste. Seit dem Referenzbackup gab es damit keine Buchungsbewegung in diesen vier Fächern; die nach dem Update erwarteten korrigierten Bestände bleiben exakt die Referenzbestände. Die belegte Dividendendrift +66,48 stammt aus anderen Wertpapierfächern.

**Unabhängige Live-Gegenprobe der Positionssemantik (2027-01-01 ca. 01:40 UTC, noch rc.14):** Die vollständigen Postinglisten der vier Referenzfächer wurden ausschließlich lesend über `fm_postings_query` produktiv abgerufen und lokal in `_scratchpad/rechne_live_positionen.py` unabhängig vom Produktivcode nachgerechnet (vollständig bidirektional verlinkte Storno-Paare eliminiert; Kauf mit gespeichertem Mengenvorzeichen, Verkauf minus Betrag). Ergebnis: STOXX 168,12989 (63 Postings, 1 Paar), MSCI EM 61,30584 (14 Postings, 1 Paar), Xtrackers 0,00000 (9 Postings, 2 Paare), S&P 500 107,86266 (56 Postings, 0 Paare) — alle vier exakt. Damit ist der Erwartungswert nicht nur aus dem alten Backup, sondern aus dem aktuellen produktiven Buchungsbestand maschinell unabhängig bewiesen. Die rc.14-Anzeige weicht davon erwartungsgemäß ab (171,67713 / 96,75284 / 120,0 / 107,86266); die positive Kontrolle S&P 500 bleibt identisch.

**Frischeres Backup-Orakel (nur lesend, 2027-01-01 ca. 01:36 UTC):** Über `fm_admin_backups` wurde der bereits vorhandene Systembackup-Datensatz vom 2026-12-22 14:18 UTC ohne Schreibzugriff heruntergeladen. `repliziere_bericht.py` liefert darauf weiterhin die absichtlich fehlerhafte Vor-Fix-Logik: Xtrackers 60 × 152,82 = 9.169,20, STOXX 169,904, MSCI EM 79,0293, S&P 500 107,863, Netto-Einzahlungen 21.421,80, Dividenden brutto 2.197,62. Das Backup enthält Buchungen nur bis 2026-12-17 und ist daher für Kontosalden nicht mehr aktuell; für die vier Positionsfächer ist es wegen der leeren Driftkontrolle seit 2026-12-21 dennoch repräsentativ. Die unabhängige Live-Gegenprobe des vorherigen Absatzes ist der stärkere produktionsaktuelle Nachweis.

Zusatzkontrolle der Ausgangslage (2027-01-01 ca. 00:30 UTC): Produktiv sind 11 Konten sichtbar; der rc.14-Taskstatus enthält erwartungsgemäß keinen `AccountReconciliation`-Task, und keine der 17 aktiven Benachrichtigungen ist eine Kontenabgleich-Benachrichtigung. Die Kontensalden wurden unversioniert als Vorher/Nachher-Baseline im Scratchpad abgelegt.

**Jahreswechsel-Präzisierung:** Die produktive Nachverifikation findet nach dem 01.01.2027 statt. Die Cashflow-Felder `*CurrentYear` des Berichts beziehen sich dann bereits auf 2027 und sind für den 2026er-Referenzabgleich nicht mehr direkt verwendbar. Maßgeblich sind deshalb das Jahresaggregat mit `year=2026` bzw. die abgeschlossene DepotDevelopment-Zeile 2026. Das ist keine fachliche Drift, sondern die vertragliche Jahreslogik des Berichts.

**Update-Nebenbedingung (Quellcodeprüfung 2027-01-01):** Der Post-Migration-Pfad des rc.15-Starts legt nicht nur den `AccountReconciliation`-Task an, sondern bei Bestandsdaten ohne Valuta-Aggregate zusätzlich einen `RebuildAggregates`-Task je Benutzer (`SchemaPatcher.RunPostMigrationPatches`). Beide Tasks werden über dieselbe Maintenance-Sperre serialisiert. Die produktiven Cashflow-Referenzwerte sind daher erst nach dem Abschluss beider Hintergrundtasks als stabil zu interpretieren; der Taskstatus wird entsprechend für beide Typen dokumentiert.

**Saldenvergleich mit Zukunftsbuchungen (Quellcodeprüfung 2027-01-01):** Der Kontenabgleich selbst verwendet als Zielsaldo die Summe aller Bankbuchungen ohne Zukunftskappung (`AccountIntegrityComparer.ComputeTargetBalance`), weil `Account.CurrentBalance` buchungsseitig ebenfalls alle erfassten Buchungen mitführt. Das neue Prüfwerkzeug `fm_account_balance_history` kappt dagegen bewusst am benutzerlokalen „heute" und weist später datierte Buchungen über `futurePostingsCount`/`futurePostingsSum` gesondert aus. Für den unabhängigen Saldenvergleich nach dem Update ist daher nicht `currentBalance == endBalance` allein maßgeblich, sondern `currentBalance == endBalance + futurePostingsSum` bei ausreichend weit in die Zukunft reichendem Abfragefenster. Die Saldenhistorie ist dafür mit `reversalMode=includeAll` abzufragen, weil der Kontenabgleich ebenfalls alle Buchungsbeträge ungefiltert summiert; die standardmäßige Storno-Paar-Elimination des Prüfwerkzeugs wäre hier eine andere fachliche Fragestellung. Die rc.14-Stichprobe zeigte bereits eine solche Zukunftsbuchung im produktiven Bestand (Girokonto, Buchungsdatum 2027-01-04; Betrag nur im unversionierten Rohbeleg). Ergänzend wurden am 2027-01-01 ca. 01:55 UTC für alle 11 Konten die jeweils neueste sichtbare Buchung gelesen: nur das Girokonto hat Buchungen nach dem 01.01.2027; alle übrigen Konten enden spätestens am 31.12.2026 bzw. sind leer. Das Abfragefenster der Saldenhistorie 2027-01-01 bis 2027-12-31 deckt damit alle derzeit bekannten Zukunftsbuchungen ab. Nach dem Update zeigt `fm_account_balance_history` für das Girokonto tatsächlich **zwei** Zukunftsbuchungen; ihre `futurePostingsSum` schließt die Differenz zum geführten Kontensaldo exakt. Die rc.14-Stichprobe hatte wegen `take=1` nur die neueste davon gesehen.


## Produktiver rc.15-Nachweis nach dem Auto-Update (2027-01-01 02:01–02:06 UTC)

| # | Prüfung | Ergebnis | Beleg |
|---|---|---|---|
| P3 | Auto-Update auf v1.40.0-rc.15 installiert | **BESTANDEN** — letzter rc.14-Status 02:00:18 UTC, erster rc.15-Status 02:01:20 UTC; Commit `ad6319565359cf7adc6ea656e978acda1eb905f4`, linux-x64, `NoUpdate`, `lastError=null`. Extern beobachtbare Umstellungs-Obergrenze 62 s; Installationszeitpunkt konsistent mit 03:00 serverlokaler UTC+1-Zeit. | verification-prerelease.md, `_scratchpad/produktiv_adminstatus_nach_update.json` |
| P4 | Neue Schritt-4-MCP-Werkzeuge produktiv vorhanden | **BESTANDEN** — Werkzeugliste 38→40; exakt `fm_account_balance_history` + `fm_postings_aggregate` neu, kein Entfall. Beide wurden fachlich aufgerufen. | `_scratchpad/toollistenvergleich_rc15.txt` |
| P5 | Vier Positionsbestände produktiv nach dem Update | **BESTANDEN 4/4 exakt** — STOXX 168,12989; MSCI EM 61,30584; Xtrackers 0,00000; S&P-500-Gegenprobe 107,86266. Die rc.14-Phantomwerte 171,67713/96,75284/120,0 sind verschwunden, die positive Kontrolle unverändert. | verification-prerelease.md, `_scratchpad/produktiv_positionen_nach_update.json` |
| P6 | Security-Jahresaggregate 2026 produktiv nach dem Update | **BESTANDEN driftfrei zur rc.14-Baseline** — Buy −22.448,82; Sell +3.227,02; Dividend +2.274,85; Tax −284,94; Fee −61,42; Nettodividenden +1.989,91; System-Nettoeinzahlungen +19.221,80; xlsx-Nettoinvestition inkl. Gebühren +19.283,22. | `_scratchpad/auswertung_nach_rc15.txt` |
| P7 | Reconciliations-Erstlauf produktiv | **BESTANDEN mit dokumentierter MCP-Nachweisbeschränkung** — Task `dd225295-e324-409d-9b23-68e82f9d46e1` Completed, 1/1, 0 Warnungen/Fehler, enqueued 02:01:03.359Z, gestartet 02:01:04.430Z, beendet 02:01:16.269Z; Benachrichtigung „Kontenabgleich abgeschlossen … 11 Konten … keine Abweichungen" persistent aktiv. Protokoll-Endpunkt ist über MCP nicht abrufbar; Persistenz der Protokollstruktur ist in Generalprobe/Artefakt direkt nachgewiesen. | verification-reconciliation.md |
| P8 | Unabhängige Kontensalden-Gegenprüfung | **BESTANDEN 11/11 exakt** — alle Salden unverändert zur rc.14-Baseline; keine Konten neu/fehlend. Girokonto: `currentBalance == endBalance + futurePostingsSum` bei zwei Zukunftsbuchungen exakt; Zukunftskappungsformel live bestätigt. Beträge nur im unversionierten Rohbeleg. | `_scratchpad/kontenvergleich_nach_rc15.txt` |
| P9 | Bedingter `RebuildAggregates`-Task | **nicht enqueued / keine Abweichung** — in der Taskliste des neuen Prozesses nicht vorhanden; da abgeschlossene Tasks prozesslokal nicht entfernt werden, ist das als „nicht enqueued" zu lesen. Der Bedingungspfad greift nur bei Bestandsdaten ohne Valuta-Aggregate. | verification-reconciliation.md |

Rohdatenhygiene: Die produktiven MCP-Rohantworten liegen ausschließlich unversioniert im Scratchpad. Die versionierten Artefakte enthalten nur die für die Verifikation erforderlichen aggregierten Kennzahlen und Zeitstempel.

## CI-Gate (Integrationsnachweis)

PR #756 alle Checks pass (build & test 58m55s), Merge 21:32 UTC durch martin-stromberg, Merge-Commit `ad631956` — Details integration-evidence.md.

## Umgebungssnapshots

| Snapshot | Anwendung / Stand | Laufzeit | Daten | Revision/Zeitpunkt |
|---|---|---|---|---|
| L2 | Lokale Verifikationsinstanz, selbst publizierter win-x64-Build PR-Head `20b3e4f8`, Port 5003, `D:\temp\FinanceManager\verify-prerelease` | 2026-12-31 20:15–22:30 UTC | Referenzbackup 21.12.2026 (vollständig wiederhergestellt), FX-Kurse live von api.frankfurter.dev/v1 nachgeladen | Schritt-7-Verifikation Fortsetzung |
| L3 | **Originales Pre-Release-Artefakt** `FinanceManager-v1.40.0-rc.15-win-x64.zip` (80.425.263 Bytes, per gh release download), `D:\temp\FinanceManager\verify-rc15`, Port 5003, Kopie der L2-Datenbank | 2026-12-31 22:42 UTC | gleicher Datenstand wie L2 | Bericht 22:42:28 UTC — **alle Werte identisch zu L2 reproduziert** |
| P1 | Produktives Testsystem (Linux) über MCP `finance`: v1.40.0-rc.14, Commit `ad3a1056` — **noch VOR dem Merge-Stand**, Update auf rc.15 frühestens 03:00 Serverlokalzeit erwartbar | gelesen 2026-12-31 21:50 UTC | Produktivdaten (nur lesend) | fm_admin_status/fm_admin_settings |
| P2 | Produktive rc.14-Baseline vor dem Update: Positionen und Security-Jahresaggregate 2026 nur lesend abgefragt; keine Account-/Posting-Schreibaktionen | 2027-01-01 ca. 00:10 UTC | Produktivdaten (nur lesend; Rohdaten unversioniert im Scratchpad) | fm_securities_analysis/fm_reporting_aggregate/fm_task_status/fm_admin_notifications |
| P3 | Produktives Testsystem nach Auto-Update: v1.40.0-rc.15, Commit `ad631956`, linux-x64, `NoUpdate`; Positions-, Reporting-, Task-, Benachrichtigungs-, Konto- und Saldenhistorien nur lesend abgefragt | 2027-01-01 02:01–02:06 UTC | Produktivdaten (nur lesend; Rohdaten unversioniert im Scratchpad) | fm_admin_status/fm_securities_analysis/fm_reporting_aggregate/fm_task_status/fm_admin_notifications/fm_accounts_overview/fm_account_balance_history/fm_postings_aggregate |
