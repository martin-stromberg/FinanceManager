# Bestandsaufnahme: Frankfurter-FX `/v1`-Pfaddefekt

Datum: 2026-12-28. Alle Fundstellen selbst im Worktree `wt-fx-v1-fix` (Branch
`fix/frankfurter-fx-v1-pfad`, Basis `origin/staging` @ `ad3a1056`) geprüft.

## 1. Fehlerort und Ursache

- `FinanceManager.Web/Services/FrankfurterFxRateProvider.cs` (private Methode `FetchAsync`,
  ca. Z. 55–62): baut die Anfrage-URL als
  `var url = $"{baseUrl}/{path}?from=EUR&to={...}"` mit `baseUrl = _options.BaseUrl.TrimEnd('/')`.
  Der Pfad ist `latest` oder `yyyy-MM-dd`. **Kein Versionsegment** wird je ergänzt.
- `FinanceManager.Web/Services/FxOptions.cs`: `DefaultBaseUrl = "https://api.frankfurter.dev"`
  (Host-Wurzel, ohne `/v1`).
- `FinanceManager.Web/appsettings.json` (Z. 37–41): `"Fx": { "BaseUrl": "https://api.frankfurter.dev", "TimeoutSeconds": 15, "Enabled": true }`.
  `appsettings.Development.json` / `appsettings.Production.json` enthalten **keine** `Fx`-Sektion
  (geprüft: kein Treffer) — Produktivinstallationen ohne eigene Überschreibung verwenden also
  den versionslosen Wert.
- **Ursache (nicht Symptom):** Die Frankfurter-API bedient ihre Endpunkte nur noch unter dem
  Pfadpräfix `/v1` (externe Drift nach der Implementierung). Der Code behandelte die
  Host-Wurzel als API-Basis und besitzt keinerlei Versionsbewusstsein — weder im Code noch
  in der Konfiguration.

### Live-Gegenprobe (selbst ausgeführt, 2026-12-28)

| Aufruf | Ergebnis |
|---|---|
| `GET https://api.frankfurter.dev/2026-12-21?from=EUR&to=USD` | HTTP **404** |
| `GET https://api.frankfurter.dev/v1/2026-12-21?from=EUR&to=USD` | HTTP **200**, `{"amount":1.0,"base":"EUR","date":"2026-12-21","rates":{"USD":1.0707}}` |
| `GET https://api.frankfurter.dev/v1/latest?from=EUR&to=USD` | HTTP **200** |

## 2. Wirkungspfad des Defekts (Kette)

`fm_securities_analysis` (`FinanceManager.Web/Mcp/Tools/FmSecuritiesAnalysisTool.cs`, nutzt
`IFxRateService` bei `includeEurValue`) bzw. UI-EUR-Bewertung
→ `FinanceManager.Infrastructure/Securities/FxRateService.cs` (Lazy-Fill aus globalem
`CurrencyExchangeRates`-Pool, kein `OwnerUserId` — dokumentierte Ausnahme)
→ `IFxRateProvider` = `FrankfurterFxRateProvider` (einzige registrierte Implementierung,
`FinanceManager.Web/Extensions/HttpClientExtensions.cs`, `AddHttpClient("Frankfurter")`)
→ externe Frankfurter-API.

`FxRateService`-Semantik (Z. 15–30 der XML-Doku, verifiziert im Code):

1. EUR → synthetischer Kurs 1 (`Fixed`), kein Provider-Aufruf.
2. Neuester gespeicherter Kurs ≤ Stichtag gewinnt — **ohne** Provider-Aufruf, keine
   Staleness-Auffrischung (dokumentiertes Design).
3. Sonst Provider einmalig befragen und Antwort persistieren (Semaphore je Währung,
   Unique-Index-Race abgefangen).
4. Provider kann nicht liefern → frühester gespeicherter Kurs als Fallback, sonst `null`.
   **Fehlschläge werden nicht persistiert/negativ gecacht** → nach einem Fix stellt sich
   der Bestand bei der nächsten Anfrage automatisch wieder her (kein Migrationsbedarf).
   Einzige Einschränkung: Für Tage, für die bereits ein älterer Kurs ≤ Stichtag existiert,
   bleibt es bei der Nearest-Stored-Auflösung (Design, kein Defekt).

## 3. Testbestand

- `FinanceManager.Tests/Web/FrankfurterFxRateProviderTests.cs` (5 Tests, alle gemockt über
  `DelegateHandler`): JSON-Vertrag, dated vs. latest, genau ein Retry bei 5xx, `null` bei
  Fehlschlag, `Enabled=false`-Kill-Switch. **Zwei Tests assertieren exakt die defekte URL-Form**
  (`https://api.frankfurter.dev/latest?…` Z. 67, `…/2024-01-14?…` Z. 89) — sie müssen mit dem
  Fix auf die `/v1`-Form umgestellt werden. Der Mock-basierte Ansatz konnte die externe Drift
  prinzipiell nicht fangen (Prozesslehre aus dem Auftrag).
- `FinanceManager.Tests/Infrastructure/FxRateServiceTests.cs`, `Mcp/FmSecuritiesAnalysisEurValueTests.cs`,
  `Infrastructure/CurrencyExchangeRateBackupRestoreTests.cs`: Provider jeweils gemockt,
  keine URL-Abhängigkeit — unberührt.
- **Kein Test im gesamten Repo ruft eine externe API real auf** (grep nach Smoke/Live/Network/
  GetEnvironmentVariable/Assert.Skip in den Testprojekten: keine Treffer für ein solches Muster;
  „smoke"-Treffer sind unverwandte Methodennamen). Es existiert also **kein** etabliertes
  Muster für netzwerkabhängige Tests — dieses Feature etabliert eines.

## 4. CI-Ausführungsmodell (`.github/workflows/pr-staging-ci.yml`)

- Statik-Gates: `dotnet format FinanceManager.sln --verify-no-changes --no-restore --severity error`;
  `dotnet build … -p:TreatWarningsAsErrors=true` mit kuratierter `WarningsNotAsErrors`-Liste
  (xUnit2000/2009/2012/2013/2029/2031, xUnit1031, NU1510, BL0005, BL0012/14/16).
- `dotnet test FinanceManager.Tests` mit MTP-Filter `--filter-not-trait "Category=OsInterface"`
  (aktuell kein Test so getaggt — Kommentar im Workflow).
- `dotnet test FinanceManager.Tests.Integration` läuft **ohne** Trait-Filter vollständig in CI.
  → Ein netzwerkabhängiger Live-Test darf NICHT unbeabsichtigt in CI laufen; er muss sich
  selbst überspringen (opt-in). xunit.v3 4.0.4 ist in beiden Testprojekten referenziert;
  dynamisches Überspringen zur Laufzeit (`Assert.Skip`) ist der dafür vorgesehene Mechanismus
  (Verifikation durch kompilieren + Lauf im Implementierungsschritt).
- E2E-Projekt läuft `continue-on-error` und ist unberührt (keine UI-Änderung).

## 5. Konfigurations-Upgrade-Frage (Bestandsinstallationen)

- Produktive Installationen erhalten `appsettings.json` mit dem Release; eine eigenständig
  persistierte `Fx`-Konfiguration ist in der Anwendung **nicht** vorgesehen (kein Settings-UI,
  `FxOptions` wird ausschließlich aus `IConfiguration` gelesen — geprüft, keine weiteren
  Schreibstellen). Überschreibungen sind nur über `appsettings*.json`/Umgebungsvariablen
  des Betreibers möglich.
- Der Anwender hat lokal bereits als Workaround `Fx:BaseUrl = …/v1` gesetzt — eine
  reine Konfigurationskorrektur würde Installationen mit solchen Workaround-Werten bei
  code-seitigem Anhängen von `/v1` brechen (Doppel-`/v1`), wenn der Code nicht normalisiert.
  Umgekehrt bleibt eine reine Konfigurationskorrektur für Betreiber wirkungslos, die den
  alten versionslosen Wert selbst überschrieben/persistiert haben.

## 6. Dokumentationsfundstellen (für Schritt 12)

- `Docs/help/mcp-server/business-rules.md` (Z. 301, 310): beschreibt Cache/Lazy-Fill/Fallback
  und `Fx:*`-Konfiguration — keine Pfad-/Versionsdetails, voraussichtlich keine Änderung nötig.
- `Docs/help/mcp-server/api.md` (Z. 93), `beschreibung.md` (Z. 15): erwähnen Frankfurter nur
  als Quellenname — keine Änderung nötig.
- `Docs/help/wertpapiermanagement/datenmodell.md` (Z. 74): Quellenname — keine Änderung nötig.
- XML-Doku in `FrankfurterFxRateProvider.cs` und `FxOptions.cs` beschreibt die Endpunkte
  ohne `/v1` — muss mit dem Fix korrigiert werden.

## 7. Querschnittsliste (repoweite Musterprüfung, Änderung betrifft URL-/Pfadaufbau)

Grep repoweit nach `frankfurter`/`api.frankfurter.dev` in `.cs`/`.json`: Verwendungen nur in
`FrankfurterFxRateProvider.cs`, `FxOptions.cs`, `appsettings.json`, den genannten Tests und
Doku-Prosa. **Keine weiteren Konsumenten des URL-Schemas** — der Suchraum ist vollständig
abgedeckt. AlphaVantage (`www.alphavantage.co`) ist ein separater, unberührter Provider.
