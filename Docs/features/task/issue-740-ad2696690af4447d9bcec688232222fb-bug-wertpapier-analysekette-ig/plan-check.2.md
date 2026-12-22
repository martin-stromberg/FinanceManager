# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan lückenhaft

Zweiter Durchlauf. Von den zehn Lücken des ersten Durchlaufs (`plan-check.1.md`) sind neun geschlossen; P1 ist für den Normalfall gelöst, aber nicht vollständig. Es bleiben fünf Lücken: drei Planbestandteile (P1–P3) und zwei Testanforderungen (T1, T2). Inhaltlich schwer wiegt nur P1 mit T1. P2 mit T2 betrifft den Text der Warnung, P3 ist eine reine Namensfrage.

Eine weitere Anwenderentscheidung ist nicht nötig. Die zehn bestätigten Scope-Ausschlüsse und die Implementierungssperre sind nicht als Lücke gewertet. Zeilenangaben beziehen sich auf den Stand vom 2026-12-22, 11:59 Uhr.

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Stornierter Kauf und seine Storno-Buchung haben keine Wirkung auf Lot, Bestand, Kapital und Cashflow | `SecurityReversalResolver` und gemeinsamer Ladedienst vor jeder Berechnung; einseitige und exakt passende unverknüpfte Stornos eingeschlossen | Regressionstest, vier Berichtstests zu defekten Stornos, Resolver-Tests, Integrationstest, E2E 1 | Abgedeckt |
| Neubuchung nach Storno wirkt, als hätte es die ursprüngliche Buchung nie gegeben | wie oben | Regressionstest, `…ShouldKeepOnlyRebookedLot_WhenReversalIsUnlinked`, E2E 2 | Abgedeckt |
| Äquivalenz „fehlerhafte Buchung + Storno + Neubuchung ≡ nur Neubuchung" für Bericht und Einzelanalyse | Beide Pfade nutzen `IEffectiveSecurityTransactionService` | `…ShouldEqualReportWithoutFaultyBuy…`, `ReturnAnalysisServiceTests_Reversals` (inkl. KPI-Aufschlüsselung), E2E 2 | Abgedeckt |
| Verkäufe nach einem Storno verbrauchen nur aktive Lots; realisierte Gewinne stimmen | FIFO läuft auf der bereinigten Basis | `…ShouldConsumeOnlyActiveLots…`, `…ShouldKeepHolding_WhenSellWasReversed`, E2E 8 | Abgedeckt für konsistente Paare; Sonderfall bei unverknüpften Stornos siehe P1 |
| Gebühren und Steuern stornierter Vorfälle ohne Beitrag | Eigenes Paar je Buchung, Vollständigkeitsprüfung je `GroupId` als letzter Schritt | Regressionstest inkl. Gebühr, `…ShouldIgnoreDividendAndTax…`, `…_GroupCompleteness`, E2E 7 | Abgedeckt |
| Stornierte Dividenden verändern weder Brutto- noch Netto-Dividenden | Elimination vor `NetDividends`, `BuildAnnualDividends` und Detailmetriken | `…ShouldIgnoreDividendAndTax…`, `GetPeriodicReturnsAsync_ShouldKeepGrossAndNetDividends…`, `GetDetailedMetricsAsync_ShouldKeepDividendYield…`, E2E 7 | Abgedeckt |
| Kachel zeigt Netto-Dividenden, eindeutig beschriftet | `NetDividendsCurrentYear`, neue Texte in de und en | `…ShouldMatchDepotDevelopmentNetDividends…`, E2E 4 | Abgedeckt |
| Bericht und Einzelanalyse konsistent (ohne Periodenrenditen, Ausschluss 6) | Gemeinsamer Ladedienst, Auswertung immer je Wertpapier, `SecurityCashflowHelper` | `SecurityAnalysisConsistencyTests`, `LoadAsync_ShouldReturnSameResult…`, `…ShouldExcludeBothSides_WhenOnlyReversalIsLinked`, E2E 5 | Abgedeckt |
| Keine Phantomposition; „aktive Menge 0, FIFO-Menge > 0" wird gemeldet statt als Position dargestellt | Zuordnung und Kontrollbestand im Resolver, `HasPhantomLots`, Art `PhantomPosition` | `FifoCostBasisCalculatorTests_PhantomLots`, `…ShouldReportPhantomPosition…`, konsistente Xtrackers-Kette, E2E 3 | Lücke: Phantombestand bleibt möglich (P1, T1); Text und Anzahl der Phantommeldung falsch bzw. undefiniert (P2, T2) |
| Diagnose unterscheidet eliminierte Paare und inkonsistente Reste; keine Warnung bei ersetzten vorläufigen Buchungen | `PortfolioDataQualityDto`, `PortfolioDataQualityNotice`, Zusatzkriterium für ersetzte vorläufige Buchungen | `PortfolioDataQualityNoticeTests`, `…_PreliminaryReplacement` mit zwei Gegenproben, Integrationstest, E2E 2, 3 und 9 | Abgedeckt |
| Alte Berichtscaches werden ungültig | `CacheSchemaVersion = "8"`, gleicher Commit wie die Berechnung | `…ShouldRecalculate_WhenEntryHasPreviousCalculationVersion`, E2E 6 | Abgedeckt |
| Architekturregeln aus `AGENTS.md` | Ablage, Ressourcen de/en, relativer Link, vorhandener Rendermode; keine persistierten Felder, daher weder Migration noch Backup-Erweiterung | `EnumCoverageTests`, relativer Link in `PortfolioDataQualityNoticeTests`, Guard `RazorRootAbsolutePathTests` | Lücke: zwei neue API-Records ohne vorgeschriebene Endung (P3) |

## Fehlende oder unvollständige Testanforderungen

- [ ] **T1 – Unverknüpfter Storno ohne passenden Kauf, kombiniert mit Verkäufen** (Kriterium „keine Phantomposition"). Der geplante Fall „positiver Kontrollbestand ohne Treffer" endet mit dem Storno; kein Test enthält einen Verkauf. Nötig sind Resolver-Tests und mindestens ein Berichtstest (Struktur **und** Zeitreihe) für:
  - (a) +60, −10 unverknüpft, danach Verkauf von 50. Erwartung: Bestand 0, keine Position, Meldung vorhanden.
  - (b) +60, +10, Verkauf von 20, −50 unverknüpft, danach Kauf +30. Erwartung laut Festlegung aus P1 für Bestand (real 30) und realisierten Gewinn.
- [ ] **T2 – Meldung einer Phantomposition im Hinweisbereich** (Kriterium „wird diagnostisch sichtbar"). Der Berichtstest prüft nur die Art `PhantomPosition`, die Komponententests nur allgemein die Warntabelle. Es fehlen die Prüfung von Anzahl und Zeitraum im DTO und ein Komponententest für einen Bericht, dessen einziger Befund eine Phantomposition ist, einschließlich des dort gezeigten Textes.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Kauf über die Oberfläche stornieren, Bericht erneut öffnen | `ReversedBuy_ShouldDisappearFromReport_WhenReversedInUi` | Abgedeckt (Seed-Methode mit Bankbuchung und `GroupId`) |
| Fehlkauf, Storno und Neubuchung im Bericht | `Report_ShouldShowOnlyRebookedPosition_WhenCorrectionChainExists` | Abgedeckt |
| Inkonsistentes Paar: keine Position, Warnung, Link, Layoutgrenzen | `Report_ShouldShowWarningWithoutPosition_WhenReversalIsInconsistent` | Abgedeckt (BoundingBox-Prüfung auf Desktop und mobil) |
| Netto-Dividenden-Kachel mit Beschriftung und Hilfetext | `CashflowTile_ShouldShowNetDividends_WhenTaxWasBooked` | Abgedeckt |
| Stornierte Dividende mit Steuer | `CashflowTile_ShouldIgnoreReversedDividend_WhenDividendGroupWasReversed` | Abgedeckt |
| Verkauf nach korrigiertem Kauf, realisierter Gewinn in der Kachel | `CashflowTile_ShouldShowRealizedGainOfActiveLots_WhenSellFollowsReversedBuy` | Abgedeckt |
| Vorläufiger Kauf wird durch einen echten Auszug ersetzt | `Report_ShouldShowBuyOnceWithoutWarning_WhenPreliminaryBuyWasReplaced` | Abgedeckt |
| Einzelwertpapierseite und Bericht zeigen denselben Bestand | `SecurityPerformance_ShouldMatchReportHolding_WhenCorrectionChainExists` | Abgedeckt |
| Erster Aufruf nach dem Update mit altem Cache | `Report_ShouldIgnoreStoredReport_WhenCalculatedByPreviousVersion` | Abgedeckt |
| Einseitig oder nicht verknüpfter Storno | – | Nicht erforderlich: über die Oberfläche nicht erzeugbar, Anzeige wie in E2E 3 (Begründung steht im Plan) |
| Phantomposition ohne Storno (Verkauf vor Kauf) | – | Nicht erforderlich: gleicher Anzeigeweg wie E2E 3. Voraussetzung ist der Komponententest aus T2; die Begründung sollte der Plan ergänzen |
| Bestand ohne Befund zeigt keinen Hinweis | Komponententest, bestehende E2E-Tests | Nicht erforderlich: keine neue Nutzeraktion |
| Benutzertrennung | `LoadAsync_ShouldReturnOnlyOwnSecurities_WhenOtherUserHasPostings` | Nicht erforderlich: keine neue Berechtigungsregel |

## Fehlende oder unvollständige Planbestandteile

- [ ] **P1 – Der Kontrollbestand verhindert Phantombestände nicht zuverlässig** (Z. 101, Rest der früheren Lücke P1).
  - **Falsche Zusicherung:** Laut Z. 71 stellt der Resolver sicher, dass „bei einer Nettomenge ≤ 0 einschließlich aller Stornos keine Käufe aktiv bleiben"; deshalb müsse die Phantomprüfung ausgeschlossene Mengen nicht kennen. Das stimmt nicht: Der Kontrollbestand wird nur am **Datum des Stornos** geprüft, spätere Verkäufe bleiben außer Betracht.
  - **Gegenbeispiel:** +60, −10 unverknüpft, danach Verkauf der verbliebenen 50. Beim Storno beträgt der Kontrollbestand 50, also wird nichts zugeordnet. Aktiv bleiben +60 und −50. Der Bericht zeigt dauerhaft eine Position mit 10 Stück, obwohl real nichts mehr vorhanden ist, und `HasPhantomLots` bleibt `false`. Dasselbe geschieht, wenn der Storno vor den Käufen datiert ist (−60, danach +30 und +30: 60 Stück).
  - **Verschlechterung gegenüber heute:** `SharesHeldOnDate` liefert in diesem Fall bislang korrekt 0, nach dem Plan 10. Eine Korrektur allein in der Phantomprüfung reicht daher nicht, weil die Zeitreihe sie nicht nutzt.
  - **Umgekehrter Fehler bei früheren Verkäufen:** Die Ausnahmeregel schließt ganze Käufe aus, „bis die aktive Menge ≤ 0 ist", auch bereits verkaufte. Bei +60, +10, Verkauf 20, −50 entfallen beide Käufe. Der Verkauf hat dann keine Lots mehr, und sein voller Erlös gilt als realisierter Gewinn. Nach einem späteren Kauf von 30 zeigt die Struktur 30 Stück, die Zeitreihe aber nur 10.
  - **Widerspruch:** `requirement.md` Z. 97 und die bestätigte Regel in Z. 68 („außer der Bestand wäre sonst ein Phantom"). Die bekannte Grenze in Z. 221 nennt nur einen „zu hohen" Bestand, nicht die Position bei realem Bestand 0.
  - **Festzulegen:** Prüfung des Kontrollbestands auch nach dem Storno (an jedem späteren Verkauf oder am Ende) und Umgang mit bereits verkauften Mengen, etwa anteilige Kürzung. Bleibt ein Teil davon ungelöst, gehört er mit seiner Wirkung auf den realisierten Gewinn unter „Bekannte Grenzen". Z. 71 ist zu berichtigen. Die fachliche Absicht ist entschieden, es geht nur um die technische Umsetzung.
- [ ] **P2 – Der Warntext trifft auf Phantompositionen nicht zu, ihre Anzahl ist nicht definiert.**
  - Z. 142 zeigt zu jeder Warnung den Satz, dass die gezählten Buchungen nicht in die Berechnung eingehen. Nach Z. 36 und Z. 119 bleiben die Buchungen einer Phantomposition aber in Performance, Cashflow und Depotentwicklung enthalten; nur die Position entfällt.
  - Offen ist auch, welche Buchungen bei `PhantomPosition` in „Buchungsanzahl" und Zeitraum (Z. 159) zählen: alle aktiven Buchungen, nur die mit offenen Lots oder keine.
  - Festzulegen sind Zählweise und ein eigener Erläuterungstext, außerdem dass eine Phantomposition ohne weitere Reste ebenfalls als Warnung erscheint. Z. 142 spricht nur von „Resten".
- [ ] **P3 – Zwei neue API-Records folgen nicht der Namensregel** (formal). `AGENTS.md`, Zeile „DTOs/Clients", verlangt für neue öffentliche, schichtübergreifende Verträge die Endung `Dto`, `Request` oder `Response`. `PortfolioEliminatedReversalCount` und `PortfolioDataInconsistency` (Z. 158–159) haben keine. Vorhandene Nachbarn wie `PortfolioTopPosition` sind Altbestand und keine dokumentierte Ausnahme. Umbenennen genügt; der erste Durchlauf hatte das übersehen.

## Hinweise

### Lücken aus dem ersten Durchlauf

| Lücke | Stand |
|---|---|
| P1 | Weitgehend umgesetzt: Einseitige Verknüpfungen sind in beiden Richtungen gelöst, unverknüpfte Stornos bei exakt passendem Kauf. Die Gruppenprüfung läuft jetzt zuletzt. Offen ist der Fall ohne passenden Kauf (neues P1). |
| P2 | Umgesetzt; Datenform und Cache-Ausnahme stimmen mit dem Code überein. |
| P3 | Umgesetzt; alle fünf Formulierungen sind berichtigt. |
| T1–T7 | Umgesetzt mit konkreten Testnamen und Erwartungen. T1 deckt den neuen Fall aus P1 nicht ab. |

### Ersetzte vorläufige Buchungen (früherer Punkt 2)

Die Festlegung ist schlüssig und mit „keine Toleranz" vereinbar, denn die Hauptregel bleibt unverändert. `ReversePreliminaryPostingsAsync` erzeugt genau die beschriebene Form: Betrag 0 auf beiden Seiten, Gegenbuchung ohne Menge und nicht vorläufig, gegenseitige Verknüpfung, Menge und Kennzeichen des Originals erhalten. `ZeroAmount()` hat im Produktivcode keinen weiteren Aufrufer, und das Backup enthält `IsPreliminary`. Ein echter Defekt müsste alle Merkmale zugleich erfüllen; die zwei Gegenproben sichern die Grenze ab.

### Original bei einseitigem oder unverknüpftem Storno (früherer Punkt 3)

**Kein Widerspruch, keine weitere Entscheidung nötig.** Alle Stellen beschreiben dieselbe Darstellung:

- Original und Gegenbuchung stehen in **einer** Zeile und zählen als zwei Buchungen (Z. 29, 100, 106–109, 289).
- Gebühren und Steuern ohne eigenen Storno stehen in einer **eigenen** Zeile `GroupPartiallyReversed` (Z. 34, 102, 107, 291).
- Das folgt zwingend aus dem bestätigten Ausschluss 2 („je Wertpapier eine Zeile pro Inkonsistenzart") und passt zu `requirement.md` Z. 37 und 39.

Missverständlich ist nur Z. 67: „Der Rest umfasst beide Seiten: … samt Gebühren und Steuern seiner Gruppe" klingt nach einer gemeinsamen Zeile. Auch bezeichnet „Rest" mal den Vorgang (Z. 29), mal eine einzelne Buchung (Z. 151). Ein klärender Satz genügt, zum Beispiel: „Ausgeschlossen werden alle, gemeldet werden Gebühren und Steuern in einer eigenen Zeile." Auf die Zahlen hat die Darstellung keinen Einfluss. Der ursprüngliche Wortlaut der Anwenderfrage lag nicht vor; geprüft wurde gegen die heutigen Dokumente.

### Weitere Punkte ohne Lückenstatus

- **Reine Gebühren- oder Steuergruppen:** Z. 102 prüft, ob „alle Hauptbuchungen der Gruppe" entfallen sind. Bei einer Gruppe ohne Hauptbuchung ist das formal immer erfüllt; eine einfache Umsetzung würde jede eigenständig gebuchte Gebühr ausschließen. Gemeint ist laut Z. 34 „mindestens eine Hauptbuchung". Das sollte in Z. 102 stehen und einen Resolver-Test erhalten.
- **Neutrale Ressource:** `Pages.resx` enthält dieselben Schlüssel wie die de- und en-Datei und nennt die Dividenden weiter „gross, before taxes". Angezeigt wird sie nur, wenn eine Sprachdatei fehlt. Der Plan sollte sie trotzdem mitführen, damit die drei Dateien gleich bleiben.
- **Seed-Datum:** `SeedSecurityReversalGroupAsync` bucht fest auf den 01.05.2025. Für die Kachelwerte des laufenden Jahres (E2E 4, 7 und 8) braucht der Helper ein wählbares Datum.
- **Aufgabenliste:** `…-tasks.md`, Aufgaben 12–14, verweist noch auf „Offener Punkt 2" und „Offener Punkt 3". Diese Punkte gibt es im Plan nicht mehr.
