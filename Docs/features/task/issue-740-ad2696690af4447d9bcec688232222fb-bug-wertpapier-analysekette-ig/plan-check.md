# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

Siebter Durchlauf. T1, T2 und P1 aus `plan-check.6.md` sind vollständig und richtig behoben. Der erneute Abgleich des gesamten Plans mit Anforderung und Bestandsaufnahme ergab keine Lücke: Jedes Akzeptanzkriterium hat eine Umsetzung und einen Testnachweis, jeder Benutzerfluss einen E2E-Test oder eine Begründung, warum keiner nötig ist.

**Eine neue Anwenderentscheidung ist nicht nötig.** Offen ist nur die Implementierungsfreigabe (offener Punkt 1 im Plan).

Drei kleine Textergänzungen sind möglich, aber keine Voraussetzung (siehe „Hinweise"). Zeilenangaben beziehen sich auf `plan.md` vom 2026-12-22, 14:45 Uhr.

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Stornierter Kauf und seine Storno-Buchung haben keine Wirkung auf Lot, Bestand, Kapital und Cashflow | `SecurityReversalResolver` und gemeinsamer Ladedienst vor jeder Berechnung; Ausnahmen bei unverknüpften Stornos unter „Bekannte Grenzen" | Regressionstest, Berichtstests zu defekten Stornos, Resolver-Tests, Integrationstest, E2E 1 | Abgedeckt |
| Neubuchung nach Storno wirkt, als hätte es die ursprüngliche Buchung nie gegeben | wie oben; bei unverknüpften Stornos zeitlich geordnete Zuordnung | Regressionstest, `…ShouldKeepOnlyRebookedLot_WhenReversalIsUnlinked`, `Resolve_ShouldKeepLaterExactBuy_…`, E2E 2 | Abgedeckt |
| Äquivalenz „fehlerhafte Buchung + Storno + Neubuchung ≡ nur Neubuchung" für Bericht und Einzelanalyse | Beide Pfade nutzen `IEffectiveSecurityTransactionService` | `…ShouldEqualReportWithoutFaultyBuy…`, `ReturnAnalysisServiceTests_Reversals`, E2E 2 | Abgedeckt; Ausnahmen bei unverknüpften Stornos sind mit Zahlen dokumentiert |
| Verkäufe nach einem Storno verbrauchen nur aktive Lots; realisierte Gewinne stimmen | FIFO auf der bereinigten Basis; Grenze bei früheren Verkäufen dokumentiert | `…ShouldConsumeOnlyActiveLots…`, `…ShouldKeepHolding_WhenSellWasReversed`, Gegenbeispiele (a) und (b), E2E 8 | Abgedeckt |
| Gebühren und Steuern stornierter Vorfälle ohne Beitrag | Eigenes Paar je Buchung, Vollständigkeitsprüfung je `GroupId` als letzter Schritt | Regressionstest inkl. Gebühr, `…ShouldIgnoreDividendAndTax…`, `…_GroupCompleteness`, E2E 7 | Abgedeckt |
| Stornierte Dividenden verändern weder Brutto- noch Netto-Dividenden | Elimination vor `NetDividends`, `BuildAnnualDividends` und Detailmetriken | `…ShouldIgnoreDividendAndTax…`, zwei Tests in `ReturnAnalysisServiceTests_Reversals`, E2E 7 | Abgedeckt |
| Kachel zeigt Netto-Dividenden, eindeutig beschriftet | `NetDividendsCurrentYear`, neue Texte in allen drei Ressourcendateien | `…ShouldMatchDepotDevelopmentNetDividends…`, E2E 4 | Abgedeckt |
| Bericht und Einzelanalyse konsistent (ohne Periodenrenditen, Ausschluss 6) | Gemeinsamer Ladedienst, Auswertung je Wertpapier, `SecurityCashflowHelper` | `SecurityAnalysisConsistencyTests`, `LoadAsync_ShouldReturnSameResult…`, E2E 5 | Abgedeckt |
| Keine Phantomposition; „aktive Menge 0, FIFO-Menge > 0" wird gemeldet statt als Position dargestellt | Bestandsabgleich je Buchungstag, `HasPhantomLots`, `DiscardedLots`, Art `PhantomPosition` | `…_ControlBalance`, `…_PhantomLots`, `Resolve_ShouldKeepCurrentHolding_…` (Restgrenze), Berichtstests, E2E 3 | Abgedeckt; seltene Restgrenze in der Zeitreihe ist dokumentiert |
| Diagnose unterscheidet eliminierte Paare und inkonsistente Reste; keine Warnung bei ersetzten vorläufigen Buchungen | `PortfolioDataQualityDto`, `PortfolioDataQualityNotice`, Zusatzkriterium für ersetzte vorläufige Buchungen | `PortfolioDataQualityNoticeTests`, `…_PreliminaryReplacement`, Integrationstest, E2E 2, 3 und 9 | Abgedeckt |
| Alte Berichtscaches werden ungültig | `CacheSchemaVersion = "8"`, gleicher Commit wie die Berechnung | `…ShouldRecalculate_WhenEntryHasPreviousCalculationVersion`, E2E 6 | Abgedeckt |
| Architekturregeln aus `AGENTS.md` | Ablage, Endung `Dto`, Ressourcen de/en, relativer Link, vorhandener Rendermode; keine Migration und keine Backup-Erweiterung nötig | `EnumCoverageTests`, relativer Link in `PortfolioDataQualityNoticeTests`, Guard `RazorRootAbsolutePathTests` | Abgedeckt |

Auch die übrigen Pflichtteile sind vorhanden: Die Scope-Klärung ist gefüllt, alle zehn Ausschlüsse sind begründet und bestätigt, und die Akzeptanzszenarien enthalten einen vollständigen Happy Path sowie Fälle ohne Ausgangsobjekte. `inventory/querschnitt.md` gibt es nicht.

## Fehlende oder unvollständige Testanforderungen

Keine.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Kauf über die Oberfläche stornieren, Bericht erneut öffnen | `ReversedBuy_ShouldDisappearFromReport_WhenReversedInUi` | Abgedeckt |
| Fehlkauf, Storno und Neubuchung im Bericht | `Report_ShouldShowOnlyRebookedPosition_WhenCorrectionChainExists` | Abgedeckt |
| Inkonsistentes Paar: keine Position, Warnung, Link, Layoutgrenzen | `Report_ShouldShowWarningWithoutPosition_WhenReversalIsInconsistent` | Abgedeckt (BoundingBox-Prüfung auf Desktop und mobil) |
| Netto-Dividenden-Kachel mit Beschriftung und Hilfetext | `CashflowTile_ShouldShowNetDividends_WhenTaxWasBooked` | Abgedeckt |
| Stornierte Dividende mit Steuer | `CashflowTile_ShouldIgnoreReversedDividend_WhenDividendGroupWasReversed` | Abgedeckt |
| Verkauf nach korrigiertem Kauf, realisierter Gewinn in der Kachel | `CashflowTile_ShouldShowRealizedGainOfActiveLots_WhenSellFollowsReversedBuy` | Abgedeckt |
| Vorläufiger Kauf wird durch einen echten Auszug ersetzt | `Report_ShouldShowBuyOnceWithoutWarning_WhenPreliminaryBuyWasReplaced` | Abgedeckt |
| Einzelwertpapierseite und Bericht zeigen denselben Bestand | `SecurityPerformance_ShouldMatchReportHolding_WhenCorrectionChainExists` | Abgedeckt |
| Erster Aufruf nach dem Update mit altem Cache | `Report_ShouldIgnoreStoredReport_WhenCalculatedByPreviousVersion` | Abgedeckt |
| Einseitig oder nicht verknüpfter Storno, auch mit Verkäufen oder späteren Käufen | – | Nicht erforderlich: über die Oberfläche nicht erzeugbar, Anzeige wie in E2E 3 (Begründung steht im Plan) |
| Reine Phantomposition | – | Nicht erforderlich: gleicher Anzeigeweg wie E2E 3, eigener Text im Komponententest wörtlich geprüft (Begründung steht im Plan) |
| Bestand ohne Befund zeigt keinen Hinweis | Komponententest, bestehende E2E-Tests | Nicht erforderlich: keine neue Nutzeraktion |
| Benutzertrennung | `LoadAsync_ShouldReturnOnlyOwnSecurities_WhenOtherUserHasPostings` | Nicht erforderlich: keine neue Berechtigungsregel |

## Fehlende oder unvollständige Planbestandteile

Keine.

## Hinweise

### Lücken aus dem sechsten Durchlauf

| Lücke | Stand |
|---|---|
| T1 | Geschlossen (Z. 407). Der Test prüft `SharesHeldOnDate` an T2, T3 und T4 (je 50), verweist auf die Grenze und nennt die tatsächlichen Werte: Kapital 580 sowie 40, 20 und 30 Stück. Aufgabe 63 ist ergänzt. |
| T2 | Geschlossen. Z. 417 nennt 60 statt 50 und 30 statt 20 Stück samt Verweis auf die Grenze, Z. 408 zusätzlich das Kapital 200 statt 240. Die Aufgaben 64 und 66 sind ergänzt. |
| P1 | Geschlossen. Z. 296 nennt Netto-Einzahlungen, externen Cashflow und den Beginn der Abweichung beim Fehlkauf. Die Jahrestabelle (Z. 309–313) und der Satz zum unbeteiligten Kauf (Z. 315) stimmen. Der allgemeine Satz steht in Z. 272. Z. 139, 189, 406 und 494 sind angepasst; die frühere Einschränkung „falls der spätere Kauf die Neubuchung ist" kommt nicht mehr vor. |

### Beispielzeile Z. 141: Korrektur nicht nötig

Die Zahlen des Subagenten stimmen. Mit den Beträgen aus Z. 278 ergibt sich:

| Größe | Bericht | Tatsächlich |
|---|---|---|
| Bestand in der Struktur | 58 | 38 |
| Investiertes Kapital | 580 | 380 |
| Realisierter Gewinn | 240 | 40 |
| Netto-Einzahlungen | 340 | 340 |

Z. 141 ist nicht falsch, nur kürzer als die Beschreibung der Grenze. Die Zeile verweist auf die Grenze, und dort steht das Kapital in der Tabelle (Z. 283). Auch der Anwendertext `Explain_Excluded` (Z. 188) und die Freigabefrage (Z. 494) nennen es. Umsetzung und Tests ändern sich dadurch nicht.

### Die beiden Grenzen Z. 274 und Z. 295 sind verschiedene Fälle

Beide beginnen gleich: Schritt 4 findet keinen passenden früheren Kauf, und der Bestand bleibt positiv. Danach entscheidet Schritt 6, welcher Fall vorliegt:

| | Z. 274: Storno-Kauf ohne passenden Kauf | Z. 295: Späterer Kauf bei weiter offener Stornomenge |
|---|---|---|
| Schritt 6 | findet keinen passenden späteren Kauf | schließt einen exakt passenden späteren Kauf aus |
| Ausgeschlossen wird | nur der Storno | der Storno und der spätere Kauf |
| Bestand heute | zu hoch | richtig |
| Bestand davor | ab dem Storno zu hoch | zwischen Storno und späterem Kauf zu hoch |
| Buchungen in der Meldung | 1 | 2 |

Es gibt weder eine Dopplung noch einen Widerspruch. In 65.025 widerspruchsfreien Zufallsfolgen mit genau einem Storno trat nie beides zugleich auf: In allen 30.535 Folgen mit offen gebliebener Stornomenge war der heutige Bestand zu hoch, in allen 6.023 Folgen mit Zuordnung in Schritt 6 war er richtig. Bei mehreren Stornos kann eine Buchungsfolge beide Grenzen enthalten; dann gilt jede für ihren eigenen Storno.

### Mögliche Textergänzungen (freiwillig)

Diese Punkte ändern weder Regel noch Testwerte und erfordern keinen weiteren Prüfdurchlauf:

1. **Z. 141:** „Bestand, investiertes Kapital und Gewinn können zu hoch sein".
2. **Z. 411:** Im XML-Kommentar zusätzlich das tatsächliche Kapital nennen (380 statt 580). Der Test prüft das Kapital nicht.
3. **Z. 274:** Auch der realisierte Gewinn kann abweichen, wenn später zu einem anderen Preis gekauft und dann verkauft wird. Beispiel: +60/−600, −10/+100, +20/−400, Verkauf von 60 für 1.200 ergibt 600 statt 500.

Bei der Umsetzung zu beachten, wie schon in `plan-check.6.md` vermerkt: Die Kategorielegende zeigt bei einer reinen Phantomposition weiterhin eine Zeile mit 0 %. Der Test in Z. 399 sollte deshalb keine leere `AssetAllocation` erwarten.

### Umfang der Nachrechnung

- **Neu gerechnet:** Die Schritte 3 bis 6 wurden erneut nur nach dem Plantext programmiert. Alle Beispiele zu unverknüpften Stornos (Z. 129–142), die Zahlen unter „Bekannte Grenzen" und die festen Werte der zugehörigen Tests stimmen. Ausgenommen sind die Simulationszahlen in Z. 321. In 60.000 Zufallsfolgen lieferte das Programm dieselben Ergebnisse wie das aus dem sechsten Durchlauf.
- **Nur gelesen:** Schritte 1, 2 und 7 (verknüpfte Stornos, Gruppenregel).
- **Nicht wiederholt:** die Simulation zu Z. 321 und die Zusicherung je Buchungstag (Z. 122). Beide wurden im fünften Durchlauf geprüft.
- **Am Code geprüft:** Berechnung und Cache des Portfolioberichts, FIFO-Rechner, Bestandsermittlung, Ersetzen vorläufiger Buchungen, Berichtsseite, Ressourcendateien und die Liste der betroffenen bestehenden Tests. Die Angaben im Plan treffen zu. Der Hinweisbereich erscheint auch, wenn der Bericht keine Position enthält, denn die Seite kennt keinen eigenen Leerzustand.
