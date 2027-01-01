# Umsetzungsreview — Schritt 8 (MCP-Portfoliobericht, Issue #742)

Datum: 2027-01-01
Geprüft: `plan.md` gegen die implementierte Änderung und `requirement.md`; zusätzlich Stichproben der finalen Vertrags-/Cache-Dokumentation.

## Ergebnis

**Die Umsetzung erfüllt den Plan und die fachliche Anforderung.** Die zentralen Schutzbedingungen sind eingehalten: kein produktiver Katalogeintrag, keine produktive `tools/call`-Aufrufbarkeit, keine neue Finanzmathematik, kein UI-Eingriff und keine Closing-Referenz auf Issue #742.

Eine bewusste, im Abschluss zu nennende Präzisierung gibt es beim Cacheschema: Die ursprüngliche Scope-Abgrenzung nannte die bestehende Schemaversion `"10"`. Für den verbindlich exakten `valuationDate`-Vertrag wurde das **gemeinsame** REST-/MCP-Cacheschema auf `"11"` erhöht, weil ansonsten bereits gültige Alt-Cachepayloads ohne dieses Feld technisch deserialisierbar gewesen wären und der Bewertungsstichtag nicht mehr zuverlässig belegt werden könnte. Es wurde **keine** MCP-eigene oder parallele Cacheversion eingeführt; REST und MCP verwenden weiterhin exakt denselben Schlüssel, dieselbe Gültigkeit, dieselbe Zeile und denselben Berechnungspfad. Die Erhöhung ist in den Release Notes und der Wertpapierdokumentation ausdrücklich dokumentiert.

Während der Endprüfung wurde außerdem eine Dokumentationsabweichung an den MCP-Feldnamen gefunden und korrigiert: Die Bereichsfelder behalten die Namen des gemeinsamen Berichtspfads (`totalMarketValue`, `netDepositsCurrentYear`, `yearStartValue` usw.); die EUR-Zugehörigkeit wird berichtsweit über `reportingCurrency: "EUR"` dokumentiert statt erfundene `Eur`-Suffixe zu verwenden.

> **Korrekturvermerk (Korrekturrunde 1, Abweichung A1):** Diese damalige Feststellung war falsch. Die unabhängige Abnahme hat bestätigt, dass die implementierte und getestete Projektion (`McpPortfolioAnalysisReportProjection`) durchgehend `Eur`-Suffixe vergibt (`totalMarketValueEur`, `netDepositsCurrentYearEur`, `yearStartValueEur` usw.). Die Projektleitung hat die implementierte Konvention als verbindlich festgelegt; die Vertragsdokumentation wurde in der Korrekturrunde an die Implementierung angeglichen. Verbindliche Regel: Alle EUR-Betragsfelder tragen das `Eur`-Suffix; native Werte stehen nur in `fxQuality` und sind dort ausdrücklich als nativ gekennzeichnet.

## Checkliste des Plans

| Planpunkt | Nachweis | Status |
|---|---|---|
| Gemeinsame Cache-Metadatenabfrage statt MCP-Sonderpfad | `IPortfolioAnalysisReportCacheService.GetPortfolioReportDetailedAsync` (`FinanceManager.Application/Portfolio/IPortfolioAnalysisReportCacheService.cs:30`); Implementierung und gemeinsamer Schlüssel/Cacheeintrag in `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportCacheService.cs:51-86`; REST-Methode delegiert in `:45-48` | Erfüllt |
| `forceRefresh` umgeht nur lesbare Cacheverwendung und schreibt denselben Eintrag neu | `PortfolioAnalysisReportCacheService.cs:60-86`; Tests `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportCacheServiceTests.cs:213-272` | Erfüllt |
| Descriptor mit finalem Namen, lesend, nur `(Reports, Lesen)` | `FinanceManager.Web/Mcp/Tools/FmPortfolioAnalysisReportTool.cs:14-49`; Deskriptortest `FmPortfolioAnalysisReportToolTests.cs:23-34` | Erfüllt |
| Kein produktiver Registrierungseintrag | Keine Treffer für `FmPortfolioAnalysisReport*` in `McpServiceExtensions`; Integrationstest `FinanceManager.Tests.Integration/Mcp/McpPortfolioAnalysisReportPublicationTests.cs:30-53` belegt fehlende Sichtbarkeit und `Err_Mcp_UnknownTool` | Erfüllt |
| Argumentvertrag `sections`/`forceRefresh` | Schema in `FmPortfolioAnalysisReportTool.cs:25-45`; Validierung in `:94-162`; sechs invalide Argumentfälle in `FmPortfolioAnalysisReportToolTests.cs:135-152` | Erfüllt |
| Vollbericht als Default und kanonische Reihenfolge | `FmPortfolioAnalysisReportTool.cs:138-151`; `McpPortfolioAnalysisReportProjection.cs:28-35`; Tests `:37-114` | Erfüllt |
| Vollsicht fail-closed | `FmPortfolioAnalysisReportTool.cs:164-181`; Tests `:154-227` einschließlich OR-Semantik und fehlender Quellzeilen | Erfüllt |
| JSON-Projektion ohne `Risk` | `McpPortfolioAnalysisReportProjection.cs:51-98`; Tests prüfen u. a. Abwesenheit von `risk` (`FmPortfolioAnalysisReportToolTests.cs:68-69`) | Erfüllt |
| Vollständige unpaginierte Positions- und FIFO-Lot-Listen | `McpPortfolioAnalysisReportProjection.cs:136-184`; Vollständigkeitstest `FmPortfolioAnalysisReportToolTests.cs:274-293` | Erfüllt |
| FX-Qualität inklusive nativer Werte, `fxStale`, `fxAsOf`, `rateUsages` und fehlender Kurse | `McpPortfolioAnalysisReportProjection.cs:92`, `:208-269`; Tests `:84-114`, `:229-256` | Erfüllt |
| `untrusted_data`-Wrapper für Stammdaten-/Anzeigenamen | `McpPortfolioAnalysisReportProjection.cs:21-24` sowie Positions-, Breakdown-, Verteilungs- und Datenqualitätsprojektionen; Tests `:37-82` | Erfüllt |
| Expliziter Bewertungsstichtag | `PortfolioAnalysisReportDto.ValuationDate` (`FinanceManager.Shared/Dtos/Portfolio/PortfolioAnalysisReportDto.cs:16-28`); Befüllung `PortfolioAnalysisReportService.cs:106`; MCP-Ausgabe `McpPortfolioAnalysisReportProjection.cs:66`; Test `FmPortfolioAnalysisReportToolTests.cs:257-271` | Erfüllt, mit oben dokumentierter Cacheschema-Präzisierung |
| Keine neue Finanzmathematik | Die Projektion enthält nur DTO-Zugriffe/Formatierung; die Berechnung bleibt in `PortfolioAnalysisReportService`; kein neuer FIFO-/Rendite-/Cashflow-Code im MCP-Tool | Erfüllt |
| Vertragsdokumentation und Missing-Marker | `Docs/help/mcp-server/api.md`, `Docs/help/mcp-server/business-rules.md`, `Docs/planung/mcp-integration/scope-und-toolkatalog.md` | Erfüllt |
| Wertpapierdokumentation zu REST-`ValuationDate`, Cachepfad und Render-/API-Listengrenze | `Docs/help/wertpapiermanagement/api.md`, `business-rules.md`, `datenmodell.md`, `ablauf-technisch.md` | Erfüllt |
| Release Notes und Änderungshistorie ohne Closing-Keyword | `Docs/RELEASE_NOTES.md`, `changes.log`; beide verwenden nur Issue-Referenzen | Erfüllt |
| Kalenderabhängige Testdaten korrigieren, ohne Produktregeln zu ändern | `FinanceManager.Tests/Infrastructure/Portfolio/PortfolioAnalysisReportServiceTests_Reversals.cs`; `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests.cs` | Erfüllt |

## Anforderungsbezogene Einzelprüfung

- **Kein produktiver Zugriff:** Der Handler ist nicht in DI registriert. Der produktive Integrationstest fragt die echte Webanwendung über `/mcp` und belegt sowohl die Abwesenheit in `tools/list` als auch `Err_Mcp_UnknownTool` bei direktem `tools/call`.
- **Kein Teilbericht bei eingeschränkter Sicht:** Die Handlerprüfung läuft vor jeder Berichtsabfrage und verwirft ausschließlich gefilterte relevante Quellsichten als `Err_Mcp_ReportVisibilityRestricted`.
- **Reports-only ist zulässig:** Fehlende Scope-Zeilen für Quelldatenarten sind keine Zusatzanforderung. Das ist bewusst anders als „alle Quellen müssen deklariert sein“ und entspricht der freigegebenen Matrix.
- **Ganzer Bericht:** `sections` filtert nur die dokumentierten logischen Bereiche. Es entsteht kein datensatzscharfer Teilausschnitt; Positions- und Lotlisten bleiben innerhalb eines Bereichs vollständig.
- **Keine geheimen oder fremden Daten:** Der gemeinsame Servicepfad lädt nur den `OwnerUserId`-Bestand des Zugangsbesitzers. AccountShare-relevante Daten entstehen nicht, weil keine fremden/freigegebenen Konten in die eigene Depotanalyse eingehen.
- **Serialisierung:** Kalendertage werden im MCP-Vertrag als `yyyy-MM-dd`, UTC-Metadaten als ISO-Zeitstempel ausgegeben. `priceAsOf: null` bleibt Missing-Marker; der numerische `price`-Nullwert ist ausdrücklich dokumentiert.
- **Schemaabweichung:** Es gibt kein abweichendes MCP-Schema und keine MCP-eigene Cacheversion. Die gemeinsame Version `"11"` ist eine additive Vertragsentwicklung der REST-/Cache-Nutzdaten und invalidiert alte Payloads fail-closed.

## Ausnahmen / Nichtabweichungen

- Keine neue Persistenz und keine EF-Migration; die Backup-Vollständigkeitsregel ist nicht betroffen.
- Kein neuer Enum-Wert; `EnumCoverageTests` benötigen keine Erweiterung.
- Keine neue UI-Seite, keine Ribbon-/Bestätigungs-/Lokalisierungswirkung.
- Die 200er-Begrenzung wurde nicht verändert; sie ist nach korrigierter Dokumentation nur eine Blazor-Render-Begrenzung, nicht die API-/MCP-Vertragsmenge.

## Bewertung

Die Implementierung ist im geplanten Schrittumfang abgeschlossen. Es verbleiben keine produktiven Umsetzungsabweichungen außer der oben transparent dokumentierten gemeinsamen Cacheschema-Erhöhung zur verbindlichen Stichtagsauskunft. Für Schritt 9 sind nur noch Katalogregistrierung/DI-Aktivierung, produktive End-to-end-Abnahme und die dann passende `SinceVersion`-Veröffentlichungsmetainformation erforderlich; ein Redesign des Vertrags ist nicht vorgesehen.
