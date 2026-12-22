# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan lückenhaft

Sechster Durchlauf. P1 und T1 aus `plan-check.5.md` sind an allen genannten Stellen behoben, die Zahlen dort stimmen. Der Verdacht zum Testfall mit mehreren offenen Stornos (Z. 395) hat sich bestätigt. Es bleiben drei Lücken, alle nur in Text und Testbeschreibung:

- **T1:** `Resolve_ShouldMatchEachReversalOnce_WhenSeveralReversalsStayOpen` hält Kapital 500 fest, richtig wären 580. Der Fall gehört zur bekannten Grenze „Späterer Kauf bei weiter offener Stornomenge" und ist nicht so gekennzeichnet.
- **T2:** Zwei weitere Tests haben dasselbe Problem: Z. 405 ganz, Z. 396 teilweise.
- **P1:** Die Folgen dieser Grenze sind noch nicht vollständig beschrieben. Es fehlen die Netto-Einzahlungen und die Zeit vor dem Storno.

**Eine neue Anwenderentscheidung ist nicht nötig.** Regel, Ablauf und erwartete Testwerte bleiben, wie sie sind. Zeilenangaben beziehen sich auf `plan.md` vom 2026-12-22, 14:36 Uhr.

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Stornierter Kauf und seine Storno-Buchung haben keine Wirkung auf Lot, Bestand, Kapital und Cashflow | `SecurityReversalResolver` und gemeinsamer Ladedienst vor jeder Berechnung | Regressionstest, Berichtstests zu defekten Stornos, Resolver-Tests, Integrationstest, E2E 1 | Lücke: Ausnahmen bei unverknüpften Stornos in zwei Tests nicht gekennzeichnet (T1, T2), Wirkung auf Einzahlungen nicht genannt (P1); sonst abgedeckt |
| Neubuchung nach Storno wirkt, als hätte es die ursprüngliche Buchung nie gegeben | wie oben; bei unverknüpften Stornos zeitlich geordnete Zuordnung | Regressionstest, `…ShouldKeepOnlyRebookedLot_WhenReversalIsUnlinked`, `Resolve_ShouldKeepLaterExactBuy_…`, E2E 2 | Lücke: Folgen der dokumentierten Ausnahme unvollständig (P1); sonst abgedeckt |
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

- [ ] **T1 – Testfall mit mehreren offenen Stornos als bekannte Grenze kennzeichnen** (Z. 395, Aufgabe 63).
  - **Buchungen:** T1: +50/−500; T2: −10/+100; T3: −20/+200; T4: +10/−120; T5: +20/−260.
  - **Ablauf nach Plan:** Schritt 4 findet keinen passenden früheren Kauf. Der Kontrollbestand bleibt mit 50, 40, 20, 30 und 50 durchgehend positiv, Schritt 5 kürzt also nichts. Schritt 6 ordnet den Storno von T2 dem Kauf von T4 zu und den von T3 dem Kauf von T5. Aktiv bleibt nur +50/−500.
  - **Tatsächlich:** Vor den Stornos gibt es nur den ersten Kauf, und beide Stornobeträge passen zu dessen Stückpreis von 10. Von ihm bleiben 20 Stück für 200; dazu kommen die Käufe für 120 und 260.

    | Größe | Bericht | Tatsächlich |
    |---|---|---|
    | Bestand heute | 50 | 50 |
    | Investiertes Kapital | 500 | **580** |
    | Bestand ab T2 | 50 | 40 |
    | Bestand ab T3 | 50 | 20 |
    | Bestand ab T4 | 50 | 30 |

  - **Zur Rechnung des Subagenten:** 580 stimmt. Der tatsächliche Bestand beträgt aber nur von T3 bis vor T4 20 Stück; ab T4 sind es 30.
  - **Zu ergänzen:** Verweis auf die Grenze „Späterer Kauf bei weiter offener Stornomenge", Prüfung von `SharesHeldOnDate` an T2, T3 und T4 (je **50**) und ein XML-Kommentar mit den tatsächlichen Werten 580 sowie 40, 20 und 30. Die erwarteten Werte (50 Stück, Kapital 500, 4 Buchungen im Rest) bleiben. Aufgabe 63 entsprechend ergänzen.
- [ ] **T2 – Zwei weitere Tests mit abweichenden Werten kennzeichnen.** Dafür wurden alle Resolver-Tests mit festen Werten (Z. 393–405) gegen das tatsächliche Ergebnis gerechnet.
  - `Resolve_ShouldKeepBuyUntrimmed_WhenControlBalanceStaysPositive` (Z. 405): Der Test erwartet den ungekürzten Kauf. Der Bestand ist damit 60 statt 50, im zweiten Fall nach dem Verkauf 30 statt 20. Das ist die bekannte Grenze „Storno-Kauf ohne passenden Kauf, solange der Kontrollbestand positiv bleibt" (Z. 272). Verweis und tatsächliche Werte fehlen.
  - `Resolve_ShouldKeepCurrentHolding_WhenPartlyOffsetReversalMatchesLaterBuy` (Z. 396): Der XML-Kommentar nennt nur den Bestand an T3 (tatsächlich 0). Auch das Kapital weicht ab, 200 statt 240, wie Z. 308 richtig angibt.

Die übrigen Tests in diesem Bereich sind richtig: Sie erwarten entweder den tatsächlichen Wert oder kennzeichnen die Abweichung bereits (Z. 394, 397 und 399).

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

- [ ] **P1 – Folgen der Grenze „Späterer Kauf bei weiter offener Stornomenge" vervollständigen** (Z. 294). Bestand, Kapital und Gewinn sind genannt. Es fehlen zwei Folgen, die `requirement.md` ausdrücklich zur Äquivalenz zählt (externer Cashflow, Jahresrenditen).
  - **Beispiel:** die Neubuchungskette aus Z. 296, verteilt auf drei Jahre. „Richtig" bedeutet: als hätte es die Fehlkäufe nie gegeben.

    | Jahr | Netto-Einzahlungen: Bericht | Netto-Einzahlungen: richtig | Bestand am Jahresende: Bericht | Bestand am Jahresende: richtig |
    |---|---|---|---|---|
    | Fehlkäufe | 800 | 200 | 80 | 20 |
    | Storno | 0 | 0 | 80 | 20 |
    | Neubuchung | 0 | 900 | 80 | 80 |

  - **Was fehlt:**
    1. **Netto-Einzahlungen und externer Cashflow** weichen ab, weil statt der Fehlkäufe die Neubuchung entfällt. Die Kachel „Netto-Einzahlungen (dieses Jahr)" zeigt im Jahr der Neubuchung 0 statt 900.
    2. **Die Abweichung beginnt schon mit dem Fehlkauf**, nicht erst mit dem Storno. Laut Z. 294 sind Jahresendwert und Renditen nur bei einem Jahreswechsel zwischen Storno und späterem Kauf betroffen; das ist zu eng.
  - **Textvorschlag für Z. 294:** „**Folge:** Der heutige Bestand stimmt. Zwischen Storno und späterem Kauf ist der Bestand um die Stornomenge zu hoch. Investiertes Kapital, Netto-Einzahlungen, externer Cashflow und realisierter Gewinn können abweichen. Gemessen an der Äquivalenz ‚als hätte es den Fehlkauf nie gegeben' beginnt die Abweichung schon mit dem Fehlkauf: Jahresendwerte, Einzahlungen und Renditen können von diesem Jahr bis zum Jahr des späteren Kaufs falsch sein."
  - **Andere Grenzen:** Die Einzahlungen fehlen auch dort. Ein Satz am Anfang von „Bekannte Grenzen" genügt: „Bleibt ein stornierter Kauf ganz oder teilweise wirksam oder entfällt statt seiner ein anderer, weichen auch Netto-Einzahlungen und externer Cashflow ab." Für „Früherer Verkauf aus einem ausgeschlossenen Kauf" gilt er nicht; dort stimmen die Einzahlungen (Beispiel Z. 276: 340).
  - **Zugehörige Stellen:**
    - **Z. 139 und 394:** „falls der spätere Kauf die Neubuchung ist" streichen. Das Kapital beträgt auch bei einem unbeteiligten Kauf 1.100; so sieht es auch die Tabelle in Z. 299–303 beim unbeteiligten Kauf.
    - **Z. 189 (`Explain_Unmatched`):** „Netto-Einzahlungen" bzw. "net deposits" in die Aufzählung aufnehmen, weil die Kachel im selben Bericht steht. `plan-check.5.md` hielt den Text für ausreichend; die Einzahlungen waren dort nicht betrachtet.
    - **Z. 482 (Freigabefrage):** Die Grenze mit einem Satz nennen, siehe „Hinweise".

## Hinweise

### Information an den Anwender bei der Freigabe

`plan-check.5.md` empfahl, die Folge der Grenze spätestens bei der Implementierungsfreigabe zu nennen. In Z. 482 steht bisher nur die Berichtigung zu früheren Verkäufen. Vorschlag: „Storniert eine unverknüpfte Buchung mehrere Käufe oder nur einen Teil und liegt weiterer Bestand im Depot, kann statt der Fehlkäufe die Neubuchung entfallen. Der heutige Bestand stimmt dann, Kapital, Einzahlungen und frühere Jahre aber nicht." Ob es solche Buchungen im Produktivbestand gibt, ist nicht geprüft.

Die in `plan-check.5.md` genannte Alternative (jüngste offene Stücke am Stornotag kürzen) bleibt freiwillig. Sie wäre eine Regeländerung und bräuchte eine Anwenderentscheidung.

### Lücken aus dem fünften Durchlauf

| Lücke | Stand |
|---|---|
| P1 | Umgesetzt in Z. 68, 139, 293–305 und 474. Alle Zahlen der Tabelle stimmen, ebenso 140 und 70 Stück ohne Schritt 6. Die beiden weiteren Folgen im neuen P1 waren damals nicht gefordert. |
| T1 | Geschlossen. Z. 394 prüft den Zwischenbestand (80 und 60) und kennzeichnet die Fälle (1) und (3) mit den tatsächlichen Werten. Aufgabe 62 ist ergänzt. |

### Umfang der Nachrechnung

- **Neu gerechnet:** Die Schritte 3 bis 6 wurden für diesen Durchlauf neu nach dem Plantext programmiert. Alle festen Werte in Z. 393–405 stimmen mit dem Plan überein. Den Fall aus Z. 395 bestätigt auch das Skript aus dem fünften Durchlauf.
- **Nur gelesen:** Schritte 1, 2 und 7 (verknüpfte Stornos, Gruppenregel). Die Zufallssimulationen wurden nicht wiederholt, weil sich die Regel nicht geändert hat.
- **Am Code geprüft:** Ladewege, Cashflow, Depotentwicklung, Cache-Invalidierung, Ersetzen vorläufiger Buchungen, Backup-Import und Ressourcendateien. Die Angaben im Plan treffen zu.

### Kleiner Punkt ohne Lückenstatus

„Kein Eintrag in Struktur" (Z. 36) gilt für Positionsliste, Top-10 und Kapital. Die Legende der Kategorien zeigt bei einer Phantomposition ohne andere Wertpapiere derselben Kategorie weiterhin eine Zeile mit 0 %, wie heute bei vollständig verkauften Wertpapieren. Der Test in Z. 387 sollte deshalb keine leere `AssetAllocation` erwarten.

### Scope-Ausschlüsse und offene Punkte

Alle zehn Ausschlüsse sind bestätigt und stimmen mit der geplanten Umsetzung überein. Offener Punkt 1 ist die Implementierungssperre und keine Lücke.
