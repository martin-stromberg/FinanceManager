# Datenmodell – Bestandsaufnahme

## `Posting`
Datei: `FinanceManager.Domain/Postings/Posting.cs`

Zentrale Entität (`sealed class Posting : Entity, IAggregateRoot`). Der Konstruktor erzwingt, dass **mindestens eine** der vier Referenzen `AccountId`/`ContactId`/`SavingsPlanId`/`SecurityId` gesetzt ist (Zeile 125–128) — `AccountId` ist also niemals zwingend. **Wichtig: `Posting` selbst trägt kein `OwnerUserId`** — der Besitzer kann nur über die referenzierten Entitäten ermittelt werden.

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `SourceId` | `Guid` | Quell-/Import-ID (z. B. ID der `StatementDraftEntry` bei gebuchten Kontoauszügen) |
| `GroupId` | `Guid` | Buchungsgruppen-ID; `Guid.Empty` = ungroupiert (Default im Konstruktor, Zeile 141); wird per `SetGroup` gesetzt, lehnt `Guid.Empty` ab |
| `Kind` | `PostingKind` | Art der Buchung (Bank/Contact/SavingsPlan/Security) |
| `AccountId` | `Guid?` | Optionale Konto-Referenz |
| `ContactId` | `Guid?` | Optionale Kontakt-Referenz |
| `SavingsPlanId` | `Guid?` | Optionale Sparplan-Referenz |
| `SecurityId` | `Guid?` | Optionale Wertpapier-Referenz |
| `BookingDate` / `ValutaDate` | `DateTime` | Buchungs- / Valutadatum |
| `Amount` | `decimal` | Betrag |
| `OriginalAmount` | `decimal?` | Ursprungsbetrag bei genullten Buchungen (`ZeroAmount`) |
| `Subject` / `RecipientName` / `Description` | `string?` | Textfelder |
| `SecuritySubType` | `SecurityPostingSubType?` | Untertyp für Wertpapier-Postings (Buy/Sell/Dividend/Fee/Tax) |
| `SavingsPlanSubType` | `SavingsPlanPostingSubType?` | Untertyp für Sparplan-Postings; derzeit nur `ActualReport` (Istmeldung, ohne Kontobewegung) |
| `PostingType` | `BankPostingType` | Typisierung von Bank-Postings (Default `Unspecified`) |
| `Quantity` | `decimal?` | Stückzahl bei Wertpapier-Postings |
| `ParentId` | `Guid?` | Split-/verknüpfte Buchungen |
| `LinkedPostingId` | `Guid?` | Gegenbuchung bei Selbstüberträgen |
| `ReversedByPostingId` | `Guid?` | Verweis auf das Storno-Posting (gesetzt = storniert) |
| `ReversalForPostingId` | `Guid?` | Verweis auf das Original (gesetzt = dieses Posting ist ein Storno) |
| `ReversedByUserId` | `Guid?` | Benutzer, der das Storno ausgelöst hat |
| `ReversedAtUtc` | `DateTime?` | Storno-Zeitpunkt |
| `IsPreliminary` | `bool` | Vorläufige Buchung |
| `IsReversed` / `IsReversal` | `bool` (abgeleitet) | `ReversedByPostingId.HasValue` bzw. `ReversalForPostingId.HasValue` |

Relevante Methoden: `SetGroup` (Zeile 347), `SetReversedBy(Posting, Guid)` (Zeile 408 — wirft bei Doppelstorno), `SetReversalFor(Posting)` (Zeile 432), `ZeroAmount` (Zeile 495).
Backup: `PostingBackupDto` (Zeile 537) enthält alle Storno-Felder inkl. `SavingsPlanSubType` und `PostingType` mit Defaults — backup-relevante Vollständigkeit ist gegeben.

## `Account`
Datei: `FinanceManager.Domain/Accounts/Account.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `OwnerUserId` | `Guid` (Zeile 31) | Besitzer des Kontos — bisher einzige Owner-Quelle im Reversal-Service |
| `CurrentBalance` | `decimal` | wird beim Buchen via `AdjustBalance` angepasst |

## `Security`
Datei: `FinanceManager.Domain/Securities/Security.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `OwnerUserId` | `Guid` (Zeile 39) | Besitzer des Wertpapiers — potenzielle Owner-Quelle für Security-Postings |

## `Contact`
Datei: `FinanceManager.Domain/Contacts/Contact.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `OwnerUserId` | `Guid` (Zeile 32) | Besitzer des Kontakts — potenzielle Owner-Quelle für Contact-Postings |
| `Type` | `ContactType` | u. a. `Self` (Eigenkontakt) |

## `SavingsPlan`
Datei: `FinanceManager.Domain/Savings/SavingsPlan.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `OwnerUserId` | `Guid` (Zeile 12) | Besitzer des Sparplans — potenzielle Owner-Quelle für SavingsPlan-Postings |

## `StatementDraft`
Datei: `FinanceManager.Domain/Statements/StatementDraft.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `OwnerUserId` | `Guid` (Zeile 56) | Besitzer; beim Reversal-Draft = der stornierende Benutzer |
| `DetectedAccountId` | `Guid?` (Zeile 79) | per `SetDetectedAccount(Guid)` gesetzt (Zeile 120) — benötigt ein Konto; beim Reversal-Draft bisher zwingend das `AccountId` des Originalpostings |
| `Status` | `StatementDraftStatus` | u. a. `Draft`, `Committed` |

## DbContext-Zugriff
Datei: `FinanceManager.Infrastructure/AppDbContext.cs`

Vorhandene DbSets für die Owner-Auflösung: `Accounts` (Zeile 44), `Contacts` (Zeile 80), `Postings` (Zeile 125), `StatementDrafts` (Zeile 134), `SavingsPlans` (Zeile 161), `Securities` (vorhanden, im `PostingsController` via `_db.Securities` genutzt). `PostingReversalService` hat bereits Zugriff auf den `AppDbContext` — keine neue Infrastruktur nötig.

## Anlage-Pfade: Wie entstehen Postings ohne `AccountId`?

### `StatementDraftService` (Buchung von Kontoauszügen)
Datei: `FinanceManager.Infrastructure/Statements/StatementDraftService.cs`

- **Bank-Posting:** immer mit `account.Id` angelegt (lokale Funktion `CreateBankAndContactPostingAsync`, ~Zeile 2544, sowie `CreateBankAndContactAsync` in `BookSplitDraftGroupAsync`, ~Zeile 2875).
- **Contact-Posting:** wird mit **`accountId: null`** angelegt (gleiche Funktionen) — trägt nur `ContactId`.
- **SavingsPlan-Posting:** bei Selbstkontakt-Zuordnung mit **`accountId: null`**, nur `SavingsPlanId` (~Zeile 2958, Betrag negiert `-ce.Amount`).
- **Security-Postings (Hauptbuchung + Fee + Tax):** in lokaler Funktion `CreateSecurityAsync` (~Zeile 2915) grundsätzlich mit **`accountId: null`**, nur `SecurityId` — Hauptbuchung mit `SecurityPostingSubType` Buy/Sell/Dividend, Gebühren mit `Fee`, Steuern mit `Tax`. Alle teilen die `GroupId` des Bank-Postings.
- Alle Postings einer Buchung teilen dieselbe `GroupId` (das Bank-Posting der Gruppe hat immer eine `AccountId`).

### `SavingsPlanService.ReportActualBalanceAsync` (Istmeldung)
Datei: `FinanceManager.Infrastructure/Savings/SavingsPlanService.cs` (~Zeile 630–680)

Erzeugt die Ist-Saldo-Korrekturbuchung: `Posting` mit `Kind = SavingsPlan`, **`accountId: null`, `contactId: null`**, `savingsPlanId = plan-Id`, `SavingsPlanSubType.ActualReport` — und **ohne `SetGroup`-Aufruf**, d. h. `GroupId = Guid.Empty` (ungroupiert, es existiert kein Bank-Posting in einer Gruppe). Nur für Sparpläne ohne verknüpfte Konten zulässig.

### `StatementDraftService.Preliminary` (vorläufige Buchungen)
Datei: `FinanceManager.Infrastructure/Statements/StatementDraftService.Preliminary.cs`

`ReversePreliminaryPostingsAsync` (Zeile 62) implementiert eine **eigene, unabhängige Storno-Logik** für vorläufige Postings: Betrag wird auf 0 genullt (`ZeroAmount`), Marker-Reversal mit `amount: 0m` angelegt. Nutzt **nicht** den `PostingReversalService` — dort spielen `AccountId`-lose Postings keine Rolle, weil über das Bank-Posting des Kontos eingestiegen wird. Kopiert aber `accountId: original.AccountId` (kann also ebenfalls `null` für Nicht-Bank-Postings der Gruppe sein).
