# Enums

## `ConfirmationSeverity`
Datei: `FinanceManager.Web/Services/ConfirmationSeverity.cs`

| Wert | Bedeutung |
|------|-----------|
| `Default` | Standardbestätigung ohne besondere Betonung (Zeilen 8–9). |
| `Warning` | Warnung für potenziell folgenreiche Aktionen (Zeilen 11–12). |
| `Critical` | Kritische Bestätigung für destruktive oder irreversible Aktionen (Zeilen 14–15). |

## `PostingKind`
Datei: `FinanceManager.Shared/Dtos/Postings/PostingKind.cs`

| Wert | Bedeutung |
|------|-----------|
| `Bank` | Buchung mit Bezug zu einem Bankkonto (Zeilen 8–11). |
| `Contact` | Buchung mit Bezug zu einem Kontakt (Zeilen 13–16). |
| `SavingsPlan` | Buchung mit Bezug zu einem Sparplan (Zeilen 18–21). |
| `Security` | Buchung mit Bezug zu einem Wertpapier (Zeilen 23–26). |

## `SecurityPostingSubType`
Datei: `FinanceManager.Shared/Dtos/Securities/SecurityPostingSubType.cs`

| Wert | Bedeutung |
|------|-----------|
| `Buy` | Kauf. |
| `Sell` | Verkauf. |
| `Dividend` | Dividende. |
| `Fee` | Gebühr. |
| `Tax` | Steuer. |

## `ReversalValidationErrorKind`
Datei: `FinanceManager.Shared/Dtos/Postings/ReversalValidationErrorKind.cs`

| Wert | Bedeutung |
|------|-----------|
| `NotFound` | Buchung nicht gefunden (Zeilen 9–10). |
| `OwnerNotResolvable` | Besitzer nicht vollständig auflösbar (Zeilen 12–13). |
| `InconsistentOwners` | Buchung/Gruppe referenziert mehrere Besitzer (Zeilen 15–16). |
| `NotAuthorized` | Aufrufender Benutzer ist nicht Besitzer (Zeilen 18–19). |
| `AlreadyReversed` | Buchung ist bereits storniert (Zeilen 21–22). |
| `IsReversal` | Buchung ist selbst eine Storno-Buchung (Zeilen 24–25). |
| `PartiallyReversedGroup` | Mindestens ein Gruppenmitglied ist bereits storniert; All-or-nothing-Regel (Zeilen 27–28). |
| `NoBankDraftSource` | Gruppe enthält keine Bankbuchung mit Konto als Basis für den Storno-Auszugsentwurf (Zeilen 30–31). |
