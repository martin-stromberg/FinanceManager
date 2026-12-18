# Datenmodell

## `Posting`
Datei: `FinanceManager.Domain/Postings/Posting.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `SourceId` | `Guid` | Quell-/Importreferenz; Pflichtwert (Zeilen 168–171). |
| `GroupId` | `Guid` | Gruppiert zusammengehörige Buchungen; Ausgangspunkt der All-or-nothing-Stornierung (Zeilen 173–177). |
| `Kind` | `PostingKind` | Fachlicher Zielbereich der Buchung (Zeilen 179–183). |
| `AccountId`, `ContactId`, `SavingsPlanId`, `SecurityId` | `Guid?` | Optionale Zielreferenzen; mindestens eine muss gesetzt sein (Zeilen 185–211). |
| `BookingDate`, `ValutaDate` | `DateTime` | Buchungs- bzw. Valutadatum (Zeilen 212–221). |
| `Amount` | `decimal` | Buchungsbetrag; bei Storno-Buchungen negiert (Zeilen 222–226). |
| `OriginalAmount` | `decimal?` | Ursprünglicher Betrag bei nachträglich genullten Buchungen (Zeilen 227–230). |
| `Subject`, `RecipientName`, `Description` | `string?` | Anzeigetexte der Buchung (Zeilen 231–245). |
| `SecuritySubType` | `SecurityPostingSubType?` | Wertpapier-Untertyp (z. B. Kauf, Gebühr, Steuer) (Zeilen 246–250). |
| `SavingsPlanSubType` | `SavingsPlanPostingSubType?` | Sparplan-Untertyp, u. a. Istmeldung (Zeilen 252–258). |
| `PostingType` | `BankPostingType` | Bankbuchungstyp, Standard `Unspecified` (Zeilen 272–277). |
| `Quantity` | `decimal?` | Wertpapier-Menge; bei Storno-Buchungen negiert (Zeilen 291–296). |
| `ParentId`, `LinkedPostingId` | `Guid?` | Verknüpfungen für Split-/Gegenbuchungen (Zeilen 298–310). |
| `ReversedByPostingId` | `Guid?` | Verweis auf die Storno-Buchung, die diese Buchung aufhebt (Zeilen 312–318). |
| `ReversalForPostingId` | `Guid?` | Verweis einer Storno-Buchung auf ihre Originalbuchung (Zeilen 320–325). |
| `ReversedByUserId` | `Guid?` | Benutzer, der die Stornierung ausgelöst hat (Zeilen 327–332). |
| `ReversedAtUtc` | `DateTime?` | UTC-Zeitpunkt der Stornierung (Zeilen 334–339). |
| `IsReversed` | `bool` | Abgeleitet: `ReversedByPostingId.HasValue` (Zeilen 448–452). |
| `IsReversal` | `bool` | Abgeleitet: `ReversalForPostingId.HasValue` (Zeilen 454–458). |
| `IsPreliminary` | `bool` | Markierung für vorläufige Buchungen (Zeilen 460–464). |

Relevante Methoden:

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `SetReversedBy(Posting reversalPosting, Guid userId)` | `public` | Markiert die Buchung als storniert und verhindert Doppelstornierung (Zeilen 401–424). |
| `SetReversalFor(Posting originalPosting)` | `public` | Markiert die Buchung als Storno einer Originalbuchung (Zeilen 426–446). |
| `ToBackupDto()` / `AssignBackupDto(...)` | `public` | Die Storno-Felder sind bereits Bestandteil des Backup-DTOs und des Restore-Pfads (Zeilen 506–584). |

## `PostingServiceDto`
Datei: `FinanceManager.Shared/Dtos/Postings/PostingServiceDto.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `Guid` | Eindeutige Buchungs-ID. |
| `BookingDate`, `ValutaDate` | `DateTime` | Buchungs-/Valutadatum für die Karte. |
| `Amount` | `decimal` | Betrag. |
| `Kind` | `PostingKind` | Buchungsart; steuert im ViewModel die Zielroute der Zurück-Navigation. |
| `AccountId`, `ContactId`, `SavingsPlanId`, `SecurityId` | `Guid?` | Verknüpfte Entitäten; steuern die Ribbon-Aktionen `OpenAccount`, `OpenContact`, `OpenSavingsPlan`, `OpenSecurity`. |
| `SourceId` | `Guid` | Ursprüngliche Quellreferenz. |
| `Subject`, `RecipientName`, `Description` | `string?` | Kartenfelder. |
| `SecuritySubType` | `SecurityPostingSubType?` | Zusatzanzeige für Wertpapierbuchungen. |
| `Quantity` | `decimal?` | Wertpapier-Menge. |
| `GroupId` | `Guid` | Buchungsgruppe. |
| `LinkedPostingId`, `LinkedPostingKind`, `LinkedPostingAccountId`, `LinkedPostingAccountSymbolAttachmentId`, `LinkedPostingAccountName` | diverse | Metadaten verknüpfter Gegenbuchungen. |
| `BankPostingAccountId`, `BankPostingAccountSymbolAttachmentId`, `BankPostingAccountName` | diverse | Metadaten der Bankbuchung in derselben Gruppe. |
| `IsReversed` | `bool` | Deaktiviert die Ribbon-Aktion `Reverse`, wenn `true` (Zeilen 30 und 68). |
| `IsReversal` | `bool` | Deaktiviert die Ribbon-Aktion `Reverse`, wenn `true` (Zeilen 31 und 69). |
| `ReversedByPostingId`, `ReversalForPostingId` | `Guid?` | Storno-Verknüpfungen. |
| `IsPreliminary` | `bool` | Vorläufigkeitsmarkierung, optionaler Default-Parameter. |
| `Informal` | `bool` | Informelle Sparplan-Finanzierungsbuchung. |
| `SavingsPlanSubType` | `SavingsPlanPostingSubType?` | Sparplan-Untertyp. |
| `PostingType` | `BankPostingType` | Bankbuchungstyp. |

## `ReversalResultDto`
Datei: `FinanceManager.Shared/Dtos/Postings/ReversalResultDto.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `ReversedPostingIds` | `IReadOnlyList<Guid>` | IDs der stornierten Originalbuchungen. |
| `CreatedReversalIds` | `IReadOnlyList<Guid>` | IDs der neu erzeugten Storno-Buchungen; das ViewModel navigiert zur ersten ID. |
| `StatementDraftId` | `Guid` | ID des zur Abstimmung erzeugten Auszugsentwurfs; **nicht-nullable** und bei erfolgreicher Stornierung garantiert gesetzt, weil `CanReverseAsync` Gruppen ohne Bankbuchung mit Konto mit `NoBankDraftSource` ablehnt. Wird vom bisherigen UI-Pfad (`PostingsCardViewModel.ReverseAsync`) nicht ausgewertet. |

## `ReversalValidationDto`
Datei: `FinanceManager.Shared/Dtos/Postings/ReversalValidationDto.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `IsValid` | `bool` | Gibt an, ob die Stornierung zulässig ist. |
| `Errors` | `IReadOnlyList<string>` | Menschenlesbare Validierungsfehler. |
| `ErrorKinds` | `IReadOnlyList<ReversalValidationErrorKind>` | Maschinenlesbare Fehlerklassifikation; fehlende Werte gelten als unklassifiziert. |

## `User`
Datei: `FinanceManager.Domain/Users/User.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `ShowConfirmations` | `bool` | Benutzeroption für Bestätigungsdialoge vor destruktiven oder irreversiblen Aktionen; Standard `true` (Zeilen 154–159). |

Relevante Methode: `SetShowConfirmations(bool enabled)` aktualisiert die Option und ruft `Touch()` (Zeilen 269–277).

## `UserProfileSettingsDto` / `UserProfileSettingsUpdateRequest`
Dateien: `FinanceManager.Shared/Dtos/Users/UserProfileSettingsDto.cs`, `FinanceManager.Shared/Dtos/Users/UserProfileSettingsRequests.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `ShowConfirmations` | `bool` | DTO- bzw. Update-Feld der bestehenden Benutzeroption; jeweils mit Default `true` (Dto Zeile 21, Request Zeile 23). |

## Hinweis zur Korrekturanforderung (ergänzt 2026-12-18)

- `PostingServiceDto` enthält keinen Kontoauszug-Bezug; der einzige im bestehenden API-Vertrag verfügbare Transport der `StatementDraftId` ist `ReversalResultDto` (Antwort von `POST api/postings/{id}/reverse`).
- `StatementDraftEntry` (in `FinanceManager.Domain/Statements/StatementDraft.cs` ab Zeile 266) besitzt keine Posting-Referenz; der Entwurf referenziert die Ausgangsbuchung nur implizit über `OriginalFileName` im Format `REVERSAL_{postingId}` der Bankbuchung.
- Die Korrekturanforderung erzeugt keine neuen persistierten Felder — der Backup-/Restore-Bestandsschutz bleibt unverändert relevant, erfordert aber keine Erweiterung.
