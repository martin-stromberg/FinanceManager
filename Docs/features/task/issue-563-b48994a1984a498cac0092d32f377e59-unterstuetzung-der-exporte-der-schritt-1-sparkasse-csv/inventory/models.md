# Datenmodell — Bestandsaufnahme (Schritt 1: Sparkasse-CSV)

## `StatementHeader`
Datei: `FinanceManager.Application/Statements/IStatementFileParser.cs` (Z. 11–54)

Parser-Ergebnis-Header; ein `StatementParseResult` je `Auftragskonto` benötigt je ein eigenes Header-Objekt.

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `AccountNumber` | `string` | Kontonummer; Default `string.Empty`. Wird in `CreateDraftHeader` als `StatementDraft.AccountName` übernommen (`StatementDraftService.cs`:1033). |
| `IBAN` | `string?` | IBAN des Kontoauszugs; steuert die automatische Kontozuordnung über `Account.Iban`/`AccountLinkedIbans` (`StatementDraftService.cs`:1053–1076). Aus Sparkasse-Sicht: `Auftragskonto`. |
| `BankCode` | `string?` | Bankleitzahl/BIC (optional). |
| `AccountHolder` | `string?` | Kontoinhaber (optional). |
| `PeriodStart` | `DateTime?` | Periodenbeginn (optional). |
| `PeriodEnd` | `DateTime?` | Periodenende (optional). |
| `Description` | `string` | Beschreibungstext, Default `string.Empty`; Basis der Draft-Beschreibung (`StatementDraftService.cs`:607–621). |

## `StatementMovement`
Datei: `FinanceManager.Application/Statements/IStatementFileParser.cs` (Z. 59–142)

Eine geparste Umsatzzeile. `StatementDraftService.CreateDraftAsync` (Z. 623–638) bildet die Felder via `draft.AddEntry(...)` auf `StatementDraftEntry` ab.

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `EntryNumber` | `int` | Laufende Nummer; TemplateParser nummeriert fortlaufend (`TemplateStatementFileParser.cs`:77–79); Sortierkriterium in `CreateDraftAsync` (Z. 623). |
| `BookingDate` | `DateTime` | Buchungsdatum — Pflichtfeld, Duplikatkriterium. |
| `Amount` | `decimal` | Betrag mit Vorzeichen (positiv = Gutschrift) — Duplikatkriterium. |
| `Subject` | `string?` | Verwendungszweck/Betreff — Duplikatkriterium (`OrdinalIgnoreCase`); `null` wird zu `string.Empty` gemappt (Z. 631). |
| `Counterparty` | `string?` | Gegenpartei (`Beguenstigter/Zahlungspflichtiger`) → `RecipientName`, falls kein Contact-Match (Z. 632). |
| `ValutaDate` | `DateTime` | Valutadatum → `ValutaDate` des Entries. |
| `PostingDescription` | `string?` | Buchungstext → `BookingDescription`. |
| `CurrencyCode` | `string?` | Währung (`Waehrung`-Spalte, `EUR`) → `CurrencyCode`. |
| `IsPreview` | `bool` | Vorgemerkter Umsatz → `IsAnnounced` (Status `Announced` statt `Open`). |
| `IsError` | `bool` | Fehlermarker des Template-Parsers (intern). |
| `ContactId` | `Guid` | Vom Parser gesetzte Kontakt-ID (Default `Guid.Empty`). |
| `Quantity` | `decimal?` | Wertpapier-Menge (Detail-Parser, nicht CSV-relevant). |
| `TaxAmount` | `decimal?` | Steuerbetrag (Detail-Parser). |
| `FeeAmount` | `decimal?` | Gebührenbetrag (Detail-Parser). |

## `StatementParseResult`
Datei: `FinanceManager.Application/Statements/IStatementFileParser.cs` (Z. 147–170)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Header` | `StatementHeader` | Konstruktor-Pflichtparameter (`Guard` gegen `null`, Z. 155–159). |
| `Movements` | `IReadOnlyCollection<StatementMovement>` | Konstruktor-Pflichtparameter; pipeline-seitig werden nur Results mit `Movements.Any()` verarbeitet (`StatementDraftService.cs`:479, `MassImportOrchestrator.cs`:244). |

## `StatementDraft` / `StatementDraftEntry`
Datei: `FinanceManager.Domain/Statements/StatementDraft.cs` (`StatementDraft` Z. 11–261; `StatementDraftEntry` Z. 266–491)

Persistente Entitäten, unverändert genutzt. `AddEntry`-Signatur Z. 149–158: `(bookingDate, amount, subject, recipientName, valutaDate, currencyCode, bookingDescription, isAnnounced, isCostNeutral=false)`.

| Eigenschaft (`StatementDraft`) | Typ | Beschreibung / Zweck |
|--------------------------------|-----|----------------------|
| `OwnerUserId` | `Guid` | Benutzerbezug (Konstruktor-Guard `NotEmpty`, Z. 30). |
| `OriginalFileName` | `string` | Originaldateiname des Uploads. |
| `AccountName` | `string?` | Aus `StatementHeader.AccountNumber`. |
| `Description` | `string?` | Default: Dateiname ohne Extension (Z. 35). |
| `DetectedAccountId` | `Guid?` | Auto-erkanntes Konto (`SetDetectedAccount`). |
| `Status` | `StatementDraftStatus` | `Draft`/`Committed`/`Expired`. |
| `UploadGroupId` | `Guid?` | Gemeinsame Gruppe je Upload (`SetUploadGroup`, Z. 107–114). |

| Eigenschaft (`StatementDraftEntry`) | Typ | Beschreibung / Zweck |
|-------------------------------------|-----|----------------------|
| `EntryNumber` | `int` | Fortlaufend je Draft (Z. 161–163). |
| `BookingDate` | `DateTime` | Aus `movement.BookingDate`. |
| `ValutaDate` | `DateTime?` | Aus `movement.ValutaDate`. |
| `Amount` | `decimal` | Aus `movement.Amount`. |
| `Subject` | `string` | Aus `movement.Subject ?? string.Empty` — Duplikatkriterium, muss konsistent befüllt sein. |
| `RecipientName` | `string?` | Contact-Name oder `movement.Counterparty`. |
| `CurrencyCode` | `string` | Default `"EUR"` bei `null`/leer (Z. 310). |
| `BookingDescription` | `string?` | Aus `movement.PostingDescription`. |
| `IsAnnounced` | `bool` | Aus `movement.IsPreview` → Status `Announced` (Z. 160). |
| `Status` | `StatementDraftEntryStatus` | `Open`/`Announced`/`AlreadyBooked`/`Accounted`; `MarkAlreadyBooked()` (Z. 474–478). |
| `ContactId`/`SavingsPlanId`/`SecurityId`/`PostingType` u. a. | — | Werden von der nachgelagerten Klassifikation befüllt, nicht vom Parser. |

## `MassImportFileUploadDto`
Datei: `FinanceManager.Shared/Dtos/Statements/MassImportDtos.cs` (Z. 87–104)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `FileId` | `Guid` | Stabile Datei-ID über Analyse-/Bestätigungsaufrufe. |
| `FileName` | `string` | Originaldateiname (nur Metadaten — keine Endungsprüfung). |
| `ContentType` | `string?` | Optionaler MIME-Typ (nicht ausgewertet). |
| `Content` | `byte[]` | Rohbytes; geht unverändert an `IStatementFileFactory.Load`. |
