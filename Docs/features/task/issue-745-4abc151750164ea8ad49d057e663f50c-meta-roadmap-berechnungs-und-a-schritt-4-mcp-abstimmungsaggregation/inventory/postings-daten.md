# Inventory-Detail: Posting-Datenmodell und Storno-/Preliminary-Kodierung

## Posting (`FinanceManager.Domain/Postings/Posting.cs`)

- Felder: `Kind` (`PostingKind.Bank` für Kontobuchungen), `AccountId`, `BookingDate`, `ValutaDate` (naive Kalenderdaten), `Amount` (signed decimal), `OriginalAmount`, `Quantity`, `IsPreliminary`, `ReversedByPostingId`, `ReversalForPostingId`, `ReversedByUserId`, `ReversedAtUtc`, `GroupId`, `SourceId`.
- Besitzerfilterung läuft über den Besitzerpfad `Account.OwnerUserId` (Postings tragen keine eigene `OwnerUserId`).

## Storno-Kodierung (Geldseite)

- `PostingReversalService.CreateReversalPosting`: Gegenbuchung mit **negiertem** Betrag (`amount: -original.Amount`), gleichen Daten, `SetReversalFor(original)`; Original erhält `SetReversedBy(reversal)` → vollständige Paare sind bidirektional verlinkt.
- Kontosaldo-/Aggregatfortschreibung ist seit Schritt 2 atomar mit den Buchungen; die Geldseiten-Wahrheit ist die Rohsumme inkl. invertierter Storno-Vorzeichen (Referenzdefinition Kap. 8).
- Preliminary-Ersetzung (`StatementDraftService.Preliminary.cs`): Originale vorläufige Bankbuchung wird beim Ersetzen auf Betrag 0 gesetzt (`ZeroAmount`, `OriginalAmount` bewahrt den Uursprungsbetrag) und bidirektional mit einer Marker-Gegenbuchung verlinkt; diese Paare sind vollständige Paare im Sinne der Verknüpfungsstruktur.

## Zeitzone und Kalendertage

- `User.TimeZoneId` (IANA, z. B. `Europe/Berlin`); `ITimeZoneResolver.ResolveOrUtc` (UTC-Fallback, `FinanceManager.Infrastructure/Accounts/TimeZoneResolver.cs`).
- „Heute" in Benutzerzeitzone: Muster in `AccountStatisticsPeriodProvider` (`TimeZoneInfo.ConvertTime(TimeProvider.GetUtcNow(), tz)`).
- Da Buchungs-/Valutadaten selbst naive Kalendertage sind, entfällt eine Instant-Konvertierung; die Benutzerzeitzone bestimmt ausschließlich die Tagesgrenze „heute" (Zukunftsausschluss beim Saldenverlauf). `TimeProvider` ist in DI verfügbar und in Tests ersetzbar.

## Aggregationspfade (nicht verwenden)

- `PostingAggregateService`/`PostingAggregates` und `Account.CurrentBalance`: Konsistenz seit Schritt 2/3 adressiert, aber der Abstimmungsvertrag soll unabhängige Prüfinstanz bleiben → Aggregation über wirksame Rohpostings.
