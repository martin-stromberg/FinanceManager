# Abnahmebericht Schritt 8 — Portfolio-Report-Vertrag und JSON-Serialisierung ohne Veröffentlichung

**Prüfer:** unabhängiger Abnahme-Prüfer (keine vorherige Beteiligung)
**Datum:** 2027-01-01
**Branch:** `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-8-portfolio-report-vertrag`
**Implementierungscommit:** `8953172d Prepare portfolio analysis report MCP contract (Issue #742)`

## Statusurteil: **Abweichungen gefunden** (eine mittelschwere dokumentarische Abweichung; alle technischen Kernanforderungen erfüllt)

Die Implementierung erfüllt die technischen Kernanforderungen des Schritts vollständig und nachweisbar. Es existiert jedoch eine **direkte Inkonsistenz zwischen der als verbindlich deklarierten Vertragsdokumentation (`Docs/help/mcp-server/api.md`) und der implementierten/getesteten Serialisierung bei den Bereichsfeldnamen** — ausgerechnet bei dem Vertragsbestandteil, den Schritt 8 ausdrücklich „verbindlich zu dokumentieren" verlangt. Da der Vertrag nicht veröffentlicht ist, ist die Abweichung ohne externen Vertragsbruch heilbar, muss aber zwingend vor der Schritt-9-Aktivierung geschlossen werden.

## Bewertung je Verifikationskriterium

### Kriterium 1: Dokumentierter Vertrag (Vollbericht-Default, sections, FIFO-Lots, FX-Metadaten, forceRefresh-/Fehlerverhalten) — **teilweise erfüllt (Abweichung A1)**

Erfüllt: Vollbericht als Default und `sections: null`-Semantik implementiert und dokumentiert; kanonische sections `structure|performance|cashflow|depotDevelopment|fxQuality|dataQuality` eindeutig; FIFO-Lots vollständig und unpaginiert (`McpPortfolioAnalysisReportProjection.cs:147-154` — keinerlei `Take`/Pagination; die 200er-Grenze ist nachweislich nur Blazor-Renderbegrenzung); FX-Metadaten je Position und berichtsweise vollständig dokumentiert und implementiert; `forceRefresh` (Default `false`, nullable boolean), Fehlerklassifikation (`Err_Mcp_InvalidArguments`, `Err_Mcp_ReportVisibilityRestricted`, `Err_Mcp_ScopeDenied` via Dispatcher, `Err_Mcp_UnknownTool` produktiv) verbindlich dokumentiert in `scope-und-toolkatalog.md:201-126` und `api.md:98ff` und konsistent implementiert (`FmPortfolioAnalysisReportTool.cs:94-162,182-187`).

**Abweichung A1 (mittel):** `api.md` dokumentiert im Abschnitt „Bereichsfelder" die structure/cashflow/depotDevelopment-Feldnamen **ohne** Eur-Suffix (`totalMarketValue`, `marketValue`, `value`, `investedCapital`, `costPerUnit`, `totalCost`, `netDepositsCurrentYear`, `yearStartValue`, `netDividends`, `netFlow` usw.) und behauptet explizit: „die Feldnamen bleiben die des gemeinsamen Berichtspfads und erhalten **kein** zusätzliches `Eur`-Suffix." Die implementierte Projektion vergibt dagegen durchgehend Eur-Suffixe: `totalMarketValueEur`, `investedCapitalEur`, `unrealizedGainLossEur`, `valueEur` (allocation slices), `marketValueEur`, `costPerUnitEur`, `totalCostEur` (`McpPortfolioAnalysisReportProjection.cs:106-153`), `netDepositsCurrentYearEur` u. a. (`:182-187`), `yearStartValueEur`/`netDividendsEur`/`netFlowEur` u. a. (`:199-203`) — und die Vertragstests assertieren genau diese Eur-Namen. Ein maschineller Verbraucher, der nach der verbindlichen Doku implementiert, würde sämtliche EUR-Betragsfelder nicht finden. Das Eur-Suffix-Design ist fachlich sogar klarer; der Mangel ist die unaufgelöste Widersprüchlichkeit der beiden verbindlichen Artefakte. Der Katalog (`scope-und-toolkatalog.md`) nennt die Bereichsfeldnamen nicht und ist daher nicht selbst widersprüchlich, kann die api.md aber auch nicht entlasten. Entweder Doku oder Code ist zu korrigieren — vor Schritt 9 zwingend, da dieser „ohne Vertragsbruch" aktivieren soll.

### Kriterium 2: Strukturierte Werte vs. untrusted_data — **erfüllt**

Stichproben selbst geprüft: `securityName` in Positionslisten, Breakdown und fxQuality sowie `label` der Verteilungsslices und Inkonsistenz-Namen sind als `{ untrusted_data: … }` gewrappt (`McpPortfolioAnalysisReportProjection.cs:122,133,145,228,269`); der Test verwendet sogar einen XSS-String als Namen (`FmPortfolioAnalysisReportToolTests.cs` Vollberichtstest). Sämtliche String-Felder der Quell-DTOs wurden inventarisiert (`grep` über alle `Portfolio*Dto.cs`): neben den gewrappten Namen/Labels existieren nur `CurrencyCode` (ISO-Code, nicht frei steuerbar) und `FxRateSource`/`Source`. Letztere sind systemkontrollierte Konstanten/Provider-Namen (`"Fixed"`, `"Manual"`, Provider-Bezeichnung aus `FxRateService`/`PortfolioFxRateResolver.cs:26,69`) — kein benutzersteuerbarer Freitext, strukturierte Auskunft daher vertretbar und mit der bestehenden MCP-Konvention (Wechselkurse als System-Referenzdaten, vgl. `fm_securities_analysis`-Doku) konsistent. Kontaktnamen/Beschreibungen kommen im Berichts-DTO nicht vor. IDs, Zahlen, Booleans, Enum-Namen, Datumsangaben sind strukturiert. Kein Befund.

### Kriterium 3: Risk nicht enthalten; Leer-/Nullsemantik — **erfüllt**

Die Projektion liest `report.Risk` nirgends; kein `risk`-Key wird erzeugt; der Vollberichtstest assertiert `!TryGetProperty("risk")`. Null-/Leersemantik: nullable Werte bleiben explizite `null`-Felder, leere Listen `[]`; fehlendes `FxQuality` (Alt-Payloads) wird als `isComplete=false`, leere Arrays projiziert ohne Kurse zu erfinden (`McpPortfolioAnalysisReportProjection.cs:208-219`); `priceAsOf: null` als Missing-Marker statt stiller 1:1- oder Ersatzkurse; Empty-Depot-Test vorhanden (`FmPortfolioAnalysisReportToolTests.cs:229-256` lt. Review, im gefilterten Teillauf grün). Semantik ist in api.md und Katalog dokumentiert und deckt sich mit dem Code.

### Kriterium 4: Nachweisbar nicht produktiv aufrufbar; keine MCP-spezifische Cache-/Berechnungslogik — **erfüllt**

Selbst im Code verifiziert, nicht nur im Test:

- Registrierung ist explizit und vollständig manuell: `McpServiceExtensions.cs` listet jeden Descriptor/Handler einzeln (`AddSingleton<IMcpToolDescriptor, …>` / `AddScoped<IMcpToolHandler, …>`); `FmPortfolioAnalysisReport*` hat dort **keinen** Treffer (grep exit 1), auch nicht in `Program.cs`/`ProgramExtensions.cs`. Es existiert **kein** Assembly-Scanning in `McpToolRegistry`/`McpToolDispatcher`/`McpServiceExtensions` (grep nach `Assembly|GetTypes|Scan` ohne Treffer) — die Nichtregistrierung ist damit strukturell wirksam, nicht nur konventionell.
- Testbelegt: `McpPortfolioAnalysisReportPublicationTests` gegen die echte produktive `/mcp`-Strecke — im finalen TRX als `Passed` verzeichnet und von mir im Teillauf eigenständig erneut ausgeführt: **bestanden** (1/1, 9s).
- Keine MCP-eigene Finanzmathematik: Die Projektion ist reines Mapping/Formatting (lesend verifiziert, gesamte Datei) — keine FIFO-, Rendite-, Cashflow-, Depotentwicklungs- oder FX-Berechnung. `forceRefresh` läuft über denselben gemeinsamen Get-or-Compute-Pfad desselben Cache-Service mit identischem Schlüssel und identischer Berechnung; REST delegiert auf exakt denselben internen Pfad mit `forceRefresh: false` (`PortfolioAnalysisReportCacheService.cs:44-84`, Controller `PortfolioAnalysisReportController.cs:51` unverändert ohne forceRefresh-Zugang). Keine Fachdatenmutation — nur der interne Berichtscache-Eintrag wird ersetzt.
- Besitzerbezug ausschließlich aus `context.Access.OwnerUserId` (`FmPortfolioAnalysisReportTool.cs:86`), keine Owner-/Datensatz-IDs in den Argumenten.

### Kriterium 5 (extern): End-to-End-Aufrufbarkeit, Berechtigungsdurchgriff, numerische Gleichheit mit REST — **planmäßig Schritt 9 vorbehalten**, hier nicht abnehmbar und nicht erforderlich.

## Fokussierte Prüffragen — Einzelergebnisse

1. **Nicht-Aufrufbarkeit:** strukturell (explizite Einzelregistrierung ohne diesen Descriptor/Handler, kein Scanning) plus testbelegt (Integrationstest, selbst wiederholt grün). ✔
2. **Kein Parallelismus:** bestätigt. Projektion nutzt ausschließlich den gemeinsamen `PortfolioAnalysisReportDto`; FIFO-Lots, FX-Metadaten und forceRefresh kommen vollständig aus dem gemeinsamen Pfad. ✔
3. **untrusted_data-Disziplin:** vollständig; keine frei steuerbaren Texte außerhalb des Wrappers gefunden. ✔
4. **FX-Metadaten/Rückrechenbarkeit:** vollständig je Position (`priceCurrency`, `priceAsOf`, `fxRate`, `fxAsOf`, `fxStale`, `valueEur`, nativer `value` plus `fxRateIsManual`/`fxSource`/`isExcluded`/`missingFxRate`) und berichtsweise (`reportingCurrency: "EUR"`, `valuationDate`). **Rückrechenbarkeit positiv verifiziert:** Konvention „Fremdwährungseinheiten je 1 EUR" ist im Descriptor-Text, in beiden Dokus und im DTO dokumentiert; der gemeinsame Pfad rechnet `eurMarketValue = nativeMarketValue / fxRate.RatePerEur` (`PortfolioAnalysisReportService.cs:157`) — ein Verbraucher kann per Division nachrechnen. Testdatenbeispiel ist konsistent: 1100 nativ / 1,1 = 1000 EUR. ✔
5. **Risk-Objekt:** nicht exponiert. ✔
6. **Schemaversion 10→11:** Begründung trägt. `ValuationDate` ist nullable mit Default — alte v10-Payloads würden technisch deserialisieren und dann ohne verbindlichen Bewertungsstichtag als MCP-Cachehit dienen (der `GeneratedUtc`-Fallback ist bei Mitternachtsläufen unzuverlässig, wie im Plan dokumentiert). Umsetzung sauber: ein einziges `const CacheSchemaVersion = "11"` (`PortfolioAnalysisReportCacheService.cs:27`), exakter Stringvergleich beim Lesen, konsistentes Schreiben an Insert- und Update-Stelle, keine zweite/vergessene Versionsstelle (grep-verifiziert), Doku (`ablauf-technisch.md:39`) nennt ebenfalls `"11"`. Tests belegen Miss für `"7"`/`"9"`/`"10"`. Kein Mischzustand möglich. Scope-Präzisierung ist in `plan.md` dokumentiert und plausibel begründet. ✔
7. **Fehlerklassifikation/sections/forceRefresh/Leersemantik:** verbindlich dokumentiert (Katalog + api.md) und konsistent implementiert — Ausnahme nur die Bereichsfeldnamen (A1). ✔/▲
8. **Quantitätsnachweise stichprobenartig verifiziert:**
   - Teillauf selbst ausgeführt: `FmPortfolioAnalysisReportToolTests` + `PortfolioAnalysisReportCacheServiceTests` → **28/28 grün** (Exit 0).
   - `McpPortfolioAnalysisReportPublicationTests` selbst ausgeführt → **1/1 grün**.
   - TRX-Artefakte maschinell ausgewertet: `final-unit.trx` Counters total=4361/passed=4361/failed=0, Anzahl `UnitTestResult`-Elemente = 4361 (konsistent); darin 30 MCP-/Cache-Tests, alle `Passed`. `final-integration.trx` total=309/passed=309/failed=0, 309 Ergebniselemente; Publication-Test `Passed`. TRX-Zähler plausibel und nicht manipulationsverdächtig.
   - Jahreswechsel-Fragilität: Cache-Tests verwenden durchgehend relative Zeit (`DateTime.UtcNow`, `AddMonths`); die festen Datumswerte in den Tool-Tests sind konstruierte DTO-Eingaben, keine aktuelle Jahresannahmen. Die in `test-results.md` dokumentierte Korrektur der vier Kalenderfehler in Bestandstests ist nachvollziehbar; kein verbleibender Befund.

## Abweichungsliste

| ID | Schwere | Befund | Empfohlene Maßnahme |
|----|---------|--------|---------------------|
| A1 | **mittel** | `Docs/help/mcp-server/api.md` („Bereichsfelder") dokumentiert structure/cashflow/depotDevelopment-Feldnamen ohne Eur-Suffix und behauptet explizit „kein zusätzliches `Eur`-Suffix"; implementierte und getestete Serialisierung verwendet durchgehend `…Eur`-Suffixe (`totalMarketValueEur`, `valueEur`, `costPerUnitEur` usw.). Verbindlicher Vertrag und Serialisierung widersprechen sich. | Vor Schritt-9-Aktivierung zwingend eine Seite korrigieren (empfohlen: Doku an den implementierten, klareren Eur-Suffix-Vertrag angleichen) und die Richtungsentscheidung im Vertragsentscheid festhalten. Kein externer Vertragsbruch, solange nicht aktiviert. |

Keine weiteren Abweichungen. Kleinere Beobachtungen ohne Befundcharakter: Der `ValuationDate ?? GeneratedUtc.Date`-Fallback in der Projektion ist unter Schemaversion "11" praktisch tot (defensiv, unschädlich); die dokumentierte Abweichung im Testprotokoll (Integrationslauf ohne Coverage-Instrumentierung) ist plausibel begründet, da das Coverage-Gate durch die Unit-Coverage unabhängig erfüllt ist.

## Merge-Empfehlung

**Mergefähig mit Auflage.** Die technische Substanz des Schritts (Nichtveröffentlichung, gemeinsamer Cache-/Berechnungspfad, FX-Rückrechenbarkeit, untrusted_data-Disziplin, fail-closed-Vollsicht, Schemaversionierung, Testnachweise) ist vollständig und selbst verifiziert erfüllt. Abweichung A1 ist eine reine Dokumentationsinkonsistenz ohne Code- oder Sicherheitswirkung und vor der Aktivierung in Schritt 9 zwingend zu schließen; sie sollte in `pending-verification.md` bzw. als offener Punkt für Schritt 9 registriert werden. Alternativ kann A1 vor dem Merge in einem kleinen Doku-Korrekturcommit geschlossen werden — der Aufwand ist minimal, der Nutzen (wirklich „verbindlicher" Vertrag) hoch.

— Ende des Abnahmeberichts —
