← [Zurück zur Übersicht](index.md)

# Wertpapiermanagement — Business Rules

## Pflichtfelder beim Wertpapier

**Beschreibung:** Für ein Wertpapier sind Name, Kennung und Währung zwingend.

**Bedingungen:**
- Eingaben dürfen nicht leer sein.

**Verhalten:**
- Gültige Eingaben: Wertpapier wird erstellt/aktualisiert.
- Ungültige Eingaben: Vorgang wird abgebrochen.

**Umsetzung:** `Security.Update`.

## Preisfehler wird explizit markiert

**Beschreibung:** Fehler bei Kursabrufen werden am Wertpapierzustand gespeichert.

**Bedingungen:**
- Externer Abruf/Import meldet Fehler.

**Verhalten:**
- Wertpapier setzt `HasPriceError`, `PriceErrorMessage`, `PriceErrorSinceUtc`.
- Nach erfolgreicher Aktualisierung kann der Fehlerzustand entfernt werden.

**Umsetzung:** `Security.SetPriceError` und `Security.ClearPriceError`.

## AlphaVantage-Key-Aufloesung

**Beschreibung:** Kursabrufe verwenden bevorzugt den persoenlichen
AlphaVantage API Key des anfragenden Benutzers und fallen nur bei fehlendem
persoenlichem Key auf einen freigegebenen Admin-Key zurueck.

**Bedingungen:**
- Der anfragende Benutzer hat einen gespeicherten AlphaVantage API Key.
- Oder ein Administrator hat einen Key gespeichert und
  `ShareAlphaVantageApiKey` aktiviert.

**Verhalten:**
- Persoenlicher Key vorhanden: Der persoenliche Key wird fuer den Abruf
  verwendet.
- Kein persoenlicher Key, aber freigegebener Admin-Key vorhanden: Der
  Admin-Key wird als Shared-Fallback verwendet.
- Kein Key verfuegbar: Der AlphaVantage-Abruf kann nicht ausgefuehrt werden.
- Gespeicherte Keys werden vor der Nutzung entschluesselt; der Klartext wird
  nicht in Logs, Profilantworten oder UI-Ausgaben offengelegt.

**Umsetzung:** `AlphaVantagePriceProvider`, `AlphaVantageKeyResolver`,
`DataProtectionAlphaVantageSecretProtector`.

## Goldenes Kreuz: Anzeige nur bei erreichter oder naher Schwelle

**Beschreibung:** Das Statistikfeld „Goldenes Kreuz" auf der Wertpapierkarte
wird nur angezeigt, wenn eine Goldenes-Kreuz-Situation vorliegt.

**Bedingungen:**
- `Crossed`: Kurzfristiger Durchschnitt (SMA50) ≥ langfristiger Durchschnitt
  (SMA200).
- `Approaching`: SMA50 liegt unter SMA200, aber um höchstens
  `ApproachThresholdPercent` (Standard 3 %).

**Verhalten:**
- `Crossed`/`Approaching`: Box mit Kennzahlen und Info-Panel wird angezeigt.
- `Far` oder `InsufficientData` (weniger als `LongWindow` Kurse): Box wird
  vollständig ausgeblendet – auch bei ausreichenden Kursdaten.

**Umsetzung:** `GoldenCrossAnalyzer.Analyze`, `GoldenCrossWidget.razor`.

## Goldenes Kreuz: Startseiten-Hinweis einmal pro Zyklus

**Beschreibung:** Nach jedem Kursabruf wird die Phase neu bewertet und bei
Bedarf ein ereignisgesteuerter Hinweis auf der Startseite erzeugt.

**Bedingungen:**
- Die neue Phase ist höher als `Security.GoldenCrossNotifiedPhase`
  (`Far` → `Approaching` → `Crossed`).
- `User.GoldenCrossNotificationsEnabled` ist gesetzt (Standard `true`).

**Verhalten:**
- Hinweis wird erzeugt und die gemeldete Phase am Wertpapier gespeichert;
  dieselbe Phase wird nicht erneut gemeldet.
- Fällt die Phase auf `Far` zurück, wird die gespeicherte Phase zurückgesetzt,
  so dass ein neuer Zyklus wieder Hinweise auslöst.
- Ist die Benutzereinstellung deaktiviert, wird die Phase gespeichert, aber
  kein Hinweis erzeugt.

**Umsetzung:** `GoldenCrossService.EvaluateAndNotifyAsync`, aufgerufen im
Kurs-Pflegepass `ISecurityPriceUpdateService` (ausgelöst u. a. durch
`SecurityPriceWorker`, Kurs-Backfill und Kursimport).

## Depot-Analysebericht: Kachel-Konfiguration muss konsistent sein

**Beschreibung:** Beim Speichern der Kachel-Sichtbarkeit/-Reihenfolge für den
Depot-Analysebericht muss mindestens eine Kachel aktiv sein, und die
Reihenfolge muss exakt die aktiven Kachel-IDs ohne Duplikate enthalten.

**Bedingungen:**
- `PortfolioKpiConfigurationRequest.ActiveTileIds` ist leer.
- Oder `TileOrder` enthält Duplikate oder deckt `ActiveTileIds` nicht
  vollständig ab.

**Verhalten:**
- Gültige Eingabe: Konfiguration wird gespeichert, Berichts-Cache wird
  invalidiert.
- Ungültige Eingabe: `400 Bad Request` mit Validierungsfehler, nichts wird
  gespeichert.

**Umsetzung:** `PortfolioAnalysisReportController.SaveKpiConfigurationAsync`.

## Depot-Analysebericht: Monatliche Cache-Gültigkeit

**Beschreibung:** Der berechnete Depot-Analysebericht wird pro Benutzer
zwischengespeichert und gilt bis zum Ende des Kalendermonats, in dem er
berechnet wurde.

**Bedingungen:**
- Es existiert ein `ReportCacheEntry` mit Schlüssel
  `portfolio-analysis-report-{OwnerUserId:N}`.

**Verhalten:**
- `CacheValidUntilUtc` des Eintrags liegt in der Zukunft,
  `NeedsRefresh == false` und `Parameter` entspricht der aktuellen
  `CacheSchemaVersion` (aktuell `"10"`): der gecachte Bericht wird
  unverändert zurückgegeben.
- `CacheValidUntilUtc` ist überschritten (Monatswechsel), der Eintrag fehlt,
  `NeedsRefresh == true` oder `Parameter` stammt aus einer älteren
  Schema-Version (z. B. nach einer DTO-Erweiterung): der Bericht wird neu
  berechnet und mit neuem `CacheValidUntilUtc` (Ende des aktuellen
  Monats) gespeichert.

**Umsetzung:** `PortfolioAnalysisReportCacheService.GetPortfolioReportAsync`,
`PortfolioAnalysisReportService.EndOfMonthUtc`.

## Depot-Analysebericht: Automatische Cache-Invalidierung

**Beschreibung:** Bestimmte Datenänderungen verwerfen den Berichts-Cache
sofort, damit der nächste Aufruf frische Werte liefert, statt bis zum
regulären Monatswechsel zu warten.

**Bedingungen:**
- Eine neue Kursnotierung wird angelegt oder ein Kurs-Batch-Import fügt
  neue/geänderte Kurse ein (`SecurityPriceService`).
- Eine Buchung mit `Kind == PostingKind.Security` wird über
  `PostingReversalService.ReversePostingAsync` storniert.
- Ein Kontoauszugsentwurf wird gebucht und das betroffene Konto hat
  `SecurityProcessingEnabled == true` oder beim Buchen werden
  Wertpapier-Postings erzeugt.
- Die Kachel-Konfiguration wird gespeichert
  (`PortfolioAnalysisReportController.SaveKpiConfigurationAsync`).
- Ein manueller FX-Kurs wird gespeichert oder korrigiert
  (`ManualCurrencyExchangeRatesController.UpsertAsync`).
- Der Benutzer löst manuell "Aktualisieren" aus
  (`POST /api/portfolio/cache/reset`).

**Verhalten:**
- Der `ReportCacheEntry` des betroffenen Benutzers wird gelöscht.

**Umsetzung:** `IPortfolioAnalysisReportCacheService.InvalidateCacheAsync`,
aufgerufen aus `SecurityPriceService.CreateAsync`,
`SecurityPriceService.UpsertDailyPricesAsync`,
`PostingReversalService.ReversePostingAsync` und
`StatementDraftService.BookAsync`.

## Depot-Analysebericht: Positionsweise EUR-Bewertung vor jeder Aggregation

**Beschreibung:** Alle positionsübergreifenden Marktwerte des
Depot-Analyseberichts werden in EUR berechnet. Fremdwährungspositionen werden
einzeln umgerechnet, bevor Struktur, Top-Positionen, Allokationen,
Performance, Cashflow-Gegenüberstellung oder Depotentwicklung aggregiert
werden.

**Bedingungen:**
- Das Wertpapier trägt eine `CurrencyCode`-Angabe; EUR hat fest den Faktor 1.
- `RatePerEur` bedeutet Fremdwährungseinheiten je 1 EUR.

**Verhalten:**
- Aktueller nativer Marktwert = aktuelle Positionsmenge × letzter bekannter
  Wertpapierkurs am oder vor dem Berichtstag.
- Aktueller EUR-Marktwert = nativer Marktwert ÷ verwendeter `RatePerEur`.
- Historische Stichtagswerte verwenden analog den letzten bekannten
  Wertpapierkurs und den FX-Kurs am oder vor dem jeweiligen historischen
  Stichtag.
- Buchungsbeträge (`Posting.Amount`) sind bei Wertpapiergeschäften bereits
  EUR-Abrechnungs- oder Kontobeträge. FIFO-Kosten, investiertes Kapital,
  Cashflows, Dividenden, Gebühren, Steuern und realisierte Gewinne werden
  deshalb nicht erneut umgerechnet.
- Es wird niemals still 1:1 über unterschiedliche Währungen summiert.

**Umsetzung:** `PortfolioAnalysisReportService.EvaluateCurrentPositionsAsync`,
`GetPortfolioValueOnDateAsync`, `BuildStructure` und
`PortfolioFxRateResolver`.

## Depot-Analysebericht: FX-Ersatzkurse und Unvollständigkeit

**Beschreibung:** Fehlende tagesgenaue FX-Kurse werden nur durch ältere
Kurse ersetzt. Die Ergebnisqualität ist maschinell im Berichts-DTO und
sichtbar oberhalb der Kacheln ausgewiesen.

**Bedingungen:**
- Der objektive Referenzbestand oder Provider liefert keinen Kurs exakt zum
  angefragten Stichtag.
- Ein objektiver Kurs mit `RateDate <= RequestedDate` hat Vorrang vor
  manuellen Kursen.
- Spätere Kurse (`RateDate > RequestedDate`) sind im Bericht unzulässig, auch
  wenn die generische FX-Infrastruktur sie als letzte Rückfallebene kennt.

**Verhalten:**
- Ein älterer verwendbarer Kurs wird als Ersatzkurs verwendet; Kursdatum,
  Quelle und Alter in Tagen werden in `PortfolioFxRateUsageDto` ausgewiesen.
- Ein manueller Kurs wird nur verwendet, wenn kein verwendbarer objektiver
  Kurs vorliegt. Der jüngste manuelle Kurs am oder vor dem Stichtag gilt
  dabei für den Stichtag und spätere Anfragen, nicht rückwirkend vor sein
  eigenes Datum.
- Fehlt für die aktuelle Berichtsbewertung jeder verwendbare Kurs, wird die
  betroffene Position aus den EUR-Marktwert-Aggregaten ausgenommen. Der
  Bericht wird als unvollständig markiert (`FxQuality.IsComplete == false`)
  und die Position erscheint in der Qualitätsanzeige als ausgeschlossen.
- Fehlt nur für einzelne historische Stichtage ein Kurs, bleibt dieser
  historische Wertbeitrag aus der Summe ausgenommen und wird als fehlende
  FX-Verwendung ausgewiesen; die aktuelle Position kann dennoch bewertet
  sein.
- Wiederholte Auflösungen derselben Währung und desselben Stichtags werden
  innerhalb einer Berichtsberechnung zwischengepuffert.

**Umsetzung:** `PortfolioFxRateResolver.ResolveAsync`,
`PortfolioAnalysisReportService.BuildFxQuality` und
`PortfolioFxQualityNotice.razor`.

## Manuelle FX-Kurse sind benutzerbezogen, korrigierbar und backup-fähig

**Beschreibung:** Für Währungen ohne objektiven Referenzkurs kann jeder
Benutzer eigene FX-Kurse speichern. Diese Daten sind subjektive Eingaben und
werden bewusst getrennt vom globalen `CurrencyExchangeRate`-Referenzpool
gehalten.

**Bedingungen:**
- `CurrencyCode` besteht aus genau drei ASCII-Buchstaben und wird in
  Großbuchstaben normalisiert.
- `EUR` ist nicht zulässig, weil EUR fest mit Faktor 1 bewertet wird.
- Das Datum darf nicht in der Zukunft liegen.
- `RatePerEur` muss positiv sein.

**Verhalten:**
- Je Benutzer, Währung und Datum existiert höchstens ein Datensatz; ein
  erneutes Speichern desselben Schlüssels korrigiert den Kurs.
- Die Sätze tragen `OwnerUserId` und werden ausschließlich im Kontext des
  authentifizierten Besitzers gelesen oder geschrieben.
- Nach jedem erfolgreichen Speichern wird der eigene Depotberichts-Cache
  gelöscht, damit die nächste Anzeige die neue Information verwendet.
- Die Sätze werden im Benutzer-Backup in der optionalen Sektion
  `ManualCurrencyExchangeRates` exportiert und beim Restore mit
  `TryGetProperty`-Guard wieder eingelesen; alte Backups ohne diese Sektion
  bleiben lesbar. Beim Import werden Duplikate innerhalb der Sicherung auf
  denselben Schlüssel zusammengeführt und bereits vorhandene Sätze desselben
  Benutzers aktualisiert.
- Der globale Referenzdatenpool `CurrencyExchangeRates` wird durch manuelle
  Eingaben weder verändert noch benutzerübergreifend überschrieben.

**Umsetzung:** `ManualCurrencyExchangeRate`,
`ManualCurrencyExchangeRateService`,
`ManualCurrencyExchangeRatesController`, `BackupService`,
`SetupImportService` und `AppDbContext.ClearUserDataAsync`.

## Depot-Analysebericht: Liquiditätsquote

**Beschreibung:** Die Cashflow-Kachel weist aus, welcher Anteil des aktuellen
Depotwerts als abgeleitete Liquidität auf Verrechnungskonten liegt.

**Bedingungen:**
- Wertpapier-Postings des Benutzers liefern nicht leere `GroupId`-Werte. Seit
  Issue #740 zählen nur Gruppen mit mindestens einer aktiven Buchung (siehe
  „Storno-Elimination vor der Berechnung"); ein versehentlich auf das falsche
  Konto gebuchter und vollständig stornierter Kauf fließt nicht mehr in die
  Liquiditätsquote ein.
- Bank-Postings derselben Gruppen liefern `AccountId`-Werte.
- Die gefundenen Konten gehören demselben Benutzer.

**Verhalten:**
- Der aktuelle Saldo jedes gefundenen Kontos wird genau einmal summiert.
- Formel bei belastbarer Datenbasis:
  `LiquidityRatio = depotCashBalance / (TotalMarketValue + depotCashBalance)`.
- Ist der abgeleitete Cash-Bestand negativ, der aktuelle Depot-Marktwert
  kleiner oder gleich `0` oder der Nenner kleiner oder gleich `0`, wird keine
  Quote berechnet (`LiquidityRatio = null`) und die UI zeigt `n/a`.

**Umsetzung:** `PortfolioAnalysisReportService.LoadDepotCashBalanceAsync` und
`PortfolioAnalysisReportService.BuildCashflow`.

## Storno-Auflösung vor der Berechnung (Issue #740/#734)

> **Einordnung:** Dieser Abschnitt beschreibt den implementierten Bestand. Verbindliche Zielsemantik ist die
> [Referenzdefinition zur Storno- und Filtersemantik](../../planung/wertpapier-storno-filtersemantik/referenzdefinition.md);
> bei Abweichungen ist sie maßgeblich.

**Beschreibung:** Portfoliobericht, Einzelwertpapier-Renditeanalyse und der
im Wertpapier-Service/MCP ausgewiesene `openQuantity` verwenden dieselbe
wirksame Buchungsbasis. Vollständige, isolierte und bidirektional verknüpfte
Storno-Paare werden als Ganzes eliminiert. Alle übrigen Buchungen bleiben
wirksam; unvollständige oder widersprüchliche Storno-Reste werden sichtbar
markiert, aber weder geraten, gekürzt noch ausgeschlossen.

**Bedingungen (vollständiges Paar):**
- Original und Storno verweisen gegenseitig aufeinander (`ReversedByPostingId`
  / `ReversalForPostingId`) und sind an keiner weiteren ein- oder ausgehenden
  Storno-Verknüpfung beteiligt.
- Diese Verknüpfungsstruktur allein entscheidet über die Elimination.
  Wertgleichheit ist kein Eliminationskriterium.
- Ein solches Paar ist wertkonsistent, wenn beide Buchungen denselben
  `SecuritySubType`, einen exakt negierten Betrag und eine exakt negierte
  Menge haben (beide `null` ist zulässig), oder wenn der enge Sonderfall einer
  ersetzten vorläufigen Buchung vorliegt: Das Original ist vorläufig mit
  Betrag `0`; die nicht vorläufige Gegenbuchung hat Betrag `0` und keine Menge.
- Ein vollständiges Paar mit abweichenden Werten wird ebenfalls eliminiert,
  aber zusätzlich als `CounterpartMismatch` gemeldet.

**Wirksame Reste:**
- Fehlt das Gegenstück, verweist es nicht zurück, liegt eine Kette,
  Mehrfachverknüpfung oder ein sonst nicht eindeutiger Cluster vor, bleiben
  alle betroffenen Buchungen wirksam und werden als `CounterpartMissing`,
  `CounterpartNotLinkedBack` oder `CounterpartMismatch` gemeldet.
- Ein Kauf mit negativer Menge ohne jede Storno-Verknüpfung bleibt ebenfalls
  wirksam und wird als `UnlinkedReversal` gemeldet. Es wird nicht über Menge,
  Betrag oder Datum ein passender Kauf gesucht.
- Wirksame Käufe zählen mit ihrem gespeicherten Mengenvorzeichen. Wirksame
  Verkäufe zählen aus Kompatibilitätsgründen betragsmäßig als Abgang, weil
  historische Bestände positive oder negative Verkaufsmengen enthalten.
- Die Positionsmenge ist die vorzeichenrichtige Nettomenge und wird nicht auf
  null geklemmt. Eine negative Menge ist eine sichtbare Buchungsinkonsistenz,
  keine Short-Position.
- Gebühren und Steuern folgen der Hauptbuchung ihrer Gruppe. Sie sind nur
  dann nicht wirksam (`GroupPartiallyReversed`), wenn alle vorhandenen
  Hauptbuchungen (Kauf, Verkauf, Dividende) dieser Gruppe durch vollständige
  Paare eliminiert wurden. Ein wirksamer Rest als Hauptbuchung hält sie
  wirksam.

**Umsetzung:** `SecurityReversalResolver.Resolve` (reine Regel, kein
Datenbankzugriff), geladen über `IEffectiveSecurityTransactionService` /
`EffectiveSecurityTransactionService.LoadAsync`; genutzt von
`PortfolioAnalysisReportService.LoadPositionsAsync`,
`ReturnAnalysisService.LoadPostingsAsync` und `SecurityService` für
`SecurityDto.OpenQuantity`.

## Phantomposition: keine Position ohne aktiven Bestand

**Beschreibung:** Bleiben auf der wirksamen Basis offene FIFO-Lots übrig,
obwohl die vorzeichenrichtige Nettomenge (Käufe mit gespeichertem Vorzeichen
abzüglich betragsmäßiger Verkaufsmengen) null oder negativ ist, wird für
dieses Wertpapier keine Position dargestellt.

**Bedingungen:**
- Die wirksame Nettomenge ist `<= 0`, während mindestens ein positives
  FIFO-Lot noch eine offene Menge hat.

**Verhalten:**
- Die offenen Lots werden für die Positionsdarstellung verworfen; das
  Wertpapier erscheint nicht in Struktur, Top-10 und investiertem Kapital.
  Die ausgewiesene Positionsmenge ist `0`, auch wenn die Nettomenge negativ
  ist. Ohne offene Lots bleibt eine negative Nettomenge dagegen als negative
  Positionsmenge sichtbar.
- Realisierte Gewinne, Dividenden und die übrigen wirksamen Buchungen bleiben
  unverändert erhalten.
- Die verworfenen Lots werden als Dateninkonsistenz vom Typ
  `PhantomPosition` gemeldet (Anzahl der betroffenen Käufe, Zeitraum von
  deren Kaufdaten).

**Umsetzung:** `FifoCostBasisCalculator.Calculate`
(`DiscardedLots`/`HasPhantomLots`) und die gemeinsame Positionslogik in
`SecurityValuationHelper`, ausgewertet in
`PortfolioAnalysisReportService.DataQualityAccumulator`.

## Netto-Dividenden ersetzen Brutto-Dividenden in der Cashflow-Kachel

**Beschreibung:** Die Kachel „Netto-Dividenden (dieses Jahr)" zeigt seit
Issue #740 Dividenden abzüglich aller im selben Jahr gebuchten Steuern, ohne
Gruppenzuordnung — wie bereits die entsprechende Zeile der Depotentwicklung.

**Bedingungen:**
- Dividenden- und Steuerbuchungen des laufenden Kalenderjahres liegen auf der
  bereinigten Buchungsbasis vor.

**Verhalten:**
- `NetDividendsCurrentYear` = Summe der Dividenden-Beträge minus Summe der
  Absolutbeträge aller Steuerbuchungen des Jahres. Auch Steuern auf Verkäufe
  mindern den Wert.
- Eine durch ein vollständiges Paar eliminierte Dividende oder Steuer trägt
  nicht zum Wert bei. Wirksame, aber inkonsistente Reste folgen denselben
  Bewertungsregeln wie andere wirksame Buchungen.

**Umsetzung:** `SecurityCashflowHelper.NetDividends`, genutzt von
`PortfolioAnalysisReportService.BuildCashflow` und von
`ReturnAnalysisService`.

## Datenqualitätshinweis im Depot-Analysebericht

**Beschreibung:** Oberhalb des Kachelrasters zeigt der Bericht einen
kompakten Hinweisbereich, sobald mindestens ein Storno-Paar eliminiert wurde
oder eine Dateninkonsistenz vorliegt.

**Bedingungen:**
- `PortfolioDataQualityDto.EliminatedPairs` ist nicht leer: eine neutrale
  Infozeile nennt die Anzahl eliminierter Paare je Buchungsart.
- `PortfolioDataQualityDto.Inconsistencies` ist nicht leer: zusätzlich
  erscheint eine Warnung mit einer Tabellenzeile je Wertpapier, Art und
  Wirksamkeitszustand (Wertpapier, Art, Anzahl Buchungen, Wirkung, Zeitraum).
- Liegt weder eine eliminierte Paarung noch eine Inkonsistenz vor, wird
  nichts gerendert.

**Verhalten:**
- Infozeile und Warnung sind unabhängig voneinander und erscheinen bei Bedarf
  gemeinsam.
- Der Wertpapiername in der Warnungstabelle ist ein Link zur Wertpapierkarte.
- Die Spalte Wirkung unterscheidet wirksame inkonsistente Reste von nicht
  wirksamen Befunden (anomale eliminierte Paare, gruppeninaktive
  Gebühren/Steuern); Phantompositionen sind als positionsbezogene Regel
  gekennzeichnet.
- Ein Info-Symbol öffnet eine Erläuterung, passend zu den vorhandenen Arten
  in der Tabelle.

**Umsetzung:** `PortfolioDataQualityNotice.razor`, eingebunden in
`PortfolioAnalysisReportPage.razor` oberhalb des Kachelrasters.

## Depot-Analysebericht: Jahresserie der Depotentwicklung

**Beschreibung:** Die Kachel „Depotentwicklung Jahreswechsel" liefert pro
Kalenderjahr der Depot-Historie eine Zeile aus Jahresend-Depotwert,
Netto-Dividenden und kumuliert eingezahltem Kapital.

**Bedingungen:**
- Es liegen Wertpapierbuchungen des Benutzers vor; andernfalls bleibt die
  Serie leer und die Kachel zeigt eine Leeranzeige.

**Verhalten:**
- Die Serie läuft vom Jahr der ältesten Transaktion bis zum laufenden
  Jahr; werden heute keine Bestände mehr gehalten (Komplettverkauf),
  endet sie im Jahr der jüngsten Transaktion.
- Stichtag je Jahr ist der 31.12.; für das laufende Jahr mit gehaltenen
  Beständen das Tagesdatum — diese Zeile trägt `IsYtd = true` und wird
  in der UI mit "*" markiert.
- `YearEndValue` ist der EUR-Marktwert aller einbezogenen Positionen zum
  Stichtag; je Position zählt der letzte bekannte Wertpapierkurs am oder
  vor dem Stichtag, positionsweise mit dem verwendbaren FX-Kurs des
  Stichtags nach EUR umgerechnet. Positionen ganz ohne Wertpapierkurs oder
  ohne verwendbaren FX-Kurs tragen 0 bei; fehlende FX-Verwendungen werden
  in der FX-Qualität ausgewiesen.
- `NetDividends` = Summe der `Dividend`-Buchungen des Jahres minus der
  Absolutbeträge aller `Tax`-Buchungen des Jahres.
- `CumulativeInvestedCapital` = FIFO-Anschaffungskostenbasis
  (`TotalCostBasis - StandaloneFeeTotal`), je Position auf die
  Transaktionen bis zum Stichtag berechnet.
- `NetFlow` = Summe der `Buy`-Buchungsbeträge (absolut) minus Summe der
  `Sell`-Buchungsbeträge des Jahres; positiv bedeutet Netto-Einzahlung.
- `YearStartValue` ist der `YearEndValue` des Vorjahres; im ersten Jahr
  der Serie dient das eigene `CumulativeInvestedCapital` als Startwert.
- Der Depotwert umfasst nur den Wertpapier-Marktwert, nicht den Saldo
  von Verrechnungskonten.

**Umsetzung:** `PortfolioAnalysisReportService.BuildDepotDevelopmentAsync`
unter Verwendung von `GetSeriesYearRange`, `GetYearReferenceDate`,
`GetPortfolioValueOnDateAsync`, `SecurityValuationHelper`,
`PortfolioFxRateResolver` und `IFifoCostBasisCalculator.Calculate`.

## Depot-Analysebericht: Rendite-Basis der Depotentwicklung

**Beschreibung:** Die Spalte „Rendite" der Jahrestabelle bezieht die
Netto-Dividende auf eine vom Anwender wählbare Basis.

**Bedingungen:**
- Auswahl „Jahresanfangswert" (Standard) oder „Eingezahltes Kapital
  (Yield on Cost)" im Auswahlfeld „Rendite-Basis".

**Verhalten:**
- Jahresanfangswert: `Rendite = NetDividends / YearStartValue`; die
  Jahrestabelle zeigt zusätzlich Depotwert, Veränderung zum Vorjahr
  (absolut und prozentual) und die Netto-Dividende.
- Eingezahltes Kapital: `Rendite = NetDividends / Σ NetFlow` (kumulierte
  Ein-/Auszahlungen bis zum Jahresstichtag über die gesamte Historie,
  unabhängig vom Zeitraum-Filter); die Tabelle zeigt statt Depotwert
  und Veränderung die Spalten Jahr, Ein-/Auszahlungen (Summe),
  Netto-Dividende und Rendite, das Diagramm wechselt auf zwei Balken
  je Jahr (`NetFlow` und `NetDividends`).
- Ist die Basis 0, steht in der Spalte „Rendite" `—` statt eines
  Prozentwerts.
- Reicht die Breite der Kachel nicht aus (unter ~560 px — etwa auf
  schmalen Bildschirmen oder in mehrspaltigen Kachel-Rastern), reduziert
  sich die Tabelle im Modus „Jahresanfangswert" per CSS-Container-Query
  auf vier Spalten („Jahr", „Dividende/Depotwert", „Veränderung €/%",
  „Rendite"): die Zellen für Depotwert und Veränderung zeigen je zwei
  Werte, die Spalten „Veränderung %" und „Netto-Dividende" entfallen.
  Die Tabelle verwendet `table-layout: fixed` bei `overflow-x: hidden`,
  sodass horizontales Scrollen niemals erforderlich oder möglich ist.
- Umschalten der Basis ebenso wie der Zeitraum-Filter („Gesamte
  Historie", „Letzte 5 Jahre", „Letzte 10 Jahre" — verankert am letzten
  Jahr der Serie, nicht am Kalenderjahr) erfolgen rein clientseitig;
  beide Auswahlen werden im `localStorage` des Browsers persistiert und
  beim nächsten Aufruf der Seite wiederhergestellt.

**Umsetzung:** `PortfolioDepotDevelopmentCard.razor` (komponenteninterne
Enums `DepotDevelopmentYieldBasis` und `DepotDevelopmentPeriodFilter`,
Persistenz über `IJSRuntime`/`localStorage`).

## Depot-Analysebericht: Nachträglich eingeführte Kacheln werden in gespeicherte Konfigurationen gemergt

**Beschreibung:** Kacheln, die erst nach dem Speichern einer eigenen
Kachel-Konfiguration hinzukamen, fehlen in deren `TileOrder`. Beim Laden
der Konfiguration werden sie automatisch nachgezogen, damit sie sichtbar
und im Bearbeitungsmodus verwaltbar sind.

**Bedingungen:**
- Eine gespeicherte `PortfolioKpiConfiguration` enthält nicht alle
  `PortfolioTileId`-Werte.

**Verhalten:**
- Fehlende Kachel-IDs werden ans Ende von `TileOrder` angehängt.
- Gehört eine fehlende Kachel zur Default-Aktiv-Menge (`Structure`,
  `Performance`, `Cashflow`, `DepotDevelopment`), wird sie zusätzlich in
  `ActiveTileIds` ergänzt und sofort angezeigt; andere neue Kacheln
  (z. B. `Risk`) bleiben inaktiv, sind aber im Bearbeitungsmodus
  aktivierbar.
- Eine vom Benutzer bewusst deaktivierte Kachel wird nicht erneut
  aktiviert, da nur in `TileOrder` fehlende IDs ergänzt werden.
- Das gemergte Ergebnis wird nur zurückgegeben; persistiert wird es erst
  beim nächsten expliziten Speichern der Konfiguration.

**Umsetzung:** `PortfolioAnalysisReportController.MergeMissingTiles`,
angewendet in `GetKpiConfigurationAsync` auf gespeicherte Konfigurationen
und auf die Default-Konfiguration.
