# Plan-Review — Schritt 9: MCP-Aktivierung `fm_portfolio_analysis_report`

Datum: 2027-01-01. Prüfung der Umsetzung gegen `plan.md` (Akzeptanzszenarien S1–S8).

**Prozessvermerk:** Eigenprüfung statt frischer Unteragent (Umgebung kann keine Unteragenten
starten — dokumentierte Abweichung). Die Prüfung erfolgte gegen den tatsächlichen Diff und die
selbst ausgeführten Testläufe.

## unbewiesen

- Vollständige Unit-/Integrationssuites: zum Zeitpunkt dieses Reviews laufen sie noch;
  der endgültige Beleg erfolgt in `test-results.md` (Schritt 10). Die fokussierten Läufe
  sind bereits grün (siehe unten).

## kaputt

- Keine.

## unbekannt

- Keine.

## Ergebnis: **Vollständig umgesetzt** (vorbehaltlich des Suite-Endbelegs in test-results.md)

## Szenario-Abgleich

| Szenario | Nachweis | Status |
|---|---|---|
| S1 Entdeckbarkeit + Vollbericht | `PortfolioAnalysisReport_IsListedAndCallable_AfterActivation` — gelaufen: **Passed** (`dotnet test FinanceManager.Tests.Integration --filter McpPortfolioAnalysisReportPublicationTests`: 6/6 grün, Exit 0) | umgesetzt |
| S2 Bereichseinschränkung | `PortfolioAnalysisReport_SectionsAndForceRefresh_FollowTheContract` — Passed | umgesetzt |
| S3 forceRefresh | derselbe Test, `cacheHit: false`/`refreshForced: true` + unveränderte Fachwerte — Passed | umgesetzt |
| S4 Numerische Gleichheit REST↔MCP | `PortfolioAnalysisReport_MatchesRestResult_Numerically` — Passed (Struktur, Positionen, Performance-RawText, Cashflow, FIFO-Lots) | umgesetzt |
| S5 fehlender Scope → `Err_Mcp_ScopeDenied` | `PortfolioAnalysisReport_WithoutReportsScope_FailsWithScopeDenied` — Passed (JSON-RPC-Fehler `data.code`) | umgesetzt |
| S6 datensatzscharfe Einschränkung → `Err_Mcp_ReportVisibilityRestricted` | `PortfolioAnalysisReport_WithOnlyFilteredSourceScope_FailsVisibilityRestricted` — Passed (`isError`, kein structuredContent) | umgesetzt |
| S7 ungültige Argumente | `PortfolioAnalysisReport_WithInvalidArguments_FailsClassified` — Passed (leeres sections-Array, unbekanntes Top-Level-Argument) | umgesetzt |
| S8 Fortbestand Schritt-8-Tests | `dotnet test FinanceManager.Tests --filter FmPortfolioAnalysisReportToolTests\|PortfolioAnalysisReportCacheServiceTests`: **28/28 grün**, Exit 0 | umgesetzt |

## Planelement-Abgleich

1. **DI-Aktivierung** — `McpServiceExtensions.cs`: Descriptor-Singleton (Zeile ~111) und
   Scoped-Handler (Zeile ~164) registriert, Kommentar benennt Aktivierungsschritt. ✔
2. **Descriptor-Metadaten** — Description ohne Nicht-Registrierungs-Vorbehalt;
   `SinceVersion`-Override entfernt (Default `katalog-v1`, plandokumentierte Konvention);
   XML-Doku beider Typen auf den Aktivierungsstand; Handler-Logik unverändert (Diff-geprüft:
   keine Änderung an InvokeAsync/ParseArguments/EnsureFullVisibilityAsync). ✔
3. **Test-Inversion** — Publication-Testklasse auf `McpIntegrationTestBase` umgestellt,
   6 Aktivierungsnachweise statt 1 Nicht-Aufrufbarkeits-Test; kalenderinvariante feste
   Vergangenheitsdaten (2025-06-16/2025-12-20), kein `new DateTime(DateTime.UtcNow.Year, …)`. ✔
4. **Dokumentation** — `api.md` (Status + Werkzeug-Übersichtstabelle), `business-rules.md`
   (Regel auf aktivierten Stand), `scope-und-toolkatalog.md` (T41-Zeile, Vertragsabschnitt,
   §7-Übersichtstabelle). Vertragsinhalte unverändert. ✔
5. **Verifikation** — fokussierte Läufe grün; CI-Profil-Replikation und Vollsuites Teil von
   Schritt 10. ✔ (soweit hier prüfbar)

## Abweichungen/Entscheidungen mit Dokumentationspflicht

- **`McpReadOnlyToolsTests.LiveCatalog()` bewusst unverändert belassen:** Die nächstliegende
  Präzedenz (T39/T40-Zugänge in Schritt 4) erweiterte diese EP-02-Katalog-Momentaufnahme
  ebenfalls nicht; die Aktivierungsnachweise liegen stattdessen in den Integrationstests.
  Damit folgt dieser Schritt der etablierten Projektkonvention statt eine Parallelkonvention
  zu eröffnen.
- **`SinceVersion` = `katalog-v1`** (Default der Basisklasse): plandokumentierte
  Pre-Release-Konvention; im Abschlussbericht an den Projektleiter zur Gegenprüfung vorgelegt.
- **Descriptor-Test präzisiert:** `FmPortfolioAnalysisReportToolTests.Descriptor_DeclaresReadOnlyReportsScope`
  assertiert nun `katalog-v1` statt `null` — bewusste, im Plan verankerte Invertierung.

**Status: `Vollständig umgesetzt`**
