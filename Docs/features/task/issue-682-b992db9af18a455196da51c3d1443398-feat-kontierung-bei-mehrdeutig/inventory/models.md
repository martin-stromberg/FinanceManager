# Datenmodell und DTOs – Kontakt-Mehrdeutigkeit bei Kontoauszugsentwürfen

Die automatische Kontakt-Kontierung nutzt vorhandene Kontakt-, Alias- und Kontoauszugs-Entitäten. Es existiert derzeit **kein** persistiertes oder transportiertes Modell für Kontakt-Kandidaten bzw. Mehrdeutigkeiten.

## Persistierte Entitäten

### `StatementDraftEntry`
Datei: `FinanceManager.Domain/Statements/StatementDraft.cs` (Klassenbeginn Zeile 266)

`StatementDraftEntry` ist die zentrale Verarbeitungseinheit der Anforderung. Die Klasse liegt zusammen mit `StatementDraft` in derselben Datei.

| Eigenschaft | Typ | Beschreibung / Bedeutung für diese Anforderung |
|-------------|-----|-----------------------------------------------|
| `Id` | `Guid` (von `Entity`) | Eintrags-ID; Schlüssel für Detailkarte, Klassifikations- und Kontakt-Endpunkte. |
| `DraftId` | `Guid` | Verweis auf den besitzenden Entwurf (Zeile 320). |
| `EntryNumber` | `int` | Eintragsnummer im Entwurf (Zeile 325). |
| `BookingDate` | `DateTime` | Buchungsdatum (Zeile 330); für Duplikat-/Nachbarlogik, nicht für Kontaktmatching. |
| `ValutaDate` | `DateTime?` | Valutadatum (Zeile 335). |
| `Amount` | `decimal` | Betrag (Zeile 340). |
| `Subject` | `string` | Betreff/Verwendungszweck (Zeile 345); Matchinggrundlage bei Payment-Intermediary-Zweitphase und Known-Contact-Katalog. |
| `RecipientName` | `string?` | Empfängername aus dem Kontoauszug (Zeile 350); primäre Matchinggrundlage der Kontakt-Kontierung. |
| `CurrencyCode` | `string` | Währung, Default `EUR` (Zeile 355). |
| `BookingDescription` | `string?` | Längere Buchungsbeschreibung (Zeile 360); aktuell nicht Teil des direkten Kontakt-Matchings, aber Teil des Known-Contact-Katalog-Matchings. |
| `IsAnnounced` | `bool` | Vorgemerkter Umsatz (Zeile 365); beeinflusst Reset-/Statusverhalten. |
| `Status` | `StatementDraftEntryStatus` | Verarbeitungsstatus (Zeile 370); `Accounted` bedeutet kontiert. |
| `ContactId` | `Guid?` | Zugeordneter Kontakt (Zeile 375); derzeit ein einzelner Wert, keine Kandidatenliste. |
| `SavingsPlanId` | `Guid?` | Zugeordneter Sparplan (Zeile 380). |
| `ArchiveSavingsPlanOnBooking` | `bool` | Sparplan-Archivierung beim Buchen (Zeile 385). |
| `IsCostNeutral` | `bool` | Kostenneutralitätsflag (Zeile 390); wird durch Self-/Fremdbank-Sonderlogik gesetzt. |
| `SplitDraftId` | `Guid?` | Split-Beziehung (Zeile 395). |
| `SecurityId`, `SecurityTransactionType`, `SecurityQuantity`, `SecurityFeeAmount`, `SecurityTaxAmount` | diverse | Wertpapierdaten (Zeilen 400-420); Kontaktbelegung beeinflusst, ob Security-Matching läuft. |
| `PostingType` | `BankPostingType` | Ermittelte/manuelle Postenart (Zeile 425). |
| `IsPostingTypeManual` | `bool` | Schutz der manuellen Postenart vor Automatik (Zeile 430). |

Relevante Methoden:

| Methode | Zeilen | Kurzbeschreibung |
|---------|--------|------------------|
| `MarkAccounted(Guid)` | 484-489 | Setzt `ContactId` und `Status = Accounted`. |
| `ClearContact()` | 494-502 | Entfernt `ContactId` und setzt Status auf `Open` oder `Announced` (außer `AlreadyBooked`). |
| `ResetOpen()` | 507-512 | Setzt Status auf `Open`/`Announced` und `IsCostNeutral=false`; **löscht nicht** `ContactId`. |
| `MarkCostNeutral(bool)` | 518-521 | Setzt das Kostenneutralitätsflag ohne `Touch()`. |
| `AssignContactWithoutAccounting(Guid)` | 570-575 | Setzt nur `ContactId`, ohne den Status auf `Accounted` zu ändern; aktuell für Payment-Intermediary-Ersttreffer und Backup-Import verwendet. |
| `MarkNeedsCheck()` | 607-611 | Setzt Status explizit auf `Open`; keine Kontaktlogik. |

### `Contact`
Datei: `FinanceManager.Domain/Contacts/Contact.cs`

| Eigenschaft | Typ | Beschreibung / Bedeutung |
|-------------|-----|--------------------------|
| `OwnerUserId` | `Guid` | Besitzerbezug; alle Klassifikationsabfragen filtern darauf (Zeilen 21, 32). |
| `Name` | `string` | Anzeigename und Contains-Matchinggrundlage (Zeilen 22, 37). |
| `Type` | `ContactType` | Steuert Self-/Bank-Sonderlogik (Zeile 42). |
| `CategoryId` | `Guid?` | Kontaktkategorie (Zeile 47), nicht matchingrelevant. |
| `Description` | `string?` | Beschreibung (Zeile 52), nicht matchingrelevant. |
| `IsPaymentIntermediary` | `bool` | Payment-Intermediary-Flag für die zweiphasige Kontaktlogik (Zeilen 26, 57). |
| `SymbolAttachmentId` | `Guid?` | Symbol (Zeile 62), nicht matchingrelevant. |

### `AliasName`
Datei: `FinanceManager.Domain/Contacts/AliasName.cs`

| Eigenschaft | Typ | Beschreibung / Bedeutung |
|-------------|-----|--------------------------|
| `ContactId` | `Guid` | Zugehöriger Kontakt (Zeile 24). |
| `Pattern` | `string` | Wildcard-Muster für Matching (Zeile 30). In der Klassifikation werden `*` als beliebige Zeichenfolge und `?` als Einzelzeichen auf Regex abgebildet. |

### `StatementDraft`
Datei: `FinanceManager.Domain/Statements/StatementDraft.cs` (Klassenbeginn Zeile 11)

Für diese Anforderung vor allem als Aggregat und Kontext relevant: `Entries` werden kaskadenhaft gelöscht und pro Entwurf klassifiziert. `DetectedAccountId` bestimmt `bankContactId`, Posting-Rules und Security-Verarbeitung. Der Entwurfsstatus `Committed` schließt Reklassifikation aus.

## DTOs und UI-Modelle

### `StatementDraftEntryDetailDto`
Datei: `FinanceManager.Shared/Dtos/Statements/StatementDraftEntryDetailDto.cs` (Zeilen 1-20)

Positional Record:

```csharp
public sealed record StatementDraftEntryDetailDto(
    Guid DraftId,
    string OriginalFileName,
    StatementDraftEntryDto Entry,
    Guid? PrevEntryId,
    Guid? NextEntryId,
    Guid? NextOpenEntryId,
    decimal? SplitSum,
    decimal? Difference,
    Guid? BankContactId
);
```

| Member | Typ | Beschreibung / Bedeutung |
|--------|-----|--------------------------|
| `DraftId` | `Guid` | Entwurfs-ID der Detailkarte. |
| `OriginalFileName` | `string` | Anzeige-/Kontextinformation. |
| `Entry` | `StatementDraftEntryDto` | Vollständiger Eintrag. |
| `PrevEntryId` / `NextEntryId` / `NextOpenEntryId` | `Guid?` | Navigation auf der Detailkarte. |
| `SplitSum` / `Difference` | `decimal?` | Split-Auswertung. |
| `BankContactId` | `Guid?` | Bankkontakt des erkannten Kontos; steuert u. a. Security-Editierbarkeit. |

Es gibt **keinen** Member für Kontakt-Kandidaten. Erzeugt wird der Record positional an genau einer Produktivstelle (`FinanceManager.Web/Controllers/StatementDraftsController.cs:468`) sowie in mehreren Tests. Bei einer Erweiterung ist daher die Binary-/Source-Kompatibilität zu beachten: neue positional Parameter müssen am Ende Defaults erhalten, oder das Modell sollte eine init-only Property verwenden.

### `StatementDraftEntryDto`
Datei: `FinanceManager.Shared/Dtos/Statements/StatementDraftEntryDto.cs` (Zeilen 1-34)

Positional Record mit den Kernfeldern des Eintrags. Besonders relevant:

| Member | Typ | Beschreibung |
|--------|-----|--------------|
| `Subject` | `string` | Matchinggrundlage in der Payment-Intermediary-Zweitphase. |
| `RecipientName` | `string?` | Primäre Matchinggrundlage. |
| `BookingDescription` | `string?` | Derzeit nur indirekt über Known-Contact-Katalog relevant. |
| `Status` | `StatementDraftEntryStatus` | Kontierungszustand. |
| `ContactId` | `Guid?` | Aktuell zugeordneter Kontakt; kein Kandidatenmodell. |
| `PostingType`, `IsPostingTypeManual` | `BankPostingType`, `bool` | Bereits als trailing Default-Parameter erweitert worden (`PostingType = BankPostingType.Unspecified`, `IsPostingTypeManual = false`). |
| `BudgetImpact` | `BudgetImpactEvaluationDto?` | init-only Zusatzproperty, Beispiel für nicht-positionale DTO-Erweiterung. |

### `ContactDto`
Datei: `FinanceManager.Shared/Dtos/Contacts/ContactDto.cs` (Zeile 14)

`public sealed record ContactDto(Guid Id, string Name, ContactType Type, Guid? CategoryId, string? Description, bool IsPaymentIntermediary, Guid? SymbolAttachmentId);`

Das allgemeine Kontakt-Lookup verwendet aktuell nur `Id` und `Name`. Für eine Kandidatenanzeige reicht dies minimal aus; die Anforderung nennt optional zusätzlich Match-Art oder gefundenes Muster. Dafür existiert noch kein eigenes DTO (z. B. `ContactCandidateDto`).

### `StatementDraftSetContactRequest` und `StatementDraftSaveEntryAllRequest`
Dateien:
- `FinanceManager.Shared/Dtos/Statements/StatementDraftSetContactRequest.cs` (Zeilen 1-11)
- `FinanceManager.Shared/Dtos/Statements/StatementDraftSaveEntryAllRequest.cs` (Zeilen 1-34)

Die manuelle Kontakt-Auswahl wird bereits über zwei Wege übertragen: den Einzelendpunkt mit `Guid? ContactId` sowie den atomaren `save-all`-Request. Beide bleiben für die Auflösung einer Mehrdeutigkeit maßgeblich; die Auswahl selbst benötigt keine neue manuelle API-Semantik.

### `CardField`
Datei: `FinanceManager.Web/ViewModels/Common/ListRendering.cs` (Klassenbeginn Zeile 147)

Lookup-relevante Member:

| Eigenschaft | Typ | Beschreibung |
|-------------|-----|--------------|
| `LookupType` | `string?` | z. B. `"Contact"`; Dispatch-Schlüssel in `QueryLookupAsync` (Zeilen 184-187). |
| `LookupFilter` | `string?` | optionaler Filter wie `Type=Bank` (Zeilen 194-197). |
| `ValueId` | `Guid?` | ausgewählte Lookup-Id (Zeilen 204-207). |
| `AllowAdd` | `bool` | Add-Button neben Lookup (Zeilen 209-212). |

### `BaseViewModel.LookupItem`
Datei: `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs` (Zeile 275)

`public sealed record LookupItem(Guid Key, string Name, string? RawValue = null);`

Die Lookup-Oberfläche benötigt technisch nur diese Form. Kandidaten können daher clientseitig als `LookupItem` abgebildet werden; Match-Art/Muster müssten entweder in `Name` eingebettet oder das UI-Modell erweitert werden.

## Backup-/Persistenz-Randbedingungen

### `StatementDraftEntryBackupDto`
Datei: `FinanceManager.Domain/Statements/StatementDraft.cs` (Zeilen 613-660)

Der Backup-Record enthält den vollständigen serialisierbaren Eintragszustand inklusive `ContactId`, aber keine Kandidaten. Bei `PostingType` und `IsPostingTypeManual` ist das projekttypische Altbackup-Muster bereits umgesetzt: trailing Default-Parameter (`PostingType = null`, `IsPostingTypeManual = false`).

Wenn Kontakt-Kandidaten persistiert werden, gelten zwingend:

- neues Feld an `StatementDraftEntry` plus EF-Migration ausschließlich per `dotnet ef migrations add`,
- Aufnahme in `StatementDraftEntryBackupDto` mit Default-Wert,
- Erweiterung von `ToBackupDto()` und `AssignBackupDto()`,
- Import-/Remapping-Behandlung in `SetupImportService`,
- Backup-/Restore-Tests.

### EF-Konfiguration
Datei: `FinanceManager.Infrastructure/AppDbContext.cs`

`StatementDraftEntry` wird in mehreren komplementären `modelBuilder.Entity<StatementDraftEntry>`-Blöcken konfiguriert:

- Zeilen 587-593: `Subject`, `PostingType`, `IsPostingTypeManual`, Index `(DraftId, BookingDate)`.
- Zeilen 639-652: Split-Beziehung und gefilterter Unique-Index auf `SplitDraftId`.
- Zeilen 711-719: Security-Shadow-/Feld-Konfiguration und `SecurityId`-Index.

Ein persistiertes Kandidatenmodell wäre hier zusätzlich zu konfigurieren. Bei einer eigenen Collection/Kindtabelle wären Owner-/Besitzerpfad und Cascade-Verhalten gesondert zu prüfen; bei serialisiertem JSON-Feld wären Abfragbarkeit und Backup-Kompatibilität gesondert zu bewerten.

### Backup-Export und -Import

- `FinanceManager.Infrastructure/Backups/BackupService.cs:655-812` exportiert `StatementDrafts` und `StatementDraftEntries`; beide Sektionen stehen bereits in `RequiredDataProperties` (Zeilen 40-41).
- `FinanceManager.Infrastructure/Setup/SetupImportService.cs:866-899` importiert Entries mit ID-Remapping. Ein gemappter Kontakt wird per `AssignContactWithoutAccounting(mappedC)` gesetzt (Zeile 890); der Status stammt aus dem Konstruktor/Backup-DTO und wird nicht erneut aus der Kontaktzuordnung abgeleitet.
- Zeilen 1446-1462 zeigen eine weitere Apply-/Remapping-Phase für `StatementDraftEntries`.

Die bestehende Importlogik ist ein konkreter Nachweis, dass neue Kontakt-bezogene Felder nicht automatisch „mitlaufen": Jede Persistenzentscheidung muss Backup/Restore explizit mitnehmen.
