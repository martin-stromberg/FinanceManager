# Plan-Prüfung — Schritt 9: MCP-Aktivierung `fm_portfolio_analysis_report`

Datum: 2027-01-01. Prüfung gegen `requirement.md`, `inventory.md`, `plan.md`.

**Prozessvermerk:** Eigenprüfung statt frischer Unteragent (Umgebung kann keine Unteragenten
starten — dokumentierte Abweichung in todo.md). Die Prüfung wurde als kritischer Gegendurchgang
mit gezielter Verifikation der plankritischen Fakten im Code ausgeführt.

## unbewiesen

- Keine.

## kaputt

- Keine.

## unbekannt

- Keine.

## Ergebnis: **Plan vollständig**

## Prüfung der plankritischen Fakten (selbst verifiziert)

| Planbehauptung | Verifikation | Ergebnis |
|---|---|---|
| `tools/list` ist zugangsunabhängig der volle Katalog (S5) | `McpEndpointExtensions.cs` case `"tools/list"`: `registry.Tools.Select(...)` ohne Zugriffsfilterung | bestätigt |
| Toolfehler erreichen den Client klassifiziert | `McpEndpointExtensions.cs` tools/call: `ToolError` → `isError: true`-Ergebnis mit Meldung; `DefinedError` → JSON-RPC-Fehler mit `data.code` (ScopeDenied) | bestätigt — Tests müssen beide Umschlagformen korrekt assertieren |
| Level `Analyse` (0) umfasst `(Reports, Lesen)` ungefiltert | `McpScopeMatrix.cs`/`McpLevelProfiles.GetDefaultScopes`: Analyse = Read auf allen Datentypen ohne Filter | bestätigt — Happy Path mit Standardzugang Level 0 möglich |
| Individuell-Zugänge mit expliziten Scope-Tupeln sind erzeugbar | Muster `McpPostingReconciliationTests.CreateScopedAccessTokenAsync` (Level 4, `McpAccessScopeDto`) | bestätigt |
| Security-/Kurs-Seeding über `AppDbContext` | Muster `McpSecuritiesAnalysisTests`: `new Security(userId, name, isin, null, subType, currency, null)`, `new SecurityPrice(id, date, close)` | bestätigt |
| REST-Vergleichspfad identisch | `PortfolioAnalysisReportController.GetAnalysisReportAsync` → `GetPortfolioReportAsync` desselben Cache-Service | bestätigt |

## Vollständigkeitsprüfung gegen die Anforderung

- Alle fünf Pflichtpunkte des Auftrags (Registrierung, parameterloser Vollbericht +
  sections/forceRefresh, Berechtigungsmodell `(Reports, Lesen)` mit fail-closed, invertierte
  Publication-Tests inkl. Numerikvergleich, drei Dokumentationsdateien) sind je als
  Umsetzungsschritt und als Akzeptanzszenario/Testnachweis verankert.
- Happy Path S1 ist vollständig vom externen Auslöser (`tools/list`/`tools/call` über die echte
  `/mcp`-Strecke) bis zur sichtbaren Wirkung (strukturierter Bericht) beschrieben.
- Negative Fälle: S5/S6/S7 decken Berechtigungs- und Argumentfehler über die echte Strecke ab;
  die Detailmatrix bleibt bei den 19 direkten Handlertests (S8 sichert deren Fortbestand).
- MCP-Protokollabnahme-Pflicht (echte `tools/call` gegen Seed-Daten) ist erfüllt — die
  Integrationstests sind selbst die reale Protokollabnahme; Domain-Randwerte (Empty-Depot,
  fehlende FX-Kurse, explizites ValuationDate) sind bereits Schritt-8-abgedeckt und bleiben
  durch die unverändert weiterlaufenden direkten Tests belegt.
- Kalenderinvarianz: Plan verlangt feste vergangene Stichtage ohne
  `new DateTime(DateTime.UtcNow.Year, …)` — umgesetzt im Testschritt.
- Keine Konventionsänderung projektweit → keine Querschnittsliste erforderlich.
- Kein UI-Anteil → keine E2E/Browser- und Dialog-Geometrie-Tests; Begründung im Plan enthalten.
- Betroffene bestehende Tests sind benannt (Publication-Tests invertiert;
  Handler-/Projektions-/Cachetests unverändert).
- Pflichtstufe 3 mit begründeter Nichtanwendbarkeit der Dienstpflichten und
  Umgebungsreferenz (r2, geprüft 2027-01-01) ist im Plan dokumentiert.

## Einzelprüfung offener Risiken

- **Registry-Fail-fast-Risiko** (neuer Descriptor bricht `/mcp` bei Startverstoß): im Plan als
  Stabilitätsrisiko mit Nachweis über die vollständige Integrationssuite adressiert.
- **SinceVersion-Entscheidung:** im Plan als verbindliche, begründete Entscheidung mit
  ausdrücklichem Gegenprüfungsvermerk an den Projektleiter dokumentiert — kein offener Punkt,
  da die etablierte Konvention (T39/T40 ohne Versionserhöhung) eindeutig ist.

**Status: `Plan vollständig`**
