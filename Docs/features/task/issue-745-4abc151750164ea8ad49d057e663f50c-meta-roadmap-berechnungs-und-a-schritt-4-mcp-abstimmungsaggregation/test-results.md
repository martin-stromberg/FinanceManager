# Testergebnisse — Schritt 4 (MCP-Abstimmungsaggregation, Issue #739)

Datum: 2026-12-31, einschließlich Korrekturrunde 1 zur Abnahme `acceptance-schritt-4.md`
Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-4-mcp-abstimmungsaggregation`

## unbewiesen

- **Vollregression nach Korrekturrunde 1:** Die Gesamtwerte 4310/4310 Unit-/Komponenten-/Guardtests und 302/302 Integrationstests stammen aus dem Implementierungslauf **vor** der Abnahmekorrektur und wurden auf dem Korrekturstand nicht erneut vollständig wiederholt. Auf dem Korrekturstand selbst ausgeführt und grün sind die unmittelbar betroffenen Suiten: 23/23 gezielte Unit-/Kalendertests, 65/65 `EnumCoverageTests` und 16/16 `McpPostingReconciliationTests` (Summe 104/104), plus Format- und Warnings-as-Errors-Gate.
- **Belastung außerhalb des Vertragsprofils:** Laufzeit/Speicher der In-Memory-Aggregation bei sechsstelligen Postingzahlen je Konto — vertragsextern (Einzelanwender-Datenlage), bewusst nicht Gegenstand der Abnahme.
- **Coverage-Messung lokalerseits:** Die Coverage-Erhebung überlässt diese Replik dem CI-Gate (dort mit `--collect` konfiguriert); der lifecycle-Fallback ohne Coverage-Daten ist unten als Datei-zu-Test-Zuordnung ausgeführt. Alle neuen Quelldateien dieses Schritts besitzen dedizierte Testdateien.
- **Echte Protokollabnahme gegen die produktive IIS-Instanz:** entfällt als nicht erforderlich — der geforderte Nachweis „echte `tools/call`-Aufrufe" ist über den live gehosteten Testserver (`TestWebApplicationFactory`, voller HTTP-/JSON-RPC-Stack inkl. PAT-Auth, Scope-Dispatcher, Record-Filter) erbracht; ein IIS-Sichtprüfpfad ist für den reinen Backend-/MCP-Vertrag nicht vorgesehen (Scope-Ausschluss 5).
- **Produktionsparität und Mehrbenutzerlast:** Lokale In-Memory-/Testhost-Nachweise beweisen weder gewachsene produktive Datenbestände noch Verhalten unter einem produktiven Datenbankprovider, parallelen MCP-Clients oder realer IIS-Konfiguration.

## kaputt

- Keine bekannten im Korrekturstand. Die vier Abnahmebefunde A1–A4 aus `acceptance-schritt-4.md` sind korrigiert und durch die unten genannten persistenten Tests belegt. Diese Aussage ersetzt keine erneute Vollregression (siehe „unbewiesen").

## unbekannt

- Häufigkeit und Verteilung betragsanomaler bidirektionaler Paare, unvollständiger Verlinkungen und zukunftsdatierter Stornos in realen Bestandsdaten.
- Push-, PR- und entfernte CI-Ergebnisse; die Korrektur wurde nur lokal gebaut und getestet.
- Verhalten mit produktiven Zeitzonen-Datenbanken auf allen Zielplattformen außerhalb der hier getesteten Windows-.NET-Laufzeit.

## Umgebungssnapshot

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| R1, ursprüngliche Implementierungsläufe | Implementierungscommit `f2add396` | Windows-Entwicklungsmaschine, .NET SDK, Ziel `net11.0` | Testprojekt-Konfiguration, MCP aktiviert, SQLite-In-Memory/Testdatenbanken | keine | synthetische Seed-Daten der Suiten (u. a. 211 bzw. 250 Postings für die Akzeptanzszenarien) | lokaler Testzugriff | kein IIS-/Browser-Pfad — reiner Backend-/MCP-Vertrag | Umgebungsbeschreibung Revision r2 (2026-12-27), geprüft am 2026-12-31 |
| R2, Korrekturrunde 1 | `f2add396` plus Abnahmebericht `d0c4840a` plus uncommitteter Korrekturstand (Korrekturcommit folgt) | wie R1 | wie R1; Benutzerzeitzonen in den Unit-Tests über den echten `TimeZoneResolver` | keine | zusätzliche synthetische Paar-, Zukunfts-, Kontenfilter- und Zeitzonenfälle | lokaler Testzugriff | keine Vollregression wiederholt | Korrekturstand 2026-12-31 |

## Korrekturrunde 1 — Abweichungen und persistente Belege

| Abweichung aus `acceptance-schritt-4.md` | Korrektur im Code/Vertrag | Persistente Testbelege |
|---|---|---|
| **A1 — wertanomale vollständige Paare wurden still eliminiert** | `FinanceManager.Infrastructure/Postings/PostingReconciliationService.cs:235-248`: Die Elimination entscheidet weiterhin allein die strikt bidirektionale Verknüpfungsstruktur. Beträge sind kein Eliminationskriterium; eine nicht exakt negierte Summe setzt jetzt `IncompleteReversalsDetected`, während das strukturell vollständige Paar im Default-Modus eliminiert bleibt. Für die Rohmodi berechnet `:260-264` denselben Datenqualitätswarnhinweis. Vertragsdoku in `FinanceManager.Application/Postings/IPostingReconciliationService.cs`, `FinanceManager.Web/Mcp/Tools/FmPostingsAggregateTool.cs`, `Docs/planung/mcp-integration/scope-und-toolkatalog.md` und `Docs/help/mcp-server/api.md` angeglichen. | `PostingReconciliationServiceTests.Aggregate_ShouldWarnButStillEliminateAmountAnomalousPair_InEveryMode` (`FinanceManager.Tests/Infrastructure/Postings/PostingReconciliationServiceTests.cs:126`) prüft +100/-90 in allen drei Modi. Wire-Nachweis `FmPostingsAggregate_ShouldWarn_WhenCompletePairAmountsContradict` (`FinanceManager.Tests.Integration/McpPostingReconciliationTests.cs:264`) prüft echte `tools/call`-Antworten in allen drei Modi. |
| **A2 — zukünftige Stornos eliminierten vergangene Originale unsichtbar** | `PostingReconciliationService.cs:64-78`: Der Saldenverlauf reicht eine Heute-Horizontbedingung in die Paarauflösung. Elimination überschreitet die Benutzer-Heute-Grenze nicht; Paare vollständig auf der Vergangenheits- oder Zukunftsseite folgen weiterhin der normalen Modus-Semantik. Eine zukünftige, noch nicht wirksame Stornohälfte bleibt dadurch in `futurePostingsCount`/`futurePostingsSum` sichtbar, während das vergangene Original in Bewegung und Endsaldo bleibt. | Unit: `BalanceHistory_ShouldNotLetFutureReversalEliminatePastOriginal` (`PostingReconciliationServiceTests.cs:366`, alle drei Modi), `BalanceHistory_ShouldEliminatePastPairAcrossWindowBoundary_WhenBothSidesEffective` (`:397`) und `BalanceHistory_ShouldApplyPairSemanticsWithinFutureSide` (`:423`). Wire-Nachweis: `FmAccountBalanceHistory_ShouldNotLetFutureReversalEliminatePastOriginal` (`McpPostingReconciliationTests.cs:401`). |
| **A3 — Konten-Record-Filter des Saldenverlaufs umgangen** | `FinanceManager.Web/Mcp/Tools/FmAccountBalanceHistoryTool.cs:79-91`: Der Handler prüft den Kontenanker jetzt sowohl gegen die `(Buchungen, Lesen)`- als auch gegen die `(Konten, Lesen)`-Scope-Zeilen. Nur wenn beide Datentypen den Anker sichtbar machen, wird der Saldenverlauf berechnet; sonst bleibt die leckfreie Nullform. `fm_postings_aggregate` bleibt ausdrücklich Buchungen-only, weil T39 laut Vertrag nur `(Buchungen, Lesen)` benötigt. | `FmAccountBalanceHistory_ShouldNotLeak_WhenAccountRecordFilterExcludesAccount` (`McpPostingReconciliationTests.cs:519`): ungefilterter Buchungen-Scope plus auf Kontotyp 1 eingeschränkter Konten-Scope; das Girokonto liefert für T40 exakt dieselbe genullte Periodenform wie ein unbekanntes Konto, während T39 erwartbar lesbar bleibt. |
| **A4 — Zeitzonen-Grenzfälle nur manuell/UTC-nah abgesichert** | Die Unit-Tests nutzen jetzt den produktiven `TimeZoneResolver` statt eines festen UTC-Stubs und setzen reale IANA-Zonen auf dem Benutzerdatensatz. Keine Produktivcodeänderung nötig; die bestehende Auflösung über `TimeZoneInfo.ConvertTime` (`PostingReconciliationService.cs:124-132`) wird jetzt persistent regressionsgesichert. | `BalanceHistory_ShouldUsePositiveOffsetZoneBoundary_ForTodayCap` (`PostingReconciliationServiceTests.cs:454`) mit `Europe/Berlin`: UTC 2026-06-14 22:30 ist lokal bereits der 15.06.; die Buchung vom 15.06. ist im Saldo. `BalanceHistory_ShouldUseNegativeOffsetZoneBoundary_ForTodayCap` (`:477`) mit `America/New_York`: UTC 2026-06-15 01:30 ist lokal noch der 14.06.; dieselbe Buchung bleibt zukünftig und wird nur in den Future-Feldern ausgewiesen. |

## Gesamtergebnis der CI-Gate-Replik (lokal, gleiche Gate-Reihenfolge wie `pr-staging-ci.yml`)

### Ursprünglicher Implementierungsstand vor der Abnahme (historischer Beleg, nicht aktueller Korrekturstand)

| Gate | Kommando | Ergebnis |
|---|---|---|
| Format | `dotnet format FinanceManager.sln --verify-no-changes --no-restore --severity error` | **Exit 0**, keine Verstöße |
| Build (Warnungen als Fehler) | `dotnet build FinanceManager.sln -c Debug --no-restore -p:TreatWarningsAsErrors=true -p:WarningsNotAsErrors=…` (CI-Exklusionsliste) | **0 Fehler** (41 verbleibende, von der CI-Exklusionsliste gedeckte Warnungen der Bestandsbasis) |
| Unit-/Komponenten-/Guardtests | `dotnet test FinanceManager.Tests` | **4310/4310 bestanden, 0 fehlgeschlagen, 0 übersprungen** (4 min) |
| Integrationstests | `dotnet test FinanceManager.Tests.Integration` | **302/302 bestanden, 0 fehlgeschlagen, 0 übersprungen** (12 min 37 s) |

### Finaler Korrekturstand (nach Korrekturrunde 1, selbst ausgeführt)

| Gate | Kommando | Ergebnis |
|---|---|---|
| Patchhygiene | `git diff --check` | **Exit 0**, keine Whitespace-Fehler |
| Format | `dotnet format FinanceManager.sln --verify-no-changes --no-restore --severity error` | **Exit 0**, keine Verstöße |
| Build (Warnungen als Fehler) | `dotnet build FinanceManager.sln -c Debug --no-restore "-p:TreatWarningsAsErrors=true" "-p:WarningsNotAsErrors=xUnit2000%3BxUnit2009%3BxUnit2012%3BxUnit2013%3BxUnit2029%3BxUnit2031%3BxUnit1031%3BNU1510%3BBL0005%3BBL0012%3BBL0014%3BBL0016"` | **Exit 0, 0 Fehler**; 57 verbleibende Warnungen ausschließlich aus der CI-Exklusionsliste/Bestandsbasis |
| Betroffene Unit-/Kalendertests | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj -c Debug --no-restore --filter "FullyQualifiedName~PostingReconciliationServiceTests\|FullyQualifiedName~PostingCalendarPeriodsTests" --output normal` | **23/23 bestanden, 0 fehlgeschlagen, 0 übersprungen** (16 Service- plus 7 Kalenderperioden-Tests) |
| Enum-Abdeckung | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj -c Debug --no-restore --filter "FullyQualifiedName~EnumCoverageTests" --output normal` | **65/65 bestanden, 0 fehlgeschlagen, 0 übersprungen** |
| Betroffene MCP-Integrationstests | `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj -c Debug --no-restore --filter "FullyQualifiedName~McpPostingReconciliationTests" --output normal` | **16/16 bestanden, 0 fehlgeschlagen, 0 übersprungen** |

Summe der auf dem Korrekturstand selbst ausgeführten Testfälle: **104/104 bestanden**. Die Voll-Suiten wurden nach der Korrektur nicht erneut durchlaufen (siehe „unbewiesen").

## Verifikationsreihenfolge und finaler Stand (Transparenz)

Die Voll-Suiten (4310/4310 Unit, 302/302 Integration) liefen auf dem Implementierungsstand vor den XML-Doku-Korrekturen des Pre-Commit-Hooks und vor der Abnahme. Auf dem finalen Korrekturstand selbst ausgeführt und grün:

- Warnings-as-Errors-Build der Vollsolution: **0 Fehler**; `dotnet format --verify-no-changes --severity error`: **Exit 0**
- `McpPostingReconciliationTests` (Integration, komplett): **16/16**
- `PostingReconciliationServiceTests` + `PostingCalendarPeriodsTests` (Unit, komplett): **23/23**
- `EnumCoverageTests`: **65/65**

## Neue Tests dieses Schritts im Einzelnen

| Suite / Klasse | Tests | Befund |
|---|---|---|
| `FinanceManager.Tests/Domain/Postings/PostingCalendarPeriodsTests.cs` | 7 | grün — Kalenderperioden-Enumeration day/month/year inkl. Fensterteilperioden und Grenzen |
| `FinanceManager.Tests/Infrastructure/Postings/PostingReconciliationServiceTests.cs` | 16 | grün — vollständige Paare gleiche/verschiedene Periode und über Fenstergrenze, betragsanomale vollständige Paare in allen Modi, alle Unvollständigkeitsvarianten (einseitig, Kette über drei), drei Modi inkl. Summenidentität `excludeReversalPairs`/`netted`, centgenaue Summen, Preliminary-Ausweis, ersetzte vorläufige Buchung, booking/valuta-Zuordnung, day/year-Intervalle, leere Perioden, Besitzerprüfung, Saldenverlauf-Heute-Kappe mit Zukunftsausweis, Horizontschutz für zukünftige Stornos, Paare vollständig in Vergangenheit/Zukunft sowie positive und negative Benutzerzeitzonengrenzen |
| `FinanceManager.Tests/Architecture/EnumCoverageTests.cs` (+3 Methoden) | in Suite enthalten | grün — exakte Memberlisten der drei neuen Enums |
| `FinanceManager.Tests.Integration/McpPostingReconciliationTests.cs` | 16 | grün — echte `tools/call`-Round-Trips, siehe Akzeptanzszenarien unten, zusätzlich betragsanomales Paar, Zukunftsstorno im Saldenverlauf und Konten-Record-Filter für T40 |

## Akzeptanzszenarien des Plans — Nachweismatrix

| # | Szenario | Nachweis | Befund |
|---|---|---|---|
| 1 | Happy Path Monatsabstimmung über ein Jahr, Konto mit **>200 Bankpostings** inkl. Stornos, vorläufigen und ersetzten vorläufigen Buchungen, Perioden ohne Buchung | `FmPostingsAggregate_ShouldMatchIndependentControlCalculation_WhenAccountHasOver200Postings`: 211 Seeded-Postings, 12 Perioden gegen unabhängige Handrechnung Periode für Periode (Summen centgenau, Zählwerte, Preliminary-Felder), exakt 5 Perioden-Schlüssel, kein `postingText` in der Antwort | grün |
| 2 | Storno-Semantik quer über Perioden in allen drei Modi | `FmPostingsAggregate_ShouldEmitExactPeriods_WhenReversalPairCrossesPeriods`, `…_ShouldKeepPairSides_WhenIncludeAllOrNetted`, `…_ShouldWarn_WhenCompletePairAmountsContradict` + Unit-Suite (Summenidentität und wertanomales Paar) | grün |
| 3 | Unvollständige/widersprüchliche Verknüpfungen — kein Raten | `FmPostingsAggregate_ShouldWarnAndKeepEffective_WhenLinkageIncomplete` + Unit-Suite (einseitig, Kette über drei); strukturell vollständige, aber wertanomale Paare werden nicht geraten, sondern strukturell eliminiert und warnend ausgewiesen | grün |
| 4 | Saldenverlauf: Endsalden, leere Perioden, Zukunftskappe | `FmAccountBalanceHistory_ShouldAccumulateEndBalance_WhenPeriodsEmpty`, `…_ShouldExcludeFuturePostings_WhenDatedAfterToday`, `…_ShouldNotLetFutureReversalEliminatePastOriginal` + Unit-Suite inkl. Paarhorizont und beiden Zeitzonenrichtungen | grün |
| 5 | Paging-Vollständigkeit bei Treffermenge **>200** mit Datumsfilter | `FmPostingsQuery_ShouldPageCompleteSetWithoutGaps_WhenHitCountBeyond200`: 230 Treffer im Fenster + 20 außerhalb, Blättern in 25er-Seiten bis `hasMore == false` — 230 disjunkte IDs, kein Duplikat, keine Lücke, `totalCount` 230 auf jeder Seite | grün |
| 6 | Rechte- und Record-Level-Sicherheit | `ReconciliationTools_ShouldEnforceScopes_OfTheContract` (Aggregation ohne `(Reports, Lesen)`; Saldenverlauf `Err_Mcp_ScopeDenied` ohne `(Konten, Lesen)`), `ReconciliationTools_ShouldNotLeak_WhenRecordFilterExcludesAnchor` (Buchungen-Filter), `FmAccountBalanceHistory_ShouldNotLeak_WhenAccountRecordFilterExcludesAccount` (Konten-Filter mit identischer Nullform wie bei unbekanntem Konto), `ReconciliationTools_ShouldAggregate_WhenRecordFilterAdmitsAnchor` | grün |
| 7 | Argumentvalidierung | `FmPostingsAggregate_ShouldRejectInvalidArguments` (`from` > `to`, unbekanntes Intervall/Modus → `isError`) | grün |

## Betroffene bestehende Tests

Keine bestehenden Testfälle mussten fachlich gelockert werden. Die Korrekturen erweitern die Storno-/Salden- und Filtersemantik und ihre Testabdeckung. Die vollständigen Suiten waren auf dem ursprünglichen Implementierungsstand grün (4310/4310 Unit, 302/302 Integration); nach der Korrektur wurden nur die betroffenen Suiten erneut ausgeführt (23/23 Unit/Kalender, 65/65 EnumCoverage, 16/16 MCP-Integration). Eine erneute Vollregression bleibt ausdrücklich unbewiesen.

## Hinweis zur Namensabweichung vom Plan

Der Plan nannte drei separate Integrations-Testklassen (`McpPostingsAggregateTests`, `McpAccountBalanceHistoryTests`, `McpPostingsQueryMetadataTests`); umgesetzt ist eine zusammenhängende Klasse `McpPostingReconciliationTests` mit allen 16 Fällen — inhaltlich deckt sie die geplanten Klassen vollständig ab; die Zusammenfassung teilt den Seed-/Protokoll-Hilfscode ohne Duplikate.

## Abdeckungs-Fallback: Zuordnung neuer Quelldateien zu Tests

| Neue Quelldatei | Nachweis durch |
|---|---|
| `FinanceManager.Domain/Postings/PostingReversalMode.cs` / `PostingAggregationInterval.cs` / `PostingDateKind.cs` | `EnumCoverageTests` (exakte Memberlisten), induktiv alle Aggregations-Tests |
| `FinanceManager.Domain/Postings/PostingCalendarPeriods.cs` | `FinanceManager.Tests/Domain/Postings/PostingCalendarPeriodsTests.cs` (7 Fälle) |
| `FinanceManager.Application/Postings/IPostingReconciliationService.cs` | Vertragsrecords — durch Service-/Integrations-Tests induziert |
| `FinanceManager.Infrastructure/Postings/PostingReconciliationService.cs` | `FinanceManager.Tests/Infrastructure/Postings/PostingReconciliationServiceTests.cs` (16 Fälle, Kernlogik in allen Varianten inkl. A1/A2/A4) |
| `FinanceManager.Web/Mcp/Tools/FmPostingsAggregateTool.cs` / `FmAccountBalanceHistoryTool.cs` | `FinanceManager.Tests.Integration/McpPostingReconciliationTests.cs` (16 Fälle über echte `tools/call`-Round-Trips inkl. Validierungs-, Scope-, Leckfreiheits- und Kontenfilterfällen) |
| `FinanceManager.Web/Mcp/Tools/FmPostingsQueryTool.cs` (geändert) / `PostingsQueryService` Count-Methoden | Paging-/Filter-Fälle derselben Integrationssuite plus Bestands-Regression im ursprünglichen Gesamtlauf |

Keine neue Quelldatei ohne korrespondierenden Test.
