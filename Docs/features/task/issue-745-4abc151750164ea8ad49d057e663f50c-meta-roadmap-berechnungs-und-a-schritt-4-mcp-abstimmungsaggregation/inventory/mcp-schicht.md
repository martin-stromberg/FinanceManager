# Inventory-Detail: MCP-Schicht

## Tool-Infrastruktur

- `FinanceManager.Web/Mcp/McpToolRegistry.cs` — `McpToolDescriptorBase` (JSON-Schema als Text, `RequiredScopes` XOR `MetaScope` fail-fast), Registry `katalog-v1`.
- `FinanceManager.Web/Mcp/McpToolArguments.cs` — whitelisted Argument-Parsing: `RequiredGuid`, `OptionalGuid`, `OptionalDateTime`, `OptionalString`, `Skip`/`Take` (Clamp 1–200, Fallback 50), Fehler `Err_Mcp_InvalidArguments`.
- `FinanceManager.Web/Extensions/McpServiceExtensions.cs` — DI: Descriptoren als Singletons, Handler scoped.
- Dispatcher prüft Scope-Tupel zentral; SecurityClass `Lesend` für reine Lesetools.

## Scopes und Record-Filter

- `McpDataType.Postings = 4`, `McpDataType.Accounts = 0`; `McpRightKind.Read`.
- `McpRecordScopeFilter` (Web/Mcp): lädt Scope-Zeilen des Effektivprofils; Filter-CSVs je Dimension; `IsAllowed` OR über Zeilen, AND über Dimensionen; gesetzte CSV ist positive Whitelist und matcht unklassifizierte Datensätze nie (fail-closed).
- `McpPostingRecordScopeGuard` zeigt den auflösenden Pfad über Ankeraggregate (Kontotyp über `IAccountService.GetAsync`).
- Bestehende Anker-Semantik: nicht eigene/aufgelöste Anker liefern Leermengen (404-Semantik), kein Fehler.

## fm_postings_query Ist-Zustand

- Handler lädt eine Seite über `IPostingsQueryService` und filtert danach in-memory pro Posting (Auflösung der Ankerklassifikation gecacht je Aufruf).
- Da `GetAccountPostingsAsync` auf genau ein Konto eingeschränkt ist (`p.AccountId == accountId && Kind == Bank`), ist das Record-Filter-Urteil innerhalb eines Kontexts uniform: alle Bankpostings tragen denselben Kontotyp des Ankerkontos.
- Antwort enthält nur `postings`; keine Vollständigkeitsmetadaten.
- `q`/Datumsfilter laufen serverseitig in SQL (EF), Sortierung `ValutaDate` desc, `BookingDate` desc, `Id` desc.

## Katalog-Konventionen

- `Docs/planung/mcp-integration/scope-und-toolkatalog.md`: Geschäftsprozess-Prinzip, Namen `fm_<bereich>_<aktion>`, Tabelle der Tools mit Scopes und Service-Bindungen; neue Tools sind dort zu ergänzen.
