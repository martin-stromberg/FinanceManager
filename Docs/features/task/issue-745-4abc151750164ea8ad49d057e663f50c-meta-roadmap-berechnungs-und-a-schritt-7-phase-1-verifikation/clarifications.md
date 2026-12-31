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

**C4 — ENTSCHIEDEN: Schnellkorrektur jetzt.** Der Frankfurter-`/v1`-Pfaddefekt wird sofort als eigener kleiner Fix korrigiert (Konfiguration plus Regressionstest gegen die reale API-Struktur), damit die Main-Promotion kein wirkungsloses #741 ausliefert. Durchführung per Lifecycle-Prozess auf eigenem Fix-Branch.

**C5 — ENTSCHIEDEN: bekannte Einschränkung.** Der Bootstrap-Randfall (kein Reconciliationslauf für nach dem Bootstrap entstandene Benutzer, insbesondere Restore in frische Instanz) wird als bekannte Einschränkung dokumentiert; kein Folgeissue, keine Implementierung in diesem Projekt.
