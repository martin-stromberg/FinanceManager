# Code-Review — Schritt 6 (FX-/EUR-Depotanalyse, Issue #741)

Datum: 2026-12-31
Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-6-fx-eur-depotanalyse`
Geprüfter Stand: vollständiger, noch nicht committeter Arbeitsstand im Feature-Verzeichnis und in den unten genannten Produktiv-/Testdateien. Der Review erfolgte lifecycle-intern in-process nach dem Vorbild des freigegebenen Schritt-5-Vorgehens; zusätzlich wurden mehrere während Implementierung und Testtriage gefundene Defekte vor diesem Abschlussreview behoben und erneut verifiziert.

## Ergebnis

**Status:** Keine Befunde

## unbewiesen

- **Vollständige E2E-Suite:** Inzwischen abgeschlossen und in `test-results.md` eingeordnet: 368/370 grün; die zwei Fehler waren der überholte Hilfethema-Zähler aus Schritt 3 und sind nach reiner Testkorrektur fokussiert 5/5 grün. Produktivcode wurde nach dem Vollsuite-Lauf nicht mehr geändert.
- **Große Datenbestände und Providerlatenz:** Der FX-Resolver puffert berechnungslokal je `(Währung, Stichtag)` und vermeidet redundante Provideraufrufe. Ein Laufzeit-/Speicherbeleg für sehr große Depots oder langsame Provider ist nicht Teil der lokalen Suite. Die reale negative Providerantwort für die unbekannte Prüfwährung `XTS` wurde in der IIS-Browserabnahme beobachtet; positive/objektive Kursauflösung ist durch gespeicherte Kurse, Service- und Resolvertests abgedeckt.
- **Produktive Mehrbenutzer-/Mehrmandantenlast:** Besitzerfilter sind code- und testseitig geprüft, echte parallele Mehrbenutzerlast jedoch nicht.

## kaputt

- Keine offenen fachlichen oder Laufzeitdefekte gefunden.

## unbekannt

- Keine vertragsrelevanten offenen Unbekannten. Die bewusste fachliche Entscheidung, `Posting.Amount`-basierte Cashflows/Dividenden/Gebühren nicht erneut umzurechnen, folgt direkt der verbindlichen Anforderung und ist keine Implementierungslücke.

## Behobene Befunde aus Implementierung und Testtriage

Diese Punkte wurden vor Abschluss des Reviews behoben und sind daher keine offenen Befunde mehr:

| # | Früherer Befund | Korrektur | Nachweis |
|---|---|---|---|
| F1 | Die Razor-Komponente erbt bereits `ShouldRender` aus `ComponentBase`; ein eigener XML-Kommentar ohne `override`/`new` erzeugte CS0108 und damit einen Fehler im warnings-as-errors-Profil. | Der harmlose Kommentarblock wurde entfernt, statt die Basismethoden-Signatur zu verdecken (`PortfolioFxQualityNotice.razor`). | CS0108 im normalen Debug-Build nicht mehr vorhanden. |
| F2 | Die UI zeigte das FX-Kursalter zunächst nur implizit über das Datum, obwohl `StalenessDays` bereits im DTO vorhanden war. | Die Verwendungstabelle enthält jetzt die lokalisierte Spalte `PortfolioReport_FxQuality_Th_Staleness` (`PortfolioFxQualityNotice.razor:58`). | Resx-Parität 32/32/32; fokussierte Reviewsichtprüfung. |
| F3 | Der manuelle FX-E2E-Test wartete mit `WaitForResponseAsync` auf eine Browser-Antwort, obwohl Blazor Server den API-Client serverseitig aufruft; dadurch war der Test prinzipiell timeout-gefährdet. | Der Test klickt nur noch auf Speichern und assertiert die persistierte Tabellenzeile sowie die aktualisierte FX-Qualitätsanzeige (`PortfolioAnalysisReportE2ETests.cs:419`). | `inventory/test-results/e2e-focus/manual-fx-fixed.trx`: 1/1 grün. |
| F4 | Der neue FX-Qualitätsblock nutzt bewusst die vorhandenen Data-Quality-Basisklassen und erzeugte dadurch Strict-Mode-Verletzungen in den älteren Reversal-E2E-Selektoren. | Die Reversal-Selektoren schließen `.portfolio-fx-quality-notice` aus beziehungsweise nutzen `.First` (`PortfolioReversalReportPlaywrightTests.cs:155,164,445,447`). | `inventory/test-results/e2e-focus/reversal-focused.trx`: 2/2 grün. |
| F5 | Replace-Restore hatte zunächst keinen direkten Nachweis, dass alte manuelle Kurse mit den übrigen Benutzerdaten entfernt werden. | `ImportAsync_ReplaceExisting_ClearsPreviousManualRates` ergänzt (`ManualCurrencyExchangeRateBackupRestoreTests.cs`). | `inventory/test-results/unit-focus/manual-fx-backup.trx`: 5/5 grün. |
| F6 | Vollständig geschlossene Positionen benötigen keinen aktuellen FX-Kurs; ihre frühere Einbeziehung in die aktuelle FX-Vollständigkeit hätte Berichte unnötig als unvollständig markiert. | Geschlossene Positionen bleiben für historische Werte und Cashflows wirksam, erzeugen aber keine aktuelle Qualitätszeile und schließen sich nicht selbst aus (`PortfolioAnalysisReportService.cs:123-145`). | Reversal-/Depotentwicklungs- und Portfolio-Service-Tests grün. |
| F7 | Der manuelle FX-E2E testete fachliche Sichtbarkeit, aber noch nicht die für Panels geforderte geometrische Begrenzung. | Der Test assertiert jetzt für Formular und Tabellen-Viewport alle vier Kanten innerhalb `.portfolio-manual-fx-panel`; die Panel-Bounds werden nach dem durch die Tabelle wachsenden Panel neu gelesen (`PortfolioAnalysisReportE2ETests.cs`). | `inventory/test-results/e2e-focus/manualfx-geometry.trx`: 1/1 grün; zusätzlich reale IIS-Geometrieassertions 42/42 grün. |

## Selbst geprüfte Kerninvarianten (mit Fundstellen)

| Invariante | Fundstelle / Bewertung |
|---|---|
| Keine stille 1:1-Summierung | `PortfolioAnalysisReportService.cs:123-160` rechnet aktuelle Fremdwährungswerte ausschließlich mit aufgelöstem `RatePerEur` um; `:293-301` lässt historische Beiträge ohne verwendbaren Kurs aus und protokolliert die fehlende Verwendung über den Resolver. Ein impliziter Faktor 1 existiert nur für EUR. |
| Positionsweise Umrechnung vor Aggregation | `EvaluateCurrentPositionsAsync` erzeugt `CurrentEurMarketValue` je Position (`PortfolioAnalysisReportService.cs:123-160`); `BuildStructure` aggregiert diese vorberechneten EUR-Werte (`:363`). Historische Summen entstehen erst innerhalb `GetPortfolioValueOnDateAsync` nach der Einzelumrechnung (`:517-543`). |
| Stichtagsregel und nur ältere Ersatzkurse | `PortfolioFxRateResolver.cs:104` akzeptiert nur Kurse mit `rate.Date <= requestedDate`; zukünftige generische Lazy-Fill-Fallbacks werden verworfen. `ResolveManual` wählt den jüngsten manuellen Kurs nicht nach dem Stichtag (`:107-119`). |
| Berechnungslokales Caching und Qualitätsprotokoll | Der Resolver dedupliziert Ergebnisse und Nutzungszeilen je `(CurrencyCode, RequestedDate)` (`PortfolioFxRateResolver.cs:29-30,56-99`) und bleibt eine Instanz je Berichtsberechnung (`PortfolioAnalysisReportService.cs:80`). Es entsteht kein paralleler globaler Cache. |
| Vorrang objektiver Kurse vor manuellen Kursen | `ResolveAsync` fragt zuerst `IFxRateService`; `ResolveManual` wird nur im `else`-Pfad eines unbrauchbaren/fehlenden objektiven Kurses aufgerufen (`PortfolioFxRateResolver.cs:69-79`). |
| EUR-Identität ohne Qualitätsrauschen | EUR wird fest mit Faktor 1 bewertet (`PortfolioFxRateResolver.cs:66-69`) und nicht in die Nutzungsliste aufgenommen (`:92-95`). |
| Fehlende aktuelle Abdeckung schließt nur betroffene offene Positionen aus | Offene Positionen ohne Kurs erhalten `IsExcluded: true` (`PortfolioAnalysisReportService.cs:148-150`); geschlossene Positionen bleiben für historische Reihen wirksam und werden nicht als aktuelle Qualitätszeilen geführt (`:132-145`). Das ist fachlich präziser als eine pauschale währungsweite Entfernung. |
| Vollständigkeitsbewertung berücksichtigt auch historische Fehlstellen | `BuildFxQuality` kombiniert aktuelle Positionszeilen mit den deduplizierten historischen Resolver-Verwendungen und setzt `IsComplete` nur, wenn weder Positionen noch Verwendungen fehlen (`PortfolioAnalysisReportService.cs:168-195`). |
| Wertpapierkursdatum je Position sichtbar und maschinell vorhanden | `PositionSnapshot` enthält `CurrentPriceDate` (`PortfolioAnalysisReportService.cs:48-61`); `PortfolioFxPositionQualityDto` transportiert es, und die UI zeigt die Spalte (`PortfolioFxQualityNotice.razor:17,30`). |
| Keine Doppelumrechnung von Transaktionsbeträgen | `BuildCashflow` und die FIFO-/Dividenden-Pfade nutzen weiterhin die gespeicherten `Posting.Amount`-beträge ohne erneute FX-Umrechnung (`PortfolioAnalysisReportService.cs:633-674`). Das entspricht Anforderung 5. |
| Cacheinvalidierung durch Schemaversion | `PortfolioAnalysisReportCacheService.cs:25` setzt Schemaversion `10`; der exakte Versionsvergleich (`:51`) verhindert Auslieferung alter 1:1-summierter Cachestände. |
| Manuelle Kurse sind benutzerbezogen und getrennt vom globalen Pool | Die Entität trägt `OwnerUserId` (`ManualCurrencyExchangeRate.cs:40`); alle Service-Abfragen filtern auf den Aufrufer (`ManualCurrencyExchangeRateService.cs:30-34,44-45`); `ManualCurrencyExchangeRates` ist ein eigenes DbSet (`AppDbContext.cs:220`) und kein Eintrag in `CurrencyExchangeRates`. |
| Upsert-Semantik und Integrität | Der zusammengesetzte eindeutige Index `(OwnerUserId, CurrencyCode, Date)` steht in `AppDbContext.cs:805-812` und der generierten Migration; `UpsertAsync` aktualisiert denselben Schlüssel statt Duplikate zu erzeugen (`ManualCurrencyExchangeRateService.cs:39-57`). |
| Validierung manueller Kurse | Der Service lehnt nicht dreistellige ASCII-Codes, `EUR`, Zukunftsdaten und nicht positive Kurse ab (`ManualCurrencyExchangeRateService.cs:61-85`); das ViewModel validiert dieselben Kernbedingungen vor dem API-Aufruf (`PortfolioAnalysisReportPageViewModel.cs:244-255`). |
| Cacheinvalidierung nach manuellem Speichern | `ManualCurrencyExchangeRatesController.cs:63-72` persistiert zuerst und invalidiert danach den benutzereigenen Berichtscache; das ViewModel lädt anschließend Kurse und Bericht neu (`PortfolioAnalysisReportPageViewModel.cs:258-273`). |
| Backup-Vollständigkeit und Rückwärtskompatibilität | Export in `BackupService.cs:865-870,946`; optionaler `TryGetProperty`-Import in `SetupImportService.cs:1756-1804`. Die Sektion steht nicht in den required properties, alte Backups bleiben lesbar. |
| Restore-Korrektheit bei Duplikaten und Merge | Der Import normalisiert Währung/Datum, überspringt ungültige Zeilen, dedupliziert innerhalb der Datei nach dem letzten Eintrag und aktualisiert vorhandene Merge-Zeilen in place (`SetupImportService.cs:1763-1803`). |
| Benutzerlöschung berücksichtigt die neue Tabelle | `AppDbContext.cs:1295-1298` löscht manuelle FX-Kurse zusammen mit den übrigen benutzereigenen Finanzdaten. |
| Keine root-absoluten internen UI-Ziele | Scan der drei geänderten Razor-Dateien: 0 Treffer (`inventory/test-results/review/nonfunctional-scan.txt`). Die API-Client-Pfade sind relativ (`ApiClient.CurrencyExchangeRates.cs:17,32`). |
| Resx-Parität | 32 FX-spezifische Schlüssel in neutral/de/en mit identischer Schlüsselmenge (`inventory/test-results/review/nonfunctional-scan.txt`). |

## Widerlegte oder nicht als Defekt bestätigte Verdachtspunkte

- **„Manuelle Kurse könnten den globalen Referenzdatenpool verfälschen“:** widerlegt. Es gibt eine eigene Tabelle/Entität, und weder Service noch Controller noch Import schreiben in `CurrencyExchangeRates`. Der Backup-Test assertiert zusätzlich, dass ein bereits vorhandener globaler Kurs unverändert bleibt.
- **„Der Browser müsste die PUT-Antwort sehen“:** widerlegt als Produktivproblem. Blazor Server ruft den API-Client serverseitig; der alte E2E-Ansatz war testseitig falsch.
- **„Geschlossene Positionen ohne aktuellen Kurs müssen den ganzen Bericht unvollständig machen“:** nicht übernommen. Die Anforderung betrifft Positionen mit aktuell zu bewertendem Marktwert; historische Werte werden stichtagsbezogen separat aufgelöst und fehlende historische Kurse bleiben über `RateUsages` sichtbar.
- **„Vollständig fehlende historische Werte werden still ausgelassen“:** widerlegt im Vertragszusammenhang. Der numerische Beitrag wird zwar notwendigerweise ausgelassen, aber nicht still: Der Resolver erzeugt eine fehlende Verwendung, und `IsComplete` wird dadurch `false`.
- **„Der ApiClient bricht bei 400 mit einer generischen Exception ab“:** widerlegt. `CurrencyExchangeRates_UpsertManualAsync` behandelt 400 ausdrücklich, übernimmt die Serverfehlermeldung und gibt `null` zurück (`ApiClient.CurrencyExchangeRates.cs:32-42`).

## Testqualität

- `PortfolioFxRateResolverTests` prüft die zentralen Verhaltensweisen isoliert: EUR-Identität, Zurückweisung zukünftiger objektiver Kurse, manueller Fallback, Vorrang objektiver Kurse, Fehlstatus und berechnungslokale Deduplizierung.
- `PortfolioAnalysisReportServiceTests` enthält den verbindlichen Rechenfall (10 × 100 USD bei 1,25 USD/EUR = 800 EUR), gemischte Währungen mit unabhängiger Nachrechnung, nicht erneut umgerechnete Transaktionsbeträge, historische Stichtage und Fehl-/Fallbackfälle.
- `ManualCurrencyExchangeRateServiceTests` deckt Normalisierung, Owner-Scoping, Upsert statt Duplikat und Validierung ab.
- `ManualCurrencyExchangeRateBackupRestoreTests` deckt Export-Ownerfilter, alte Backups, ungültige/duplizierte Importzeilen, globale Pooltrennung und Replace-Restore ab.
- Die ViewModel-Tests prüfen clientseitige Validierung, erfolgreiche Upsert-/Reload-Folge und Eingabe-Normalisierung.
- Die E2E-Fokustests prüfen die tatsächliche Benutzerinteraktion der manuellen Kurseingabe und die bestehende Reversal-Qualitätsanzeige im Browser. Sie sind keine Implementierungsspiegel: Sie assertieren sichtbare Tabellen- und Hinweisinhalte.

## Nichtfunktionale Prüfungen

- `git diff --check`: Exit 0, keine Whitespace-/Konfliktmarkerfehler.
- Root-Link-/Resx-/BOM-Scan: `inventory/test-results/review/nonfunctional-scan.txt`, alle Prüfungen PASS; `SetupImportService.cs` beginnt weiterhin mit BOM.
- Neue EF-Migration wurde per EF erzeugt und nicht manuell geschrieben (`20261231171354_AddManualCurrencyExchangeRates.cs`); eindeutiger zusammengesetzter Index vorhanden.
- Keine neue Enum-Mitglieder; kein Enum-Coverage-Eingriff erforderlich.
- Keine neue Lösch-/Storno-/Archivierungsaktion in der UI. Der Upsert manueller Kurse ist korrigierbar und nicht irreversibel; eine zentrale Bestätigung ist daher nicht erforderlich.
- Keine neuen root-absoluten internen Links, keine neuen Secrets, keine neue externe Abhängigkeit.

## Selbst ausgeführte Nachweise

| Befehl / Nachweis | Ergebnis |
|---|---|
| Lesen der produktiven Kernpfade (`PortfolioAnalysisReportService`, `PortfolioFxRateResolver`, manuelle FX-Service-/Controller-/Backup-/Importpfade, DTOs, Razor/ViewModel/ApiClient) | keine offenen Defekte |
| `git diff --check` | Exit 0 |
| Python-Scan auf root-absolute interne Ziele in den drei geänderten Razor-Dateien | 0 Treffer |
| Python-Vergleich der FX-resx-Schlüssel in `Pages.resx`, `Pages.de.resx`, `Pages.en.resx` | 32/32/32, identische Schlüsselmenge |
| XML-Auslesen `inventory/test-results/final/final-unit.trx` | 4337/4337 grün |
| XML-Auslesen `inventory/test-results/final/final-integration.trx` | 308/308 grün |
| XML-Auslesen `inventory/test-results/unit-focus/manual-fx-backup.trx` | 5/5 grün |
| XML-Auslesen `inventory/test-results/e2e-focus/manualfx-finalbinary.trx` | 1/1 grün |
| XML-Auslesen `inventory/test-results/e2e-focus/manualfx-geometry.trx` | 1/1 grün |
| XML-Auslesen `inventory/test-results/e2e-focus/reversal-focused.trx` | 2/2 grün |
| XML-Auslesen `inventory/test-results/e2e-focus/help-focused.trx` | 5/5 grün |
| XML-Auslesen `inventory/test-results/e2e-final2/final-e2e.trx` | 368/370 grün; beide Fehler ausschließlich überholter HelpHub-Zähler, nach reiner Testkorrektur fokussiert 5/5 grün |
| Reale IIS-Browserabnahme `inventory/test-results/fx-ui-acceptance.log` | 42/42 Assertions grün, keine Browser-Konsolenfehler |

## Abschlussprüfung des endgültigen Diffs

Nach den letzten Test-/Dokumentationskorrekturen wurde der endgültige Arbeitsstand erneut strukturell geprüft:

- `git diff --check`: Exit 0.
- Keine `*.csproj`-, `package.json`-, Lockfile-, `NuGet.config`- oder `external/`-Änderung; Lizenzlage unverändert (`license-check.md`).
- Neue und geänderte Produktdateien folgen den in AGENTS.md festgelegten Zielorten: Domain/Application/Infrastructure/Shared/Web jeweils im Fachbereich `Securities` oder `Portfolio`; Migration ausschließlich unter `Infrastructure/Migrations/`; neue Tests unter den zugeordneten Testprojekt-Bereichen. Es wurde keine neue Strukturausnahme eingeführt.
- Die drei geänderten beziehungsweise neuen Razor-Dateien bleiben frei von root-absoluten internen Zielen; API-Pfade im Shared-Client sind relativ.
- Die drei FX-Screenshots liegen unter `Docs/screenshots/`; die Nachweiskette liegt im Feature-Verzeichnis. Das Feature-Verzeichnis wird entsprechend der Meta-Projekt-Praxis der Schritte 3 bis 5 committed und nicht gelöscht.
- Nach dem abgeschlossenen E2E-Vollsuite-Lauf wurde kein Produktivcode geändert. Spätere Änderungen betrafen nur Testerwartungen/Assertions (`HelpPagePlaywrightTests`, Panel-Geometrieassertion) sowie Review-/Testdokumentation.

## Geprüfte Dateien

Produktivcode und Verträge:
- `FinanceManager.Application/Securities/IManualCurrencyExchangeRateService.cs`
- `FinanceManager.Domain/Securities/ManualCurrencyExchangeRate.cs`
- `FinanceManager.Infrastructure/AppDbContext.cs`
- `FinanceManager.Infrastructure/Backups/BackupService.cs`
- `FinanceManager.Infrastructure/Migrations/20261231171354_AddManualCurrencyExchangeRates.cs`
- `FinanceManager.Infrastructure/Migrations/AppDbContextModelSnapshot.cs`
- `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportCacheService.cs`
- `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportService.cs`
- `FinanceManager.Infrastructure/Portfolio/PortfolioFxRateResolver.cs`
- `FinanceManager.Infrastructure/Securities/ManualCurrencyExchangeRateService.cs`
- `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs`
- `FinanceManager.Infrastructure/Setup/SetupImportService.cs`
- `FinanceManager.Shared/ApiClient.CurrencyExchangeRates.cs`
- `FinanceManager.Shared/Dtos/Portfolio/PortfolioAnalysisReportDto.cs`
- `FinanceManager.Shared/Dtos/Portfolio/PortfolioFxPositionQualityDto.cs`
- `FinanceManager.Shared/Dtos/Portfolio/PortfolioFxQualityDto.cs`
- `FinanceManager.Shared/Dtos/Portfolio/PortfolioFxRateUsageDto.cs`
- `FinanceManager.Shared/Dtos/Securities/ManualCurrencyExchangeRateDto.cs`
- `FinanceManager.Shared/Dtos/Securities/ManualCurrencyExchangeRateRequest.cs`
- `FinanceManager.Shared/IApiClient.cs`
- `FinanceManager.Web/Components/Pages/Portfolio/PortfolioAnalysisReportPage.razor`
- `FinanceManager.Web/Components/Pages/Portfolio/PortfolioFxQualityNotice.razor`
- `FinanceManager.Web/Components/Pages/Portfolio/PortfolioManualFxRatesPanel.razor`
- `FinanceManager.Web/Controllers/ManualCurrencyExchangeRatesController.cs`
- `FinanceManager.Web/Resources/Pages.resx`
- `FinanceManager.Web/Resources/Pages.de.resx`
- `FinanceManager.Web/Resources/Pages.en.resx`
- `FinanceManager.Web/ViewModels/Portfolio/PortfolioAnalysisReportPageViewModel.cs`
- `FinanceManager.Web/wwwroot/css/app.PortfolioReport.css`
- `FinanceManager.Web/wwwroot/css/theme.Dark.PortfolioReport.css`

Tests:
- `FinanceManager.Tests/Infrastructure/ManualCurrencyExchangeRateBackupRestoreTests.cs`
- `FinanceManager.Tests/Infrastructure/Portfolio/PortfolioFxRateResolverTests.cs`
- `FinanceManager.Tests/Infrastructure/Securities/ManualCurrencyExchangeRateServiceTests.cs`
- `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests.cs`
- `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests_DepotDevelopment.cs`
- `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportCacheServiceTests.cs`
- `FinanceManager.Tests/Web/ViewModels/Portfolio/PortfolioAnalysisReportPageViewModelTests.cs`
- `FinanceManager.Tests.E2E/Tests/Portfolio/PortfolioAnalysisReportE2ETests.cs`
- `FinanceManager.Tests.E2E/Tests/Portfolio/PortfolioReversalReportPlaywrightTests.cs`

## Abschlussbewertung

Die Implementierung hält die zentralen FX-Invarianten ein: positionsweise Umrechnung vor Aggregation, keine stille 1:1-Annahme, keine Zukunftskurse als Ersatz, Transparenz über Kursdatum/Quelle/Alter/manuelle Herkunft, benutzerbezogene manuelle Kurse ohne globale Datenverfälschung, Backup-/Restore-Fähigkeit und Cache-Versionsinvalidierung. Die gefundenen Defekte wurden behoben und durch fokussierte Tests belegt. Es verbleiben keine offenen Codebefunde.
