← [Zurück zur Übersicht](index.md)

# Konten und Buchungen — Technischer Ablauf: Bankkonto-Detailansicht

## Übersicht

Die Bankkonto-Karte (`card/accounts/{id}`, `BankAccountCardViewModel`) nutzt die erweiterte generische Karteninfrastruktur: `CardRecord.Rows` strukturiert das Stammdatenpanel (Feld-Icons als Leading-Icons innerhalb der Eingabefeld-Box), `BaseCardViewModel.InfoBoxes` trägt die typisierten Info-Boxen — die titellose Kennzahl-Box (`KeyValueInfoBox` mit `TitleResourceKey = string.Empty`) und „Symbol" (`SymbolInfoBox`, zentriert) —, und der `AggregateBarChartViewModel` läuft im `ChartDataKind.SingleSeriesFromSplit`-Modus gegen den Split-Aggregat-Endpunkt (zwölf-Monats-Jahresfenster mit Netto-Balken, Panel-Darstellung, Summen-Kacheln, mobile Balkenausdünnung ohne Scrollbalken). Hinzu kommt der änderbare `AccountType` mit UI-Sicherheitsabfrage und serverseitigem Guard. Alle Erweiterungen sind opt-in — die übrigen Karten-ViewModels bleiben auf dem `SingleSeries`-/Flachlayout-Vertrag; `MultiSeries` bleibt im Vertrag, wird derzeit aber nicht verwendet.

## Ablauf

### 1. Anzeige der Kontodetailseite

`CardPage` löst die Route über den `CardViewModelResolver` zu `BankAccountCardViewModel` auf und ruft `LoadAsync(id)`.

Beteiligte Komponenten:
- `BankAccountCardViewModel.LoadAsync` — lädt das Konto (`IApiClient.GetAccountAsync`), die Kontierungsregeln (`LoadPostingRulesAsync`) und fehlertolerant die Split-Aggregate (`IApiClient.Accounts_GetAggregateSplitAsync`); bei `Guid.Empty` (Neuanlage) wird ein Platzhalter-`AccountDto` ohne Info-Boxen aufgebaut.
- `BankAccountCardViewModel.BuildInfoBoxes` — befüllt `InfoBoxes`: `KeyValueInfoBox` mit leerem `TitleResourceKey` (titellos; Hauptwert `Account.CurrentBalance`, `InfoText` mit Monatsdelta, `Entries` mit den Monatsnettowerten) und — nur bei `Id != Guid.Empty` — die `SymbolInfoBox` mit `SymbolAttachmentId` und den Callbacks `OnViewRequested`/`OnUploadAsync`/`OnUploadFailedAsync`/`OnChooseStandardRequested`.
- `BankAccountCardViewModel.BuildCardRecordsAsync` — liefert `CardRecord` mit flacher `Fields`-Liste **und** `Rows` (sieben Felder in fünf Zeilen: `[Name, Typ]`, `[IBAN]`, `[Bankkontakt]`, `[Sparplanangabe]`, `[Wertpapierabwicklung, Sammelkonto]`; kein Saldo-Feld — der Saldo lebt ausschließlich in der Kennzahl-Box). `CardField.Icon` = Sprite-Id, `CardField.InfoText` = Zusatztext/Resource-Key: `Card_FieldInfo_AccountType_RuleBound` bei regelgebundenem Typ, `Contact.Description` als Rohtext am Bankkontakt-Feld (nur `Name` und `Description` des Kontakts werden ausgewertet). Ein Pending-Wert auf einen anderen Kontakt setzt den `InfoText` auf `null` (stillSameContact-Regel gegen `_loadedBankContactName`/`_loadedBankContactDescription`, in `BuildCardRecordsAsync`, `ValidateFieldValue` und `ValidateLookupField`).
- `CardPage.razor` — Flex-Container: `GenericCardPage` (Hauptspalte) + `CardInfoBoxes` (Seitenspalte nur bei `InfoBoxes.Count > 0`); `flex-wrap` bricht die Seitenspalte auf schmalen Viewports unter das Panel.
- `GenericCardPage.razor` — rendert `CardRecord.Rows` (1–2 Zellen je Zeile; `.card-cell-label` = Label-Text ohne Icon; `.card-cell-value` umschließt `RenderEditableField` in `.card-field-wrap` mit `svg.card-field-icon` vor `.card-field-control`, danach `InfoText`); bei `Rows == null` unverändert die `<table>` über `Fields`. Styling von `.card-field-wrap` in `app.css` (Rahmen/Hintergrund der Feld-Box, Descendant-Reset der enthaltenen `input`/`select`, Fokus-Ring via `:focus-within`).
- `CardInfoBoxes.razor` — generischer `Kind`-Switch über `CardInfoBox` (`KeyValue`/`Symbol`); der `<h5>`-Titel wird nur bei nicht-leerem `TitleResourceKey` gerendert, der Hauptwert läuft mit 1.6 rem, `.card-infobox-entries` trägt den dunklen Eintragsblock (`--bg-alt`), das Symbol ist zentriert (`margin:0 auto`); hostet das Symbol-Kontextmenü inkl. `InputFile` (10-MB-Clientlimit).

### 2. Diagramm-Datenbeschaffung (Split-Endpunkt, Jahresfenster)

`BankAccountCardViewModel.ChartViewModel` erzeugt einen `AggregateBarChartViewModel` auf `api/accounts/{id}/aggregates/split` mit `DataKind = SingleSeriesFromSplit`, `HideIntervalSelector = true`, `take = 36`, `RenderAsPanel = true`, `TitleIcon = "chart"`, `ThinBarsOnNarrow = true`, `TotalIconSymbols = ["download", "upload"]` und den Farben `PositiveColor = #34d399` / `NegativeColor = #f87171`.

- `AggregateBarChartViewModel.LoadAsync` — ruft `GET {endpoint}?period=Month&take=36` und verzweigt bei `DataKind == SingleSeriesFromSplit` in `LoadSingleSeriesFromSplitAsync`.
- `AggregateBarChartViewModel.LoadSingleSeriesFromSplitAsync` — deserialisiert `AggregateSplitSeriesDto` und bildet ein festes Zwölf-Monats-Kalenderjahr-Fenster: Referenzdatum aus der Zeit-Seam `UtcNowProvider()` (Default `DateTime.UtcNow`, für Tests ersetzbar); `referenceYear = now.Year`, bei `now.Month == 1` das Vorjahr. Pro Monat ein `TimeSeriesPoint` mit `Amount = Income + Expense` (Netto; fehlende/zukünftige Monate = 0), `Amounts = null` (Einzelbalken-Rendering), `ShortLabel` = abgekürzter Monatsname (Januar mit Jahreskürzel ` yy`), `LongText` = Tooltip mit Datum und beiden Einzelwerten. `Legend` bleibt `null` — keine Legende.
- `Totals` — zwei `ChartTotalItem`s: Titel aus `TotalTitleResourceKeys` (`Chart_Total_YearIncome`/`Chart_Total_YearExpense`) mit `{0}` = `referenceYear`, `Value` = Σ der zwölf Fenster-Monate (Einnahmen/Ausgaben), `ValueTone` Positive/Negative, `IconSymbol` aus `TotalIconSymbols`. `InfoText` = prozentuale Veränderung gegen das Vorjahr (Format `TotalInfoResourceKey`, Default `Chart_Total_Info_VsPriorYear`), berechnet aus den zwölf Monaten vor dem Fenster in derselben Response; `null` — und damit kein `.total-info`-Element — bei fehlenden Vorjahrespunkten oder Vorjahressumme `0` (kein Prozentwert auf Basis 0).
- `PostingsController.GetAccountAggregateSplit` — `GET api/accounts/{accountId:guid}/aggregates/split` (`take` Default 36, Clamp 1–200; `maxYearsBack` Clamp 1–10) → `IPostingTimeSeriesService.GetMonthlySplitAsync`; `404` bei Fremdbesitz.
- `PostingTimeSeriesService.GetMonthlySplitAsync` — Besitzerprüfung (`IsOwnedAsync`), dann `GroupByMonth` auf `_db.Postings` (`Kind`, `AccountId`), gruppiert nach `BookingDate`-UTC-Monat: `Income = Σ Amount > 0`, `Expense = Σ Amount < 0`; die `take` jüngsten Monate aufsteigend plus Summen des laufenden/vorangegangenen UTC-Kalendermonats und YTD des laufenden Kalenderjahres (Fenster bis `DateTime.UtcNow`; `PreviousMonth*` = `null` ohne Vormonatsdaten). `take = 36` deckt Fenster- und Vorjahresmonate ab.
- `AggregateBarChart.razor` — im Panel-Modus (`RenderAsPanel`) umschließt `.chart-panel` den Inhalt mit `.chart-panel-header` (`svg`-Icon `icons/sprite.svg#{TitleIcon}` + `h4.chart-title`). Einzelbalken (`Amounts == null`) rendern je Vorzeichen in `.bar-row pos`/`neg` ober-/unterhalb der Nulllinie; Tooltip aus `LongText`, Achsenlabel aus `ShortLabel`. `.chart-totals` liegt unterhalb des Panels; jeder `.chart-total` ist eine eigene Karte mit `.total-icon` (falls `IconSymbol`) + `.total-body` (`.total-title`, `.total-value`, optional `.total-info`). Bei `ThinBarsOnNarrow` trägt der Wrapper die Klasse `thin-bars`, der Track rendert ohne `.bars-scroll`/`min-width` in `.bars-track-outer`, und `@container`-Stufen in `app.AggregateBarChart.css` blenden `.bar-cell`-/`.lbl`-Positionen aus (< 30 rem jede zweite außer der letzten → sieben Monate, < 18 rem jede dritte plus letzte → vier Monate); Charts ohne Opt-in behalten `.bars-scroll` + `GetBarTrackMinWidth()` als horizontalen Scroll-Fallback. `HomeKpiGrid.razor` setzt `ThinBarsOnNarrow = true` auf seinen drei `AggregateBarChartViewModel`-Instanzen (bewusste Änderung: Ausdünnung statt Scrollbalken).

### 3. Kontotyp-Wechsel an einem Bestandskonto

1. Nutzer ändert das Feld `Card_Caption_Account_Type` → `ValidateFieldValue` merkt den Pending-Wert und setzt `InfoText` live (regelgebunden ja/nein).
2. `SavePendingAsync` → `BuildDto` parst den effektiven Typ über `TryParseAccountType` (Enum-Name oder lokalisierte Bezeichnung `EnumType_AccountType_*`).
3. Nur bei geändertem Typ **und** `RuleBoundAccountTypes.IsRuleBound(alt) || IsRuleBound(neu)`: `IConfirmationService.ConfirmAsync` mit `Confirmation_AccountTypeChange_Title` und richtungsabhängiger Message (`_ToRuleBound_Message`/`_FromRuleBound_Message`), `ConfirmationSeverity.Warning`, `MessageArgs` = lokalisierte Typnamen. Abbruch → Rücksprung ohne API-Call (Pending-Werte bleiben erhalten).
4. Bestätigt → `AccountUpdateRequest(..., Type, ..., ConfirmRuleBoundTypeChange: true)` → `PUT api/accounts/{id}` → `AccountsController.UpdateAsync` → `IAccountService.UpdateAsync` → Guard → `Account.SetType(type)` → `SaveChangesAsync`.
5. `RuleBoundAccountTypes` (`FinanceManager.Shared/Dtos/Accounts/`) ist die zentrale Menge regelgebundener Typen (aktuell `{ CreditCard }`) — gemeinsame Quelle für UI-Abfrage, Server-Guard und MCP-Schematext.

```mermaid
flowchart TD
    A[Typ geändert + Speichern] --> B{Typ != gespeicherter Typ?}
    B -- Nein --> C[Update ohne Flag]
    B -- Ja --> D{Quell- oder Zieltyp regelgebunden?}
    D -- Nein --> C
    D -- Ja --> E[ConfirmAsync: Sicherheitsabfrage]
    E -- Abbrechen --> F[Abbruch, Pending-Werte bleiben]
    E -- Bestätigen --> G[PUT mit ConfirmRuleBoundTypeChange=true]
    C --> H[AccountService.UpdateAsync]
    G --> H
    H --> I{Regelbeteiligung und kein Flag?}
    I -- Ja --> J[InvalidOperationException → HTTP 400 Err_AccountTypeChangeRequiresConfirmation]
    I -- Nein --> K[Account.SetType + SaveChanges]
```

### 4. Symbol-Infobox: Kontextmenü-Aktionen

1. Klick auf das Symbolbild (oder den Sprite-Platzhalter `PlaceholderSymbol = "image"`) → `CardInfoBoxes` öffnet das Popover-Menü; Sichtbarkeit der Einträge über `ShowView`/`AllowUpload`/`AllowStandard`.
2. „Anzeigen" → `OnViewRequested` → `RaiseUiActionRequested("ViewSymbol", UiOverlaySpec)` → `OverlayHost` rendert `SymbolPreviewPanel.razor` (große Ansicht über `api/attachments/{id}/download`).
3. „Bild hochladen" → `InputFile` → `OnUploadAsync` → `ValidateSymbolAsync` (bestehender `ISymbolAssignableCard`-Fluss: `Attachments_UploadFileAsync` mit `AttachmentRole.Symbol` → `AssignNewSymbolAsync` → `SetAccountSymbolAsync`/`ClearAccountSymbolAsync` → `InitializeAsync`).
4. „Standardbild wählen" → `OnChooseStandardRequested` → `UiOverlaySpec` für `StandardSymbolPickerPanel.razor` (Raster aus `StandardSymbolCatalog.Entries`) → `OnPickAsync` → `AssignNewSymbolAsync(katalogGuid)` → `SetAccountSymbolAsync` speichert die Katalog-GUID als `SymbolAttachmentId`.
5. `AttachmentsController.DownloadAsync` prüft vor jeder Benutzer-/Token-Logik `StandardSymbolCatalog.TryGetEntry(id)` und liefert bei Katalog-IDs die statische Datei aus `IWebHostEnvironment.WebRootPath` (`PhysicalFile`, Content-Type aus der Dateiendung) — anonym, ohne Attachment-Datensatz.

### 5. MCP-Pfad (`fm_accounts_manage`, Operation `update`)

`FmAccountsManageHandler.UpdateAsync` liest `accountType` (optional, Default = gespeicherter Typ) und `confirmAccountTypeChange` (Default `false`). Ändert sich der Typ, wird zusätzlich das Schreibrecht des **Ziel**-Scopes geprüft (`RequireRecordWritableAsync` mit `McpRecordContext.AccountTypeValue = neuer Typ`). Der Handler reicht Typ und Flag an `IAccountService.UpdateAsync`; die Änderung landet als `AccountType`-Eintrag in der `McpAuditFieldChange`-Liste. Eine abgelehnte Regeländerung (`InvalidOperationException`) wird als `Err_Mcp_InvalidArguments` beantwortet.

## Fehlerbehandlung

| Fehlerfall | Behandlung |
|------------|------------|
| Typwechsel mit Regelbeteiligung ohne Bestätigungsflag | `AccountService.UpdateAsync` wirft `InvalidOperationException(RuleBoundAccountTypes.TypeChangeRequiresConfirmationErrorCode)` → `AccountsController` mappt auf HTTP 400 `{ error = "Err_AccountTypeChangeRequiresConfirmation" }`; MCP → `Err_Mcp_InvalidArguments` |
| `type` mit undefiniertem Enum-Wert | `ArgumentException("Unknown account type")` → HTTP 400 `Err_Invalid_type` |
| `type = null` im Update-Request | gespeicherter Typ bleibt unverändert (kein Reset auf den Enum-Default) |
| Split-Endpunkt nicht erreichbar/Fremdkonto | `GetMonthlySplitAsync` → `null` → HTTP 404; der ViewModel-Aufruf ist fehlertolerant — die Kennzahlen-Box zeigt definierte Leerzustände („–" / „Keine Vergleichsdaten") statt falscher Werte |
| Vormonat ohne Daten oder Summe 0 | `PreviousMonth*` = `null` → kein Vergleichstext; Vormonatsbetrag 0 → Differenz ohne Prozentangabe (keine Division durch 0) |
| Symbol-Upload scheitert (Größe, Content-Policy, Netzwerk) | `OnUploadFailedAsync` bzw. Fehler aus `ValidateSymbolAsync` → `SetError("Err_Symbol_UploadFailed", …)` auf der Karten-Fehlerzeile; `AssignNewSymbolAsync`-Fehler → `Err_Symbol_AssignFailed` |
| Bestätigungsdialoge in den Einstellungen deaktiviert | `ConfirmAsync` liefert sofort `true`; das Flag wird trotzdem gesetzt — die serverseitige Regel bleibt erfüllt |
