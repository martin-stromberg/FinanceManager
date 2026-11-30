# Bestandsaufnahme: UX der Bankkontodetailansicht (Issue #620, Korrekturrunde)

Bestandsaufnahme zur Design-Korrekturanforderung für die Bankkonto-Karte (Requirement `requirement.md`, Designvorlage aus Issue #620). Analysiert wurde der auf diesem Branch bereits implementierte Stand aus Runde 1 (PR #633) — die Karteninfrastruktur (`CardRecord`/`CardRow`/`CardField`), InfoBoxes, das MultiSeries-Balkendiagramm und der Server-Split-Aggregationsendpunkt — gegen die neue Designvorgabe.

## Zusammenfassung

- Die gesamte Karten-Infrastruktur existiert bereits: `CardRecord` trägt `Rows` (Zeilen à 1–2 `CardField`), `CardField` besitzt `Icon` und `InfoText`, `GenericCardPage.razor` rendert das Zeilenlayout und `CardPage.razor` liefert das `.card-layout`-Flex-Layout (Hauptbereich `flex:2` + Seitenspalte `flex:1` für InfoBoxes). Acht Felder in vier Zeilen werden von `BankAccountCardViewModel.BuildCardRecordsAsync` gebaut.
- **Abweichung zur Vorgabe:** Icons stehen aktuell in der Label-Zeile (`.card-cell-label`), nicht im Eingabefeld; das Kontaktfeld hat noch kein `InfoText` aus `Contact.Description`; das Saldo-Feld (`Balance`) ist noch Teil des Master-Panels und soll entfallen; die Kennzahlen-InfoBox rendert weiterhin `<h5>`-Titel, Standardwertgröße (1,25 rem) und helle Key-Value-Liste (Vorgabe: titellos, größerer Hauptwert, dunkler Container); das Chart zeigt den bisherigen MultiSeries-Ist-Stand statt 12 Monate als vorzeichengefärbte SingleSeries; `chart-totals` ist eine Inline-Zeile statt eigenständiger Panels; das Symbol ist nicht zentriert (64px, `width:fit-content`).
- `ChartDataKind.MultiSeries` bleibt definiert und wird weiterhin von `AggregateBarChartViewModel` + `AggregateSplitSeriesDto`-Endpunkt (`api/accounts/{id}/aggregates/split`) genutzt — es darf für die neue Vorgabe nicht auf der Bankkonto-Karte verwendet werden, muss aber für andere Verbraucher (`ContactCardViewModel`, `SavingsPlanCardViewModel`, `SecurityCardViewModel`, `HomeKpiGrid` via `api/*/aggregates` SingleSeries) kompatibel bleiben.
- Serverseitig existiert `IPostingTimeSeriesService.GetMonthlySplitAsync` (UTC-Monatsgruppierung über `BookingDate`, Einnahmen ≥ 0 / Ausgaben ≤ 0, Vormonat + YTD + `Year`) sowie der Jahres-Aggregatpfad — die benötigten 12-Monats-Werte des laufenden Jahres können aus den vorhandenen Aggregationen bedient werden.
- Sondermechaniken aus Runde 1 sind vollständig dokumentiert: `StandardSymbolCatalog` (6 feste GUIDs → `wwwroot/icons/symbols/*.svg`, anonym ladbar dank Download-Short-Circuit in `AttachmentsController.DownloadAsync`), regel-gebundene Kontotypen (`RuleBoundAccountTypes` = nur `CreditCard`, Bestätigungszwang `ConfirmRuleBoundTypeChange` → HTTP 400 `Err_AccountTypeChangeRequiresConfirmation`) und 29 neue `Pages`-resx-Keys.
- Offener Punkt der Anforderung: Für den Januar soll der Chart den Vorjahres-Januar zeigen — dies ist in `requirement.md` als offene Frage markiert, im Code noch nicht umgesetzt.

## Test-Ausgangszustand

- Unit-Suite `FinanceManager.Tests`: **2792/2792 bestanden** (0 Fehlschläge)
- Integration-Suite `FinanceManager.Tests.Integration`: **202/202 bestanden** (0 Fehlschläge)
- E2E-Suite `FinanceManager.Tests.E2E` (Playwright/Chromium, reale App-Instanz): **247/247 bestanden** (0 Fehlschläge, Dauer 24m 11s)
- Gesamt: **3241/3241 Tests grün**, 0 Fehlschläge, 0 übersprungen.
- Nachweise (TRX/Log) unter `inventory/test-results/`.

Nachgewiesene bestehende Fehlschläge: keine. Details und kompletter Nachweis: [Tests](inventory/tests.md).

## Details

- [Datenmodell / Datenverträge](inventory/models.md)
- [Logik / Methoden](inventory/logic.md)
- [Enums](inventory/enums.md)
- [Interfaces](inventory/interfaces.md)
- [Tests und Test-Ausgangszustand](inventory/tests.md)
- [Design-Abgleich (Ist vs. Vorgabe)](inventory/design-check.md)
