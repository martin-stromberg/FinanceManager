# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan lückenhaft

Fünfter Durchlauf. Der Fehler aus `plan-check.4.md` (P1, T1) ist behoben: Die zeitlich geordnete Zuordnung (Schritte 4 bis 6) ist eindeutig beschrieben, widerspruchsfrei und rechnet richtig. Die Beispiele, Testwerte und Simulationszahlen des Plans zu unverknüpften Stornos wurden nachgerechnet und stimmen.

Es bleibt eine Lücke in der Beschreibung, mit einer zugehörigen Testergänzung:

- **P1:** Die bekannte Grenze zu Schritt 6 nennt nur einen „unbeteiligten" späteren Kauf. Liegt daneben anderer Bestand im Depot, entfällt genauso die **echte Neubuchung**. Außerdem ist der Bestand zwischen Storno und späterem Kauf zu hoch; auch das fehlt.
- **T1:** Der vorhandene Testfall hält den abweichenden Wert fest, ohne ihn als Abweichung zu kennzeichnen.

**Eine neue Anwenderentscheidung ist nicht nötig.** Der Plan setzt die bestätigte Regel richtig um; es genügen Textkorrekturen an vier Stellen und eine Testergänzung. Der Anwender sollte die Folge aber kennen, denn die Beispiele, über die er entschieden hat, enthielten bei der Neubuchung keinen weiteren Bestand (siehe „Hinweise").

Betroffen sind nur unverknüpfte Storno-Käufe, deren Menge zu keinem früheren Kauf passt (Sammel- oder Teilstorno). Verknüpfte Stornos und einzelne Fehlkäufe rechnen auch mit weiterem Bestand richtig. Ob es betroffene Buchungen im Produktivbestand gibt, ist nicht geprüft. Zeilenangaben beziehen sich auf `plan.md` vom 2026-12-22.

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Stornierter Kauf und seine Storno-Buchung haben keine Wirkung auf Lot, Bestand, Kapital und Cashflow | `SecurityReversalResolver` und gemeinsamer Ladedienst vor jeder Berechnung | Regressionstest, Berichtstests zu defekten Stornos, Resolver-Tests, Integrationstest, E2E 1 | Abgedeckt |
| Neubuchung nach Storno wirkt, als hätte es die ursprüngliche Buchung nie gegeben | wie oben; bei unverknüpften Stornos zeitlich geordnete Zuordnung | Regressionstest, `…ShouldKeepOnlyRebookedLot_WhenReversalIsUnlinked`, `Resolve_ShouldKeepLaterExactBuy_…`, E2E 2 | Lücke: Ausnahme bei Sammel- und Teilstornos mit weiterem Bestand ist nicht benannt (P1, T1); sonst abgedeckt |
| Äquivalenz „fehlerhafte Buchung + Storno + Neubuchung ≡ nur Neubuchung" für Bericht und Einzelanalyse | Beide Pfade nutzen `IEffectiveSecurityTransactionService` | `…ShouldEqualReportWithoutFaultyBuy…`, `ReturnAnalysisServiceTests_Reversals`, E2E 2 | Abgedeckt für verknüpfte Stornos; unverknüpfte siehe P1 |
| Verkäufe nach einem Storno verbrauchen nur aktive Lots; realisierte Gewinne stimmen | FIFO auf der bereinigten Basis; Grenze bei früheren Verkäufen dokumentiert | `…ShouldConsumeOnlyActiveLots…`, `…ShouldKeepHolding_WhenSellWasReversed`, Gegenbeispiele (a) und (b), E2E 8 | Abgedeckt |
| Gebühren und Steuern stornierter Vorfälle ohne Beitrag | Eigenes Paar je Buchung, Vollständigkeitsprüfung je `GroupId` als letzter Schritt | Regressionstest inkl. Gebühr, `…ShouldIgnoreDividendAndTax…`, `…_GroupCompleteness`, E2E 7 | Abgedeckt |
| Stornierte Dividenden verändern weder Brutto- noch Netto-Dividenden | Elimination vor `NetDividends`, `BuildAnnualDividends` und Detailmetriken | `…ShouldIgnoreDividendAndTax…`, zwei Tests in `ReturnAnalysisServiceTests_Reversals`, E2E 7 | Abgedeckt |
| Kachel zeigt Netto-Dividenden, eindeutig beschriftet | `NetDividendsCurrentYear`, neue Texte in allen drei Ressourcendateien | `…ShouldMatchDepotDevelopmentNetDividends…`, E2E 4 | Abgedeckt |
| Bericht und Einzelanalyse konsistent (ohne Periodenrenditen, Ausschluss 6) | Gemeinsamer Ladedienst, Auswertung je Wertpapier, `SecurityCashflowHelper` | `SecurityAnalysisConsistencyTests`, `LoadAsync_ShouldReturnSameResult…`, E2E 5 | Abgedeckt |
| Keine Phantomposition; „aktive Menge 0, FIFO-Menge > 0" wird gemeldet statt als Position dargestellt | Bestandsabgleich je Buchungstag, `HasPhantomLots`, `DiscardedLots`, Art `PhantomPosition` | `…_ControlBalance`, `…_PhantomLots`, `Resolve_ShouldKeepCurrentHolding_…` (Restgrenze), Berichtstests, E2E 3 | Abgedeckt; seltene Restgrenze in der Zeitreihe ist dokumentiert |
| Diagnose unterscheidet eliminierte Paare und inkonsistente Reste; keine Warnung bei ersetzten vorläufigen Buchungen | `PortfolioDataQualityDto`, `PortfolioDataQualityNotice`, Zusatzkriterium für ersetzte vorläufige Buchungen | `PortfolioDataQualityNoticeTests`, `…_PreliminaryReplacement`, Integrationstest, E2E 2, 3 und 9 | Abgedeckt |
| Alte Berichtscaches werden ungültig | `CacheSchemaVersion = "8"`, gleicher Commit wie die Berechnung | `…ShouldRecalculate_WhenEntryHasPreviousCalculationVersion`, E2E 6 | Abgedeckt |
| Architekturregeln aus `AGENTS.md` | Ablage, Endung `Dto`, Ressourcen de/en, relativer Link, vorhandener Rendermode; keine Migration und keine Backup-Erweiterung nötig | `EnumCoverageTests`, relativer Link in `PortfolioDataQualityNoticeTests`, Guard `RazorRootAbsolutePathTests` | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

- [ ] **T1 – Abweichung im Testfall (1) kennzeichnen** (Kriterium „Neubuchung …"). `Resolve_ShouldMatchLaterExactBuy_WhenReversalStaysOpen` (Z. 382) erwartet im Fall (1) 80 Stück und Kapital 800, ohne Hinweis auf eine Abweichung. Im Fall (3) steht dagegen der tatsächliche Wert dabei. Zu ergänzen sind:
  - Fall (1): Der XML-Kommentar nennt das tatsächliche Kapital 1.100, falls der spätere Kauf die Neubuchung ist.
  - Fälle (1) und (3): `SharesHeldOnDate` zwischen Storno und späterem Kauf prüfen. Erwartet werden nach Plan 80 (tatsächlich 20) und 60 (tatsächlich 50).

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

- [ ] **P1 – Bekannte Grenze zu Schritt 6 ist unvollständig beschrieben** (Z. 68, 139, 293, 462).
  - **Ursache:** Schritt 5 verrechnet einen Storno nur, wenn der Kontrollbestand auf 0 fällt. Liegt weiterer Bestand im Depot, bleibt der Storno offen, und Schritt 6 schließt den exakt passenden späteren Kauf aus. Ob dieser unbeteiligt oder die Neubuchung ist, spielt keine Rolle.
  - **Beispiel:** das erste Beispiel aus dem vierten Durchlauf, ergänzt um 20 Stück anderen Bestand. T1: +20/−200 und +30/−300; T2: +30/−300; T3: unverknüpfter Storno −60/+600; T4: Neubuchung +60/−900.

    | Größe | Ohne die 20 Stück | Mit den 20 Stück nach Plan | Mit den 20 Stück richtig |
    |---|---|---|---|
    | Aktive Käufe | nur die Neubuchung | +20, +30, +30; die Neubuchung entfällt | +20 und die Neubuchung |
    | Bestand heute | 60 | 80 | 80 |
    | Investiertes Kapital | 900 | 800 | 1.100 |
    | Bestand zwischen Storno und Neubuchung | 0 | 80 | 20 |

  - **Was im Plan fehlt oder zu weit geht:**
    1. Z. 293 spricht nur vom „unbeteiligten" Kauf. Dass die Neubuchung selbst entfallen kann, steht dort nicht, obwohl es ein Akzeptanzkriterium betrifft.
    2. Z. 293 nennt als Abweichung nur das Kapital. Der Bestand ist aber bis zum späteren Kauf um die Stornomenge zu hoch (im dortigen Beispiel 60 statt 50). Liegt ein Jahreswechsel dazwischen, sind auch Jahresendwert und Renditen betroffen. Die folgende Grenze (Z. 294–297) behandelt nur Tage ohne realen Bestand.
    3. Z. 139 führt dieselbe Buchungsfolge als normales Beispiel, ohne Vermerk „bekannte Grenze" wie in Z. 141.
    4. Z. 68 klingt, als sei der Ausschluss eines echten späteren Kaufs behoben. Das gilt nur, solange kein weiterer Bestand vorhanden ist. Auch Akzeptanzszenario 11 (Z. 462) setzt das voraus, nennt es aber nicht.
  - **Kein Regelverstoß:** Das Verhalten folgt direkt aus der bestätigten Regel. Der heutige Bestand stimmt; ohne Schritt 6 wären es 140 Stück. Der Hinweistext `Explain_Unmatched` warnt bereits zutreffend vor abweichendem Kapital, Gewinn und früheren Beständen und muss nicht geändert werden.
  - **Vorschlag für Z. 293:** „**Späterer Kauf bei weiter offener Stornomenge:** Bleibt der Bestand nach dem Storno durchgehend positiv, ordnet Schritt 6 einen exakt passenden späteren Kauf zu. Das kann ein unbeteiligter Kauf sein oder die echte Neubuchung, wenn daneben anderer Bestand liegt. Der heutige Bestand stimmt. Investiertes Kapital und realisierter Gewinn können abweichen, und zwischen Storno und späterem Kauf ist der Bestand um die Stornomenge zu hoch." Dazu beide Beispiele mit Kapital und Zwischenbestand.
  - **Weitere Anpassungen:** Z. 139 als bekannte Grenze kennzeichnen, in Z. 68 die Einschränkung ergänzen und in Z. 462 den Ausgangszustand um „kein weiterer Bestand" erweitern.

## Hinweise

### Information an den Anwender

Die Empfehlung im vierten Durchlauf sagte, alle drei Beispiele ergäben mit der neuen Regel die richtigen Werte. Das stimmt, gilt beim ersten Beispiel aber nur ohne weiteren Bestand. Die Folge aus P1 sollte deshalb spätestens bei der ausstehenden Implementierungsfreigabe genannt werden, zusammen mit der dort schon vorgesehenen Berichtigung.

**Mögliche Alternative, keine Voraussetzung:** Schritt 6 könnte statt des späteren Kaufs die jüngsten am Stornotag offenen Stücke kürzen, sofern genug vorhanden sind. In 20.000 konstruierten Ketten mit weiterem Bestand und echter Neubuchung zeigte sich:

| Größe | Regel des Plans | Alternative |
|---|---|---|
| Heutiger Bestand richtig | 20.000 | 20.000 |
| Investiertes Kapital richtig | 0 | 17.443 |
| Bestand am Stornotag richtig | 2.557 | 20.000 |

Die Ketten enthielten keine Verkäufe; die Alternative ist also nicht vollständig geprüft. Sie wäre eine Änderung der bestätigten Regel und bräuchte dann eine Anwenderentscheidung. Interessant ist sie vor allem, falls die erwogene eigene Erfassung für diese Stornoart ebenfalls ohne Verknüpfung arbeiten soll.

### Lücken aus dem vierten Durchlauf

| Lücke | Stand |
|---|---|
| P1 | Regel wie empfohlen umgesetzt: Schritt 4 sieht nur Käufe am oder vor dem Stornodatum, Schritt 6 ist der Rückfall, danach läuft Schritt 5 neu. Alle drei Beispiele ergeben die richtigen Werte. Offen ist nur die Beschreibung der Restwirkung (neues P1). |
| T1 | Geschlossen. Die drei Folgen, der Rückfall, mehrere offene Stornos, die Restgrenze und die Neubuchung am Stornotag haben je einen Testfall mit festen Werten. |

Die Punkte aus den Durchläufen 1 bis 3 sind weiterhin richtig umgesetzt.

### Nachgerechnete Werte

- **Beispiele und Tests:** Die Schritte 3 bis 6 wurden nur anhand des Plantexts neu programmiert. Die Beispiele zu unverknüpften Stornos, die Werte der zugehörigen Resolver-Tests und die Zahlen dazu unter „Bekannte Grenzen" stimmen. Verknüpfte Stornos und die Gruppenregel (Schritte 1, 2 und 7) wurden nur anhand des Textes geprüft.
- **Simulationszahlen des Plans:** Mit dem vorhandenen Skript exakt reproduziert: 267.195 Folgen, 3.974 auf 72, davon 68 mit richtigem Endbestand; im kleineren Datensatz 786 auf 13.
- **Eigene Zufallsläufe:** Rund 133.000 weitere Folgen, teils mit Käufen, deren Gegenstück fehlt. Beide Zusicherungen aus Z. 122 und die Obergrenze für Wiederholungen aus Z. 69 waren nie verletzt. Der Endbestand war bei widerspruchsfreien Daten nie zu niedrig.

### Restgrenze „Bestand in der Zwischenzeit" (Z. 294–297)

Vollständig und richtig beschrieben. Die beobachtete Voraussetzung lässt sich für widerspruchsfreie, unverknüpfte Folgen auch begründen: Ohne einen in Schritt 4 zugeordneten Kauf wird der Kontrollbestand nie negativ. An einem Tag mit Bestand 0 verrechnet Schritt 5 dann jeden offenen Storno vollständig, und für Schritt 6 bleibt keiner übrig. Der Satz zum fehlenden Beweis könnte entsprechend enger gefasst werden.

### Scope-Ausschlüsse und offene Punkte

Alle zehn Ausschlüsse sind bestätigt und stimmen mit der geplanten Umsetzung überein. Ausschluss 4 passt auch zum Code: Das MCP-Werkzeug zur Wertpapieranalyse nutzt `OpenQuantity` und keinen der geänderten Pfade. Offener Punkt 1 ist die Implementierungssperre und keine Lücke.
