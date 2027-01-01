# Pre-Release-Verifikation — Phase-1-Referenzabgleich

Status: produktiver rc.15-Nachweis am 2027-01-01 erbracht; verbleibende Produkt-/Datenbefunde C4/C7, die Orion-Bestandsfrage und die Cashflow-Produktfrage bleiben offen.
Begonnen: 2026-12-31 (UTC). Reihenfolge laut plan.md: (1) lokale Vorverifikation [abgeschlossen, siehe verification-local.md] → (2) CI-Gate → (3) Admin-Merge → (4) Pre-Release-Generierung → (5) Verifikation gegen den Pre-Release-Stand.

## unbewiesen

- Direkter produktiver Live-Abruf der DepotDevelopment-/Kursperformance über MCP — im rc.15-MCP-Werkzeugumfang existiert kein Berichtsendpunkt; der Wert ist am originalen Pre-Release-Artefakt nachgewiesen, produktiv aber nicht über MCP direkt abrufbar. Die produktiven Positions- und Security-Cashflow-Werte sind dagegen nachgewiesen.
- Watchdog-Dauerbetrieb (Stundentakt über Tage, 24h-Wiederholregel) — bewusst dem Dauerbetrieb vorbehalten, nicht Teil dieses Nachweises.

## kaputt

Keine (Stand Verifikationsbeginn).

## unbekannt

- Kursdrift der produktiven Kursperformance seit dem 21.12.2026 — weiterhin nicht direkt bekannt, weil DepotDevelopment über MCP nicht abrufbar ist. Für die Mengen- und Buchungsreferenzwerte ist die Drift dagegen produktiv aufgelöst: Buchungsdrift +66,48 Nettodividenden aus anderen Wertpapierfächern, in den vier Positionsfächern keine Buchungsbewegung seit dem Backup, und die rc.15-Aggregate sind driftfrei zur rc.14-Baseline.

## Herleitung der Prüfformeln (maschinell reproduzierbar)

Aus der Referenz-xlsx hergeleitet und an den Summenzeilen verifiziert (selbst nachgerechnet):

- `Kursperformance bereinigt (2026) = Σ (Wert heute EUR − Wert 01.01.2026 EUR) − Σ Einzahlungen` = 24.811,10 − 19.283,22 = **5.527,88** ✓ (deckt sich mit dem Referenzwert)
- Berichtsnäherung: `DepotDevelopment[2026].YearEndValue − YearStartValue − NetFlow`. **Präzisierung 2027-01-01:** Das ist nur dann dasselbe wie die xlsx-Kursperformance, wenn `NetFlow` denselben Cashflowbegriff wie die xlsx-Spalte „Nettoinvestition" verwendet. Der API-Vertrag definiert `NetFlow`/`NetDepositsCurrentYear` jedoch ausdrücklich als Buy minus Sell **ohne Gebühren**; die xlsx-Nettoinvestition ist dagegen ein externer Cashflow **inklusive Gebühren**. Für einen gleichartigen Vergleich muss daher `NetFlow + |Σ Fee|` verwendet werden.
- `Nettodividenden` und `Nettoeinzahlungen` sind direkte Felder des Cashflow-DTO (`NetDividendsCurrentYear`, `NetDepositsCurrentYear`); die System-Nettoeinzahlungen sind dabei bewusst die gebührenexklusive Ein-/Auszahlungskennzahl und nicht die gebühreninklusive xlsx-Nettoinvestition. **Jahreswechsel 2027:** Bei der produktiven Nachverifikation ab 2027 zeigen diese `CurrentYear`-Felder auf 2027; für die 2026er-Referenzwerte sind `fm_reporting_aggregate` mit `year=2026` bzw. die abgeschlossene DepotDevelopment-Zeile 2026 zu verwenden.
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
- Endwert- und NetFlow-Komponenten waren zu diesem Zeitpunkt nur teilerklärt; die vollständige Auflösung erfolgte unmittelbar anschließend und steht im nächsten Abschnitt.

**Zwischenbewertung vor der endgültigen Zerlegung:** Von den ursprünglich 642,35 Differenz waren ~454 (Orion-Datenbestand) eindeutig keine Berechnungsfrage und ~150+ legitime FX-Zeitdrift (C2); ~429 FX-Konvention Jahresanfang + 61 NetFlow-Konvention blieben zunächst offen. Die endgültige Auflösung dieser Reste ersetzt diese Zwischenbewertung im folgenden Abschnitt.

#### Vollständige Zerlegung der Restdifferenzen (2026-12-31 23:45 UTC, maschinell reproduzierbar)

Die drei Restkomponenten sind inzwischen **vollständig erklärt**; die Einzelrechnungen liegen unversioniert in `_scratchpad/analyse_anfangswert.py`, `_scratchpad/analyse_netflow.py` und den zugehörigen Ausgaben. Keine Produktivdaten im Repo, nur aggregierte Referenzgrößen:

1. **Anfangswert +883,67 — vollständig zerlegt.** Der positionsweise Abgleich zeigt: Bestände, Schlusskurse und Kursdaten aller Positionen zum 31.12.2025 entsprechen exakt den xlsx-Annahmen; die einzige Mengenabweichung ist weiterhin Orion Office REIT (systemseitig belegbarer Bestand 149 statt xlsx 350, Wertbeitrag 201 × 2,26 = **454,26**). Rechnet man die übrigen Fremdwährungspositionen mit den xlsx-EZB-Kursen (31.12.2025: USD 1,175 / GBP 0,8726), schließt die xlsx-Summe bis auf diese 454,26 exakt. Der tatsächlich vom System verwendete Fremdwährungsanteil ist dagegen um **429,41** niedriger, weil die lokale Verifikationsdatenbank für den 31.12.2025 keine stichtagsnahen Kurse enthielt, sondern ältere lazy-gefüllte Cache-Sätze: USD **1,2271 vom 31.12.2020** und GBP **0,84028 vom 31.12.2021** (xlsx/stichtagsrichtig: USD 1,175 / GBP 0,8726). Die Kontrollrechnung mit den nativen Fremdwährungswerten ergibt exakt die beobachtete Differenz: USD-Anteil 13.505,71 / 1,2271 statt / 1,175 sowie GBP-Anteil 1.329,60 / 0,84028 statt / 0,8726 → **−429,41**. Zusammen mit Orion −454,26 ergibt das **−883,67** am Anfangswert; da der Anfangswert in der Performanceformel subtrahiert wird, erhöht er die Systemperformance um +883,67. Damit ist die zuvor offene „FX-Konvention Jahresanfang" nicht mehr eine Stichtagsnuance, sondern ein konkreter **FX-Cache-/Lazy-Fill-Defekt**: `FxRateService` verwendet den neuesten gespeicherten Kurs vor dem Stichtag, ohne je einen neueren stichtagsnahen Kurs nachzuladen, sobald ein älterer Satz existiert; die Verifikationsdatenbank enthielt nur sieben FX-Sätze (u. a. USD 2020/2026, GBP 2021/2026), obwohl die Frankfurter-API den exakten 31.12.2025-Kurs liefert. Als Produktbefund in clarifications.md **C7** ausgewiesen — keine stille Korrektur.
2. **Endwert −302,75 — vollständig erklärt.** Die Endwert-Lücke besteht aus derselben Orion-Mengendifferenz (−455,27 mit Kurs 2,265) und der legitimen FX-Zeitdrift vom xlsx-Validierungsstichtag 21.12.2026 zum Berichtsdatum 31.12.2026 (**+152,50**: USD 1,0707 → 1,0585, GBP 0,83743 → 0,833). Summe −455,27 + 152,50 = **−302,76 ≈ −302,75**. Hier liegt keine weitere unerklärte Berechnungsdifferenz vor; die Zeitdrift ist genau die in C2 vorgesehene Einordnung.
3. **NetFlow −61,42 — vollständig erklärt.** Die positionsweisen Differenzen summieren sich exakt auf 61,42 und sind centgenau die zugehörigen Gebührenbuchungen der 2026er-Transaktionen: EPR 16,29 + ISHSIV-SRI 11,44 + HSBC MSCI World 11,34 + RTX 8,53 + Terna 7,42 + Berentzen 6,40 = **61,42**. Die xlsx-Spalte „Nettoinvestition 2026" ist damit **gebühreninklusiv**; der System-NetFlow (`SecurityCashflowHelper.NetTradeFlow`) zählt dagegen nur Buy/Sell und lässt Fee-Buchungen außen vor. Das ist eine echte Referenzkonventionsfrage bzw. bei kanonischer xlsx-Referenz ein fachlicher Umsetzungsunterschied — keine numerisch unerklärte Abweichung. Der zuvor vermutete RTX-Abrechnungskurs ist nicht die Ursache: RTX allein beträgt exakt die separate Fee-Buchung 8,53.

**Revidierte Gesamtbewertung:** Die komplette Kursperformance-Differenz +642,35 ist jetzt centgenau erklärt: +883,67 Anfangswert (454,26 Datenbestandsfrage Orion + 429,41 FX-Cache-Defekt) − 302,75 Endwert (Orion −455,27, legitime FX-Zeitdrift +152,50) + 61,42 Gebührenkonvention im NetFlow. Verbleibende fachliche Entscheidungen/Befunde: Orion-Datenbestand durch den Anwender prüfen, FX-Cache-Defekt C7 beheben, Gebühreninklusion der kanonischen Nettoinvestition festlegen/umsetzen. Die Storno-Semantik, Positionsbestände und Nettodividenden bleiben unverändert exakt nachgewiesen.

#### Vertragliche Präzisierung der Cashflow-Kennzahlen (2027-01-01 00:20 UTC, Quellcodevertrag geprüft)

Die bisherige Formulierung „Gebührenkonvention/Umsetzungsunterschied" ist weiter zu schärfen. Der Produktcode unterscheidet die beiden Kennzahlen ausdrücklich und testet sie getrennt:

1. `PortfolioDepotDevelopmentYear.NetFlow` ist im API-Vertrag dokumentiert als „sum of buy posting amounts (absolute) minus the sum of sell posting amounts" — **ohne Gebühren** (`FinanceManager.Shared/Dtos/Portfolio/PortfolioDepotDevelopmentDto.cs`). Ebenso beschreibt `SecurityCashflowHelper.NetTradeFlow` explizit die „Netto-Einzahlungen"-Kachel ohne Gebühren (`FinanceManager.Application/Securities/ReturnAnalysis/SecurityCashflowHelper.cs`); der Test `NetTradeFlow_ShouldSubtractSales_WhenBuysAndSellsExist` enthält eine Fee-Buchung und erwartet, dass sie ignoriert wird.
2. Der separate Vertrag `SecurityCashflowHelper.ExternalCashflow` nimmt Gebühren dagegen bewusst als gebundenes Kapital auf und wird im Performance-/Modified-Dietz-Teil des Berichts verwendet (`PortfolioAnalysisReportService.ExternalCashflowInPeriod`). Es handelt sich also nicht um eine versehentlich vergessene Gebühr, sondern um zwei nebeneinander existierende, dokumentierte Kennzahldefinitionen.
3. Konsequenz für den Referenzabgleich: Die xlsx-„Nettoinvestition" **19.283,22** ist ein externer Cashflow inklusive Gebühren. Zieht man die centgenau belegten Gebühren **61,42** ab, ergibt sich **19.221,80** — exakt der Systemwert `NetDepositsCurrentYear`/`NetFlow`. Für die vertraglich definierte Systemkennzahl liegt damit **keine Restabweichung** vor.
4. Konsequenz für die Kursperformance: Der Rohvergleich 6.170,23 gegen 5.527,88 mischte die beiden Cashflowbegriffe. Ein gleichartiger Vergleich muss die 61,42 Gebühren beim Systemcashflow hinzurechnen und reduziert die aus der Depotentwicklung abgeleitete vergleichbare Systemperformance auf **6.108,81** (6.170,23 − 61,42). Die dann verbleibende Differenz zur xlsx beträgt **+580,93** und ist exakt die verbleibende Bewertungsdifferenz aus Anfangswert (+883,67) und Endwert (−302,75, Rundung). Die 61,42 sind damit ein **Metrikvergleichsartefakt**, nicht die numerische Spur eines Implementierungsfehlers.
5. Offen bleibt ausschließlich die Produktfrage, ob zusätzlich eine xlsx-vergleichbare externe-Cashflow-/Nettoinvestitionsgröße inklusive Gebühren ausgewiesen oder ob die bestehende Definition der Nettoeinzahlungen geändert werden soll. Das ist eine fachliche Produktentscheidung; sie ändert nichts an der exakten numerischen Verifikation der bestehenden Systemkennzahlen.

#### Verifikationsumgebung Ist-Zustand (fortlaufend)

- Lokale Instanz: selbst publizierter win-x64-Build des PR-Heads, `D:\temp\FinanceManager\verify-prerelease`, Port 5003, SQLite-DB `data/financemanager.db` mit vollständig wiederhergestelltem Referenzbestand; Instanz nach FX-Konfigurationskorrektur und Bootstrap-Marker-Reset (nur Testinstanz) voll funktionsfähig. Startparameter dokumentiert: `ASPNETCORE_ENVIRONMENT=Production`, `ConnectionStrings__Default` absolut auf die Datenbank, eigengenerierter Test-JWT-Key (nicht versioniert, nur Instanz).
- Der Berichtsabruf nach dem Restore benötigte zwingend `POST api/portfolio/cache/reset` — der Tagescache war mit dem FX-unvollständigen Erststand befüllt worden.

#### Nachweis am originalen Pre-Release-Artefakt v1.40.0-rc.15 (2026-12-31 22:42 UTC)

Nach Abschluss des Pre-Release-Workflows (22:38 UTC, success — Tag/Commit-Zuordnung in integration-evidence.md) wurde das **originale win-x64-Release-Artefakt** über `gh release download v1.40.0-rc.15` bezogen (80,4 MB), nach `D:\temp\FinanceManager\verify-rc15` entpackt, mit einer **Kopie der Dress-Rehearsal-SQLite-Datenbank** (gleicher Datenstand) und derselben dokumentierten Instanz-Konfiguration (Fx-BaseUrl mit `/v1`, absoluter ConnectionString, Test-JWT-Key) als eigenständige Instanz auf Port 5003 gestartet. Der Bericht wurde nach Cache-Reset **auf dem Release-Artefakt neu generiert** (GeneratedUtc 2026-12-31T22:42:28Z).

Ergebnis: **vollständige Übereinstimmung mit der Dress-Rehearsal** — Positionen 4/4 exakt (STOXX 168,12989 / MSCI EM 61,30584 / Xtrackers 0 / S&P 500 107,86266), Nettodividenden exakt 1.923,43, Nettoeinzahlungen 19.221,80 und Kursperformance 6.170,23 numerisch identisch reproduziert (eskalierte Werte, C6); Reconciliations-Protokoll und Abschlussbenachrichtigung aus der übernommenen Datenbank werden vom Artefakt korrekt ausgeliefert. Damit ist die Verifikation gegen den **tatsächlich im Pre-Release verfügbaren Stand** geführt — der Eigenbau der Dress-Rehearsal ist nur noch historischer Zwischenschritt.

#### Produktionsaktuelles unabhängiges Positionsorakel (2027-01-01 ca. 01:40 UTC, noch rc.14)

Zur Vorbereitung des produktiven Nachweises wurden die vollständigen Postinglisten der vier Referenzfächer ausschließlich lesend über `fm_postings_query` abgerufen und unabhängig vom Produktivcode nachgerechnet (`_scratchpad/rechne_live_positionen.py`, unversioniert): vollständig bidirektional verlinkte Storno-Paare eliminiert, Kauf mit gespeichertem Mengenvorzeichen, Verkauf minus Betrag. Ergebnis: STOXX 168,12989 (63 Postings, 1 eliminiertes Paar), MSCI EM 61,30584 (14 Postings, 1 Paar), Xtrackers 0,00000 (9 Postings, 2 Paare), S&P 500 107,86266 (56 Postings, 0 Paare). Alle vier Werte sind exakt die Referenzwerte. Damit steht fest, dass der aktuelle produktive Buchungsbestand die erwartete korrigierte Semantik hergeben muss; die rc.14-Anzeige weicht allein wegen der alten storno-blinden Auswertung ab.

Zusätzlich wurde der bereits vorhandene Systembackup-Datensatz vom 2026-12-22 14:18 UTC ohne Schreibzugriff über `fm_admin_backups` heruntergeladen und mit `repliziere_bericht.py` geprüft. Die absichtlich fehlerhafte Replikation liefert weiterhin Xtrackers 60 × 152,82 = 9.169,20, STOXX 169,904, MSCI EM 79,0293, S&P 500 107,863, Netto-Einzahlungen 21.421,80 und Dividenden brutto 2.197,62. Dieses Backup enthält Buchungen nur bis 2026-12-17 und ist deshalb für Kontosalden nicht aktuell; für die vier Positionsfächer ist es wegen der leeren Driftkontrolle seit 2026-12-21 repräsentativ. Das produktionsaktuelle Live-Postingorakel des vorherigen Absatzes ist der stärkere Nachweis.


#### Produktiver rc.15-Nachweis über MCP `finance` (2027-01-01 02:01–02:06 UTC)

Das produktive Auto-Update ist planmäßig eingetreten und maschinell belegt:

- Letzter erfolgreicher rc.14-Adminstatus: **2027-01-01 02:00:18 UTC** (`installedVersion 1.40.0-rc.14`, Status `Ready`). Erster erfolgreicher rc.15-Adminstatus: **02:01:20 UTC**; er meldet `installedVersion 1.40.0-rc.15`, `commitSha ad6319565359cf7adc6ea656e978acda1eb905f4`, `runtimeIdentifier linux-x64`, `status NoUpdate`, `lastCheckedAt 2027-01-01T02:01:05.8825207Z`, `downloadedAssetName FinanceManager-v1.40.0-rc.15-linux-x64.zip`, `lastError null` und weiterhin `scheduledInstallTime 03:00`. Der tatsächliche Installationsstart ist nicht direkt sichtbar; die extern beobachtbare Umstellung liegt zwischen diesen beiden erfolgreichen Antworten und damit innerhalb einer Obergrenze von **62 Sekunden**. Der Zeitpunkt ist konsistent mit dem konfigurierten 03:00-Fenster in serverlokaler UTC+1-Zeit.
- Der produktive Werkzeugumfang wuchs von 38 auf 40 MCP-Werkzeuge; exakt die beiden Schritt-4-Werkzeuge `fm_account_balance_history` und `fm_postings_aggregate` kamen hinzu, kein bestehendes Werkzeug entfiel (`_scratchpad/toollistenvergleich_rc15.txt`, unversioniert).

Die vier produktiven Positionsbestände sind nach dem Update exakt die erwarteten Werte:

| Position | rc.14 vor dem Update | rc.15 nach dem Update | Erwartung |
|---|---:|---:|---:|
| iShares STOXX Europe 600 | 171,67713 | **168,12989** | 168,12989 |
| iShares MSCI EM | 96,75284 | **61,30584** | 61,30584 |
| Xtrackers | 120,00000 | **0,00000** | 0,00000 |
| Gegenprobe S&P 500 | 107,86266 | **107,86266** | 107,86266 |

Die Security-Jahresaggregate 2026 sind nach dem Update unverändert zur rc.14-Baseline und damit driftfrei: Buy **−22.448,82**, Sell **+3.227,02**, Dividend **+2.274,85**, Tax **−284,94**, Fee **−61,42**. Daraus ergeben sich Nettodividenden **+1.989,91**, System-Nettoeinzahlungen gebührenexklusiv **+19.221,80** und xlsx-vergleichbare Nettoinvestition inklusive Gebühren **+19.283,22**. Das bestätigt produktiv die vertragliche Gebührenzerlegung; die bereits dokumentierte Buchungsdrift +66,48 bei den Nettodividenden gegenüber dem Referenzbackup bleibt bestehen und ist keine Update-Abweichung.

Beide neuen Werkzeuge wurden produktiv fachlich benutzt: `fm_postings_aggregate` lieferte als Probe für ein Bankkonto im Jahr 2026 `count=1703` sowie eine nicht-leere Jahressumme bei `reversalMode=includeAll` (Beträge nur im unversionierten Rohbeleg); `fm_account_balance_history` wurde für alle 11 Konten abgefragt. Der unabhängige Saldenvergleich ist in verification-reconciliation.md dokumentiert. Die produktive Kursperformance ist über MCP weiterhin nicht direkt abrufbar; ihr Artefakt-Nachweis und die centgenaue Zerlegung der Abweichung bleiben die maßgeblichen Belege.
