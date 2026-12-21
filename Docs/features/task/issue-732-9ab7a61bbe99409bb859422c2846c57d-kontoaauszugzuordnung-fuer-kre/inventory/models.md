# Datenmodell und Enum

## StatementDraft

Datei: `FinanceManager.Domain/Statements/StatementDraft.cs`. Konstruktor setzt `OwnerUserId` über `Guards.NotEmpty`.

| Eigenschaft | Typ | Zweck |
|---|---|---|
| OwnerUserId | Guid | Besitzer |
| DetectedAccountId | Guid? | Zugeordnetes Bankkonto |
| Status | StatementDraftStatus | Offener/gebuchter Zustand |
| UploadGroupId | Guid? | Zusammengehörige Importteile |
| Entries | Sammlung | Auszugzeilen |

`StatementDraftEntry.SplitDraftId` bezeichnet den zugeordneten Auszug. `AssignSplitDraft` ermöglicht auch direkte Domain-Zuordnung in Testseeds, ohne Serviceprüfung.

## StatementDraftDto

Datei: `FinanceManager.Shared/Dtos/Statements/StatementDraftDto.cs`. Enthält `DetectedAccountId`, aber keinen Kontotyp. Zusätzlich `DraftId`, `OriginalFileName`, `Description`, `Status`, `TotalAmount`, `IsSplitDraft`, `ParentDraftId`, `ParentEntryId`, `ParentEntryAmount`, `UploadGroupId`, `Entries` und optional `IsPreliminary = false`.

## AccountType

Datei: `FinanceManager.Shared/Dtos/Accounts/AccountType.cs`. Relevant: `Giro`, `Savings`, `CreditCard`. Kontotyp ist am `Account.Type` verfügbar; die Zuordnung ist über `StatementDraft.DetectedAccountId` auflösbar. Keine neuen persistierten Felder oder Enum-Mitglieder durch den Auftrag verlangt.
