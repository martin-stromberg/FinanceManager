# Enums – Kontakt-Mehrdeutigkeit

Aus der Anforderung ergibt sich kein zwingend neuer Enum. Falls die Trefferart (`Name`, `Alias`, Bank-Fallback o. ä.) als enum modelliert oder der Kontierungsstatus erweitert wird, ist nach Projektregel `EnumCoverageTests` zu ergänzen.

## Bestehende fachlich relevante Enums

### `StatementDraftEntryStatus`
Datei: `FinanceManager.Shared/Dtos/Statements/StatementDraftEntryStatus.cs` (Zeilen 6-16)

| Member | Wert | Bedeutung / Relevanz |
|--------|------|----------------------|
| `Open` | 0 | Eintrag ist offen und benötigt Klassifikation. Bei Mehrdeutigkeit soll der Eintrag gemäß Anforderung offen/unkontiert bleiben. |
| `Announced` | 1 | Vorgemerkter Eintrag; solche Entries werden in der automatischen Kontaktlogik übersprungen. |
| `Accounted` | 2 | Eintrag hat einen zugeordneten Kontakt. `MarkAccounted` setzt diesen Status zusammen mit `ContactId`. |
| `AlreadyBooked` | 3 | Bereits gebucht/Duplikat; wird von Reklassifikation und automatischer Zuordnung ausgenommen. |

Es existiert **kein** eigener Status wie `Ambiguous` oder `NeedsContactDisambiguation`. Die Anforderung beschreibt Mehrdeutigkeit aktuell nur als `Open` bzw. nicht kontiert plus Kandidatenanzeige.

### `ContactType`
Datei: `FinanceManager.Shared/Dtos/Contacts/ContactType.cs` (Zeilen 6-32)

| Member | Wert | Bedeutung / Relevanz |
|--------|------|----------------------|
| `Self` | 0 | Eigenkontakt; Self-Treffer werden kostenneutral kontiert und steuern u. a. Sparplan-Anzeige. |
| `Bank` | 1 | Bankkontakt; Fremdbank-Treffer werden auf Self + kostenneutral umgebogen, Bank-Fallback bei leerem Empfänger nutzt den Bankkontakt des Kontos. |
| `Person` | 2 | Natürliche Person; normale Kontakt-Kontierung. |
| `Organization` | 3 | Organisation/Unternehmen; normale Kontakt-Kontierung. |
| `Other` | 9 | Sonstiger Kontakt; normale Kontakt-Kontierung. |

`IsPaymentIntermediary` ist **kein** Enum-Wert, sondern ein boolsches Flag am `Contact`.

### `StatementDraftStatus`
Datei: `FinanceManager.Shared/Dtos/Statements/StatementDraftStatus.cs` (Zeilen 6-14)

| Member | Wert | Bedeutung / Relevanz |
|--------|------|----------------------|
| `Draft` | 0 | Entwurf ist offen/editierbar und kann klassifiziert werden. |
| `Committed` | 1 | Entwurf wurde committed; `ClassifyAsync` filtert solche Entwürfe aus. |
| `Expired` | 2 | Entwurf ist abgelaufen; nicht mehr Teil der regulären Verarbeitung. |

## Enum-Coverage

Datei: `FinanceManager.Tests/Common/EnumCoverageTests.cs`

Der Test assertiert jeweils die vollständige Memberliste von Enums. Bereits abgedeckt und im Kontext sichtbar:

- `BankPostingType` (Zeilen 198-204),
- `StatementDraftStatus` (Zeilen 304-308).

`StatementDraftEntryStatus` und `ContactType` haben derzeit keinen eigenen Coverage-Test in dieser Datei. Die Projektregel in `AGENT.md` betrifft neue Enum-Mitglieder: Falls für diese Anforderung z. B. eine Match-Art oder ein Mehrdeutigkeitsstatus als Enum eingeführt wird, muss ein entsprechender Test ergänzt werden. Wird nur eine DTO-/String-Struktur ohne neuen Enum gewählt, ist keine Coverage-Änderung erforderlich.
