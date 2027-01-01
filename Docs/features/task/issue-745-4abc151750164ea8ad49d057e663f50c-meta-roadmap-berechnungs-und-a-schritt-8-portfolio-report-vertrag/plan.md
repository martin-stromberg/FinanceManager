# Umsetzungsplan: Portfolio-Report-Vertrag ohne Veröffentlichung (Schritt 8)

## Zielbild

Ein verbindlich dokumentierter, direkt testbarer aber produktiv nicht registrierter MCP-Vertrag `fm_portfolio_analysis_report` bildet den vollständigen Depot-Analysebericht des gemeinsamen Cache-/Berechnungspfads als MCP-konformes JSON ab. Keine Aktivierung, keine Entdeckbarkeit, keine MCP-eigene Finanzmathematik.

## Arbeitspakete

### 1. Gemeinsame Cache-Metadaten und forceRefresh-Pfad

- Neuen internen Ergebnistyp `PortfolioAnalysisReportCacheResult` in `FinanceManager.Application/Portfolio/` einführen: `Report`, `CacheHit`, `RefreshForced`.
- `IPortfolioAnalysisReportCacheService` um `GetPortfolioReportDetailedAsync(ownerUserId, forceRefresh, ct)` erweitern.
- `PortfolioAnalysisReportCacheService` intern auf einen einzigen Get-or-Compute-Pfad umstellen:
  - liest weiterhin denselben `ReportCacheEntry`;
  - `forceRefresh=false` + gültigem deserialisierbarem Eintrag → Cachehit;
  - sonst Neuberechnung über `IPortfolioAnalysisReportService` und Update/Insert desselben Cacheeintrags;
  - die bestehende REST-Methode delegiert mit `forceRefresh=false` und bleibt API-kompatibel.
- Keine Änderung an `InvalidateCacheAsync` oder fachlicher Berechnung.
- **Implementierungspräzisierung:** Der verbindlich geforderte Bewertungsstichtag kann bei einer Berechnung um Mitternacht nicht zuverlässig aus `GeneratedUtc` abgeleitet werden. Deshalb erhält das gemeinsame `PortfolioAnalysisReportDto` das additive, nullable Feld `ValuationDate`; der Produktivservice befüllt es immer mit dem echten internen Bewertungsdatum. Weil bereits gültig geschriebene Cachepayloads dieses Feld nicht besitzen, wird die gemeinsame — nicht MCP-spezifische — Cacheschemaversion von `"10"` auf `"11"` erhöht. Dadurch bleibt das REST-Antwortschema rückwärtskompatibel erweitert, aber es werden keine Altpayloads ohne verbindliche Stichtagsmetadaten als MCP-Cachehit wiederverwendet.

### 2. Vertrags-Descriptor und nicht registrierter Handler

- Neue Datei `FinanceManager.Web/Mcp/Tools/FmPortfolioAnalysisReportTool.cs` mit:
  - Descriptor `FmPortfolioAnalysisReportDescriptor` (Benennung nach dem Bestandsmuster der übrigen MCP-Descriptor), Name `fm_portfolio_analysis_report`, lesend, RequiredScopes ausschließlich `(Reports, Lesen)`, SinceVersion bewusst als unveröffentlichter Vertragsstand dokumentiert;
  - JSON-Schema mit `sections` (Array, Enum der sechs kanonischen Werte, uniqueItems, minItems 1, nullable) und `forceRefresh` (nullable boolean, default false), `additionalProperties=false`;
  - Handler `FmPortfolioAnalysisReportToolHandler`, nicht in `McpServiceExtensions` registriert.
- Handlervalidierung:
  - nur Objektargumente; unbekannte Properties, falsche Typen, leeres/duplikatbehaftetes/unbekanntes `sections` → `Err_Mcp_InvalidArguments`;
  - fehlende/null `sections` → alle Bereiche in kanonischer Reihenfolge;
  - fehlende/null `forceRefresh` → false.
- Vollsichtprüfung nach der in `requirement.md` festgelegten Matrix über `McpRecordScopeFilter`; Verletzung → `McpToolException("Err_Mcp_ReportVisibilityRestricted", …)`.
- Aufruf `GetPortfolioReportDetailedAsync(context.OwnerUserId, forceRefresh, ct)` und Rückgabe der Projektion.

### 3. JSON-Projektion

- Neue eigenständige Projektionsklasse im MCP-Transportbereich. Abgesehen von der oben begründeten additiven `ValuationDate`-Metadaten-Erweiterung keine Shared-DTO-Änderung; insbesondere wird `Risk` nicht verändert.
- Top-Level-Felder: `contractVersion`, `reportingCurrency`, `valuationDate`, `generatedUtc`, `cacheValidUntilUtc`, `cacheHit`, `refreshForced`, `sections`, danach nur die ausgewählten Bereichs-Keys.
- `risk` niemals ausgeben.
- Canonical Reihenfolge und vollständige unpaginierte Arrays.
- Texte als `{ untrusted_data = … }`; Zahlen/IDs/Booleans strukturiert; Kalendertage als `yyyy-MM-dd`; Zeitstempel als UTC-ISO-Zeitwerte.
- Nullbare Werte des gemeinsamen Pfads bleiben explizite JSON-null-Felder; leere Listen bleiben `[]`.
- Fehlendes `FxQuality` (nur Alt-Cachepayloads) wird als leere FX-Qualitätsstruktur mit `isComplete=false`, `positions=[]`, `rateUsages=[]` projiziert, ohne Kurse zu erfinden.

### 4. Dokumentation

- `Docs/planung/mcp-integration/scope-und-toolkatalog.md`: separater Entwurfs-/Nichtveröffentlichungsabschnitt für `fm_portfolio_analysis_report` mit Vertrag, Scope, Fehlerklassifikation, Vollsichtmatrix und ausdrücklichem Hinweis, dass der produktive Katalog weiterhin `katalog-v1` ohne dieses Tool ist.
- `Docs/help/mcp-server/api.md`: Vertragsdokumentation mit Status „vorbereitet, nicht aktiviert“.
- Release Notes/Changelog nur soweit im Lifecycle vorgesehen und ohne Aktivierungsbehauptung.

### 5. Tests

- Neue Unit-Tests `FinanceManager.Tests/Web/Mcp/Tools/FmPortfolioAnalysisReportToolTests.cs` mit repräsentativem DTO:
  - Default enthält alle sechs Bereiche und kein `risk`;
  - sections beschränkt Keys ohne Wertänderung;
  - untrusted_data und strukturierte Werte;
  - FIFO-Lots vollständig/unpaginiert;
  - FX-Felder inklusive `fxStale`, `fxAsOf`, nativem Wert, `valueEur`, fehlendem Kurs;
  - leere Depotsemantik;
  - Argumentvalidierung.
- Neue Vollsichttests in derselben oder einer benachbarten Testklasse für alle Matrixzeilen.
- Cache-Service-Tests für Hit/Miss/forceRefresh und REST-Kompatibilität erweitern.
- Neue Integrationstests unter `FinanceManager.Tests.Integration/Mcp/` für Nichtlistung und `Err_Mcp_UnknownTool`.

### 6. Reviews und lokale CI-Replik

- Plan-Review, Code-Review, Lizenzprüfung und Testprotokoll im Feature-Verzeichnis.
- `git diff --check`, `dotnet format --verify-no-changes`, Warnungen-als-Fehler-Build, betroffene Tests; möglichst vollständige Unit-/Integrationssuiten.
- Keine Änderungen am Hauptcheckout-Branch, keine Nutzung des tabuisierten Worktrees.

## Explizite Nichtziele

- Kein Eintrag in `McpServiceExtensions`.
- Keine Katalogversionserhöhung.
- Kein produktiver `/mcp`-Aufruf des neuen Tools.
- Keine numerische REST-vs-MCP-End-to-end-Abnahme (Schritt 9).
- Keine Berechnungskorrektur.

## Offene Punkte

Keine.
