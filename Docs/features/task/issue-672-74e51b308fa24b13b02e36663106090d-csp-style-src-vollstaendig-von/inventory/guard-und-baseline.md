# Guard- und Ratchet-Infrastruktur

## 1. Vorhandene Artefakte

- Guard-Test: `FinanceManager.Tests/Web/Security/CspInlineArtifactGuardTests.cs`
- Ratchet-Baseline: `FinanceManager.Tests/Web/Security/csp-inline-style-baseline.json`

Der Guard hat drei Aufgaben:

1. `RazorMarkup_ShouldNotContainInlineScriptsStylesOrEventHandlers` verbietet in produktiven `.razor`-Dateien src-lose `<script>`, `<style>`-Elemente und lowercase/uppercase HTML-Inline-Eventhandler (`CspInlineArtifactGuardTests.cs:45-71`).
2. `InlineStyleRatchet_ShouldNotIncreaseBeyondBaseline` vergleicht die aktuelle Inline-Style-Zahl je Datei mit der JSON-Baseline. Reduktionen sind erlaubt; Erhöhungen und neue Dateien schlagen fehl (`CspInlineArtifactGuardTests.cs:73-131`).
3. `GuardPatterns_ShouldMatchKnownViolationVectors` testet die Regexen selbst (`CspInlineArtifactGuardTests.cs:133-151`).

## 2. Exakte Zählweise des Ratchets

Der Scan läuft über alle `*.razor`- und `*.cs`-Dateien unter `FinanceManager.Web`, rekursiv und ohne `bin/`/`obj/` (`CspInlineArtifactGuardTests.cs:95`, `167-172`). Je Datei gilt:

```text
count = Regex.Matches(text, "(?<![\w-])style\s*=", IgnoreCase).Count
      + Regex.Matches(text, "AddAttribute\s*\(\s*[^,]+,\s*["']style["']").Count
```

Wichtige Eigenschaften:

- `style\s*=` ist case-insensitive und erkennt auch Treffer in Kommentaren, C#-Variablen, Objektinitialisierern und String-Literalen.
- RenderTree-Styles werden zusätzlich gezählt, obwohl ihr String-Literal `"style"` nicht selbst dem ersten Muster entspricht.
- Der Ratchet arbeitet je Datei. Eine Reduktion in einer Datei kompensiert keine neue Datei oder Erhöhung in einer anderen Datei.
- Es werden keine semantischen HTML-/Razor-Kontexte ausgewertet.
- Die Baseline enthält keine `<style>`-Elemente, kein JavaScript/CSSOM und keine Inline-Styles aus NuGet-Paketen.

Reproduktionsbefehl auf diesem Branch (PowerShell/Bash mit Python 3):

```bash
python scan.py
```

wobei `scan.py` die folgende Logik enthält:

```python
import json,re,os
base=json.load(open('FinanceManager.Tests/Web/Security/csp-inline-style-baseline.json',encoding='utf-8'))['files']
style=re.compile(r'(?<![\w-])style\s*=',re.I)
rt=re.compile(r'AddAttribute\s*\(\s*[^,]+,\s*["']style["']')
actual={}
for dp,dn,fs in os.walk('FinanceManager.Web'):
    dn[:]=[x for x in dn if x not in ('bin','obj')]
    for f in fs:
        if f.endswith(('.razor','.cs')):
            p=os.path.join(dp,f).replace(chr(92),'/')
            t=open(os.path.join(dp,f),encoding='utf-8-sig',errors='replace').read()
            n=len(style.findall(t))+len(rt.findall(t))
            if n: actual[p]=n
print(len(base),sum(base.values()),len(actual),sum(actual.values()),actual==base)
```

Ergebnis auf Commit `9bd4a1f805c889416bc9f700ceac7c9fbf463c61`:

```text
67 838 67 838 True
```

## 3. Baseline-Größen und semantische Bereinigung

Die rohe Baseline zählt **838 Treffer in 67 Dateien**. Davon sind **830** Treffer des allgemeinen `style\s*=`-Musters und **8** zusätzliche RenderTree-Styles.

Fünf Roh Treffer sind bei manueller Prüfung keine serverseitig gerenderten HTML-Inline-Styles:

| Datei:Zeile | Rohtreffer | Befund |
|---|---:|---|
| `FinanceManager.Web/Components/Layout/MainLayout.razor:296` | 1 | C#-Kommentar: `// style="max-width:none" attribute would be blocked ...` |
| `FinanceManager.Web/Services/BudgetReportExportService.cs:184` | 1 | lokale OpenXML-Variable `var style` für Tabellenkopf-Ausrichtung |
| `FinanceManager.Web/Services/BudgetReportExportService.cs:517` | 1 | lokale OpenXML-Variable `var style` |
| `FinanceManager.Web/Services/BudgetReportExportService.cs:688` | 1 | lokale OpenXML-Variable `var style` |
| `FinanceManager.Web/Services/BudgetReportExportService.cs:774` | 1 | OpenXML-Objektinitialisierer `{ Style = BorderStyleValues.Thin }` |

Damit ergeben sich **825 semantisch bereinigte `style=`-Kandidaten in 66 Dateien**. Zusammen mit den 8 RenderTree-Styles gibt es **833 serverseitige inline-style-erzeugende Kandidaten**. Diese Bereinigung ist eine Inventurkorrektur, nicht die Zählweise des automatischen Ratchets.

Die alte #653-Angabe „825 in 65 Dateien“ ist daher nur eingeschränkt vergleichbar:

- Die Anzahl 825 reproduziert sich nach der obigen Fehltrittbereinigung exakt.
- Die Dateizahl reproduziert sich aktuell als 66, nicht 65.
- Der Unterschied ist `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlansListViewModel.cs:293`, ein C#-String mit produktivem SVG-Markup und `style='vertical-align:middle;'`. Er taucht in der alten Einzeldateiübersicht nicht auf, ist aber in der aktuellen Baseline und im semantischen Scan enthalten.

## 4. Vollständige Baseline- und Kandidatentabelle

Spaltenbedeutung:

- **Baseline roh:** Wert in `csp-inline-style-baseline.json` und zugleich aktueller Ratchet-Wert.
- **semantisch bereinigte `style=`:** Roh-`style=`-Treffer ohne die fünf oben genannten Fehltreffer, aber **ohne** die separat ausgewiesenen RenderTree-Treffer.
- **literal/statisch vs. Razor-Ausdruck:** Heuristik anhand eines `@` im unmittelbar extrahierten Attributwert. Sie ist quelltextbasiert und nicht immer semantisch endgültig.
- **RenderTree zusätzlich:** Treffer des expliziten `AddAttribute(..., "style", ...)`-Musters.

| Datei | Baseline roh | semantisch bereinigte `style=` | davon literal/statisch | davon Razor-Ausdruck | RenderTree zusätzlich |
|---|---:|---:|---:|---:|---:|
| `FinanceManager.Web/Components/Pages/ReportDashboard.razor` | 75 | 75 | 71 | 4 | 0 |
| `FinanceManager.Web/Components/Shared/McpAuditPanel.razor` | 68 | 68 | 65 | 3 | 0 |
| `FinanceManager.Web/Components/Pages/BudgetReport.razor` | 62 | 62 | 62 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/McpRightsEditor.razor` | 57 | 57 | 55 | 2 | 0 |
| `FinanceManager.Web/Components/Shared/McpApprovalsPanel.razor` | 56 | 56 | 52 | 4 | 0 |
| `FinanceManager.Web/Components/Shared/McpAccessExtrasPanel.razor` | 53 | 53 | 52 | 1 | 0 |
| `FinanceManager.Web/Components/Shared/McpSecurityOverviewPanel.razor` | 33 | 33 | 33 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/McpAccessCreateWizard.razor` | 30 | 30 | 26 | 4 | 0 |
| `FinanceManager.Web/Components/Shared/AttachmentsPanel.razor` | 27 | 27 | 27 | 0 | 0 |
| `FinanceManager.Web/Components/Pages/GenericCardPage.razor` | 25 | 17 | 16 | 1 | 8 |
| `FinanceManager.Web/Components/Shared/CardInfoBoxes.razor` | 25 | 25 | 19 | 6 | 0 |
| `FinanceManager.Web/Components/Pages/GenericListPage.razor` | 23 | 23 | 20 | 3 | 0 |
| `FinanceManager.Web/Components/Shared/PostingRulesPanel.razor` | 20 | 20 | 20 | 0 | 0 |
| `FinanceManager.Web/Shared/QuickEdit/QuickEditTable.razor` | 18 | 18 | 16 | 2 | 0 |
| `FinanceManager.Web/Components/Pages/Setup/SetupNotificationsTab.razor` | 17 | 17 | 17 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/SavingsPlanLinkedAccountsPanel.razor` | 15 | 15 | 15 | 0 | 0 |
| `FinanceManager.Web/Components/Statements/BudgetImpactSummaryPanel.razor` | 12 | 12 | 11 | 1 | 0 |
| `FinanceManager.Web/Components/Statements/BudgetImpactValidationPanel.razor` | 12 | 12 | 11 | 1 | 0 |
| `FinanceManager.Web/Components/Pages/Setup/SetupMcpTab.razor` | 11 | 11 | 11 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/ContactMergePanel.razor` | 11 | 11 | 11 | 0 | 0 |
| `FinanceManager.Web/Components/Pages/Setup/SetupBackupTab.razor` | 10 | 10 | 10 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/LinkedIbansPanel.razor` | 10 | 10 | 10 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/MonthlyBudgetKpi.razor` | 10 | 10 | 1 | 9 | 0 |
| `FinanceManager.Web/Components/Pages/ContactDetail.razor` | 9 | 9 | 9 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/MassBookingOptionsPanel.razor` | 9 | 9 | 9 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/McpTokenDisplayPanel.razor` | 9 | 9 | 9 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/SecurityPriceImportPanel.razor` | 9 | 9 | 9 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/UploadStatus.razor` | 9 | 9 | 8 | 1 | 0 |
| `FinanceManager.Web/Components/Pages/Setup/SetupUpdateTab.razor` | 8 | 8 | 8 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/AggregateBarChart.razor` | 8 | 8 | 0 | 8 | 0 |
| `FinanceManager.Web/Components/Shared/ValidationResultPanel.razor` | 8 | 8 | 8 | 0 | 0 |
| `FinanceManager.Web/Components/Pages/Setup/SetupAttachmentCategoriesTab.razor` | 7 | 7 | 7 | 0 | 0 |
| `FinanceManager.Web/Components/Pages/Setup/SetupProfileTab.razor` | 5 | 5 | 5 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/Ribbon.razor` | 5 | 5 | 0 | 5 | 0 |
| `FinanceManager.Web/Components/Pages/CardPage.razor` | 4 | 4 | 4 | 0 | 0 |
| `FinanceManager.Web/Components/Pages/Portfolio/PortfolioRiskCard.razor` | 4 | 4 | 0 | 4 | 0 |
| `FinanceManager.Web/Components/Pages/Setup/SetupReturnAnalysisTab.razor` | 4 | 4 | 4 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/ReportKpiTile.razor` | 4 | 4 | 0 | 4 | 0 |
| `FinanceManager.Web/Components/Shared/SavingsPlanActualReportPanel.razor` | 4 | 4 | 4 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/StandardSymbolPickerPanel.razor` | 4 | 4 | 4 | 0 | 0 |
| `FinanceManager.Web/Services/BudgetReportExportService.cs` | 4 | 0 | 0 | 0 | 0 |
| `FinanceManager.Web/Components/Pages/BudgetReportSettingsOverlay.razor` | 3 | 3 | 3 | 0 | 0 |
| `FinanceManager.Web/Components/Pages/ListPage.razor` | 3 | 3 | 2 | 1 | 0 |
| `FinanceManager.Web/Components/Shared/MiniBarChart.razor` | 3 | 3 | 0 | 3 | 0 |
| `FinanceManager.Web/Components/BackgroundTaskStatusPanel.razor` | 2 | 2 | 0 | 2 | 0 |
| `FinanceManager.Web/Components/Layout/MainLayout.razor` | 2 | 1 | 0 | 1 | 0 |
| `FinanceManager.Web/Components/Pages/Home.razor` | 2 | 2 | 1 | 1 | 0 |
| `FinanceManager.Web/Components/Pages/Register.razor` | 2 | 2 | 2 | 0 | 0 |
| `FinanceManager.Web/Components/Pages/Securities/TimeSeriesTab.razor` | 2 | 2 | 0 | 2 | 0 |
| `FinanceManager.Web/Components/Pages/Setup/SecurityTxtSettingsTab.razor` | 2 | 2 | 2 | 0 | 0 |
| `FinanceManager.Web/Components/Pages/Setup/SetupSecurityTab.razor` | 2 | 2 | 2 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/AssignStatementOverlay.razor` | 2 | 2 | 2 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/ConfirmDialog.razor` | 2 | 2 | 2 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/OverlayHost.razor` | 2 | 2 | 1 | 1 | 0 |
| `FinanceManager.Web/Components/Shared/SetPasswordOverlay.razor` | 2 | 2 | 2 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/SymbolPreviewPanel.razor` | 2 | 2 | 2 | 0 | 0 |
| `FinanceManager.Web/Components/Pages/BudgetReportPostingOriginCell.razor` | 1 | 1 | 1 | 0 | 0 |
| `FinanceManager.Web/Components/Pages/ChangePassword.razor` | 1 | 1 | 1 | 0 | 0 |
| `FinanceManager.Web/Components/Pages/Login.razor` | 1 | 1 | 1 | 0 | 0 |
| `FinanceManager.Web/Components/Pages/Setup/WellKnownSettingsTab.razor` | 1 | 1 | 1 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/DonutChart.razor` | 1 | 1 | 0 | 1 | 0 |
| `FinanceManager.Web/Components/Shared/EmbeddedPanelHost.razor` | 1 | 1 | 1 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/PortfolioBarLineChart.razor` | 1 | 1 | 0 | 1 | 0 |
| `FinanceManager.Web/Components/Shared/PortfolioGroupedBarChart.razor` | 1 | 1 | 0 | 1 | 0 |
| `FinanceManager.Web/Components/Shared/SecurityPricesBackfillPanel.razor` | 1 | 1 | 1 | 0 | 0 |
| `FinanceManager.Web/Components/Shared/SetupPanel.razor` | 1 | 1 | 1 | 0 | 0 |
| `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlansListViewModel.cs` | 1 | 1 | 1 | 0 | 0 |

Summen der Tabelle:

- Baseline roh: 838 in 67 Dateien
- semantisch bereinigte `style=`: 825 in 66 Dateien
- literal/statisch: 748
- Razor-Ausdruck/dynamisch oder gemischt: 77
- RenderTree zusätzlich: 8, alle in `GenericCardPage.razor`

## 5. Grenzen des Guards

- Der Guard verhindert neue `<style>`-Elemente in eigenen `.razor`-Dateien, sieht aber nicht in das externe `msTools.Web.Blazor`-Paket hinein.
- Der Ratchet zählt bewusst Rohtreffer. Er ist konservativ wirksam, aber keine semantische Produktivitäts- oder Erreichbarkeitsanalyse.
- `style`-Attribute in Datenbeständen oder in `(MarkupString)`-Nutzereingaben sind nicht vollständig statisch erfassbar.
- Test- und Toolingdateien sind nicht Teil dieses produktiven Scans; siehe [repoweite-funde.md](repoweite-funde.md).
