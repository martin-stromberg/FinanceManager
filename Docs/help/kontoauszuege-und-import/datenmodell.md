← [Zurück zur Übersicht](index.md)

# Kontoauszüge und Import — Datenmodell

## Entitäten

### `StatementDraft`

| Eigenschaft | Typ | Beschreibung |
|-------------|-----|--------------|
| `Id` | `Guid` | Draft-ID |
| `OwnerUserId` | `Guid` | Eigentümer |
| `OriginalFileName` | `string` | Ursprünglicher Dateiname |
| `DetectedAccountId` | `Guid?` | Erkannte Kontozuordnung |
| `Status` | `StatementDraftStatus` | Draft-Status |
| `UploadGroupId` | `Guid?` | Gruppierung bei Massenimport; Grundlage der Split-Gruppenbildung — alle Entwürfe derselben `UploadGroupId` bilden die Split-Gruppe; bei `null` besteht die Split-Gruppe nur aus dem Entwurf selbst |

### `StatementDraftEntry`

| Eigenschaft | Typ | Beschreibung |
|-------------|-----|--------------|
| `DraftId` | `Guid` | Zugehöriger Draft |
| `EntryNumber` | `int` | Zeilennummer |
| `BookingDate` | `DateTime` | Buchungsdatum |
| `Amount` | `decimal` | Betrag |
| `Subject` | `string` | Verwendungszweck |
| `ContactId` | `Guid?` | Zugeordneter Kontakt |
| `IsContactManual` | `bool` | Provenienz der Kontaktzuordnung: `true` bei expliziter Benutzer-/Auftragszuordnung, die bei erneuter Klassifizierung geschützt ist; `false` für automatische Zuordnungen und Altdaten ohne Provenienzangabe |
| `SavingsPlanId` | `Guid?` | Zugeordneter Sparplan |
| `SecurityId` | `Guid?` | Zugeordnetes Wertpapier |
| `SplitDraftId` | `Guid?` | Verweis auf den Split-Entwurf (Kind-Entwurf, z. B. Kreditkartenabrechnung), der indirekt über diese Eltern-Zeile gebucht wird — die Verknüpfung liegt auf der Zeile, nicht auf dem Entwurf |
| `PostingType` | `BankPostingType` | Ermittelte/gesetzte Postenart (`Inflow`, `Outflow`, `Interest`, `Tax`); `Unspecified` vor der ersten Klassifizierung |
| `IsPostingTypeManual` | `bool` | `true`, wenn die Postenart manuell gesetzt wurde — schützt vor Überschreiben durch Klassifizierung |
| `Status` | `StatementDraftEntryStatus` | Bearbeitungsstatus |

Die Spalte `IsContactManual` wird durch die EF-Migration `AddStatementDraftEntryContactManual` mit Default `false` eingeführt. `StatementDraftEntryBackupDto` exportiert und importiert das Feld; beim Einlesen alter Backups ohne diese Angabe greift der DTO-Default `false`. Kontaktkandidaten einer Mehrdeutigkeit sind dagegen bewusst nicht persistent und erscheinen nicht als Tabelle oder Kindentität — sie werden bei Bedarf aktuell neu berechnet.

## Beziehungen

- Ein `StatementDraft` enthält viele `StatementDraftEntry`-Zeilen.
- Eine `StatementDraftEntry`-Zeile kann über `SplitDraftId` auf einen anderen `StatementDraft` (Split-Entwurf) verweisen.
- Beim Buchen entstehen daraus `Posting`-Einträge.

## Diagramm

```mermaid
erDiagram
    STATEMENT_DRAFT ||--o{ STATEMENT_DRAFT_ENTRY : "enthaelt"
    STATEMENT_DRAFT_ENTRY }o--o| STATEMENT_DRAFT : "Split-Entwurf"
    STATEMENT_DRAFT_ENTRY }o--|| ACCOUNT : "wird gebucht auf"
    STATEMENT_DRAFT_ENTRY }o--o| CONTACT : "optional"
    STATEMENT_DRAFT_ENTRY }o--o| SAVINGS_PLAN : "optional"
    STATEMENT_DRAFT_ENTRY }o--o| SECURITY : "optional"
```
