# Datenmodell — Bestandsaufnahme (Issue #563)

Klassen, die die Import-Pipeline (Parse-Ergebnis → Draft → Commit) tragen. Parser-seitige Transferobjekte liegen in `FinanceManager.Application`, persistierte Entitäten in `FinanceManager.Domain`.

## `StatementHeader`
Datei: `FinanceManager.Application/Statements/IStatementFileParser.cs` (Zeilen 11–54)

Kopfdaten eines geparsten Kontoauszugs. Wird von den Parsern befüllt; `IBAN` ist der Schlüssel für die automatische Kontozuordnung in `StatementDraftService.CreateDraftHeader`.

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `AccountNumber` | `string` | Kontonummer aus dem Auszug; wird via `BankAccountNo`-Templatevariable gesetzt (Leerzeichen werden entfernt). Landet als `StatementDraft.AccountName`. |
| `IBAN` | `string?` | Optionale IBAN; Grundlage der Kontozuordnung (`Account.Iban` / `AccountLinkedIban.Iban`). |
| `BankCode` | `string?` | Optionale Bankleitzahl (wird von keinem Parser gesetzt). |
| `AccountHolder` | `string?` | Optionaler Kontoinhaber (wird von keinem Parser gesetzt). |
| `PeriodStart` | `DateTime?` | Optionaler Periodenbeginn (wird von keinem Parser gesetzt). |
| `PeriodEnd` | `DateTime?` | Optionales Periodenende (wird von keinem Parser gesetzt). |
| `Description` | `string` | Beschreibungstext des Auszugs; landet als `StatementDraft.Description`. |

## `StatementMovement`
Datei: `FinanceManager.Application/Statements/IStatementFileParser.cs` (Zeilen 59–142)

Eine geparste Bewegung (Umsatzzeile). Wird in `StatementDraftService.CreateDraftAsync` via `draft.AddEntry(...)` auf `StatementDraftEntry` abgebildet.

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `EntryNumber` | `int` | Laufende Nummer, vom `TemplateStatementFileParser` vergeben (Reihenfolge im Draft via `OrderBy(m => m.EntryNumber)`). |
| `BookingDate` | `DateTime` | Buchungsdatum (Templatevariable `PostingDate`, de-DE-Kultur). |
| `ValutaDate` | `DateTime` | Valutadatum (Templatevariable `ValutaDate`, de-DE-Kultur). |
| `Amount` | `decimal` | Betrag mit Vorzeichen (Templatevariable `Amount`, de-DE-Dezimalkomma, `multiplier` möglich). |
| `Subject` | `string?` | Verwendungszweck (Templatevariable `Description`); landet in `StatementDraftEntry.Subject` — ist Duplikatkriterium. |
| `Counterparty` | `string?` | Gegenpartei (Templatevariable `SourceName`, akkumulierend); landet in `RecipientName` (bzw. Kontaktname, falls `ContactId` auflösbar). |
| `PostingDescription` | `string?` | Buchungstext/Vorgang (Templatevariable `PostingDescription`); landet in `BookingDescription`. |
| `CurrencyCode` | `string?` | Währung (Templatevariable `CurrencyCode`); `StatementDraftEntry` defaulted auf `"EUR"`. |
| `IsPreview` | `bool` | Vormerkkennzeichen; in `TemplateStatementFileParser.FinishRecord` = `BookingDate == MinValue || BookingDate > Today`; landet in `isAnnounced`. |
| `IsError` | `bool` | Fehlermarkierung einer Tabellenzeile (Templateabbruch der aktuellen Section). |
| `ContactId` | `Guid` | Vom Parser gesetzte Kontakt-ID (nur `Backup_JSON_StatementFileParser` befüllt sie). |
| `Quantity` | `decimal?` | Wertpapier-Menge (nur `ING_PDF_StatementFileParser.ParseDetails`). |
| `TaxAmount` | `decimal?` | Steuerbetrag (nur `ParseDetails`-Wertpapierpfad). |
| `FeeAmount` | `decimal?` | Gebühr/Provision (nur `ParseDetails`-Wertpapierpfad). |

## `StatementParseResult`
Datei: `FinanceManager.Application/Statements/IStatementFileParser.cs` (Zeilen 147–170)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Header` | `StatementHeader` | Konstruktor-Parameter, `ArgumentNullException` bei null. |
| `Movements` | `IReadOnlyCollection<StatementMovement>` | Bewegungsliste; Pipeline filtert auf `Movements.Any()`. Pro IBAN-Block/Sammelkonto kann ein Parser mehrere Results liefern. |

## `StatementDraft`
Datei: `FinanceManager.Domain/Statements/StatementDraft.cs` (Zeilen 11–261)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `OwnerUserId` | `Guid` | Besitzer (Konstruktor, `Guards.NotEmpty`). |
| `OriginalFileName` | `string` | Name der hochgeladenen Datei. |
| `AccountName` | `string?` | Aus `StatementHeader.AccountNumber` übernommene Kontoangabe; Fallback-Kriterium der Kontozuordnung (`ClassifyHeader`: exakter `Iban`-Match, `EndsWith`-Match, `AccountLinkedIban`-Match). |
| `Description` | `string?` | Aus `StatementHeader.Description`, sonst Dateiname. |
| `DetectedAccountId` | `Guid?` | Zugeordnetes Konto (via `SetDetectedAccount`). |
| `Status` | `StatementDraftStatus` | `Draft` → `Committed`/`Expired`. |
| `IsPreliminary` | `bool` | Vormerk-Draft-Flag. |
| `Entries` | `ICollection<StatementDraftEntry>` | Entwurfszeilen. |
| `UploadGroupId` | `Guid?` | Gruppierung aller Drafts eines Uploads. |
| `AddEntry(...)` | Methode | Signatur: `(BookingDate, Amount, Subject, RecipientName, ValutaDate?, CurrencyCode?, BookingDescription?, IsAnnounced, IsCostNeutral)` — direkte Abbildung der `StatementMovement`-Felder. |

## `StatementDraftEntry`
Datei: `FinanceManager.Domain/Statements/StatementDraft.cs` (Zeilen 266–491)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `DraftId` / `EntryNumber` | `Guid` / `int` | Zuordnung und laufende Nummer (fortlaufend `Max+1`). |
| `BookingDate` | `DateTime` | Buchungsdatum — Duplikatkriterium. |
| `ValutaDate` | `DateTime?` | Valutadatum. |
| `Amount` | `decimal` | Betrag — Duplikatkriterium. |
| `Subject` | `string` | Verwendungszweck — Duplikatkriterium (OrdinalIgnoreCase). |
| `RecipientName` | `string?` | Gegenpartei. |
| `CurrencyCode` | `string` | Default `"EUR"`. |
| `BookingDescription` | `string?` | Buchungstext. |
| `IsAnnounced` | `bool` | Vormerkstatus (aus `StatementMovement.IsPreview`). |
| `IsCostNeutral` | `bool` | Kostenneutralität. |
| `Status` | `StatementDraftEntryStatus` | `Open`/`Announced`/`AlreadyBooked`/`Accounted` — `MarkAlreadyBooked()` setzt die Duplikatmarkierung. |
| `ContactId`, `SavingsPlanId`, `SplitDraftId`, `SecurityId`, `SecurityTransactionType`, `SecurityQuantity`, `SecurityFeeAmount`, `SecurityTaxAmount`, `PostingType`, `IsPostingTypeManual` | diverse | Klassifikations-/Buchungsmetadaten, nicht Teil des Parser-Contracts. |

## `StatementImport` / `StatementEntry`
Dateien: `FinanceManager.Domain/Statements/StatementImport.cs`, `FinanceManager.Domain/Statements/StatementEntry.cs`

Persistente Import-Dokumente, erst beim Commit (`StatementDraftService.CommitAsync`, Zeile 1428) angelegt. `StatementImport.Format` (`ImportFormat`) ist nur eine Metadaten-Marke und wird vom Client beim Commit übergeben — sie steuert **keine** Parser-Logik. `StatementEntry` spiegelt die Draft-Zeile (`BookingDate`, `Amount`, `Subject`, `RawHash` = neu generierte GUID, `RecipientName`, `ValutaDate`, `CurrencyCode`, `BookingDescription`, `IsAnnounced`, `IsCostNeutral`) und steht via `StatementImport.AccountId` → `Account.OwnerUserId` unter dem Besitzerpfad (vgl. `StatementImportQueryService.OwnedImports`).

## `Account` / `AccountLinkedIban`
Dateien: `FinanceManager.Domain/Accounts/Account.cs`, `FinanceManager.Domain/Accounts/AccountLinkedIban.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Account.OwnerUserId` | `Guid` | Besitzer — serverseitiger Filter aller Kontozuordnungs-Queries. |
| `Account.Iban` | `string?` | Primärer Abgleichschlüssel gegen `StatementHeader.IBAN` / `StatementDraft.AccountName` (inkl. `EndsWith`-Suffixmatch in `ClassifyHeader`). |
| `Account.Type` | `AccountType` | `CreditCard`-Konten dürfen nicht standalone committed werden (`CommitAsync`, Zeile 1436). |
| `Account.BankContactId` | `Guid` | Bankkontakt, u. a. für Klassifikation/Wertpapierdetails. |
| `Account.SecurityProcessingEnabled` | `bool` | Steuert, ob `AddStatementDetailsAsync`/`TryAutoAssignSecurity` Wertpapierdetails anwenden dürfen. |
| `Account.IsCollectionAccount` | `bool` | Sammelkonto-Flag (Kontext für `AccountLinkedIban`). |
| `AccountLinkedIban.AccountId` / `Iban` | `Guid` / `string` | Verknüpfte Unter-IBAN eines Sammelkontos; zweiter Abgleichspfad der Kontozuordnung. |
