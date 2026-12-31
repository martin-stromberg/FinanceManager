# Bestandsaufnahme: MCP-Abstimmungsaggregation (Schritt 4, #739)

Detaildokumente:

- [inventory/mcp-schicht.md](inventory/mcp-schicht.md) — MCP-Toolinfrastruktur, Scopes, Record-Filter
- [inventory/postings-daten.md](inventory/postings-daten.md) — Posting-Modell, Storno-/Preliminary-Kodierung, Zeitzone
- [inventory/tests.md](inventory/tests.md) — Testinfrastruktur und CI-Gates

## Kernfakten

1. `fm_postings_query` existiert (`FinanceManager.Web/Mcp/Tools/FmPostingsQueryTool.cs`), Scope `(Postings, Lesen)`, paginiert über `IPostingsQueryService` (`FinanceManager.Web/Services/PostingsQueryService.cs`), wendet den MCP-Record-Filter erst nach dem Paging an und liefert keine `totalCount`/`hasMore`.
2. `fm_reporting_aggregate` existiert reportorientiert und nutzt überwiegend vorberechnete `PostingAggregates` — für die Abstimmung explizit ungeeignet (#735/Anwenderentscheidung).
3. Storno-Verknüpfungen: `Posting.ReversedByPostingId` (Original→Gegenbuchung) und `Posting.ReversalForPostingId` (Gegenbuchung→Original); Storno-Buchungen werden mit negiertem Betrag erzeugt (`PostingReversalService.CreateReversalPosting`, `amount: -original.Amount`).
4. Ersetzte vorläufige Bankpostings: Original wird auf Betrag 0 gesetzt (`ZeroAmount`, `OriginalAmount` bleibt), bidirektional mit einer Marker-Gegenbuchung verlinkt (`StatementDraftService.Preliminary.cs`).
5. Kanonische Abstimmungs-Modi sind in `Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md` Kapitel 8 definiert.
6. Benutzerzeitzone: `User.TimeZoneId` (IANA), Auflösung über `ITimeZoneResolver` (UTC-Fallback); „heute" je Benutzer wie in `AccountStatisticsPeriodProvider`.
7. Buchungs-/Valutadatum sind naive Kalenderdaten (bankseitige Tage ohne Zeitpunktsemantik); Zeitraumfilter vergleichen direkt auf Datumskomponenten.
8. Record-Level-Filterung für Bankpostings läuft ausschließlich über die Kontotyp-Dimension des Ankerkontos (`McpRecordScopeFilter`, berechtigungsmodell.md §6) — je Abfragekonto uniform.
9. Tool-Registrierung zentral in `FinanceManager.Web/Extensions/McpServiceExtensions.cs`; Katalog-Doku in `Docs/planung/mcp-integration/scope-und-toolkatalog.md` (Namenskonvention `fm_<bereich>_<aktion>`).
10. Integrations-Testinfrastruktur für echte `tools/call`-Round-Trips: `FinanceManager.Tests.Integration/Infrastructure/McpIntegrationTestBase.cs`, Produktionsmuster `McpPostingReverseEndToEndTests`.
11. CI-Gates: `dotnet format --verify-no-changes --severity error` und `dotnet build` mit `TreatWarningsAsErrors=true` (Whitelist xUnit*/NU1510/BL0005-16) in `.github/workflows/pr-staging-ci.yml`; Pre-Commit-Hook verlangt vollständige XML-Doku; neue Enums gehören in `FinanceManager.Tests/Architecture/EnumCoverageTests.cs`.
12. Schritt 2/3 des Projekts haben die atomare Buchungs-/Aggregatfortschreibung und den Integritätsmonitor geliefert — der Abstimmungsvertrag aggregiert dennoch bewusst über Rohpostings (unabhängige Prüfinstanz), sodass die #735-Nachweisfrage für diesen Pfad entfällt.
