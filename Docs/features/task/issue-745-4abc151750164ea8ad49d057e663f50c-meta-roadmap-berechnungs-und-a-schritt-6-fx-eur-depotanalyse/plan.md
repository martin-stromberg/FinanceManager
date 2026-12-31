# Umsetzungsplan: Depotanalyse positionsweise währungsrichtig in EUR bewerten

## Übersicht

Der Depotbericht wird so umgebaut, dass Positionssnapshots Währung und Kursdatum kennen und alle marktwertabhängigen aktuellen und historischen Beträge positionsweise über die vorhandene `IFxRateService`-Infrastruktur in EUR umgerechnet werden, bevor aggregiert wird. Zusätzlich werden maschinell lesbare FX-Qualitätsmetadaten, eine sichtbare Qualitätsanzeige, benutzerbezogene manuelle FX-Kurse inklusive Backup/Restore und eine erhöhte Berichtscache-Schemaversion umgesetzt.

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| FX-Auflösung im Bericht | Berechnungslokaler Service-Layer-Helfer `PortfolioFxRateResolver`, der intern `IFxRateService` nutzt | Kapselt Stichtagsregel, Manuell-Fallback, Deduplizierung je `(Währung, Datum)` und Sammlung der Qualitätsmetadaten, ohne eine parallele globale Kursquelle oder einen parallelen globalen Cache einzuführen. |
| Manuelle FX-Kurse | Eigene benutzerbezogene Entität `ManualCurrencyExchangeRate` | Trennt subjektive benutzerbezogene Eingaben sauber vom globalen objektiven `CurrencyExchangeRates`-Referenzpool und erfüllt Backup-/Benutzerbezugsregeln. |
| Vorrang manueller Kurse | Manuell nur als Fallback, wenn kein verwendbarer globaler/Provider-Kurs mit `RateDate <= RequestedDate` existiert | Die Leitplanke betrifft nicht providerseitig abrufbare Währungen; objective Referenzdaten bleiben primär, während manuelle Eingaben Lücken schließen. |
| Zukünftige FX-Fallbacks | Im Berichtskontext verwerfen | Die Anforderung erlaubt nur ältere Ersatzkurse. Die generische `FxRateService`-Rückfallebene kann auch spätere gespeicherte Kurse liefern; der Resolver akzeptiert diese nicht. |
| Qualitätsmetadaten | Neue positions- und berichtsweise FX-Qualitätssektion `FxQuality` am Report-DTO | Erfüllt maschinelle Nachrechenbarkeit und sichtbare Transparenz, ohne die bestehende Storno-Diagnose `DataQuality` fachlich zu vermischen. |
| Positionen ohne verwendbaren Kurs | Offene Positionen ohne verwendbare aktuelle Währungsabdeckung aus allen Berichtsaggregaten nehmen und als unvollständig markieren; vollständig geschlossene Positionen bleiben für historische Stichtagswerte und EUR-basierte Buchungsgrößen wirksam | Entspricht der ausdrücklichen Anforderung präzise: Nur ein aktuell zu bewertender Bestand benötigt einen aktuellen FX-Kurs. Die Position verschwindet nicht still, weil sie in der FX-Qualitätsanzeige als ausgenommen geführt wird; historische Fehlstellen werden separat als fehlende FX-Verwendung markiert. |
| Manuelle Kurseingabe | Panel auf der Depotberichtsseite mit Upsert je `(Währung, Datum)` | Die Eingabe ist dort fachlich sichtbar, wo fehlende Kurse auffallen. Upsert erlaubt Korrektur ohne separate Löschfunktion und ohne irreversible Massenaktion. |
| Cachebehandlung | Schemaversion von `9` auf `10` erhöhen und nach manuellem Upsert benutzerbezogen invalidieren | Verhindert Auslieferung alter 1:1-Ergebnisse und macht neue manuelle Informationen sofort wirksam. |

## Programmabläufe

### Depotbericht mit EUR-Bewertung berechnen

1. `PortfolioAnalysisReportService.GetPortfolioAnalysisReportAsync` bestimmt Berichtstag und lädt wie bisher Positionen und Storno-Datenqualität.
2. `LoadPositionsAsync` übernimmt zusätzlich `Security.CurrencyCode` sowie aus der Kursliste den aktuell verwendbaren Wertpapierkurs und dessen Datum in den `PositionSnapshot`.
3. Der Service lädt die manuellen FX-Kurse des Benutzers einmal und erzeugt einen berechnungslokalen `PortfolioFxRateResolver`.
4. Für jede offene Position im aktuellen Bestand wird zunächst der Kurs zum Berichtstag aufgelöst. Fehlt dort jeder verwendbare Kurs, wird die betroffene offene Position aus den Berechnungspositionen entfernt und später als ausgenommene Position in `FxQuality` geführt. Vollständig geschlossene Positionen benötigen keinen aktuellen FX-Kurs; sie bleiben für historische Stichtagswerte und EUR-basierte Buchungsgrößen wirksam, wobei fehlende historische FX-Kurse als fehlende Verwendung protokolliert werden.
5. Für die verbleibenden Positionen werden aktuelle Bestände, letzter bekannter Wertpapierkurs, Kursdatum, nativer Marktwert, FX-Kurs und EUR-Marktwert positionsweise bestimmt.
6. `BuildStructure` verwendet nur noch die vorberechneten EUR-Marktwerte. Kategorien-, Regions-, Sektor-, Positions- und Gesamtsummen entstehen erst nach dieser Umrechnung.
7. `BuildPerformance` und `BuildDepotDevelopment` rufen eine asynchrone Stichtagsbewertung auf. Diese bestimmt je Position den nativen Stichtagswert und rechnet ihn mit dem jeweiligen Stichtags-FX-Kurs nach EUR um, bevor summiert wird. Fehlt ein historischer Kurs, wird der Wertbeitrag ausgelassen und als fehlende FX-Verwendung protokolliert.
8. Externe Cashflows, Dividenden, Gebühren, Steuern, FIFO-Kosten und realisierte Gewinne der einbezogenen Positionen bleiben unverändert, weil `Posting.Amount` bereits EUR ist; sie werden nicht erneut umgerechnet. Vollständig nicht bewertbare Positionen sind bereits zuvor ausgeschlossen worden.
9. Nach allen Berechnungen erzeugt der Service `PortfolioFxQualityDto` aus positionsbezogenen aktuellen Bewertungsdaten und den deduplizierten FX-Verwendungen des Resolvers.
10. Der Bericht wird mit `FxQuality` serialisiert und vom Cache wegen Schemaversion `10` neu aufgebaut.

### Manuellen FX-Kurs erfassen und verwenden

1. Der Benutzer öffnet auf der Depotberichtsseite das Panel für manuelle FX-Kurse.
2. `PortfolioAnalysisReportPageViewModel.SaveManualFxRateAsync` sendet Währung, Datum und `RatePerEur` über den API-Client.
3. `ManualCurrencyExchangeRatesController` validiert die Eingabe, ruft `IManualCurrencyExchangeRateService.UpsertAsync` mit der serverseitigen UserId und invalidiert anschließend den Berichtscache des Benutzers.
4. `ManualCurrencyExchangeRateService` legt einen neuen benutzerbezogenen Datensatz an oder aktualisiert den vorhandenen Satz desselben Benutzers für `(CurrencyCode, Date)`.
5. Das ViewModel lädt manuelle Kurse und Bericht neu. Das Panel zeigt die persistierten Kurse; der nächste Bericht verwendet sie als Fallback.

### Backup und Restore manueller FX-Kurse

1. `BackupService.BuildBackupDataAsync` exportiert alle `ManualCurrencyExchangeRates` des Benutzers als optionale `ManualCurrencyExchangeRates`-Sektion.
2. `SetupImportService` liest diese Sektion mit `TryGetProperty`-Guard; fehlt sie, gilt eine leere Liste.
3. Beim Restore werden die Sätze für den aktuellen Benutzer neu angelegt und mit den Backup-Werten befüllt. Der globale Referenzpool bleibt davon unberührt.
4. `AppDbContext.ClearUserDataAsync` entfernt vorherige manuelle Kurse des Benutzers zusammen mit seinen übrigen Finanzdaten.

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `ManualCurrencyExchangeRate` | Datenmodellklasse | Benutzerbezogener manueller FX-Kurs mit Backup-DTO. |
| `ManualCurrencyExchangeRateDto` | DTO | Lesedarstellung eines manuellen FX-Kurses. |
| `ManualCurrencyExchangeRateRequest` | DTO/Request | Eingabe zum Upsert eines manuellen FX-Kurses. |
| `IManualCurrencyExchangeRateService` | Interface | Use-Case-Vertrag für Listen und Upsert manueller Kurse. |
| `ManualCurrencyExchangeRateService` | Service | Persistente Implementierung mit Benutzerfilterung und Validierung. |
| `ManualCurrencyExchangeRatesController` | Controller | HTTP-Endpunkte für manuelle FX-Kurse und Berichtscache-Invalidierung. |
| `PortfolioFxRateResolver` | Service-Helfer | Berechnungslokale FX-Stichtagsauflösung, Manual-Fallback, Zwischenpufferung und Usage-Protokollierung. |
| `PortfolioFxQualityDto` | DTO | Berichtssektion für Vollständigkeit, Positionsqualität und FX-Verwendungen. |
| `PortfolioFxPositionQualityDto` | DTO | Aktuelle positionsbezogene Wertpapierkurs-, FX- und EUR-Bewertungsmetadaten. |
| `PortfolioFxRateUsageDto` | DTO | Deduplizierte Verwendung eines FX-Kurses je Währung und angefragtem Datum inklusive Staleness/Fehlstatus. |
| `PortfolioFxQualityNotice` | Razor-Komponente | Sichtbarer Ausweis der FX-Ergebnisqualität. |
| `PortfolioManualFxRatesPanel` | Razor-Komponente | Erfassung und Anzeige benutzerbezogener manueller FX-Kurse. |

## Änderungen an bestehenden Klassen

### `PortfolioAnalysisReportService` (Service)

- **Geänderte Konstruktorparameter:** zusätzlich `IFxRateService fxRates` — Zugriff auf die bestehende FX-Infrastruktur.
- **Erweiterter interner `PositionSnapshot`:** neue Felder `CurrencyCode`, `CurrentPriceDate` — Währungs- und Kursdatentransparenz.
- **Geänderte Methode `GetPortfolioAnalysisReportAsync`:** erzeugt den FX-Resolver, bestimmt ausgeschlossene Währungen/Positionen, ruft asynchrone Bewertungsbausteine auf und ergänzt `FxQuality` im Rückgabe-DTO.
- **Geänderte Methode `LoadPositionsAsync`:** lädt `CurrencyCode` und bestimmt das Datum des aktuellen Wertpapierkurses.
- **Geänderte Methode `BuildStructure`:** nutzt positionsweise EUR-Marktwerte statt nativer Stückzahl-mal-Kurs-Werte.
- **Geänderte Methode `BuildPerformance`:** wird asynchron und verwendet EUR-Stichtagswerte.
- **Geänderte Methode `GetPortfolioValueOnDate`:** wird asynchrone positionsweise EUR-Stichtagsbewertung mit FX-Auflösung.
- **Geänderte Methode `ComputePeriodMetrics`:** wird asynchron, weil Start- und Endwerte FX-aufgelöst werden.
- **Geänderte Methode `BuildDepotDevelopment`:** wird asynchron und verwendet EUR-Stichtagswerte.
- **Neue private Methoden:** Auflösung der Währungsabdeckung, Berechnung aktueller Positionsbewertungen, Ermittlung von Kurs inklusive Kursdatum und Aufbau der FX-Qualitätsmetadaten.

### `PortfolioAnalysisReportCacheService` (Service)

- **Geänderte Konstante `CacheSchemaVersion`:** von `9` auf `10` — alte Berichte ohne FX-Qualität und mit 1:1-Aggregation werden nicht mehr ausgeliefert.

### `PortfolioAnalysisReportDto` (DTO)

- **Neue Eigenschaft:** `FxQuality` (`PortfolioFxQualityDto`) — maschinell lesbare Bewertungsqualität.

### `AppDbContext` (Persistenz)

- **Neue DbSet-Eigenschaft:** `ManualCurrencyExchangeRates`.
- **Neue Entity-Konfiguration:** eindeutiger Index `(OwnerUserId, CurrencyCode, Date)`, Längen- und Precision-Regeln.
- **Geänderte Methode `ClearUserDataAsync`:** löscht manuelle FX-Kurse des Benutzers und erhöht die Fortschrittsgesamtzahl.

### `BackupService` (Service)

- **Geänderte Methode `BuildBackupDataAsync`:** exportiert benutzerbezogene `ManualCurrencyExchangeRates` als optionale Sektion.

### `SetupImportService` (Service)

- **Geänderte Importlogik:** importiert `ManualCurrencyExchangeRates` optional mit `TryGetProperty`-Guard und benutzerbezogener Neuanlage.

### `ServiceCollectionExtensions` (Dependency Injection)

- **Neue Registrierung:** `IManualCurrencyExchangeRateService` → `ManualCurrencyExchangeRateService`.

### `IApiClient` und `ApiClient`

- **Neue Methoden:** `CurrencyExchangeRates_GetManualAsync` und `CurrencyExchangeRates_UpsertManualAsync` — UI-Zugriff auf manuelle Kurse.
- **Neue Datei:** `ApiClient.CurrencyExchangeRates.cs` entsprechend der Client-Strukturregel.

### `PortfolioAnalysisReportPageViewModel` (ViewModel)

- **Neue Eigenschaften:** `ManualFxRates`, `ManualFxCurrencyCode`, `ManualFxDate`, `ManualFxRatePerEur` — Zustand des Eingabepanels.
- **Geänderte Methode `LoadReportAsync`:** lädt zusätzlich manuelle FX-Kurse.
- **Neue Methode `SaveManualFxRateAsync`:** validiert minimal, sendet den Upsert und lädt Kurse sowie Bericht neu.

### `PortfolioAnalysisReportPage` (Razor-Seite)

- **Geändertes Markup:** rendert `PortfolioFxQualityNotice` und `PortfolioManualFxRatesPanel` oberhalb der Kacheln.

### Ressourcen `Pages.resx`, `Pages.de.resx`, `Pages.en.resx`

- **Neue lokalisierte Texte:** Überschriften, Tabellenlabels, Status-/Qualitätstexte, Formularlabels, Fehlermeldungen und Hilfetexte für FX-Qualität und manuelle FX-Kurse.

### `app.PortfolioReport.css`

- **Neue Styles:** kompaktes manuelles FX-Panel und FX-Qualitätstabellen; bestehende Notice-/Tabellenklassen werden wo möglich wiederverwendet.

## Datenbankmigrationen

| Migrationsname | Betroffene Tabellen/Spalten | Beschreibung der Änderung |
|----------------|----------------------------|---------------------------|
| `AddManualCurrencyExchangeRates` | Neue Tabelle `ManualCurrencyExchangeRates` mit `Id`, `OwnerUserId`, `CurrencyCode`, `Date`, `RatePerEur`, `CreatedUtc`, `ModifiedUtc`; eindeutiger Index `(OwnerUserId, CurrencyCode, Date)` | Persistenz benutzerbezogener manueller FX-Kurse. Erzeugt ausschließlich per `dotnet ef migrations add`. |

## Validierungsregeln

| Feld / Objekt | Regel | Fehlerfall |
|---------------|-------|------------|
| `ManualCurrencyExchangeRateRequest.CurrencyCode` | Pflicht, genau drei ASCII-Buchstaben, wird uppercase normalisiert; `EUR` ist nicht zulässig | 400 Bad Request beziehungsweise Service-`ArgumentException`. |
| `ManualCurrencyExchangeRateRequest.Date` | Pflicht, nur Datum, nicht in der Zukunft | 400 Bad Request beziehungsweise Service-`ArgumentException`. |
| `ManualCurrencyExchangeRateRequest.RatePerEur` | positiver `decimal` | 400 Bad Request beziehungsweise Service-`ArgumentOutOfRangeException`. |
| `ManualCurrencyExchangeRate` | `(OwnerUserId, CurrencyCode, Date)` eindeutig | Upsert aktualisiert statt Duplikat anzulegen. |
| FX-Auflösung im Bericht | `RatePerEur` positiv und `RateDate <= RequestedDate` | Kurs wird nicht verwendet; fehlende Verwendung wird markiert. |

## Konfigurationsänderungen

Keine.

## Seiteneffekte und Risiken

- **Historische Berichtswerte:** Renditen, Strukturen und Depotentwicklung ändern sich fachlich gewünscht gegenüber früheren Auswertungen.
- **Lazy FX-Füllungen:** Die Berichtserstellung kann über den bestehenden `IFxRateService` fehlende Referenzkurse providerseitig nachladen und persistieren; es wird kein zusätzlicher Provider eingeführt.
- **Provider-/Datenlücken:** Historische Stichtage vor dem ersten verfügbaren Kurs können unvollständig bleiben; dies wird als fehlende FX-Verwendung sichtbar.
- **Testkonstruktoren:** Bestehende direkte Instanziierungen von `PortfolioAnalysisReportService` benötigen einen kontrollierten `IFxRateService`-Fake.
- **Cache-Testdaten:** Cache-Tests müssen das neue DTO-Mitglied und die Schemaversion `10` berücksichtigen.
- **UI-Umfang:** Viele historische FX-Verwendungen können große Tabellen erzeugen; die UI kapselt sie in aufklappbaren Bereichen und begrenzt die gerenderte Anzahl, während das DTO vollständig bleibt.

## Umsetzungsreihenfolge

1. **Domänen- und Persistenzgrundlage für manuelle FX-Kurse**
   - Voraussetzungen: keine.
   - Beschreibung: `ManualCurrencyExchangeRate` inklusive Backup-DTO, DbSet, Entity-Konfiguration, ClearUserData und EF-Migration `AddManualCurrencyExchangeRates` anlegen.

2. **Anwendungsservice, API-Vertrag und Controller für manuelle FX-Kurse**
   - Voraussetzungen: Schritt 1.
   - Beschreibung: Shared-DTOs, `IManualCurrencyExchangeRateService`, Implementierung, DI-Registrierung, `ManualCurrencyExchangeRatesController`, API-Client-Operationen und Cache-Invalidierung nach Upsert umsetzen.

3. **FX-Qualitäts-DTOs und berechnungslokaler Resolver**
   - Voraussetzungen: Schritt 1 für die Entität; bestehende `IFxRateService`-Infrastruktur ist bereits vorhanden.
   - Beschreibung: `PortfolioFxQualityDto`, `PortfolioFxPositionQualityDto`, `PortfolioFxRateUsageDto` und `PortfolioFxRateResolver` inklusive Zwischenpufferung, Manual-Fallback und Usage-Protokoll implementieren.

4. **Depotbericht auf positionsweise EUR-Bewertung umstellen**
   - Voraussetzungen: Schritte 1 und 3.
   - Beschreibung: `PositionSnapshot`, Konstruktor, aktuelle Bewertung, historische Stichtagsbewertung, Performance, Depotentwicklung, Strukturaggregationen und Report-Zusammenbau einschließlich `FxQuality` ändern; Cache-Schemaversion auf `10` erhöhen.

5. **Backup/Restore manueller FX-Kurse**
   - Voraussetzungen: Schritt 1.
   - Beschreibung: Export, optionalen Import und Löschverhalten beim Restore abschließen.

6. **UI für Qualitätsmetadaten und manuelle Kurse**
   - Voraussetzungen: Schritte 2 und 4.
   - Beschreibung: ViewModel erweitern, Razor-Komponenten und Seitenintegration umsetzen, Styles und de/en/neutrale Ressourcen ergänzen.

7. **Unit- und Integrationstests**
   - Voraussetzungen: Schritte 1 bis 5.
   - Beschreibung: FX-Berechnung, Fallback/Qualität, fehlende Kurse, keine Doppelumrechnung, manuelle Persistenz, Backup/Restore, Cacheversion und bestehende Storno-Regressionen testen; bestehende Konstruktoren/Testdaten anpassen.

8. **E2E-Test für manuelle FX-Kurseingabe und Qualitätsanzeige**
   - Voraussetzungen: Schritt 6.
   - Beschreibung: Happy Path im Browser: Position ohne Referenzkurs erzeugt Unvollständigkeitsanzeige, manueller Kurs wird eingegeben, Bericht erscheint neu bewertet und manueller Kurs ist sichtbar.

9. **Dokumentation und Hilfe**
   - Voraussetzungen: Schritte 1 bis 8.
   - Beschreibung: Anwenderhilfe zur EUR-Bewertung, FX-Qualität und manuellen Kursen sowie Release-/Änderungsdokumentation gemäß Lifecycle ergänzen.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `GetPortfolioReport_ForeignCurrencyPosition_ConvertsCurrentMarketValueToEur` | `PortfolioAnalysisReportServiceTests` | 10 Anteile à 100 USD bei 1,25 USD/EUR ergeben 800 EUR. |
| `GetPortfolioReport_MixedCurrencies_MatchesIndependentPerPositionRecalculation` | `PortfolioAnalysisReportServiceTests` | EUR/USD/GBP/CHF-Gesamt- und Verteilungswerte entsprechen unabhängiger positionsweiser Nachrechnung. |
| `GetPortfolioReport_ForeignCurrencyPosition_DoesNotConvertTransactionAmountsAgain` | `PortfolioAnalysisReportServiceTests` | Investiertes Kapital, Cashflows und Dividenden aus `Posting.Amount` bleiben unveränderte EUR-Werte. |
| `GetPortfolioReport_HistoricalForeignCurrencyValue_UsesHistoricalFxRate` | `PortfolioAnalysisReportServiceTests_DepotDevelopment` | Historische Jahresendwerte werden positionsweise mit stichtagsbezogenem FX umgerechnet. |
| `GetPortfolioReport_FxFallbackRate_IsUsedAndReportedWithStaleness` | `PortfolioAnalysisReportServiceTests` | Älterer Ersatzkurs wird verwendet; Datum, Quelle und Staleness sind im DTO. |
| `GetPortfolioReport_MissingFxRate_ExcludesPositionAndMarksReportIncomplete` | `PortfolioAnalysisReportServiceTests` | Kein stiller 1:1-Fallback; Positionsausschluss und Unvollständigkeit sind sichtbar. |
| `ResolveAsync_CalledForRepeatedCurrencyDate_UsesCalculationLocalCache` | `PortfolioFxRateResolverTests` | Wiederholte Auflösung desselben `(Währung, Datum)` ruft `IFxRateService` nur einmal. |
| `ResolveAsync_FutureStoredFallback_IsRejectedAndManualRateUsed` | `PortfolioFxRateResolverTests` | Nur ältere/gleiche Kurse sind zulässig; manueller Fallback schließt die Lücke. |
| `UpsertAsync_NewRate_PersistsUserScopedRate` | `ManualCurrencyExchangeRateServiceTests` | Persistenz, Normalisierung und Benutzerbezug. |
| `UpsertAsync_ExistingRate_UpdatesInsteadOfDuplicating` | `ManualCurrencyExchangeRateServiceTests` | Upsert-Semantik je Benutzer/Währung/Datum. |
| `UpsertAsync_InvalidInput_Throws` | `ManualCurrencyExchangeRateServiceTests` | Validierung von EUR, Zukunftsdatum und nicht positivem Kurs. |
| `CreateAsync_Backup_ContainsManualCurrencyExchangeRatesSection` | `ManualCurrencyExchangeRateBackupRestoreTests` | Export der benutzerbezogenen manuellen Kurse. |
| `ImportAsync_RestoresManualRates_WithoutTouchingGlobalPool` | `ManualCurrencyExchangeRateBackupRestoreTests` | Restore und Trennung vom globalen Referenzpool. |
| `ImportAsync_PayloadWithoutManualRateSection_StillWorks` | `ManualCurrencyExchangeRateBackupRestoreTests` | Alte Backups bleiben lesbar. |
| `ManualFxRateScenario_ShouldSaveRateAndRefreshFxQuality` | `PortfolioAnalysisReportE2ETests` | Browser-Happy-Path für manuelle Eingabe, Cache-Erneuerung und sichtbare Qualität. |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `PortfolioAnalysisReportServiceTests` | Konstruktor erhält `IFxRateService`-Fake; EUR-Verhalten muss unverändert bleiben. |
| `PortfolioAnalysisReportServiceTests_DepotDevelopment` | Konstruktor erhält `IFxRateService`-Fake. |
| `PortfolioAnalysisReportServiceTests_Reversals` | Konstruktor erhält `IFxRateService`-Fake; Storno-Semantik darf sich nicht ändern. |
| `SecurityAnalysisConsistencyTests` | Konstruktor erhält `IFxRateService`-Fake. |
| `PortfolioAnalysisReportCacheServiceTests` | Neues DTO-Mitglied `FxQuality`; Schemaversion `10`; Versionsregressionstest anpassen. |
| `PortfolioAnalysisReportPageViewModelTests` | Zusätzliche API-Aufrufe für manuelle Kurse und neue ViewModel-Mitglieder berücksichtigen. |
| `EnumCoverageTests` | Keine neuen Enum-Mitglieder; voraussichtlich keine Anpassung. |

### E2E-Tests (Pflicht)

| Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium |
|----------|------------------------|-------------------------------|
| Manueller FX-Kurs wird für eine nicht bewertbare Fremdwährungsposition eingegeben; nach dem Speichern erscheint die Position EUR-bewertet und die manuelle Quelle/Qualität ist sichtbar. | `FinanceManager.Tests.E2E/Tests/Portfolio/PortfolioAnalysisReportE2ETests.cs` / `ManualFxRateScenario_ShouldSaveRateAndRefreshFxQuality` | Manuelle Kurseingabe, sichtbare Ergebnisqualität, keine stille 1:1-Bewertung, Cache-Erneuerung. |

Welche bestehenden E2E-Tests müssen angepasst werden?

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `PortfolioAnalysisReportE2ETests` | Neue Qualitäts-/FX-Paneele verändern die Seitenstruktur oberhalb der Kacheln; vorhandene Selektoren müssen weiterhin eindeutig bleiben. |

## Offene Punkte

Keine.
