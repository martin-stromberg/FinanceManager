# Clarifications — Schritt 7

## C1: Gegenprobe-Semantik 107,86266 (Interpretationsklärung, nicht blockierend)

Die Projektleiter-Weisung „Der vorherige Ausreißerwert 107,86266 darf nicht mehr auftreten" steht im Widerspruch zu den verbindlichen Projektartefakten:

- `Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md`, Zeile 235: „S&P 500 (Gegenprobe: Bestand ohne Stornobuchungen) | 107,86266"
- Issue #734: „Bei einer reinen Nachbuchung vom 03.10.2022 ohne Storno liefert MCP den korrekten Wert 107,86266. Der Fehler tritt daher nicht generell bei Mengenaggregationen auf, sondern konkret in Verbindung mit Stornierungen."
- Projekt-`requirement.md`, Zeile 69: „die Gegenprobe ohne Storno bleibt 107,86266"
- `pending-verification.md`, Zeile 6: „Gegenprobe ohne Storno 107,86266 [sind] bestätigt oder Abweichungen sind erklärt"
- Die manuell validierte `Depotanalyse_2026.xlsx` weist den S&P-500-Bestand selbst mit 107,86266 als korrekt aus.

Fachliche Lesart: 107,86266 ist der KORREKTE S&P-500-Bestand. Die Position ist nicht stornobetroffen (0 eliminierte Paare in der unabhängigen Gegenprobe); der Wert ist eine positive Kontrolle — er muss nach dem Fix unverändert bestehen bleiben. Ein Abweichen von 107,86266 würde beweisen, dass die Korrektur überzogen eliminiert. Die Referenzdefinition ist vom Anwender verbindlich bestätigt und hat Vorrang vor der kürzeren Projektleiter-Formulierung. Die Verifikation prüft daher: S&P 500 = 107,86266 MUSS bestätigt werden; zugleich darf der Wert nirgendwo als Phantom-/Fehlbetrag einer anderen Position auftreten.

Eskalationsbedarf: nur falls die Pre-Release-Verifikation für S&P 500 einen von 107,86266 abweichenden Wert zeigt oder der Projektleiter auf der wörtlichen Lesart besteht — dann Anwender-Entscheidung einholen.

## C2: Berichtswerte-Zeitabhängigkeit (Verfahrenshinweis, nicht blockierend)

Die Referenzwerte wurden am 21.12.2026 validiert. Kursperformance bereinigt ist kursstandsabhängig; Nettoeinzahlungen/Nettodividenden sind kalenderjahresbezogen und damit innerhalb 2026 stabil, sofern keine neuen Buchungen eingehen. Die Pre-Release-Verifikation muss deshalb die Kurs-Stichtage der verwendeten Preise und etwaige Buchungen nach dem 21.12.2026 festhalten; legitimerweise zeitbedingte Abweichungen sind fachlich zu erklären statt als Fehler zu werten — oder der Abgleich erfolgt datenstandsgenau gegen den Referenzdatenbestand (Backup 21.12.2026) im identischen Pre-Release-Build.

## C3: Admin-Merge technisch blockiert — Eskalation an den Anwender (blockierend für Pre-Release-Nachweis)

Befund 2026-12-31, 20:40 UTC: PR #756 ist vollständig grün (`build & test` pass 58m55s, alle anderen Checks pass) und mergeable, aber der Admin-Merge scheitert an der Branch-Protection: GitHub verlangt mindestens 1 approving review eines Benutzers mit write access (`GraphQL: At least 1 approving review is required`). Das Agentenkonto `softwarewerkstatt` hat nur die Berechtigung **write** (geprüft über `gh api .../collaborators/softwarewerkstatt/permission`), nicht admin; der `--admin`-Bypass steht damit nicht zur Verfügung, und ein eigenes Review zählt nicht, weil `softwarewerkstatt` zugleich PR-Autor ist. Historisch wurden alle staging-Merges (z. B. PR #744/#743/#731) durch `martin-stromberg` persönlich ausgeführt.

Fachliche Bewertung: Die im Projektplan verbindlich erteilte Autorisierung „Admin-Merge nach erfolgreichen Checks" ist vom Anwender gemeint und erteilt, aber mit den tatsächlichen GitHub-Berechtigungen des Agentenkontos technisch nicht umsetzbar. Das ist keine Scope-Frage, sondern eine Zugriffsbedingung.

Erforderliche Anwenderhandlung (eine von):
1. Merge von PR #756 durch `martin-stromberg` selbst (ein Klick, alle Checks sind grün), oder
2. approving review durch einen write-berechtigten Drittaccount, oder
3. temporäre Admin-Berechtigung für `softwarewerkstatt` bzw. Anpassung der Branch-Protection.

Bis dahin: Die Verifikation läuft auf der inhaltsidentischen lokalen Verifikationsinstanz (Commit `20b3e4f8` = PR-Head) weiter; der Nachweis „gegen den tatsächlich im Pre-Release verfügbaren Stand" samt Pre-Release-Tag/Commit-Zuordnung bleibt bis zum Merge ausstehend und ist als unbewiesen ausgewiesen.

**ERLEDIGT 2026-12-31 21:32 UTC:** Der Anwender hat PR #756 selbst gemergt (Merge-Commit `ad631956`, mergedBy martin-stromberg) — Variante 1 der geforderten Anwenderhandlungen.

## C4: Frankfurter-API-Pfadumstellung bricht FX-Live-Abruf — produktiv wirksamer Defekt im frisch gemergten Stand (blockierend für #741-Produktivnutzen)

Befund 2026-12-31, maschinell belegt: Die Frankfurter-API bedient nur noch Pfade **mit** `/v1`-Präfix. `GET https://api.frankfurter.dev/2026-12-21?from=EUR&to=USD` → HTTP 404; `GET https://api.frankfurter.dev/v1/2026-12-21?...` → HTTP 200 mit exaktem EZB-Referenzkurs. Der Produktivcode (`FinanceManager.Web/Services/FrankfurterFxRateProvider.cs`, `FetchAsync` baut `{baseUrl}/{path}`) und die Konfiguration (`Fx:BaseUrl = https://api.frankfurter.dev` in `Web/appsettings.json`) erzeugen Aufrufe ohne `/v1`. Folge: **sämtliche Live-FX-Abrufe des #741-Codes schlagen fehl**, Fremdwährungspositionen werden aus der EUR-Bewertung ausgeschlossen (`fxQuality.isComplete=false` — die Qualitätstransparenz funktioniert wie spezifiziert, das Feature selbst aber nicht).

Lokal belegter Fix: `Fx:BaseUrl` auf `https://api.frankfurter.dev/v1` setzen genügt (reine Konfiguration, keine Code-Änderung nötig) — danach lädt das System alle historischen Kurse nach und der Bericht wird vollständig EUR-bewertet. Auswirkung produktiv: Sobald das Pre-Release auf dem Testsystem installiert ist, wird die EUR-Bewertung dort ebenfalls unvollständig sein. Das ist ein echter, wenn auch klein zu behebender Produktdefekt des frisch integrierten Stands — entstanden durch externe API-Drift nach der Schritt-6-Implementierung; die Schritt-6-Abnahme prüfte die Provider-Rufe nicht gegen die reale API.

Erforderliche Entscheidung: Korrektur als eigener kleiner Fix (appsettings-Default und/oder Code-Pfadform, plus Regressionstest gegen die reale API-Struktur) — in diesem Projekt ist keine Implementierung vorgesehen; die Verifikation weist den Befund aus und verifiziert die fachliche Korrektheit der Berechnung über die lokal korrigierte Konfiguration. **Empfehlung: separates Folgeissue oder Schnellkorrektur vor der Main-Promotion**, da die Main-Promotion sonst ein wirkungsloses #741 ausliefert.

## C5: Reconciliationslauf entfällt für Benutzer, die nach dem Bootstrap entstehen — Restore-von-Alt-Daten-in-frische-Instanz betroffen

Befund (Details in verification-reconciliation.md): `EnsureBootstrapAsync` legt Runs nur für zum Bootstrap-Zeitpunkt existierende Benutzer an und markiert sich anschließend endgültig als completed. `CaptureRestoredAsync`/`EnsureCapturedAsync` legen selbst keinen Run an. Folge: Wird ein Benutzer nach dem Bootstrap angelegt — insbesondere per **Restore eines Alt-Backups in eine frisch aufgesetzte Instanz** —, läuft für ihn nie ein Reconciliationslauf, obwohl gerade dieser Fall Alt-Aggregate mitbringt. Für den Produktiv-Hauptfall (Update einer bestehenden Installation mit vorhandenen Benutzern) ist der Pfad korrekt und der Nachweis produktiv noch ausstehend; für Neu-registrierte Benutzer ist das Fehlen fachlich vertretbar (keine Alt-Daten). Die Restore-Rekonstruktion ist jedoch dokumentiertes Szenario (vgl. Schritt-3-Präzisierung „restore-sicher") — Eskalation zur fachlichen Bewertung, ob hier ein Folgeissue nötig ist. Kein Handlungsbedarf für die laufende Verifikation: Die Generalprobe der Mechanik wurde über einen dokumentierten Marker-Reset auf der Wegwerf-Testinstanz erbracht.

## C6: Referenzwerte Nettoeinzahlungen/Kursperformance im Konflikt mit der verbindlichen Storno-Spezifikation — Anwenderentscheidung erforderlich (blockierend für Phasenabschluss)

Maschinell belegt (Details in verification-prerelease.md): Der Systemwert der Nettoeinzahlungen 2026 beträgt exakt **19.221,80**; die Differenz zum Referenzwert 21.421,80 beträgt exakt **2.200,00 = die beiden vollständig verlinkten Storno-Paare** (MSCI EM 2×1.000, STOXX 2×100). Das System folgt exakt der verbindlichen `referenzdefinition.md` Kapitel 4 (nur wirksame Buchungen zählen); der xlsx-Referenzwert summiert die eliminierten Paare mit und ist damit **mit der eigenen Projekt-Spezifikation unvereinbar**. Die „Bestätigung" des Werts durch die Python-Replikation war zirkulär (beide naive Semantik).

Fachliche Sachlage: Eine stornierte Buchung ist real nicht als Einzahlung geflossen (Abbuchung + vollständige Rückerstattung heben sich auf). Die kanonische Summe 19.221,80 bildet den realen Mittelfluss ab; die naive Summe 21.421,80 bläht ihn um die hin-und-zurück-Beträge auf. Die Spezifikation wurde vom Anwender verbindlich bestätigt — die xlsx-Zahl hingegen entstand zeitlich vor dieser Präzisierung aus der damaligen Programmlogik.

Die Kursperformance hängt am selben Konventionspunkt (NetFlow geht invers ein), zusätzlich an der FX-Stichtagsfrage (Berichtsdatum vs. Validierungsstichtag, Zeitdrift ~+150 EUR) und an methodischen Differenzen (positions- vs. aggregatbasiert), die erst nach der Grundsatzentscheidung zerlegbar sind.

**Erforderliche Anwenderentscheidung (eine von):**
1. Referenzwerte an die verbindliche Spezifikation anpassen (Nettoeinzahlungen 19.221,80; Kursperformance-Referenz entsprechend neu ableiten) — dann ist das System in beiden Punkten voraussichtlich bereits konform und die Verifikation kann mit den korrigierten Referenzen abgeschlossen werden; oder
2. an der xlsx-Konvention festhalten — dann läge ein Spezifikationswiderspruch vor, der die referenzdefinition.md selbst beträfe und neu entschieden werden müsste (außerhalb dieses Projekts).

Bis zur Entscheidung sind beide Werte als ABWEICHUNG-esklaliert, nicht als verifiziert geführt. Alle übrigen Werte (Nettodividenden exakt, alle vier Positionsbestände exakt, Gegenprobe exakt) sind unabhängig davon bestätigt.

**PRÄZISIERUNG 22:10 UTC (wichtig — ändert die Sachlage erheblich):** Vollständige xlsx-Strukturanalyse (verification-prerelease.md): Die xlsx-Nettoinvestition ist selbst kanonisch (Σ 19.283,22, ohne die eliminierten Paare) — **der Referenzwert 21.421,80 steht in der xlsx nirgends** und stammt allein aus der naiven Programmreplikation. Damit ist die Eingangsthese „xlsx widerspricht der Spezifikation" zu korrigieren: xlsx und Spezifikation sind konsistent kanonisch; der verbindlich geführte Referenzwert in requirement.md/project-plan ist das eigentliche Problem. Die reale Restdifferenz Nettoeinzahlungen beträgt nur noch **61,42** (System 19.221,80 vs. xlsx 19.283,22; Kandidaten: Gebührenanteile, RTX-Abrechnungskurs). Die Kursperformance-Differenz zerlegt sich centgenau in Anfangswert +883,67 (dominant, unaufgeklärt), Endwert −302,75 (FX-Stichtags-Zeitdrift als Teilerklärung), NetFlow −61,42. Die Anwenderfrage bleibt, aber sie ist jetzt schärfer: (1) Ist der Referenzwert 21.421,80 in den Projektartefakten zu korrigieren (er widerspricht der eigenen xlsx)? (2) Welche Bewertungskonvention für den Jahresanfangswert gilt?

## Anwenderentscheidungen 2026-12-31 (ca. 23:30 UTC, per Direktanweisung im Gespräch)

**C6 — ENTSCHIEDEN: kanonischer Wert.** Der Referenzwert für Nettoeinzahlungen in den Projektartefakten wird auf die kanonische (stornobereinigte) Semantik korrigiert; der Wert 21.421,80 entfällt als Referenz, da er weder in der validierten xlsx noch in der verbindlichen Spezifikation begründet ist. Der Verifikationsabgleich erfolgt gegen die kanonische Referenz (xlsx-Nettoinvestition 19.283,22 bzw. die daraus abgeleiteten Werte); die Restdifferenz von 61,42 und die Kursperformance-Zerlegung (Anfangswert +883,67) bleiben fachlich zu erklärende Abweichungen, keine Spezifikationskonflikte. Zur Anfangswert-Konvention ist eine vertiefte Analyse vorgesehen; die Anwenderfrage (2) zur Bewertungskonvention des Jahresanfangswerts wird durch diese Analyse beantwortet und dem Anwender mit Befund vorgelegt.

**PRÄZISIERUNG C6/Cashflowbegriff 2027-01-01 00:20 UTC:** Der Quellcodevertrag unterscheidet die beiden Größen ausdrücklich: `NetDepositsCurrentYear`/`DepotDevelopment.NetFlow` sind dokumentiert und getestet als Buy minus Sell **ohne Gebühren**; `ExternalCashflow` ist die separate Modified-Dietz-Größe **inklusive Gebühren**. Die xlsx-„Nettoinvestition" 19.283,22 ist ebenfalls gebühreninklusiv. Abzüglich der centgenau belegten Gebühren 61,42 ergibt sie 19.221,80 — exakt den Systemwert. Damit ist die 61,42-Differenz kein Implementierungsfehler und keine unerklärte Referenzabweichung, sondern ein Vergleich zweier verschiedener Kennzahlen. Für die Kursperformance ist der Systemwert erst nach Hinzurechnung der Gebühren vergleichbar (6.170,23 − 61,42 = 6.108,81); die verbleibende echte Differenz zur xlsx beträgt +580,93 und entsteht vollständig aus Anfangs-/Endwert (Orion-Datenbestand, C7-FX-Cache, legitime FX-Zeitdrift). Die noch offene Anwender-/Produktfrage lautet deshalb nicht mehr „System falsch vs. xlsx richtig", sondern: **Soll zusätzlich eine xlsx-vergleichbare externe-Cashflow-/Nettoinvestitionskennzahl inklusive Gebühren ausgewiesen oder die bestehende Definition der Nettoeinzahlungen geändert werden?**

**C4 — ENTSCHIEDEN: Schnellkorrektur jetzt.** Der Frankfurter-`/v1`-Pfaddefekt wird sofort als eigener kleiner Fix korrigiert (Konfiguration plus Regressionstest gegen die reale API-Struktur), damit die Main-Promotion kein wirkungsloses #741 ausliefert. Durchführung per Lifecycle-Prozess auf eigenem Fix-Branch.

**C4-Umsetzungsstand 2027-01-01 ca. 01:00 UTC:** Der Fix ist als PR [#763](https://github.com/martin-stromberg/FinanceManager/pull/763) (`fix/frankfurter-fx-v1-pfad`, Head `d0f02c4b`) offen gegen `staging` erfasst, aber **nicht Bestandteil des produktiv installierten rc.15**. Der PR ist aktuell mergeable=`CONFLICTING`/mergeStateStatus=`DIRTY` und zeigt keine Checks. Ursache ist strukturell nachvollziehbar: Der Fix-Branch basiert auf dem Pre-Merge-Stand `ad3a1056` (rc.14) und fügt u. a. denselben neu eingeführten Frankfurter-Code hinzu, den `staging` inzwischen über PR #756 enthält — ein Add/Add-Konflikt, der einen Rebase bzw. eine Neuaufsetzung des kleinen Fixes auf den aktuellen `staging`-Stand erfordert. Diese Beobachtung ist nur Statusdokumentation; der fachlich getrennte Fix-Branch/Worktree wird von diesem Verifikationsschritt nicht verändert.

**C5 — ENTSCHIEDEN: bekannte Einschränkung.** Der Bootstrap-Randfall (kein Reconciliationslauf für nach dem Bootstrap entstandene Benutzer, insbesondere Restore in frische Instanz) wird als bekannte Einschränkung dokumentiert; kein Folgeissue, keine Implementierung in diesem Projekt.

## C7: FX-Lazy-Fill verwendet historisch veraltete Cache-Kurse dauerhaft — Produktbefund aus der Anfangswertanalyse (neu, 2026-12-31 23:45 UTC)

Maschinell belegt (Details verification-prerelease.md, „Vollständige Zerlegung der Restdifferenzen"): Die Anfangswert-Komponente +883,67 besteht aus der Orion-Datenbestandsfrage (454,26) und einem FX-Effekt von exakt 429,41. Der FX-Effekt entsteht nicht durch eine legitime Stichtagskonvention, sondern dadurch, dass die Verifikationsdatenbank für den 31.12.2025 veraltete lazy-gefüllte Kurse verwendete (USD 1,2271 vom 31.12.2020 statt 1,175; GBP 0,84028 vom 31.12.2021 statt 0,8726). Die Frankfurter-API liefert die korrekten Stichtagskurse nachweislich (maschinell geprüft). Ursache im Produktivcode: `FxRateService.GetRateAsync` nimmt den neuesten gespeicherten Kurs **auf oder vor** dem Stichtag und fragt den Provider nicht erneut, sobald irgendein älterer Satz existiert. Da der Lazy-Fill nur wenige historische Sätze angelegt hatte (u. a. USD 2020/2026, GBP 2021/2026), bleiben alle Zwischenstichtage dauerhaft auf jahrealten Kursen. Das ist von C4 (`/v1`-Pfad) unabhängig und würde auch mit korrigierter API-BaseUrl auftreten.

Fachliche Bewertung: Für stichtagsbezogene historische EUR-Bewertungen ist das ein echter Berechnungsdefekt des #741-Nebenstrangs, nicht nur eine Konvention. Er erklärt produktiv relevante Abweichungen in Jahresanfangs-/Zwischenwerten und kann auch Monats-/Jahresrenditen verzerren. **Keine stille Korrektur in diesem Verifikationsschritt.** Empfehlung: separater Fix/Folgeissue nach dem laufenden C4-Fix — mindestens exakte Stichtagsfüllung bzw. Nachladen neuerer Kurse, plus Regressionstest mit einem älteren vorgespeicherten Satz. Die Entscheidung über Priorität/Scope liegt beim Anwender.


## Produktiver rc.15-Endstand der Klärungen (2027-01-01 02:12 UTC)

Das produktive Auto-Update auf v1.40.0-rc.15 ist inzwischen nachgewiesen (Details verification-prerelease.md/test-results.md). Dadurch ist keine der hier eskalierten fachlichen Entscheidungen automatisch erledigt; die technische Verifikation bestätigt vielmehr nur den ausgelieferten Stand:

- **C4** bleibt als ausgelieferter Defekt relevant: rc.15 ist produktiv installiert, enthält aber nicht den Frankfurter-`/v1`-Fix aus PR #763. Der PR ist weiterhin rebase-/konfliktbedürftig und muss vor einer Main-Promotion abgeschlossen werden.
- **C7** bleibt als separater FX-Lazy-Fill-Defekt offen; er ist von der erfolgreichen Installation unberührt.
- Die **Orion-Datenbestandsfrage 350/149** bleibt eine reine Anwender-/Belegfrage.
- Die **Cashflow-Produktfrage** (zusätzliche Nettoinvestitionskennzahl inklusive Gebühren oder geänderte Definition der Nettoeinzahlungen) bleibt offen, obwohl produktiv exakt bestätigt ist, dass die bestehende Systemkennzahl gebührenexklusiv 19.221,80 liefert und die xlsx-vergleichbare Größe inklusive Gebühren 19.283,22 beträgt.
- Die frühere **Xtrackers-Phantomposition** ist technisch behoben: produktiv steht der Bestand exakt auf 0,00000. Ob die damit implementierte Eliminierung der vollständig verlinkten Storno-Paare auch die endgültig gewünschte fachliche Interpretation des realen Falls ist, bleibt als Produktfrage dokumentiert; die positive Kontrolle S&P 500 bleibt unverändert bei 107,86266.
- **C5** bleibt entsprechend der Anwenderentscheidung eine bekannte Einschränkung; der produktive Hauptfall selbst ist erfolgreich verifiziert.
