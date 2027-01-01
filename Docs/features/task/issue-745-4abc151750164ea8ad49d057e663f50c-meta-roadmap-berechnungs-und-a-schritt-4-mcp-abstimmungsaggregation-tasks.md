# Tasks: MCP-Abstimmungsaggregation und Buchungsmetadaten (Schritt 4, #739)

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Domain | Enums `PostingReversalMode`, `PostingAggregationInterval`, `PostingDateKind` anlegen | Offen | — |
| 2 | Domain | EnumCoverageTests für die drei neuen Enums ergänzen | Offen | — |
| 3 | Application | `IPostingReconciliationService` mit Vertragsrecords anlegen | Offen | — |
| 4 | Infrastructure | `PostingReconciliationService` implementieren (Paarauflösung, Periodenaggregation, Saldenverlauf, Zeitzonen-Heute) | Offen | — |
| 5 | Tests | Unit-Tests `PostingReconciliationServiceTests` (Modi-Matrix, Paare, Reste, Preliminary, Intervalle, dateKind, Zeiträume) | Offen | — |
| 6 | MCP | `FmPostingsAggregateTool` (Descriptor+Handler) anlegen | Offen | — |
| 7 | MCP | `FmAccountBalanceHistoryTool` (Descriptor+Handler) anlegen | Offen | — |
| 8 | MCP | DI-Registrierung in `McpServiceExtensions` | Offen | — |
| 9 | MCP | Count-Methoden in `IPostingsQueryService`/`PostingsQueryService` + einheitliche Filter-Query-Bildung | Offen | — |
| 10 | MCP | `FmPostingsQueryHandler`: Anker-Record-Urteil, `totalCount`/`hasMore` | Offen | — |
| 11 | Tests | Integrationstests `McpPostingsAggregateTests` (Happy Path Jahr, Modi, Scopes, Record-Filter) | Offen | — |
| 12 | Tests | Integrationstests `McpAccountBalanceHistoryTests` (Saldenkette, Zukunft, Scope `(Konten, Lesen)`) | Offen | — |
| 13 | Tests | Integrationstests `McpPostingsQueryMetadataTests` (totalCount/hasMore inkl. Filter+Paging-Kombinationen, Reproduktion vor Fix) | Offen | — |
| 14 | Doku | Toolkatalog `scope-und-toolkatalog.md` final ergänzen | Offen | — |
| 15 | Doku | Anwenderhilfe `Docs/help/mcp-abstimmung/` anlegen | Offen | — |
| 16 | Doku | README/Release Notes/changes.log gemäß Lifecycle | Offen | — |
| 17 | Qualität | Lokale CI-Gate-Replik (restore, format verify, build TreatWarningsAsErrors, Tests) | Offen | — |
