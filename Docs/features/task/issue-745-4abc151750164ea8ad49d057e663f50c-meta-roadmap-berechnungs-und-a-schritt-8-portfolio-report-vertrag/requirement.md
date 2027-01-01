# Übersetzte Anforderung: Portfolio-Report-Vertrag und JSON-Serialisierung ohne Veröffentlichung (Schritt 8 des Meta-Projekts #745)

## Anforderungstyp

`Feature-Wunsch` mit ausdrücklich nicht veröffentlichter Vorbereitung: Vertragsdesign und Serialisierung dürfen nach der Teilfreigabe in Issue #742 implementiert werden; Aktivierung, Katalogsichtbarkeit und produktive Aufrufbarkeit bleiben Schritt 9 vorbehalten.

## Fachliche Zusammenfassung

Der read-only MCP-Vertrag für den Depot-Analysebericht ist verbindlich zu entwerfen und als nicht veröffentlichte JSON-Projektion zu implementieren. Der parameterlose Vertrag bildet den vollständigen implementierten Bericht des gemeinsamen REST-/Cache-Pfads ab, ohne das unbefüllte `Risk`-Objekt. Ein optionaler `sections`-Parameter kann die Antwort auf dokumentierte logische Bereiche einschränken. Die FIFO-Lot-Aufschlüsselung einschließlich investierter Kapitalwerte wird vollständig und ohne Pagination ausgegeben. Frei steuerbare oder stammdatenbasierte Texte stehen unter `untrusted_data`; IDs, numerische Werte, Datumsangaben und Systemmetadaten sind strukturierte Felder. Nach Issue #741 sind FX-Metadaten je Position und berichtsweite EUR-/Bewertungsstichtagsmetadaten verbindlich. `forceRefresh` ist im Vertrag vorgesehen (Default `false`) und muss über denselben gemeinsamen Berechnungs-/Cachepfad neu berechnen, ohne MCP-spezifische Finanzmathematik oder abweichende Cachelogik einzuführen.

## Fachlicher Scope

- **Verarbeitungseinheit:** Ein zukünftiger lesender MCP-`tools/call` für den Depot-Analysebericht des Zugangsbesitzers.
- **Auslösendes Ereignis in diesem Schritt:** kein produktiver Aufruf; nur direkte, nicht registrierte Handler-/Projektionstests sowie Integrationsnachweis der Nicht-Aufrufbarkeit über `/mcp`.
- **Erwartete Wirkung:** Eine verbindlich dokumentierte, serialisierbare Vertragsprojektion ist vorhanden und kann in Schritt 9 ohne Vertragsbruch aktiviert werden.
- **Scope-Ausschlüsse:**
  1. Keine Registrierung in `McpServiceExtensions`, keine Sichtbarkeit in `tools/list`, keine produktive `tools/call`-Aufrufbarkeit.
  2. Keine Berechnungskorrektur und keine neue Finanzmathematik (FIFO, Rendite, Cashflow, Depotentwicklung, FX bleiben im gemeinsamen Pfad).
  3. Keine MCP-eigene Cacheversion oder Umgehung der bestehenden Schemaversion 10.
  4. Keine UI-Änderung.
  5. Kein `Closes #742`; das Issue bleibt wegen der ausstehenden Veröffentlichung offen.

## Verbindlicher Vertragsentscheid für diesen Schritt

- Endgültiger Tool-Name: `fm_portfolio_analysis_report` (Bestätigung des Arbeitstitels aus #742).
- Sicherheitsklasse: lesend; erforderliches Scope-Tupel ausschließlich `(Reports, Lesen)`.
- Canonical `sections`-Werte: `structure`, `performance`, `cashflow`, `depotDevelopment`, `fxQuality`, `dataQuality`.
- Parameterlos oder `sections: null` bedeutet vollständiger Vertrag mit allen sechs Bereichen. `sections: []`, unbekannte oder doppelte Werte sowie nicht boolesche `forceRefresh`-Werte und unbekannte Top-Level-Argumente sind `Err_Mcp_InvalidArguments`.
- `forceRefresh` Default `false`; `true` erzwingt eine Neuberechnung im gemeinsamen Cache-Service und verändert keine Fachdaten.
- Der Bericht trägt `contractVersion: 1`, `reportingCurrency: "EUR"`, `valuationDate` als ISO-Kalendertag, `generatedUtc`, `cacheValidUntilUtc`, `cacheHit` und die tatsächlich enthaltenen `sections`.
- Das `Risk`-Objekt wird nicht serialisiert; seine Abwesenheit bedeutet „nicht implementiert“.
- Alle Beträge der Bereiche `structure`, `cashflow` und `depotDevelopment` sind EUR-Berichtswerte des gemeinsamen Pfads. Native Positionswerte und Kurse sind ausschließlich in den FX-Metadaten als native Werte ausgewiesen.
- Pro aktueller Position enthält `fxQuality.positions[]` mindestens `securityId`, `securityName` unter `untrusted_data`, `priceCurrency`, `price`, `priceAsOf`, `value` (nativ), `valueEur`, `fxRate` (Fremdwährungseinheiten je 1 EUR), `fxAsOf`, `fxStale`, `fxRateIsManual`, `isExcluded` und `missingFxRate`.
- `fxStale` ist die ehrliche Cache-/Fallback-Auskunft des gemeinsamen FX-Resolvers: `true`, wenn das tatsächlich verwendete Kursdatum vor dem Bewertungsstichtag liegt; `false` bei stichtagsgenauem Kurs; `null`/fehlende Kursdaten werden über `missingFxRate` bzw. `fxAsOf: null` erkennbar. Es wird kein stiller 1:1-Kurs erzeugt.
- `untrusted_data` umfasst Wertpapiernamen, Kategorien-/Regions-/Sektor-Labels sowie sonstige stammdatenbasierte Anzeigenamen. Enum-Werte, IDs, Zahlen, Booleans, Datumsangaben und Systemmetadaten bleiben strukturierte Felder.
- Fehlerklassifikation:
  - fehlendes `(Reports, Lesen)`: Dispatcher-Standard `Err_Mcp_ScopeDenied`;
  - aktive datensatzscharfe Einschränkungen der Vollsicht: `Err_Mcp_ReportVisibilityRestricted` als klassifizierter Toolfehler, kein Teilbericht;
  - ungültige Argumente: `Err_Mcp_InvalidArguments`;
  - nicht registriertes/aktiviertes Tool in diesem Schritt: `Err_Mcp_UnknownTool` über den produktiven Dispatcher.

## Vollsichtmatrix (fail-closed, passend zu „nur (Reports, Lesen)“)

Die Vollsichtprüfung wertet das effektive Scope-Profil aus:

1. `(Reports, Lesen)` ist Pflicht. Mindestens eine passende Zeile muss ungefiltert sein. Sind alle passenden Zeilen gefiltert, ist kein ungefilterter Gesamtbericht ableitbar: fail-closed.
2. Für die Quelldatenarten `Securities`, `SecurityCategories`, `Postings` und `Accounts` werden nur tatsächlich vorhandene Lesescope-Zeilen interpretiert:
   - keine Zeile des Datentyps: keine zusätzliche Anforderung, weil der eigenständige Report-Vertrag bewusst nur `(Reports, Lesen)` verlangt;
   - mindestens eine ungefilterte Zeile: der Datentyp ist vollständig sichtbar;
   - ausschließlich gefilterte Zeilen: aktive datensatzscharfe Einschränkung, daher `Err_Mcp_ReportVisibilityRestricted`.
3. Eine ungefilterte Zeile desselben Datentyps hebt eine gefilterte Zeile nicht im Konflikt auf, sondern entspricht der OR-Semantik des Berechtigungsmodells: Der Datentyp ist dann vollständig sichtbar.
4. Fremde Daten sind durch die Owner-Scoping-Architektur des gemeinsamen Servicepfads ausgeschlossen. Da der Bericht nur eigene Konten/Postings/Wertpapiere lädt, entsteht kein AccountShare-Teilbestand.
5. Es wird kein gekennzeichneter Teilbericht ausgegeben.

## Betroffene Klassen und Komponenten

- Neu: `FmPortfolioAnalysisReportTool` (Descriptor und nicht registrierter Handler) in `FinanceManager.Web/Mcp/Tools/`.
- Neu: JSON-Projektion als MCP-Transporttyp, ohne Exposition des Shared-`Risk`-Objekts.
- Neu/erweitert: Cache-Metadatenpfad des gemeinsamen `IPortfolioAnalysisReportCacheService` für `cacheHit` und erzwungene Neuberechnung; bestehender REST-Vertrag bleibt unverändert.
- Geändert: MCP-Vertragsdokumentation (`scope-und-toolkatalog.md`, Hilfe/API-Doku) mit ausdrücklicher Markierung „nicht veröffentlicht“.
- Tests: direkte Handler-/Projektionstests, Cache-Tests, Integrationsnachweis `tools/list` ohne Tool und `tools/call` → `Err_Mcp_UnknownTool`.

## Implementierungsansatz

Dünner MCP-Adapter auf demselben `IPortfolioAnalysisReportCacheService` wie der REST-Controller. Der Handler ist als Vertragsartefakt implementiert, aber bewusst nicht in der DI-Toolregistrierung eingetragen. Die Projektion bildet ausschließlich Daten des gemeinsamen `PortfolioAnalysisReportDto` ab und führt keine Fachberechnung durch. Für `forceRefresh` wird der gemeinsame Cache-Service um eine Metadaten-/Refresh-Abfrage erweitert; die REST-Methode bleibt bestehen und delegiert auf denselben internen Pfad.

## Konfiguration

Keine neuen Konfigurationseinträge.

## Offene Fragen

Keine. Die in #742 verbliebenen Detailentscheidungen werden durch diesen Vertragsentscheid verbindlich geschlossen. Aktivierung und End-to-end-Numerikvergleich bleiben Schritt 9.
