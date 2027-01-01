# Issue #712 – Inventur FinanceManager.Tests.E2E (1/2)

Basis: staging c89a260a6aa83ea129e03ea2c34f3ae2bfd0a69d, nach #714 und #716. Keine Migration freigegeben oder ausgeführt.

U/ = FinanceManager.Tests/, I/ = FinanceManager.Tests.Integration/, E/ = FinanceManager.Tests.E2E/. Produktivpfade ohne FinanceManager.-Präfix sind die gleichnamigen Rootprojekte. `=` bedeutet aktueller Pfad bleibt. Methoden zählt Fact/Theory-Deklarationen, Fälle zählt die tatsächlich entdeckten Testfälle (einschließlich Datenzeilen); 0 bei Hilfen. Zielpfade außerhalb der Pakete sind Kandidaten, keine Freigabe. Eindeutig bezieht sich bei Ablauf-/Querschnittstests auf die Bereichsverantwortung, nicht auf genau eine Klasse. Unklar bleibt ausdrücklich unverändert.

Begründungscodes: B = Bereich/Hilfe bereits passend, belassen; H = gemeinsame Integrationstest-Infrastruktur; I = fachlicher HTTP-/Host-Ablauf; E = Test im Infrastrukturcode; Q = expliziter Querschnittsguard; P = partieller Produktivtyp; M = manuell geprüfte Primärverantwortung; U = mehrdeutiger/noch nicht belastbar zugeordneter Bestand. Ohne Code: längster im Testinhalt verwendeter Typ-Präfix des Dateinamens; rein statischer Zuordnungsvorschlag, vor einem späteren Paket inhaltlich zu bestätigen. Alle Gründe, Namespaces, produktiven usings, deklarierten Typen und Pfadabhängigkeitsmarker stehen zusätzlich zeilenweise in inventory.csv.

| Aktueller Pfad | Art; Methoden/Fälle | Primäre Quelle bzw. belegte Kandidaten | Ziel | Sicherheit; Grund | Paket |
|---|---|---|---|---|---|
| E/GlobalUsings.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host:  | = | eindeutig; B | Restbestand |
| E/Helpers/AccountsApiSeedHelper.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: AccountsApiSeedHelper, SeededPosting, SeededAccount | = | unklar; U | Restbestand |
| E/Helpers/AuthGateway.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: AuthGateway | = | unklar; U | Restbestand |
| E/Helpers/BlazorServerSync.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: BlazorServerSync, BlazorCircuitObserver | = | unklar; U | Restbestand |
| E/Helpers/BrowserApiHelper.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: BrowserApiHelper, BrowserApiResponse, BrowserRawResponse | = | unklar; U | Restbestand |
| E/Helpers/CapturedDocumentResponse.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: CapturedDocumentResponse | = | unklar; U | Restbestand |
| E/Helpers/CspIbanFactory.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: CspIbanFactory | = | unklar; U | Restbestand |
| E/Helpers/CspStatementDraftSeeder.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: CspStatementDraftSeeder | = | unklar; U | Restbestand |
| E/Helpers/CspTestDataSeeder.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: CspTestDataSeeder | = | unklar; U | Restbestand |
| E/Helpers/CspTestFileFactory.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: CspTestFileFactory | = | unklar; U | Restbestand |
| E/Helpers/CspViolationAssert.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: CspViolationAssert | = | unklar; U | Restbestand |
| E/Helpers/DocumentResponseAssert.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: DocumentResponseAssert | = | unklar; U | Restbestand |
| E/Helpers/DocumentResponseCapture.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: DocumentResponseCapture | = | unklar; U | Restbestand |
| E/Helpers/HomePageGateway.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: HomePageGateway | = | unklar; U | Restbestand |
| E/Helpers/InitializationVisibilityProbe.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: InitializationVisibilityProbe | = | unklar; U | Restbestand |
| E/Helpers/ListPageGateway.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: ListPageGateway | = | unklar; U | Restbestand |
| E/Helpers/LoginHandoffDashboardEvidence.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: LoginHandoffDashboardEvidence, CountResponse, DashboardExpectation | = | unklar; U | Restbestand |
| E/Helpers/ReportDashboardGateway.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: ReportDashboardGateway | = | unklar; U | Restbestand |
| E/Helpers/SessionExpiryProbe.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: SessionExpiryProbe | = | unklar; U | Restbestand |
| E/Helpers/SetupUpdateGateway.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: SetupUpdateGateway | = | unklar; U | Restbestand |
| E/Helpers/StatementDraftValidationLinkSeedHelper.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: StatementDraftValidationLinkSeedHelper, SeededScenario | = | unklar; U | Restbestand |
| E/Helpers/TestAuthCookieHelper.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: TestAuthCookieHelper | = | unklar; U | Restbestand |
| E/Helpers/TestUserSeeder.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: TestUserSeeder | = | unklar; U | Restbestand |
| E/Infrastructure/BudgetDemoDataCollection.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: BudgetDemoDataCollection | = | eindeutig; B | Restbestand |
| E/Infrastructure/CspProductionCollection.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: CspProductionCollection | = | eindeutig; B | Restbestand |
| E/Infrastructure/CspProductionWebAppFixture.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: CspProductionWebAppFixture | = | eindeutig; B | Restbestand |
| E/Infrastructure/HairpinRedirectWebAppFixture.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: HairpinRedirectWebAppFixture, HairpinRedirectCollection | = | eindeutig; B | Restbestand |
| E/Infrastructure/LoginRateLimitingCollection.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: LoginRateLimitingCollection | = | eindeutig; B | Restbestand |
| E/Infrastructure/LoginRateLimitingWebAppFixture.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: LoginRateLimitingWebAppFixture | = | eindeutig; B | Restbestand |
| E/Infrastructure/PathBaseWebAppFixture.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: PathBaseWebAppFixture, PathBaseCollection | = | eindeutig; B | Restbestand |
| E/Infrastructure/PlaywrightBrowserEngine.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: PlaywrightBrowserEngine | = | eindeutig; B | Restbestand |
| E/Infrastructure/PlaywrightBrowserSession.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: PlaywrightBrowserSession | = | eindeutig; B | Restbestand |
| E/Infrastructure/PlaywrightCollection.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: PlaywrightCollection | = | eindeutig; B | Restbestand |
| E/Infrastructure/PlaywrightTestOptions.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: PlaywrightTestOptions | = | eindeutig; B | Restbestand |
| E/Infrastructure/PlaywrightWebAppFixture.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: PlaywrightWebAppFixture, PlaywrightSessionOptions | = | eindeutig; B | Restbestand |
| E/Infrastructure/RegistrationGateWebAppFixture.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: RegistrationGateWebAppFixture, RegistrationGateCollection | = | eindeutig; B | Restbestand |
| E/Infrastructure/ReverseProxyForwarder.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: ReverseProxyForwarder | = | eindeutig; B | Restbestand |
| E/Infrastructure/ReverseProxyWebAppFixture.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: ReverseProxyWebAppFixtureBase, ReverseProxyRootWebAppFixture, ReverseProxyPathBaseWebAppFixture, ReverseProxyRootCollection, ReverseProxyPathBaseCollection | = | eindeutig; B | Restbestand |
| E/Infrastructure/SessionExpiryFixtureConfigurationTests.cs | Guard (im E2E-Projekt); 4/6 | E/Infrastructure/SessionExpiryWebAppFixture.cs | E/Tests/Infrastructure/SessionExpiryFixtureConfigurationTests.cs | eindeutig; E | E3-06 |
| E/Infrastructure/SessionExpiryWebAppFixture.cs | Hilfe/Konfiguration; 0/0 | Testhilfe/Host: SessionExpiryWebAppFixture, ApiObservation, SessionExpiryCollection | = | eindeutig; B | Restbestand |
| E/Tests/Accounts/AccountCardUxPlaywrightTests.cs | E2E; 9/9 | Ablauf Accounts: Web/Components/Pages/Account*; Web/ViewModels/Accounts/ | = | eindeutig; B | Restbestand |
| E/Tests/Accounts/AccountPostingRulesPlaywrightTests.cs | E2E; 9/9 | Ablauf Accounts: Web/Components/Pages/Account*; Web/ViewModels/Accounts/ | = | eindeutig; B | Restbestand |
| E/Tests/Accounts/AccountsOverviewStatisticsPlaywrightTests.cs | E2E; 14/16 | Ablauf Accounts: Web/Components/Pages/Account*; Web/ViewModels/Accounts/ | = | eindeutig; B | Restbestand |
| E/Tests/Accounts/CollectionAccountPlaywrightTests.cs | E2E; 3/3 | Ablauf Accounts: Web/Components/Pages/Account*; Web/ViewModels/Accounts/ | = | eindeutig; B | Restbestand |
| E/Tests/Attachments/AttachmentDownloadPlaywrightTests.cs | E2E; 2/2 | Ablauf Attachments: Web/Controllers/AttachmentsController.cs; Web/Components/Pages/*Attachment* | = | eindeutig; B | Restbestand |
| E/Tests/Auth/AuthenticationFlowPlaywrightTests.cs | E2E; 8/11 | Ablauf Auth: Web/Components/Pages/Login*; Web/Infrastructure/; Web/Services/Auth* | = | eindeutig; B | Restbestand |
| E/Tests/Auth/ChangePasswordWellKnownPlaywrightTests.cs | E2E; 4/4 | Ablauf Auth: Web/Components/Pages/Login*; Web/Infrastructure/; Web/Services/Auth* | = | eindeutig; B | Restbestand |
| E/Tests/Auth/HandoffDiagnosticsProbe.cs | E2E; 1/1 | Ablauf Auth: Web/Components/Pages/Login*; Web/Infrastructure/; Web/Services/Auth* | = | eindeutig; B | Restbestand |
| E/Tests/Auth/LoginHandoffHairpinPlaywrightTests.cs | E2E; 1/1 | Ablauf Auth: Web/Components/Pages/Login*; Web/Infrastructure/; Web/Services/Auth* | = | eindeutig; B | Restbestand |
| E/Tests/Auth/LoginHandoffPathBasePlaywrightTests.cs | E2E; 1/1 | Ablauf Auth: Web/Components/Pages/Login*; Web/Infrastructure/; Web/Services/Auth* | = | eindeutig; B | Restbestand |
| E/Tests/Auth/LoginHandoffPlaywrightTests.cs | E2E; 1/1 | Ablauf Auth: Web/Components/Pages/Login*; Web/Infrastructure/; Web/Services/Auth* | = | eindeutig; B | Restbestand |
| E/Tests/Auth/LoginHandoffReverseProxyPlaywrightTests.cs | E2E; 2/2 | Ablauf Auth: Web/Components/Pages/Login*; Web/Infrastructure/; Web/Services/Auth* | = | eindeutig; B | Restbestand |
| E/Tests/Auth/LoginRateLimitingPlaywrightTests.cs | E2E; 1/1 | Ablauf Auth: Web/Components/Pages/Login*; Web/Infrastructure/; Web/Services/Auth* | = | eindeutig; B | Restbestand |
| E/Tests/Auth/RegistrationGatePlaywrightTests.cs | E2E; 2/2 | Ablauf Auth: Web/Components/Pages/Login*; Web/Infrastructure/; Web/Services/Auth* | = | eindeutig; B | Restbestand |
| E/Tests/Auth/SessionExpiryPlaywrightTests.cs | E2E; 5/5 | Ablauf Auth: Web/Components/Pages/Login*; Web/Infrastructure/; Web/Services/Auth* | = | eindeutig; B | Restbestand |
| E/Tests/Budget/BudgetAnalysisNavigationPlaywrightTests.cs | E2E; 2/2 | Ablauf Budget: Web/Components/Pages/Budget*; Web/ViewModels/Budget/ | = | eindeutig; B | Restbestand |
| E/Tests/Budget/BudgetChartLabelsPlaywrightTests.cs | E2E; 1/1 | Ablauf Budget: Web/Components/Pages/Budget*; Web/ViewModels/Budget/ | = | eindeutig; B | Restbestand |
| E/Tests/Budget/BudgetReportBackNavigationPlaywrightTests.cs | E2E; 2/2 | Ablauf Budget: Web/Components/Pages/Budget*; Web/ViewModels/Budget/ | = | eindeutig; B | Restbestand |
| E/Tests/Budget/BudgetReportDemoDataE2ETests.cs | E2E; 1/1 | Ablauf Budget: Web/Components/Pages/Budget*; Web/ViewModels/Budget/ | = | eindeutig; B | Restbestand |
| E/Tests/Budget/NewActionGuardsPlaywrightTests.cs | E2E; 4/4 | Ablauf Budget: Web/Components/Pages/Budget*; Web/ViewModels/Budget/ | = | eindeutig; B | Restbestand |
| E/Tests/Cards/CardResetPlaywrightTests.cs | E2E; 4/4 | Ablauf Cards: Web/Components/Pages/*Card*; Web/ViewModels/ | = | eindeutig; B | Restbestand |
| E/Tests/Cards/McpAccessCardPendingPlaywrightTests.cs | E2E; 7/7 | Ablauf Cards: Web/Components/Pages/*Card*; Web/ViewModels/ | = | eindeutig; B | Restbestand |
| E/Tests/Cards/SecurityCategoryCardSymbolPlaywrightTests.cs | E2E; 2/2 | Ablauf Cards: Web/Components/Pages/*Card*; Web/ViewModels/ | = | eindeutig; B | Restbestand |
| E/Tests/Confirmation/ConfirmationDialogE2ETests.cs | E2E; 4/4 | Ablauf Confirmation: Web/Services/ConfirmationService.cs; Web/Components/Shared/ConfirmationDialogHost.razor | = | eindeutig; B | Restbestand |
| E/Tests/Csp/CspHardeningPlaywrightTests.cs | E2E; 10/12 | Ablauf Csp: Web/Program.cs; Web/Components/App.razor; Web/Components/Shared/ReconnectModal.razor | = | eindeutig; B | Restbestand |
| E/Tests/Csp/CspProductionReexecutionPlaywrightTests.cs | E2E; 1/1 | Ablauf Csp: Web/Program.cs; Web/Components/App.razor; Web/Components/Shared/ReconnectModal.razor | = | eindeutig; B | Restbestand |
| E/Tests/Csp/ReconnectModalPlaywrightTests.cs | E2E; 2/4 | Ablauf Csp: Web/Program.cs; Web/Components/App.razor; Web/Components/Shared/ReconnectModal.razor | = | eindeutig; B | Restbestand |
| E/Tests/Help/HelpPagePlaywrightTests.cs | E2E; 5/5 | Ablauf Help: Web/Components/Pages/Help*; Web/Controllers/HelpController.cs | = | eindeutig; B | Restbestand |
| E/Tests/Help/HelpSearchPlaywrightTests.cs | E2E; 13/13 | Ablauf Help: Web/Components/Pages/Help*; Web/Controllers/HelpController.cs | = | eindeutig; B | Restbestand |
| E/Tests/Home/KpiLocalStorageE2ETests.cs | E2E; 2/2 | Ablauf Home: Web/Components/Pages/Home.razor; Web/ViewModels/HomeViewModel.cs | = | eindeutig; B | Restbestand |
| E/Tests/Import/CollectionAccountImportPlaywrightTests.cs | E2E; 4/4 | Ablauf Import: Web/Components/Pages/; Infrastructure/Statements/ (Import-Kette) | = | eindeutig; B | Restbestand |
| E/Tests/Import/HomeMassImportPlaywrightTests.cs | E2E; 5/5 | Ablauf Import: Web/Components/Pages/; Infrastructure/Statements/ (Import-Kette) | = | eindeutig; B | Restbestand |
| E/Tests/Import/SparkasseCamtZipImportPlaywrightTests.cs | E2E; 3/3 | Ablauf Import: Web/Components/Pages/; Infrastructure/Statements/ (Import-Kette) | = | eindeutig; B | Restbestand |
| E/Tests/Import/SparkasseCsvImportPlaywrightTests.cs | E2E; 4/4 | Ablauf Import: Web/Components/Pages/; Infrastructure/Statements/ (Import-Kette) | = | eindeutig; B | Restbestand |
| E/Tests/Import/SparkasseMt940ImportPlaywrightTests.cs | E2E; 3/3 | Ablauf Import: Web/Components/Pages/; Infrastructure/Statements/ (Import-Kette) | = | eindeutig; B | Restbestand |
| E/Tests/Infrastructure/BlazorServerSyncPlaywrightTests.cs | E2E; 6/6 | Ablauf Infrastructure: E/Helpers/BlazorServerSync.cs; E/Infrastructure/PlaywrightWebAppFixture.cs | = | eindeutig; B | Restbestand |
| E/Tests/Lists/ListFilterPlaywrightTests.cs | E2E; 4/4 | Ablauf Lists: Web/Components/Pages/GenericListPage.razor; Web/ViewModels/ | = | eindeutig; B | Restbestand |
| E/Tests/Lists/ListTableLayoutPlaywrightTests.cs | E2E; 5/5 | Ablauf Lists: Web/Components/Pages/GenericListPage.razor; Web/ViewModels/ | = | eindeutig; B | Restbestand |
| E/Tests/Lists/ListViewRibbonPlaywrightTests.cs | E2E; 1/1 | Ablauf Lists: Web/Components/Pages/GenericListPage.razor; Web/ViewModels/ | = | eindeutig; B | Restbestand |
| E/Tests/Navigation/AccountsBackNavigationPlaywrightTests.cs | E2E; 2/2 | Ablauf Navigation: Web/Components/Pages/GenericCardPage.razor; Web/Components/Layout/; Web/ViewModels/ | = | eindeutig; B | Restbestand |
| E/Tests/Navigation/BudgetPurposeCardLinkedActionsPlaywrightTests.cs | E2E; 1/1 | Ablauf Navigation: Web/Components/Pages/GenericCardPage.razor; Web/Components/Layout/; Web/ViewModels/ | = | eindeutig; B | Restbestand |
| E/Tests/Navigation/CardBackNavigationPlaywrightTests.cs | E2E; 3/3 | Ablauf Navigation: Web/Components/Pages/GenericCardPage.razor; Web/Components/Layout/; Web/ViewModels/ | = | eindeutig; B | Restbestand |
| E/Tests/Navigation/LinkedActionsEffectiveValuePlaywrightTests.cs | E2E; 3/3 | Ablauf Navigation: Web/Components/Pages/GenericCardPage.razor; Web/Components/Layout/; Web/ViewModels/ | = | eindeutig; B | Restbestand |
| E/Tests/Navigation/ListNavigationPlaywrightTests.cs | E2E; 9/9 | Ablauf Navigation: Web/Components/Pages/GenericCardPage.razor; Web/Components/Layout/; Web/ViewModels/ | = | eindeutig; B | Restbestand |
| E/Tests/Navigation/ListPageContentPanelPlaywrightTests.cs | E2E; 1/1 | Ablauf Navigation: Web/Components/Pages/GenericCardPage.razor; Web/Components/Layout/; Web/ViewModels/ | = | eindeutig; B | Restbestand |
| E/Tests/Navigation/LoadingBarPlaywrightTests.cs | E2E; 8/8 | Ablauf Navigation: Web/Components/Pages/GenericCardPage.razor; Web/Components/Layout/; Web/ViewModels/ | = | eindeutig; B | Restbestand |
| E/Tests/Navigation/PathBaseSmokePlaywrightTests.cs | E2E; 5/5 | Ablauf Navigation: Web/Components/Pages/GenericCardPage.razor; Web/Components/Layout/; Web/ViewModels/ | = | eindeutig; B | Restbestand |
| E/Tests/Navigation/PostingsCardLinkedActionsPlaywrightTests.cs | E2E; 5/5 | Ablauf Navigation: Web/Components/Pages/GenericCardPage.razor; Web/Components/Layout/; Web/ViewModels/ | = | eindeutig; B | Restbestand |
| E/Tests/Navigation/RibbonGroupOrderPlaywrightTests.cs | E2E; 8/8 | Ablauf Navigation: Web/Components/Pages/GenericCardPage.razor; Web/Components/Layout/; Web/ViewModels/ | = | eindeutig; B | Restbestand |
| E/Tests/Navigation/SecurityCardLinkedActionsPlaywrightTests.cs | E2E; 3/3 | Ablauf Navigation: Web/Components/Pages/GenericCardPage.razor; Web/Components/Layout/; Web/ViewModels/ | = | eindeutig; B | Restbestand |
