# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan lückenhaft

Der Plan ist in Aufbau, Scope-Klärung und Reihenfolge tragfähig. Es fehlen drei Planbestandteile und sieben Testanforderungen (zusammen 10 Lücken). Zwei davon betreffen die Kernlogik: Einseitig oder gar nicht verknüpfte Stornos hinterlassen weiterhin eine Phantomposition (P1), und ein zweiter Storno-Erzeuger im Code ist weder in der Bestandsaufnahme noch im Plan berücksichtigt (P2).

Nicht als Lücke gewertet: die zehn bestätigten Scope-Ausschlüsse und die Implementierungssperre. Zeilenangaben zu `plan.md` und `requirement.md` beziehen sich auf den geprüften Stand vom 2026-12-22.

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Stornierter Kauf und seine Storno-Buchung haben keine Wirkung auf Lot, Bestand, Kapital und Cashflow | `SecurityReversalResolver` und gemeinsamer Ladedienst vor jeder Berechnung | Regressionstest, `SecurityReversalResolverTests`, Integrationstest, E2E 1 | Lücke: gilt nicht für einseitig oder nicht verknüpfte Stornos (P1, T1); Testdaten für E2E 1 unzureichend (T7) |
| Neubuchung nach Storno wirkt, als hätte es die ursprüngliche Buchung nie gegeben | wie oben | Regressionstest, E2E 2 | Abgedeckt |
| Äquivalenz „fehlerhafte Buchung + Storno + Neubuchung ≡ nur Neubuchung" für Bericht und Einzelanalyse | Beide Pfade nutzen `IEffectiveSecurityTransactionService` | `…ShouldEqualReportWithoutFaultyBuy…`, `ReturnAnalysisServiceTests_Reversals`, E2E 2 | Abgedeckt |
| Verkäufe nach einem Storno verbrauchen nur aktive Lots; realisierte Gewinne stimmen | FIFO läuft auf der bereinigten Basis | `…ShouldConsumeOnlyActiveLots…`, `…ShouldKeepHolding_WhenSellWasReversed` | Lücke: kein E2E-Test, obwohl die Kachel den Wert zeigt (T5) |
| Gebühren und Steuern stornierter Vorfälle ohne Beitrag | Eigenes Paar je Buchung, Vollständigkeitsprüfung je `GroupId` | Regressionstest inkl. Gebühr, `…ShouldIgnoreDividendAndTax…`, Resolver-Tests | Lücke: Steuer im Dividenden-Storno ohne E2E-Test (T4) |
| Stornierte Dividenden verändern weder Brutto- noch Netto-Dividenden | Elimination vor `NetDividends`, `BuildAnnualDividends` und Detailmetriken | `…ShouldIgnoreDividendAndTax…` (nur netto, nur Portfoliobericht) | Lücke: Brutto ungeprüft (T6), kein E2E-Test (T4) |
| Kachel zeigt Netto-Dividenden, eindeutig beschriftet | `NetDividendsCurrentYear`, neue Texte in de und en | `…ShouldMatchDepotDevelopmentNetDividends…`, E2E 4 | Abgedeckt |
| Bericht und Einzelanalyse konsistent (ohne Periodenrenditen, Ausschluss 6) | Gemeinsamer Ladedienst, `SecurityCashflowHelper` | `SecurityAnalysisConsistencyTests`, `LoadAsync_ShouldReturnSameResult…`, E2E 5 | Abgedeckt |
| Keine Phantomposition; „aktive Menge 0, FIFO-Menge > 0" wird gemeldet | `HasPhantomLots`, Art `PhantomPosition` | `FifoCostBasisCalculatorTests_PhantomLots`, `…ShouldReportPhantomPosition…`, E2E 3 | Lücke: Prüfung greift bei ausgeschlossenen Gegenbuchungen nicht (P1, T1); konsistente Xtrackers-Kette ungeprüft (T3) |
| Diagnose unterscheidet eliminierte Paare und inkonsistente Reste | `PortfolioDataQualityDto`, `PortfolioDataQualityNotice` | `PortfolioDataQualityNoticeTests`, E2E 2 und 3 | Lücke: Fehlalarm bei regulär ersetzten vorläufigen Buchungen (P2, T2) |
| Alte Berichtscaches werden ungültig | `CacheSchemaVersion = "8"`, gleicher Commit wie die Berechnung | `…ShouldRecalculate_WhenEntryHasPreviousCalculationVersion`, E2E 6 | Abgedeckt |
| Architekturregeln aus `AGENTS.md` | Ablage, Ressourcen de/en, relativer Link, vorhandener Rendermode; keine persistierten Felder, daher weder Migration noch Backup-Erweiterung | `EnumCoverageTests`, relativer Link in `PortfolioDataQualityNoticeTests`, bestehender Guard `RazorRootAbsolutePathTests` | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

- [ ] **T1 – Einseitig oder nicht verknüpfte Stornos auf Berichtsebene** (Kriterium „keine Phantomposition"). Der Plan nennt dafür nur Resolver-Fälle ohne erwartetes Ergebnis für das *Original*. Nötig sind Berichtstests für (a) Storno mit `ReversalForPostingId`, Original ohne Markierung, und (b) unverknüpfter Kauf mit negativer Menge samt Ursprungskauf und Gebühr. Erwartung: keine Position, Diagnosezeile vorhanden.
- [ ] **T2 – Ersetzte vorläufige Wertpapierbuchung** (Kriterium „Diagnose unterscheidet"). Nötig ist mindestens ein Resolver-Test mit der tatsächlichen Datenform und ein Test über den echten Buchungsweg: vorläufigen Kauf buchen, echten Auszug buchen, Bericht prüfen. Bestand, Lots und Hinweisbereich müssen der Festlegung aus P2 entsprechen.
- [ ] **T3 – Vollständig konsistente Xtrackers-Kette 2021–2025** (`requirement.md` Z. 107). Geplant ist nur die Variante mit abweichenden Vorzeichen. Es fehlt der Fall „Käufe ab 2021, vollständiger Verkauf, zwei konsistent stornierte Käufe vom Januar 2025". Erwartung: Bestand exakt 0, keine Position, keine Warnung, zwei eliminierte Paare; realisierte Gewinne nur aus den aktiven Lots.
- [ ] **T4 – E2E-Test für die stornierte Dividende mit Steuer.** Akzeptanzszenario 4 nennt „E2E 4" als Nachweis. E2E 4 (`CashflowTile_ShouldShowNetDividends_WhenTaxWasBooked`) enthält laut Beschreibung aber keine stornierte Dividende.
- [ ] **T5 – E2E-Test für den Verkauf nach storniertem Kauf.** Die realisierten Gewinne stehen sichtbar in der Cashflow-Kachel, sind aber nur durch Unit-Tests belegt. Eine Erweiterung von E2E 2 um einen Verkauf genügt.
- [ ] **T6 – Brutto-Dividenden bei stornierter Dividende.** Nach der Umstellung gibt es Bruttowerte nur noch in der Einzelanalyse (`BuildAnnualDividends`, `DividendYieldCurrentYear`). Alle geplanten Einzelanalyse-Tests stornieren einen Kauf, und der Konsistenztest vergleicht nur Netto-Dividenden.
- [ ] **T7 – Testdaten für E2E 1.** Der Plan sieht den Datenaufbau „nach dem Muster `SeedDepotHistoryAsync`" vor. Diese Methode legt weder Bankbuchung noch `GroupId` an; der Storno über die Oberfläche würde mit `NoBankDraftSource` abgelehnt. Passend ist das Muster `SeedSecurityReversalGroupAsync` aus `PostingReversalPlaywrightTests` (Bank, Kauf, Gebühr und Steuer in einer Gruppe), ergänzt um einen Kurs.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Kauf über die Oberfläche stornieren, Bericht erneut öffnen | `ReversedBuy_ShouldDisappearFromReport_WhenReversedInUi` | Lücke: Testdaten ungeeignet (T7) |
| Fehlkauf, Storno und Neubuchung im Bericht | `Report_ShouldShowOnlyRebookedPosition_WhenCorrectionChainExists` | Abgedeckt |
| Inkonsistentes Paar: keine Position, Warnung, Link, Layoutgrenzen | `Report_ShouldShowWarningWithoutPosition_WhenReversalIsInconsistent` | Abgedeckt (BoundingBox-Prüfung auf Desktop und mobil geplant) |
| Netto-Dividenden-Kachel mit Beschriftung und Hilfetext | `CashflowTile_ShouldShowNetDividends_WhenTaxWasBooked` | Abgedeckt |
| Stornierte Dividende mit Steuer (Akzeptanzszenario 4) | Verweis auf E2E 4, dort nicht enthalten | Lücke (T4) |
| Verkauf nach storniertem Kauf, realisierter Gewinn in der Kachel | – | Lücke (T5) |
| Einzelwertpapierseite und Bericht zeigen denselben Bestand | `SecurityPerformance_ShouldMatchReportHolding_WhenCorrectionChainExists` | Abgedeckt |
| Erster Aufruf nach dem Update mit altem Cache | `Report_ShouldIgnoreStoredReport_WhenCalculatedByPreviousVersion` | Abgedeckt |
| Bestand ohne Befund zeigt keinen Hinweis | Komponententest, bestehende E2E-Tests | Nicht erforderlich: keine neue Nutzeraktion, Seite ist durch `PortfolioAnalysisReportE2ETests` abgedeckt |
| Benutzertrennung | `LoadAsync_ShouldReturnOnlyOwnSecurities_WhenOtherUserHasPostings` | Nicht erforderlich: keine neue Berechtigungsregel; Isolation ist im Bestand getestet |

## Fehlende oder unvollständige Planbestandteile

- [ ] **P1 – Einseitig oder nicht verknüpfte Stornos hinterlassen eine Phantomposition.**
  - **Einseitige Verknüpfung:** Laut Programmablauf werden nur *markierte* Buchungen zu Resten (Z. 71–73). Verweist ein Storno auf ein Original ohne Markierung, wird nur der Storno ausgeschlossen. Das Original bleibt aktiv.
  - **Unverknüpfter negativer Kauf:** Er wird als `UnlinkedReversal` ausgeschlossen (Z. 75–76), der zugehörige Ursprungskauf bleibt aktiv. Gebühren seiner Gruppe bleiben ebenfalls wirksam, weil die Gruppenprüfung (Schritt 6) vor dieser Erkennung (Schritt 7) läuft.
  - **Warum die Phantomprüfung nicht hilft:** Sie rechnet auf der bereinigten Basis. Bei +60 und ausgeschlossenen −60 sieht sie +60 und meldet nichts. Heute liefert `SharesHeldOnDate` hier immerhin 0; nach dem Plan zeigte auch die Zeitreihe 60 Stück.
  - **Widerspruch zur Anforderung:** `requirement.md` Z. 14, 43 und 96 schließen Phantompositionen aus. Einseitige Verknüpfungen sind möglich, denn der Backup-Import setzt nicht auflösbare Verweise einzeln auf `null` (`SetupImportService.cs`, Zuordnung der Buchungsverweise).
  - **Festzulegen:** Behandlung des referenzierten Originals, des Ursprungskaufs bei `UnlinkedReversal` und der zugehörigen Gebühren/Steuern; außerdem, ob die Phantomprüfung die ausgeschlossenen Mengen einbezieht.
- [ ] **P2 – Zweiter Storno-Erzeuger fehlt in Bestandsaufnahme und Plan.**
  - **Befund:** `StatementDraftService.Preliminary.cs` (`ReversePreliminaryPostingsAsync`) storniert vorläufige Buchungen automatisch, sobald ein echter Auszug gebucht wird, auch Wertpapierbuchungen. Dabei wird der Originalbetrag auf 0 gesetzt, die Originalmenge **bleibt erhalten**, und die Storno-Buchung erhält Betrag 0 und Menge `null`.
  - **Folge:** Nach den Paarkriterien (Z. 55, „exakt negierte Menge") ist jeder so ersetzte Kauf oder Verkauf ein `CounterpartMismatch`. Die Zahlen wären richtig, der Bericht zeigte aber dauerhaft eine Warnung für einen regulären Vorgang, die der Anwender nicht beheben kann.
  - **Festzulegen:** ob diese Form als konsistentes Paar gilt. Die Festlegung „keine Toleranz" beruht auf der Annahme, dass Stornos immer exakt negieren; der Anwender sollte die Ausnahme daher bestätigen.
  - **Mitzuprüfen:** Die Aussage „Ein Storno invalidiert beide Caches bereits heute" (Z. 17) gilt hier nicht uneingeschränkt. Der Portfolio-Cache wird nur gelöscht, wenn die neue Buchung Wertpapierposten erzeugt oder das Konto `SecurityProcessingEnabled` gesetzt hat.
- [ ] **P3 – Widersprüchliche oder veraltete Formulierungen zwischen `plan.md` und `requirement.md`.**
  - `plan.md` Z. 41 (Ausschluss 6) sagt, der Plan weiche vom Wortlaut „identische Renditen" ab. Diesen Wortlaut gibt es nicht mehr; `requirement.md` Z. 35 und 95 nehmen Periodenrenditen inzwischen ausdrücklich aus.
  - `requirement.md` Z. 76 verlangt, Gebühren/Steuern „über dieselbe Gruppenreferenz" mit zu eliminieren. Der Plan (Z. 16) bildet je Buchung ein eigenes Paar und meldet Gruppenposten ohne Gegenstück, passend zu `requirement.md` Z. 38. Z. 76 widerspricht beidem.
  - `requirement.md` Z. 37 verweist für die Behandlung inkonsistenter Reste auf „offene Fragen"; die Frage ist entschieden.
  - `requirement.md` Z. 78 und 121 nennen #736. Das Issue ist als Duplikat von #734 geschlossen. Z. 78 fordert zudem ein gemeinsames Review, während der Plan (Z. 180) die unabhängige Umsetzung als bestätigt führt.
  - `requirement.md` Z. 123 führt die Zuständigkeit für die Xtrackers-Datenkorrektur weiter als offene Frage, `plan.md` erwähnt sie nicht. Da die geplanten Tests eigene Daten verwenden, kann sie vermutlich als nicht blockierend geschlossen werden.

## Hinweise

Die folgenden Punkte sind keine Lücken, sollten bei der Nachplanung aber mit geklärt werden:

- **Umfang von „keine Position":** Z. 85 („entsteht keine Position") lässt offen, ob das Wertpapier ganz entfällt oder nur aus der Struktur. Entfiele es ganz, gingen historische Dividenden und realisierte Gewinne verloren. Z. 133 und 178 sprechen für „nur Struktur"; das sollte ausdrücklich so dastehen.
- **Anzeigebedingung des Hinweises:** Z. 30 knüpft sie an „keine Storno-Buchungen". `PhantomPosition` kann auch ohne Storno auftreten; gemeint ist wohl „kein Befund".
- **Restabweichung Struktur/Zeitreihe:** Bei einem Verkauf ohne ausreichende Lots und späterem Kauf kann die Nettomenge positiv, aber kleiner als die FIFO-Menge sein. Die Phantomprüfung greift dann nicht. Die Anforderung verlangt das nicht; als bekannte Grenze erwähnen.
- **Schrittnummern:** „Vor Schritt 6 (Implementierung)" und „Dokumentation (Schritt 12)" meinen Lifecycle-Schritte. Im Plan selbst sind 6 und 12 „Ladedienst" und „Gesamtlauf". Gerade bei der Sperre sollte „Lifecycle-Schritt 6" stehen.
- **Warnfarbe:** `--warning` ist unter `wwwroot/css` nur in `theme.Dark.css` definiert. Bestehende Styles nutzen deshalb einen Ersatzwert, z. B. `var(--warning, #b58900)`.
- **Dokumentation:** Auch `beschreibung.md` und `ablauf-anwender.md` unter `Docs/help/wertpapiermanagement/` beschreiben die Cashflow-Kachel und sollten den neuen Hinweisbereich erklären.
- **Testdetails:** `SecurityReversalTestData` wird schon für Schritt 1 gebraucht, fehlt aber in der Umsetzungsreihenfolge. Für `SecurityCashflowHelperTests` und `PortfolioDataQualityNoticeTests` fehlen vollständige Testnamen nach `AGENTS.md`. Die Äquivalenztests der Einzelanalyse sollten die KPI-Aufschlüsselung einschließen, weil `ComputeKpiBreakdownsAsync` geändert wird.
- **Folgeartefakte:** Nach der Nachplanung sind `inventory.md` und `inventory/logic.md` (zweiter Storno-Erzeuger) sowie die Aufgabenliste `…-tasks.md` nachzuziehen.
