# Datenmodell — Bestandsaufnahme

Bestehende Entitäten und Hilfstypen, die für den Integritätsmonitor und den Reconciliationslauf relevant sind. Keine neuen Entitäten existieren bisher für Integritätsprüfung oder Reconciliation — diese müssen neu angelegt werden.

## `Account`

Datei: `FinanceManager.Domain/Accounts/Account.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `OwnerUserId` | `Guid` | Besitzer (im Konstruktor, `Guards.NotEmpty`) |
| `Type` | `AccountType` | Kontotyp (Giro, Savings, …) |
| `Name` | `string` | Kontoname |
| `Iban` | `string?` | IBAN |
| `CurrentBalance` | `decimal` | Fortgeschriebener Kontosaldo — Vergleichsebene (c) der Anforderung; nur über `AdjustBalance(delta)` änderbar |
| `BankContactId` | `Guid` | Bank-Kontakt |
| `SymbolAttachmentId` | `Guid?` | Anzeige-Symbol |
| `SavingsPlanExpectation` | `SavingsPlanExpectation` | Sparplan-Erwartung |
| `SecurityProcessingEnabled` | `bool` | Wertpapier-Verarbeitung aktiv |
| `IsCollectionAccount` | `bool` | Sammelkonto-Flag |

Methoden: `AdjustBalance(decimal delta)` (Saldo-Delta, setzt `ModifiedUtc`), `Rename`, `SetIban`, `SetBankContact`, `SetType`, `SetSymbolAttachment`, `SetSavingsPlanExpectation`, `SetSecurityProcessingEnabled`, `SetIsCollectionAccount`.

Backup: `AccountBackupDto` enthält `CurrentBalance`; `ToBackupDto()`/`AssignBackupDto()` vorhanden.

## `Posting`

Datei: `FinanceManager.Domain/Postings/Posting.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `SourceId` | `Guid` | Fachliche Herkunfts-ID |
| `GroupId` | `Guid` | Buchungsgruppe (z. B. gesplittete Buchungen) |
| `Kind` | `PostingKind` | Dimension; `PostingKind.Bank` = Geldseite der Kontosumme |
| `AccountId` | `Guid?` | Kontobezug (bei `Kind=Bank`) |
| `ContactId` | `Guid?` | Kontaktbezug |
| `SavingsPlanId` | `Guid?` | Sparplanbezug |
| `SecurityId` | `Guid?` | Wertpapierbezug |
| `BookingDate` | `DateTime` | Buchungsdatum (Aggregat-DateKind `Booking`) |
| `ValutaDate` | `DateTime` | Valutadatum (Aggregat-DateKind `Valuta`; `DateTime.MinValue`-Fallback auf BookingDate) |
| `Amount` | `decimal` | Vorzeichenbehafteter Betrag — Stornopostings tragen bereits negierten Betrag |
| `OriginalAmount` | `decimal?` | Ursprungsbetrag bei `ZeroAmount` |
| `Subject` / `RecipientName` / `Description` | `string?` | Texte |
| `SecuritySubType` | `SecurityPostingSubType?` | WP-Untertyp |
| `SavingsPlanSubType` | `SavingsPlanPostingSubType?` | Sparplan-Untertyp |
| `PostingType` | `BankPostingType` | Bank-Buchungstyp (`Unspecified` Default) |
| `Quantity` | `decimal?` | Stückzahl (WP) |
| `ParentId` / `LinkedPostingId` | `Guid?` | Hierarchie-/Verknüpfungsbezug |
| `ReversedByPostingId` | `Guid?` | Verweis auf Stornoposting (Atomic-Claim-Feld) |
| `ReversalForPostingId` | `Guid?` | Verweis des Stornos auf das Original |
| `ReversedByUserId` / `ReversedAtUtc` | `Guid?` / `DateTime?` | Storno-Akteur/-Zeitpunkt |
| `IsPreliminary` | `bool` | Vorläufige Buchung |

Methoden: `SetReversedBy`, `SetReversalFor`, `IsReversed`, `IsReversal`, `ZeroAmount`, `SetValutaDate`, `SetPostingType`, `SetIsPreliminary`, `SetGroup`, `SetParent`, `SetLinkedPosting`, `SetOriginalAmount`, `SetSavingsPlanSubType`.

Backup: `PostingBackupDto` mit Default-Werten für `IsPreliminary`, `SavingsPlanSubType`, `PostingType` (Altkompatibilität).

**Wichtig für die Rohsumme:** Die kanonische Wahrheit der Anforderung ist `SUM(Amount)` über `Kind=Bank` je `AccountId`. Stornopostings werden mit `amount: -original.Amount` angelegt (`PostingReversalService`, Z. 447) — die Vorzeichen sind damit bereits im gespeicherten `Amount` invertiert; es gibt keine separate „Storno-Flag-Auswertung" in der Summe. `PostingAggregateService.RebuildForUserAsync` (Schritt 6) berechnet `CurrentBalance` genau so neu.

## `PostingAggregate`

Datei: `FinanceManager.Domain/Postings/PostingAggregate.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Kind` | `PostingKind` | Dimension |
| `AccountId` | `Guid?` | Kontobezug bei `Kind=Bank` |
| `ContactId` | `Guid?` | Kontaktbezug |
| `SavingsPlanId` | `Guid?` | Sparplanbezug |
| `SecurityId` | `Guid?` | Wertpapierbezug |
| `SecuritySubType` | `SecurityPostingSubType?` | WP-Untertyp (nur Security) |
| `DateKind` | `AggregateDateKind` | `Booking` oder `Valuta` |
| `PeriodStart` | `DateTime` | Periodenbeginn |
| `Period` | `AggregatePeriod` | `Month`/`Quarter`/`HalfYear`/`Year` |
| `Amount` | `decimal` | Summierter Betrag der Periode |

Methoden: `Add(decimal delta)` — einziger Mutator.

**Wichtig für den Vergleich:** Jedes Bank-Posting erzeugt 8 Aggregat-Zeilen (4 Perioden × 2 DateKinds, selbes `AccountId`). Ein Vergleich „Rohsumme vs. Aggregatsumme" muss daher je `Period`+`DateKind` erfolgen oder die Gesamtsumme durch 8 teilen — die naive Summe aller Zeilen eines Kontos ergibt das Achtfache. Zeilen mit `Amount = 0` werden nicht geschrieben (`RebuildForUserAsync` überspringt Nullsummen).

## `Notification`

Datei: `FinanceManager.Domain/Notifications/Notification.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `Guid` | Primärschlüssel |
| `OwnerUserId` | `Guid?` | Empfänger; `null` = globale Notification (sichtbar für alle über `ListActiveAsync`) |
| `Title` / `Message` | `string` | Anzeigetexte |
| `Type` | `NotificationType` | `MonthlyReminder`/`EventDriven`/`SystemAlert` |
| `Target` | `NotificationTarget` | `HomePage`(0)/`Dashboard`/`Modal`/`Toast` — nur `HomePage` hat aktuell einen Renderer |
| `ScheduledDateUtc` | `DateTime` | Aktivierungszeitpunkt; dient in `MonthlyReminderJob` als Idempotenzschlüssel |
| `IsEnabled` / `IsDismissed` | `bool` | Status |
| `TriggerEventKey` | `string?` | Navigationsschlüssel; `HomeNotifications.razor` kennt `setup:`- und `security:`-Präfixe |
| `CreatedUtc` / `ModifiedUtc` | `DateTime` / `DateTime?` | Zeitstempel |

Backup: `NotificationBackupDto` + `ToBackupDto()`/`AssignBackupDto()` vorhanden.

## `StatementDraftBookingGuard`

Datei: `FinanceManager.Infrastructure/Statements/StatementDraftBookingGuard.cs`

Durable-Lock-Entität (Präzendenz für „Einmal-/Exklusiv-Markierung", ggf. Muster für das persistente Einmal-Kennzeichen des Reconciliationslaufs).

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `Guid` | Primärschlüssel |
| `OwnerUserId` | `Guid` | Besitzer |
| `DraftId` | `Guid` | Bewachter Draft (FK + Cascade auf `StatementDrafts`) |
| `LockToken` | `Guid` | Token des Lock-Inhabers |
| `AcquiredUtc` / `ExpiresUtc` | `DateTime` | Lock-Fenster |

Persistiert über eigene EF-Migration (`_202606061300_AddStatementDraftBookingGuard`).

## `UnitOfWorkSnapshot` (interner Hilfstyp)

Datei: `FinanceManager.Infrastructure/Common/UnitOfWorkSnapshot.cs`

Interner (`internal`) Snapshot der Change-Tracker-Zustände vor einer Transaktion; Rollback stellt Ausgangszustand wieder her, ohne Caller-eigene Entities zu detachen. Wird im Buchungspfad von `StatementDraftService.BookAsync` verwendet — Präzedenz für transaktionale Mehr-Tabellen-Änderungen.

## `AccountBalanceDelta` (interner Hilfstyp)

Datei: `FinanceManager.Infrastructure/Accounts/AccountBalanceDeltaApplier.cs`

`internal readonly struct` mit `AccountId` + `Delta`; netzt mehrere Deltas je Konto, bevor `AccountBalanceDeltaApplier` genau ein `AdjustBalance` je Konto ausführt (fail-closed bei fehlendem Konto).

## Ablageorte für neue Entitäten (AGENTS.md)

- Neue fachliche Entitäten: `FinanceManager.Domain/<Fachbereich>/`; neue Enums als eigene `<Name>.cs` im Fachbereich.
- `AppDbContext`-Erweiterung in `FinanceManager.Infrastructure/AppDbContext.cs`; Migration nur per `dotnet ef migrations add ... --output-dir Infrastructure/Migrations` (Hauptkontext-Linie).
- Backup-Vertrag: `*BackupDto`-Record + `ToBackupDto`/`AssignBackupDto` auf der Entität; Export in `BackupService.BuildBackupDataAsync`, Import in `SetupImportService` mit `TryGetProperty`-Guard; **nicht** in `RequiredDataProperties`.
- Benutzerdaten-Löschung: neue Owner-Entitäten sind in `AppDbContext.ClearUserDataAsync` (aktuell `total = 28` Schritte) zu ergänzen.
- Neue Enum-Mitglieder in `EnumCoverageTests` nachführen.
