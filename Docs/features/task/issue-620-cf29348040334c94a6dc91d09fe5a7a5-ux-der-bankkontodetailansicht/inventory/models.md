# Datenmodell / Datenverträge

Alle aufgeführten Typen existieren bereits auf diesem Branch (Runde 1, PR #633). Pfadangaben relativ zum Repo-Root.

## `CardField`
Datei: `FinanceManager.Web/ViewModels/Common/ListRendering.cs` (Zeilen 147–269)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `LabelKey` | `string` | Lokalisierungs-Key des Feldlabels (z. B. `Card_Caption_Account_Name`) |
| `Kind` | `CardFieldKind` | Feldart, steuert Rendering und Editor |
| `Text` | `string?` | Textdarstellung (Text/Datum/Lookup) |
| `SymbolId` | `Guid?` | Attachment-Id bei `Kind == Symbol` |
| `Amount` | `decimal?` | Betrag bei `Kind == Currency` |
| `BoolValue` | `bool?` | Wert bei `Kind == Boolean` |
| `Editable` | `bool` | Feld editierbar |
| `LookupType` | `string?` | Lookup-Typ (`"Contact"`, `"Enum:AccountType"` …) |
| `LookupField` | `string?` | Anzeigefeld der Lookup-Entität |
| `LookupFilter` | `string?` | Freitext-Filterhint (z. B. `"Type=Bank"`, `"Exclude=Unspecified"`) |
| `Hint` | `string?` | Hinweis als eigene volle Zeilenbreite unter dem Feld |
| `ValueId` | `Guid?` | Zugeordnete Id (Lookup-Auswahl, Symbol) |
| `AllowAdd` | `bool` | Add/New-Button an Lookup-Feldern |
| `RecordCreationNameSuggestion` | `string?` | Namensvorschlag für Neuanlage aus dem Lookup |
| `Icon` | `string?` | Sprite-Symbol-Id, aktuell **neben dem Label** gerendert (`icons/sprite.svg#{Icon}`); Konstruktor-Parameter `icon` (Zeile 250) |
| `InfoText` | `string?` | Kurzer Zusatztext in der Feldzelle unter dem Wert (im Gegensatz zu `Hint`, volle Breite); Konstruktor-Parameter `infoText` |

Konstruktor-Signatur (Zeile 250): alle Werte als optionale Parameter, `icon` und `infoText` zuletzt angehängt — abwärtskompatibel.

## `CardRow`
Datei: `FinanceManager.Web/ViewModels/Common/ListRendering.cs` (Zeile 277)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Fields` | `IReadOnlyList<CardField>` | 1–2 `CardField`-Referenzen (dieselben Instanzen wie in `CardRecord.Fields`), nebeneinander gerendert |

## `CardRecord`
Datei: `FinanceManager.Web/ViewModels/Common/ListRendering.cs` (Zeile 286)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Fields` | `IReadOnlyList<CardField>` | Felder in Anzeigereihenfolge |
| `Item` | `object?` | Payload der Entität |
| `Rows` | `IReadOnlyList<CardRow>?` | Optionale Zeilenstruktur; `null` = Legacy-Flat-Layout (th/td-Tabelle) |

## `CardInfoBox` (abstrakt)
Datei: `FinanceManager.Web/ViewModels/Common/CardInfoBox.cs` (Zeilen 54–65)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Kind` | `CardInfoBoxKind` (abstrakt) | Diskriminator für den generischen Renderer `CardInfoBoxes.razor` |
| `TitleResourceKey` | `string` | Resource-Key des Box-Titels; wird in `CardInfoBoxes.razor` Zeile 14 **immer** als `<h5>` gerendert (kein Leer-Guard) |

## `KeyValueInfoBox : CardInfoBox`
Datei: `FinanceManager.Web/ViewModels/Common/CardInfoBox.cs` (Zeilen 70–105)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `MainValueLabel` | `string?` | Label über dem Hauptwert (bereits lokalisiert) |
| `MainValue` | `string?` | Hauptwert, formatiert; gerendert mit `font-size:1.25rem` (`CardInfoBoxes.razor` Zeile 24) |
| `MainValueTone` | `InfoValueTone` | Farbton des Hauptwerts |
| `InfoText` | `string?` | Text unter dem Hauptwert (z. B. Veränderung zum Vormonat) |
| `InfoTextTone` | `InfoValueTone` | Farbton des Infotexts |
| `Entries` | `IReadOnlyList<InfoBoxEntry>` | Schlüsselwertpaare; `<ul class="card-infobox-entries">` ohne Hinterlegung (`CardInfoBoxes.razor` Zeilen 32–41) |

## `SymbolInfoBox : CardInfoBox`
Datei: `FinanceManager.Web/ViewModels/Common/CardInfoBox.cs` (Zeilen 112–170)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `SymbolAttachmentId` | `Guid?` | Attachment- oder `StandardSymbolCatalog`-Id; `null` = Platzhalter |
| `PlaceholderSymbol` | `string` | Sprite-Id des Platzhalters (Default `"image"`) |
| `ShowView` | `bool` | Menüpunkt „Anzeigen" verfügbar |
| `AllowUpload` | `bool` | Menüpunkt „Bild hochladen" verfügbar |
| `AllowStandard` | `bool` | Menüpunkt „Standardbild wählen" verfügbar |
| `OnViewRequested` | `Func<Task>?` | Callback Vorschau (ViewModel emittiert `UiOverlaySpec` für `SymbolPreviewPanel`) |
| `OnUploadAsync` | `Func<Stream,string,string,Task>?` | Callback Upload (Stream, Dateiname, ContentType) → `ValidateSymbolAsync` |
| `OnUploadFailedAsync` | `Func<Exception,Task>?` | Callback bei Upload-Fehlschlag vor/im Upload (z. B. Datei zu groß) |
| `OnChooseStandardRequested` | `Func<Task>?` | Callback Standardsymbol-Picker (`UiOverlaySpec` für `StandardSymbolPickerPanel`) |

## `InfoBoxEntry`
Datei: `FinanceManager.Web/ViewModels/Common/CardInfoBox.cs` (Zeile 47)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Label` | `string` | Bereits lokalisiertes Label (darf Monatsnamen enthalten) |
| `Value` | `string` | Formatierter Wert |
| `Tone` | `InfoValueTone` | Farbton, Default `Neutral` |

## `ChartLegendItem`
Datei: `FinanceManager.Web/ViewModels/Common/ChartContract.cs` (Zeile 28)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Title` | `string` | Bereits lokalisierter Serien-Titel |
| `Color` | `string` | CSS-Farbe der Serie |

## `ChartTotalItem`
Datei: `FinanceManager.Web/ViewModels/Common/ChartContract.cs` (Zeile 39)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Title` | `string` | Bereits lokalisierter Titel (kann das Jahr enthalten) |
| `IconSymbol` | `string?` | Sprite-Symbol-Id vor dem Titel — Feld existiert, wird aktuell vom MultiSeries-Lader mit `null` befüllt |
| `Value` | `string` | Formatierter Wert |
| `ValueTone` | `InfoValueTone` | Farbton des Werts |
| `InfoText` | `string?` | Sekundärtext unter dem Wert — Feld existiert, aktuell unbefüllt |

## `AggregateBarChartViewModel.TimeSeriesPoint`
Datei: `FinanceManager.Web/ViewModels/Common/AggregateBarChartViewModel.cs` (Zeilen 154–171)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `PeriodStart` | `DateTime` | Periodenbeginn (Positionsparameter) |
| `Amount` | `decimal` | Netto-Wert des Zeitpunkts (Positionsparameter) |
| `Amounts` | `IReadOnlyList<decimal>?` | Serienwerte im MultiSeries-Modus (Reihenfolge = Legende); `null` = SingleSeries |
| `ShortLabel` | `string?` | Achsenbeschriftung (überschreibt Formatierung) |
| `LongText` | `string?` | Tooltip-Langtext |

## `AggregateSplitPointDto`
Datei: `FinanceManager.Shared/Dtos/Common/AggregateSplitPointDto.cs` (Zeile 10)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `PeriodStart` | `DateTime` | Monatsanfang der Periode |
| `Income` | `decimal` | Summe positiver Beträge (≥ 0) |
| `Expense` | `decimal` | Summe negativer Beträge (≤ 0) |

## `AggregateSplitSeriesDto`
Datei: `FinanceManager.Shared/Dtos/Common/AggregateSplitSeriesDto.cs` (Zeilen 16–24)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Points` | `IReadOnlyList<AggregateSplitPointDto>` | Chronologisch aufsteigende Punkte |
| `CurrentMonthIncome` | `decimal` | Einnahmen des laufenden Kalendermonats |
| `CurrentMonthExpense` | `decimal` | Ausgaben des laufenden Kalendermonats |
| `PreviousMonthIncome` | `decimal?` | Einnahmen Vormonat; `null` ohne Daten |
| `PreviousMonthExpense` | `decimal?` | Ausgaben Vormonat; `null` ohne Daten |
| `YearToDateIncome` | `decimal` | Einnahmen-Summe laufendes Kalenderjahr bis heute |
| `YearToDateExpense` | `decimal` | Ausgaben-Summe laufendes Kalenderjahr bis heute |
| `Year` | `int` | Bezugsjahr der YTD-Summen |

## `StandardSymbolEntry`
Datei: `FinanceManager.Shared/StandardSymbolEntry.cs` (Zeile 12)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `Guid` | Feste Katalog-Id; wird direkt als `SymbolAttachmentId` gespeichert |
| `Key` | `string` | Stabiler symbolischer Schlüssel (Diagnose) |
| `AssetPath` | `string` | Asset-Pfad relativ zu `wwwroot` (`icons/symbols/*.svg`) |
| `TitleResourceKey` | `string` | Resource-Key des lokalisierten Titels (`StandardSymbol_*`) |

## `StandardSymbolCatalog` (statisch)
Datei: `FinanceManager.Shared/StandardSymbolCatalog.cs` (Zeilen 14–40)

| Member | Typ | Beschreibung / Zweck |
|--------|-----|----------------------|
| `Entries` | `IReadOnlyList<StandardSymbolEntry>` | 6 Einträge: `bank`, `creditcard`, `piggybank`, `wallet`, `coins`, `safe` (feste GUIDs) |
| `TryGetEntry(Guid, out StandardSymbolEntry?)` | `bool` | Auflösung Katalog-Id → Eintrag |

Dokumentierter benutzerübergreifender Pool (XML-Doku + `Docs/development.md`); `AttachmentsController.DownloadAsync` löst Katalog-Ids vor der Auth-Prüfung auf statische Assets auf.

## `AccountDto`
Datei: `FinanceManager.Shared/Dtos/Accounts/AccountDto.cs` (Zeilen 16–37)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `Guid` | Entitäts-Id |
| `Name` | `string` | Kontobezeichnung |
| `Type` | `AccountType` | Kontotyp |
| `Iban` | `string?` | IBAN (kein BIC-Feld vorhanden — relevant für offene Frage 3 der Anforderung) |
| `CurrentBalance` | `decimal` | Aktueller Saldo |
| `BankContactId` | `Guid` | Verknüpfter Bankkontakt |
| `SymbolAttachmentId` | `Guid?` | Symbol (Attachment- oder Katalog-Id) |
| `SavingsPlanExpectation` | `SavingsPlanExpectation` | Sparplanausführung |
| `SecurityProcessingEnabled` | `bool` | Flag Wertpapierabwicklung |
| `IsCollectionAccount` | `bool` (init) | Flag Sammelkonto |
| `LinkedIbans` | `IReadOnlyList<string>` (init) | Verknüpfte Unter-IBANs |

## `ContactDto`
Datei: `FinanceManager.Shared/Dtos/Contacts/ContactDto.cs` (Zeile 14)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `Guid` | Entitäts-Id |
| `Name` | `string` | Name (wird aktuell als `bankContactName` im Kontofeld verwendet) |
| `Type` | `ContactType` | Kontakttyp (`Bank` für Bankkontakte) |
| `CategoryId` | `Guid?` | Kategorie |
| `Description` | `string?` | Optionale Beschreibung — Quelle für den geforderten `InfoText` am Feld „Bankkontakt"; aktuell wird sie **nicht** gelesen |
| `IsPaymentIntermediary` | `bool` | Zahlungsdienstleister-Flag |
| `SymbolAttachmentId` | `Guid?` | Symbol |

## `AccountUpdateRequest`
Datei: `FinanceManager.Shared/Dtos/Accounts/AccountUpdateRequest.cs` (Zeilen 18–31)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Name` | `string` | Name (`[Required, MinLength(2)]`) |
| `Type` | `AccountType?` | Neuer Typ oder `null` = bestehenden Typ behalten |
| `Iban` | `string?` | IBAN |
| `BankContactId` | `Guid?` | Bankkontakt |
| `NewBankContactName` | `string?` | Neuanlage Bankkontakt |
| `SymbolAttachmentId` | `Guid?` | Symbol |
| `SavingsPlanExpectation` | `SavingsPlanExpectation` | Sparplanausführung |
| `SecurityProcessingEnabled` | `bool` | Default `true` |
| `Archived` | `bool` | Default `false` |
| `IsCollectionAccount` | `bool` | Default `false` |
| `ConfirmRuleBoundTypeChange` | `bool` | Bestätigung Typwechsel von/zu regelgebundenem Typ; sonst HTTP 400 (`Err_AccountTypeChangeRequiresConfirmation`) |

## `ConfirmationRequest`
Datei: `FinanceManager.Web/Services/ConfirmationRequest.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `TitleResourceKey` | `string` | Titel-Key |
| `MessageResourceKey` | `string` | Nachricht-Key |
| `ContextId` | `string?` | Kontext-Id |
| `Severity` | `ConfirmationSeverity` | `Default`/`Warning`/`Critical` |
| `ConfirmButtonResourceKey` | `string?` | Bestätigungsbutton-Key |
| `MessageArgs` | `object[]?` | **Neu:** Formatargumente für `{0}`/`{1}`-Platzhalter der Nachricht (Typnamen beim regelgebundenen Typwechsel); gerendert in `ConfirmDialog.razor` |
