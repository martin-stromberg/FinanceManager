# Testergebnisse — Schritt 4 (MCP-Abstimmungsaggregation, Issue #739)

Datum: 2026-12-31
Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-4-mcp-abstimmungsaggregation`

## unbewiesen

- **Belastung außerhalb des Vertragsprofils:** Laufzeit/Speicher der In-Memory-Aggregation bei sechsstelligen Postingzahlen je Konto — vertragsextern (Einzelanwender-Datenlage), bewusst nicht Gegenstand der Abnahme.
- **Coverage-Messung lokalerseits:** Die Coverage-Erhebung überlässt diese Replik dem CI-Gate (dort mit `--collect` konfiguriert); der lifecycle-Fallback ohne Coverage-Daten ist unten als Datei-zu-Test-Zuordnung ausgeführt. Alle neuen Quelldateien dieses Schritts besitzen dedizierte Testdateien.
- **Echte Protokollabnahme gegen die produktive IIS-Instanz:** entfällt als nicht erforderlich — der geforderte Nachweis „echte `tools/call`-Aufrufe" ist über den live gehosteten Testserver (`TestWebApplicationFactory`, voller HTTP-/JSON-RPC-Stack inkl. PAT-Auth, Scope-Dispatcher, Record-Filter) erbracht; ein IIS-Sichtprüfpfad ist für den reinen Backend-/MCP-Vertrag nicht vorgesehen (Scope-Ausschluss 5).

## kaputt

- Keine bekannten. Alle Iterationsbefunde der Code-Review (C1–C3, siehe review-code.md) sind korrigiert und testbelegt.

## unbekannt

- Nichts.

## Umgebungssnapshot

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| R1, gilt für alle Läufe dieses Dokuments | Branch-HEAD = Planungscommit `4601639b` plus uncommitteter finaler Implementierungsstand (Abschlusscommit folgt) | Windows-Entwicklungsmaschine, .NET SDK, Ziel `net11.0` | Testprojekt-Konfiguration, MCP aktiviert, SQLite-In-Memory/Testdatenbanken | keine | synthetische Seed-Daten der Suiten (u. a. 211 bzw. 250 Postings für die Akzeptanzszenarien) | lokaler Testzugriff | kein IIS-/Browser-Pfad — reiner Backend-/MCP-Vertrag | Umgebungsbeschreibung Revision r2 (2026-12-27), geprüft am 2026-12-31 |

## Gesamtergebnis der CI-Gate-Replik (lokal, gleiche Gate-Reihenfolge wie `pr-staging-ci.yml`)

| Gate | Kommando | Ergebnis |
|---|---|---|
| Format | `dotnet format FinanceManager.sln --verify-no-changes --no-restore --severity error` | **Exit 0**, keine Verstöße |
| Build (Warnungen als Fehler) | `dotnet build FinanceManager.sln -c Debug --no-restore -p:TreatWarningsAsErrors=true -p:WarningsNotAsErrors=…` (CI-Exklusionsliste) | **0 Fehler** (41 verbleibende, von der CI-Exklusionsliste gedeckte Warnungen der Bestandsbasis) |
| Unit-/Komponenten-/Guardtests | `dotnet test FinanceManager.Tests` | **4310/4310 bestanden, 0 fehlgeschlagen, 0 übersprungen** (4 min) |
| Integrationstests | `dotnet test FinanceManager.Tests.Integration` | **302/302 bestanden, 0 fehlgeschlagen, 0 übersprungen** (12 min 37 s) |

## Verifikationsreihenfolge und finaler Stand (Transparenz)

Die Voll-Suiten (4310/4310 Unit, 302/302 Integration) liefen auf dem Stand vor den XML-Doku-Korrekturen des Pre-Commit-Hooks. Diese Korrekturen waren überwiegend dokumentarisch; einzige Verhaltensberührung: die Rückgabe von `McpReconciliationArguments.Parse` wurde von einem Tupel auf den positionsgleichen Record `ParsedReconciliationArguments` umgestellt (Aufrufer unverändert über Dekonstruktion). Auf dem finalen Stand selbst ausgeführt und grün:

- Warnings-as-Errors-Build der Vollsolution: **0 Fehler**; `dotnet format --verify-no-changes --severity error`: **Exit 0**
- `McpPostingReconciliationTests` (Integration, komplett): **13/13**
- `PostingReconciliationServiceTests` + `PostingCalendarPeriodsTests` (Unit, komplett): **18/18**

## Neue Tests dieses Schritts im Einzelnen

| Suite / Klasse | Tests | Befund |
|---|---|---|
| `FinanceManager.Tests/Domain/Postings/PostingCalendarPeriodsTests.cs` | 7 | grün — Kalenderperioden-Enumeration day/month/year inkl. Fensterteilperioden und Grenzen |
| `FinanceManager.Tests/Infrastructure/Postings/PostingReconciliationServiceTests.cs` | 11 | grün — vollständige Paare gleiche/verschiedene Periode und über Fenstergrenze, alle Unvollständigkeitsvarianten (einseitig, Kette über drei), drei Modi inkl. Summenidentität `excludeReversalPairs`/`netted`, centgenaue Summen, Preliminary-Ausweis, ersetzte vorläufige Buchung (eliminiertes Paar), booking/valuta-Zuordnung, day/year-Intervalle, leere Perioden, Besitzerprüfung (null), Saldenverlauf-Heute-Kappe mit Zukunftsausweis, Zeitzonenauflösung |
| `FinanceManager.Tests/Architecture/EnumCoverageTests.cs` (+3 Methoden) | in Suite enthalten | grün — exakte Memberlisten der drei neuen Enums |
| `FinanceManager.Tests.Integration/McpPostingReconciliationTests.cs` | 13 | grün — echte `tools/call`-Round-Trips, siehe Akzeptanzszenarien unten |

## Akzeptanzszenarien des Plans — Nachweismatrix

| # | Szenario | Nachweis | Befund |
|---|---|---|---|
| 1 | Happy Path Monatsabstimmung über ein Jahr, Konto mit **>200 Bankpostings** inkl. Stornos, vorläufigen und ersetzten vorläufigen Buchungen, Perioden ohne Buchung | `FmPostingsAggregate_ShouldMatchIndependentControlCalculation_WhenAccountHasOver200Postings`: 211 Seeded-Postings, 12 Perioden gegen unabhängige Handrechnung Periode für Periode (Summen centgenau, Zählwerte, Preliminary-Felder), exakt 5 Perioden-Schlüssel, kein `postingText` in der Antwort | grün |
| 2 | Storno-Semantik quer über Perioden in allen drei Modi | `FmPostingsAggregate_ShouldEmitExactPeriods_WhenReversalPairCrossesPeriods`, `…_ShouldKeepPairSides_WhenIncludeAllOrNetted` + Unit-Suite (Summenidentität) | grün |
| 3 | Unvollständige/widersprüchliche Verknüpfungen — kein Raten | `FmPostingsAggregate_ShouldWarnAndKeepEffective_WhenLinkageIncomplete` + Unit-Suite (einseitig, Kette über drei) | grün |
| 4 | Saldenverlauf: Endsalden, leere Perioden, Zukunftskappe | `FmAccountBalanceHistory_ShouldAccumulateEndBalance_WhenPeriodsEmpty`, `…_ShouldExcludeFuturePostings_WhenDatedAfterToday` + Unit-Suite | grün |
| 5 | Paging-Vollständigkeit bei Treffermenge **>200** mit Datumsfilter | `FmPostingsQuery_ShouldPageCompleteSetWithoutGaps_WhenHitCountBeyond200`: 230 Treffer im Fenster + 20 außerhalb, Blättern in 25er-Seiten bis `hasMore == false` — 230 disjunkte IDs, kein Duplikat, keine Lücke, `totalCount` 230 auf jeder Seite | grün |
| 6 | Rechte- und Record-Level-Sicherheit | `ReconciliationTools_ShouldEnforceScopes_OfTheContract` (Aggregation ohne `(Reports, Lesen)`; Saldenverlauf `Err_Mcp_ScopeDenied` ohne `(Konten, Lesen)`), `ReconciliationTools_ShouldNotLeak_WhenRecordFilterExcludesAnchor` (leckfreie Null-Response, `totalCount` 0 trotz vorhandener Buchungen), `ReconciliationTools_ShouldAggregate_WhenRecordFilterAdmitsAnchor` | grün |
| 7 | Argumentvalidierung | `FmPostingsAggregate_ShouldRejectInvalidArguments` (`from` > `to`, unbekanntes Intervall/Modus → `isError`) | grün |

## Betroffene bestehende Tests

Keine Anpassungen nötig — die additive Antworterweiterung (`totalCount`/`hasMore`) bricht keine Bestandstests; die vollständige Integrationssuite (302/302) enthält sämtliche MCP-/Postings-Bestandssuiten im grünen Gesamtlauf, die Unit-Suite (4310/4310) ebenso.

## Hinweis zur Namensabweichung vom Plan

Der Plan nannte drei separate Integrations-Testklassen (`McpPostingsAggregateTests`, `McpAccountBalanceHistoryTests`, `McpPostingsQueryMetadataTests`); umgesetzt ist eine zusammenhängende Klasse `McpPostingReconciliationTests` mit allen 13 Fällen — inhaltlich deckt sie die geplanten Klassen vollständig ab; die Zusammenfassung teilt den Seed-/Protokoll-Hilfscode ohne Duplikate.

## Abdeckungs-Fallback: Zuordnung neuer Quelldateien zu Tests

| Neue Quelldatei | Nachweis durch |
|---|---|
| `FinanceManager.Domain/Postings/PostingReversalMode.cs` / `PostingAggregationInterval.cs` / `PostingDateKind.cs` | `EnumCoverageTests` (exakte Memberlisten), induktiv alle Aggregations-Tests |
| `FinanceManager.Domain/Postings/PostingCalendarPeriods.cs` | `FinanceManager.Tests/Domain/Postings/PostingCalendarPeriodsTests.cs` (7 Fälle) |
| `FinanceManager.Application/Postings/IPostingReconciliationService.cs` | Vertragsrecords — durch Service-/Integrations-Tests induziert |
| `FinanceManager.Infrastructure/Postings/PostingReconciliationService.cs` | `FinanceManager.Tests/Infrastructure/Postings/PostingReconciliationServiceTests.cs` (11 Fälle, Kernlogik in allen Varianten) |
| `FinanceManager.Web/Mcp/Tools/FmPostingsAggregateTool.cs` / `FmAccountBalanceHistoryTool.cs` | `FinanceManager.Tests.Integration/McpPostingReconciliationTests.cs` (13 Fälle über echte `tools/call`-Round-Trips inkl. Validierungs-, Scope- und Leckfreiheitsfällen) |
| `FinanceManager.Web/Mcp/Tools/FmPostingsQueryTool.cs` (geändert) / `PostingsQueryService` Count-Methoden | Paging-/Filter-Fälle derselben Integrationssuite plus Bestands-Regression im Gesamtlauf |

Keine neue Quelldatei ohne korrespondierenden Test.
