# Inventory-Detail: Tests und CI-Gates

## Testprojekte und Ablage (AGENTS.md)

- Unit/Guard: `FinanceManager.Tests/<Quellprojektkurzname>/<Quell-Unterpfad>/<Typ>Tests.cs` — z. B. `Infrastructure/Postings/PostingReconciliationServiceTests.cs`.
- Integration: `FinanceManager.Tests.Integration/<Bereich>/<Name>Tests.cs`; MCP-Basis `Infrastructure/McpIntegrationTestBase.cs` mit `CreateAccessTokenAsync` (PAT über Admin-API, Level/Scopes steuerbar) und `CallToolAsync` (echte `tools/call`-Round-Trips; wirft bei JSON-RPC-Fehler).
- `TestWebApplicationFactory` erlaubt Config-Overrides (z. B. `Mcp:Enabled`); `TestJwtTokens` für Admin-JWTs. Seeding produktionsnah direkt über `AppDbContext` (Muster `McpPostingReverseEndToEndTests.SeedSecurityReversalGroupAsync`).
- Neue Enum-Mitglieder müssen in `FinanceManager.Tests/Architecture/EnumCoverageTests.cs` ergänzt werden.

## CI-Gates (.github/workflows/pr-staging-ci.yml)

1. `dotnet restore FinanceManager.sln`
2. `dotnet format FinanceManager.sln --verify-no-changes --no-restore --severity error`
3. `dotnet build FinanceManager.sln -c Debug --no-restore` mit `TreatWarningsAsErrors=true` und der WarningsNotAsErrors-Whitelist (xUnit2000/2009/2012/2013/2029/2031/1031, NU1510, BL0005/0012/0014/0016)
4. Tests: `dotnet test` je Projekt (Unit, Integration, E2E)

## Pre-Commit-Hook

Verlangt vollständige XML-Doku inkl. `<param>`/`<returns>` an neuen öffentlichen Membern.

## Zugriffssteuerung in Integrationstests

MCP-Access-Level: Standard-Profile tragen filterlose Zeilen; individuelle Scopes können beim Anlegen des Access über `Scopes` gesetzt werden (`McpAccessCreateRequest`), womit Record-Level-Filterfälle und fehlende Scope-Tupel (z. B. ohne `(Reports, Lesen)` bzw. ohne `(Konten, Lesen)`) echtwire-prüfbar sind.
