# Code-Review — Schritt 8 (MCP-Portfoliobericht, Issue #742)

Datum: 2027-01-01
Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-8-portfolio-report-vertrag`
Geprüfter Stand: vollständiger, noch nicht committeter Arbeitsstand aus Produktivcode, Tests und Dokumentation. Die Umgebung kann technisch keine Unteragenten starten; das Review wurde daher direkt im Feature-Prozess ausgeführt und diese Abweichung ist in `todo.md` dokumentiert.

## Ergebnis

**Status: Keine offenen Produktivcode-Befunde.**

Der Vertrag ist als nicht aktivierter MCP-Adapter sauber vom produktiven Dispatcher getrennt. Die zentralen Sicherheits- und Dateninvarianten — Owner-Scoping des gemeinsamen Servicepfads, nur `(Reports, Lesen)`, fail-closed bei datensatzscharfen Einschränkungen, keine MCP-eigene Finanzmathematik und keine produktive Aufrufbarkeit — sind code- und testseitig belegt.

## unbewiesen

- **Produktive Aktivierung:** Bewusst nicht geprüft und nicht erlaubt. Der Integrationsnachweis testet das Gegenteil: keine Katalogsichtbarkeit und `Err_Mcp_UnknownTool` bei `tools/call`. Die spätere positive End-to-end-Ausgabe über den produktiven Dispatcher ist Schritt 9.
- **Große Datenbestände / Laufzeitkosten von `forceRefresh`:** Die Kostenabschätzung ist dokumentiert; es gibt keinen Lasttest mit sehr großen Depots oder externer Providerlatenz. Das ist für diesen Vertrags-/Vorbereitungsschritt nicht erforderlich, weil keine neue Berechnung eingeführt wurde.
- **Vollständige Browser-/E2E-Suite:** Nicht erforderlich und nicht durchgeführt, weil kein UI-Anteil und keine produktive Tool-Aktivierung geändert wurde. Unit- und Integrationssuite sind vollständig grün.

## kaputt

- Keine offenen fachlichen oder Laufzeitdefekte gefunden.

## unbekannt / ausdrücklich zu eskalierende Präzisierung

- **Gemeinsame Cache-Schemaversion `"11"` statt unveränderter Version `"10"`:** Die ursprüngliche Scope-Abgrenzung verbot eine MCP-eigene Cacheversion oder Umgehung der bestehenden Version. Es wurde keine solche Sonderversion eingeführt. Allerdings musste das **gemeinsame** DTO-/Cacheschema von `"10"` auf `"11"` angehoben werden, weil der Vertrag den exakten `valuationDate` verbindlich verlangt und ansonsten bereits gültige alte Cachepayloads ohne dieses Feld technisch erfolgreich deserialisiert worden wären. Diese additive REST-Vertragserweiterung und die Cacheinvalidierung sind in Release Notes und Fachdokumentation transparent. Sie ist keine neue Finanzmathematik, aber eine bewusste Präzisierung der ursprünglichen Annahme „Schemaversion bleibt 10“ und muss im Abschlussbericht genannt werden.
- Keine weiteren vertragsrelevanten Unbekannten.

## Behobene oder präzisierte Punkte aus Implementierung und Review

| # | Punkt | Korrektur / Einordnung | Nachweis |
|---|---|---|---|
| F1 | Vier kalenderabhängige Testfälle nutzten feste oder relative Daten, die zum Jahreswechsel zukünftig wurden oder ins Vorjahr fielen. | Testdaten verwenden jetzt den aktuellen UTC-Kalendertag bzw. konsistente Buchungs-/Kursdaten; Produktregeln wurden nicht geändert. | `PortfolioAnalysisReportServiceTests_Reversals.cs`, `PortfolioAnalysisReportServiceTests.cs`; Unit-Suite 4361/4361 grün |
| F2 | Die erste Vertragsdokumentation verwendete erfundene `Eur`-Suffixe (`totalMarketValueEur`, `yearStartValueEur` usw.), die nicht der implementierten Projektion entsprechen. | Dokumentation korrigiert: Die Feldnamen bleiben die des gemeinsamen Berichtspfads; EUR wird berichtsweit über `reportingCurrency: "EUR"` dokumentiert. **Korrekturvermerk (Korrekturrunde 1, Abweichung A1): Diese Einordnung war falsch — die implementierte Projektion vergibt durchgehend `Eur`-Suffixe. Sie ist per Projektleiter-Entscheid verbindlich; die Vertragsdokumentation wurde in der Korrekturrunde an die Implementierung angeglichen.** | `Docs/help/mcp-server/api.md` |
| F3 | Der Plan nannte den Descriptor zunächst `FmPortfolioAnalysisReportToolDescriptor`; implementiert wurde das bestehende Benennungsmuster `FmPortfolioAnalysisReportDescriptor`. | Plan präzisiert, keine Codeabweichung vom Repositorymuster. | `plan.md`, `FmPortfolioAnalysisReportTool.cs:14` |
| F4 | Ältere Cachepayloads ohne `ValuationDate` hätten trotz nullable DTO-Mitglied technisch deserialisiert werden können und den verbindlichen Bewertungsstichtag unzuverlässig gemacht. | Gemeinsame Cache-Schemaversion auf `"11"` erhöht; alte Versionen `"7"`, `"9"`, `"10"` werden als Cache-Miss behandelt. | `PortfolioAnalysisReportCacheService.cs:23-28`, Cachetests `:111-145` |
| F5 | Die technische Erklärung beschrieb die 200er-Renderbegrenzung zunächst als DTO-/API-Begrenzung. | Dokumentation korrigiert: API/Cache/MCP enthalten vollständige Listen; nur Blazor-Listen rendern maximal 200 Einträge. | `Docs/help/wertpapiermanagement/ablauf-technisch.md` |
| F6 | Der erste Commitversuch wurde vom Repository-Hook wegen eines fehlenden `<returns>`-Tags am neuen Cache-Result-Record abgelehnt. | XML-Dokumentation ergänzt; nur Dokumentationskommentar, keine Verhaltensänderung nach den Testläufen. | `PortfolioAnalysisReportCacheResult.cs:5-13`; anschließender Hook-/Commitlauf |

## Selbst geprüfte Kerninvarianten

| Invariante | Fundstelle / Bewertung |
|---|---|
| Kein produktiver Katalogeintrag oder Dispatcher-Zugriff | `FmPortfolioAnalysisReport*` hat keinen Treffer in `McpServiceExtensions`; der Integrationstest `McpPortfolioAnalysisReportPublicationTests.cs:30-53` belegt fehlende `tools/list`-Sichtbarkeit und `Err_Mcp_UnknownTool`. |
| Deskriptor ist lesend und verlangt genau `(Reports, Lesen)` | `FmPortfolioAnalysisReportTool.cs:14-49`; `McpToolSecurityClass.Lesend` und ein einziges Required-Scope-Tupel. `SinceVersion` ist bewusst `null`, weil keine Katalogversion veröffentlicht wird. |
| Der Besitzer kommt nie aus Clientargumenten | Der Handler verwendet ausschließlich `context.Access.OwnerUserId` (`FmPortfolioAnalysisReportTool.cs:86`). Die Argumente enthalten keine Owner-/Benutzer- oder Datensatz-ID. |
| Vollsicht nutzt das effektive Scope-Profil, nicht nur persistierte Zeilen | `EnsureFullVisibilityAsync` ruft `_recordFilter.GetReadScopesAsync` auf (`:164-179`); dieser löst über `IMcpScopeEvaluator.GetEffectiveScopesAsync` Standardprofile und individuelle Zeilen auf und cached request-scoped (`McpRecordScopeFilter.cs`). Damit funktionieren filterlose Standardstufen ebenso wie individuelle Profile. |
| Fail-closed statt Teilbericht | Reports muss mindestens eine ungefilterte Zeile haben; für `Securities`, `SecurityCategories`, `Postings`, `Accounts` ist nur ein Bestand ausschließlich gefilterter Zeilen restriktiv. OR-Semantik bleibt erhalten (`FmPortfolioAnalysisReportTool.cs:164-179`). Tests `:154-227`. |
| Argumentvalidierung ist streng | Nur Objektargumente; unbekannte Top-Level-Properties, nicht-array `sections`, leere Arrays, Duplikate/unbekannte Werte und nicht boolesches `forceRefresh` erzeugen `Err_Mcp_InvalidArguments` (`:94-162`). |
| Kanonische Sections und Vollberichtsdefault | `CanonicalSections` in `McpPortfolioAnalysisReportProjection.cs:28-35`; fehlende/`null`-Sections liefern alle sechs Bereiche, Teilmengen werden kanonisch sortiert (`:51-98`). |
| Kein unbefülltes `Risk` | Die Projektion liest das DTO-Feld nicht und gibt kein `risk` aus; der Vollberichtstest assertiert `!TryGetProperty("risk")`. |
| Keine MCP-Finanzmathematik | `McpPortfolioAnalysisReportProjection` kopiert/serialisiert nur vorhandene DTO-Werte, sortiert deterministisch und formatiert Datumsangaben. FIFO, Rendite, Cashflow, Depotentwicklung und FX bleiben in `PortfolioAnalysisReportService`. |
| Vollständige Positions-/FIFO-Listen | `ProjectStructure` projiziert `allPositions` und alle `lots` ohne `take`/Pagination (`McpPortfolioAnalysisReportProjection.cs:136-184`). Der 200er-Wert ist nur UI-Rendergrenze und steht nicht im Vertragspfad. |
| `untrusted_data`-Wrapper für Text-/Stammdaten | Positionsnamen, Verteilungslabels und Inkonsistenznamen werden als `untrusted_data` ausgegeben (`McpPortfolioAnalysisReportProjection.cs:21-24`, `:136-184`, `:271-295`). IDs, Zahlen, Booleans und Datumsangaben bleiben strukturiert. |
| FX-Transparenz ohne stille 1:1-Korrektur | `fxQuality.positions[]` enthält native Währung/Preis/Preisdatum/Wert, EUR-Wert, Kurs, Kursdatum, Alter, manuelle Herkunft, Quelle, Ausschluss und Fehlstatus; `rateUsages[]` enthält angefragtes/tatsächliches Datum, Quelle, Fallback und Fehlen (`:208-269`). Fehlende Daten bleiben `null`/`true` statt numerisch geschönt zu werden. |
| Expliziter Bewertungsstichtag | `PortfolioAnalysisReportDto.ValuationDate` (`PortfolioAnalysisReportDto.cs:16-28`) wird vom gemeinsamen Service mit dem Berechnungsstichtag befüllt (`PortfolioAnalysisReportService.cs:103-106`) und im MCP-Vertrag als ISO-Kalendertag serialisiert (`McpPortfolioAnalysisReportProjection.cs:66`). |
| Gemeinsamer Cachepfad und erzwungene Neuberechnung | REST delegiert auf `GetPortfolioReportDetailedAsync(..., forceRefresh: false)` (`PortfolioAnalysisReportCacheService.cs:45-48`). `forceRefresh: true` umgeht nur die Cache-Leseverzweigung, nutzt dieselbe Berechnung, denselben Schlüssel und überschreibt denselben Eintrag (`:60-86`). |
| Keine Fachdatenmutation durch `forceRefresh` | Der Pfad ruft nur `GetPortfolioAnalysisReportAsync` und `ReportCacheEntry`-Persistenz auf; keine Postings-, Wertpapier-, Konto- oder FX-Stammdaten werden geschrieben. Provider-Kursabrufe des bereits bestehenden Berechnungspfads bleiben möglich und sind als Kosten dokumentiert. |
| Cache-Provenienz ist korrekt | Cache-Hit liefert `(CacheHit: true, RefreshForced: false)`; Neuberechnung `(false, forceRefresh)` (`PortfolioAnalysisReportCacheService.cs:60-86`). Tests belegen Cachehit, Force-Refresh und gemeinsame Wiederverwendung des aktualisierten Eintrags (`PortfolioAnalysisReportCacheServiceTests.cs:213-272`). |
| Alte Cachepayloads werden fail-closed verworfen | Exakter Vergleich `entry.Parameter == CacheSchemaVersion` (`PortfolioAnalysisReportCacheService.cs:60`); Version `"11"` dokumentiert. |
| Leerer Depotbestand bleibt ehrlich | Leere Listen bleiben `[]`, numerische Gesamtwerte `0`; nullable Berechnungs-/Qualitätswerte bleiben `null`. Test `FmPortfolioAnalysisReportToolTests.cs:229-256`. |

## Widerlegte oder nicht als Defekt bestätigte Verdachtspunkte

- **„Ein Standard-Freigabelevel ohne persistierte Scope-Zeilen würde immer fälschlich fail-closed“:** widerlegt. Die Prüfung nutzt `McpRecordScopeFilter`/`IMcpScopeEvaluator` und damit das effektive Profil, nicht direkt die leere persistierte `McpAccess.Scopes`-Collection. Positive Tests laufen mit dem Standard-Analyseprofil.
- **„`forceRefresh` sei ein paralleler REST-Schreibpfad“:** widerlegt. Es ist eine interne Application-Service-Überladung; der öffentliche REST-Endpunkt ruft weiterhin nur den unerzwungenen Pfad auf. Die detaillierte Methode schreibt ausschließlich den bestehenden internen Berichtscache.
- **„Die Auswahl einzelner Sections verletze die Ganzes-oder-Fehler-Regel“:** nicht übernommen. Die Regel betrifft datensatzscharfe Teilsichten. `sections` ist eine explizit freigegebene logische Bereichsauswahl mit vollständigen Daten innerhalb jedes Bereichs.
- **„`price: 0` bei fehlendem Wertpapierkurs sei ein realer Kurs“:** widerlegt durch den verbindlich dokumentierten Missing-Marker `priceAsOf: null`; die Projektion erzeugt keinen Ersatzkurs und dokumentiert fehlende FX-Kurse zusätzlich über `fxAsOf`/`missingFxRate` beziehungsweise `rateDate`/`isMissing`.
- **„Die 200er-Begrenzung verletze die vollständige FIFO-Aufschlüsselung“:** widerlegt. Diese Begrenzung existiert nur bei der Blazor-Darstellung; der DTO-/MCP-Pfad enthält alle Positionen und Lots.

## Testqualität

- `FmPortfolioAnalysisReportToolTests` enthält 19 direkte Handler-/Projektionsfälle: Descriptor, Vollbericht, Sections-Auswahl und kanonische Ordnung, Cache-/Refresh-Metadaten, Force-Refresh-Delegation, sechs invalide Argumentfälle, Reports-only, ungefilterte Reports-Zeile, gefilterte Quellsichten, OR-Semantik, Empty-Depot-Semantik, expliziter `ValuationDate` und vollständige FIFO-Lot-Ausgabe.
- `PortfolioAnalysisReportCacheServiceTests` enthält 9 Fälle/Ausprägungen zum bestehenden und erweiterten Cachepfad, darunter Schemaversionen `"7"`, `"9"`, `"10"` als Miss sowie Cachehit/Force-Refresh/geteilte Aktualisierung.
- `McpPortfolioAnalysisReportPublicationTests` prüft die echte produktive Web-/MCP-Strecke und ist im finalen Integrations-TRX als `Passed` verzeichnet.
- Die Tests spiegeln nicht nur Implementierungsdetails: Sie assertieren öffentliche Vertragsnamen, Fehlercodes, Serialisierungsform, Vollständigkeit und Sicherheitsgrenzen.

## Nichtfunktionale Prüfungen

- `git diff --check`: Exit 0; nur bekannte CRLF-Hinweise, keine Whitespace-/Konfliktmarkerfehler.
- `inventory/test-results/review/nonfunctional-scan.txt`: alle Prüfungen PASS (keine root-absoluten internen Ziele, keine eingebetteten Secrets, keine produktive Tool-Registrierung, erwartete Zielorte, maschinell ausgewertete TRX-Zähler).
- Keine neue Persistenz/EF-Migration und damit keine Backup-Vollständigkeitsänderung.
- Keine neuen Enum-Mitglieder; `EnumCoverageTests` ist nicht betroffen.
- Keine UI-/Razor-/Lokalisierungs-/Ribbon-Änderung und keine irreversible Aktion.
- Keine neue NuGet-/npm-/`external/`-Abhängigkeit (`license-check.md`).

## Selbst ausgeführte Nachweise

| Befehl / Nachweis | Ergebnis |
|---|---|
| XML-Auswertung `FinanceManager.Tests/TestResults/final-step8/final-unit.trx` | 4361/4361 grün, 0 fehlgeschlagen, 0 übersprungen |
| XML-Auswertung `FinanceManager.Tests.Integration/TestResults/final-step8/final-integration.trx` | 309/309 grün, 0 fehlgeschlagen, 0 übersprungen |
| `McpPortfolioAnalysisReportPublicationTests` im Integrations-TRX | `Passed` |
| CI-nahes warnings-as-errors-Buildprofil | Exit 0, 0 Fehler; nur freigegebene Bestandswarnungen |
| `dotnet format FinanceManager.sln --verify-no-changes --no-restore --severity error` | Exit 0 |
| Restore | Exit 0 |
| NuGet-Vulnerability-Scan | Exit 0, 9 Projekte, keine Vulnerability-Einträge, leeres stderr |
| Node-/Workflow-/Playwright-Guards | 54/54 grün |
| Coverage der Unit-Suite | Line 86,3 %, Branch 61,9 %; relevante neue Kerndateien überwiegend 90–100 % Line-Coverage (`coverage-summary.txt`) |

## Geprüfte Dateien

Produktivcode und Verträge:
- `FinanceManager.Application/Portfolio/IPortfolioAnalysisReportCacheService.cs`
- `FinanceManager.Application/Portfolio/PortfolioAnalysisReportCacheResult.cs`
- `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportCacheService.cs`
- `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportService.cs`
- `FinanceManager.Shared/Dtos/Portfolio/PortfolioAnalysisReportDto.cs`
- `FinanceManager.Web/Mcp/Tools/FmPortfolioAnalysisReportTool.cs`
- `FinanceManager.Web/Mcp/Tools/McpPortfolioAnalysisReportProjection.cs`

Tests:
- `FinanceManager.Tests/Web/Mcp/Tools/FmPortfolioAnalysisReportToolTests.cs`
- `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportCacheServiceTests.cs`
- `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests.cs`
- `FinanceManager.Tests/Infrastructure/Portfolio/PortfolioAnalysisReportServiceTests_Reversals.cs`
- `FinanceManager.Tests.Integration/Mcp/McpPortfolioAnalysisReportPublicationTests.cs`

Dokumentation:
- `Docs/help/mcp-server/api.md`
- `Docs/help/mcp-server/business-rules.md`
- `Docs/help/wertpapiermanagement/api.md`
- `Docs/help/wertpapiermanagement/ablauf-technisch.md`
- `Docs/help/wertpapiermanagement/business-rules.md`
- `Docs/help/wertpapiermanagement/datenmodell.md`
- `Docs/planung/mcp-integration/scope-und-toolkatalog.md`
- `Docs/RELEASE_NOTES.md`
- `changes.log`

## Abschlussbewertung

Die Implementierung ist fachlich und technisch konsistent. Es verbleiben keine offenen Codebefunde. Die einzige bewusste Scope-Präzisierung ist die gemeinsame Cacheschema-Erhöhung für den verbindlich exakten Bewertungsstichtag; sie ist dokumentiert, getestet und verhindert die Auslieferung unvollständiger alter Cachepayloads. Die produktive Aktivierung bleibt ausdrücklich Schritt 9 vorbehalten.
