# Issue #712 – Inventur FinanceManager.Tests.E2E (2/2)

Basis: staging c89a260a6aa83ea129e03ea2c34f3ae2bfd0a69d, nach #714 und #716. Keine Migration freigegeben oder ausgeführt.

U/ = FinanceManager.Tests/, I/ = FinanceManager.Tests.Integration/, E/ = FinanceManager.Tests.E2E/. Produktivpfade ohne FinanceManager.-Präfix sind die gleichnamigen Rootprojekte. `=` bedeutet aktueller Pfad bleibt. Methoden zählt Fact/Theory-Deklarationen, Fälle zählt die tatsächlich entdeckten Testfälle (einschließlich Datenzeilen); 0 bei Hilfen. Zielpfade außerhalb der Pakete sind Kandidaten, keine Freigabe. Eindeutig bezieht sich bei Ablauf-/Querschnittstests auf die Bereichsverantwortung, nicht auf genau eine Klasse. Unklar bleibt ausdrücklich unverändert.

Begründungscodes: B = Bereich/Hilfe bereits passend, belassen; H = gemeinsame Integrationstest-Infrastruktur; I = fachlicher HTTP-/Host-Ablauf; E = Test im Infrastrukturcode; Q = expliziter Querschnittsguard; P = partieller Produktivtyp; M = manuell geprüfte Primärverantwortung; U = mehrdeutiger/noch nicht belastbar zugeordneter Bestand. Ohne Code: längster im Testinhalt verwendeter Typ-Präfix des Dateinamens; rein statischer Zuordnungsvorschlag, vor einem späteren Paket inhaltlich zu bestätigen. Alle Gründe, Namespaces, produktiven usings, deklarierten Typen und Pfadabhängigkeitsmarker stehen zusätzlich zeilenweise in inventory.csv.

| Aktueller Pfad | Art; Methoden/Fälle | Primäre Quelle bzw. belegte Kandidaten | Ziel | Sicherheit; Grund | Paket |
|---|---|---|---|---|---|
| E/Tests/Portfolio/PortfolioAnalysisReportE2ETests.cs | E2E; 12/12 | Ablauf Portfolio: Web/ViewModels/Portfolio/; Web/Components/Pages/*Portfolio* | = | eindeutig; B | Restbestand |
| E/Tests/Postings/PostingReversalPlaywrightTests.cs | E2E; 7/7 | Ablauf Postings: Web/Controllers/PostingsController.cs; Web/ViewModels/Postings/ | = | eindeutig; B | Restbestand |
| E/Tests/ProfileSettings/ProfileSettingsLanguageTests.cs | E2E; 5/5 | Ablauf ProfileSettings: Web/ViewModels/Setup/; Web/Services/ (Sprache/JWT) | = | eindeutig; B | Restbestand |
| E/Tests/Reports/ReportBankPostingTypeFilterPlaywrightTests.cs | E2E; 3/3 | Ablauf Reports: Web/ViewModels/Reports/; Web/Components/Pages/Report* | = | eindeutig; B | Restbestand |
| E/Tests/Reports/ReportPostingsOverlayPlaywrightTests.cs | E2E; 3/3 | Ablauf Reports: Web/ViewModels/Reports/; Web/Components/Pages/Report* | = | eindeutig; B | Restbestand |
| E/Tests/Reports/ReportProjectionPlaywrightTests.cs | E2E; 6/6 | Ablauf Reports: Web/ViewModels/Reports/; Web/Components/Pages/Report* | = | eindeutig; B | Restbestand |
| E/Tests/Reports/ReportSuppressedExpectationPlaywrightTests.cs | E2E; 3/3 | Ablauf Reports: Web/ViewModels/Reports/; Web/Components/Pages/Report* | = | eindeutig; B | Restbestand |
| E/Tests/Reports/ReportTextFilterPlaywrightTests.cs | E2E; 3/3 | Ablauf Reports: Web/ViewModels/Reports/; Web/Components/Pages/Report* | = | eindeutig; B | Restbestand |
| E/Tests/Reports/ReportingFlowPlaywrightTests.cs | E2E; 3/3 | Ablauf Reports: Web/ViewModels/Reports/; Web/Components/Pages/Report* | = | eindeutig; B | Restbestand |
| E/Tests/Securities/SecurityTrendReversalE2ETests.cs | E2E; 3/3 | Ablauf Securities: Web/ViewModels/Securities/; Infrastructure/Securities/ | = | eindeutig; B | Restbestand |
| E/Tests/Setup/SecurityTxtSetupPlaywrightTests.cs | E2E; 4/4 | Ablauf Setup: Web/ViewModels/Setup/; Web/Components/Pages/Setup* | = | eindeutig; B | Restbestand |
| E/Tests/Setup/SetupBackupTabPlaywrightTests.cs | E2E; 1/1 | Ablauf Setup: Web/ViewModels/Setup/; Web/Components/Pages/Setup* | = | eindeutig; B | Restbestand |
| E/Tests/Setup/SetupDirtyDetectionPlaywrightTests.cs | E2E; 2/4 | Ablauf Setup: Web/ViewModels/Setup/; Web/Components/Pages/Setup* | = | eindeutig; B | Restbestand |
| E/Tests/Setup/UpdateSetupPlaywrightTests.cs | E2E; 3/3 | Ablauf Setup: Web/ViewModels/Setup/; Web/Components/Pages/Setup* | = | eindeutig; B | Restbestand |
| E/Tests/Setup/WellKnownSetupPlaywrightTests.cs | E2E; 2/2 | Ablauf Setup: Web/ViewModels/Setup/; Web/Components/Pages/Setup* | = | eindeutig; B | Restbestand |
| E/Tests/StatementDrafts/PreliminaryStatementDraftE2ETests.cs | E2E; 4/4 | Ablauf StatementDrafts: Web/ViewModels/StatementDrafts/; Web/Components/StatementDrafts/; Infrastructure/Statements/ | = | eindeutig; B | Restbestand |
| E/Tests/StatementDrafts/QuickEditSessionExpiryPlaywrightTests.cs | E2E; 3/4 | Ablauf StatementDrafts: Web/ViewModels/StatementDrafts/; Web/Components/StatementDrafts/; Infrastructure/Statements/ | = | eindeutig; B | Restbestand |
| E/Tests/StatementDrafts/StatementDraftContactAmbiguityPlaywrightTests.cs | E2E; 7/7 | Ablauf StatementDrafts: Web/ViewModels/StatementDrafts/; Web/Components/StatementDrafts/; Infrastructure/Statements/ | = | eindeutig; B | Restbestand |
| E/Tests/StatementDrafts/StatementDraftEntriesStatusColumnE2ETests.cs | E2E; 2/4 | Ablauf StatementDrafts: Web/ViewModels/StatementDrafts/; Web/Components/StatementDrafts/; Infrastructure/Statements/ | = | eindeutig; B | Restbestand |
| E/Tests/StatementDrafts/StatementDraftExportE2ETests.cs | E2E; 2/2 | Ablauf StatementDrafts: Web/ViewModels/StatementDrafts/; Web/Components/StatementDrafts/; Infrastructure/Statements/ | = | eindeutig; B | Restbestand |
| E/Tests/StatementDrafts/StatementDraftQuickEditValueTakeoverE2ETests.cs | E2E; 14/14 | Ablauf StatementDrafts: Web/ViewModels/StatementDrafts/; Web/Components/StatementDrafts/; Infrastructure/Statements/ | = | eindeutig; B | Restbestand |
| E/Tests/StatementDrafts/StatementDraftValidationLinkPathBasePlaywrightTests.cs | E2E; 1/1 | Ablauf StatementDrafts: Web/ViewModels/StatementDrafts/; Web/Components/StatementDrafts/; Infrastructure/Statements/ | = | eindeutig; B | Restbestand |
| E/Tests/StatementDrafts/StatementDraftValidationLinkRootPlaywrightTests.cs | E2E; 1/1 | Ablauf StatementDrafts: Web/ViewModels/StatementDrafts/; Web/Components/StatementDrafts/; Infrastructure/Statements/ | = | eindeutig; B | Restbestand |
| E/Tests/Version/VersionDisplayPlaywrightTests.cs | E2E; 1/1 | Ablauf Version: Web/Components/Pages/Login*; Web/Services/ (Versionsanzeige) | = | eindeutig; B | Restbestand |
