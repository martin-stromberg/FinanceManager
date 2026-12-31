# Übersetzte Anforderung: Frankfurter-FX-Abrufe schlagen fehl (fehlendes `/v1`-Pfadsegment)

## Anforderungstyp

`Fehlerbericht`

- **Beobachtetes Fehlverhalten:** Sämtliche Live-Abrufe von Wechselkursen gegen die
  Frankfurter-API schlagen fehl. Der Provider `FrankfurterFxRateProvider` baut URLs der
  Form `{Fx:BaseUrl}/{yyyy-MM-dd|latest}?from=EUR&to={cc}`; mit der ausgelieferten
  Konfiguration `Fx:BaseUrl = https://api.frankfurter.dev` entstehen Aufrufe **ohne** das
  inzwischen verbindliche Pfadsegment `/v1`. Maschinell belegt (2026-12-27/28, curl):
  `GET https://api.frankfurter.dev/2026-12-21?from=EUR&to=USD` → HTTP 404;
  `GET https://api.frankfurter.dev/v1/2026-12-21?from=EUR&to=USD` → HTTP 200 mit exaktem
  EZB-Referenzkurs. Folge: `FxRateService` erhält nie Provider-Kurse, der globale
  `CurrencyExchangeRates`-Pool wird nicht befüllt, Fremdwährungspositionen fallen aus der
  EUR-Bewertung (`valueEur`/`marketValueEur`/`totalMarketValueEur` = `null`, Feature aus
  #741 wirkungslos).
- **Erwartetes Verhalten:** FX-Abrufe gegen die reale Frankfurter-API liefern wieder Kurse
  (HTTP 200, EZB-Referenzkurse), sowohl für `latest` als auch für datierte Endpunkte —
  für Neuinstallationen mit Default-Konfiguration ebenso wie für bestehende Installationen,
  deren wirksame Konfiguration den bisherigen (versionslosen) Host-Wurzel-Wert trägt oder
  die bereits als Workaround `/v1` in die `BaseUrl` aufgenommen haben.

## Fachliche Zusammenfassung

Die Frankfurter-API hat ihre Endpunkte unter das Pfadpräfix `/v1` verlegt (externe
API-Drift nach der Implementierung). Der Provider muss die URL-Konstruktion so korrigieren,
 dass das Versionsegment `/v1` verlässlich Teil des Anfragepfads ist — robust gegen
Konfigurationsvarianten (trailing slash, bereits enthaltenes `/v1`). Ergänzend ist ein
Regressionstest gegen die reale API-Struktur vorzusehen, der künftige Drift früh sichtbar
macht, ohne die Testsuite von Netzwerkverfügbarkeit abhängig zu machen.

## Fachlicher Scope

- **Verarbeitungseinheit:** Ein einzelner FX-Kursabruf (Währungspaar EUR→Fremdwährung,
  Stichtag oder „latest") durch `FrankfurterFxRateProvider`.
- **Auslösende Ereignisse:** Bedarfsgesteuerte Kursanfrage über `IFxRateService`
  (z. B. EUR-Bewertung in `fm_securities_analysis` / Wertpapieransichten mit `includeEurValue`).
- **Erwartete Wirkung:** Gelieferte/persistierte `CurrencyExchangeRate`-Sätze mit Source
  `Frankfurter`; EUR-Gegenwerte (`valueEur` u. a.) werden wieder befüllt statt `null`.
- **Umgang mit fehlenden Objekten:** Fehlende Kurse werden wie bisher lazy nachgeladen und
  persistiert (bestehender `FxRateService`-Mechanismus, unverändert); fehlgeschlagene
  Abrufe werden nicht negativ gecacht, sodass nach dem Fix automatische Wiederherstellung
  ohne Migration erfolgt.
- **Scope-Ausschlüsse:**
  1. Kein nachträgliches Re-Fetch bereits gespeicherter Kurse aus der Ausfallzeit —
     die dokumentierte „latest stored"-Semantik (kein Staleness-Refresh) bleibt unverändert;
     Lückentage werden durch den zeitlich nächsten gespeicherten Kurs bedient. *(Status: offen — Anwenderbestätigung einholen)*
  2. Keine Änderung an Retry-/Timeout-/Fallback-Logik des Providers.
  3. Kein Support für selbst gehostete Frankfurter-kompatible Instanzen mit abweichendem
     (versionslosem) Pfadschema — die Versionierung wird als Teil des API-Vertrags der
     Frankfurter-API behandelt. *(Status: offen — Anwenderbestätigung einholen)*

## Betroffene Klassen und Komponenten

- `FinanceManager.Web/Services/FrankfurterFxRateProvider.cs` (URL-Konstruktion, Normalisierung)
- `FinanceManager.Web/Services/FxOptions.cs` (ggf. XML-Doku/Defaults)
- `FinanceManager.Web/appsettings.json` (`Fx:BaseUrl` — je nach Lösungsentscheidung)
- `FinanceManager.Tests/Web/FrankfurterFxRateProviderTests.cs` (URL-Assertions, neue Robustheitstests)
- Neuer Smoke-/Live-Test gegen die reale API (opt-in, netzwerkabhängig; Ort gemäß
  Ablagekonvention `FinanceManager.Tests.Integration/<Bereich>/`)
- Dokumentation: `Docs/help/` (soweit FX-Konfiguration beschrieben), Release Notes

## Implementierungsansatz

Testgetrieben nach `/fix-with-test` (Fehlerbericht): zuerst reproduzierende rote Tests
(URL-Konstruktion muss `/v1` enthalten; Normalisierung gegen doppelte Versionsegmente),
danach der Fix, danach Verifikation inklusive Gesamtsuite und einem einmalig real
ausgeführten Live-Smoke-Test gegen `api.frankfurter.dev`.

## Offene Fragen an den Anwender

Keine — die Anforderung enthält die Lösungsrichtung (kritische Prüfung Konfiguration vs.
Code-Robustheit ist Teil des Auftrags, Entscheidung wird im Fix-Beleg dokumentiert). Die
Scope-Ausschlüsse oben bedürfen der Bestätigung im Rahmen der Planung.
