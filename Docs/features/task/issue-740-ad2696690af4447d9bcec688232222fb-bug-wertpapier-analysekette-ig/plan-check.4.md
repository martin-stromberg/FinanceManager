# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan lückenhaft

Vierter Durchlauf. Die beiden Lücken aus `plan-check.3.md` (P1, T1) sind geschlossen, alle neu dokumentierten Zahlen stimmen. Beim Nachrechnen der Schritte 4 und 5 ist aber ein weiterer, bisher unbeschriebener Fall aufgefallen:

- **P1:** Passt zu einem unverknüpften Storno nur ein **späterer** Kauf exakt, schließt Schritt 4 diesen echten Kauf aus. Die stornierten Käufe bleiben aktiv, und in der Zeitreihe entsteht wieder ein Phantombestand.
- **T1:** Kein geplanter Test deckt diesen Fall ab.

**Eine Anwenderentscheidung ist nötig** (eine Frage, siehe P1). Eine geänderte Regel weicht von der bestätigten Zuordnung ab, eine reine Dokumentation von zwei Akzeptanzkriterien.

Betroffen sind nur Altdaten mit unverknüpften negativen Käufen. Ob es solche Buchungen im Produktivbestand gibt, wurde nicht geprüft. Die zehn bestätigten Scope-Ausschlüsse, die Festlegungen zu den früheren Punkten 2 und 3 und die Implementierungssperre sind nicht als Lücke gewertet. Zeilenangaben beziehen sich auf `plan.md` vom 2026-12-22, 12:24 Uhr.

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Stornierter Kauf und seine Storno-Buchung haben keine Wirkung auf Lot, Bestand, Kapital und Cashflow | `SecurityReversalResolver` und gemeinsamer Ladedienst vor jeder Berechnung | Regressionstest, Berichtstests zu defekten Stornos, Resolver-Tests, Integrationstest, E2E 1 | Abgedeckt; Ausnahme siehe P1 |
| Neubuchung nach Storno wirkt, als hätte es die ursprüngliche Buchung nie gegeben | wie oben | Regressionstest, `…ShouldKeepOnlyRebookedLot_WhenReversalIsUnlinked`, E2E 2 | Lücke: Bei unverknüpften Stornos kann statt des Fehlkaufs die Neubuchung entfallen (P1, T1); sonst abgedeckt |
| Äquivalenz „fehlerhafte Buchung + Storno + Neubuchung ≡ nur Neubuchung" für Bericht und Einzelanalyse | Beide Pfade nutzen `IEffectiveSecurityTransactionService` | `…ShouldEqualReportWithoutFaultyBuy…`, `ReturnAnalysisServiceTests_Reversals`, E2E 2 | Abgedeckt für verknüpfte Stornos; unverknüpfte siehe P1 |
| Verkäufe nach einem Storno verbrauchen nur aktive Lots; realisierte Gewinne stimmen | FIFO auf der bereinigten Basis; Grenze bei früheren Verkäufen dokumentiert | `…ShouldConsumeOnlyActiveLots…`, `…ShouldKeepHolding_WhenSellWasReversed`, Gegenbeispiele (a) und (b), drei neue Resolver-Tests, E2E 8 | Abgedeckt; Ausnahme siehe P1 |
| Gebühren und Steuern stornierter Vorfälle ohne Beitrag | Eigenes Paar je Buchung, Vollständigkeitsprüfung je `GroupId` als letzter Schritt | Regressionstest inkl. Gebühr, `…ShouldIgnoreDividendAndTax…`, `…_GroupCompleteness`, E2E 7 | Abgedeckt |
| Stornierte Dividenden verändern weder Brutto- noch Netto-Dividenden | Elimination vor `NetDividends`, `BuildAnnualDividends` und Detailmetriken | `…ShouldIgnoreDividendAndTax…`, zwei Tests in `ReturnAnalysisServiceTests_Reversals`, E2E 7 | Abgedeckt |
| Kachel zeigt Netto-Dividenden, eindeutig beschriftet | `NetDividendsCurrentYear`, neue Texte in allen drei Ressourcendateien | `…ShouldMatchDepotDevelopmentNetDividends…`, E2E 4 | Abgedeckt |
| Bericht und Einzelanalyse konsistent (ohne Periodenrenditen, Ausschluss 6) | Gemeinsamer Ladedienst, Auswertung je Wertpapier, `SecurityCashflowHelper` | `SecurityAnalysisConsistencyTests` inkl. (a) und (b), `LoadAsync_ShouldReturnSameResult…`, E2E 5 | Abgedeckt |
| Keine Phantomposition; „aktive Menge 0, FIFO-Menge > 0" wird gemeldet statt als Position dargestellt | Bestandsabgleich je Buchungstag, `HasPhantomLots`, `DiscardedLots`, Art `PhantomPosition` | `…_ControlBalance`, `…_PhantomLots`, Berichtstests, Textprüfung in de und en, E2E 3 | Lücke: Phantombestand in der Zeitreihe, wenn Schritt 4 einen späteren Kauf zuordnet (P1, T1); sonst abgedeckt |
| Diagnose unterscheidet eliminierte Paare und inkonsistente Reste; keine Warnung bei ersetzten vorläufigen Buchungen | `PortfolioDataQualityDto`, `PortfolioDataQualityNotice`, Zusatzkriterium für ersetzte vorläufige Buchungen | `PortfolioDataQualityNoticeTests`, `…_PreliminaryReplacement`, Integrationstest, E2E 2, 3 und 9 | Abgedeckt |
| Alte Berichtscaches werden ungültig | `CacheSchemaVersion = "8"`, gleicher Commit wie die Berechnung | `…ShouldRecalculate_WhenEntryHasPreviousCalculationVersion`, E2E 6 | Abgedeckt |
| Architekturregeln aus `AGENTS.md` | Ablage, Endung `Dto`, Ressourcen de/en, relativer Link, vorhandener Rendermode; keine Migration und keine Backup-Erweiterung nötig | `EnumCoverageTests`, relativer Link in `PortfolioDataQualityNoticeTests`, Guard `RazorRootAbsolutePathTests` | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

- [ ] **T1 – Exakt passender Kauf liegt nach dem unverknüpften Storno** (Kriterien „Neubuchung …" und „keine Phantomposition"). Der Fall „Datum entscheidet" (Z. 357) nennt keine Richtung. `Resolve_ShouldKeepLaterBuy_WhenReversalQuantityIsUsedUp` (Z. 364) verwendet einen späteren Kauf von 20 statt 60 und löst Schritt 4 deshalb nicht aus. Nötig sind Resolver-Tests mit echtem `FifoCostBasisCalculator` für die drei Folgen aus P1. Die Erwartungswerte folgen der Entscheidung zu P1. Zu prüfen sind die aktiven Käufe, das investierte Kapital und `SharesHeldOnDate` **zwischen Storno und späterem Kauf**.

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

- [ ] **P1 – Schritt 4 kann einen echten späteren Kauf statt der stornierten Käufe ausschließen** (Z. 98–102).
  - **Ursache:** Schritt 4 sucht zuerst nach der exakten Menge und nimmt notfalls „das nächstliegende [Datum] danach". Findet er einen späteren Kauf, gilt der Storno als zugeordnet und erreicht Schritt 5 nicht mehr. Außerdem zählt der exakte Betrag vor dem Datum; ein späterer Kauf kann deshalb sogar einen früheren mit gleicher Menge verdrängen.
  - **Beispiele** (alle Stornos unverknüpft, `T` ist der Buchungstag):

    | Buchungsfolge | Ergebnis nach Plan | Richtig |
    |---|---|---|
    | T1: +30/−300; T2: +30/−300; T3: −60/+600; T4: Neubuchung +60/−900 | Die zwei stornierten Käufe bleiben, die Neubuchung entfällt; Kapital 600; Zeitreihe an T3: 60 Stück | Nur die Neubuchung; Kapital 900; an T3: 0 Stück |
    | Gegenbeispiel (a) mit späterem Kauf. T1: +60/−600; T2: −10/+100; T3: Verkauf 50/+550; T5: +10/−150 | Der Kauf an T5 entfällt; Kapital 100; Zeitreihe von T3 bis T5: 10 Stück | Kapital 150; von T3 bis T5: 0 Stück |
    | T1: +10/−150; T2: −10/+100; T3: Neubuchung +10/−100 | Der Fehlkauf bleibt, die Neubuchung entfällt; Kapital 150; Zeitreihe an T2: 10 Stück | Kapital 100; an T2: 0 Stück |

  - **Wirkung:** Der heutige Bestand stimmt in allen drei Beispielen. Falsch sind investiertes Kapital, Netto-Einzahlungen, Depotwerte und Renditen der Zwischenzeit und nach einem Verkauf der realisierte Gewinn (zweites Beispiel mit Verkauf 10/+160: 110 statt 60). Im zweiten Beispiel ändert ein neuer, unbeteiligter Kauf rückwirkend die Historie: Ohne ihn rechnet Schritt 5 richtig.
  - **Widerspruch:** zu den Kriterien „Neubuchung …" und „keine Phantomposition" sowie zur bestätigten Regel in Z. 68 („außer der Bestand wäre sonst ein Phantom"). Z. 69 begründet Schritt 5 gerade mit der Folge +60, −10, Verkauf 50.
  - **Nicht dokumentiert:** „Bekannte Grenzen" beschreibt nur Stornos ohne passenden Kauf und frühere Verkäufe. Auch die Hinweistexte passen nicht: `Explain_Unmatched` gilt für Stornos ohne passenden Kauf, der Zusatz in `Explain_Excluded` für bereits verkaufte Stücke. Beide warnen vor zu hohen Werten; das Kapital ist im ersten und zweiten Beispiel aber zu **niedrig**.
  - **Zu entscheiden (Anwender):**
    1. **Regel anpassen (Empfehlung):** Schritt 4 berücksichtigt zunächst nur Käufe am oder vor dem Stornodatum. Erst wenn die Stornomenge nach Schritt 5 noch offen ist, darf ein späterer, exakt passender Kauf zugeordnet werden; danach läuft Schritt 5 erneut. Alle drei Beispiele ergeben dann die richtigen Werte.
    2. **Regel beibehalten:** Der Fall wird als eigene bekannte Grenze mit Beispiel aufgenommen, und `Explain_Excluded` nennt ihn. Die Abweichung von den beiden Kriterien wird bewusst akzeptiert.
  - **Nicht empfohlen:** spätere Käufe ganz auszuschließen. Bei +30, +30, +20, −60 und späterem +60 stiege der Bestand dann von richtig 80 auf 140.

## Hinweise

### Lücken aus dem dritten Durchlauf

| Lücke | Stand |
|---|---|
| P1 | Geschlossen. Die Grenze ist mit Voraussetzung, Wirkung und Beispielen beschrieben; Z. 68, 72, 112 und 275 sind berichtigt. |
| T1 | Geschlossen. Alle drei Tests stehen in Z. 358, 359 und 362 und decken genau die geforderten Fälle ab. |

### Nachgerechnete Werte

Die Regel wurde unabhängig vom Planer nachgebaut. Alle Werte stimmen mit dem Plan überein:

| Stelle im Plan | Ergebnis |
|---|---|
| Früherer Verkauf, Beispiel (Z. 260) und erste Variante des Tests in Z. 359 | Struktur 58, Kapital 580, Zeitreihe 38 (zwischen Verkauf und Neubuchung 0), Gewinn 240 |
| Restverkauf 38/+456 (Z. 270) und zweite Variante des Tests | Bestand 0, Gewinn 316, Phantommeldung |
| Neubuchung mit ursprünglichem Datum (Z. 358) | Bestand 38, Gewinn 40, keine Oversell-Warnung |
| Exakter und offener Storno gemischt (Z. 362) | Bestand 0, Gewinn 60, 4 Buchungen |
| Mehrere gleich große Käufe (Z. 272) | Struktur 70 statt 10 |
| Neubuchung am Stornotag oder einen Tag später (Z. 257) | 118 bzw. 58 |
| Gewinnverschiebung (Z. 276) | 600 statt 500 |

### Suche nach weiteren Grenzfällen

- **Umfang:** rund 297.000 zufällige Buchungsfolgen mit einem oder mehreren unverknüpften Stornos, gleich großen Käufen und Verkäufen in beliebiger Reihenfolge.
- **Zusicherungen aus Z. 112:** in keinem Fall verletzt.
- **Widerspruchsfreie Daten:** In rund 71.000 Folgen war der tatsächliche Bestand nie negativ. In 1.031 davon zeigte die Zeitreihe an mindestens einem Tag Bestand, obwohl real keiner vorhanden war. **In jeder dieser Folgen lag ein zugeordneter Kauf nach dem Storno (P1).** Der Endbestand war nie zu niedrig, und falsche Endbestände gab es nur in den bereits dokumentierten Grenzfällen.
- **Einordnung:** Die Anteile gelten für Zufallsdaten, nicht für den Produktivbestand. Verknüpfte Stornos wurden nur anhand der Regel geprüft, nicht simuliert. Dabei fiel außer dem Randfall unten nichts auf.
- **Empfohlene Regel aus P1:** In einem zweiten Versuch mit rund 53.000 widerspruchsfreien Folgen sank die Zahl der Folgen mit Phantomtagen von 786 auf 23, ohne dass mehr Endbestände falsch waren. Ein kleiner Rest bliebe also als bekannte Grenze zu nennen.

### Hinweistexte

Der ergänzte Satz in `Explain_Excluded` ist verständlich und widerspricht den beiden anderen Texten nicht. `Explain_Unmatched` ist als Bedingung formuliert und bleibt daher auch richtig, wenn ein passender Kauf gefunden wurde.

### Weitere Punkte ohne Lückenstatus

- **Zeitreihe im Hinweistext:** Bei einem früheren Verkauf kann der Bestand in der Zwischenzeit auch zu niedrig sein (0 statt 40, Z. 267). Der Text nennt nur zu hohe Werte. Die Tabelle im Plan ist vollständig, ein Zusatz im Text ist verzichtbar.
- **Widersprüchlich verketteter Storno:** Verweist ein Kauf auf einen Storno, dessen eigener Verweis ins Leere führt, kann der Storno nach Schritt 3 zusätzlich eine gleich große Neubuchung verdrängen. Keiner der bekannten Erzeuger legt so etwas an, und der Backup-Import setzt nicht auflösbare Verweise auf `null`. Schritt 3 könnte Stornos ausnehmen, auf die ein bereits ausgeschlossener Kauf verweist.
