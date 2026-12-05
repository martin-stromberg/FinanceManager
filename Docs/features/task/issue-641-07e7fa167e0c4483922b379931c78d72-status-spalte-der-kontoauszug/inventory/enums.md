## `StatementDraftEntryStatus`
Datei: `FinanceManager.Shared/Dtos/Statements/StatementDraftEntryStatus.cs` (Namespace `FinanceManager.Shared.Dtos.Statements`, Zeilen 6–16)

| Wert | Bedeutung |
|------|-----------|
| `Open` (= 0) | Eintrag ist offen und muss klassifiziert werden. |
| `Announced` (= 1) | Eintrag ist angekündigt und wartet auf Verarbeitung. |
| `Accounted` (= 2) | Eintrag hat einen zugeordneten Kontakt. |
| `AlreadyBooked` (= 3) | Eintrag wurde bereits gebucht und als Duplikat erkannt. |

Verwendung in der Eintragstabelle (ViewModel): `StatementDraftEntriesListViewModel` liest den Wert in `IsRowEditable` (Zeile 76), in `BuildRecords` (Zeile 603, `isMuted`) und in `BuildMobileRows` (Zeile 682, nur `Open`). Die Desktop-Zelle (Zeile 615) verwendet `i.Status.ToString()` und umgeht damit die Ressourcenschlüssel.
