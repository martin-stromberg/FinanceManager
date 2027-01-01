# Inventory-Detail: MCP-Schicht

## Registrierung und Aufrufbarkeit

- `McpServiceExtensions` registriert alle produktiven Descriptors als Singleton und Handler als Scoped. Die neue Descriptor-/Handlerklasse wird dort bewusst nicht eingetragen.
- Der Dispatcher löst nur Registry-Namen auf. Unbekannte Namen werden vor Scope-/Approval-/Handlerlogik als Protokollfehler `Err_Mcp_UnknownTool` beantwortet (`McpToolDispatcher.cs:97-101`).
- Handler werden per `services.GetServices<IMcpToolHandler>().FirstOrDefault(h => h.ToolName == toolName)` aufgelöst (`McpToolDispatcher.cs:156-160`). Ohne DI-Registrierung existiert auch kein alternativer Aufrufpfad.
- `tools/list` projiziert ausschließlich `registry.Tools` (`McpEndpointExtensions.cs:363-376`). Ohne Registryeintrag ist das Tool nicht entdeckbar.

## Scope- und Filtersemantik

- Der Dispatcher prüft alle deklarierten RequiredScopes und liefert `Err_Mcp_ScopeDenied` (`McpToolDispatcher.cs:118-131`).
- `McpRecordScopeFilter` cached das effektive Profil requestweit und bietet `HasFilter` sowie OR-über-Zeilen/AND-über-Dimensionen-Hilfslogik.
- Standardstufen liefern filterlose synthetische Zeilen. Individuelle Zugänge können gefilterte Zeilen besitzen; Administration wird separat behandelt und ist hier irrelevant.

## Fehlerformen

- Handlerfehler über `McpToolException` werden als Toolfehler (`isError=true`) mit stabilem internem Code im Handlerobjekt klassifiziert.
- Dispatcher-Vorfehler wie fehlende Scopes sind JSON-RPC-Fehler mit `data.code`.
- Die neue Vollsichtverletzung ist ein fachlicher Toolfehler `Err_Mcp_ReportVisibilityRestricted`, weil sie erst nach der grundsätzlichen `(Reports, Lesen)`-Prüfung entsteht.

## Nicht-Veröffentlichung

Die Nicht-Veröffentlichung wird durch drei unabhängige Belege abgesichert:

1. kein Eintrag in `McpServiceExtensions`;
2. Integrationstest: `tools/list` enthält `fm_portfolio_analysis_report` nicht;
3. Integrationstest: `tools/call` mit diesem Namen liefert `Err_Mcp_UnknownTool`.
