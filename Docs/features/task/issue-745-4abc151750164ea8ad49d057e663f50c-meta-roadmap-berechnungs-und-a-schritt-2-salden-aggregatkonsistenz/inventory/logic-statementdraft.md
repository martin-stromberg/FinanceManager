# Bestandsaufnahme: `StatementDraftService` Buchungslogik

## Untersuchte Quellen

| Datei | Untersuchter Ausschnitt |
|---|---|
| `FinanceManager.Infrastructure/Statements/StatementDraftService.cs` | Buchungsmethoden und direkte Buchungshilfen, insbesondere Zeilen 2426-2875 und 2960-3140 |
| `FinanceManager.Infrastructure/Statements/StatementDraftService.Preliminary.cs` | vollständige Datei, Zeilen 19-115 |
| `FinanceManager.Infrastructure/Statements/StatementDraftService.Aggregates.cs` | vollständige Datei, Zeilen 6-9 |
| `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs` | `UpsertForPostingAsync`, Zeilen 50-117 |
| `FinanceManager.Domain/Accounts/Account.cs` | `AdjustBalance`, Zeilen 129-133 |
| `FinanceManager.Domain/Postings/Posting.cs` | Storno-/Betragsmethoden, Zeilen 347-504 |
| `FinanceManager.Infrastructure/Postings/PostingReversalService.cs` | Vergleich der Stornoimplementierung, insbesondere Zeilen 53-248 und 450-503 |
| `FinanceManager.Web/Services/BookingTaskExecutor.cs` | Massenbuchungs-Orchestrierung, Zeilen 54-176 |

## Methodenübersicht

| Methode | Ort | Ist-Verhalten |
|---|---|---|
| `CreatePreliminaryDraftAsync(Guid ownerUserId, Guid accountId, CancellationToken ct, string? description = null)` | `StatementDraftService.Preliminary.cs:19-51` | Prüft das Konto mit `AsNoTracking` auf Besitz, erzeugt einen `StatementDraft` mit Originaldateiname `"Preliminary"`, setzt `DetectedAccountId` und `IsPreliminary` über `SetDetectedAccount`/`MarkAsPreliminary`, fügt genau einen Eintrag mit Datum `DateTime.Today` und Betrag `0m` hinzu und speichert sofort mit `_db.SaveChangesAsync`. Es werden keine Postings, Aggregate oder Kontosalden erzeugt. Es gibt keine explizite Transaktion. |
| `BookAsync(Guid draftId, Guid? entryId, Guid ownerUserId, bool forceWarnings, CancellationToken ct)` | `StatementDraftService.cs:2426-2481` | Öffentlicher Buchungseinstieg für einen ganzen Draft (`entryId == null`) oder einen Eintrag. Erwirbt zuerst einen `StatementDraftBookingGuard`; bei belegter Sperre wird `BOOKING_IN_PROGRESS` zurückgegeben. Beim InMemory-Provider wird `BookCoreAsync` ohne Transaktion ausgeführt. Sonst wird eine Datenbanktransaktion begonnen, `BookCoreAsync` darin ausgeführt und danach committed; bei Ausnahme erfolgt Rollback und die Ausnahme wird weitergeworfen. Return-Analysis-Caches werden erst nach erfolgreichem Commit invalidiert. Die Buchungs-Sperre wird in `finally` freigegeben. |
| `TryAcquireBookingGuardAsync(...)` / `ReleaseBookingGuardAsync(...)` | `StatementDraftService.cs:2499-2549` | Die Sperre wird vor `BeginTransactionAsync` eingefügt bzw. aktualisiert und jeweils sofort mit `SaveChangesAsync` gespeichert. Die Freigabe löscht die Sperre nach Commit/Rollback ebenfalls mit eigenem `SaveChangesAsync`. Diese Guard-Schreibungen liegen außerhalb der Buchungs-Transaktion. |
| `BookCoreAsync(Guid draftId, Guid? entryId, Guid ownerUserId, bool forceWarnings, HashSet<Guid> securityIdsToInvalidate, CancellationToken ct)` | `StatementDraftService.cs:2551-2875` | Validiert zuerst; bei Fehlern oder nicht erzwungenen Warnungen endet die Methode vor fachlichen Mutationen. Lädt Draft, Konto und Self-Kontakt, erkennt bereits gebuchte Drafts/Einträge und bricht dann vor der vorläufigen Ersetzung ab. Bei einem nicht vorläufigen Draft ruft er `ReversePreliminaryPostingsAsync` auf. Danach erzeugt er für alle zu buchenden Einträge Postings und Aggregate, passt Kontosalden an und speichert Draft-/Entry-Status über mehrere `SaveChangesAsync`-Aufrufe. |
| lokale Funktion `CreateBankAndContactPostingAsync(StatementDraftEntry e, decimal amount, Guid? contactId, CancellationToken token)` | `StatementDraftService.cs:2642-2668` | Erzeugt ein `PostingKind.Bank`-Posting und ein `PostingKind.Contact`-Posting mit neuem gemeinsamen `GroupId`, gleichem `amount`, `IsPreliminary = draft.IsPreliminary` und beim Bankposting einem aufgelösten `PostingType`. Beide werden in `_db.Postings` eingefügt; unmittelbar danach wird jeweils `UpsertAggregatesAsync` aufgerufen. Bei `amount == 0m` wird auf beiden Postings `SetOriginalAmount(e.Amount)` gesetzt. `account.AdjustBalance(amount)` wird nur bei `amount != 0m` ausgeführt. Die Funktion selbst ruft kein `SaveChangesAsync` auf. |
| lokale Funktion `CreateSecurityPostingsAsync(StatementDraftEntry e, Guid gid, CancellationToken token)` | `StatementDraftService.cs:2672-2695` | Erzeugt bei vorhandener `SecurityId` immer das Haupt-`PostingKind.Security`-Posting und zusätzlich Fee-/Tax-Postings nur bei ungleich null. Alle Postings werden in `_db.Postings` eingefügt und jeweils sofort an `UpsertAggregatesAsync` übergeben. `IsPreliminary` entspricht `draft.IsPreliminary`. Die Funktion verändert keinen Kontosaldo und ruft kein `SaveChangesAsync` auf. |
| `ReversePreliminaryPostingsAsync(Guid accountId, Guid ownerUserId, HashSet<Guid> securityIdsToInvalidate, CancellationToken ct)` | `StatementDraftService.Preliminary.cs:65-115` | Lädt zunächst alle nicht stornierten vorläufigen Bankpostings des Kontos. Ohne Treffer endet die Methode. Für deren `GroupId`s werden anschließend alle nicht stornierten Postings dieser Gruppen geladen, unabhängig davon, ob auch sie `IsPreliminary` gesetzt haben. Security-IDs werden zur späteren Cache-Invalidierung gesammelt. Jedes Originalposting wird auf Betrag 0 gesetzt und als storniert markiert; zusätzlich wird ein Marker-Reversalposting mit Betrag 0 eingefügt. Die Funktion ruft kein `SaveChangesAsync` auf und ändert keinen Kontosaldo. |
| `BookSplitDraftGroupAsync(...)` | `StatementDraftService.cs:2960-3140` | Rekursive Hilfsmethode für Split-Draft-Gruppen eines Zahlungsintermediärs. Sie wird aus `BookCoreAsync` innerhalb derselben Ausführung aufgerufen, besitzt keine eigene Transaktion und erzeugt pro Child-Entry Bank-, Contact-, optional SavingsPlan- und Security-Postings mit denselben Aggregat- und Saldenregeln wie im Hauptpfad. Nach jedem Child-Draft wird `childDraft.MarkCommitted()` ausgeführt und `_db.SaveChangesAsync` aufgerufen. |
| lokale Funktion `CreateBankAndContactAsync(...)` im Split-Pfad | `StatementDraftService.cs:2982-3016` | Entspricht fachlich `CreateBankAndContactPostingAsync`: Bank- und Contact-Posting mit gemeinsamer Gruppe, Aggregat-Upsert direkt nach dem Einfügen, bei Betrag 0 `SetOriginalAmount(e.Amount)`, Kontosaldo nur bei ungleich null über `account.AdjustBalance(amount)`. Zusätzlich werden optionale Parent-Posting-Verweise gesetzt. Kein eigenes `SaveChangesAsync`. |
| lokale Funktion `CreateSecurityAsync(...)` im Split-Pfad | `StatementDraftService.cs:3017-3039` | Erzeugt Security-Hauptposting sowie optionale Fee-/Tax-Postings und ruft für jedes Posting `UpsertAggregatesAsync` auf. Kein eigenes `SaveChangesAsync`, keine Kontosaldoänderung. |
| `UpsertAggregatesAsync(Domain.Postings.Posting posting, CancellationToken ct)` | `StatementDraftService.Aggregates.cs:6-9` | Reine Delegation an `_aggregateService.UpsertForPostingAsync(posting, ct)`; keine eigene Zusatzlogik, keine eigene Speicherung und keine Transaktion. |
| `PostingAggregateService.UpsertForPostingAsync(Posting posting, CancellationToken ct)` | `PostingAggregateService.cs:50-117` | Bricht bei `posting.Amount == 0m` sofort ab. Setzt bei fehlendem `ValutaDate` das Buchungsdatum. Für die Perioden Month, Quarter, HalfYear und Year werden jeweils Booking- und Valuta-Aggregate gesucht oder neu angelegt; vorhandene Aggregatbeträge werden rein additiv mit `agg.Add(posting.Amount)` erhöht. Die Dimension hängt von `PostingKind` ab: Bank nutzt `AccountId`, Contact nutzt `ContactId`, SavingsPlan nutzt `SavingsPlanId`, Security nutzt `SecurityId` und `SecuritySubType`. Die Methode ruft kein `SaveChangesAsync` auf. |
| `Account.AdjustBalance(decimal delta)` | `Account.cs:129-133` | Addiert `delta` direkt auf `CurrentBalance` und aktualisiert `ModifiedUtc` über `Touch()`. Die Methode selbst hat keine Null-Prüfung; die Buchungspfade rufen sie nur bei `amount != 0m` auf. |
| `Posting.ZeroAmount(decimal? originalAmount = null)` | `Posting.cs:495-504` | Ist `Amount != 0m`, wird `OriginalAmount` auf den übergebenen Wert oder den bisherigen Betrag gesetzt und `Amount` auf `0m` reduziert; anschließend wird `Touch()` ausgeführt. Die Methode verändert keine Aggregate und keinen Kontosaldo. |
| `Posting.SetReversedBy(Posting reversalPosting, Guid userId)` / `Posting.SetReversalFor(Posting originalPosting)` | `Posting.cs:411-453` | Die erste Methode markiert das Original mit `ReversedByPostingId`, `ReversedByUserId` und `ReversedAtUtc`; die zweite markiert das Gegenposting mit `ReversalForPostingId`. Beide werfen bei bereits vorhandener Verknüpfung bzw. `null`-Argument. |

## Transaktionsklammer und Speicherfolge der Kontoauszugbuchung

| Schritt | Ist-Zustand | Fundstelle |
|---|---|---|
| Buchungs-Guard erwerben | `TryAcquireBookingGuardAsync` schreibt den Guard vor Eröffnung der fachlichen Buchungstransaktion mit eigenem `SaveChangesAsync`. Bei Unique-Verletzung wird geprüft, ob eine abgelaufene Sperre übernommen werden kann. | `StatementDraftService.cs:2430`, `2499-2529` |
| Providerunterscheidung | Beim EF-InMemory-Provider läuft `BookCoreAsync` ohne echte Transaktion. Bei relationalen Providern wird `BeginTransactionAsync` ausgeführt. | `StatementDraftService.cs:2444-2458` |
| Validierung vor Mutationen | `BookCoreAsync` validiert zuerst. Bei Fehlern oder nicht erzwungenen Warnungen endet die Buchung vor den fachlichen Mutationen. | `StatementDraftService.cs:2551-2563` |
| Bereits verarbeitete Buchungen | Committed Drafts und bereits gebuchte Entries werden vor der Preliminary-Ersetzung erkannt; ein No-op-Rebooking löst daher keine Ersetzung aus. | `StatementDraftService.cs:2570-2607` |
| Preliminary-Ersetzung | Für jeden nicht vorläufigen Draft wird `ReversePreliminaryPostingsAsync` innerhalb von `BookCoreAsync` und damit innerhalb der relationalen Buchungstransaktion ausgeführt. | `StatementDraftService.cs:2609-2612` |
| Posting-/Aggregat-/Saldenaufbau | Für jeden zu buchenden Entry werden Postings erzeugt, sofort in den Aggregat-Upsert gegeben und beim Bankposting der Kontosaldo im selben DbContext angepasst. Diese Hilfsfunktionen speichern nicht selbst. | `StatementDraftService.cs:2642-2668`, `2672-2695`, `2764-2820` |
| Speichern innerhalb der Transaktion | Partielle Buchungen speichern Entry-Entfernung und ggf. Draftstatus über `SaveChangesAsync`; vollständige Buchungen speichern `draft.MarkCommitted()` und spätere SavingsPlan-Archivierung jeweils mit eigenen `SaveChangesAsync`-Aufrufen. Da diese Aufrufe innerhalb von `BookCoreAsync` erfolgen, bleiben sie bei relationalem Provider Teil der äußeren Datenbanktransaktion und werden erst mit `transaction.CommitAsync` endgültig. | `StatementDraftService.cs:2800-2828`, `2834-2866`; Commit in `2458-2459` |
| Attachment-Reassign | `_attachments.ReassignAsync(...)` läuft ebenfalls noch innerhalb von `BookCoreAsync` und damit innerhalb der relationalen Transaktion. Ein Fehler dort führt über den äußeren `catch` zu `RollbackAsync`. | `StatementDraftService.cs:2814-2822`, `2835-2840`; Rollback in `2461-2465` |
| Portfolio-Analyse-Cache | `InvalidatePortfolioAnalysisReportCacheAfterBookingAsync` wird am Ende des partiellen bzw. vollständigen Buchungspfads innerhalb von `BookCoreAsync` aufgerufen und liegt damit beim relationalen Pfad vor dem Commit innerhalb der Buchungstransaktion. | `StatementDraftService.cs:185-202`, `2825-2827`, `2868-2870` |
| Return-Analysis-Cache | `InvalidateReturnAnalysisCachesAfterBookingAsync` wird erst nach erfolgreichem Commit außerhalb der Transaktion aufgerufen. Ein Cache-Fehler rollt eine committete Buchung nicht zurück. | `StatementDraftService.cs:2468-2474` |
| Guard-Freigabe | Die Buchungssperre wird in `finally` mit eigenem `SaveChangesAsync` gelöscht, also außerhalb der fachlichen Transaktion. | `StatementDraftService.cs:2477-2480`, `2537-2549` |

## Ist-Ablauf der Preliminary-Ersetzung

1. `ReversePreliminaryPostingsAsync` lädt alle nicht stornierten vorläufigen Bankpostings des Kontos (`StatementDraftService.Preliminary.cs:67-69`). Die Auswahl erfolgt nur über das Bankposting; vorläufige Contact-, SavingsPlan- oder Security-Postings ohne Bankposting desselben Kontos werden nicht als Ausgangspunkt erkannt.
2. Für die `GroupId`s dieser Bankpostings werden alle nicht stornierten Postings geladen (`StatementDraftService.Preliminary.cs:76-79`). Ein `IsPreliminary`-Filter fehlt auf Gruppenebene; formal würden auch nicht vorläufige Gruppenmitglieder erfasst, wenn sie eine gemeinsame Gruppe mit einem aktiven vorläufigen Bankposting haben.
3. Security-IDs der erfassten Security-Postings werden für die spätere Cache-Invalidierung gesammelt (`StatementDraftService.Preliminary.cs:81-84`).
4. Für **jedes einzelne** Originalposting wird ein eigenes neues `Guid.NewGuid()` als Gruppen-ID des Marker-Reversals erzeugt (`StatementDraftService.Preliminary.cs:86-105`). Die Marker einer ursprünglichen Buchungsgruppe erhalten daher keine gemeinsame Reversal-Gruppen-ID.
5. Das Marker-Reversal hat immer `Amount == 0m`, `quantity: null` und `IsPreliminary == false` (`StatementDraftService.Preliminary.cs:89-105`).
6. Anschließend wird das Original mit `ZeroAmount()` auf `Amount == 0m` gesetzt und mit `SetReversedBy` als storniert markiert; das Marker-Reversal erhält `SetReversalFor` (`StatementDraftService.Preliminary.cs:107-110`).
7. Danach werden sowohl das Marker-Reversal als auch das bereits genullte Original an `UpsertForPostingAsync` übergeben (`StatementDraftService.Preliminary.cs:112-113`). Beide haben zu diesem Zeitpunkt `Amount == 0m`; `UpsertForPostingAsync` bricht bei Betrag 0 sofort ab (`PostingAggregateService.cs:52`). Es entsteht daher kein negativer Aggregatbeitrag für den ursprünglichen vorläufigen Betrag.
8. Die Methode verändert `Account.CurrentBalance` nicht. Obwohl die ursprüngliche vorläufige Bankbuchung bei ihrer Erstellung den Saldo erhöht bzw. vermindert hat, erfolgt bei ihrer Ersetzung kein invertierter Saldenausgleich.

## Konsequenz am Beispiel der vorhandenen Ersetzungsform

Ausgangspunkt ist die fachliche Form der bestehenden Tests: vorläufige Buchung `+10`, spätere reale Buchung `+20` auf demselben Konto.

| Zeitpunkt | Ist-Wirkung im Code |
|---|---|
| Vorläufige Buchung | Bank- und Contact-Posting mit `+10` werden erzeugt; ihre Aggregate werden um `+10` erhöht; das Bankkonto wird über `account.AdjustBalance(+10)` um `+10` erhöht. |
| Ersetzung durch realen Draft | Die vorläufigen Originalpostings werden auf `0m` gesetzt und als storniert markiert; die neuen Reversalmarker haben ebenfalls `0m`. Wegen der Nullbeträge erfolgt kein Aggregatdelta und kein Saldenausgleich um `-10`. |
| Reale Buchung | Die realen Bank-/Contact-Postings mit `+20` erhöhen Aggregate um `+20`; der Kontosaldo wird um `+20` erhöht. |
| Persistenter Ist-Endzustand | Rohdaten zeigen die alten vorläufigen Postings als genullt/storniert plus reale `+20`. Saldo und Aggregate enthalten jedoch rechnerisch weiterhin den alten `+10`-Beitrag zusätzlich und stehen daher bei `+30` statt `+20`, sofern kein Rebuild oder eine sonstige Reparatur eingreift. |

Diese Konsequenz betrifft analog negative Vorzeichen und alle aggregierten Perioden/DateKinds, weil `UpsertForPostingAsync` dieselbe additive Logik für Month, Quarter, HalfYear und Year sowie Booking und Valuta verwendet.

## Zusammenhang mit Massenbuchung und Abbruchverhalten

`BookingTaskExecutor` verarbeitet offene Drafts seitenweise und ruft `BookAsync` je Draft bzw. optional je Entry einzeln auf (`FinanceManager.Web/Services/BookingTaskExecutor.cs:67-90`, `137-140`). Es gibt keine übergreifende Datenbanktransaktion über mehrere Drafts oder Entries. Bereits erfolgreich committete Buchungen bleiben daher bei einem späteren Fehler oder Abbruch bestehen; `AbortOnFirstIssue` stoppt lediglich die weitere Verarbeitung (`BookingTaskExecutor.cs:94-113`, `143-162`). Jede einzelne `BookAsync`-Ausführung ist bei relationalem Provider dagegen transaktional gekapselt.

## Bewertungsneutrale Ist-Feststellungen für Schritt 2

- Die normale Kontoauszugbuchung schreibt neue Buchungsdaten, ihre aggregierten Neubeträge und die positive/negative Saldenänderung im relationalen Pfad innerhalb derselben Datenbanktransaktion.
- Die Ersetzung vorläufiger Buchungen ist zwar innerhalb derselben Buchungstransaktion, aber fachlich nicht konsistent: Der alte Betrag wird weder als negatives Aggregatdelta noch als invertiertes Saldo-Delta ausgebucht.
- Die Buchungstransaktion umfasst mehrere `SaveChangesAsync`-Aufrufe; sie sind erst durch den äußeren Commit endgültig. Der vorhandene Rollbacktest belegt dieses Verhalten für einen Attachment-Fehler.
- Der InMemory-Pfad ist ausdrücklich nicht transaktional und daher für die Produktionsatomarität nicht aussagefähig.
- Die Massenbuchungs-Orchestrierung erzeugt keine zusätzliche Konsistenzgarantie über mehrere Buchungsvorgänge hinweg; fachlich wirksame Einzelbuchungen sind getrennte atomare Einheiten.
