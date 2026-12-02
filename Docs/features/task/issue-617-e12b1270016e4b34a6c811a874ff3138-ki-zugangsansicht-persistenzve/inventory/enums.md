# Enum-Bestand – MCP-Zugangskarte

Alle MCP-Enums werden persistent und in DTOs als `short` transportiert. Die Wertelisten sind laut XML-Kommentaren normativ und dürfen nicht ohne Konzeptänderung erweitert werden. `FinanceManager.Tests/Common/EnumCoverageTests.cs` assertiert die vollständige Memberliste; neue Enum-Mitglieder würden ohne Testanpassung sofort auffallen. Für Issue #617 sind aktuell keine neuen Enum-Mitglieder erkennbar.

## 1. `McpAccessLevel` (`FinanceManager.Domain/Mcp/McpAccessLevel.cs`)

| Wert | Member | Fachliche Bedeutung |
|---:|---|---|
| 0 | `Analyse` | Read-only-Analysezugriff auf alle Datentypen. |
| 1 | `Assistent` | Read + Suggest auf allen Datentypen. |
| 2 | `Sachbearbeiter` | Read/Suggest plus begrenzte Complete/Modify/Create-Rechte auf Kontoauszugsentwürfen und unterstützenden Stammdaten. |
| 3 | `Buchhalter` | vollständiges F3-Profil; Buchung/Löschung abhängig vom Genehmigungsmodus. |
| 4 | `Individuell` | individuell persistierte Scope-Zeilen. |

Testabdeckung: `EnumCoverageTests.cs:417-423`.

Relevanz für die Aufgabe:

- Nur `Individuell` erlaubt persistierte `McpAccessScope`-Zeilen.
- Pending-Leveländerungen beeinflussen potenziell Editierbarkeit der Matrix und die PreApproved-Prüfung.
- Beim Wechsel weg von `Individuell` löscht die Domain persistierte Scope-Zeilen (`McpAccess.Update`, `McpAccess.cs:181-184`).

## 2. `McpApprovalMode` (`FinanceManager.Domain/Mcp/McpApprovalMode.cs`)

| Wert | Member | Fachliche Bedeutung |
|---:|---|---|
| 0 | `PerAction` | jede genehmigungspflichtige Aktion benötigt eine Einzelgenehmigung. |
| 1 | `PreApproved` | genehmigungspflichtige Aktionen sind dauerhaft vorab genehmigt. |
| 2 | `Granular` | gespeicherte Approval-Grant-Tupel steuern Vorabfreigaben; nicht abgedeckte Fälle verhalten sich wie `PerAction`. |

Testabdeckung: `EnumCoverageTests.cs:469-473`.

Relevanz:

- Der Grant-Bereich wird aktuell nur beim persistierten Modus `Granular` angezeigt (`McpRightsEditor.razor:31-33`).
- Der Wechsel zu `PreApproved` ist sicherheitsrelevant und wird beim zentralen Speichern kritisch bestätigt, wenn das resultierende Profil `Book` oder `Delete` enthält.
- Grants bleiben auch bei anderen Modi persistiert, sind dann aber fachlich inert (`McpAccess.cs:137-143`).

## 3. `McpAccessStatus` (`FinanceManager.Domain/Mcp/McpAccessStatus.cs`)

| Wert | Member | Fachliche Bedeutung |
|---:|---|---|
| 0 | `Active` | Zugang aktiv, sofern nicht abgelaufen. |
| 1 | `Deactivated` | vorübergehend deaktiviert; Tokens werden abgelehnt. |
| 2 | `Revoked` | terminaler Widerruf; Reaktivierung nur durch neue Tokenrotation. |

Testabdeckung: `EnumCoverageTests.cs:489-493`.

Relevanz:

- Bei `Revoked` sind Kartenfelder nicht editierbar (`McpAccessCardViewModel.cs:675`) und Matrixzellen werden ebenfalls gesperrt (`McpRightsEditor.razor:16-17`).
- Token-/Statusaktionen bleiben sofort wirksame Einzelaktionen und gehören nicht zum Pending-Modell.

## 4. `McpRightKind` (`FinanceManager.Domain/Mcp/McpRightKind.cs`)

| Wert | Member | Fachliche Bedeutung |
|---:|---|---|
| 0 | `Read` | Lesen, Listen, Exportieren. |
| 1 | `Suggest` | Vorschläge erzeugen, ohne sie zu persistieren. |
| 2 | `Complete` | Entwurfsdaten vervollständigen. |
| 3 | `Modify` | bestehende Datensätze ändern. |
| 4 | `Create` | neue Datensätze über reguläre Domänenpfade erzeugen. |
| 5 | `Book` | Entwürfe buchen/commiten. |
| 6 | `Delete` | Datensätze löschen inklusive Reversal-Semantik. |

Testabdeckung: `EnumCoverageTests.cs:455-463`.

Relevanz:

- Matrixspalten stammen aus `McpAccessOptionsDto.RightKinds` und werden gegen `AllowedRights` der F3-Matrix gerendert.
- Nicht-Read-Rechte implizieren `Read` im selben Datentyp; der Editor setzt dies beim Anklicken automatisch, der Service erzwingt es hart.
- Grantbar sind nur `Read`, `Complete`, `Modify`, `Create`.
- `Book`/`Delete` sind für die PreApproved-Critical-Prüfung relevant.

## 5. `McpDataType` (`FinanceManager.Domain/Mcp/McpDataType.cs`)

| Wert | Member |
|---:|---|
| 0 | `Accounts` |
| 1 | `AccountTypes` |
| 2 | `StatementImports` |
| 3 | `StatementDrafts` |
| 4 | `Postings` |
| 5 | `Contacts` |
| 6 | `ContactCategories` |
| 7 | `SavingsPlans` |
| 8 | `SavingsPlanCategories` |
| 9 | `Securities` |
| 10 | `SecurityCategories` |
| 11 | `Budgets` |
| 12 | `BudgetCategories` |
| 13 | `BudgetRules` |
| 14 | `Reports` |
| 15 | `KpiConfigurations` |
| 16 | `Attachments` |
| 17 | `AttachmentCategories` |
| 18 | `Administration` |

Testabdeckung: `EnumCoverageTests.cs:429-449`.

Relevanz:

- `Administration` ist ein Installationsscope und wird Nicht-Admins in Options/Profilen nicht angeboten bzw. serverseitig hart abgelehnt.
- Die Matrix hat 19 Datenzeilen; der Kommentar in `McpRightsEditor.razor:8-11` spricht noch von 18 Datentypen, was vermutlich ein veralteter UI-Kommentar ist.
- Filterdimensionen sind keine eigenen Enum-Werte, sondern stabile Strings in `McpAccessOptionsDto.FilterDimensions`:
  - `AccountTypes`
  - `ContactCategories`
  - `SecurityCategories`
  - `SavingsPlanCategories`
  - `AttachmentCategories`

## 6. Weitere benachbarte Enum: `McpAccessVerdict`

`McpAccessVerdict` liegt nicht unter `Domain/Mcp` als persistierter Enum, sondern in `FinanceManager.Application/Mcp/IMcpScopeEvaluator.cs:8-21`:

| Wert | Member | Bedeutung |
|---:|---|---|
| 0 | `Allowed` | Zugriff erlaubt. |
| 1 | `Denied` | Scope/Filter/Lid verweigert Zugriff. |
| 2 | `NotFound` | Datensatz ist für den Besitzer nicht sichtbar; 404-Semantik. |

Er ist für die Kartenpersistenz nicht direkt relevant, bestätigt aber die serverseitige Auswertung als verbindliche Wahrheit.

## 7. Enum-Parsing in der Karten-UI

Die Enum-Selects liefern je nach Lokalisierung rohe Membernamen oder lokalisierte Texte. `McpAccessCardViewModel.TryParseLocalizedEnum` (`McpAccessCardViewModel.cs:179-198`) versucht zuerst `Enum.TryParse` und vergleicht danach mit `EnumType_{Type}_{Member}`-Ressourcen. Diese Hilfslogik wird für `McpAccessLevel` und `McpApprovalMode` beim zentralen Speichern und für den individuellen Sonderfall verwendet.
