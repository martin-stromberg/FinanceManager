# Bestandsaufnahme: Persistierte Modelle

Untersuchte Dateien:

- `FinanceManager.Domain/Accounts/Account.cs`
- `FinanceManager.Domain/Postings/Posting.cs`
- `FinanceManager.Domain/Postings/PostingAggregate.cs`

Die Zeilenangaben beziehen sich auf den aktuellen Dateistand im Repository. Als persistiert aufgeführt sind die in den Entitäten gehaltenen Zustandsfelder mit privatem Setter sowie die in den Backup-DTOs abgebildeten Werte. Rein abgeleitete Eigenschaften sind gesondert gekennzeichnet.

## `Account`

Quelle: `FinanceManager.Domain/Accounts/Account.cs`

| Eigenschaft | Typ | Zeilen | Ist-Zustand |
|---|---:|---:|---|
| `OwnerUserId` | `Guid` | 31 | Besitzerreferenz. Wird im Konstruktor mit `Guards.NotEmpty` gesetzt (`Account.cs:17-25`). |
| `Type` | `AccountType` | 36 | Kontotyp. Wird im Konstruktor gesetzt und über `SetType(AccountType)` geändert (`Account.cs:116-123`). |
| `Name` | `string` | 41 | Anzeigename. Wird im Konstruktor mit `Guards.NotNullOrWhiteSpace` gesetzt und über `Rename(string)` geändert (`Account.cs:86-90`). |
| `Iban` | `string?` | 46 | Optionale IBAN. Konstruktor und `SetIban` trimmen bzw. leeren den Wert (`Account.cs:96-100`). |
| `CurrentBalance` | `decimal` | 51 | Aktueller Kontosaldo. Der Konstruktor setzt keinen expliziten Wert; der CLR-Standardwert ist daher `0m`. `AdjustBalance(decimal delta)` addiert `delta` direkt und ruft `Touch()` (`Account.cs:129-133`). `AssignBackupDto` setzt den Wert beim Restore direkt (`Account.cs:223`). |
| `BankContactId` | `Guid` | 56 | Verknüpfter Bankkontakt. Wird im Konstruktor mit `Guards.NotEmpty` gesetzt und über `SetBankContact(Guid)` geändert (`Account.cs:106-110`). |
| `SymbolAttachmentId` | `Guid?` | 65 | Optionale Symbol-/Attachment-Referenz. `SetSymbolAttachment` bildet `Guid.Empty` auf `null` ab (`Account.cs:139-143`). |
| `SavingsPlanExpectation` | `SavingsPlanExpectation` | 70 | Erwartetes Sparplanverhalten. Konstruktor-Initialwert ist `SavingsPlanExpectation.Optional` (`Account.cs:24`); Änderung über `SetSavingsPlanExpectation` (`Account.cs:149-156`). |
| `SecurityProcessingEnabled` | `bool` | 75 | Steuert Wertpapierverarbeitung für Kontoauszugseinträge. Konstruktor-Initialwert ist `true` (`Account.cs:25`); Änderung über `SetSecurityProcessingEnabled` (`Account.cs:162-169`). |
| `IsCollectionAccount` | `bool` | 80 | Kennzeichnet ein Sammelkonto. Es gibt keinen expliziten Konstruktor-Initialwert; der CLR-Standardwert ist `false`. Änderung über `SetIsCollectionAccount` (`Account.cs:175-182`). |

### Backup-Abbildung von `Account`

`AccountBackupDto` enthält `Id`, `OwnerUserId`, `Type`, `Name`, `Iban`, `CurrentBalance`, `BankContactId`, `SymbolAttachmentId`, `SavingsPlanExpectation`, `CreatedUtc`, `ModifiedUtc`, `SecurityProcessingEnabled = true` und `IsCollectionAccount = false` (`Account.cs:184-202`). `ToBackupDto()` übernimmt alle genannten Werte (`Account.cs:204-209`); `AssignBackupDto` stellt sie wieder her (`Account.cs:211-230`).

`Id`, `CreatedUtc` und `ModifiedUtc` werden in der Backup-Signatur verwendet, sind aber nicht in `Account.cs` selbst deklariert; die Entität erbt von `Entity` (`Account.cs:7`).

## `Posting`

Quelle: `FinanceManager.Domain/Postings/Posting.cs`

| Eigenschaft | Typ | Zeilen | Ist-Zustand |
|---|---:|---:|---|
| `SourceId` | `Guid` | 171 | Quell-/Importreferenz. Im Konstruktor Pflichtwert mit `Guards.NotEmpty` (`Posting.cs:124`). |
| `GroupId` | `Guid` | 177 | Gruppiert zusammengehörige Postings. Konstruktor-Initialwert ist `Guid.Empty` (`Posting.cs:141`). `SetGroup(Guid)` lehnt `Guid.Empty` ab und setzt die Gruppe nur, wenn sie bisher `Guid.Empty` ist (`Posting.cs:347-355`). |
| `Kind` | `PostingKind` | 183 | Fachliche Postingart/Zielbereich. Wird im Konstruktor gesetzt (`Posting.cs:129`). |
| `AccountId` | `Guid?` | 190 | Optionale Konto-Referenz. Mindestens eine der Referenzen `AccountId`, `ContactId`, `SavingsPlanId`, `SecurityId` muss im Konstruktor gesetzt sein (`Posting.cs:125-128`). |
| `ContactId` | `Guid?` | 197 | Optionale Kontakt-Referenz; gleiche Mindestreferenzregel wie oben. |
| `SavingsPlanId` | `Guid?` | 204 | Optionale Sparplan-Referenz; gleiche Mindestreferenzregel wie oben. |
| `SecurityId` | `Guid?` | 211 | Optionale Wertpapier-Referenz; gleiche Mindestreferenzregel wie oben. |
| `BookingDate` | `DateTime` | 216 | Buchungsdatum. Wird im Konstruktor gesetzt (`Posting.cs:134`). |
| `ValutaDate` | `DateTime` | 221 | Valutadatum. Wird im vollständigen Konstruktor gesetzt (`Posting.cs:135`) und kann über `SetValutaDate` geändert werden (`Posting.cs:394-399`). Ältere Overloads verwenden das Buchungsdatum als Valutadatum (`Posting.cs:22-23`, `Posting.cs:53-54`, `Posting.cs:87-88`). |
| `Amount` | `decimal` | 226 | Aktuell wirksamer Buchungsbetrag. Wird im Konstruktor gesetzt (`Posting.cs:136`). `ZeroAmount` setzt einen vorhandenen Nicht-Nullbetrag auf `0m` (`Posting.cs:495-503`). |
| `OriginalAmount` | `decimal?` | 230 | Optionaler ursprünglicher Betrag nach Nullung. Konstruktor-Initialwert ist `null` (`Posting.cs:144`). Wird über `SetOriginalAmount` gesetzt (`Posting.cs:483-488`) oder von `ZeroAmount` aus dem übergebenen Wert bzw. dem bisherigen `Amount` übernommen (`Posting.cs:497-500`). |
| `Subject` | `string?` | 235 | Optionaler Buchungstext. |
| `RecipientName` | `string?` | 240 | Optionaler Empfängername. |
| `Description` | `string?` | 245 | Optionale Beschreibung. |
| `SecuritySubType` | `SecurityPostingSubType?` | 250 | Optionaler Wertpapier-Subtyp. |
| `SavingsPlanSubType` | `SavingsPlanPostingSubType?` | 258 | Optionaler Sparplan-Subtyp, laut Kommentar u. a. für Istmeldungs-Korrekturpostings ohne Kontobewegung (`Posting.cs:252-258`). Setter: `SetSavingsPlanSubType` (`Posting.cs:265-270`). |
| `PostingType` | `BankPostingType` | 277 | Bankpostingtyp mit Initialwert `BankPostingType.Unspecified` direkt an der Eigenschaft. Setter: `SetPostingType` (`Posting.cs:284-289`). |
| `Quantity` | `decimal?` | 296 | Optionale Menge, vor allem für Wertpapierpostings. |
| `ParentId` | `Guid?` | 303 | Optionale Parent-Posting-Referenz für Split-/verknüpfte Postings. Konstruktor-Initialwert ist `null` (`Posting.cs:143`). `SetParent` setzt den Wert nur, wenn er bisher `null` ist (`Posting.cs:363-371`). |
| `LinkedPostingId` | `Guid?` | 310 | Optionale Gegenposting-Referenz für Selbstüberträge. `SetLinkedPosting` setzt den Wert nur, wenn er bisher `null` ist (`Posting.cs:379-387`). |
| `ReversedByPostingId` | `Guid?` | 318 | Verweis vom stornierten Originalposting auf das Stornoposting. Wird ausschließlich durch `SetReversedBy` zusammen mit den Storno-Auditfeldern gesetzt (`Posting.cs:408-424`). |
| `ReversalForPostingId` | `Guid?` | 325 | Verweis vom Stornoposting auf das Originalposting. Wird durch `SetReversalFor` gesetzt (`Posting.cs:432-446`). |
| `ReversedByUserId` | `Guid?` | 332 | Benutzer, der die Stornierung ausgelöst hat; laut Kommentar nur gesetzt, wenn `ReversedByPostingId` nicht `null` ist. Wird in `SetReversedBy` gesetzt (`Posting.cs:420-422`). |
| `ReversedAtUtc` | `DateTime?` | 339 | UTC-Zeitpunkt der Stornierung; laut Kommentar nur gesetzt, wenn `ReversedByPostingId` nicht `null` ist. Wird in `SetReversedBy` mit `DateTime.UtcNow` gesetzt (`Posting.cs:420-422`). |
| `IsPreliminary` | `bool` | 464 | Kennzeichnet vorläufige Buchungen. Setter: `SetIsPreliminary` (`Posting.cs:471-476`). |

### Betrags- und Storno-Methoden von `Posting`

| Member | Zeilen | Ist-Verhalten |
|---|---:|---|
| `SetReversedBy(Posting reversalPosting, Guid userId)` | 408-424 | Wirft bei `null`-Posting, wirft bei bereits vorhandenem `ReversedByPostingId`, setzt `ReversedByPostingId`, `ReversedByUserId` und `ReversedAtUtc`, danach `Touch()`. Die Methode verändert `Amount` nicht. |
| `SetReversalFor(Posting originalPosting)` | 432-446 | Wirft bei `null`-Posting, wirft bei bereits vorhandenem `ReversalForPostingId`, setzt `ReversalForPostingId`, danach `Touch()`. Die Methode verändert `Amount` nicht. |
| `SetOriginalAmount(decimal? amount)` | 483-488 | Setzt oder löscht `OriginalAmount` und ruft `Touch()`. |
| `ZeroAmount(decimal? originalAmount = null)` | 495-503 | Wenn `Amount != 0m`, wird `OriginalAmount` auf den Parameter oder den bisherigen `Amount` gesetzt und `Amount` auf `0m`; anschließend `Touch()`. `ZeroAmount` ist eine Methode, keine persistierte Eigenschaft. |

### Abgeleitete, nicht persistierte Sichtattribute von `Posting`

| Eigenschaft | Zeilen | Ableitung |
|---|---:|---|
| `IsReversed` | 452 | `true`, wenn `ReversedByPostingId.HasValue`. |
| `IsReversal` | 458 | `true`, wenn `ReversalForPostingId.HasValue`. |

Beide Eigenschaften haben keinen Setter und sind im Unterschied zu den Verlinkungsfeldern keine eigenständigen Zustandsfelder.

### Backup-Abbildung von `Posting`

`PostingBackupDto` enthält `Id`, `SourceId`, `Kind`, `AccountId`, `ContactId`, `SavingsPlanId`, `SecurityId`, `BookingDate`, `ValutaDate`, `Amount`, `OriginalAmount`, `Subject`, `RecipientName`, `Description`, `SecuritySubType`, `Quantity`, `GroupId`, `ParentId`, `LinkedPostingId`, `ReversedByPostingId`, `ReversalForPostingId`, `ReversedByUserId`, `ReversedAtUtc`, `IsPreliminary = false`, `SavingsPlanSubType = null` und `PostingType = null` (`Posting.cs:506-537`). `ToBackupDto()` übernimmt diese Werte (`Posting.cs:539-544`); `AssignBackupDto` stellt sie wieder her (`Posting.cs:546-578`).

Beim Restore eines fehlenden `PostingType` aus alten Backups wird für `PostingKind.Bank` per `PostingTypeEvaluator.EvaluateByAmountSign(dto.Amount)` abgeleitet; andere Arten erhalten `BankPostingType.Unspecified` (`Posting.cs:578-582`).

## `PostingAggregate`

Quelle: `FinanceManager.Domain/Postings/PostingAggregate.cs`

| Eigenschaft | Typ | Zeilen | Ist-Zustand |
|---|---:|---:|---|
| `Kind` | `PostingKind` | 92 | Postingart des Aggregats. Wird im Konstruktor gesetzt (`PostingAggregate.cs:66-78`). |
| `AccountId` | `Guid?` | 97 | Optionaler Kontobestandteil des Gruppierungsschlüssels. Wird im Konstruktor gesetzt. |
| `ContactId` | `Guid?` | 102 | Optionaler Kontaktbestandteil des Gruppierungsschlüssels. Wird im Konstruktor gesetzt. |
| `SavingsPlanId` | `Guid?` | 107 | Optionaler Sparplanbestandteil des Gruppierungsschlüssels. Wird im Konstruktor gesetzt. |
| `SecurityId` | `Guid?` | 112 | Optionaler Wertpapierbestandteil des Gruppierungsschlüssels. Wird im Konstruktor gesetzt. |
| `SecuritySubType` | `SecurityPostingSubType?` | 117 | Optionaler Wertpapier-Subtyp zur weiteren Aggregatunterteilung. Wird im Konstruktor gesetzt. |
| `DateKind` | `AggregateDateKind` | 122 | Legt fest, ob Buchungs- oder Valutadatum aggregiert wird. Konstruktor-Default ist `AggregateDateKind.Booking` (`PostingAggregate.cs:75`). |
| `PeriodStart` | `DateTime` | 127 | Start des aggregierten Zeitraums. Der Konstruktor speichert `periodStart.Date` (`PostingAggregate.cs:83`). |
| `Period` | `AggregatePeriod` | 132 | Periodengranularität des Aggregats. Wird im Konstruktor gesetzt. |
| `Amount` | `decimal` | 137 | Aggregierter Betrag. Konstruktor-Initialwert ist `0m` (`PostingAggregate.cs:86`). `Add(decimal delta)` addiert positive oder negative Deltas (`PostingAggregate.cs:143-147`). |

### Betragsmutation von `PostingAggregate`

`Add(decimal delta)` ist die einzige in `PostingAggregate.cs` deklarierte Mutationsmethode für `Amount`. Bei `delta == 0m` kehrt die Methode ohne Änderung zurück; andernfalls wird `Amount += delta` ausgeführt und `Touch()` aufgerufen (`PostingAggregate.cs:139-148`).

`PostingAggregate` deklariert in der untersuchten Datei kein eigenes `OwnerUserId`-Feld. Die Klasse besitzt einen privaten parameterlosen Konstruktor (`PostingAggregate.cs:52`) und erbt von `Entity` (`PostingAggregate.cs:50`).
