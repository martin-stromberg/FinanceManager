# Datenmodell — Detaildokument

## `Account`
Datei: `FinanceManager.Domain/Accounts/Account.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `OwnerUserId` | `Guid` | Besitzer; im Konstruktor via `Guards.NotEmpty` gesetzt (Z. 19) |
| `Type` | `AccountType` | Kontotyp; private set, änderbar über `SetType(AccountType)` (Z. 112–119, setzt `Touch()` nur bei Änderung) |
| `Name` | `string` | Anzeigename; `Rename(name)` |
| `Iban` | `string?` | IBAN; `SetIban` |
| `CurrentBalance` | `decimal` | Aktueller Saldo (Einstandwert; **keine Historie**); `AdjustBalance(delta)` |
| `BankContactId` | `Guid` | Bankkontakt; `SetBankContact` |
| `SymbolAttachmentId` | `Guid?` | Symbol-Anhang; `SetSymbolAttachment` (Z. 135–139; `Guid.Empty` → `null`) |
| `SavingsPlanExpectation` | `SavingsPlanExpectation` | Sparplan-Erwartung |
| `SecurityProcessingEnabled` | `bool` | Wertpapier-Verarbeitung erlaubt |
| `IsCollectionAccount` | `bool` | Sammelkonto-Flag |
| `AccountBackupDto` | nested record | Backup-DTO mit `Type` und `SymbolAttachmentId` (Z. 198); `ToBackupDto()` (Z. 204), `AssignBackupDto()` (Z. 213) ruft u. a. `SetType` |

## `AccountDto`
Datei: `FinanceManager.Shared/Dtos/Accounts/AccountDto.cs`

Record `(Id, Name, Type, Iban, CurrentBalance, BankContactId, SymbolAttachmentId, SavingsPlanExpectation, SecurityProcessingEnabled)`; zusätzlich init-Properties `IsCollectionAccount`, `LinkedIbans`.

## `AccountCreateRequest` / `AccountUpdateRequest`
Dateien: `FinanceManager.Shared/Dtos/Accounts/AccountCreateRequest.cs`, `AccountUpdateRequest.cs`

Beide enthalten `Type` (`AccountType`, kein Nullable). `AccountUpdateRequest` zusätzlich `Archived` (wird im Controller nicht verwendet). **Aktuell wird `Type` beim Update serverseitig nicht ausgewertet.**

## `CardField` / `CardRecord`
Datei: `FinanceManager.Web/ViewModels/Common/ListRendering.cs` (Z. 147–261)

| Member | Typ | Zweck |
|--------|-----|-------|
| `LabelKey` | `string` | Resx-Label-Key (z. B. `Card_Caption_Account_Name`) |
| `Kind` | `CardFieldKind` | Rendering/Editor-Auswahl (Text, Date, Boolean, Symbol, Currency) |
| `Text` | `string?` | Text-/Lookup-Wert |
| `SymbolId` | `Guid?` | Attachment-Id für Symbol-Felder |
| `Amount` | `decimal?` | Währungswert |
| `BoolValue` | `bool?` | Checkbox-Wert |
| `Editable` | `bool` | Editierbarkeit |
| `LookupType` | `string?` | z. B. `"Enum:AccountType"`, `"Contact"` |
| `LookupField` | `string?` | Anzeigefeld der Lookup-Entität |
| `LookupFilter` | `string?` | Filter-Hinweis, z. B. `"Type=Bank"` |
| `Hint` | `string?` | Vollbreite Hinweiszeile **unterhalb** des Feldes (kein Feld-Icon/Zusatztext) |
| `ValueId` | `Guid?` | Lookup-/Symbol-Id |
| `AllowAdd` | `bool` | „Neu anlegen“-Button am Lookup |
| `RecordCreationNameSuggestion` | `string?` | Vorschlag für Neuanlage aus Lookup |

`CardRecord` (Z. 261): `record CardRecord(IReadOnlyList<CardField> Fields, object? Item = null)` — **flache Liste, kein Zeilenmodell** (keine 1/2-Attribut-Zeilen, keine Feld-Icons).

## Listenmodelle (ebenfalls `ListRendering.cs`)
`ListColumn` (Z. 53), `ListCell` (Z. 67, u. a. `IconUrl`, `Muted`, `AllowHtml`), `ListMobileCell`/`ListMobileRow` (Z. 92/101), `ListRecord` (Z. 111, `Hint` als Vollbreite-Zeile unter dem Listeneintrag). Betreffen die generische Listenansicht, nicht die Karte — relevant als Vergleichsmuster für Zeilen-/Icon-Modelle.

## `AggregateBarChartViewModel.TimeSeriesPoint`
Datei: `FinanceManager.Web/ViewModels/Common/AggregateBarChartViewModel.cs` (Z. 122)

`record TimeSeriesPoint(DateTime PeriodStart, decimal Amount)` — **genau ein Betrag pro Zeitpunkt**; keine Mehrfachwerte, Legende, Kurz-/Langtexte oder Summenwerte.

## `PostingAggregate` / `AggregatePointDto`
Dateien: `FinanceManager.Domain/Postings/PostingAggregate.cs`, `FinanceManager.Shared/Dtos/Common/AggregatePointDto.cs`

`PostingAggregate` (Z. 50): vorberechnete Summen je `Kind` (`PostingKind`), `Period` (`AggregatePeriod`), `PeriodStart`, `Amount` (ein Betrag), Gruppierung über `AccountId`/`ContactId`/`SavingsPlanId`/`SecurityId`, `SecuritySubType`, `DateKind`. **Keine Trennung Einnahmen/Ausgaben** — Vorzeichen steckt im `Amount`.

`AggregatePointDto(DateTime PeriodStart, decimal Amount)` — API-Antwortmodell der `aggregates`-Endpunkte.

## `Attachment` / `AttachmentRole` / `AttachmentEntityKind`
Dateien: `FinanceManager.Domain/Attachments/Attachment.cs`, `AttachmentEntityKind.cs`

`Attachment`: `OwnerUserId`, `EntityKind`, `EntityId` (Elternbezug), `CategoryId`, `Role` (`Regular=0`, `Symbol=1`) u. a. `AttachmentEntityKind`: u. a. `Account=5`, `Contact=2`, `ContactCategory=9`, `SecurityCategory=11` — relevant für Symbol-Uploads (`GetSymbolParent()`).

## `SymbolParentRef`
Datei: `FinanceManager.Web/ViewModels/SymbolParentRef.cs` (Z. 11)

`readonly record struct SymbolParentRef(AttachmentEntityKind Kind, Guid ParentId)` — Rückgabe von `BaseCardViewModel.GetSymbolParent()`.

## `ConfirmationRequest` / `ConfirmationSeverity`
Dateien: `FinanceManager.Web/Services/ConfirmationRequest.cs`, `ConfirmationSeverity.cs`

`ConfirmationRequest(TitleResourceKey, MessageResourceKey, ContextId?, Severity, ConfirmButtonResourceKey?)` — komplett ressourcenkey-basiert; `Severity`: `Default`/`Warning`/`Critical`.
