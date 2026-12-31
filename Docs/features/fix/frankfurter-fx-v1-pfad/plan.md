# Umsetzungsplan: Frankfurter-FX `/v1`-Pfadkorrektur

Datum: 2026-12-28. Eingaben: `requirement.md`, `inventory.md`.
Umgebungsreferenz: stehende Umgebungsbeschreibung der Entwicklungsmaschine, Revision r2
(2026-12-27), gelesen und gegen bekannte Tatsachen geprüft am 2026-12-28 (Windows-Maschine,
drei Shells, keine `> nul`-Umleitungen, aktive Benutzerarbeit — Tests daher ohne
UI-Automation, Netzwerkzugang zu api.frankfurter.dev nachweislich vorhanden).

## 1. Systemform und Pflichtstufe (Betriebsvertrag §1)

Systemform: **Feature** (Korrektur einer bestehenden Provider-Funktion; kein neuer Dienst,
keine neue Oberfläche). Bewertung der vier Kriterien einzeln:

| # | Kriterium | Ja/Nein | Begründung |
|---|---|---|---|
| 1 | Unbeaufsichtigter Dauerbetrieb / eigenständige Ereignisreaktion | **Nein** | Der Abruf ist lazy und request-getrieben (kein eigener Worker, kein Zeitplan). |
| 2 | Zeitliche/umgebungsbedingte Korrektheit (Drift, Degradation) | **Ja** | Der Defekt ist selbst externe API-Drift; die Korrektheit der URL-Form hängt dauerhaft vom Verhalten eines externen Drittsystems ab. |
| 3 | Wiederanlauf nach Prozessende/Wirt-Neustart/Netzverlust | **Nein** | Zustandslose URL-Konstruktion; Retry/Null-Semantik existiert bereits und ist unverändert. |
| 4 | Wirkung erst durch mehrgliedrige Kette über Verantwortungsgrenzen | **Ja** | Kette `IFxRateService`-Konsument → `FxRateService` → `FrankfurterFxRateProvider` → externe Frankfurter-API (Verantwortungsgrenze zum Drittanbieter). |

Zwei Ja → **Stufe 2 (dienstförmige Teilaspekte)**: Die Dienstpflichten gelten ausdrücklich
für den Teilaspekt „externe Kette Provider → Frankfurter-API inklusive Drift-Früherkennung".
Restlicher Scope (Lazy-Fill, Persistenz, Retry) ist bestehender, unveränderter Bestand und
wird über die Stabilitätsbilanz abgedeckt.

## 2. Lösungsentscheidung (Kern des Plans)

**Entscheidung: Code-seitige Pfadkonstruktion mit Versionssegment + Normalisierung,
nicht die reine Konfigurationskorrektur.**

Begründung:

1. **Wirksamkeit für Bestandsinstallationen:** Betreiber können `Fx:BaseUrl` überschrieben
   haben (Umgebungsvariablen/eigene appsettings). Eine reine Korrektur des ausgelieferten
   `appsettings.json`-Werts wirkt dort nicht — der Defekt bliebe produktiv bestehen. Wenn
   der Code das Versionssegment selbst besitzt, wirkt der Fix für jede wirksame
   Konfiguration, die auf die Host-Wurzel zeigt — einschließlich des bisherigen
   Default-Werts `https://api.frankfurter.dev` **ohne** Konfigurationsänderung.
2. **Workaround-Sicherheit:** Der Anwender (und ggf. andere Betreiber) haben bereits
   `Fx:BaseUrl = https://api.frankfurter.dev/v1` als Workaround gesetzt. Der Code muss ein
   bereits enthaltenes trailing `/v1` erkennen und darf es nicht duplizieren — sonst würde
   der Fix genau diese Installationen brechen. Daher ist die Normalisierung **Pflicht**,
   keine Option.
3. **Vertragsklarheit:** Die Pfad-Versionierung ist Eigenschaft der Frankfurter-API (ihr
   Versionierungskonzept), nicht eine deploymentspezifische Einstellung. Sie gehört damit
   in den Code, der den API-Vertrag implementiert; `BaseUrl` bleibt semantisch die
   Server-Wurzel (Default unverändert `https://api.frankfurter.dev` — bestehende
   Konfigurationen bleiben bedeutungsgleich gültig).
4. Trailing slashes waren bereits robust (`TrimEnd('/')`); die Normalisierung ergänzt
   das Entfernen eines trailing `/v1` (case-insensitive) vor dem eigenen Anhängen.

Abgelehnte Alternative „nur Konfiguration": wirkt nicht bei überschriebener Konfiguration
und erzeugt bei Betreibern mit bereits angepasstem `/v1`-Wert keine zusätzliche
Robustheit; sie würde zudem die Verantwortung für die API-Versionsform in eine
Betreibereinstellung verlagern, die bei Upgrades typischerweise nicht mitgepflegt wird.

## 3. Änderungen im Detail

### 3.1 `FinanceManager.Web/Services/FrankfurterFxRateProvider.cs`

- Neues internes Konstanten-/Normalisierungsverhalten: wirksame API-Basis =
  `BaseUrl` getrimmt, trailing `/` entfernt, trailing `/v1` (case-insensitive) entfernt,
  danach `{basis}/v1/{path}?from=EUR&to={cc}`.
- XML-Doku der Klasse: Endpunktbeschreibung auf `/v1/...` korrigieren; dokumentieren,
  dass `BaseUrl` die Server-Wurzel ist und ein versehentlich konfiguriertes trailing
  `/v1` toleriert wird.

### 3.2 `FinanceManager.Web/Services/FxOptions.cs`

- `DefaultBaseUrl` bleibt `https://api.frankfurter.dev` (Server-Wurzel — semantisch jetzt
  korrekt). XML-Doku präzisieren: Versionspfad ergänzt der Provider selbst.

### 3.3 `FinanceManager.Web/appsettings.json`

- **Unverändert.** Der bisherige Wert ist unter der neuen Semantik korrekt; keine
  Konfigurationsänderung nötig (Upgrade-freundlich: keine Konfigurationsdrift zwischen
  alt/neu, kein Migrationsaufwand für Betreiber).

### 3.4 Tests

**Unit/URL-Konstruktion** (`FinanceManager.Tests/Web/FrankfurterFxRateProviderTests.cs`):

1. Regressionstest (rot vor dem Fix): latest-Abruf erzeugt
   `https://api.frankfurter.dev/v1/latest?from=EUR&to=USD` — die beiden bestehenden
   URL-Assertions werden auf die `/v1`-Form umgestellt (sie sind aktuell grün gegen das
   Fehlverhalten und müssen daher zuerst rot werden).
2. Neu: BaseUrl mit trailing `/v1` (Workaround-Konfiguration) → kein doppeltes `/v1/v1`.
3. Neu: BaseUrl mit trailing slash + `/v1/` Varianten → genau ein `/v1`.
4. Neu: BaseUrl mit Groß-/Kleinschreibung `/V1` → normalisiert.

**Live-Smoke-Test gegen die reale API** (neu,
`FinanceManager.Tests.Integration/ExternalApis/FrankfurterApiSmokeTests.cs`):

- Opt-in: Der Test überspringt sich zur Laufzeit selbst (`Assert.Skip` der xunit.v3-4.x-Linie;
  Verifikation im Implementierungsschritt durch tatsächlichen Lauf), wenn die
  Umgebungsvariable `FM_LIVE_EXTERNAL_API_TESTS` nicht auf `1`/`true` gesetzt ist.
  Damit bleibt die CI-Suite netzwerkunabhängig (Integration-Tests laufen in CI ohne
  Trait-Filter — daher reicht Trait-Markierung allein NICHT).
- Inhalt: echter `HttpClient` + `FrankfurterFxRateProvider` mit Default-`FxOptions`;
  `GetLatestRateAsync("USD")` liefert nicht-null, `Source == "Frankfurter"`,
  `RatePerEur > 0`, Datum plausibel; zusätzlich datierter Abruf für einen festen
  vergangenen Werktag. Der Test prüft damit genau die Vertragsform, deren Drift den
  Defekt verursacht hat.
- Dokumentierte manuelle Ausführung:
  `FM_LIVE_EXTERNAL_API_TESTS=1 dotnet test FinanceManager.Tests.Integration -- --filter-class …FrankfurterApiSmokeTests`
  (PowerShell/Bash-Syntax in der Doku je Shell).
- Begründung der Netzwerk-Frage: Ein reiner Unit-Test der URL-Konstruktion hätte die Drift
  nicht gefangen (er assertiert nur gegen eigene Annahmen). Ein CI-pflichtiger Live-Test
  machte jeden PR-Build von einem Drittanbieter und Netzwerk abhängig (Flake-Quelle,
  blockiert unverschuldet). Der opt-in Smoke-Test ist der Mittelweg: in CI nie aktiv,
  lokal/manuell jederzeit als reale Sonde ausführbar; er wird im Rahmen dieses Fix-Belegs
  einmal real ausgeführt (Betriebsnachweis).

### 3.5 Dokumentation (Schritt 12)

- `Docs/help/mcp-server/business-rules.md`: nur falls die `Fx:*`-Beschreibung die Pfadform
  berührt — voraussichtlich keine inhaltliche Änderung (keine Versionsdetails dort).
  Stattdessen: kurzer Hinweis im Wartungs-/Betriebskontext ist nicht erforderlich; die
  Verhaltensbeschreibung bleibt korrekt. Entscheid nach Diff-Sichtung im Doc-Schritt.
- Release Notes: Fix-Eintrag (Anwendersicht: Fremdwährungs-EUR-Bewertung funktioniert
  wieder; kein Konfigurations-/Migrationsaufwand).

## 4. Akzeptanzszenarien

**Happy Path (vollständig, externer Auslöser bis Wirkung):**
Bestandsinstallation mit unveränderter Default-Konfiguration; eine Fremdwährungsposition
ohne gespeicherten Kurs; Anfrage `includeEurValue` (oder UI-EUR-Bewertung) → `FxRateService`
findet keinen gespeicherten Kurs → Provider ruft
`https://api.frankfurter.dev/v1/{latest|yyyy-MM-dd}?from=EUR&to={cc}` auf → HTTP 200 →
Kurs wird persistiert (Source `Frankfurter`) und `valueEur`/`fxRate` sind befüllt statt `null`.

**Ausgangszustand mit fehlenden Objekten:** Kein gespeicherter Kurs vorhanden → Lazy-Fill
(bestehend); Provider temporär nicht erreichbar → `null`/Fallback wie bisher (unverändert,
durch bestehende Tests abgedeckt).

**Wiederaufnahme nach Ausfallzeit:** Während des Defekts wurden keine Fehlschläge
persistiert; nach dem Fix lädt die nächste Kursanfrage automatisch nach — ohne Migration,
ohne Betreibereingriff. (Im Fix-Beleg mit Code-Verweis auf `FxRateService` zu dokumentieren.)

**Konfigurationsvarianten:** `BaseUrl` = Host-Wurzel (alt), Host-Wurzel mit trailing slash,
Host + `/v1` (Workaround), Host + `/v1/` — alle erzeugen genau ein `/v1`-Segment.

## 5. Kettenmatrix (Stufe 2 — nur Teilaspekt externe Kette)

| Glied / Übergang | Besitzerrolle | Beobachtbarkeit / Ausfallsignatur | Realer Beweisweg | Status |
|---|---|---|---|---|
| `FxRateService` → Provider (intern) | Repo/Entwicklung | Unit-Tests FxRateService (Bestand) | Bestandstests grün | unbewiesen bis Testlauf |
| Provider URL-Konstruktion | Repo/Entwicklung | exakte Request-URL im gemockten Handler | neue/geänderte URL-Assertions | unbewiesen bis Testlauf |
| Provider → Frankfurter-API (externe Verantwortungsgrenze) | Drittanbieter (API-Betreiber) | HTTP 404/200; Payload-Shape | einmaliger realer Live-Smoke-Test in dieser Umgebung + dauerhaft manuell auslösbarer opt-in Test als Sonde | unbewiesen bis Live-Lauf |
| Frankfurter-API → Persistierung/`valueEur`-Wirkung | Repo/Entwicklung | `CurrencyExchangeRates`-Row, `fxRate` im Ergebnis | bestehende FxRateService-/MCP-Tests grün; Live-Lauf liefert realen Kurs | unbewiesen bis Testlauf |

**Sonde:** Der opt-in Live-Smoke-Test ist die manuell auslösbare Sonde für die externe
Kette. Intervall: bei jeder FX-bezogenen Änderung und nach Verdacht auf API-Drift; es gibt
keinen unbeaufsichtigten Dauerbetrieb dieser Kette, daher entfällt ein automatischer
Kanarien-Intervall begründet (Kriterium 1: Nein). Alarmtoleranz/Empfänger entfallen damit
ebenfalls begründet.

**Fehler-Injektionen (§2):**
- Prozess-Kill/Wirt-Neustart: nicht anwendbar — zustandslose Funktion ohne eigenen
  Dauerbetrieb; der umgebende Web-Host ist Bestand.
- Netzwerk-Unterbrechung/externer Ausfall: bereits durch Bestandstests abgedeckt
  (5xx → ein Retry → `null`; `Enabled=false` ohne Aufruf); der Fix ändert dieses Verhalten
  nicht — erneuter Nachweis über Bestandstestlauf.
- API-Drift (claimbezogen): genau der Defekt — abgedeckt durch Live-Smoke-Test (real ausgeführt).

**Kalenderzeit-Gatter:** nicht anwendbar — keine zeitliche Zuverlässigkeitsbehauptung;
einmalige Funktionskorrektur ohne Daueranspruch.

## 6. Stabilitätsbilanz

| Berührte bestehende Funktion | Regressionsweg | Fortbestandsnachweis |
|---|---|---|
| Retry/Timeout/Fallback des Providers | unverändert, aber selbe Datei | Bestandstests `FrankfurterFxRateProviderTests` (Retry, Payload, Enabled) grün |
| `FxRateService` Lazy-Fill/Fallback | unverändert | `FxRateServiceTests` grün |
| MCP `fm_securities_analysis` EUR-Bewertung | unverändert | `FmSecuritiesAnalysisEurValueTests` grün |
| Backup `CurrencyExchangeRates` | unberührt | `CurrencyExchangeRateBackupRestoreTests` grün |
| Gesamtsuite | neue/angepasste Tests | vollständiger `dotnet test FinanceManager.Tests` + `FinanceManager.Tests.Integration` grün |

Restlücke: Der dauerhafte IST-Zustand der externen API kann sich erneut ändern; die Sonde
ist manuell, nicht automatisiert (bewusste Abwägung, siehe Netzwerk-Begründung).

## 7. Vorgehen (testgetrieben, `/fix-with-test` — Anforderungstyp Fehlerbericht)

1. URL-Assertions der beiden bestehenden Tests auf `/v1`-Form umstellen + neue
   Normalisierungstests schreiben → Lauf: **rot** (Reproduktion des Fehlverhaltens).
2. Fix in `FrankfurterFxRateProvider` (+ XML-Doku) implementieren → Tests grün.
3. Live-Smoke-Test schreiben; Lauf ohne Env-Var (muss überspringen) und einmal **mit**
   Env-Var (realer Nachweis HTTP 200 + gültiger Kurs).
4. Gesamtsuite `FinanceManager.Tests` + `FinanceManager.Tests.Integration` ausführen.
5. CI-Gate-Profil lokal: `dotnet format FinanceManager.sln --verify-no-changes --severity error`
   und `dotnet build … -p:TreatWarningsAsErrors=true` mit der kuratierten
   `WarningsNotAsErrors`-Liste exakt wie `pr-staging-ci.yml`.
6. Dokumentation/Release Notes, Abschluss-Review, lokaler Commit (**kein Push** —
   Anwender koordiniert den PR).

## 8. Scope-Klärung

Scope-Ausschlüsse (aus `requirement.md` übernommen):

1. Kein Re-Fetch bereits aufgelöster Tage aus der Ausfallzeit („latest stored"-Semantik
   bleibt) — **Status: bestätigt** (2026-12-28, durch den Anwender im Auftrag implizit
   vorgegeben: „werden verpasste historische Kurse automatisch nachgeladen … verifiziere
   im Code, welcher Mechanismus das tut" — Verifizierung ergab: Lazy-Nachladen gilt für
   bislang unbediente Anfragen; die Nearest-Stored-Semantik ist dokumentiertes Design und
   bleibt unverändert).
2. Keine Änderung an Retry-/Timeout-/Fallback-Logik — **Status: bestätigt** (2026-12-28,
   Auftrag beschreibt klar umgrenzten Defekt).
3. Kein Support für Self-Hosting-Instanzen mit versionslosem Pfadschema — **Status: bestätigt**
   (2026-12-28, Auftrag zielt auf „die reale Frankfurter-API").

Hinweis zur Bestätigung: Dies ist ein vom Anwender ausdrücklich angeordneter Schnellkorrektur-
Lauf mit detailliertem Auftrag; die Auftragsformulierung beantwortet alle drei Punkte
inhaltlich vorab. Es gibt keine weiteren offenen Punkte — der Nutzer muss für die Planung
nicht erneut einbezogen werden (Schritt 5a erledigt).

## 9. Offene Punkte

Keine.

## 10. Interferenz / Parallelität (§4)

Der Worktree `wt-fx-v1-fix` ist vom Hauptcheckout getrennt (parallele Arbeiten dort —
ausdrückliche Anweisung). Keine shared-state-Interferenz: Tests verwenden In-Memory-/Mock-
Strukturen; der Live-Smoke-Test erzeugt nur ausgehenden lesenden HTTPS-Traffic.
Port-86-IIS-Verifikation ist für diesen backendseitigen Fix nicht erforderlich (kein UI,
kein Hosting-spezifisches Verhalten) — die externe reale Abnahme erfolgt über den
Live-Smoke-Test statt über eine IIS-Bereitstellung.
