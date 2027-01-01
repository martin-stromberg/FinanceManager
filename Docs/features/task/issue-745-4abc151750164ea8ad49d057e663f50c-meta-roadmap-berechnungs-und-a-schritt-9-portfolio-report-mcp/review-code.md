# Code-Review — Schritt 9 (Aktivierung MCP-Portfoliobericht, Issue #742)

Datum: 2027-01-01
Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-9-portfolio-report-mcp`
Geprüfter Stand: vollständiger, noch nicht committeter Arbeitsstand aus Produktivcode, Tests und Dokumentation. Die Umgebung kann technisch keine Unteragenten starten; das Review wurde direkt im Feature-Prozess ausgeführt (dieselbe dokumentierte Abweichung wie in Schritt 8).

Prüfgegenstand ist ausschließlich die Schritt-9-Änderung (Aktivierung): `git diff` gegen den Schritt-8-Endstand. Der in Schritt 8 bereits vollständig reviewte Vertrag/Handler/die Projektion ist nicht Gegenstand, soweit er unverändert blieb — verifiziert: Die einzigen Produktivcode-Änderungen an `FmPortfolioAnalysisReportTool.cs` sind XML-Dokumentationstexte und die Entfernung des `SinceVersion`-Overrides (jetzt Basiskonvention `katalog-v1`). Keine Zeile Berechnungs-, Validierungs- oder Scope-Logik wurde angefasst.

## Ergebnis

**Status:** Keine Befunde

Die Aktivierung besteht wie geplant aus genau zwei Registrierungszeilen (Descriptor singleton, Handler scoped) in `McpServiceExtensions.cs`, den dazu passenden Dokumentations-/Kommentarangleichungen und der Invertierung der Publication-Tests. Die DI-Lifetimes entsprechen exakt dem Muster aller anderen MCP-Tools (Descriptor singleton, Handler scoped). Die Registrierungsreihenfolge reiht den Descriptor direkt hinter den zuletzt aktivierten Analysewerkzeugen (T38–T40) ein; der Handler steht in der analogen Handler-Reihenfolge — konsistent mit der bestehenden Katalogreihenfolge.

## Geprüfte Kerninvarianten der Aktivierung

| Invariante | Fundstelle / Bewertung |
|---|---|
| Vertrag unverändert aktiviert | Kein Diff an Schema (`JsonSchema`-Konstante), `RequiredScopes` (weiterhin ausschließlich `(Reports, Lesen)`), `SecurityClass.Lesend`, Argumentvalidierung, Vollsichtmatrix oder Projektion. Diff-Befund: nur Kommentare/Description-Text und `SinceVersion`. |
| `SinceVersion`-Entscheidung korrekt | Der Schritt-8-Zustand `SinceVersion => null` war die Vorbereitungskonvention („noch nicht veröffentlicht"). Nach der Aktivierung gilt die Pre-Release-Katalogkonvention aller anderen Tools: kein Override, aktive Registry-Version `katalog-v1` — verifiziert an `McpToolRegistry.Version` und am T39/T40-Vorbild (ebenfalls kein Override). Unit-Test assertiert jetzt `"katalog-v1"` und dokumentiert die Konvention. |
| Description ohne Vorbereitungsvorbehalt | Die vorherige Klausel „Prepared contract: not registered or publicly callable…" ist entfernt; der Rest der maschinell relevanten Vertragsbeschreibung (Scope, forceRefresh-Semantik, FX-Metadaten) ist unverändert — KI-Clients sehen denselben Vertrag wie dokumentiert. |
| Tests prüfen Verhalten, nicht Implementierung | Die sechs invertierten Publication-Tests laufen über echte HTTP-JSON-RPC-Roundtrips gegen die produktive `/mcp`-Strecke (TestWebApplicationFactory), inklusive REST-Vergleich über `/api/portfolio/analysis-report`. Keine Interna der DI oder des Dispatchers werden ausgespäht. |
| Kalenderinvarianz der Testdaten | Fixe Vergangenheitsdaten (Kauf 2025-06-16, Kurs 2025-12-20): Der Positionswert ist zu jedem späteren Bewertungstag eindeutig; kein `DateTime.UtcNow`-abhängiges Datum in den neuen Testdaten. |
| Secrets/Passwörter | Testpasswort `"Secret123"` folgt dem bestehenden Integrationstest-Muster; keine echten Secrets. |
| Fail-closed-Nachweise | `Err_Mcp_ScopeDenied` (Zugriff ohne Reports-Lesen) und `Err_Mcp_ReportVisibilityRestricted` (ausschließlich gefilterte Scope-Zeilen) werden über die produktive Strecke assertiert — nicht nur im Direkttest. |
| Kein toter Code | Der einzige entfernte Produktivcode ist der `SinceVersion`-Override; alle übrigen Schritt-8-Artefakte bleiben in Benutzung. Die alte Schritt-8-Invertierungserwartung (`Err_Mcp_UnknownTool`) ist vollständig aus der Testsuite entfernt — kein verwaister Testcode. |
| Testqualität | Ein fachlicher Fall pro Testmethode (Sichtbarkeit+Vollbericht, Sections-Teilmenge, invalide Argumente, ScopeDenied, VisibilityRestricted, REST-Gleichheit); Arrange-Act-Assert erkennbar; Hilfsmethoden (`RegisterAndSeedDepotAsync`, `CreateScopedAccessTokenAsync`, `CallRawAsync`) vermeiden Duplikation. |

## unbewiesen

- **E2E-/Browser-Suite:** nicht erforderlich und nicht durchgeführt — kein UI-Anteil; die reale Protokollabnahme über `tools/list`/`tools/call` ist durch die Integrationstests auf der echten produktiven MCP-Strecke gegeben (stärkerer Nachweis als ein Browser-Test für diesen Vertragsgegenstand).
- **Laufzeitverhalten bei sehr großen Depots während `forceRefresh` über die produktive Strecke:** nicht lastgetestet; keine neue Berechnungslogik gegenüber dem in Schritt 8 reviewten Stand.

## kaputt

- Keine.

## unbekannt

- Keine vertragsrelevanten Unbekannten. Die `SinceVersion`-Klärungsfrage aus der Schritt-8-Review („dann passende SinceVersion-Veröffentlichungsmetainformation") ist mit der Pre-Release-Katalogkonvention beantwortet und testseitig verankert.

## Geprüfte Dateien

Produktivcode und Tests (vollständig gelesen):
- `FinanceManager.Web/Extensions/McpServiceExtensions.cs` (Diff: 4 Zeilen Registrierung + Kommentar)
- `FinanceManager.Web/Mcp/Tools/FmPortfolioAnalysisReportTool.cs` (Diff: nur Dokumentation/`SinceVersion`)
- `FinanceManager.Tests/Web/Mcp/Tools/FmPortfolioAnalysisReportToolTests.cs` (Diff: Klassenkommentar + SinceVersion-Assert)
- `FinanceManager.Tests.Integration/Mcp/McpPortfolioAnalysisReportPublicationTests.cs` (vollständig invertiert, 6 Tests)

Dokumentation (gegen den Vertrag gegengeprüft):
- `Docs/help/mcp-server/api.md`
- `Docs/help/mcp-server/business-rules.md`
- `Docs/planung/mcp-integration/scope-und-toolkatalog.md`
- `Docs/RELEASE_NOTES.md`
- `changes.log`

## Abschließendes Review des endgültigen Diffs (vor dem Commit)

Datum: 2027-01-01, nach Fertigstellung aller Dokumentations- und Nachweisartefakte.

Der endgültige Gesamtdiff wurde abschließend vollständig durchgesehen (`git status`/`git diff`):

- **Produktivcode:** unverändert nur die zwei DI-Registrierungszeilen samt Kommentar sowie die
  dokumentierten Kommentar-/Metadatenangleichungen in `FmPortfolioAnalysisReportTool.cs`
  (kein Override von `SinceVersion`, keine Logikänderung).
- **Tests:** ausschließlich die invertierten Publication-Integrationstests und die zwei
  plandokumentierten Präzisierungen im Descriptor-Unit-Test/Klassenkommentar.
- **Dokumentation:** `api.md`, `business-rules.md`, `scope-und-toolkatalog.md`, `changes.log`,
  `RELEASE_NOTES.md` (en/de) — alle gegen den aktivierten Vertrag gegengeprüft, keine
  verbliebene „nicht aktiviert"-Behauptung im aktiven Dokumentationsbestand (verifiziert per
  Volltextsuche über `FinanceManager.*`-Quellen und `Docs/help`/`Docs/planung`).
- **Lifecycle-Artefakte:** Nachweise in `inventory/test-results/` entsprechen dem
  Schritt-8-Ablagemuster (TRX in `final/`, kuratierte Logs/Summaries, keine großen Rohdumps).
- **Keine unbeabsichtigten Dateien:** `node_modules`, `TestResults`-Ausgaben der Testprojekte
  und Build-Artefakte sind gitignoriert; der diff enthält keine generierten Dateien.

**Status des Abschlussreviews: Keine Befunde.** Der endgültige Diff entspricht exakt dem
geprüften und getesteten Stand.
