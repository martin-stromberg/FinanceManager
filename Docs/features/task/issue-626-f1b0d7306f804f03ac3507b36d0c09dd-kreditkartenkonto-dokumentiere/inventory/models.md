# Datenmodell — Bestandsaufnahme

## `Account`
Datei: `FinanceManager.Domain/Accounts/Account.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Type` | `AccountType` | Kontotyp (`Giro`, `Savings`, `CreditCard`); im Konstruktor gesetzt (Zeile 17), änderbar über `SetType` (Zeile 112); Teil von `AccountBackupDto` (Zeile 198) |

## `StatementDraft`
Datei: `FinanceManager.Domain/Statements/StatementDraft.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `DetectedAccountId` | `Guid?` | Erkanntes/zugeordnetes Konto; `CreditCard`-Zuordnung löst die Sonderregeln aus |
| `UploadGroupId` | `Guid?` | Gemeinsame Upload-Gruppe mehrerer Entwürfe eines Uploads (Zeile 101; `private set`, Belegung Zeilen 109–111). Grundlage der Split-Gruppenbildung: alle Entwürfe derselben `UploadGroupId` bilden die Split-Gruppe |
| `Entries` | Auflistung `StatementDraftEntry` | Entwurfszeilen; Split-Verknüpfung liegt auf der **Zeile**, nicht auf dem Entwurf |
| `Status` | `StatementDraftStatus` | `Draft`/`Committed`; nur `Draft` ist editier-/buchbar |

`UploadGroupId` ist Teil von `StatementDraftBackupDto` (Zeile 224) und wird beim Backup-Restore übernommen (Zeile 248).

## `StatementDraftEntry` (in `FinanceManager.Domain/Statements/StatementDraft.cs`)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `SplitDraftId` | `Guid?` | Zeile 395, `private set`. Verweis auf den Kind-Entwurf („Split-Entwurf"), der indirekt über diese Eltern-Zeile gebucht wird |
| `ContactId` | `Guid?` | Zugeordneter Kontakt; Voraussetzung für Split-Zuordnung (muss `IsPaymentIntermediary` sein) |
| `Amount` | `decimal` | Betrag der Zeile; muss der Summe der Split-Gruppen-Zeilen entsprechen (`SPLIT_AMOUNT_MISMATCH`) |

Methoden:

| Methode | Beschreibung |
|---------|--------------|
| `AssignSplitDraft(Guid splitDraftId)` (Zeile 544) | Setzt `SplitDraftId`; wirft `InvalidOperationException("Split draft already assigned.")`, wenn bereits gesetzt (Zeilen 546–550) → einmalige Verknüpfbarkeit auf Domänenebene |
| `ClearSplitDraft()` (Zeile 557) | Entfernt `SplitDraftId` (Zeilen 559–561) |

Persistenz: `SplitDraftId` ist indizierte FK-Spalte auf `StatementDraftEntries` (`AppDbContext.cs:641-650`, gefilterter Index `[SplitDraftId] IS NOT NULL`, FK Zeile 2673 im ModelSnapshot); Teil von `StatementDraftEntryBackupDto` (Zeile 643) und wird beim Setup-Import auf die gemappte Entwurfs-ID umgesetzt (`SetupImportService.cs:894,1457`).

## `Contact`
Datei: `FinanceManager.Domain/Contacts/Contact.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `IsPaymentIntermediary` | `bool` | Zeile 57, `private set`; kennzeichnet einen Zahlungsvermittler (z. B. Kreditkarten-Abbucher). Konstruktor-Parameter `isPaymentIntermediary` (Zeile 26), Setter `SetPaymentIntermediary(bool)` (Zeile 108), Teil von `ContactBackupDto` (Zeile 136) |

Wirkung: Nur Zeilen, deren Kontakt `IsPaymentIntermediary == true` ist, dürfen eine Split-Zuordnung tragen (`SetEntrySplitDraftAsync`), lösen sonst `INTERMEDIARY_NO_SPLIT` in der Validierung aus und erzeugen bei der Buchung den Null-Betrag-Bankposten mit Rekursion in die Split-Gruppe (`BookSplitDraftGroupAsync`, Zeile 2835).

## DTOs (`FinanceManager.Shared/Dtos/Statements/`)

| DTO | Datei | Relevante Member |
|-----|-------|------------------|
| `StatementDraftDto` | `StatementDraftDto.cs` | `IsSplitDraft` (Zeile 16), `ParentDraftId`, `ParentEntryId`, `ParentEntryAmount` (17–19), `UploadGroupId` (20), `DetectedAccountId` (11) |
| `StatementDraftDetailDto` | `StatementDraftDetailDtos.cs` | gleiche Split-Felder (Zeilen 14–17) |
| `StatementDraftEntryDto` | `StatementDraftEntryDto.cs` | `SplitDraftId` (Zeile 23), `ContactId` (20), `Amount` (12) |
| `StatementDraftEntryDetailDto` | `StatementDraftEntryDetailDto.cs` | `SplitSum`, `Difference` (Zeilen 23–24) — Summe der Split-Gruppe bzw. Differenz zum Eltern-Betrag |
| `StatementDraftSetSplitDraftRequest` | `StatementDraftSetSplitDraftRequest.cs` | `SplitDraftId` (Zeile 8) |
| `StatementDraftSetEntrySplitDraftResultDto` | `StatementDraftSetEntrySplitDraftResultDto.cs` | `Entry`, `SplitSum`, `Difference` (Zeile 13) |
| `StatementDraftSaveEntryAllRequest` | `StatementDraftSaveEntryAllRequest.cs` | `SplitDraftId` (Zeile 31), `ClearSplit` (32) — Split-Zuordnung auch über den Sammel-Speicherpfad |

## Betroffene Dokumentations-„Modelle" (Hilfe-Tabellen)

- `Docs/help/konten-und-buchungen/datenmodell.md:13` — Zeile `| Type | AccountType | Kontotyp |` vorhanden, aber **ohne Enum-Werte**.
- `Docs/help/kontoauszuege-und-import/datenmodell.md:18-32` — `StatementDraftEntry`-Tabelle vorhanden, **`SplitDraftId` fehlt**; `StatementDraft`-Tabelle (Zeilen 11–16) enthält `UploadGroupId` bereits.
