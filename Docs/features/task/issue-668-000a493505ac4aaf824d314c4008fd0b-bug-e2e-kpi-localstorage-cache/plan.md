# Umsetzungsplan

## Scope-Klärung

### Verarbeitungseinheit

- Startseite `/` mit `Home.razor`, `HomeKpiGrid` und `NumericKpi`.
- Optionaler, benutzerbezogener KPI-LocalStorage-Cache.

### Auslöser und Wirkung

- Auslöser: interaktives Laden der Startseite mit aktivierter Profileinstellung `CacheKpisInLocalStorage`.
- Wirkung: user-scoped Persistierung der KPI-Liste und numerischer KPI-Werte im Browser-LocalStorage.

### Umgang mit noch nicht vorhandenen Objekten

- Ohne KPIs wird eine leere Liste nicht gesondert als Fehler behandelt; der Regressionstest verwendet ein numerisches KPI, damit beide Schlüsselarten nachweisbar sind.
- Fehlende oder ungültige Auth-Informationen führen nicht zu unscoped Cache-Schlüsseln; caching wird ohne zuverlässige UserId nicht aktiviert.

### Scope-Ausschlüsse

Keine unbestätigten Scope-Ausschlüsse. Die CI-Gate-Architektur bleibt unverändert, weil das Issue ausdrücklich eine Abdeckung über #555/#667 zulässt und diese dort bereits thematisiert ist.

## Technische Umsetzung

1. **Produktive Initialisierungsreihenfolge absichern**
   - `Home.razor` rendert `HomeKpiGrid` erst, nachdem `InitializeKpiCacheContextAsync` abgeschlossen ist.
   - Dadurch kann kein Kind-First-Render-Guard vor `SetContext` wirksam werden.
   - Die UserId wird zusätzlich aus dem JWT des persistenten `IAuthTokenProvider` aufgelöst; `IHttpContextAccessor` bleibt nur Fallback/Zusatzquelle.
   - Ohne ermittelbare UserId wird der Cache nicht aktiviert, damit keine unscoped `fm.kpi.home.*`-Schlüssel entstehen.

2. **Diagnose verbessern**
   - `KpiLocalStorageCache` protokolliert LocalStorage-/JS-Interop-Fehler nicht mehr vollständig still, sondern diagnostizierbar per `ILogger` (ohne Exceptions an die UI durchzureichen).

3. **E2E-Synchronisation härten**
   - `EnableCache_HomeKpiDataIsPersistedInLocalStorage` wartet per `WaitForFunctionAsync` auf die tatsächlichen LocalStorage-Schlüssel für Liste und numerischen Wert.
   - `DisableCache_RemovesKpiDataFromLocalStorage` wartet zunächst ebenfalls auf das Erscheinen von `fm.kpi.*`, bevor die Deaktivierung geprüft wird.
   - Keine festen Sleeps.

4. **Regressionstests**
   - Gezielte E2E-Ausführung beider KPI-LocalStorage-Tests.
   - Wiederholte Ausführung des Enable-Tests (mindestens 5 Läufe nach dem Fix).
   - Relevante Unit-/Komponententests und Build ausführen.

5. **CI-Sichtbarkeit dokumentieren**
   - Keine Workflow-Änderung; die best-effort-Lane und ihre Sichtbarkeit sind explizit Gegenstand von #555/#667.
   - Diese Entscheidung in Test-/Abschlussdokumentation festhalten.

## Akzeptanzszenarien und Nachweis

- Happy Path Szenario 1 wird durch den realen Playwright-E2E-Test `EnableCache_HomeKpiDataIsPersistedInLocalStorage` nachgewiesen.
- Deaktivierung wird durch `DisableCache_RemovesKpiDataFromLocalStorage` nachgewiesen.
- Timing-Robustheit wird durch wiederholte Enable-Läufe und Code-Review der Render-Gating-Bedingung nachgewiesen.

## Offene Punkte

Keine.
