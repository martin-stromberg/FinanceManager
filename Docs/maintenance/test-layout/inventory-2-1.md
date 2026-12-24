# Issue #712 – Inventur FinanceManager.Tests.Integration (1/1)

Basis: staging c89a260a6aa83ea129e03ea2c34f3ae2bfd0a69d, nach #714 und #716. Keine Migration freigegeben oder ausgeführt.

U/ = FinanceManager.Tests/, I/ = FinanceManager.Tests.Integration/, E/ = FinanceManager.Tests.E2E/. Produktivpfade ohne FinanceManager.-Präfix sind die gleichnamigen Rootprojekte. `=` bedeutet aktueller Pfad bleibt. Methoden zählt Fact/Theory-Deklarationen, Fälle zählt die tatsächlich entdeckten Testfälle (einschließlich Datenzeilen); 0 bei Hilfen. Zielpfade außerhalb der Pakete sind Kandidaten, keine Freigabe. Eindeutig bezieht sich bei Ablauf-/Querschnittstests auf die Bereichsverantwortung, nicht auf genau eine Klasse. Unklar bleibt ausdrücklich unverändert.

Begründungscodes: B = Bereich/Hilfe bereits passend, belassen; H = gemeinsame Integrationstest-Infrastruktur; I = fachlicher HTTP-/Host-Ablauf; E = Test im Infrastrukturcode; Q = expliziter Querschnittsguard; P = partieller Produktivtyp; M = manuell geprüfte Primärverantwortung; U = mehrdeutiger/noch nicht belastbar zugeordneter Bestand. Ohne Code: längster im Testinhalt verwendeter Typ-Präfix des Dateinamens; rein statischer Zuordnungsvorschlag, vor einem späteren Paket inhaltlich zu bestätigen. Alle Gründe, Namespaces, produktiven usings, deklarierten Typen und Pfadabhängigkeitsmarker stehen zusätzlich zeilenweise in inventory.csv.

| Aktueller Pfad | Art; Methoden/Fälle | Primäre Quelle bzw. belegte Kandidaten | Ziel | Sicherheit; Grund | Paket |
|---|---|---|---|---|---|
| I/ApiClient/ApiClientAccountAggregateSplitTests.cs | Integration; 5/5 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich AccountAggregateSplit) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientAccountPostingRulesTests.cs | Integration; 4/4 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich AccountPostingRules) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientAccountsStatisticsTests.cs | Integration; 3/3 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich AccountsStatistics) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientAccountsTypeChangeTests.cs | Integration; 5/5 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich AccountsTypeChange) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientAttachmentsStandardSymbolTests.cs | Integration; 2/2 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich AttachmentsStandardSymbol) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientAuthTests.cs | Integration; 17/17 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich Auth) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientBackgroundTasksTests.cs | Integration; 2/2 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich BackgroundTasks) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientBackupsTests.cs | Integration; 5/5 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich Backups) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientBackupsWithDemoDataTests.cs | Integration; 1/1 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich BackupsWithDemoData) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientBudgetKpiContactsSetupTests.cs | Integration; 1/1 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich BudgetKpiContactsSetup) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientBudgetReportUnbudgetedMirrorTests.cs | Integration; 4/4 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich BudgetReportUnbudgetedMirror) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientBudgetsTests.cs | Integration; 2/2 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich Budgets) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientContactsTests.cs | Integration; 3/3 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich Contacts) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientDemoDataTests.cs | Integration; 5/5 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich DemoData) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientHomeKpisTests.cs | Integration; 1/1 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich HomeKpis) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientIpBlocksTests.cs | Integration; 1/1 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich IpBlocks) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientMetaHolidaysTests.cs | Integration; 1/1 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich MetaHolidays) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientNotificationsTests.cs | Integration; 1/1 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich Notifications) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientPostingsReversalTests.cs | Integration; 9/9 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich PostingsReversal) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientPostingsTests.cs | Integration; 2/2 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich Postings) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientReportPostingsTests.cs | Integration; 7/7 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich ReportPostings) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientReportsTests.cs | Integration; 2/2 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich Reports) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientSavingsPlanCategoriesTests.cs | Integration; 1/1 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich SavingsPlanCategories) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientSavingsPlanLinksTests.cs | Integration; 3/3 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich SavingsPlanLinks) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientSavingsPlansTests.cs | Integration; 1/1 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich SavingsPlans) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientSecuritiesTests.cs | Integration; 4/4 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich Securities) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientSecurityCategoriesTests.cs | Integration; 1/1 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich SecurityCategories) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientSecurityReturnCacheInvalidationTests.cs | Integration; 1/1 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich SecurityReturnCacheInvalidation) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientStatementDraftValidationTests.cs | Integration; 1/1 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich StatementDraftValidation) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientStatementDraftsTests.cs | Integration; 13/13 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich StatementDrafts) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientUserSettingsTests.cs | Integration; 12/12 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich UserSettings) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientUsersAdminTests.cs | Integration; 4/4 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich UsersAdmin) | = | eindeutig; B | Restbestand |
| I/ApiClient/ApiClientUsersTests.cs | Integration; 2/2 | Shared/ApiClient.*.cs; Web/Controllers/ (Bereich Users) | = | eindeutig; B | Restbestand |
| I/ApiClient/DemoDataSerialCollection.cs | Hilfe/Konfiguration; 0/0 | Testinfrastruktur: DemoDataSerialCollection | I/Infrastructure/DemoDataSerialCollection.cs | eindeutig; H | Restbestand |
| I/AttachmentDownloadAuthorizationIntegrationTests.cs | Integration; 6/6 | Web/Controllers/AttachmentsController.cs | I/Attachments/AttachmentDownloadAuthorizationIntegrationTests.cs | eindeutig; I | Restbestand |
| I/AuthRateLimitingTests.cs | Integration; 11/11 | Web/Infrastructure/AuthLoginRateLimiterPolicy.cs; Web/Extensions/RateLimitingExtensions.cs | I/Auth/AuthRateLimitingTests.cs | eindeutig; I | Restbestand |
| I/CookieCsrfProtectionTests.cs | Integration; 4/4 | Web/Infrastructure/CookieCsrfProtectionMiddleware.cs | I/Auth/CookieCsrfProtectionTests.cs | eindeutig; I | Restbestand |
| I/CspRenderTests.cs | Integration; 8/8 | Web/Program.cs; Web/Services/CspNonce.cs; Web/Components/App.razor | I/Csp/CspRenderTests.cs | eindeutig; I | E3-04 |
| I/CspTestHelpers.cs | Hilfe/Konfiguration; 0/0 | Testinfrastruktur: CspTestHelpers | I/Infrastructure/CspTestHelpers.cs | eindeutig; H | E3-05 |
| I/E2ESwitchesProductionTests.cs | Integration; 2/2 | Web/Program.cs (Produktionsschutz für E2E-Konfiguration) | I/Security/E2ESwitchesProductionTests.cs | eindeutig; I | Restbestand |
| I/GlobalUsings.cs | Hilfe/Konfiguration; 0/0 | Projektweiter using-Einstieg | = | eindeutig; B | Restbestand |
| I/HelpEndpointAuthorizationIntegrationTests.cs | Integration; 4/6 | Web/Controllers/HelpController.cs; Web/Program.cs (Help-Endpunkte) | I/Help/HelpEndpointAuthorizationIntegrationTests.cs | eindeutig; I | E3-03 |
| I/HelpSecurityMiddlewareTests.cs | Integration; 13/27 | Web/Program.cs (Help-Pipeline); Web/Controllers/HelpController.cs | I/Help/HelpSecurityMiddlewareTests.cs | eindeutig; I | E3-03 |
| I/McpAccountsManageTypeChangeTests.cs | Integration; 3/3 | Web/Mcp/; Infrastructure/Accounts/AccountService.cs | I/Mcp/McpAccountsManageTypeChangeTests.cs | eindeutig; I | Restbestand |
| I/McpEndpointTests.cs | Integration; 8/8 | Web/Mcp/McpEndpointExtensions.cs | I/Mcp/McpEndpointTests.cs | eindeutig; I | Restbestand |
| I/McpIntegrationTestBase.cs | Hilfe/Konfiguration; 0/0 | Testinfrastruktur: McpIntegrationTestBase | I/Infrastructure/McpIntegrationTestBase.cs | eindeutig; H | E3-05 |
| I/McpPostingReverseEndToEndTests.cs | Integration; 1/1 | Web/Mcp/; Infrastructure/Postings/ (Storno-Kette) | I/Mcp/McpPostingReverseEndToEndTests.cs | eindeutig; I | Restbestand |
| I/McpSavingsPlanLinkTests.cs | Integration; 2/2 | Web/Mcp/; Infrastructure/Savings/ (Verknüpfungs-Kette) | I/Mcp/McpSavingsPlanLinkTests.cs | eindeutig; I | Restbestand |
| I/McpSecuritiesAnalysisTests.cs | Integration; 3/3 | Web/Mcp/; Infrastructure/Securities/ (Analyse-Kette) | I/Mcp/McpSecuritiesAnalysisTests.cs | eindeutig; I | Restbestand |
| I/McpStatementDraftContactAmbiguityTests.cs | Integration; 6/6 | Web/Mcp/; Infrastructure/Statements/StatementDraftService*.cs | I/Mcp/McpStatementDraftContactAmbiguityTests.cs | eindeutig; I | Restbestand |
| I/ReconnectModalRenderTests.cs | Integration; 2/2 | Web/Components/Shared/ReconnectModal.razor | I/Csp/ReconnectModalRenderTests.cs | eindeutig; I | E3-04 |
| I/RemoteIpTestStartupFilter.cs | Hilfe/Konfiguration; 0/0 | Testinfrastruktur: RemoteIpTestStartupFilter | I/Infrastructure/RemoteIpTestStartupFilter.cs | eindeutig; H | E3-05 |
| I/SecurityHeadersTests.cs | Integration; 5/5 | Web/Program.cs (HTTP-Sicherheitsheader) | I/Csp/SecurityHeadersTests.cs | eindeutig; I | E3-04 |
| I/TestJwtTokens.cs | Hilfe/Konfiguration; 0/0 | Testinfrastruktur: TestJwtTokens | I/Infrastructure/TestJwtTokens.cs | eindeutig; H | E3-05 |
| I/TestWebApplicationFactory.cs | Hilfe/Konfiguration; 0/0 | Testinfrastruktur: TestWebApplicationFactory, FixedTimeProvider | I/Infrastructure/TestWebApplicationFactory.cs | eindeutig; H | E3-05 |
| I/TestWebApplicationFactoryConcurrencyTests.cs | Integration; 2/2 | I/TestWebApplicationFactory.cs (SQLite-Verbindungs-/Host-Isolation) | I/Infrastructure/TestWebApplicationFactoryConcurrencyTests.cs | eindeutig; I | E3-05 |
| I/UpdateControllerIntegrationTests.cs | Integration; 16/19 | Web/Controllers/UpdateController.cs; Web/Services/Updates/ | I/Updates/UpdateControllerIntegrationTests.cs | eindeutig; I | Restbestand |
| I/ViewModels/BudgetReportViewModelIntegrationTests.cs | Integration; 6/6 | Web/ViewModels/Budget/BudgetReportViewModel.cs; Web/Controllers/BudgetReportsController.cs | = | eindeutig; B | Restbestand |
| I/WellKnownEndpointIntegrationTests.cs | Integration; 3/3 | Web/Controllers/WellKnownController.cs | I/WellKnown/WellKnownEndpointIntegrationTests.cs | eindeutig; I | Restbestand |
