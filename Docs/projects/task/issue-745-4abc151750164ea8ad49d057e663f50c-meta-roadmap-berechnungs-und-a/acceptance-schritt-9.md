# Betriebsabnahme Schritt 9 — MCP-Aktivierung `fm_portfolio_analysis_report`

**Prüfer:** unabhängiger Abnahmeagent (keine Implementierungsbeteiligung)
**Datum:** 2027-01-01
**Gegenstand:** Worktree `wt-schritt-9`, Branch `task/issue-745-…-schritt-9-portfolio-report-mcp`, Implementierungscommit `bb5a6188`, Basis Vergleichsstand `976cd867` (Schritt-8-Merge)

## Statusurteil: **erfüllt**

Die Schrittanforderung ist in allen geprüften Punkten nachgewiesen. Es wurden keine Abweichungen gefunden, die die Abnahme blockieren. Eine niedrigschwellige Beobachtung betrifft ein vorab existierendes, nicht im Schritt-9-Diff liegendes Wire-Protokoll-Detail (siehe unten).

---

## Beurteilung je Kriterium

### 1. Aktivierungsvollständigkeit — erfüllt

- `FinanceManager.Web/Extensions/McpServiceExtensions.cs` (+4 Zeilen): Descriptor als **Singleton** (`IMcpToolDescriptor`) und Handler als **Scoped** (`IMcpToolHandler`) registriert — exakt dasselbe Muster wie die benachbarten Tools (`FmSecuritiesAnalysis…` etc.), konsistent.
- Die Publication-Tests (`FinanceManager.Tests.Integration/Mcp/McpPortfolioAnalysisReportPublicationTests.cs`) sind **echte End-to-end-Nachweise, kein Schein**: `TestWebApplicationFactory` mit produktivem DI-Graph, echte HTTP-POSTs nach `/mcp` mit JSON-RPC-Envelope (`tools/list`, `tools/call`), PAT-Erzeugung über den produktiven REST-Endpunkt `POST /api/mcp-accesses` mit JWT-Auth, PAT als Bearer am `/mcp`-Endpunkt. Seeding erfolgt über echten `AppDbContext` aus dem Factory-ServiceProvider. Die Klasse wurde invertiert: In Schritt 8 war sie ein Negativguard („nicht gelistet, `Err_Mcp_UnknownTool`"), jetzt positive Aktivierungsabnahme mit 6 Facts — netto +5 Integrationstests, wie behauptet.
- Selbst ausgeführt: `dotnet test FinanceManager.Tests.Integration --filter "FullyQualifiedName~McpPortfolioAnalysisReportPublicationTests"` → **6/6 bestanden, Exit 0** (9,9 s). Die Log-Ausgabe zeigt reale Benutzerregistrierungen pro Test — die Tests laufen wirklich über den Host.

### 2. Numerische Gleichheit mit REST — erfüllt, belastbar

`PortfolioAnalysisReport_MatchesRestResult_Numerically` vergleicht **echte Zahlen beider Wire-Pfade** am selben Datenstand, nicht nur Strukturen:
- `totalMarketValue`/`investedCapital`/`unrealizedGainLoss` (REST) gegen die `…Eur`-Felder (MCP) als `decimal`-Gleichheit,
- Positionsgleichheit inkl. `securityId`-GUID, `marketValue`, `unrealizedGainLoss`,
- **FIFO-Lots** (`quantity`, `costPerUnit`, `totalCost`) im Einzelvergleich,
- Performance (`timeWeightedReturn`, `ytdReturn`) und Cashflow (`netDeposits/netDividendsCurrentYear`).
Zusätzlich assertiert der Listing-Test harte Kalender-invariante Sollwerte (10 × 120 = 1200) und `untrusted_data`-Wrapping. Das ist inhaltlich belastbar.

### 3. Kein Vertragsdrift — erfüllt

Der komplette Produktiv-Diff `976cd867..bb5a6188` umfasst nur 4 Dateien: die zwei Registrierungszeilen, den Descriptor-Kommentar/`SinceVersion`-Override-Entfernung und die zwei Testdateien. **Null Änderungen** an `McpPortfolioAnalysisReportProjection.cs`, `FinanceManager.Application`, `Domain`, `Infrastructure`, `Shared` — keine Berechnungs-, Validierungs- oder Projektionslogik angefasst. Der Input-Schema-String im Descriptor ist byteidentisch zum Schritt-8-Stand (Diff zeigt nur XML-Doc-Kommentare und Description-Satz).

**`SinceVersion`-Verzicht ist katalogkonform:** Kein anderes Tool überschreibt `SinceVersion` (grep über `FinanceManager.Web` belegt: nur die virtuelle Basismethodik in `McpToolRegistry.cs:33` mit Default `katalog-v1`, `Version` in Zeile 57). Schritt 8 hatte `SinceVersion => null` als „nicht im Katalog"-Signal; die Entfernung stellt die Katalogkonvention aller Tools wieder her. Der Unit-Test assertiert nun explizit `"katalog-v1"`. Die Begründung ist im Code-Kommentar und im Katalogdokument (`scope-und-toolkatalog.md`: „Pre-Release-Konvention: kompatible Zugänge erhöhen die Katalogversion erst mit versionierten Releases") dokumentiert — konsistent.

### 4. Fail-closed-Evidenz — erfüllt

- **ScopeDenied:** Access mit nur `(Accounts, Lesen)` → Test assertiert das JSON-RPC-**error**-Objekt mit exakt `data.code == "Err_Mcp_ScopeDenied"` — hart verdrahtet, keine generische Fehlererwartung.
- **VisibilityRestricted:** Access mit ungefiltertem `(Reports, Lesen)` plus ausschließlich gefilterter Securities-Zeile → assertiert `isError: true`, Text enthält „full visibility", **kein `structuredContent`** (Anti-Leck). Der Handler (`FmPortfolioAnalysisReportTool.cs:170-185`) wirft `McpToolException("Err_Mcp_ReportVisibilityRestricted", …)`; die Vollsicht-Matrix über `Securities/SecurityCategories/Postings/Accounts` ist unverändert aus Schritt 8.
- **InvalidArguments:** leeres `sections`-Array und unbekanntes Top-Level-Argument → jeweils `isError: true`.
- Einschränkung/Beobachtung (siehe unten): Der stabile Code steht bei `isError`-Ergebnissen protokollbedingt nicht im Wire-Text — der Test assertiert das maximal Mögliche.

### 5. Doku-Konsistenz — erfüllt

- `api.md`: Tool in der `Lesend`-Klassenliste aufgenommen; Abschnitt von „Vorbereiteter, noch nicht aktivierter Vertrag" auf „Read-only Vertrag … produktiv aktiviert" umgestellt; Vertragsdetails (Argumente, `forceRefresh`-Semantik, Fail-closed-Matrix) unverändert.
- `business-rules.md`: Regel von „bleibt unaufrufbar" auf „aktivierter read-only Vertrag" aktualisiert, Umsetzungszeile jetzt „registrierter Handler".
- `scope-und-toolkatalog.md`: T41-Zeile aktiviert, Scope-Tabelle ergänzt (`(Reports, Lesen) | lesend | Analyse`).
- grep nach „nicht registriert"/„nicht aktiviert" in den drei Dokumenten: **keine Restwidersprüche**.

### 6. Stichproben selbst ausgeführt — erfüllt

| Nachweis | Ergebnis |
|---|---|
| `McpPortfolioAnalysisReportPublicationTests` (Integration, echter Lauf) | **6/6 bestanden, Exit 0** |
| `FmPortfolioAnalysisReportToolTests` (Unit, echter Lauf) | **19/19 bestanden, Exit 0** |
| TRX-Artefakte maschinell plausibilisiert | Unit-TRX: `<Counters total="4361" … passed="4361" failed="0">`, exakt **4361× `outcome="Passed"`**, 0 andere Ergebnisse. Integration-TRX: `total="314" passed="314" failed="0"`, exakt **314× Passed**. Alle 6 Publication-Testnamen im TRX mit `outcome="Passed"` einzeln gefunden. Laufzeitstempel 2027-01-01T17:03–17:13, reale Einzeltest-Dauern — keine Kopierartefakte. |
| Warnings-as-Errors | `WAE_EXIT:0`, „158 Warnung(en), 0 Fehler" — Schritt-8-Doku (`schritt-8…/test-results.md:36`) belegt **dieselbe Zahl 158** bereits für Schritt 8, also keine neue Warnung. |
| `dotnet format` | `format-final.exit` = 0 |
| Node-Guards | `pass 54 / fail 0`, `NPM_EXIT:0` |
| Coverage | coverage-summary.txt: Unit-Lauf 86,3 % Line; gemergt (ReportGenerator über beide Cobertura-Dateien) **89,3 %** lt. test-results.md:41 — Vertragskerndateien 88,9–91,3 % Line. Zahl plausibel und intern konsistent dokumentiert; ReportGenerator-Mischung nicht eigenhändig nachgerechnet (Zeitbudget), aber Cobertura-Rohdaten als Artefakt vorhanden. |

### 7. Kein Scope-Creep — erfüllt

- Diff gegen `FinanceManager.Web/Components` und `wwwroot`: **leer** — keine UI-Änderung.
- Keine neue generische Query-/Reporting-Engine: Der Handler delegiert ausschließlich an den bestehenden `IPortfolioAnalysisReportCacheService.GetPortfolioReportDetailedAsync`; `forceRefresh` ist ein boolescher Durchreicheparameter desselben Pfads, keine Fachdatenänderung (Test assertiert Wertgleichheit nach Refresh).
- Keine Schreiboperationen: `SecurityClass = Lesend`, Scope-Tupel ausschließlich `(Reports, Lesen)`; keine Mutation im Handler.
- `git status --porcelain` sauber (keine uncommitteten Änderungen).

---

## Abweichungen / Beobachtungen

### Beobachtung (niedrig, nicht schritt-9-verursacht): Fehlercode nicht im `isError`-Wire-Text

`McpEndpointExtensions.cs` (ca. Zeile 400-405) serialisiert Tool-Fehler als `content[0].text = outcome.ErrorMessage` — der stabile Code (`Err_Mcp_ReportVisibilityRestricted`, `Err_Mcp_InvalidArguments`) steht im `McpDispatchResult.ErrorCode`, wird aber **nicht auf die Wire** geschrieben; sichtbar ist nur die Meldung. `api.md` Zeile 195 behauptet „dort stehen der stabile Code und die Meldung" — das ist für den interaktiven Direktpfad so nicht zutreffend. **Bewertung:** Die Datei liegt nicht im Schritt-9-Diff, das Verhalten ist systemweit und vorbestehend, die Tests assertieren die maximal verfügbare Evidenz (isError + charakteristischer Meldungstext + Anti-Leck). Kein Abnahmehindernis, aber als Doku-/Protokoll-Präzisierung einem späteren Katalog- oder Wartungsschritt zuzuführen.

### Keine weiteren Abweichungen

- Numerische-Gleichheits-Test, Fail-closed-Verdrahtung, Doku-Stand und TRX-Nachweise sind stichhaltig.
- Die behaupteten Gesamtnachweise (4361/4361, 314/314, 158 Warnungen, format 0, Node 54/54) konnten allesamt gegen maschinenlesbare Artefakte verifiziert werden; die zwei kritischsten Testklassen wurden eigenhändig grün nachgelaufen.

---

## Selbst ausgeführte Kommandos (Nachweis)

1. `git diff 976cd867 bb5a6188` (Vollreview der Produktiv- und Testdateien, Docs, Statistik)
2. `dotnet test FinanceManager.Tests.Integration --filter "FullyQualifiedName~McpPortfolioAnalysisReportPublicationTests"` → 6/6 Passed, Exit 0
3. `dotnet test FinanceManager.Tests --filter "FullyQualifiedName~FmPortfolioAnalysisReportToolTests"` → 19/19 Passed, Exit 0
4. TRX-Counter-vs-Ergebniselemente-Vergleich per grep (4361/4361 bzw. 314/314 konsistent, 6 Publication-Tests einzeln als Passed belegt)
5. grep-Verifikationen: `SinceVersion`-Konvention über alle Tools, `Err_Mcp_*`-Klassifikation im Handler, Restwiderspruchssuche in der Doku, UI-Diff-Leere

**Endurteil: erfüllt.** Die externe REST-/Live-Verifikation gegen eine laufende Instanz ist definitionsgemäß nicht Teil dieser Diff-/Test-basierten Abnahme und bleibt dem vorgesehenen Gesamtabnahmeprozess des Meta-Projekts vorbehalten; innerhalb des Schrittrahmens liegen alle geforderten Nachweise vor.
