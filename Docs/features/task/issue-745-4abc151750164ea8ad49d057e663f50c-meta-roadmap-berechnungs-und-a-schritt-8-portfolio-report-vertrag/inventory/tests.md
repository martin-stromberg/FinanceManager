# Inventory-Detail: Tests und Gates

## Bestehende Infrastruktur

- `FinanceManager.Tests/Mcp/McpToolTestBase.cs` liefert Access-/Context-Mocks, `McpRecordScopeFilter`-Hilfen und JSON-Serialisierungshelfer. Der Ordner ist historische Baseline; neue Tests folgen der kanonischen Struktur unter `FinanceManager.Tests/Web/Mcp/...` und können die Basisklasse wiederverwenden.
- `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportCacheServiceTests.cs` nutzt EF InMemory und einen gemockten Berechnungsservice. Dort lassen sich Cache-Hit- und forceRefresh-Metadaten direkt belegen.
- `FinanceManager.Tests.Integration/McpEndpointTests.cs` zeigt den PAT-/JSON-RPC-Roundtrip einschließlich `tools/list` und `Err_Mcp_UnknownTool`.

## Neue Testblöcke

1. Projektion/Handler direkt: vollständiger Default, Sections-Auswahl, Argumentfehler, fehlendes Risk, untrusted_data, FIFO-Vollständigkeit, FX-/Leer-/Nullsemantik.
2. Vollsichtmatrix: Reports fehlt/gefiltert, Quellarten ohne Zeilen, mit ungefilterter Zeile, ausschließlich gefiltert, OR-Semantik.
3. Cache-Service: Detailpfad meldet Hit/Miss korrekt; forceRefresh ruft Berechnung erneut auf und aktualisiert denselben Cacheeintrag; REST-Kompatibilitätsmethode bleibt cache-first.
4. Integration: produktives `/mcp` listet das Tool nicht und beantwortet einen Call mit `Err_Mcp_UnknownTool`.

## Lokale CI-Replik

- `git diff --check`
- `dotnet format FinanceManager.sln --verify-no-changes --no-restore --severity error`
- `dotnet build FinanceManager.sln -c Debug --no-restore` mit `TreatWarningsAsErrors=true` und der CI-Exklusionsliste
- betroffene Testfilter; bei ausreichender Zeit vollständige Testprojekte
