← [Zurück zur Übersicht](index.md)

# Konten und Buchungen — Technischer Ablauf: Bankkonto-Detailansicht

## Übersicht

Die Bankkonto-Karte (`card/accounts/{id}`, `BankAccountCardViewModel`) nutzt die erweiterte generische Karteninfrastruktur: `CardRecord.Rows` strukturiert das Stammdatenpanel, `BaseCardViewModel.InfoBoxes` trägt die typisierten Info-Boxen „Kennzahlen" (`KeyValueInfoBox`) und „Symbol" (`SymbolInfoBox`), und der `AggregateBarChartViewModel` läuft im `ChartDataKind.MultiSeries`-Modus gegen den Split-Aggregat-Endpunkt. Hinzu kommt der änderbare `AccountType` mit UI-Sicherheitsabfrage und serverseitigem Guard. Alle Erweiterungen sind opt-in — die übrigen Karten-ViewModels und `HomeKpiGrid` bleiben auf dem `SingleSeries`-/Flachlayout-Vertrag.

## Ablauf

### 1. Anzeige der Kontodetailseite

`CardPage` löst die Route über den `CardViewModelResolver` zu `BankAccountCardViewModel` auf und ruft `LoadAsync(id)`.

Beteiligte Komponenten:
- `BankAccountCardViewModel.LoadAsync` — lädt das Konto (`IApiClient.GetAccountAsync`), die Kontierungsregeln (`LoadPostingRulesAsync`) und fehlertolerant die Split-Aggregate (`IApiClient.Accounts_GetAggregateSplitAsync`); bei `Guid.Empty` (Neuanlage) wird ein Platzhalter-`AccountDto` ohne Info-Boxen aufgebaut.
- `BankAccountCardViewModel.BuildInfoBoxes` — befüllt `InfoBoxes`: `KeyValueInfoBox` (Hauptwert `Account.CurrentBalance`, `InfoText` mit Monatsdelta, `Entries` mit den Monatsnettowerten) und — nur bei `Id != Guid.Empty` — die `SymbolInfoBox` mit `SymbolAttachmentId` und den Callbacks `OnViewRequested`/`OnUploadAsync`/`OnUploadFailedAsync`/`OnChooseStandardRequested`.
- `BankAccountCardViewModel.BuildCardRecordsAsync` — liefert `CardRecord` mit flacher `Fields`-Liste **und** `Rows` (vier Zeilen à zwei `CardField`-Referenzen; `CardField.Icon` = Sprite-Id, `CardField.InfoText` = Zusatztext/Resource-Key, u. a. `Card_FieldInfo_AccountType_RuleBound` bei regelgebundenem Typ).
- `CardPage.razor` — Flex-Container: `GenericCardPage` (Hauptspalte) + `CardInfoBoxes` (Seitenspalte nur bei `InfoBoxes.Count > 0`); `flex-wrap` bricht die Seitenspalte auf schmalen Viewports unter das Panel.
- `GenericCardPage.razor` — rendert `CardRecord.Rows` (1–2 Zellen je Zeile; Zelle = Icon-`<use>` + Label + `RenderEditableField` + `InfoText`); bei `Rows == null` unverändert die `<table>` über `Fields`.
- `CardInfoBoxes.razor` — generischer `Kind`-Switch über `CardInfoBox` (`KeyValue`/`Symbol`); hostet das Symbol-Kontextmenü inkl. `InputFile` (10-MB-Clientlimit).

### 2. Diagramm-Datenbeschaffung (Split-Endpunkt)

`BankAccountCardViewModel.ChartViewModel` erzeugt einen `AggregateBarChartViewModel` auf `api/accounts/{id}/aggregates/split` mit `DataKind = MultiSeries`, `HideIntervalSelector = true`, `take = 36`.

- `AggregateBarChartViewModel.LoadAsync` — ruft `GET {endpoint}?period=Month&take=36` und deserialisiert im Multi-Modus `AggregateSplitSeriesDto`: je Punkt `TimeSeriesPoint(PeriodStart, Income + Expense)` mit `Amounts = [Income, Expense]`, `ShortLabel` (abgekürzter Monatsname, bei mehreren Jahren plus Jahreskürzel) und `LongText` (Tooltip mit Datum und beiden Einzelwerten); befüllt außerdem `Legend` (aus `SeriesTitleResourceKeys`, Default `Chart_Legend_Income`/`Chart_Legend_Expense`, Farben `PositiveColor`/`NegativeColor`) und `Totals` (aus `TotalTitleResourceKeys` mit `{0}` = Jahr, YTD-Werte).
- `PostingsController.GetAccountAggregateSplit` — `GET api/accounts/{accountId:guid}/aggregates/split` (`take` Default 36, Clamp 1–200; `maxYearsBack` Clamp 1–10) → `IPostingTimeSeriesService.GetMonthlySplitAsync`; `404` bei Fremdbesitz.
- `PostingTimeSeriesService.GetMonthlySplitAsync` — Besitzerprüfung (`IsOwnedAsync`), dann `GroupByMonth` auf `_db.Postings` (`Kind`, `AccountId`), gruppiert nach `BookingDate`-UTC-Monat: `Income = Σ Amount > 0`, `Expense = Σ Amount < 0`; die `take` jüngsten Monate aufsteigend plus Summen des laufenden/vorangegangenen UTC-Kalendermonats und YTD des laufenden Kalenderjahres (Fenster bis `DateTime.UtcNow`; `PreviousMonth*` = `null` ohne Vormonatsdaten).
- `AggregateBarChart.razor` — rendert je Zeitpunkt alle `Amounts`-Werte: positive in `bar-row pos`, negative in `bar-row neg` (gegenläufig, Serienfarbe aus `Legend[i].Color` mit Fallback), Legendenzeile (`chart-legend`) über und Summenzeile (`chart-totals`) unter dem Chart; Tooltip aus `LongText`, Achsenlabel aus `ShortLabel`. Legacy-Pfad (`Amounts == null`) unverändert.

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
