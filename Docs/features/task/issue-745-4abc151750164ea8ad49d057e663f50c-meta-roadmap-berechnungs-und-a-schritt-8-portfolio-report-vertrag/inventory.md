# Bestandsaufnahme: Portfolio-Report-Vertrag (Schritt 8, Issue #742)

Detaildokumente:

- [inventory/mcp-schicht.md](inventory/mcp-schicht.md) — Registry, Dispatcher, Scope-/Record-Filter, Nicht-Aufrufbarkeitsmechanismus
- [inventory/report-pfad.md](inventory/report-pfad.md) — gemeinsamer Report-/Cachepfad, DTO-Struktur, FX-/Datenqualität
- [inventory/tests.md](inventory/tests.md) — Testinfrastruktur und CI-Gates

## Kernfakten

1. Der produktive MCP-Dispatcher beantwortet nicht in der Registry enthaltene Tools mit `Err_Mcp_UnknownTool` (`FinanceManager.Web/Mcp/McpToolDispatcher.cs:97-101`). Ein Descriptor/Handler, der nicht in `McpServiceExtensions` registriert ist, ist daher nachweisbar nicht produktiv aufrufbar.
2. `McpToolRegistry` verlangt fail-fast entweder RequiredScopes oder MetaScope; Katalogversion bleibt aktuell `katalog-v1` (`FinanceManager.Infrastructure/Mcp/McpToolRegistry.cs`).
3. Bestehende Toolhandler folgen dem Muster Descriptor mit JSON-Schema-String plus scoped Handler, `McpToolException` für klassifizierte Fehler und `untrusted_data`-Objekten für Namen (z. B. `FinanceManager.Web/Mcp/Tools/FmReportingAggregateTool.cs`, `FmSecuritiesAnalysisTool.cs`).
4. Der REST-Controller und künftige MCP-Handler teilen bereits denselben Einstieg `IPortfolioAnalysisReportCacheService.GetPortfolioReportAsync` (`FinanceManager.Web/Controllers/PortfolioAnalysisReportController.cs`, `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportCacheService.cs`).
5. `PortfolioAnalysisReportDto` enthält `Structure`, `Performance`, `Cashflow`, `Risk`, `DepotDevelopment`, `GeneratedUtc`, `CacheValidUntilUtc`, `DataQuality`, optional `FxQuality` (`FinanceManager.Shared/Dtos/Portfolio/PortfolioAnalysisReportDto.cs`). `Risk` ist nur ein Null-Platzhalter und darf nicht projiziert werden.
6. `PortfolioStructureDto` enthält sowohl `TopPositions` als auch das vollständige, unpaginierte `AllPositions` sowie `InvestedCapitalBreakdown` mit FIFO-Lots (`PortfolioStructureDto.cs`). Nach Schritt 6 sind investierte Kapitalwerte EUR-Abrechnungswerte.
7. `PortfolioFxQualityDto` liefert bereits je aktueller Position `CurrencyCode`, Preis/-datum, native/EUR-Werte, FX-Kurs/-datum/-quelle, manuelle/Fallback-Kennzeichen und Ausschluss-/Missing-Flags (`PortfolioFxPositionQualityDto.cs`). `fxStale` kann daraus verlustfrei als Fallback-Kennzeichen projiziert werden.
8. Der Report-Service verwendet `DateTime.UtcNow.Date` als Bewertungsstichtag und schließt Positionen ohne verwendbaren FX-Kurs aus Aggregaten aus, statt 1:1 zu rechnen (`PortfolioAnalysisReportService.cs:74-104`, `:121-162`). Die Leer-/Nullsemantik gehört damit zum gemeinsamen Pfad.
9. Der Cache-Service erkennt Cachetreffer intern, exponiert aber bisher keine Metadaten. Für `cacheHit`/`forceRefresh` ist eine kleine Vertragserweiterung desselben Services nötig; keine zweite Cacheimplementierung.
10. Die Vollsichtprüfung kann auf `McpRecordScopeFilter`/`IMcpScopeEvaluator` aufsetzen. Deren Semantik ist OR über Scope-Zeilen und AND über Filterdimensionen; unklassifizierte Datensätze passen nicht zu Whitelist-Filtern (`McpRecordScopeFilter.cs`, `McpScopeEvaluator.cs`).
11. Unit-Testinfrastruktur für MCP-Handler existiert in `FinanceManager.Tests/Mcp/McpToolTestBase.cs`; neue kanonische Tests gehören nach `FinanceManager.Tests/Web/Mcp/...`. Integrationsnachweise laufen über `FinanceManager.Tests.Integration` mit `TestWebApplicationFactory`.
12. CI-Gate ist lokal exakt zu replizieren: `dotnet format --verify-no-changes --severity error`, vollständiger Build mit TreatWarningsAsErrors und CI-Exklusionsliste, betroffene bzw. vollständige Tests. Keine `>nul`-Umleitungen.

## Bestandsrisiken und Randbedingungen

- `FxQuality` ist im DTO aus Rückwärtskompatibilität nullbar; die Projektion muss fehlende FX-Metadaten definiert behandeln (leere Struktur statt Exception, aber kein erfundener Kurs).
- `DateTime`-Werte der fachlichen Kalendertage sind teilweise `Unspecified`; die Projektion serialisiert sie bewusst als ISO-Kalendertage (`yyyy-MM-dd`). UTC-Zeitmetadaten bleiben Timestamp-Felder.
- `forceRefresh=true` darf keine Fachdatenmutation sein. Die Cache-Aktualisierung ist interner Systemzustand und gehört ausdrücklich zum freigegebenen Modell.
- Da der Handler nicht registriert wird, können keine produktiven End-to-end-Zahlen mit REST verglichen werden; dieser Abnahmepunkt bleibt Schritt 9.
