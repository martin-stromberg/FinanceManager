# Pre-Release-Verifikation — Phase-1-Referenzabgleich

Status: in Vorbereitung — wird während der Durchführung fortgeschrieben.
Begonnen: 2026-12-31 (UTC). Reihenfolge laut plan.md: (1) lokale Vorverifikation [abgeschlossen, siehe verification-local.md] → (2) CI-Gate → (3) Admin-Merge → (4) Pre-Release-Generierung → (5) Verifikation gegen den Pre-Release-Stand.

## unbewiesen

- Alle sechs Referenzwerte sowie die Gegenprobe am Pre-Release-Stand (noch nicht ausgeführt).
- Reconciliationsnachweis am Testsystem — abhängig von MCP-`finance`-Erreichbarkeit; der MCP-Zugang war zu Beginn dieses Schritts wiederholt nicht erreichbar (connect failure, dokumentierte Versuche 19:44/19:58/20:00/20:57/21:05 UTC). Zugangsproblem ≠ Produktionsproblem; anhaltender Ausfall wird als Eskalation in clarifications.md geführt.
- Watchdog-Dauerbetrieb (Stundentakt über Tage, 24h-Wiederholregel) — bewusst dem Dauerbetrieb vorbehalten, nicht Teil dieses Nachweises.

## kaputt

Keine (Stand Verifikationsbeginn).

## unbekannt

- Zeitdrift der Referenzwerte seit dem 21.12.2026 (neue Buchungen/Kurse) — wird über Datenstand und Kurs-Stichtage aufgelöst.

## Herleitung der Prüfformeln (maschinell reproduzierbar)

Aus der Referenz-xlsx hergeleitet und an den Summenzeilen verifiziert (selbst nachgerechnet):

- `Kursperformance bereinigt (2026) = Σ (Wert heute EUR − Wert 01.01.2026 EUR) − Σ Einzahlungen` = 24.811,10 − 19.283,22 = **5.527,88** ✓ (deckt sich mit dem Referenzwert)
- Berichtsäquivalent: `DepotDevelopment[2026].YearEndValue − YearStartValue − NetFlow` — gleiche Größe auf Portfolioebene (Jahresendwert − Jahresanfangswert − Nettozufluss).
- `Nettodividenden` und `Nettoeinzahlungen` sind direkte Felder des Cashflow-DTO (`NetDividendsCurrentYear`, `NetDepositsCurrentYear`).
- Positionswerte: `fm_securities_analysis.openQuantity` am Testsystem bzw. Wertpapier-API am Verifikationsstand.

## Verifikationsumgebung (Vorbereitung)

- Primärer Zielstand: Testsystem (produktive Linux-Installation) über MCP `finance` — Version/Commit, `fm_securities_analysis`, `fm_task_status` (Hintergrundtask AccountReconciliation), `fm_admin_notifications` (Abschlussbenachrichtigung).
- Interferenzbefund lokale IIS (localhost:86): fremde aktive Nutzung am 2026-12-31 (fxqa-Logins 19:58/19:59, Applikationsrecycle 20:52, WAL-Aktivität) — die IIS-Site wird für diese Verifikation NICHT verwendet; stattdessen interferenzfreie separate Kestrel-Instanz unter `D:\temp\FinanceManager\verify-prerelease` (außerhalb des Repos). Abweichung vom Standardweg ist begründet durch Betriebsvertrag §4 (Interferenz → Isolation). Tatsächliche Bindung der Generalprobe: Port **5003** gemäß `appsettings.Production.json` (die ursprünglich geplante Env-Überschreibung auf Port 8090 wurde verworfen; erster Startversuch scheiterte an einer DI-Auflösung in `Program.Main` infolge der Env-Kombination, zweiter Start ohne Env-Override erfolgreich, Health `{"status":"ok"}`). Die Generalprobe nutzt einen selbst publizierten win-x64-Build des PR-Head-Commits `20b3e4f8` — inhaltlich identisch mit dem nach dem Merge in `staging` entstehenden Pre-Release-Baum, da PR #756 über dem fachlichen Stand nur noch einen dokumentationsseitigen Projektstatus-Commit trägt. Für die eigentliche Pre-Release-Verifikation wird das originale Release-Artefakt des neuen Tags heruntergeladen und dessen Commit-Zuordnung nachgewiesen; die wiederholte Backup-Einspielung wird durch Übernahme der in der Generalprobe bereits wiederhergestellten SQLite-Datenbank abgekürzt (gleicher Datenstand, Migrationen inhaltsgleich — beide Builds desselben Baums).
- Datenstand für den exakten Abgleich: Referenzbackup `backup-20261221210831` (der Validierungsdatenstand der xlsx), als ZIP neu gepackt unter `D:\temp\FinanceManager\Backups` (63.386.973 Bytes) — produktive Finanzdaten, nur lokale Verarbeitung, Löschung nach Abschluss.
- Ergänzend Gegenprobe am aktuellen Produktivdatenstand (frisches Backup über MCP), sofern MCP erreichbar.

## Durchführungsprotokoll

(wird fortgeschrieben)

### Generalprobe Restore-Kette (2026-12-31, lokale Verifikationsinstanz)

- Benutzerprovisionierung: `New-FinanceManagerDeveloper.ps1` gegen `http://localhost:5003` (Registrierung über öffentlichen Register-Endpunkt, anschließend Admin-Beförderung direkt in der Instanz-eigenen SQLite-DB — dokumentierte Ausnahme des Provisioning-Skripts, keine produktive Datenbank). `Auth__AllowSelfRegistration` in dieser Instanz gesetzt.
- Backup-Upload über `POST api/setup/backups/upload` (multipart): zunächst HTTP 403 — Ursache: die API-Controller verlangen ausschließlich das JWT-Bearer-Schema (`Authorize(AuthenticationSchemes = JwtBearer...)`), das Login-Cookie allein genügt nicht. Korrektur der Scratchpad-Skripte: JWT aus dem `FinanceManager.Auth`-Cookie als `Authorization: Bearer`-Header mitsenden.
- Restore-Start über `POST api/setup/backups/{id}/apply/start` verlangt zentrale Bestätigung: `confirmationText`/`expectedFileName` müssen exakt dem Backup-Dateinamen entsprechen (`Err_Backup_ConfirmationRequired` bei leerem Body) — Sicherheitsmechanismus wie spezifiziert wirksam.
- Duplikatschutz wirksam: erneuter Upload desselben Dateinamens wird mit `Err_Conflict_DuplicateFileName` abgelehnt; das Skript nutzt dann das vorhandene Backup.
- Wiederherstellung läuft als nicht blockierender Hintergrundtask (Status-Endpunkt `api/setup/backups/restore/status` liefert `running/processed/total` mit Abschnittsfortschritt, z. B. „Security Prices" 120.532 Zeilen). Beobachtete Einspielgeschwindigkeit SQLite: grob 60 Zeilen/s in der Security-Prices-Sektion — Gesamtdauer der Generalprobe rund 45–60 Minuten. Die Instanz blieb währenddessen bedienbar (Health 200).
- **Restore abgeschlossen 2026-12-31 ca. 22:15 UTC** (Status „Wiederherstellung abgeschlossen", letzte Sektion „Build Aggregate Postings" 35.591 Zeilen), kein Fehler.

### Fortsetzung 2026-12-31 ab ~21:35 UTC (nach Merge von PR #756, 21:32 UTC durch martin-stromberg)

#### Befund Frankfurter-API-Pfadumstellung (produktiv wirksam — Eskalation C4)

Erster Berichtsabruf nach dem Restore (21:39 UTC): `fxQuality.isComplete=false`, `excludedPositionCount=8`, alle FX-Kurse `isMissing`. Ursache maschinell belegt: Die Frankfurter-API (`api.frankfurter.dev`) bedient Pfade **ohne** `/v1`-Präfix seit deren Umstellung nicht mehr — `GET /2026-12-21?from=EUR&to=USD` liefert HTTP 404, `GET /v1/2026-12-21?...` liefert 200 mit dem exakten EZB-Referenzkurs (USD 1,0707). Der Produktivcode `FrankfurterFxRateProvider.FetchAsync` baut `{baseUrl}/{path}` ohne `/v1`; die konfigurierte `Fx:BaseUrl` ist `https://api.frankfurter.dev`. Folge: **jeder Live-FX-Abruf des neuen #741-Codes schlägt fehl** — das Feature ist in dieser Konstellation produktiv wirkungslos (Instanz-Log: wiederholte `Frankfurter FX request ... failed`-Warnungen). Das Referenzbackup enthielt 0 `CurrencyExchangeRates`-Zeilen — die Tabelle war produktiv noch nie befüllt, das Feature ist ja Teil dieses Pre-Releases.

Korrektur **ausschließlich auf der lokalen Verifikationsinstanz** (kein Produktivcode-Eingriff, keine Repo-Änderung): `Fx:BaseUrl` in der Instanz-`appsettings.json` auf `https://api.frankfurter.dev/v1` gesetzt, Instanz neu gestartet. Beleg, dass der Mangel reine Konfiguration/Code-Pfadform ist und die Berechnung selbst korrekt arbeitet — zugleich Nachweis, dass ein Konfigurations-Fix (`/v1` an die BaseUrl anhängen) das Problem behebt.

Berichts-Cache: `POST api/portfolio/cache/reset` (HTTP 204) invalidiert den Tagescache; der Neuabruf generierte den Bericht in ~1 Minute inkl. Nachladen der historischen FX-Kurse (danach `fxQuality.isComplete=true`, `excludedPositionCount=0`).

#### Lokale Dress-Rehearsal — Referenzwerte (Datenstand Backup 21.12.2026, Build = PR-Head 20b3e4f8)

Positionen (`verify_positions_byname.py` — Abgleich per Name, da der Restore neue Entitäts-Ids vergibt; die ursprünglich aus dem Backup stammenden Ids des ersten Skripts existieren in der wiederhergestellten Datenbank nicht mehr):

| Position | Ist (openQuantity) | Soll | Status |
|---|---|---|---|
| STOXX | 168,12989 | 168,12989 | **OK exakt** |
| MSCI EM | 61,30584 | 61,30584 | **OK exakt** |
| Xtrackers | 0,00000 | 0 | **OK exakt** |
| S&P 500 (Gegenprobe) | 107,86266 | 107,86266 | **OK exakt — positive Kontrolle bestanden, keine Überelimination** |

Berichtswerte (`verify_report_values.py`, Bericht generiert 21:47 UTC, alle FX-Kurse vollständig):

| Wert | Ist | Soll | Diff | Status |
|---|---|---|---|---|
| Nettodividenden | 1.923,43 | 1.923,43 | ±0,00 | **OK exakt** |
| Nettoeinzahlungen | 19.221,80 | 21.421,80 | −2.200,00 | **ABWEICHUNG — aufgeklärt, Eskalation C6** |
| Kursperformance bereinigt | 6.170,23 | 5.527,88 | +642,35 | **ABWEICHUNG — teilaufgeklärt, Eskalation C6** |

#### Aufklärung Nettoeinzahlungen-Differenz (maschinell reproduzierbar)

Die Differenz beträgt **exakt 2.200,00 EUR = die beiden vollständig verlinkten Storno-Paare** des Referenzbestands (MSCI EM 2×1.000 am 08.06.2026; STOXX 2×100 am 07.08.2026). Nachrechnung am Backup (selbst ausgeführt): naive Summe aller 2026er-Käufe betragsmäßig abzüglich Verkäufe inklusive eliminierter Paare = **21.421,80** (exakt der xlsx-Referenzwert); kanonisch um die Paare bereinigt = **19.221,80** (exakt der Systemwert). Das System implementiert damit exakt die verbindliche `referenzdefinition.md` Kapitel 4 („Betragsmäßig in Netto-Einzahlungen … wird erst auf die nach Kapitel 2, 3 und 5 **wirksamen** Buchungen angewendet" — eliminierte Paare sind nicht wirksam). Der xlsx-Referenzwert 21.421,80 entstand dagegen aus der naiven Vor-Fix-Zählweise (die Python-Replikation bestätigte ihn zirkulär, weil sie dieselbe naive Semantik abbildet) und ist **mit der verbindlichen Storno-Spezifikation unvereinbar**. Zusatzkontrolle: die einzige Fremdwährungs-Trade-Buchung 2026 (RTX Corp, Kauf 8 Stück, 30.10.2026, EUR-Abrechnungsbetrag 1.451,20) ist im Systemwert korrekt enthalten — die FX-Seite der Einzahlungen ist nicht mehr Teil der Differenz.

Fachliche Bewertung: Das System ist hier mit hoher Wahrscheinlichkeit **spezifikationskonform korrekt** und der Referenzwert müsste auf 19.221,80 korrigiert werden — das ist jedoch ausdrücklich Anwenderentscheidung, keine Verifikationsautonomie. Eskalation in clarifications.md C6.

#### Aufklärung Kursperformance-Differenz (Teilanalyse)

Komponenten der Differenz +642,35 (System 6.170,23 vs. Referenz 5.527,88), soweit maschinell belegt:

1. **NetFlow-Konvention** (dominant, invers zur obigen): Die Referenzperformance 5.527,88 rechnet mit der naiven Einzahlungssumme; bei spezifikationskonform kanonischem NetFlow (19.221,80 statt 21.421,80) steigt die bereinigte Performance rechnerisch um dieselben 2.200 — die beiden Abweichungen sind also **keine unabhängigen Fehler, sondern ein einziger Konventionskonflikt** (im Systemwert bereits enthalten).
2. **FX-Stichtag der Bewertung**: Das System bewertet Fremdwährungspositionen im Bericht mit dem EZB-Kurs des **Berichtsdatums** (31.12.2026: USD 1,0585 — selbst aus der Frankfurter-API gelesen), die Referenz mit dem Kurs ihres Validierungsstichtags 21.12.2026 (USD 1,0707). Größenordnung des Effekts auf die USD/GBP-Positionen (~14.700 USD + 1.239 GBP nativ): grob +150 EUR zugunsten des Systemwerts — legitime Zeitdrift im Sinne von C2, weil der Bericht am 31.12. läuft, die Referenz aber am 21.12. eingefroren wurde.
3. Methodische Differenz: Die xlsx-Referenz rechnet positionsweise (Spalten L/M je Position, Summen 68.655,59 → 93.466,69), der Bericht aggregatbasiert (`YearEndValue − YearStartValue − NetFlow` über den Bestandsverlauf); positionsweise Einzahlungszuordnung (inkl. Verkaufserlöse negativpositionierter Bestände, Gebührenbehandlung) ist in der Kompaktheit nicht vollständig rekonstruierbar — Restaufklärung erfordert die Anwenderentscheidung zur Referenzkonvention aus C6, weil jede weitere Zerlegung von der gewählten Einzahlungssemantik abhängt.

Diese Teilaufklärung erklärt die Abweichung **nicht vollständig** und stellt keine stille Korrektur dar — sie ist Grundlage der Eskalation C6.

#### Präzisierung durch vollständige xlsx-Strukturanalyse (2026-12-31 22:10 UTC, maschinell reproduzierbar)

Die xlsx-Spalten wurden vollständig ausgewertet (Überschriften Zeile 1: N=Wertveränderung, O=Bestandsveränderung, **P=Nettoinvestition 2026 (EUR)**, Q=Kursperformance 2026 bereinigt (EUR), R=Dividenden netto, S=Gesamtertrag). Ergebnisse:

1. **Die xlsx-Nettoinvestition ist selbst kanonisch.** ΣP(2:35) = **19.283,22** — positionsweise netto, ohne die eliminierten Storno-Paare (Kontrollprobe MSCI EM: xlsx P=3.500 = exakt die wirksamen Käufe 1.000+1.000+5×100, die Storno-Hin-und-Her-Beträge fehlen). **Der in requirement.md als verbindlich geführte Referenzwert 21.421,80 steht in der xlsx selbst nirgends** — er stammt allein aus der naiven Programmreplikation/Vor-Fix-Bericht und widerspricht damit nicht nur der referenzdefinition.md, sondern auch der eigenen Referenz-xlsx. Die „Bestätigung" in verification-local.md war zirkulär.
2. **Die Kursperformance-Differenz zerlegt sich exakt** (Kontrollrechnung schließt auf den Cent: −302,75 + 883,67 + 61,42 = 642,34 ≈ 642,35):

   | Komponente | System | xlsx | Differenz |
   |---|---|---|---|
   | Endwert 2026 (ΣM) | 93.163,94 | 93.466,69 | −302,75 |
   | Anfangswert 2026 (ΣL) | 67.771,92 | 68.655,59 | **+883,67 (dominant)** |
   | NetFlow (ΣP) | 19.221,80 | 19.283,22 | −61,42 |

3. Verbleibende Einzelfragen (jetzt scharf gestellt): (a) **Anfangswert +883,67** — das System bewertet den 01.01.2026-Bestand niedriger als die xlsx; bei ~15.000 nativen Fremdwährungseinheiten zum Jahresanfang ist das zu groß für reine FX-Stichtagsnuancen (~6 %), Kandidaten: Bewertungsstichtag der WP-Kurse/FX-Kurse zum Jahresanfang, Behandlung der verkauften Positionen (BERENTZEN/ISHSIV-SRI hatten Anfangsbestand), Gebühren in der Kostenbasis; positionsweise Aufklärung erfordert entweder eine positionsweise Anfangswert-Ausgabe des Systems oder die Anwenderentscheidung. (b) **Endwert −302,75** — enthält die belegte FX-Stichtags-Zeitdrift (Berichtsdatum 31.12. mit USD 1,0585 vs. Referenz 21.12. mit 1,0707, Größenordnung +150 EUR zugunsten des Systems, also entgegen der Differenzrichtung — die tatsächliche Endwert-Lücke ist damit eher größer als kleiner); (c) **NetFlow −61,42** — Kandidaten: Gebührenanteile in den positionsweisen Nettoinvestitionen der xlsx (ING-Abrechnungsbeträge enthalten Gebühren) und FX-Abrechnungskurs der RTX-Buchung (xlsx 1.459,73 vs. ING-EUR-Abrechnungsbetrag 1.451,20, Differenz 8,53).

   Zwischenstand der fachlichen Bewertung: Die verbleibenden Differenzen sind um eine Größenordnung kleiner als der ursprünglich vermutete Konflikt und überwiegend konventioneller Natur (Stichtage, Gebührenzuordnung, Abrechnungs- vs. EZB-Kurs) — aber sie sind **nicht** restlos belegt, und die Festlegung der verbindlichen Referenzkonvention bleibt Anwenderentscheidung (C6).

#### Vertiefung Anfangswert-Komponente (22:20 UTC, positionsweise am Backup nachgerechnet)

Positionsweiser Abgleich der xlsx-L-Werte gegen kanonische Bestände und Schlusskurse des Backups (selbst gerechnet, Elimination vollständig verlinkter Paare, letzter Schlusskurs vor dem 01.01.2026) — Ergebnis: **Alle Positionen bis auf eine stimmen in Bestand und Kurs exakt mit den xlsx-Annahmen überein.** Die Ausnahme:

- **Orion Office REIT Inc: xlsx-Bestand 350 vs. systemseitig belegbarer Bestand 149.** Im gesamten Referenzdatenbestand existiert nur **eine** Orion-Trade-Buchung (Kauf 149 Stück am 17.09.2025, keine Stornos, keine weiteren Käufe). Der Bestand 149 ist zugleich der heutige Systembestand (fxQuality nativeMarketValue 337,49 / Kurs 2,265 = 149). Das heißt: Entweder fehlen im produktiven Datenbestand Buchungen über weitere 201 Anteile (Erfassungslücke in der realen Buchführung, z. B. nicht als Wertpapierbuchung erfasste Zukäufe), oder die xlsx-Bestandsannahme 350 ist unzutreffend. Wertbeitrag der Differenz zum 01.01.2026: 201 × 2,26 = **454,26 EUR** — mehr als die Hälfte der Anfangswert-Komponente (883,67) ist damit keine Berechnungs-, sondern eine **Datenbestandsfrage**, die nur der Anwender anhand seiner Belege klären kann. Wichtig: Diese Differenz ist unabhängig von allen Projekt-Fixes — sie läge in jeder Programmversion vor.
- FX-Seite des Jahresanfangs: EZB-Kurse 30.12./31.12.2025 unterscheiden sich nur marginal (USD 1,1757/1,1750) — die restlichen ~429 EUR der Komponente sind **nicht** durch Stichtagsnuancen erklärbar. Eingegrenzter Befund: Der System-Anfangswert abzüglich des EUR-Positionsanteils impliziert einen Fremdwährungsanteil von 12.588,54 gegenüber 13.017,93 in der xlsx-Konvention (Verhältnis 0,967); keine einzelne EZB-Stichtagskonvention (30.12./31.12./02.01.) reproduziert diesen Wert. Zusätzlicher Datenqualitätshinweis am Rand: Die Microsoft-Schlusskurse um den Jahreswechsel sind erratisch (26.12.: 487,71 / 29.12.: 413,55 / 30.12.: 413,35 / 31.12.: 483,62 / 02.01.: 403,70) — auffällige Provider-Artefakte, die jede stichtagsgenaue Bewertung dieser Position verrauschen; die xlsx nutzt den 31.12.-Ausreißer 483,62.
- Endwert-Komponente: unverändert FX-Stichtags-Zeitdrift als Teilerklärung; NetFlow-Komponente 61,42: unverändert Gebühren/Abrechnungskurs-Kandidaten, keine weitere Vertiefung in diesem Schritt.

**Gesamtbewertung der Eskalation C6 nach dieser Vertiefung:** Von den ursprünglich 642,35 Differenz sind ~454 (Orion-Datenbestand) eindeutig keine Berechnungsfrage, ~150+ legitime FX-Zeitdrift (C2), und ~429 FX-Konvention Jahresanfang + 61 NetFlow-Konvention verbleiben als zu klärende Bewertungskonventionen. Die Berechnungspipeline selbst (Storno-Semantik, Positionen, Dividenden) ist in allen prüfbaren Punkten exakt.

#### Verifikationsumgebung Ist-Zustand (fortlaufend)

- Lokale Instanz: selbst publizierter win-x64-Build des PR-Heads, `D:\temp\FinanceManager\verify-prerelease`, Port 5003, SQLite-DB `data/financemanager.db` mit vollständig wiederhergestelltem Referenzbestand; Instanz nach FX-Konfigurationskorrektur und Bootstrap-Marker-Reset (nur Testinstanz) voll funktionsfähig. Startparameter dokumentiert: `ASPNETCORE_ENVIRONMENT=Production`, `ConnectionStrings__Default` absolut auf die Datenbank, eigengenerierter Test-JWT-Key (nicht versioniert, nur Instanz).
- Der Berichtsabruf nach dem Restore benötigte zwingend `POST api/portfolio/cache/reset` — der Tagescache war mit dem FX-unvollständigen Erststand befüllt worden.

#### Nachweis am originalen Pre-Release-Artefakt v1.40.0-rc.15 (2026-12-31 22:42 UTC)

Nach Abschluss des Pre-Release-Workflows (22:38 UTC, success — Tag/Commit-Zuordnung in integration-evidence.md) wurde das **originale win-x64-Release-Artefakt** über `gh release download v1.40.0-rc.15` bezogen (80,4 MB), nach `D:	emp\FinanceManagererify-rc15` entpackt, mit einer **Kopie der Dress-Rehearsal-SQLite-Datenbank** (gleicher Datenstand) und derselben dokumentierten Instanz-Konfiguration (Fx-BaseUrl mit `/v1`, absoluter ConnectionString, Test-JWT-Key) als eigenständige Instanz auf Port 5003 gestartet. Der Bericht wurde nach Cache-Reset **auf dem Release-Artefakt neu generiert** (GeneratedUtc 2026-12-31T22:42:28Z).

Ergebnis: **vollständige Übereinstimmung mit der Dress-Rehearsal** — Positionen 4/4 exakt (STOXX 168,12989 / MSCI EM 61,30584 / Xtrackers 0 / S&P 500 107,86266), Nettodividenden exakt 1.923,43, Nettoeinzahlungen 19.221,80 und Kursperformance 6.170,23 numerisch identisch reproduziert (eskalierte Werte, C6); Reconciliations-Protokoll und Abschlussbenachrichtigung aus der übernommenen Datenbank werden vom Artefakt korrekt ausgeliefert. Damit ist die Verifikation gegen den **tatsächlich im Pre-Release verfügbaren Stand** geführt — der Eigenbau der Dress-Rehearsal ist nur noch historischer Zwischenschritt.

