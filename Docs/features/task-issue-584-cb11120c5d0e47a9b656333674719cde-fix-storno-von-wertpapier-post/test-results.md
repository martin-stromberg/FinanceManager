# Test-Ergebnisse

Unabhängige Verifikation durch den Tests-Schritt des Lifecycles, 2026-12-17 (vierter Lauf), Branch `task/issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post` (Arbeitsstand = Planungscommit `60e093e2` + uncommittete Implementierung inkl. `Interlocked`-Reentrancy-Sperre in `PostingsCardViewModel.ReverseAsync`, viewportweitem Dialog-Hosting in `CardPage.razor` und der gehärteten Blazor-/Listen-Wartelogik in `BlazorServerSync.cs`/`ListPageGateway.cs`). `git diff 60e093e2` betrifft produktiv nur `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`, `FinanceManager.Web/Components/Pages/CardPage.razor`, die drei `Pages*.resx`-Dateien und `AGENT.md`; übrige Änderungen sind Tests/Dokumentation.

## Ergebnis

**Status:** Keine Fehler

Alle Suiten sind vollständig grün: Unit/bUnit **3505/3505**, Integration **249/249**, E2E-Gesamtsuite **312/312**, Node-Skripttests **78/78**. Die E2E-Gesamtsuite lief 33 min 46 s ohne einen einzigen Fehlschlag und enthält sowohl alle vier geplanten Posting-Reversal-E2E-Tests als auch alle fünf `ListTableLayoutPlaywrightTests`, die in früheren Verifikationsrunden nichtdeterministisch gefehlschlagen waren. Die reale Browser-Abnahme mit DB-Gegenproben umfasst **6/6** Szenarien.

## E2E-Abdeckung

| Szenario | Test / Testklasse | Ergebnis |
|----------|-------------------|----------|
| Bestätigen-Happy-Path inkl. Dialoggeometrie (BoundingBox), viewportweiter Modalität und DB-Gegenprobe | `PostingReversalPlaywrightTests.ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates` | Bestanden |
| Abbrechen-Pfad zustandsneutral | `PostingReversalPlaywrightTests.ReverseSecurityPosting_ConfirmationCancel_KeepsGroupUnchanged` | Bestanden |
| Deaktivierte Option `ShowConfirmations == false` ohne Dialog | `PostingReversalPlaywrightTests.ReverseSecurityPosting_ConfirmationsDisabled_ExecutesWithoutDialog` | Bestanden |
| Serverseitige Ablehnung nach Bestätigung ohne Teilstornierung | `PostingReversalPlaywrightTests.ReverseUngroupedSavingsPlanActualReport_ShowsValidationErrorWithoutPartialReversal` | Bestanden |
| Alternative Abbruchwege (Schließen/Backdrop) | generisch durch den zentralen Bestätigungsdialog abgesichert; laut `plan-check.md` nicht als eigener automatisierter E2E-Test erforderlich | Nicht erforderlich mit Begründung |
| Unterbrechung bei offenem Dialog | laut `plan-check.md` nicht als automatisierter E2E-Test erforderlich (kein fortsetzbarer Prozess); zusätzlich real über Browser-Reload abgenommen | Bestanden (Abnahme) |
| Deaktivierte Aktion bei stornierten/Storno-Buchungen | Bestands-Unit-Tests `GetRibbonRegisters_ReverseAction_ShouldBeDisabled_WhenPostingIsReversed` / `..._WhenPostingIsReversal`; zusätzlich real abgenommen | Bestanden |
| Überlappende Ribbon-Aufrufe/Reentrancy | `ReverseAsync_OverlappingRibbonCallbacks_WithConfirmation_CreatesSingleConfirmationAndBothComplete` und `ReverseAsync_OverlappingRibbonCallbacks_WhenConfirmationsDisabled_CallsReverseApiOnceAndBothComplete` (`PostingsCardViewModelReversalTests.cs`:365, `:434`) | Bestanden |

Alle vier Pflicht-E2E-Szenarien existieren, wurden zweimal ausgeführt (gezielter Lauf: **4/4** in 21 s 836 ms; innerhalb der E2E-Gesamtsuite erneut bestanden) und sind grün.

## Reale End-to-End-Abnahme

Die `PlaywrightWebAppFixture` startet die reale Anwendung `FinanceManager.Web` als eigenen Server-Prozess gegen eine reale SQLite-Datenbank und steuert sie über einen echten Chromium-Browser — kein Mock, kein simulierter Host. Die Akzeptanzszenarien wurden dadurch real vom Nutzerklick (`#Reverse`-Ribbon) über den modalen Dialog bis zur sichtbaren und persistierten Wirkung durchgespielt; die Datenbank-Gegenproben (keine Storno-Marker, solange der Dialog wartet; vollständige Gruppen-Gegenbuchungen nach Bestätigung) sind in den Testfluss eingebettet.

Zusätzlich zu den vier automatisierten Pflichtszenarien wurde eine reale Abnahme über einen temporären Acceptance-Harness außerhalb des Repos durchgeführt. Der Harness verwendet dieselbe `PlaywrightWebAppFixture` mit realem Server-Prozess, realer SQLite-Datenbank und echtem Chromium, registriert pro Szenario einen frischen Benutzer, seedet reale Datensätze und prüft die Endzustände direkt in der Datenbank. Damit wurden auch die Szenarien 5 und 6 real im Browser durchgespielt statt nur design-/unitseitig begründet. Der Lauf endete mit `ACCEPTANCE-HARNESS: all scenarios completed`; alle sechs Szenarien waren erfolgreich.

| Szenario | Durchgeführt über | Ergebnis |
|----------|-------------------|----------|
| 1 — Happy Path mit Bestätigung: `#Reverse`-Klick → lokalisierter viewportweit modaler Dialog → Bestätigen → Navigation zur Storno-Buchung, Originale storniert, Gegenbuchungen persistiert | Real gestartete Anwendung, Browser-Session, DB-Gegenprobe, Screenshots `posting-reversal-confirmation-dialog.png` / `posting-reversal-confirmed-card.png` | Bestanden |
| 2 — Abbrechen zustandsneutral: Dialog abbrechen → URL/Karte unverändert, keine Storno-Marker, keine Gegenbuchungen in der DB | Real gestartete Anwendung, Browser-Session, DB-Gegenprobe, Screenshot `posting-reversal-cancelled-card.png` | Bestanden |
| 3 — Deaktivierte Bestätigungen: `ShowConfirmations == false` persistiert → kein `.confirm-dialog` im DOM, direkte Stornierung mit Navigation zur Gegenbuchung, alle 4 Gruppenbuchungen storniert, 4 positive Gegenbuchungen persistiert | Real gestartete Anwendung, Harness-Browser-Session mit vorab per SQLite persistierter Benutzeroption, DB-Gegenprobe, Screenshot `posting-reversal-confirmations-disabled-result.png` | Bestanden |
| 4 — Serverseitige Ablehnung nach Bestätigung: Fehlermeldung sichtbar, keine Teilstornierung, Nutzer bleibt auf der Originalkarte | Real gestartete Anwendung, Harness-Browser-Session, DB-Gegenprobe (weder `IsReversed` noch irgendeine Gegenbuchung persistiert), Screenshot `posting-reversal-validation-error.png` | Bestanden |
| 5 — Unterbrechung bei offenem Dialog: Browser-Reload bei geöffnetem Bestätigungsdialog → nach Reload keine Dialog-Reste, Nutzer auf der Originalkarte, Gruppe vollständig unverändert (4 Originale nicht storniert, 0 Gegenbuchungen) | Real gestartete Anwendung, Harness-Browser-Session mit echtem `page.ReloadAsync()`, DB-Gegenprobe, Screenshot `posting-reversal-interrupted-unchanged-card.png` | Bestanden |
| 6 — Bereits stornierte Buchung: Ribbon-Aktion `Stornieren` sichtbar, aber deaktiviert; kein Dialog und keine weitere Mutation möglich | Real gestartete Anwendung, Harness-Browser-Session, DOM-Gegenprobe `disabled`, Screenshot `posting-reversal-action-disabled.png` | Bestanden |

## Sichtprüfung der Abnahme-Screenshots

Jeder der folgenden sieben aktuellen Screenshots (erzeugt 12:02 während des erfolgreichen Harness-Laufs, 1280×720) wurde einzeln visuell geöffnet und geprüft.

| Datei | Szenario/Aussage | Sichtprüfung |
|-------|------------------|--------------|
| `posting-reversal-confirmation-dialog.png` | 1 — geöffneter Bestätigungsdialog | Unauffällig — der Hintergrund ist über den gesamten Viewport abgedunkelt, der Dialog sitzt zentral und vollständig im sichtbaren Bereich; Titel „Stornierung bestätigen“, vollständiger mehrzeiliger Warnhinweis ohne abgeschnittenen Text, `Abbrechen`/`Bestätigen` und Schließen-`×` klar erkennbar. |
| `posting-reversal-confirmed-card.png` | 1 — Zielbuchung nach Bestätigung | Unauffällig — Storno-Buchung mit positivem Betrag `1.000,00`, Datum/Valuta `01.05.2025`, Art `Security-Buy` und Verwendungszweck `REVERSAL: ETF Kauf` vollständig sichtbar; keine Fehlermeldung, keine Layout-Defekte, Ribbon einschließlich deaktiviert wirkender Storno-Aktion gerendert. |
| `posting-reversal-cancelled-card.png` | 2 — Zustand nach Abbruch | Unauffällig — Originalkarte `ETF Kauf` mit `-1.000,00` vollständig und unverändert, kein Dialog, keine Fehlermeldung, kein Layout-Überlauf; `Stornieren` ist wieder aktiv dargestellt. |
| `posting-reversal-confirmations-disabled-result.png` | 3 — Ergebnis ohne Dialog | Unauffällig — direkte Navigation zur Storno-Buchung `REVERSAL: ETF Kauf` mit positivem Betrag, kein Dialog sichtbar (zusätzlich DOM-Gegenprobe im Harness), keine Fehlermeldung, keine Layout-Defekte. |
| `posting-reversal-validation-error.png` | 4 — Serverseitige Ablehnung | Layout unauffällig — rote Fehlermeldung oberhalb der vollständig gerenderten Originalkarte `Istmeldung` (`SavingsPlan`), Dialog geschlossen, kein Layout-Bruch. Der sichtbare Wortlaut ist der technische englische Serverfehler (`Bad Request: Cannot reverse posting ... no bank posting ...`); er ist vollständig lesbar und bricht die Karte nicht. |
| `posting-reversal-interrupted-unchanged-card.png` | 5 — Zustand nach Browser-Reload bei offenem Dialog | Unauffällig — Originalkarte `ETF Kauf` mit `-1.000,00` nach Reload vollständig und unverändert, keinerlei Dialog-Reste, keine Fehlermeldung. |
| `posting-reversal-action-disabled.png` | 6 — bereits stornierte Buchung | Unauffällig — Originalkarte `Bereits storniert` mit `-1.000,00` vollständig; die Ribbon-Aktion `Stornieren` ist gerendert, aber visuell abgeschwächt/deaktiviert dargestellt (DOM-Gegenprobe: `disabled`-Attribut gesetzt). |

## Zusammenfassung

- Gesamt (Unit/bUnit + Integration + E2E + Node): **4144**
- Bestanden: **4144**
- Fehlgeschlagen: **0**
- Übersprungen: **0**

Der gezielte Posting-Reversal-Lauf ist in der E2E-Gesamtsuite enthalten und wird nicht doppelt gezählt; die Harness-Szenarien sind reale Abnahmeausführungen außerhalb der gezählten Testassemblys.

Einzelläufe:

| Lauf | Ergebnis |
|------|----------|
| `dotnet build FinanceManager.sln --no-restore` vor den Tests | 0 Fehler (47 bestehende Analyzer-/Paketwarnungen) |
| `FinanceManager.Tests` (Unit/bUnit, mit Coverage) | **3505/3505 bestanden** (55 s 713 ms) |
| `FinanceManager.Tests.Integration` (mit Coverage) | **249/249 bestanden** (6 min 42 s 811 ms) |
| `FinanceManager.Tests.E2E` gezielt `PostingReversalPlaywrightTests` | **4/4 bestanden** (21 s 836 ms) |
| `FinanceManager.Tests.E2E` Gesamtsuite | **312/312 bestanden** (33 min 46 s 245 ms) |
| Node-Skripttests (`npm run test:release-version`) | **78/78 bestanden** (2,34 s) |
| Nachbereitender Build der Projektmappe und des Harness | 0 Fehler (nur bestehende Analyzer-/Paketwarnungen) |
| Acceptance-Harness (reale Abnahme, 6 Szenarien, realer Server + Browser + SQLite) | **6/6 Szenarien bestanden** |

Alle relevanten neuen Unit-Tests existieren und sind grün: `ReverseAsync_CancelledConfirmation_DoesNotCallReverseApi`, `ReverseAsync_ConfirmedConfirmation_CallsReverseApiAndNavigates`, `ReverseAsync_ConfirmationsDisabled_ExecutesImmediatelyWithoutPendingRequest`, `ReverseAsync_WhenPostingIsNotLoaded_DoesNotRequestConfirmation`, die beiden neuen Overlapping-/Reentrancy-Tests (`PostingsCardViewModelReversalTests.cs`:365 und `:434`), `ConfirmDialog_RendersReversePostingRequest_WithWarningSeverity` und `ReversePostingConfirmationResources_Exist_DeAndEn`.

Bewertung der früheren ListTableLayout-Flakes im Kontext von `git diff 60e093e2`: In dieser Gesamtsuite traten keine Fehlschläge auf — alle fünf `ListTableLayoutPlaywrightTests` sind grün. Die Ursachenhärtung ist im Diff enthalten: `BlazorServerSync.WaitForBlazorInteractivityAsync` wartet auf das Verschwinden der Prerender-Marker (`BlazorServerSync.cs`:49-79); `ListPageGateway.OpenAccountsAsync` und `OpenAccountsExpectingEmptyAsync` nutzen dieselbe stabilisierte interaktive Listenwarte (`ListPageGateway.cs`:26-45, `:236-251`); die Posting-Reversal-Tests warten vor `#Reverse` auf die interaktive, stabile `.card-view` (`PostingReversalPlaywrightTests.cs`:357-360, `:477-503`). Ein einzelner grüner Gesamtlauf beweist keine vollständige Flake-Beseitigung, ist aber mit der gehärteten Ursachenbehebung konsistent.

Ressourcen-Gleichstand geprüft: `Pages.de.resx`, `Pages.en.resx` und `Pages.resx` enthalten jeweils 1508 Keys ohne Duplikate und mit identischer Key-Menge (Symmetrie-Diff 0). `Confirmation_ReversePosting_Title` und `Confirmation_ReversePosting_Message` sind in allen drei Dateien vorhanden (`Pages*.resx`:3069-3070). Die neue Projektregel zur zentralen Bestätigung hochwirksamer Aktionen steht im Diff von `AGENT.md`. Der projektweite Guard `RazorRootAbsolutePathTests` ist Bestandteil der grünen Unit-Suite.

## Testabdeckung

**Abdeckung:** Der ReportGenerator-MultiReport aus den beiden Cobertura-Dateien meldet **70,9 % Zeilenabdeckung** (218.362/307.723 coverable lines; Branch Coverage 56,0 %; `TestResults/run-tests-independent/coverage-report/Summary.txt`). Dieser Vergleichswert enthält auch die instrumentierte Testassembly `FinanceManager.Tests`. Eine dateibasiert gemergte Auswertung derselben Cobertura-Daten mit Testassembly ergibt 71,5 % (214.282/299.823); **ohne Testassemblys beträgt die Produktivabdeckung 89,1 %** (214.251/240.547 coverable lines). ReportGenerator zählt Line-Entities etwas anders als der dateibasierte Max-Merge (daher 70,9 % vs. 71,5 % bei gleichen Eingabedaten); der große Sprung auf 89,1 % entsteht zusätzlich durch das Aussortieren des instrumentierten Testcodes aus der Produktivsicht. E2E-Tests sind nicht coverage-instrumentiert; rein browserseitig ausgeführte Razor-/Controller-Pfade erscheinen daher schlechter abgedeckt, als sie real durch E2E-Tests ausgeübt werden. Detailartefakt: `TestResults/run-tests-independent/coverage-analysis.txt`.

| Datei | Abdeckung |
|-------|-----------|
| `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs` (geänderte Produktivdatei) | 74,2 % (95/128) — die geänderten Storno-/Bestätigungs-/Reentrancy-Pfade sind durch die dedizierten neuen Tests abgedeckt |
| `FinanceManager.Web/Services/ConfirmationService.cs` | 87,1 % (88/101) |
| `FinanceManager.Web/Components/Shared/ConfirmDialog.razor` | 84,0 % (21/25) |
| `FinanceManager.Web/Components/Shared/ConfirmationDialogHost.razor` | 100,0 % (12/12) |
| `FinanceManager.Infrastructure/Postings/PostingReversalService.cs` (unverändert) | 93,3 % (334/358) |
| `FinanceManager.Web/Controllers/PostingsController.cs` (unverändert) | 31,9 % (88/276) |

## Fehlende Tests

Quelle: Coverage-Daten der Unit- und Integrationstests; E2E ist nicht instrumentiert. Testassembly-Dateien und `tools/` wurden aus den Produktivbefunden ausgenommen. Wie in den Vorläuferberichten werden für die Nullabdeckungsliste nur Dateien mit mindestens drei coverable lines gezählt; für die Nicht-Null-Liste unter 80 % nur Dateien mit mindestens zehn coverable lines, damit triviale Ein-Zeilen-DTOs die Befundlage nicht verzerren.

Die Auswertung enthält **69 Produktivdateien mit 0 % Zeilenabdeckung** (70 einschließlich `tools/`). Verteilung: `FinanceManager.Application` 2, `FinanceManager.Domain` 1, `FinanceManager.Infrastructure` 7, `FinanceManager.Shared` 13, `FinanceManager.Web` 46. Das ist ein pre-existing projektweiter Bestand, kein Befund dieser Änderung: Die geänderte zentrale Produktivdatei (`PostingsCardViewModel.cs`) besitzt dedizierte Testdateien; `CardPage.razor` und die geänderten Ressourcen werden durch die grünen E2E-/Ressourcentests ausgeübt. Für diese Anforderung entstehen keine ungetesteten neuen Produktivdateien.

<details>
<summary>Alle 69 Produktivdateien mit 0 % Zeilenabdeckung</summary>

- `FinanceManager.Application/Securities/ReturnAnalysis/IReturnAnalysisService.cs` — 0 % Abdeckung
- `FinanceManager.Application/Statements/Dtos/BatchUpdateDtos.cs` — 0 % Abdeckung
- `FinanceManager.Domain/ValueObject.cs` — 0 % Abdeckung
- `FinanceManager.Infrastructure/Auth/DemoDataService.cs` — 0 % Abdeckung
- `FinanceManager.Infrastructure/Mcp/McpSecurityOverviewService.cs` — 0 % Abdeckung
- `FinanceManager.Infrastructure/Migrations/20260719090000_ProtectAlphaVantageApiKeys.cs` — 0 % Abdeckung
- `FinanceManager.Infrastructure/Notifications/HolidayProviderResolver.cs` — 0 % Abdeckung
- `FinanceManager.Infrastructure/Notifications/InMemoryHolidayProvider.cs` — 0 % Abdeckung
- `FinanceManager.Infrastructure/Notifications/NagerDateHolidayProvider.cs` — 0 % Abdeckung
- `FinanceManager.Infrastructure/Statements/Parsers/DoubleToleranceComparer.cs` — 0 % Abdeckung
- `FinanceManager.Shared/ApiClient.Attachments.cs` — 0 % Abdeckung
- `FinanceManager.Shared/ApiClient.Mcp.cs` — 0 % Abdeckung
- `FinanceManager.Shared/ApiClient.McpApprovals.cs` — 0 % Abdeckung
- `FinanceManager.Shared/ApiClient.McpAudit.cs` — 0 % Abdeckung
- `FinanceManager.Shared/ApiClient.Portfolio.cs` — 0 % Abdeckung
- `FinanceManager.Shared/Dtos/Budget/ActualPostingDto.cs` — 0 % Abdeckung
- `FinanceManager.Shared/Dtos/Budget/ExpectedBudgetOccurrenceDto.cs` — 0 % Abdeckung
- `FinanceManager.Shared/Dtos/Mcp/McpSecurityOverviewDtos.cs` — 0 % Abdeckung
- `FinanceManager.Shared/Dtos/Postings/PostingExportDtos.cs` — 0 % Abdeckung
- `FinanceManager.Shared/Dtos/Statements/ImportSplitInfoDto.cs` — 0 % Abdeckung
- `FinanceManager.Shared/Dtos/Statements/StatementDraftBookingResultDto.cs` — 0 % Abdeckung
- `FinanceManager.Shared/Extensions/ExceptionExt.cs` — 0 % Abdeckung
- `FinanceManager.Shared/Extensions/StringExt.cs` — 0 % Abdeckung
- `FinanceManager.Web/Components/Pages/BudgetReportPostingOriginCell.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Pages/BudgetReportSettingsOverlay.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Pages/ContactDetail.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Pages/Legal.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Pages/Portfolio/PortfolioCashflowCard.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Pages/Portfolio/PortfolioRiskCard.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Pages/Securities/BenchmarkTab.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Pages/Securities/CashflowTab.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Pages/Securities/MetricsTab.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Pages/Securities/OverviewTab.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Pages/Securities/TimeSeriesTab.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Pages/Setup/SetupAttachmentCategoriesTab.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Pages/Setup/SetupMcpTab.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Pages/Setup/SetupSecurityTab.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Shared/AssignStatementOverlay.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Shared/ContactMergePanel.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Shared/LinkedIbansPanel.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Shared/MassBookingOptionsPanel.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Shared/McpAccessExtrasPanel.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Shared/McpApprovalsPanel.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Shared/McpSecurityOverviewPanel.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Shared/McpTokenDisplayPanel.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Shared/PostingRulesPanel.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Shared/SavingsPlanActualReportPanel.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Shared/SecurityPricesBackfillPanel.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Shared/SetPasswordOverlay.razor` — 0 % Abdeckung
- `FinanceManager.Web/Components/Shared/SetupPanel.razor` — 0 % Abdeckung
- `FinanceManager.Web/Controllers/StatementDraftEntriesController.cs` — 0 % Abdeckung
- `FinanceManager.Web/Infrastructure/Auth/NoOpAuthTokenProvider.cs` — 0 % Abdeckung
- `FinanceManager.Web/Services/AlphaVantage.cs` — 0 % Abdeckung
- `FinanceManager.Web/Services/AlphaVantagePriceProvider.cs` — 0 % Abdeckung
- `FinanceManager.Web/Services/MonthlyReminderScheduler.cs` — 0 % Abdeckung
- `FinanceManager.Web/Shared/QuickEdit/QuickEditTable.razor` — 0 % Abdeckung
- `FinanceManager.Web/ViewModels/Budget/BudgetCategoryCardViewModel.cs` — 0 % Abdeckung
- `FinanceManager.Web/ViewModels/Budget/BudgetCategoryListViewModel.cs` — 0 % Abdeckung
- `FinanceManager.Web/ViewModels/Budget/BudgetPurposeListItem.cs` — 0 % Abdeckung
- `FinanceManager.Web/ViewModels/Budget/BudgetRuleListItem.cs` — 0 % Abdeckung
- `FinanceManager.Web/ViewModels/Contacts/Groups/ContactGroupCardViewModel.cs` — 0 % Abdeckung
- `FinanceManager.Web/ViewModels/Mcp/McpApprovalCenterViewModel.cs` — 0 % Abdeckung
- `FinanceManager.Web/ViewModels/Mcp/McpSecurityOverviewViewModel.cs` — 0 % Abdeckung
- `FinanceManager.Web/ViewModels/Securities/ReturnAnalysis/SecurityPerformanceBenchmarkTabViewModel.cs` — 0 % Abdeckung
- `FinanceManager.Web/ViewModels/Securities/ReturnAnalysis/SecurityPerformanceCashflowTabViewModel.cs` — 0 % Abdeckung
- `FinanceManager.Web/ViewModels/Securities/ReturnAnalysis/SecurityPerformanceMetricsTabViewModel.cs` — 0 % Abdeckung
- `FinanceManager.Web/ViewModels/Securities/ReturnAnalysis/SecurityPerformanceOverviewTabViewModel.cs` — 0 % Abdeckung
- `FinanceManager.Web/ViewModels/Securities/ReturnAnalysis/SecurityPerformancePageViewModel.cs` — 0 % Abdeckung
- `FinanceManager.Web/ViewModels/Securities/ReturnAnalysis/SecurityPerformanceTimeSeriesTabViewModel.cs` — 0 % Abdeckung

</details>

Zusätzlich liegen **316 nicht-null-abgedeckte Produktivdateien mit mindestens zehn coverable lines unter 80 %** (Verteilung: `FinanceManager.Application` 3, `FinanceManager.Domain` 13, `FinanceManager.Infrastructure` 118, `FinanceManager.Shared` 15, `FinanceManager.Web` 167). Diese Liste ist projektweiter Bestand und stark durch nicht instrumentierte Razor-/Browserpfade geprägt; sie ist kein Rückschluss auf fehlende Tests dieser konkreten Änderung.

<details>
<summary>Alle 316 weiteren Produktivdateien unter 80 % Zeilenabdeckung</summary>

- `FinanceManager.Web/Components/Pages/ReportDashboard.razor` — 0.1 % (1/1048)
- `FinanceManager.Web/Components/Pages/BudgetReport.razor` — 0.4 % (1/241)
- `FinanceManager.Web/Components/Shared/ReturnSummaryWidget.razor` — 0.5 % (1/184)
- `FinanceManager.Web/Components/Shared/GoldenCrossWidget.razor` — 0.6 % (1/157)
- `FinanceManager.Web/Components/Pages/Register.razor` — 0.9 % (1/107)
- `FinanceManager.Web/Components/Shared/TrendReversalWidget.razor` — 1.1 % (1/90)
- `FinanceManager.Web/Components/Pages/Securities/SecurityPerformancePage.razor` — 1.4 % (1/73)
- `FinanceManager.Web/Components/Pages/Portfolio/PortfolioAnalysisReportPage.razor` — 1.5 % (1/68)
- `FinanceManager.Web/Components/Pages/ReportsHome.razor` — 1.7 % (1/60)
- `FinanceManager.Infrastructure/Attachments/AttachmentCategoryService.cs` — 2.3 % (1/43)
- `FinanceManager.Web/Components/Pages/ChangePassword.razor` — 2.4 % (1/41)
- `FinanceManager.Web/Services/BookingTaskExecutor.cs` — 5.6 % (7/126)
- `FinanceManager.Web/Components/AuthRedirect.razor` — 10.4 % (10/96)
- `FinanceManager.Infrastructure/Setup/AutoInitializationService.cs` — 10.9 % (42/386)
- `FinanceManager.Infrastructure/Statements/Files/PdfStatementFile.cs` — 15.2 % (30/198)
- `FinanceManager.Web/Services/GoldenCrossLocalizer.cs` — 16.0 % (4/25)
- `FinanceManager.Web/Services/TrendReversalLocalizer.cs` — 16.0 % (4/25)
- `FinanceManager.Web/Components/Pages/Home.razor` — 16.4 % (30/183)
- `FinanceManager.Web/Components/Shared/HomeNotifications.razor` — 16.5 % (13/79)
- `FinanceManager.Web/Components/Pages/ListPage.razor` — 17.6 % (34/193)
- `FinanceManager.Web/Mcp/Tools/FmConfigurationReadTool.cs` — 17.9 % (17/95)
- `FinanceManager.Web/Services/DemoDataTaskExecutor.cs` — 18.4 % (9/49)
- `FinanceManager.Web/ViewModels/ListViewModelFactory.cs` — 18.5 % (15/81)
- `FinanceManager.Web/ViewModels/ViewModelBase.cs` — 18.9 % (17/90)
- `FinanceManager.Shared/Extensions/DateExt.cs` — 19.0 % (4/21)
- `FinanceManager.Web/Controllers/McpAccessesController.cs` — 19.2 % (19/99)
- `FinanceManager.Web/Components/Shared/UploadStatus.razor` — 20.6 % (7/34)
- `FinanceManager.Web/Controllers/ContactCategoriesController.cs` — 21.0 % (22/105)
- `FinanceManager.Web/Services/Updates/UpdateServiceCatalog.cs` — 21.0 % (17/81)
- `FinanceManager.Infrastructure/Statements/Files/Sparkasse_PDF_StatementFile.cs` — 21.4 % (9/42)
- `FinanceManager.Web/Mcp/Tools/FmContactsLookupTool.cs` — 21.4 % (18/84)
- `FinanceManager.Web/Components/Shared/AttachmentsPanel.razor` — 22.7 % (74/326)
- `FinanceManager.Web/Components/Pages/Login.razor` — 22.8 % (13/57)
- `FinanceManager.Web/Services/ClassificationTaskExecutor.cs` — 23.3 % (7/30)
- `FinanceManager.Shared/ApiClient.ContactCategories.cs` — 25.0 % (10/40)
- `FinanceManager.Web/Components/Pages/Setup/SetupBackupTab.razor` — 25.2 % (32/127)
- `FinanceManager.Infrastructure/Notifications/NagerDateSubdivisionService.cs` — 25.6 % (10/39)
- `FinanceManager.Web/Extensions/NavigationManagerExtensions.cs` — 25.6 % (40/156)
- `FinanceManager.Infrastructure/Mcp/NullMcpAuditWriter.cs` — 25.9 % (7/27)
- `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntryCardViewModel.cs` — 26.9 % (258/959)
- `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftCardViewModel.cs` — 29.7 % (152/511)
- `FinanceManager.Web/Controllers/BudgetCategoriesController.cs` — 31.2 % (30/96)
- `FinanceManager.Web/Mcp/McpAnomalyTracker.cs` — 31.2 % (25/80)
- `FinanceManager.Web/Controllers/PostingsController.cs` — 31.9 % (88/276)
- `FinanceManager.Infrastructure/Statements/Parsers/ING_PDF_StatementFileParser.cs` — 34.0 % (108/318)
- `FinanceManager.Web/Controllers/AccountsController.cs` — 35.8 % (83/232)
- `FinanceManager.Shared/Dtos/Securities/GoldenCrossDto.cs` — 36.6 % (15/41)
- `FinanceManager.Web/ViewModels/Setup/SetupMcpViewModel.cs` — 37.4 % (52/139)
- `FinanceManager.Infrastructure/Data/Migrations/Identity/20251028184453_RemoveUserLockFields.cs` — 37.9 % (11/29)
- `FinanceManager.Infrastructure/Migrations/20250925171143_RemoveEntityGroup.cs` — 38.5 % (5/13)
- `FinanceManager.Infrastructure/Statements/Parsers/Sparkasse_PDF_StatementFileParser.cs` — 38.5 % (42/109)
- `FinanceManager.Domain/Mcp/McpAuditEntryChange.cs` — 38.6 % (17/44)
- `FinanceManager.Domain/Mcp/McpAccessApprovalGrant.cs` — 40.0 % (10/25)
- `FinanceManager.Infrastructure/Migrations/20251001061427_ReplaceOriginalFileWithAttachmentsInStatementDraft.cs` — 40.0 % (8/20)
- `FinanceManager.Web/Controllers/BudgetPurposesController.cs` — 40.4 % (38/94)
- `FinanceManager.Web/ViewModels/Budget/BudgetRuleCardViewModel.cs` — 41.1 % (162/394)
- `FinanceManager.Web/Mcp/McpStatementDraftGuards.cs` — 42.3 % (60/142)
- `FinanceManager.Web/Components/Shared/ReportKpiTile.razor` — 42.9 % (27/63)
- `FinanceManager.Web/Controllers/BudgetOverridesController.cs` — 43.2 % (38/88)
- `FinanceManager.Domain/Contacts/AliasName.cs` — 43.5 % (10/23)
- `FinanceManager.Domain/Mcp/McpAccessScope.cs` — 43.9 % (29/66)
- `FinanceManager.Web/Components/Shared/SecurityPriceImportPanel.razor` — 43.9 % (29/66)
- `FinanceManager.Shared/ApiClient.Notifications.cs` — 45.5 % (5/11)
- `FinanceManager.Web/Components/Pages/GenericCardPage.razor` — 46.1 % (303/657)
- `FinanceManager.Web/Extensions/StartupTaskExtensions.cs` — 46.2 % (60/130)
- `FinanceManager.Web/Controllers/ContactsController.cs` — 46.7 % (91/195)
- `FinanceManager.Web/Components/Shared/HomeKpiGrid.razor` — 47.6 % (273/574)
- `FinanceManager.Web/Services/SecurityPricesBackfillExecutor.cs` — 48.3 % (57/118)
- `FinanceManager.Web/Infrastructure/IpBlockMiddleware.cs` — 48.5 % (16/33)
- `FinanceManager.Web/Components/Pages/Setup/SetupProfileTab.razor` — 48.9 % (44/90)
- `FinanceManager.Web/Controllers/BudgetRulesController.cs` — 49.6 % (63/127)
- `FinanceManager.Web/Mcp/Tools/FmBudgetsManageTool.cs` — 49.8 % (299/601)
- `FinanceManager.Web/Mcp/Tools/FmAttachmentsReadTool.cs` — 50.0 % (72/144)
- `FinanceManager.Web/ViewModels/Contacts/ContactCardViewModel.cs` — 50.2 % (108/215)
- `FinanceManager.Web/Controllers/HomeKpisController.cs` — 50.7 % (37/73)
- `FinanceManager.Shared/ApiClient.StatementDrafts.cs` — 50.7 % (173/341)
- `FinanceManager.Infrastructure/Contacts/ContactCategoryService.cs` — 51.1 % (24/47)
- `FinanceManager.Web/Controllers/UsersController.cs` — 51.2 % (22/43)
- `FinanceManager.Web/ViewModels/Budget/BudgetPurposeCardViewModel.cs` — 51.3 % (229/446)
- `FinanceManager.Web/ViewModels/Setup/SetupSecurityViewModel.cs` — 51.7 % (46/89)
- `FinanceManager.Web/Components/Pages/CardPage.razor` — 51.8 % (205/396)
- `FinanceManager.Web/Controllers/SecuritiesController.cs` — 51.9 % (134/258)
- `FinanceManager.Infrastructure/Data/Migrations/Identity/20251031060358_AddValutaDateAggregates.cs` — 52.0 % (53/102)
- `FinanceManager.Infrastructure/Statements/StatementDraftService.BatchUpdate.cs` — 52.0 % (220/423)
- `FinanceManager.Web/ViewModels/Setup/UserCardViewModel.cs` — 52.0 % (116/223)
- `FinanceManager.Infrastructure/Data/Migrations/Identity/20260114174633_20260114_budget_rule_category_scope.cs` — 52.4 % (22/42)
- `FinanceManager.Shared/ApiClient.BudgetCategories.cs` — 52.6 % (20/38)
- `FinanceManager.Domain/Attachments/Attachment.cs` — 52.9 % (36/68)
- `FinanceManager.Domain/Savings/SavingsPlanAccountLink.cs` — 53.3 % (8/15)
- `FinanceManager.Web/Services/NullConfirmationService.cs` — 53.3 % (8/15)
- `FinanceManager.Web/Controllers/SavingsPlansController.cs` — 53.6 % (81/151)
- `FinanceManager.Web/Components/Shared/EmbeddedPanelHost.razor` — 53.7 % (72/134)
- `FinanceManager.Shared/ApiClient.Accounts.cs` — 54.1 % (53/98)
- `FinanceManager.Infrastructure/Migrations/20260425085408_AddReturnAnalysisSettingsToUser.cs` — 54.5 % (6/11)
- `FinanceManager.Infrastructure/Migrations/20261109053317_AddPostingReferenceCheckConstraint.cs` — 54.5 % (6/11)
- `FinanceManager.Web/ViewModels/Budget/BudgetReportViewModel.cs` — 54.7 % (317/580)
- `FinanceManager.Infrastructure/Migrations/20251005112303_AddUniqueIndexForSelfContacts.cs` — 55.0 % (116/211)
- `FinanceManager.Web/Controllers/NotificationsController.cs` — 55.2 % (16/29)
- `FinanceManager.Web/Services/SecurityPriceWorker.cs` — 55.6 % (55/99)
- `FinanceManager.Web/Controllers/ReportsController.cs` — 55.7 % (122/219)
- `FinanceManager.Infrastructure/Securities/SecurityPriceUpdateService.cs` — 55.8 % (29/52)
- `FinanceManager.Web/ViewModels/Securities/SecurityCardViewModel.cs` — 55.8 % (183/328)
- `FinanceManager.Shared/ApiClient.Securities.cs` — 56.1 % (105/187)
- `FinanceManager.Web/Components/Shared/SavingsPlanLinkedAccountsPanel.razor` — 56.5 % (48/85)
- `FinanceManager.Web/Services/PagesStringLocalizer.cs` — 57.1 % (8/14)
- `FinanceManager.Web/Services/ReportCacheRefreshTaskExecutor.cs` — 57.1 % (24/42)
- `FinanceManager.Web/ViewModels/Common/BaseCardViewModel.cs` — 57.1 % (112/196)
- `FinanceManager.Web/Components/Shared/McpAccessCreateWizard.razor` — 57.3 % (94/164)
- `FinanceManager.Web/Mcp/Tools/FmBudgetRulesSuggestTool.cs` — 57.4 % (178/310)
- `FinanceManager.Infrastructure/Common/ParentAssignmentService.cs` — 57.7 % (75/130)
- `FinanceManager.Infrastructure/Migrations/20261118191205_AddProjectionSuppressionPostingIdentity.cs` — 57.8 % (26/45)
- `FinanceManager.Infrastructure/Data/Migrations/Identity/20251031151335_AddAccountSymbols.cs` — 57.9 % (11/19)
- `FinanceManager.Infrastructure/Migrations/20250919165434_AddUploadId.cs` — 57.9 % (11/19)
- `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlanCardViewModel.cs` — 58.0 % (358/617)
- `FinanceManager.Web/Components/Pages/Setup/SetupStatementTab.razor` — 58.2 % (46/79)
- `FinanceManager.Infrastructure/Data/Migrations/Identity/20251109151615_AddLinkedPostings.cs` — 58.3 % (7/12)
- `FinanceManager.Infrastructure/Data/Migrations/Identity/20260103084843_BasEntityAsBaseClassOfSavingsPlans.cs` — 58.3 % (7/12)
- `FinanceManager.Infrastructure/Data/Migrations/Identity/20260103090626_BasEntityAsBaseClassOfSecurity.cs` — 58.3 % (7/12)
- `FinanceManager.Infrastructure/Migrations/20250901190503_202509011900_AddContactDescription.cs` — 58.3 % (7/12)
- `FinanceManager.Infrastructure/Migrations/20250902182227_202509022022_AddStatementDraftAccountName.cs` — 58.3 % (7/12)
- `FinanceManager.Infrastructure/Migrations/20250914121343_AddMoreSubTypesToSecurityEntries.cs` — 58.3 % (7/12)
- `FinanceManager.Infrastructure/Migrations/20250915045401_AddQuantityToSecurityEntry.cs` — 58.3 % (7/12)
- `FinanceManager.Infrastructure/Migrations/20250926051841_AddMultiEntityReporting.cs` — 58.3 % (7/12)
- `FinanceManager.Infrastructure/Migrations/20250927093508_AddHomeKPISettings2.cs` — 58.3 % (7/12)
- `FinanceManager.Infrastructure/Migrations/20250929172027_AddUserTimeZone.cs` — 58.3 % (7/12)
- `FinanceManager.Infrastructure/Migrations/20251008051651_AddSecuritySubTypeToReportFavorite.cs` — 58.3 % (7/12)
- `FinanceManager.Infrastructure/Migrations/20251009120416_AddSecuritySubTypeToPostingAggregates.cs` — 58.3 % (7/12)
- `FinanceManager.Infrastructure/Migrations/20260809044759_AddCanonicalToSecurityTxtSettings.cs` — 58.3 % (7/12)
- `FinanceManager.Infrastructure/Migrations/20261107214418_AddPostingSavingsPlanSubType.cs` — 58.3 % (7/12)
- `FinanceManager.Infrastructure/Migrations/20261118192951_AddReportFavoriteBankPostingTypes.cs` — 58.3 % (7/12)
- `FinanceManager.Web/Components/Shared/McpAuditPanel.razor` — 58.6 % (140/239)
- `FinanceManager.Web/ViewModels/SavingsPlans/Categories/SavingsPlanCategoryCardViewModel.cs` — 59.3 % (80/135)
- `FinanceManager.Web/Mcp/Tools/FmAttachmentsManageTool.cs` — 59.5 % (198/333)
- `FinanceManager.Web/Controllers/AiActionRequestsController.cs` — 59.5 % (47/79)
- `FinanceManager.Web/ViewModels/Budget/MonthlyBudgetKpiViewModel.cs` — 59.5 % (78/131)
- `FinanceManager.Web/Mcp/Tools/FmCategoriesManageTool.cs` — 59.6 % (146/245)
- `FinanceManager.Infrastructure/Migrations/20250904114746_202509022022_AddDraftFile.cs` — 60.0 % (12/20)
- `FinanceManager.Infrastructure/Migrations/20250929180236_AddUserNotificationTime.cs` — 60.0 % (12/20)
- `FinanceManager.Infrastructure/Migrations/20250929182058_AddUserHolidayRegion.cs` — 60.0 % (12/20)
- `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs` — 60.4 % (408/676)
- `FinanceManager.Web/ViewModels/Setup/SetupWellKnownViewModel.cs` — 60.7 % (71/117)
- `FinanceManager.Infrastructure/Migrations/20250905052851_AddFieldsToPostings.cs` — 60.7 % (17/28)
- `FinanceManager.Infrastructure/Notifications/NotificationWriter.cs` — 60.8 % (45/74)
- `FinanceManager.Web/Components/Shared/OverlayHost.razor` — 60.9 % (56/92)
- `FinanceManager.Infrastructure/Migrations/20260604103310_AddPostingReversalFields.cs` — 61.1 % (22/36)
- `FinanceManager.Infrastructure/Migrations/20261111181735_AddReportFavoriteTextFilters.cs` — 61.1 % (22/36)
- `FinanceManager.Web/Components/Statements/BudgetImpactSummaryPanel.razor` — 61.4 % (35/57)
- `FinanceManager.Infrastructure/Data/Migrations/Identity/20251030044342_AddPostingsValutaDate.cs` — 61.5 % (8/13)
- `FinanceManager.Infrastructure/Data/Migrations/Identity/20251101070242_AddAttachmentRole.cs` — 61.5 % (8/13)
- `FinanceManager.Infrastructure/Data/Migrations/Identity/20251101075210_AddSymbolAttachmentIds.cs` — 61.5 % (32/52)
- `FinanceManager.Infrastructure/Data/Migrations/Identity/20251106143332_AddSavingsPlanExpectation.cs` — 61.5 % (8/13)
- `FinanceManager.Infrastructure/Data/Migrations/Identity/20260106063947_AddEntryNoToDraftEntries.cs` — 61.5 % (8/13)
- `FinanceManager.Infrastructure/Migrations/20250902060256_202509020802_AddContactAsPaymentIntermediary.cs` — 61.5 % (8/13)
- `FinanceManager.Infrastructure/Migrations/20250912101144_AddContractNumberoSavingsPlan.cs` — 61.5 % (8/13)
- `FinanceManager.Infrastructure/Migrations/20250913072842_AddArchiveSavingsPlanByBooking.cs` — 61.5 % (8/13)
- `FinanceManager.Infrastructure/Migrations/20250921081601_AddMinCountInStatementDrafts.cs` — 61.5 % (8/13)
- `FinanceManager.Infrastructure/Migrations/20250927085052_AddHomeKPITitle.cs` — 61.5 % (8/13)
- `FinanceManager.Infrastructure/Migrations/20250929153923_AddUserNotificationSettings.cs` — 61.5 % (8/13)
- `FinanceManager.Infrastructure/Migrations/20250929183645_AddUserHolidayProvider.cs` — 61.5 % (8/13)
- `FinanceManager.Infrastructure/Migrations/20260222083754_BankAccount_SecurityProcessingEnabled.cs` — 61.5 % (8/13)
- `FinanceManager.Infrastructure/Migrations/20260411132322_AddIbanUniqueConstraint.cs` — 61.5 % (8/13)
- `FinanceManager.Infrastructure/Migrations/20260711203204_AddReportFavoriteCompareProjection.cs` — 61.5 % (8/13)
- `FinanceManager.Infrastructure/Migrations/20260718203753_AddBudgetPurposeValuationType.cs` — 61.5 % (8/13)
- `FinanceManager.Infrastructure/Migrations/20260830121741_AddKpiLocalStorageCacheProfileSetting.cs` — 61.5 % (8/13)
- `FinanceManager.Infrastructure/Migrations/20260907185551_AddShowConfirmationsToUser.cs` — 61.5 % (8/13)
- `FinanceManager.Infrastructure/Migrations/20261104191031_AddMcpAuditGlobalChainIndex.cs` — 61.5 % (8/13)
- `FinanceManager.Infrastructure/Migrations/20261108073304_AddReportFavoriteSavingsPlanPostingSource.cs` — 61.5 % (8/13)
- `FinanceManager.Infrastructure/Migrations/20261212225705_AddStatementDraftEntryContactManual.cs` — 61.5 % (8/13)
- `FinanceManager.Web/Components/Pages/Setup/WellKnownSettingsTab.razor` — 61.5 % (24/39)
- `FinanceManager.Web/Mcp/McpSuggestionMatching.cs` — 61.5 % (8/13)
- `FinanceManager.Web/Mcp/Tools/FmAccountsOverviewTool.cs` — 61.5 % (64/104)
- `FinanceManager.Infrastructure/Migrations/20250926192042_AddReportFilter.cs` — 61.7 % (37/60)
- `FinanceManager.Web/Components/Pages/Setup/SetupNotificationsTab.razor` — 61.7 % (37/60)
- `FinanceManager.Infrastructure/Data/Migrations/Identity/20260103113929_BasEntityAsBaseClassOfAttachment.cs` — 61.9 % (13/21)
- `FinanceManager.Infrastructure/Migrations/20250901170205_202509011705_AddDraftEntryStatusAndContact.cs` — 61.9 % (13/21)
- `FinanceManager.Infrastructure/Migrations/20250911153639_AddFieldsToPostings2.cs` — 61.9 % (13/21)
- `FinanceManager.Infrastructure/Migrations/20251001052238_AddAttachmentCategories.cs` — 61.9 % (13/21)
- `FinanceManager.Infrastructure/Migrations/20250903072715_202509022022_AddStatementEntrySavingsPlanAssignment.cs` — 62.1 % (18/29)
- `FinanceManager.Infrastructure/Migrations/20250904160409_AddSecurityCategoryRelation.cs` — 62.1 % (18/29)
- `FinanceManager.Infrastructure/Migrations/20251001164449_AppReferenceAttachmentId.cs` — 62.1 % (18/29)
- `FinanceManager.Infrastructure/Migrations/20251004194315_AddAlphaVantageSecurityErrors.cs` — 62.1 % (18/29)
- `FinanceManager.Web/Components/Pages/HelpPageView.razor` — 62.2 % (46/74)
- `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntriesListViewModel.cs` — 62.2 % (471/757)
- `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs` — 62.4 % (214/343)
- `FinanceManager.Web/Components/Pages/GenericListPage.razor` — 62.6 % (201/321)
- `FinanceManager.Shared/ApiClient.Reports.cs` — 63.1 % (41/65)
- `FinanceManager.Infrastructure/Migrations/20250927090829_AddReportFavoriteSettings.cs` — 63.3 % (19/30)
- `FinanceManager.Web/Controllers/McpAuditController.cs` — 63.5 % (54/85)
- `FinanceManager.Infrastructure/Migrations/20250901164057_202509011600_ExtendStatementEntries.cs` — 63.6 % (56/88)
- `FinanceManager.Infrastructure/Migrations/20250902184615_202509022022_AddStatementDraftEntryCostNeutral.cs` — 63.6 % (14/22)
- `FinanceManager.Infrastructure/Migrations/20251004185146_AddAlphaVantageSettings.cs` — 63.6 % (14/22)
- `FinanceManager.Infrastructure/Migrations/20260604172812_202606041500_AddBudgetRulePurposePattern.cs` — 63.6 % (14/22)
- `FinanceManager.Infrastructure/Migrations/20260822183632_AddIsPreliminary.cs` — 63.6 % (14/22)
- `FinanceManager.Infrastructure/Migrations/20260922184619_AddGoldenCross.cs` — 63.6 % (14/22)
- `FinanceManager.Infrastructure/Migrations/20261018121308_AddTrendReversal.cs` — 63.6 % (14/22)
- `FinanceManager.Infrastructure/Migrations/20261118192311_AddReportFavoriteChartSettings.cs` — 63.6 % (14/22)
- `FinanceManager.Infrastructure/Statements/Files/ING_PDF_StatementFile.cs` — 63.6 % (14/22)
- `FinanceManager.Web/ViewModels/Reports/ReportsHomeViewModel.cs` — 63.6 % (21/33)
- `FinanceManager.Web/ViewModels/SavingsPlans/Categories/SavingsPlanCategoryListViewModel.cs` — 63.6 % (42/66)
- `FinanceManager.Infrastructure/Statements/Parsers/Backup_JSON_StatementFileParser.cs` — 64.1 % (41/64)
- `FinanceManager.Web/Controllers/AttachmentsController.cs` — 64.1 % (118/184)
- `FinanceManager.Infrastructure/Setup/SchemaPatcher.cs` — 64.2 % (68/106)
- `FinanceManager.Infrastructure/Data/Migrations/Identity/20260221144132_Postings_OriginalAmount.cs` — 64.3 % (9/14)
- `FinanceManager.Web/Mcp/Tools/FmStatementDraftDiscardTool.cs` — 64.4 % (56/87)
- `FinanceManager.Infrastructure/Migrations/20250903195503_202509022022_AddSplitDraftId.cs` — 64.5 % (20/31)
- `FinanceManager.Web/Mcp/Tools/FmStatementDraftCompleteTool.cs` — 64.6 % (347/537)
- `FinanceManager.Web/Mcp/Tools/FmStatementDraftAnalyzeTool.cs` — 64.9 % (316/487)
- `FinanceManager.Web/Mcp/Tools/FmStatementDraftBookTool.cs` — 64.9 % (122/188)
- `FinanceManager.Infrastructure/Migrations/20250904172714_AddDraftSecurityAssignments.cs` — 64.9 % (37/57)
- `FinanceManager.Web/Components/Statements/BudgetImpactValidationPanel.razor` — 64.9 % (37/57)
- `FinanceManager.Web/Services/BackupRestoreTaskExecutor.cs` — 65.2 % (45/69)
- `FinanceManager.Web/Controllers/StatementDraftsController.cs` — 65.3 % (341/522)
- `FinanceManager.Web/ViewModels/Mcp/McpAuditViewModel.cs` — 65.6 % (107/163)
- `FinanceManager.Infrastructure/Migrations/20250915144717_AddAggregateIndex.cs` — 65.9 % (27/41)
- `FinanceManager.Web/Services/McpAuditRetentionService.cs` — 65.9 % (29/44)
- `FinanceManager.Web/Mcp/McpMasterDataGuards.cs` — 66.3 % (112/169)
- `FinanceManager.Infrastructure/Statements/Files/TextStatementFile.cs` — 66.3 % (61/92)
- `FinanceManager.Domain/Guards.cs` — 66.7 % (8/12)
- `FinanceManager.Shared/ApiClient.Update.cs` — 66.7 % (30/45)
- `FinanceManager.Web/Mcp/Tools/FmStatementDraftsReadTool.cs` — 67.1 % (149/222)
- `FinanceManager.Shared/ApiClient.BudgetReport.cs` — 67.7 % (44/65)
- `FinanceManager.Domain/Budget/BudgetOverride.cs` — 67.7 % (21/31)
- `FinanceManager.Web/Controllers/BackupsController.cs` — 67.9 % (76/112)
- `FinanceManager.Web/Mcp/Tools/FmAdminSettingsTool.cs` — 67.9 % (142/209)
- `FinanceManager.Web/Components/Pages/Setup/SetupUpdateTab.razor` — 68.1 % (98/144)
- `FinanceManager.Shared/ApiClient.SecurityCategories.cs` — 68.3 % (41/60)
- `FinanceManager.Shared/ApiClient.Contacts.cs` — 68.5 % (50/73)
- `FinanceManager.Web/Infrastructure/Auth/AuthenticatedHttpClientHandler.cs` — 68.6 % (24/35)
- `FinanceManager.Web/Mcp/Tools/FmReportingAggregateTool.cs` — 68.8 % (106/154)
- `FinanceManager.Infrastructure/Statements/Files/Barclays_PDF_StatementFile.cs` — 69.2 % (9/13)
- `FinanceManager.Infrastructure/Statements/Files/Wuestenrot_PDF_StatementFile.cs` — 69.2 % (9/13)
- `FinanceManager.Web/ViewModels/Contacts/Groups/ContactGroupListViewModel.cs` — 69.2 % (36/52)
- `FinanceManager.Infrastructure/Securities/SecurityReportService.cs` — 69.4 % (25/36)
- `FinanceManager.Web/Services/MonthlyReminderJob.cs` — 69.6 % (71/102)
- `FinanceManager.Web/Controllers/BudgetReportsController.cs` — 69.7 % (131/188)
- `FinanceManager.Infrastructure/Migrations/20250903083246_202509022022_AddSavingsPlanCategory.cs` — 69.8 % (30/43)
- `FinanceManager.Web/ViewModels/Setup/SetupReturnAnalysisViewModel.cs` — 69.8 % (67/96)
- `FinanceManager.Web/ViewModels/Setup/SetupBackupsViewModel.cs` — 70.1 % (101/144)
- `FinanceManager.Web/Components/Pages/Setup/SetupReturnAnalysisTab.razor` — 70.3 % (45/64)
- `FinanceManager.Application/BackgroundTaskRunner.cs` — 70.3 % (64/91)
- `FinanceManager.Web/Mcp/Tools/FmAdminBackupsTool.cs` — 70.4 % (190/270)
- `FinanceManager.Web/Mcp/McpToolArguments.cs` — 70.5 % (103/146)
- `FinanceManager.Infrastructure/Statements/StatementDraftService.cs` — 70.6 % (1596/2262)
- `FinanceManager.Web/Components/Pages/Setup/SecurityTxtSettingsTab.razor` — 70.6 % (36/51)
- `FinanceManager.Web/Components/Shared/MonthlyBudgetKpi.razor` — 70.8 % (184/260)
- `FinanceManager.Infrastructure/Security/IpBlockService.cs` — 70.8 % (97/137)
- `FinanceManager.Web/Services/KpiLocalStorageCache.cs` — 71.2 % (47/66)
- `FinanceManager.Infrastructure/Attachments/AttachmentService.cs` — 71.2 % (114/160)
- `FinanceManager.Application/Backups/IBackupService.cs` — 71.4 % (10/14)
- `FinanceManager.Web/Mcp/McpRequestStatusPublisher.cs` — 71.4 % (10/14)
- `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftsListViewModel.cs` — 71.6 % (280/391)
- `FinanceManager.Shared/ApiClient.SavingsPlanCategories.cs` — 71.6 % (48/67)
- `FinanceManager.Web/ViewModels/Mcp/McpAuditText.cs` — 71.8 % (28/39)
- `FinanceManager.Application/Mcp/McpApprovalEffectPreview.cs` — 72.2 % (52/72)
- `FinanceManager.Domain/Budget/BudgetCategory.cs` — 72.2 % (13/18)
- `FinanceManager.Infrastructure/Statements/Parsers/TemplateStatementFileParser.cs` — 72.3 % (292/404)
- `FinanceManager.Infrastructure/Securities/SecurityPriceStoreAndEvaluateService.cs` — 72.4 % (21/29)
- `FinanceManager.Infrastructure/Reports/PostingTimeSeriesService.cs` — 72.7 % (88/121)
- `FinanceManager.Domain/Budget/BudgetRule.cs` — 72.9 % (78/107)
- `FinanceManager.Web/ViewModels/Securities/Categories/SecurityCategoryCardViewModel.cs` — 73.5 % (147/200)
- `FinanceManager.Web/Services/RebuildAggregatesTaskExecutor.cs` — 73.5 % (25/34)
- `FinanceManager.Infrastructure/Reports/ExportFileHelper.cs` — 73.6 % (67/91)
- `FinanceManager.Domain/Attachments/AttachmentCategory.cs` — 73.7 % (14/19)
- `FinanceManager.Web/Mcp/Tools/FmStatementDraftImportTool.cs` — 73.7 % (247/335)
- `FinanceManager.Web/ViewModels/Setup/SetupAttachmentCategoriesViewModel.cs` — 73.8 % (76/103)
- `FinanceManager.Web/Services/Help/HelpDocumentPathResolver.cs` — 73.9 % (17/23)
- `FinanceManager.Web/Components/Shared/Ribbon.razor` — 73.9 % (176/238)
- `FinanceManager.Infrastructure/Data/Migrations/Identity/20260112182946_AddBudgetCategories.cs` — 74.0 % (37/50)
- `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs` — 74.2 % (95/128)
- `FinanceManager.Infrastructure/Mcp/McpSettingsService.cs` — 74.4 % (29/39)
- `FinanceManager.Web/ViewModels/Reports/ReportDashboardViewModel.cs` — 74.5 % (603/809)
- `FinanceManager.Web/Mcp/Tools/FmSecuritiesManageTool.cs` — 74.5 % (205/275)
- `FinanceManager.Web/Controllers/AuthController.cs` — 74.7 % (65/87)
- `FinanceManager.Infrastructure/Reports/PostingExportService.cs` — 74.9 % (233/311)
- `FinanceManager.Infrastructure/Data/Migrations/Identity/20251027051958_20251027_AddIdentityUsers.cs` — 74.9 % (239/319)
- `FinanceManager.Web/Mcp/Tools/FmStatementDraftEditTool.cs` — 74.9 % (335/447)
- `FinanceManager.Infrastructure/Statements/StatementDraftBookingGuard.cs` — 75.0 % (9/12)
- `FinanceManager.Web/Mcp/McpToolRateLimiter.cs` — 75.0 % (18/24)
- `FinanceManager.Web/Components/BackgroundTaskStatusPanel.razor` — 75.2 % (124/165)
- `FinanceManager.Web/ViewModels/Setup/SetupNotificationsViewModel.cs` — 75.2 % (97/129)
- `FinanceManager.Infrastructure/Migrations/20260811174237_AddRegionAndSectorToSecurity.cs` — 75.5 % (40/53)
- `FinanceManager.Infrastructure/Budget/ReportCacheService.cs` — 75.5 % (74/98)
- `FinanceManager.Web/Controllers/AdminController.cs` — 75.6 % (62/82)
- `FinanceManager.Web/Mcp/McpEndpointExtensions.cs` — 75.7 % (196/259)
- `FinanceManager.Web/Services/AiActionExpiryService.cs` — 75.7 % (28/37)
- `FinanceManager.Web/ViewModels/Common/BaseListViewModel.cs` — 75.7 % (53/70)
- `FinanceManager.Web/Components/Shared/ValidationResultPanel.razor` — 75.8 % (91/120)
- `FinanceManager.Infrastructure/Mcp/McpScopeEvaluator.cs` — 75.8 % (135/178)
- `FinanceManager.Web/Mcp/Tools/FmContactsManageTool.cs` — 75.9 % (242/319)
- `FinanceManager.Infrastructure/Auth/UserAdminService.cs` — 76.2 % (199/261)
- `FinanceManager.Web/Mcp/McpAuthHandler.cs` — 76.2 % (61/80)
- `FinanceManager.Web/ViewModels/Setup/SetupSecurityTxtViewModel.cs` — 76.5 % (124/162)
- `FinanceManager.Web/Mcp/Tools/FmAccountsManageTool.cs` — 76.8 % (185/241)
- `FinanceManager.Web/Components/Layout/MainLayout.razor` — 76.9 % (110/143)
- `FinanceManager.Web/Infrastructure/Logging/FileLoggerProvider.cs` — 77.0 % (124/161)
- `FinanceManager.Domain/Budget/BudgetPurpose.cs` — 77.3 % (34/44)
- `FinanceManager.Web/Components/Pages/Portfolio/PortfolioStructureCard.razor` — 77.3 % (58/75)
- `FinanceManager.Shared/ApiClient.SavingsPlans.cs` — 77.5 % (79/102)
- `FinanceManager.Infrastructure/Budget/BudgetCategoryService.cs` — 77.5 % (145/187)
- `FinanceManager.Domain/Mcp/McpAuditEntry.cs` — 77.7 % (94/121)
- `FinanceManager.Web/Mcp/Tools/FmSavingsPlansManageTool.cs` — 77.8 % (242/311)
- `FinanceManager.Infrastructure/Setup/SetupImportService.cs` — 78.0 % (1090/1397)
- `FinanceManager.Web/Controllers/BackgroundTasksController.cs` — 78.2 % (61/78)
- `FinanceManager.Web/Mcp/Tools/FmStatementDraftValidateTool.cs` — 78.3 % (173/221)
- `FinanceManager.Web/Components/Shared/AggregateBarChart.razor` — 78.4 % (181/231)
- `FinanceManager.Web/ViewModels/Portfolio/PortfolioAnalysisReportPageViewModel.cs` — 78.6 % (132/168)
- `FinanceManager.Infrastructure/Reports/ReportSuppressedExpectationService.cs` — 78.6 % (81/103)
- `FinanceManager.Infrastructure/Accounts/TimeZoneResolver.cs` — 78.9 % (15/19)
- `FinanceManager.Infrastructure/Migrations/20260918183145_AddWellKnownSettings.cs` — 78.9 % (15/19)
- `FinanceManager.Web/ViewModels/Setup/SetupStatementsViewModel.cs` — 79.2 % (99/125)
- `FinanceManager.Web/ViewModels/Mcp/McpAccessListViewModel.cs` — 79.2 % (179/226)
- `FinanceManager.Web/Mcp/Tools/FmReportsConfigurationManageTool.cs` — 79.5 % (348/438)
- `FinanceManager.Web/Mcp/Tools/FmStatementDraftPrepareBookingTool.cs` — 79.5 % (240/302)
- `FinanceManager.Web/ViewModels/Home/HomeViewModel.cs` — 79.6 % (183/230)
- `FinanceManager.Web/ViewModels/Postings/Common/BasePostingsListViewModel.cs` — 79.7 % (94/118)
- `FinanceManager.Infrastructure/Migrations/20261118095459_AddPostingTypeAndAccountPostingRules.cs` — 79.7 % (51/64)

</details>

## Bekannte Hinweise

- Der frühere Code-Review-Befund **Reentrancy in `ReverseAsync`** ist in diesem Arbeitsstand behoben: `PostingsCardViewModel.cs`:203 setzt vor dem ersten `await` eine atomare `Interlocked.CompareExchange`-Sperre, `:244` gibt sie im äußeren `finally` frei. Die beiden neuen Overlapping-Tests sind grün. Das ist keine offene Testlücke mehr.
- Zwei frische Review-Befunde bleiben außerhalb des Teststatus offen und sind keine Testfehler dieser Verifikation: (1) der Usability-Hinweis, dass „Buchungsgruppe“ im Dialog für nicht-technische Anwender ohne Anzahl/Liste der betroffenen Buchungen schwer einzuschätzen ist (`review-usability.md`); (2) der Maintainability-Hinweis auf duplizierte 400-ms-Stabilitätslogik in `ListPageGateway.cs` und `PostingReversalPlaywrightTests.cs` (`review-code.md`). Beide gehören in die anschließende Lifecycle-Entscheidung.
- Die serverseitige Ablehnung wird im deutschen UI als technischer englischer `Bad Request`-Text angezeigt. Das erfüllt die getestete Fehleranzeige ohne Teilstornierung, ist aber als sichtbare sprachliche/technische Beobachtung dokumentiert.
- `dotnet test` akzeptiert in diesem Repository (Microsoft.Testing.Platform) kein `--logger "console;..."`; die Läufe wurden mit den MTP-konformen Aufrufen ausgeführt, Coverage über `-- --coverage --coverage-output-format cobertura`.
- Der Acceptance-Harness liegt als temporäre Konsolenanwendung außerhalb des Repos (`%LOCALAPPDATA%\Temp\fm-acceptance-harness-RiWfB1`). Wegen der Repo-Root-Auflösung der vorhandenen Fixture wurde nur die kompilierte Harness-Assembly im ignorierten E2E-Ausgabeverzeichnis ausgeführt; dadurch wurden weder Produktivcode noch Tests verändert. Das von der Fixture geschriebene `FinanceManager.Web/release-metadata.json`-Testartefakt wurde nach dem Lauf entfernt.
