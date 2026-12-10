# Trace-Analyse CI-Lauf 47629314376

## Artefakte

- TRX-Artefakt: `test-results-e2e-pr`
- Playwright-Artefakt: `playwright-traces-pr`
- Relevante Session: `session-20261206-091014-6558eeb0d9814bd3a9f8f7848d7fb99d`

## Beobachtete Timeline

Alle Zeiten relativ aus `trace.trace` bzw. absolute Browser-Zeiten aus dem Browser-Log:

1. Login und erste Startseiten-Navigation laufen normal.
2. Der Test aktualisiert das Profil per `PUT /api/user/settings/profile` um ca. `09:10:15.584Z` und erhält `204`.
3. Der Test legt den KPI per `POST /api/home-kpis` um ca. `09:10:15.612Z` an.
4. Er navigiert erneut zu `/`; die dritte Blazor-WebSocket-Verbindung ist um `09:10:15.770Z` verbunden.
5. `NetworkIdle` wird erreicht; `.num-kpi .value` ist ca. 16 ms nach Beginn des Selector-Wartens sichtbar.
6. Nur ca. 2 ms nach der Sichtbarkeit liest der Test `localStorage.getItem('fm.kpi.{userId}.home.kpi.list')` und erhält `null`.

## DOM-/Prerender-Befund

Die im Trace gespeicherte initiale HTML-Antwort der Startseite enthält bereits:

```html
<div class="kpi-grid"><div class="kpi-grid"></div></div>
```

Das belegt, dass `HomeKpiGrid` bereits im initialen Renderbaum enthalten ist, obwohl sein asynchroner Ladevorgang erst nach dem Rendern beginnt. `OnAfterRenderAsync` läuft im Prerender nicht; im interaktiven Circuit hängt es von der Completion-Reihenfolge der asynchronen Parent- und Child-Initialisierung ab, ob `KpiCache.SetContext(...)` schon erfolgt ist.

## Bewertung

- Die Sichtbarkeit von `.num-kpi .value` ist nachweislich kein ausreichendes Synchronisationssignal für den LocalStorage-Schreibvorgang.
- Der Fehlschlag nach nur ca. 2 ms ist mit einer testseitigen Race erklärbar.
- Zusätzlich kann die produktive Einmal-Initialisierung der Kindkomponenten vor dem asynchronen `SetContext` erfolgen; dann wird der Listen-Cache gar nicht geschrieben. Die vorhandene Trace-Konstellation widerlegt diese Produkt-Race nicht, sondern zeigt den dafür notwendigen Renderbaum.
- Es gibt keine Browser-Console-Fehler außer wiederholten statischen 404-Ressourcenfehlern; kein Hinweis auf einen Circuit-Abbruch.
