# Code-Review — Schritt 4 (MCP-Abstimmungsaggregation, Issue #739)

Datum: 2026-12-31
Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-4-mcp-abstimmungsaggregation`
Geprüfter Stand: uncommitteter Implementierungsstand auf HEAD `4601639b` (Planungscommit)

## unbewiesen

- **Große Datenbestände:** Die Aggregation lädt alle Bankpostings eines Kontos einmal und rechnet in Erinnerung (O(Postings) je Kontoballast plus O(Perioden × Postings) der Periodenzuordnung). Für das vertraglich angenommene Einzelanwender-Datenvolumen (Kontenabstimmung einzelner Jahre) ist das ausgelegt; ein Laufzeit-/Speicherbeleg für sechsstellige Postingzahlen je Konto existiert nicht und wäre eine bewusst vertragsexterne Belastung.
- **`dotnet format`-Gesamtlauf über die Solution:** Verifiziert wurde die CI-Prüfung auf den geänderten/neuen Dateien dieses Schritts (`--verify-no-changes --severity error`, Exit 0, keine Befunde) — nicht die Vollsolution, die der CI-Gate-Replik vorbehalten bleibt.
- **SQLite-spezifische SQL-Übersetzung der Count-Queries im Produktivprofil:** Die Zählmethoden sind Integrationstest-belegt gegen die Testdatenbank (gleiche EF-Provider-Linie wie die übrigen Suiten); ein SQL-Server-Profil existiert in diesem Repository nicht.

## kaputt

- Keine bekannten. Die in Iteration 1 gefundenen Defekte (UTC-`Z`-Suffix auf Kalendertag-Feldern, falscher Fehlerkanal im Scope-Test, Namespace-Kollision `FinanceManager.Tests.Domain.Postings`) sind korrigiert und durch grüne Tests belegt.

## unbekannt

- Nichts über den Vertrag hinaus.

## Ergebnis

**Keine offenen Befunde.** Die Iterationsbefunde dieser Review-Runde waren:

| # | Befund | Schwere | Korrektur | Beleg |
|---|--------|---------|-----------|-------|
| C1 | `periodStart`/`asOfDate` serialisierten als `DateTime` mit UTC-`Z`-Suffix, weil die Argumente mit `AdjustToUniversal` geparst werden — semantisch falsch für einen reinen Kalendertag-Vertrag | Mittel (Vertragsverletzung: „Gegenüber dem MCP-Client wird keine UTC-Zeitpunkt-Semantik exponiert") | Reine Kalendertag-Serialisierung `yyyy-MM-dd` in beiden neuen Tools | Integrationstest `…ShouldEmitExactPeriods…` assertiert `"2025-01-01"` |
| C2 | Namespace-Kollision: `FinanceManager.Tests/Domain/Postings/` erzeugte den Namespace `FinanceManager.Tests.Domain.Postings` und brach die relative Auflösung `Domain.Postings.Posting` in Bestandstests | Hoch (Build-Bruch der Testsuite) | Namespace auf `FinanceManager.Tests.Postings` gemäß Bestands-Baseline (`PostingReversalDomainTests`) | Solution-Build Exit 0 |
| C3 | Toter Alias `filtered` im umgebauten `fm_postings_query`-Handler | Niedrig (Stil) | Entfernt, direkte Verwendung von `postings` | — |

## Selbst geprüfte Kerninvarianten (mit Fundstellen)

| Invariante | Fundstelle / Befund |
|---|---|
| Keine Abhängigkeit von Reportpfad, `PostingAggregate` oder `Account.CurrentBalance` | `grep -c 'PostingAggregate\|CurrentBalance\|ReportPostings\|IReport' FinanceManager.Infrastructure/Postings/PostingReconciliationService.cs` → **0**; Constructor-Dependencies sind nur `AppDbContext`, `ITimeZoneResolver`, `TimeProvider` |
| Keine Posting-Objekte/Buchungstexte in den Aggregat-Responses | Response-Shapes in `FmPostingsAggregateTool.cs`/`FmAccountBalanceHistoryTool.cs` enthalten ausschließlich Zahlen, Kalendertage und Enumerations-Echos; kein `untrusted_data`-Block nötig, weil keine Drittinhalte übertragen werden |
| Paarauflösung strikt bidirektional und isoliert | `IsCompletePair` (PostingReconciliationService.cs Zeilen 225–248): exakt zwei Postings, genau eine `ReversedByPostingId`-Richtung ohne weitere Verlinkung, Gegenseite `ReversalForPostingId` ohne weitere Verlinkung; Clusterbildung transitiv über beide Linkrichtungen, alles andere bleibt wirksam plus `incompleteReversalsDetected` |
| Eliminierung über Perioden-/Fenstergrenzen | Auflösung läuft über `LoadPostingsAsync` **aller** Bankpostings des Kontos ohne Zeitraumfilter (Zeile 102–113); Periodenfilterung erst danach — belegt durch Integrationstest mit Paar Januar/Februar |
| Count läuft auf identischem SQL-Filter | `BuildContactQuery`/`BuildAccountQuery`/`BuildSavingsPlanQuery`/`BuildSecurityQuery` (PostingsQueryService.cs) werden von Listen- und Count-Methode gemeinsam aufgerufen; die anonymen Zwischentypen wurden 1:1 in private Row-Klassen überführt, Filterlogik unverändert vererbt |
| Uniform anchor judgment | `IsContextVisibleAsync` (FmPostingsQueryTool.cs): genau eine Auflösung des Kontext-Ankers (Kontotyp/Kategorie), ein Urteil über `McpRecordScopeFilter.IsVisibleAsync`; negative Verdicts → leere Seite, `totalCount = 0` — keine Existenz-/Trefferzahl-Lecks |
| Leckfreie Null-Response der Abstimmungstools | Beide neuen Handler erzeugen bei unbekanntem/fremdem/gefiltertem Konto genullte Perioden identischer Form über `PostingCalendarPeriods.Enumerate` — Integrationstest vergleicht die Serialisierung gegen den Fremdkonto-Fall per `JsonSerializer.Serialize`-Gleichheit |
| Today-Kappe in Benutzerzeitzone | `ResolveTodayAsync` über `Users.TimeZoneId` + `ITimeZoneResolver.ResolveOrUtc` + `TimeProvider` — testbar und UTC-fallback-sicher |
| AGENTS-Ablagekonventionen | Enums/Hilfstyp in `FinanceManager.Domain/Postings/`, Vertrag in `Application/Postings/`, EF-Implementierung in `Infrastructure/Postings/`, MCP-Transport in `Web/Mcp/Tools/`, Tests in den konventionellen Testpfaden; `EnumCoverageTests` um die drei neuen Enums ergänzt (Test grün) |
| Backup-Vollständigkeit | Nicht betroffen — keine neuen persistierten Felder/Entitäten in diesem Schritt (reine Lese-/Vertragsimplementierung) |
| Pflichtstufe-Bewertung des Betriebsvertrags | Alle vier Kriterien einzeln in `plan.md` bewertet: keine Pflichtstufe ausgelöst (READ-ONLY-Vertrag ohne Schreibwirkung, ohne Migration, ohne Secret-/Auth-Änderung); erhöhte Prüftiefe wurde dennoch dem Record-Level-Filter-/Scope-Bereich gewidmet (vier dedizierte Integrationstests) |

## Vertragliche Interpretationsentscheidung (zur Kenntnisnahme, potenzieller Eskalationspunkt)

`netted` ist in diesem System numerisch identisch zu `includeAll`, weil Stornopostings bereits den negierten Betrag ihres Originals tragen (`PostingReversalService` Zeile 447: `amount: -original.Amount`). Die vereinbarte Vertragsauslegung: `netted` liefert die Rohsumme **ohne** Paarprüfung — die Modi unterscheiden sich in der vertraglichen Absicht, nicht in den Zahlen. Diese Interpretation ist im Enum-XML-Kommentar (`PostingReversalMode.Netted`), im Argument-Parser (`McpReconciliationArguments`) und in der Anwenderhilfe dokumentiert. Hätte der Anwender unter `netted` eine Vorzeicheninvertierung gleichvorzeichen-gespeicherter Stornos erwartet, wäre das eine Vertragsänderung — zur abschließenden Kenntnisnahme im Abschlussbericht ausgewiesen.

## Nachtrag abschließendes Review (2026-12-31, finaler Stand)

Änderungen seit dem ursprünglichen Review-Zeitpunkt sind ausschließlich **Test-Neuanlagen** — kein Produktivcode wurde mehr verändert:

- `FinanceManager.Tests/Infrastructure/Postings/PostingReconciliationServiceTests.cs` (neu, 11 Fälle): In-Memory-Unit-Suite der Kernlogik exakt entlang der plantest-Matrix (Paarauflösung in allen Strukturvarianten, drei Modi inkl. Summenidentität, Preliminary/ZeroAmount-Ersetzung, booking/valuta, Intervalle, Heute-Kappe, Besitzer). Selbst gelesen: Testnamenmuster eingehalten, InMemory-Muster der Bestandstests übernommen (Transaction-Warning unterdrückt), keine shared mutable fixture.
- `FinanceManager.Tests.Integration/McpPostingReconciliationTests.cs` (+2 Fälle auf 13): die beiden Akzeptanzszenarien 1 und 5 mit >200 Postings. Selbst gelesen: deterministisches Seeding, Handrechnung dokumentiert, Paging-Schleife mit Terminierungsguard.
- `FinanceManager.Tests/Domain/Postings/PostingCalendarPeriodsTests.cs` liegt im Namespace `FinanceManager.Tests.Postings` — der anfängliche Namespace-Konflikt mit `FinanceManager.Tests.Domain`-Referenzen ist behoben (Unit-Gesamtlauf kompiliert und läuft grün).

Gesamtbefund nach Nachtrag unverändert: **keine offenen Befunde**. Format-Gate (`--verify-no-changes --severity error`, Exit 0) und Warnings-as-Errors-Build (0 Fehler) auf dem finalen Stand selbst ausgeführt; Voll-Suiten grün (siehe test-results.md).
