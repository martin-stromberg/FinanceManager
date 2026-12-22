# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan lückenhaft

Dritter Durchlauf. Alle fünf Lücken aus `plan-check.2.md` (P1–P3, T1, T2) sind geschlossen, und der neue Bestandsabgleich (Schritt 5) arbeitet korrekt. Es bleiben zwei zusammengehörige Lücken im Zusammenspiel von Schritt 4 und Schritt 5:

- **P1:** Wurde vor einem unverknüpften Storno schon aus dem exakt passenden Kauf verkauft, können Position und realisierter Gewinn falsch sein. Der Plan beschreibt diese Grenze unvollständig und an drei Stellen unzutreffend.
- **T1:** Kein geplanter Test verbindet Schritt 4 mit einem Verkauf oder mit einem zweiten, offenen Storno.

Zum Schließen genügen korrigierte Texte und drei Testfälle. Eine Regeländerung ist nicht nötig, und damit auch keine weitere Anwenderentscheidung. Die zehn bestätigten Scope-Ausschlüsse und die Implementierungssperre sind nicht als Lücke gewertet. Zeilenangaben beziehen sich auf `plan.md` vom 2026-12-22, 12:13 Uhr.

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Stornierter Kauf und seine Storno-Buchung haben keine Wirkung auf Lot, Bestand, Kapital und Cashflow | `SecurityReversalResolver` und gemeinsamer Ladedienst vor jeder Berechnung | Regressionstest, Berichtstests zu defekten Stornos, Resolver-Tests, Integrationstest, E2E 1 | Abgedeckt |
| Neubuchung nach Storno wirkt, als hätte es die ursprüngliche Buchung nie gegeben | wie oben | Regressionstest, `…ShouldKeepOnlyRebookedLot_WhenReversalIsUnlinked`, E2E 2 | Abgedeckt |
| Äquivalenz „fehlerhafte Buchung + Storno + Neubuchung ≡ nur Neubuchung" für Bericht und Einzelanalyse | Beide Pfade nutzen `IEffectiveSecurityTransactionService` | `…ShouldEqualReportWithoutFaultyBuy…`, `ReturnAnalysisServiceTests_Reversals`, E2E 2 | Abgedeckt |
| Verkäufe nach einem Storno verbrauchen nur aktive Lots; realisierte Gewinne stimmen | FIFO auf der bereinigten Basis; Schritt 5 schützt bereits verkaufte Stücke | `…ShouldConsumeOnlyActiveLots…`, `…ShouldKeepHolding_WhenSellWasReversed`, Gegenbeispiele (a) und (b), E2E 8 | Lücke: exakt zugeordneter Kauf mit früherem Verkauf (P1, T1); sonst abgedeckt |
| Gebühren und Steuern stornierter Vorfälle ohne Beitrag | Eigenes Paar je Buchung, Vollständigkeitsprüfung je `GroupId` als letzter Schritt | Regressionstest inkl. Gebühr, `…ShouldIgnoreDividendAndTax…`, `…_GroupCompleteness`, E2E 7 | Abgedeckt |
| Stornierte Dividenden verändern weder Brutto- noch Netto-Dividenden | Elimination vor `NetDividends`, `BuildAnnualDividends` und Detailmetriken | `…ShouldIgnoreDividendAndTax…`, zwei Tests in `ReturnAnalysisServiceTests_Reversals`, E2E 7 | Abgedeckt |
| Kachel zeigt Netto-Dividenden, eindeutig beschriftet | `NetDividendsCurrentYear`, neue Texte in allen drei Ressourcendateien | `…ShouldMatchDepotDevelopmentNetDividends…`, E2E 4 | Abgedeckt |
| Bericht und Einzelanalyse konsistent (ohne Periodenrenditen, Ausschluss 6) | Gemeinsamer Ladedienst, Auswertung je Wertpapier, `SecurityCashflowHelper` | `SecurityAnalysisConsistencyTests` inkl. (a) und (b), `LoadAsync_ShouldReturnSameResult…`, E2E 5 | Abgedeckt |
| Keine Phantomposition; „aktive Menge 0, FIFO-Menge > 0" wird gemeldet statt als Position dargestellt | Bestandsabgleich je Buchungstag, `HasPhantomLots`, `DiscardedLots`, Art `PhantomPosition` | `…_ControlBalance`, `…_PhantomLots`, Berichtstests, Textprüfung in de und en, E2E 3 | Abgedeckt; Entstehung der Phantommeldung in Z. 72 unvollständig beschrieben (P1) |
| Diagnose unterscheidet eliminierte Paare und inkonsistente Reste; keine Warnung bei ersetzten vorläufigen Buchungen | `PortfolioDataQualityDto`, `PortfolioDataQualityNotice`, Zusatzkriterium für ersetzte vorläufige Buchungen | `PortfolioDataQualityNoticeTests`, `…_PreliminaryReplacement`, Integrationstest, E2E 2, 3 und 9 | Abgedeckt |
| Alte Berichtscaches werden ungültig | `CacheSchemaVersion = "8"`, gleicher Commit wie die Berechnung | `…ShouldRecalculate_WhenEntryHasPreviousCalculationVersion`, E2E 6 | Abgedeckt |
| Architekturregeln aus `AGENTS.md` | Ablage, Endung `Dto`, Ressourcen de/en, relativer Link, vorhandener Rendermode; keine Migration und keine Backup-Erweiterung nötig | `EnumCoverageTests`, relativer Link in `PortfolioDataQualityNoticeTests`, Guard `RazorRootAbsolutePathTests` | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

- [ ] **T1 – Exakt zugeordneter Storno-Kauf (Schritt 4) zusammen mit Verkäufen und offenen Stornos** (Kriterium „Verkäufe … realisierte Gewinne stimmen"). Die Tests zu Schritt 4 (Z. 325, 335) enthalten keinen Verkauf, die Folgen in Z. 341 keinen Mix aus exakt passendem und offenem Storno. Nötig sind Resolver-Tests mit echtem `FifoCostBasisCalculator`. Alle Stornos sind unverknüpft, `T` ist der Buchungstag:

  | Fall | Buchungsfolge | Erwartung |
  |---|---|---|
  | Neubuchung mit ursprünglichem Datum | T1: +60/−600 und +58/−580; T2: Verkauf 20/+240; T5: −60/+600 | Bestand 38 in Struktur und Zeitreihe, Gewinn 40 |
  | Neubuchung erst am Korrekturtag | T1: +60/−600; T2: Verkauf 20/+240; T5: −60/+600 und +58/−580 | Das nach P1 festgelegte Verhalten für Struktur, Zeitreihe und Gewinn |
  | Exakter und offener Storno gemischt | T1: +60/−600; T2: +30/−300; T3: −60/+600; T4: −10/+100; T5: Verkauf 20/+260 | Bestand 0, Gewinn 60, `UnlinkedReversal` mit 4 Buchungen |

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
| Einseitig oder nicht verknüpfter Storno, auch mit Verkäufen | – | Nicht erforderlich: über die Oberfläche nicht erzeugbar, Anzeige wie in E2E 3 (Begründung steht im Plan) |
| Reine Phantomposition | – | Nicht erforderlich: gleicher Anzeigeweg wie E2E 3, eigener Text im Komponententest wörtlich geprüft (Begründung steht im Plan) |
| Bestand ohne Befund zeigt keinen Hinweis | Komponententest, bestehende E2E-Tests | Nicht erforderlich: keine neue Nutzeraktion |
| Benutzertrennung | `LoadAsync_ShouldReturnOnlyOwnSecurities_WhenOtherUserHasPostings` | Nicht erforderlich: keine neue Berechtigungsregel |

## Fehlende oder unvollständige Planbestandteile

- [ ] **P1 – Grenze bei exakt zugeordneten Käufen mit früherem Verkauf ist unzutreffend beschrieben** (Z. 68, 72, 254).
  - **Ursache:** Schritt 4 entfernt den passenden Kauf ganz, auch bereits verkaufte Stücke. Schritt 5 schützt verkaufte Stücke dagegen. Deckt kein anderer Kauf den Verkauf, fehlen diesem die Lots.
  - **Gegenbeispiel:** Kauf 60/−600, Verkauf 20/+240, danach am selben Tag unverknüpfter Storno −60/+600 und Neubuchung +58/−580. Der Kontrollbestand über alle Buchungen beträgt 60, 40 und 38, die Daten sind also nicht widersprüchlich.

    | Größe | Wert nach Plan | Tatsächlich |
    |---|---|---|
    | Struktur | 58 Stück | 38 Stück |
    | Zeitreihe | 38 Stück | 38 Stück |
    | Realisierter Gewinn | 240 (heute 40) | ca. 40 |

    Werden danach die 38 Stück verkauft, ist der Bestand korrekt 0. Es erscheint aber zusätzlich eine Zeile `PhantomPosition`, und der Gewinn beträgt 316 statt heute 116.
  - **Unzutreffende Aussagen im Plan:**
    - Z. 254 nennt den Fall unter „Mehr Verkäufe und Stornos als Käufe" und „in sich widersprüchlich". Beides trifft hier nicht zu. Genannt wird nur der Gewinn, nicht die zu hohe Position. Z. 256 beschreibt die Abweichung zwischen Struktur und Zeitreihe nur allgemein.
    - Z. 68: „Bei mehreren gleich großen Käufen stimmt der Bestand in jedem Fall." Gegenbeispiel: Kauf 60/−600, Verkauf 60, dann Käufe 60/−660 und 10/−110, Storno −60/+600. Der Betrag entscheidet für den ersten, schon verkauften Kauf. Die Struktur zeigt 70 statt 10 Stück.
    - Z. 72: Eine Phantomposition an einem Tag mit Kontrollbestand ≤ 0 entstehe nur, „wenn schon in den Ausgangsdaten Verkäufe ohne ausreichende Käufe stehen". Sie kann auch durch den Ausschluss in Schritt 4 entstehen, wie der Restverkauf oben zeigt.
  - **Wirkung für den Anwender:** `Explain_Unmatched` warnt nur bei Stornos **ohne** passenden Kauf vor falschem Bestand. Hier gibt es einen passenden Kauf, die zu hohe Position bleibt also unerklärt.
  - **Kein Verstoß gegen die Regel:** Das Ergebnis entspricht der geforderten Äquivalenz („als hätte die Buchung nie existiert"); eine konsistent verknüpfte Kette mit denselben Daten ergibt dasselbe. Deshalb reicht eine Korrektur der Beschreibung.
  - **Festzulegen:** eine eigene bekannte Grenze mit Voraussetzung (früherer Verkauf, den kein anderer Kauf deckt) und Wirkung auf Position, Gewinn und Phantommeldung. Z. 68 und 72 sind zu berichtigen, der Hinweistext ist zu ergänzen oder das Fehlen zu begründen.
  - **Nicht empfohlen:** die Kürzung aus Schritt 5 einfach in Schritt 4 zu übernehmen. Trägt die Neubuchung das ursprüngliche Kaufdatum, kann der Bestand dann je nach Reihenfolge der `Id` 58 statt richtig 38 betragen. Eine Regeländerung bräuchte außerdem eine neue Bestätigung des Anwenders, weil die Zuordnungsregel bestätigt ist.

## Hinweise

### Lücken aus dem zweiten Durchlauf

| Lücke | Stand |
|---|---|
| P1 | Geschlossen. Beide Gegenbeispiele ergeben die im Plan genannten Werte. |
| P2 | Geschlossen. Zählweise, Zeitraum und drei wörtliche Texte in de und en sind festgelegt; eine alleinige Phantomposition gilt ausdrücklich als Warnung. |
| P3 | Geschlossen. Beide Records tragen die Endung `Dto`, auch in der Aufgabenliste. |
| T1 | Geschlossen mit sieben Resolver-Tests, zwei Berichtstests (Struktur und Zeitreihe) und dem Konsistenztest. |
| T2 | Geschlossen. Anzahl 2 und Zeitraum im DTO, exakter Wortlaut im Komponententest je Sprache. |

### Prüfung von Schritt 5

- **Eigene Simulation:** 200.000 zufällige Buchungsfolgen, anders als beim Planer **einschließlich Schritt 4** und mit Beträgen. Beide Zusicherungen aus Z. 112 waren in keinem Fall verletzt.
- **Umfang der Grenze aus P1:** In 66.125 Folgen war der Kontrollbestand über alle Buchungen nie negativ. In 708 davon (rund 1 %) fehlten einem Verkauf Lots. Der Anteil beschreibt Zufallsdaten, nicht den Produktivbestand. Zu niedrig war der Bestand in keiner dieser Folgen.
- **Mehrere Stornos und Käufe:** Der gemischte Fall aus T1 rechnet richtig. Die Vorgabe „jüngster Kauf zuerst" änderte in 100.000 weiteren Folgen nur dann etwas, wenn ohnehin ein Verkauf ohne Lots vorlag.
- **Kürzung von Menge und Betrag:** Korrekt festgelegt. Menge und Betrag sinken im gleichen Verhältnis, die Kosten je Stück bleiben gleich. Die Gebühr bleibt bewusst in voller Höhe und verteilt sich auf weniger Stücke.

### Bekannte Grenzen

- **Kontrollbestand bleibt positiv (Z. 253):** klar als Grenze dokumentiert, im Beispiel Z. 122 und im Hinweistext sichtbar.
- **Mehr Verkäufe und Stornos als Käufe (Z. 254):** offen dokumentiert, aber mit der Ungenauigkeit aus P1.

### Formulierung in Z. 67

Keine Lücke. „Der Rest umfasst beide Seiten … samt Gebühren und Steuern seiner Gruppe" klingt weiter nach einer gemeinsamen Zeile. Die getrennte Meldung ist aber durch Z. 119, die Zähltabelle ab Z. 160 und den Berichtstest Z. 324 eindeutig festgelegt. Eine Fehlumsetzung würde dort auffallen.

### Weitere Punkte ohne Lückenstatus

- **Neubuchung am selben Tag:** Bei +30, +30, dann −60 und +58 am selben Tag bleibt der Kontrollbestand positiv, und der Bericht zeigt 118 Stück. Liegt die Neubuchung einen Tag später, sind es richtig 58. Das ist durch Z. 253 gedeckt, wäre dort als Beispiel aber hilfreich.
- **Käufe zwischen Storno und Kürzung:** Bei +60/−600, −10/+100, +20/−400 und Verkauf von 70 zu 1.400 wird der spätere Kauf gekürzt. Der Gewinn beträgt 600 statt 500. Diese Verschiebung könnte ebenfalls unter „Bekannte Grenzen" stehen.
- **Schritt 3:** „Storno-Käufe aus Schritt 2 mit fehlendem Original" sollte wie in Z. 30 ausdrücklich „mit negativer Menge" heißen. Sonst ist offen, wie eine Buchung mit falschem Vorzeichen oder ohne Menge in die Stornomenge eingeht.
- **Bestätigte Begründung:** Der unzutreffende Satz in Z. 68 steht in der Begründung einer vom Anwender bestätigten Regel. Bei der ohnehin ausstehenden Implementierungsfreigabe sollte die Berichtigung kurz erwähnt werden.
