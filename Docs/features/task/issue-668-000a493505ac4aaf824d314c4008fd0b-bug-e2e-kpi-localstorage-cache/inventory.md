# Bestandsaufnahme

## Ausgangsbefund

- Der CI-Lauf `47629314376` meldete 272/273 erfolgreiche E2E-Tests; einzig `EnableCache_HomeKpiDataIsPersistedInLocalStorage` schlug fehl.
- TRX: Start `2026-12-06T09:10:14Z`, Ende `09:10:16Z`, Fehler: `home KPI list should be cached in localStorage`, Wert `null`.
- Die passende Playwright-Session ist `session-20261206-091014-6558eeb0d9814bd3a9f8f7848d7fb99d`.

## Relevante Implementierung

- `Home.razor` lädt in `OnInitializedAsync` das Benutzerprofil asynchron und ruft erst danach `KpiCache.SetContext(...)`.
- `HomeKpiGrid.razor` beginnt in `OnAfterRenderAsync` mit Cache-Lesen und anschließendem KPI-Laden; der Einmal-Guard `_kpisLoaded` wird bereits vor der Kontextprüfung gesetzt.
- `NumericKpi.razor` lädt ebenfalls in First-Render-`OnAfterRenderAsync`; sein sichtbarer Wert wird vor dem anschließenden Cache-Schreibzugriff gerendert.
- `IKpiLocalStorageCache` ist scoped. Die UserId stammt aktuell aus `IHttpContextAccessor`; für InteractiveServer ist das keine robuste Identitätsquelle, weil der laufende Circuit keinen normalen Request-Kontext besitzt. Das Projekt besitzt bereits einen persistenten `JwtCookieAuthTokenProvider` für genau diesen Prerender/Circuit-Übergang.
- Der E2E-Test wartet auf `.num-kpi .value` und liest danach einmalig synchron den LocalStorage.

## Trace-Analyse

Siehe `inventory/trace-analysis.md`.

## Einordnung der Hypothesen

- Produkt-Race: bestätigt als strukturell mögliche und trace-konsistente Ursache. Die prerendered HTML-Ressource zeigt bereits ein leeres `HomeKpiGrid`; Blazor kann Kinder vor Abschluss asynchroner Parent-Initialisierung rendern. Die Einmal-Guards verhindern spätere Wiederholung.
- Test-Race: ebenfalls bestätigt. Der sichtbare numerische Wert ist kein happens-after-Signal für JS-Interop-`localStorage.setItem`; der Test las den Listen-Schlüssel bereits zwei Millisekunden nach Sichtbarkeit des Werts.
- UserId: im Trace ist nicht belegt, ob ein unscoped Schlüssel geschrieben wurde. Die bisherige Quelle ist jedoch für InteractiveServer nicht robust genug und wird im Fix durch den JWT des persistenten Auth-Token-Providers abgesichert.

## CI-Kontext

- `.github/workflows/pr-staging-ci.yml` und `staging-ci.yml` führen E2E-Tests mit `continue-on-error: true` aus.
- Issue #667 behandelt übergreifende E2E-Stabilität/Laufzeit und die best-effort-Lane; #555 behandelt allgemeine Flaky-Härtung/Markierung. Dieses Issue ändert die Lane-Architektur nicht.

## Betroffene Dateien

- `FinanceManager.Web/Components/Pages/Home.razor`
- `FinanceManager.Web/Components/Shared/HomeKpiGrid.razor`
- `FinanceManager.Web/Components/Shared/NumericKpi.razor`
- `FinanceManager.Web/Services/KpiLocalStorageCache.cs`
- `FinanceManager.Tests.E2E/Tests/Home/KpiLocalStorageE2ETests.cs`
