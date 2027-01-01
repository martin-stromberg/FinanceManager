# Abnahmeprüfung – Entwicklungsschritt 6

Prüfdatum: 2026-12-31. Prüfung gegen den Drei-Punkt-Gesamtdiff `task/issue-745-…-meta-roadmap-berechnungs-und-a...HEAD` (102 Dateien), die Quelldateien auf dem Feature-Branch und selbst ausgeführte Testläufe. Keine Korrekturen vorgenommen, keine Commits.

## unbewiesen

- **E2E-Vollsuite (370 Fälle, ~37 min):** vom Prüfer nicht selbst erneut ausgeführt. Die abgelegten TRX-Artefakte wurden gesichtet (`e2e-final2/final-e2e.trx`: total=370, passed=368, failed=2; `help-focused.trx` 5/5 und `manualfx-finalbinary.trx`/`manualfx-geometry.trx` je 1/1 auf finalem Build). Die Triage der beiden HelpHub-Zähler-Fehler als reine Testerwartungskorrektur ist plausibel (statischer Zähler 13 statt 14 Themen), aber die vollständige Suite liegt als Eigenlauf des Prüfers nicht vor.
- **WaE-Build mit exakter CI-Ausnahmeliste (`pr-staging-ci.yml`-Profil):** nicht selbst mit dieser spezifischen Warnungskonfiguration ausgeführt. Der Release-Build im Rahmen der selbst ausgeführten Tests kompilierte fehlerfrei (nur bekannte NU1510-/xUnit-Warnungen); das abgelegte Artefakt `build-ci-final.exit` zeigt 0.
- **Produktive/bereitgestellte EUR-Referenzrechnung:** ausdrücklich externes Kriterium (Schritt 7), siehe „Externe Verifikation ausstehend".

## kaputt

Keine.

## unbekannt

Keine.

## Ergebnis

**Status:** Anforderung erfüllt – externe Verifikation ausstehend

Alle lokal verifizierbaren Akzeptanzkriterien des Projektplans (Schritt 6, Zeilen 112–119) sind durch Codeinspektion, inhaltliche Testlektüre und selbst ausgeführte Läufe belegt. Das einzige ausdrücklich externe Kriterium (produktive/bereitgestellte EUR-Referenzrechnung, Verifikationsschritt 7) kann zum jetzigen Zeitpunkt definitionsgemäß nicht abgenommen werden.

Kernbefunde im Einzelnen:

1. **Divisionskonvention korrekt und einheitlich.** Es existieren exakt zwei Umrechnungsstellen im gesamten Berichtspfad, beide Division: `PortfolioAnalysisReportService.cs:157` (`nativeMarketValue / fxRate.RatePerEur.Value`, aktueller Wert) und `PortfolioAnalysisReportService.cs:540` (`shares * close / fxRate.RatePerEur.Value`, historische Stichtage). Der Test `GetPortfolioReport_ForeignCurrencyPosition_ConvertsCurrentMarketValueToEur` belegt exakt die geforderte Referenzrechnung 10 × 100 USD / 1,25 = **800 EUR**; `GetPortfolioReport_MixedCurrencies_MatchesIndependentPerPositionRecalculation` rechnet USD/GBP/CHF/EUR positionsweise unabhängig nach (800 + 625 + 666,67 + 400). Kein Invertierungsfehler, keine parallele Konvention, kein paralleler Kurs-Cache (der Resolver-Puffer ist berichtslokal und verlangt: „während einer Berichtsberechnung je Währung und Datum zwischenzupuffern" — Test `ResolveAsync_CalledForRepeatedCurrencyDate_UsesCalculationLocalCache`).
2. **Vollständigkeit der Umstellung strukturell gesichert.** Struktur/Top-Positionen/Allokationen aggregieren ausschließlich `CurrentEurMarketValue` (positionsweise vorab umgerechnet, `BuildStructure` ab Zeile 363); Performance und Depotentwicklung laufen über denselben positionsweisen Stichtagshelfer `GetPortfolioValueOnDateAsync`. Historische FX-Stichtage sind numerisch belegt (`GetPortfolioReport_HistoricalForeignCurrencyValue_UsesHistoricalFxRate`: Vorjahr 800 EUR bei 1,25; laufendes Jahr 500 EUR bei 2,00).
3. **Keine Doppelumrechnung.** Buchungsbeträge (FIFO-Cost-Basis, Cashflows, Dividenden) werden nirgends umgerechnet; Test `…_DoesNotConvertTransactionAmountsAgain` assertiert bei Kurs 2,0 USD/EUR: Investiertes Kapital 1010 EUR und Netto-Einzahlungen 1000 EUR unverändert, während der Marktwert 500 EUR beträgt.
4. **Ersatzkurse sichtbar, kein stiller Fallback.** Fehlende tagesgenaue Kurse werden nur mit Kursdatum, Quelle und Staleness in Tagen ausgewiesen (`PortfolioFxRateUsageDto`, UI-Tabelle „Verwendete FX-Kurse"); zukunftsdatierte generische Fallbacks des `FxRateService` werden im Berichtskontext verworfen (`IsUsable`, Test `…_FutureStoredFallback_IsRejectedAndManualRateUsed`). Kurlose Positionen werden aus sämtlichen Aggregaten ausgenommen und der Bericht als unvollständig markiert (`IsComplete=false`, Test `…_MissingFxRate_ExcludesPositionAndMarksReportIncomplete`); ein stiller 1:1-Fallback existiert im Code nicht.
5. **Ergebnisqualität in DTO und UI.** Positions- und berichtsweise Metadaten (Kursdatum, Quelle, manuell/objektiv, Fallback, Alter, Ausschluss, nativer Wert, EUR-Wert) im DTO; die Screenshots der IIS-Abnahme zeigen die behauptete Anzeige tatsächlich: „FX-Bewertung unvollständig" mit ausgeschlossener XTS-Position und nach manueller Kurseingabe „FX-Bewertungsqualität" mit 800 + 100 = 900 EUR, Status „Ersatzkurs"/„Manuell", Alter 1 Tag, Quelle.
6. **Cache versioniert.** Diff belegt die Erhöhung `CacheSchemaVersion` „9" → „10" (#740-Ausgangsbasis unangetastet); der Versionsvergleich ist Stringgleichheit gegen den gespeicherten `Parameter`, Test `GetPortfolioReportAsync_ShouldRecalculate_WhenEntryHasPreviousCalculationVersion` (InlineData „7", „9") belegt Neuberechnung und Aktualisierung auf „10". Keine MCP-spezifische oder parallele Cachelogik im Diff (MCP nutzt den Bericht noch nicht; Controller verwendet denselben Cache-Service).
7. **Manuelle FX-Kurse regelkonform.** Benutzerbezogen mit `OwnerUserId` + `Guards.NotEmpty`, serverseitige Owner-Filterung in Service/Controller/Berichtsladung, eindeutiger Index `(OwnerUserId, CurrencyCode, Date)`, keine Schreibung in den globalen `CurrencyExchangeRates`-Pool (eigene Tabelle). Backup-Export ownergefiltert, Import mit `TryGetProperty`-Guard (alte Backups ohne Sektion lesbar — Test `ImportAsync_PayloadWithoutManualRateSection_StillWorks`), Sektion nicht in `RequiredDataProperties`, Duplikat-/Validierungslogik und Owner-Umschreibung auf den importierenden Benutzer vorhanden. Upsert invalidiert den Depotberichtscache.
8. **Nicht-Ziele eingehalten.** Keine konfigurierbare Berichtswährung, keine Fremdwährungskonten, keine Mehrwährungs-Buchhaltung, keine neuen FX-Provider im Diff; `FxRateService`/`IFxRateService` existierten bereits im Basisbranch (git-ls-tree belegt) und werden nur wiederverwendet, wie der Projektplan verlangt.
9. **Schritt-5-Verhalten intakt.** `PortfolioAnalysisReportServiceTests_Reversals` ist fachlich unverändert (einzig Konstruktor-Anpassung um `TestFxRateService.EurIdentity()`); die Reversal-Tests laufen in der selbst ausgeführten Suite grün, `IEffectiveSecurityTransactionService` bleibt die Transaktionsgrundlage.
10. **Persistenz/Projektregeln.** Migration im korrekten Pfad `Infrastructure/Migrations/` mit passendem `[Migration]`-Attribut, Designer und Snapshot; kein neues Enum (EnumCoverage nicht betroffen); resx-Parität de/en (je 166 `PortfolioReport_`-Schlüssel); `@rendermode InteractiveServer` vorhanden; keine root-absoluten Links in den neuen Razor-Artefakten.

## Abweichungen

- [ ] Keine fachlichen Abweichungen festgestellt. Formale/beobachtete Randpunkte stehen unter „Hinweise".

## Externe Verifikation ausstehend

| Akzeptanzkriterium | Fehlende Voraussetzung | Konkreter Verifikationsweg |
|---|---|---|
| „Die EUR-Berichtswerte der realen Referenzrechnung sind bestätigt oder Abweichungen sind fachlich erklärt und akzeptiert" (extern, Verifikationsschritt 7) | Produktive oder bereitgestellte Referenzdaten und Pre-Release-Stand; Referenzartefakte `Depotanalyse_2026.xlsx`/`repliziere_bericht.py` aus `_scratchpad` | In Schritt 7 vorgesehen: maschinell reproduzierbarer Abgleich der sechs Referenzwerte für 2026 gegen den Pre-Release-Stand, fachliche Erklärung und Anwender-Akzeptanz etwaiger Abweichungen |

## Verifikationsnachweise

| Kriterium / Behauptung | Selbst ausgeführter Nachweis | Beobachtung / Beleg |
|---|---|---|
| 10 × 100 USD @ 1,25 USD/EUR = 800 EUR | `dotnet test FinanceManager.Tests -c Release` (volle Suite, eigenhändig) | Test `…_ConvertsCurrentMarketValueToEur` assertiert exakt 800/1000/1,25 in Struktur und DTO; Suite grün |
| Gemischte Portfolios / keine Doppelumrechnung | dieselbe Suite, inhaltliche Testlektüre | `…_MixedCurrencies…` (USD/GBP/CHF/EUR, unabhängige Nachrechnung), `…_DoesNotConvertTransactionAmountsAgain` — beide inhaltlich deckend, grün |
| Unit-Gesamtsuite | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj -c Release` | **4339 bestanden, 0 fehlgeschlagen, 0 übersprungen**, Exit 0, 3m16s (dokumentiert waren 4337/4337; Differenz +2 durch den nach Dokumentation in den Basisbranch eingespielten Testinfrastruktur-Fix, kein Rückschritt) |
| Integrations-Gesamtsuite | `dotnet test FinanceManager.Tests.Integration -c Release` | **308/308 bestanden**, Exit 0, 10m52s — exakt der behauptete Zähler |
| `dotnet format` sauber | `dotnet format FinanceManager.sln --verify-no-changes --no-restore --severity error` | **Exit 0**, keine Formatabweichungen |
| Cache-Invalidierung Version „10" | Testlektüre + in Suite grün; Diff-Inspektion | Diff „9"→„10" in `PortfolioAnalysisReportCacheService.cs`; Theory mit alten Versionen „7"/„9" erzwingt Neuberechnung und speichert „10" |
| Historische FX-Stichtage | Testlektüre + in Suite grün | `…_HistoricalForeignCurrencyValue_UsesHistoricalFxRate`: 800 EUR (1,25) Vorjahr vs. 500 EUR (2,00) laufendes Jahr, beide Usages im Qualitäts-DTO |
| Ersatzkurs-Kennzeichnung | Testlektüre + Screenshot-Sichtung | Test assertiert `IsFallback`, `StalenessDays=3`, Quelle; Screenshot `2026-12-31-step6-fx-quality-incomplete.png` zeigt „Ersatzkurs", Kursdatum, Alter 1 Tag, „Fehlt" für kurlose Position |
| Unvollständigkeitsmarkierung + manuelle Kurse UI | Screenshot-Sichtung | `2026-12-31-step6-fx-quality-complete.png`: nach manuellem XTS-Kurs 800 + 100 = 900 EUR Gesamtmarktwert, Status „Manuell", Qualitätsanzeige vollständig |
| Manuelle FX-Kurse benutzerbezogen, Backup/Restore | Codeinspektion (`ManualCurrencyExchangeRateService`, Controller, `SetupImportService` ab Z. 1756, `BackupService` Z. 865ff.) + 5 Fokustests in Suite grün | Owner-Filterung serverseitig, Unique-Index, `TryGetProperty`-Guard, kein Schreiben in den globalen Pool, Replace-/Merge-Semantik getestet |
| Schritt-5-Storno-Semantik unverändert | Diff-Inspektion + volle Suite grün | Reversal-Testdatei nur Konstruktor-Anpassung; `PortfolioAnalysisReportServiceTests_Reversals` grün |
| Nicht-Ziele | Diff-Inspektion (`git diff --name-status`, 102 Dateien) | kein neuer Provider, keine Berichtswährungs-Konfiguration, keine Fremdwährungskonten im Diff; `FxRateService`/`IFxRateService` bereits im Basisbranch vorhanden (`git ls-tree` belegt) |

## Hinweise

- **Konservative Ausschlusssemantik:** Eine kurslos ausgeschlossene Position fällt vollständig aus allen Aggregaten — einschließlich ihrer umrechnungsunabhängigen EUR-Abrechnungswerte (investiertes Kapital, Cashflows, Dividenden). Das entspricht dem Wortlaut „die Position wird aus EUR-Summen ausgenommen" und ist sichtbar markiert, verzerrt aber Cashflow-/Kapitalwerte stärker als rein FX-abhängige Summen erfordern würden. Bewusst dokumentierte Designentscheidung, keine Abweichung.
- **Performance-Testabdeckung indirekt:** Es gibt keinen eigenen FX-Zahlen-Assert auf `Performance.TimeWeightedReturn`/Monatsrenditen; die Umrechnung ist strukturell garantiert, weil Performance und Depotentwicklung denselben positionsweisen Helfer `GetPortfolioValueOnDateAsync` nutzen, der über die Depotentwicklungs-Tests numerisch abgesichert ist. Die projektplanverlangte „testausgeschlossene Vollständigkeit" ist damit für die Performance nur über die strukturelle Gleichschaltung, nicht über eine eigene numerische Assertion belegt.
- **Migrations-Klassenname:** Die partielle Klasse heißt `_20261231171354_AddManualCurrencyExchangeRates` (Zeitpräfix im Namen), anders als alle Schwester-Migrationen (`AddXxx`). `[Migration]`-Attribut, Designer und Model-Snapshot sind konsistent, funktional irrelevant; entstanden vermutlich durch Übergabe des Zeitpräfixes als Migrationsname an `dotnet ef`. Formale Unschärfe gegen die Benennungskonvention, keine funktionale Abweichung.
- **Lazy-Provider-Füllung:** Der wiederverwendete `FxRateService` fragt fehlende FX-Kurse einmalig beim Provider nach und persistiert sie. Diese Infrastruktur ist älter als dieser Schritt und der Projektplan verlangt ausdrücklich ihre Wiederverwendung; das Nicht-Ziel „keine Live-Kursabfragen" wurde als „keine neue Live-Kurs-/Provider-Infrastruktur" interpretiert und ist so erfüllt.
- **E2E-Gesamtnachweis:** Der abgeschlossene E2E-Lauf (368/370) lief vor zwei reinen Testkorrekturen; Produktcode wurde danach nicht mehr geändert, die betroffenen Fälle sind fokussiert auf finalem Build grün. Die Nachweislücke ist im Feature-`test-results.md` selbst transparent deklariert.
- Die Umgebungsreferenz `Y:\Development\Entwicklungsumgebung\FinanceManager.md` wurde für diese Prüfung nicht herangezogen; alle Nachweise wurden auf dem angegebenen Repository-Arbeitsverzeichnis selbst erbracht.
