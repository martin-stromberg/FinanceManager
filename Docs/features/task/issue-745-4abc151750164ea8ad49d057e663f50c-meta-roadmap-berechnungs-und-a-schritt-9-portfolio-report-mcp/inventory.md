# Bestandsaufnahme — Schritt 9: MCP-Aktivierung `fm_portfolio_analysis_report` (Issue #742)

Datum: 2027-01-01, Branch: `task/issue-745-...-schritt-9-portfolio-report-mcp`, Basis: e297a65b.

Die Schritt-8-Bestandsaufnahme (Feature-Artefakte unter
`Docs/features/task/issue-745-...-schritt-8-portfolio-report-vertrag/inventory.md` samt
Detaildokumenten) bleibt gültig und wird nicht wiederholt. Hier nur der aktivierungsrelevante Ist-Stand.

## Ist-Stand der Aktivierungsziele

### 1. Descriptor/Handler (bereits implementiert, nicht registriert)

`FinanceManager.Web/Mcp/Tools/FmPortfolioAnalysisReportTool.cs`:

- `FmPortfolioAnalysisReportDescriptor` (Zeilen 14–51): Name `fm_portfolio_analysis_report`,
  Schema mit `sections` (enum der 6 kanonischen Werte, minItems 1, uniqueItems) und `forceRefresh`
  (nullable boolean, default false), `additionalProperties: false`. Sicherheitsklasse
  `McpToolSecurityClass.Lesend`, RequiredScopes ausschließlich `(Reports, Lesen)` =
  `new McpToolScope(McpDataType.Reports, McpRightKind.Read)` (Zeile 45–48).
- `SinceVersion => null` (Zeile 51) — bewusst, weil unveröffentlicht; Schritt-8-review.md
  benennt ausdrücklich: „Für Schritt 9 sind nur noch Katalogregistrierung/DI-Aktivierung,
  produktive End-to-end-Abnahme und die dann passende `SinceVersion`-Veröffentlichungsmetainformation
  erforderlich".
- Description (Zeilen 36–40) endet mit: „Prepared contract: not registered or publicly callable
  until the separate activation step." — muss bei Aktivierung entfallen (steht sonst in
  `tools/list`).
- `FmPortfolioAnalysisReportToolHandler` (Zeilen 59–204): Argument-Parsing inkl.
  `Err_Mcp_InvalidArguments` bei leeren/unbekannten/doppelten Sections, unbekannten
  Top-Level-Argumenten, nicht booleschem forceRefresh; Vollsichtmatrix fail-closed
  (`Err_Mcp_ReportVisibilityRestricted`); Delegation an
  `IPortfolioAnalysisReportCacheService.GetPortfolioReportDetailedAsync`; Projektion ohne eigene
  Fachberechnung.

### 2. DI-Registrierung (Ziel der Aktivierung)

`FinanceManager.Web/Extensions/McpServiceExtensions.cs`, Methode `AddMcpServices` — ein einziger
kompilierter Katalog: Descriptor als `AddSingleton<IMcpToolDescriptor, …>` (Zeilen ~102–146),
Handler als `AddScoped<IMcpToolHandler, …>` (Zeilen ~150–192). `FmPortfolioAnalysisReport*` fehlt
in beiden Listen (geprüft 2027-01-01). Auch `McpRecordScopeFilter` (Zeile 148) ist bereits scoped
registriert — der Handler-Konstruktor ist damit ohne weitere DI-Arbeit auflösbar.

### 3. Katalogversionierung

- `FinanceManager.Web/Mcp/McpToolRegistry.cs` Zeile 57: `public const string Version = "katalog-v1";`
- `McpToolDescriptorBase.SinceVersion` (McpToolRegistry.cs Zeile 33): Default = `McpToolRegistry.Version`.
- Regelwerk `scope-und-toolkatalog.md` §6.3: kompatible Erweiterungen erhöhen eine Nebenversion.
- Etablierte Praxis: Die späteren Katalogzugänge T39/T40 (`fm_postings_aggregate`,
  `fm_account_balance_history`, Schritt 4, Issue #739) und alle anderen Tools übersteuern
  `SinceVersion` nicht (geprüft: kein Override außerhalb des Portfolio-Tools) und die Konstante
  wurde nie erhöht — Pre-Release-Praxis: Der Katalog bleibt bis zur ersten stabilen Version
  `katalog-v1`. Der Owner stuft die Phase ausdrücklich als Pre-Release ein.
- **Konventionsschluss für die Aktivierung:** `SinceVersion`-Override entfernen → das Tool meldet
  wie alle übrigen die aktive Katalogversion `katalog-v1`; keine Versionserhöhung in der
  Pre-Release-Phase.

### 4. Registry-Zwänge

`McpToolRegistry`-Konstruktor (Zeilen 67–87): Fail-fast, wenn ein Descriptor weder Scopes noch
MetaScope deklariert oder beides — erfüllt durch `(Reports, Lesen)`. Sortierung ordinal nach Name.

### 5. Dispatcher-Verhalten (Berechtigungsdurchgriff)

`FinanceManager.Web/Mcp/McpToolDispatcher.cs` Zeilen ~121–146: fehlende RequiredScopes →
`Err_Mcp_ScopeDenied` (Dispatcher-Standard); Toolfehler des Handlers
(`Err_Mcp_ReportVisibilityRestricted`, `Err_Mcp_InvalidArguments`) werden als klassifizierte
Fehler weitergereicht. Antwort liegt in `result.structuredContent` (McpEndpointExtensions.cs
Zeile 400).

### 6. REST-Vergleichspfad

`FinanceManager.Web/Controllers/PortfolioAnalysisReportController.cs` Zeilen 55–59:
`GET /api/portfolio/analysis-report` → `GetPortfolioReportAsync(userId)` — derselbe gemeinsame
Cache-Service; der MCP-Pfad nutzt `GetPortfolioReportDetailedAsync` (Refresh-/Metadatenvariante
desselben Pfads). Numerische Gleichheit bei identischem Datenstand ist damit strukturell
gegeben und im Test an Stichwerten zu belegen.

### 7. Testinfrastruktur

- `FinanceManager.Tests.Integration/Infrastructure/McpIntegrationTestBase.cs`: Factory mit
  `Mcp:Enabled=true`, `CreateAccessTokenAsync` (Level/ApprovalMode parametrisierbar),
  `CallToolAsync` (wirft bei JSON-RPC-error). Antwortnutzlast: `result.structuredContent`.
- Muster für individuelle Scopes: `McpPostingReconciliationTests.CreateScopedAccessTokenAsync`
  — `Level: 4` (Individuell) mit expliziten `McpAccessScopeDto`-Tupeln
  (`DataType`/`Right` als short, Filter-CSVs null = ungefiltert).
- Seeding-Muster: Benutzer über `api.Auth_RegisterAsync`, dann direkt über `AppDbContext`
  Kontakte/Konten/Postings anlegen (`McpPostingReconciliationTests.RegisterAndSeedAccountAsync`).
- Enum-Werte: `McpDataType.Reports = 14`, `McpRightKind.Read = 0` (FinanceManager.Domain/Mcp).
- Schritt-8-Testbestand: 19 direkte Handler-/Projektionsfälle in
  `FinanceManager.Tests/Web/Mcp/Tools/FmPortfolioAnalysisReportToolTests.cs` (laufen unverändert
  weiter — sie testen den Handler direkt, nicht die Registrierung); 9 Cachefälle in
  `PortfolioAnalysisReportCacheServiceTests`.
- `McpPortfolioAnalysisReportPublicationTests` (FinanceManager.Tests.Integration/Mcp/):
  ein Test `PortfolioAnalysisReport_IsNotListedOrCallable_BeforeActivation`, der aktuell
  Abwesenheit aus `tools/list` und `Err_Mcp_UnknownTool` assertiert — wird zur Aktivierung
  invertiert.

### 8. Dokumentations-Ist-Stand

- `Docs/help/mcp-server/api.md` Zeile 98: Abschnitt „### Vorbereiteter, noch nicht aktivierter
  Vertrag `fm_portfolio_analysis_report`" — Inhalt (Argumente, Antwortmetadaten, Bereichsfelder,
  FX-Metadaten, untrusted_data, Berechtigung) ist bereits verbindlich und korrekt; nur der
  Aktivierungsstatus/Titel sowie die Einordnung in den aktiven Katalog sind anzupassen.
- `Docs/help/mcp-server/business-rules.md` Zeile 39: Regel mit „bis zur ausdrücklichen
  Veröffentlichung kein Bestandteil des produktiven Werkzeugkatalogs" — auf aktivierten Stand.
- `Docs/planung/mcp-integration/scope-und-toolkatalog.md` Zeile 105: Tabellenzeile
  „T41 (Entwurf, nicht aktiviert)"; Zeilen 202 ff.: „Finaler Vertragsentscheid (T41, …
  vorbereitet, nicht veröffentlicht)" mit den Formulierungen „registriert sie aber absichtlich
  nicht", „Der produktive Katalog bleibt `katalog-v1` ohne dieses Tool", „Erst Schritt 9 darf
  Registrierung, Katalogsichtbarkeit und End-to-end-Abnahme vornehmen" — auf Ist-Stand ziehen;
  außerdem Übersichtstabelle §7 um `fm_portfolio_analysis_report` ergänzen (lesend, Analyse,
  keine Genehmigungspflicht).

### 9. Prozessrahmen

- AGENTS.md gelesen; verbindliche Strukturorte: neue Tests Integration →
  `FinanceManager.Tests.Integration/Mcp/` (Bestandsmuster, keine neue Datei nötig — die
  bestehende Publication-Testdatei wird invertiert/erweitert).
- Keine EF-Migration, keine neuen NuGet-/npm-Abhängigkeiten, keine Enum-Erweiterung
  (kein EnumCoverageTests-Update nötig), keine resx-Texte (kein UI).
- CI-Profil lokal zu replizieren: warnings-as-errors mit der pr-staging-ci-Ausnahmeliste,
  `dotnet format --verify-no-changes --severity error`, NuGet-Securityscan (Schritt-8-Nachweise
  als Referenz).
- XML-Dokumentations-Hook beachten: geänderte öffentliche Typen/Member brauchen vollständige
  XML-Doku.
- Betriebsvertrag-Triage: keine dienstförmige Komponente — siehe plan.md (Stufe 3).
