# Bestandsaufnahme: Storno- und Aggregatlogik

## Untersuchte Primärdateien

| Datei | Umfang / Rolle |
|---|---|
| `FinanceManager.Infrastructure/Postings/PostingReversalService.cs` | Vollständig untersucht; 690 Zeilen. Implementierung des manuellen Stornos. |
| `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs` | Vollständig untersucht; 242 Zeilen. Implementierung der inkrementellen Aggregatfortschreibung und des Rebuilds. Die Datei ist nicht UTF-8-codiert (`file` meldet ISO-8859-Text mit CRLF); die Zeilenangaben wurden nach Decodierung als Windows-1252 ermittelt. |
| `FinanceManager.Domain/Postings/PostingTypeEvaluator.cs` | Vollständig untersucht; 86 Zeilen. Zentrale Klassifizierung von Bankbuchungstypen nach Regeln bzw. Betragsvorzeichen. |

Zur vollständigen Erfassung des ausdrücklich genannten Ist-Zustands von `ReversePreliminaryPostingsAsync` sowie zur exakten Betragsbehandlung wurden zusätzlich die unmittelbar zugehörigen Stellen in `FinanceManager.Infrastructure/Statements/StatementDraftService.Preliminary.cs`, `FinanceManager.Infrastructure/Statements/StatementDraftService.cs`, `FinanceManager.Infrastructure/Statements/StatementDraftService.Aggregates.cs`, `FinanceManager.Domain/Postings/Posting.cs` und `FinanceManager.Domain/Accounts/Account.cs` gelesen.

## Methodenbestand `PostingReversalService`

Datei: `FinanceManager.Infrastructure/Postings/PostingReversalService.cs`

| Methode / Zeilen | Sichtbarkeit | Zweck | Transaktions- und Speicherfolge | Aufrufe / Betrags- und Vorzeichenbehandlung |
|---|---|---|---|---|
| `PostingReversalService(...)` Z. 38-50 | `public` Konstruktor | Speichert `AppDbContext`, `IPostingAggregateService`, Logger sowie optionale Portfolio-/Return-Analysis-Dienste. | Keine Transaktion, keine Speicherung. | Keine relevanten Betragsoperationen. |
| `ReversePostingAsync(Guid postingId, Guid userId, CancellationToken ct = default)` Z. 53-248 | `public` | Führt ein Einzel- bzw. Gruppenstorno aus, erzeugt Stornopostings und einen Abstimmungs-`StatementDraft`, schreibt Aggregate fort und verwaltet Transaktion/Rollback. | Siehe detaillierte Reihenfolge im nächsten Abschnitt. `BeginTransactionAsync(IsolationLevel.ReadCommitted)` in Z. 116; `SaveChangesAsync` in Z. 171, innerhalb der Draft-Erzeugung in Z. 590 und erneut in Z. 187; `CommitAsync` in Z. 204; `RollbackAsync(CancellationToken.None)` in Z. 214; anschließend `ResetUnitOfWorkAfterRollback` in Z. 226. | Ruft `_aggregateService.UpsertForPostingAsync(reversal, ct)` nur für die neu erzeugten Stornopostings in Z. 182-185 auf. Enthält keinen Aufruf von `Account.AdjustBalance`. Erzeugte Stornopostings erhalten `amount: -original.Amount` und bei vorhandener Menge `quantity: -original.Quantity` (Z. 492 und 497). |
| `SnapshotTrackedEntities()` Z. 269-280 | `private` | Erstellt vor der Operation Snapshots aller bereits getrackten Entities inklusive Original-/Current-Values. | Keine Datenbankoperation. | Keine Betragsoperation. |
| `ResetUnitOfWorkAfterRollback(...)` Z. 297-325 | `private` | Setzt den EF-ChangeTracker nach einem Datenbank-Rollback auf den Vor-Zustand zurück bzw. detacht während der Operation neu getrackte Entities. | Keine Datenbankoperation; läuft im `finally` nach dem Rollback. | Stellt auch zuvor geänderte Betrags-/Stornofelder aus den Snapshots wieder her. |
| `CanReverseAsync(Guid postingId, Guid userId, CancellationToken ct = default)` Z. 328-394 | `public` | Validiert Existenz, Besitzer, bereits erfolgte Stornos, Storno-Posting-Status, teilweise stornierte Gruppen und Vorhandensein einer Bankbuchung als Draft-Quelle. | Rein lesend; keine Transaktion und keine Speicherung. | Keine Betragsmutation. |
| `GetRelatedPostingsAsync(Guid postingId, CancellationToken ct = default)` Z. 397-417 | `public` | Lädt alle anderen Postings mit derselben `GroupId`. Bei `GroupId == Guid.Empty` wird eine leere Liste zurückgegeben. | Rein lesend. | Keine Betragsmutation. |
| `GetPostingGroupAsync(Guid postingId, CancellationToken ct = default)` Z. 420-437 | `public` | Lädt die vollständige Postinggruppe einschließlich des angefragten Postings; ungruppierte Postings bilden eine einelementige Gruppe. | Rein lesend. | Keine Betragsmutation. |
| `ClaimOriginalPostingForReversalAsync(Posting posting, Posting reversal, Guid userId, CancellationToken ct)` Z. 450-471 | `private` | Markiert ein Originalposting als storniert und beansprucht die Zeile bei relationalen Providern per atomarem, guarded `ExecuteUpdateAsync`. | Ruft zuerst `posting.SetReversedBy(reversal, userId)` auf (Z. 452). Bei relationalem Provider folgt `ExecuteUpdateAsync` mit Guard `p.ReversedByPostingId == null` in Z. 459-465. Kein eigenes `SaveChangesAsync`; das erste Speichern erfolgt später in Z. 171. | Keine Betragsänderung am Original; nur Storno-Verlinkung und Zeit-/Benutzerfelder. |
| `CreateReversalPosting(Posting original, Guid newGroupId)` Z. 479-504 | `private` | Erzeugt ein neues Gegenposting mit neuer `SourceId` und gemeinsamer neuer `GroupId`. | Keine Speicherung; das Posting wird später in Z. 162 zum Kontext hinzugefügt. | Exakte Invertierung: `amount: -original.Amount` (Z. 492), `quantity: original.Quantity.HasValue ? -original.Quantity.Value : null` (Z. 497). Datum, Kind und Referenzen werden unverändert übernommen; `Subject` erhält den Präfix `REVERSAL:` (Z. 493). Das Originalposting bleibt betragsmäßig unverändert. |
| `CreateReversalStatementDraftAsync(Posting draftSource, IReadOnlyList<Posting> allPostings, Guid userId, CancellationToken ct)` Z. 516-593 | `private` | Erstellt einen `StatementDraft` zur Abstimmung des Stornos und spiegelt die ursprüngliche Bankbuchung. | `_context.StatementDrafts.Add(draft)` in Z. 589 und eigenes `SaveChangesAsync` in Z. 590; der Aufruf erfolgt innerhalb der äußeren Storno-Transaktion. | Der Draft-Eintrag verwendet `amount: draftSource.Amount` (Z. 532-535), also den nicht invertierten Originalbetrag. Gebühren und Steuern werden für die Draft-Security-Zuordnung als Summen von `Math.Abs(p.Amount)` ermittelt (Z. 573-579). |
| `OwnerResolution` Z. 606 | `private sealed record` | Ergebnistyp der Besitzerauflösung mit Owner-Menge und Flag nicht auflösbarer Referenzen. | Keine Datenbankoperation. | Keine Betragsoperation. |
| `ResolveGroupOwnersAsync(IReadOnlyList<Posting> postings, CancellationToken ct)` Z. 621-671 | `private` | Löst die distinct Owner aller referenzierten Konten, Wertpapiere, Kontakte und Sparpläne fail-closed auf. | Rein lesend. | Keine Betragsoperation. |
| `ResolveReversalStatementDraftSource(Posting original, IReadOnlyList<Posting> allPostings)` Z. 681-689 | `private static` | Wählt bevorzugt das angefragte Bankposting mit Konto, sonst das erste Bankposting mit Konto in der Gruppe. | Keine Datenbankoperation. | Keine Betragsoperation. |

## `ReversePostingAsync`: exakte Verarbeitungsreihenfolge

Datei: `FinanceManager.Infrastructure/Postings/PostingReversalService.cs`, Z. 53-248

| Schritt | Zeilen | Ist-Zustand |
|---|---:|---|
| Tracking-Snapshot | Z. 69 | Alle zum Operationsbeginn getrackten Entities werden mit State und Original-/Current-Values erfasst. |
| Ownership-Vorprüfung | Z. 76-88 | Das angefragte Posting und seine Gruppe werden gelesen. Bei genau einem auflösbaren Owner ungleich `userId` wird `PostingReversalTargetNotVerifiableException` geworfen. |
| Fachliche Vorvalidierung | Z. 91-108 | `CanReverseAsync` wird vor der Transaktion aufgerufen. Fehler werden je nach `ErrorKinds` als `PostingAlreadyReversedException`, `PostingReversalTargetNotVerifiableException` oder `InvalidOperationException` weitergeworfen. |
| Transaktionsbeginn | Z. 116 | `using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);` |
| Erneutes Lesen | Z. 125-151 | Original und Gruppenpostings werden erneut über denselben scoped Kontext gelesen. Der Kommentar Z. 119-124 beschreibt ausdrücklich, dass dies kein Locking/Frischlesen ist; die eigentliche Nebenläufigkeitskontrolle ist das guarded `ExecuteUpdateAsync`. |
| Gruppenmitglieder bestimmen | Z. 136-146 | `GetRelatedPostingsAsync` lädt alle anderen Postings derselben `GroupId`; `allPostings = relatedPostings.Prepend(original).ToList()`. Betroffene Security-Ids werden distinct gesammelt. |
| All-or-nothing-Prüfung | Z. 147-151 | Wenn irgendein Gruppenmitglied bereits `ReversedByPostingId` trägt, wird mit `InvalidOperationException` abgebrochen. |
| Stornopostings erzeugen | Z. 155-163 | Eine einzige neue `newGroupId` wird für alle Stornopostings der Gruppe erzeugt. Für jedes Original wird `CreateReversalPosting` aufgerufen; alle Reversals werden mit `_context.Postings.Add` hinzugefügt. |
| Originalpostings beanspruchen | Z. 165-168 | Die Paare werden deterministisch nach `Posting.Id` sortiert und einzeln über `ClaimOriginalPostingForReversalAsync` markiert/beansprucht. |
| Erstes Speichern | Z. 170-171 | `SaveChangesAsync` speichert die hinzugefügten Stornopostings und die Änderungen an den Originalen innerhalb der Transaktion. |
| Reversal-StatementDraft | Z. 173-180 | `ResolveReversalStatementDraftSource` wählt eine Bankbuchung mit Konto. Ohne eine solche Buchung wird abgebrochen. `CreateReversalStatementDraftAsync` erzeugt den Draft und speichert ihn selbst in Z. 589-590 innerhalb derselben äußeren Transaktion. |
| Aggregatfortschreibung | Z. 181-185 | Für jedes neu erzeugte Stornoposting wird `_aggregateService.UpsertForPostingAsync(reversal, ct)` aufgerufen. Die Originalpostings werden hier nicht erneut an den Aggregatservice übergeben. |
| Zweites Speichern | Z. 187 | `SaveChangesAsync` speichert die durch die Aggregat-Upserts erzeugten/geänderten `PostingAggregate`-Entities. |
| Portfolio-Cache | Z. 194-201 | Bei Security-Postings wird der datenbankbasierte Portfolio-Report-Cache vor dem Commit invalidiert; ein Fehler führt daher noch in den Rollback-Pfad. |
| Commit | Z. 203-204 | `transaction.CommitAsync(ct)` ist die letzte Anweisung im transaktionalen `try`-Block. |
| Rollback und Tracker-Reset | Z. 206-228 | Bei jeder Exception wird geloggt, `transaction.RollbackAsync(CancellationToken.None)` ausgeführt und anschließend garantiert `ResetUnitOfWorkAfterRollback(preOperationSnapshots)` aufgerufen. Die ursprüngliche Exception wird danach erneut geworfen. |
| Post-Commit-Invalidierung | Z. 231-239 | Der memory-backed Return-Analysis-Cache wird erst nach erfolgreichem Commit je betroffenem Wertpapier invalidiert. |

## Gruppenstorno: Ist-Zustand

| Aspekt | Ist-Zustand |
|---|---|
| Gruppenbildung | `GetRelatedPostingsAsync` verwendet ausschließlich die `GroupId` des angefragten Postings und schließt das angefragte Posting selbst aus (Z. 411-414). Bei `GroupId == Guid.Empty` existieren keine related postings (Z. 405-409). |
| Vollständige Gruppe | In `ReversePostingAsync` wird `allPostings` aus dem angefragten Original plus allen related postings gebildet (Z. 136-141). |
| All-or-nothing | Bereits teilweise stornierte Gruppen werden in der Vorvalidierung mit `ReversalValidationErrorKind.PartiallyReversedGroup` abgelehnt (Z. 379-384) und in der Transaktion defensiv erneut geprüft (Z. 147-151). |
| Neue Storno-Gruppe | Alle für ein manuelles Gruppenstorno erzeugten Reversal-Postings teilen sich eine einzige neu erzeugte `GroupId` (Z. 155, Z. 500). |
| Beträge | Jedes Reversal erhält den exakt negierten Betrag seines eigenen Originalpostings (`-original.Amount`, Z. 492). Die Originalbeträge bleiben unverändert. Es gibt keine Nullung der Originale beim manuellen Storno. |
| Mengen | Bei Security-Postings wird eine vorhandene `Quantity` ebenfalls exakt negiert; `null` bleibt `null` (Z. 497). |
| Aggregate | Nur die invertierten Reversal-Postings werden an `UpsertForPostingAsync` übergeben (Z. 182-185). Dadurch werden die vorzeichenerhaltenden Beträge additiv in die Periodenaggregate geschrieben. |
| Kontosalden | `ReversePostingAsync` ruft `Account.AdjustBalance` nicht auf. In der gesamten Datei `PostingReversalService.cs` existiert kein `AdjustBalance`-Aufruf. |
| Draft-Quelle | Das angefragte Posting wird bevorzugt, wenn es ein Bankposting mit Konto ist; sonst wird das erste Bankposting mit Konto in der Gruppe verwendet (Z. 681-689). |
| Draft-Betrag | Der Reversal-`StatementDraft` spiegelt `draftSource.Amount` ohne Invertierung (Z. 532-535). |

## Methodenbestand `PostingAggregateService`

Datei: `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs`

| Methode / Zeilen | Sichtbarkeit | Zweck | Transaktions- und Speicherfolge | Betrags- und Vorzeichenbehandlung |
|---|---|---|---|---|
| `PostingAggregateService(AppDbContext db)` Z. 19-22 | `public` Konstruktor | Speichert den `AppDbContext`. | Keine Transaktion, keine Speicherung. | Keine Betragsoperation. |
| `GetPeriodStart(DateTime date, AggregatePeriod p)` Z. 30-41 | `internal static` | Berechnet den Periodenbeginn für Month, Quarter, HalfYear und Year. | Keine Datenbankoperation. | Keine Betragsoperation. |
| `UpsertForPostingAsync(Posting posting, CancellationToken ct)` Z. 50-117 | `public` | Erzeugt oder aktualisiert Aggregatzeilen für ein einzelnes Posting über vier Perioden und jeweils Booking- und Valuta-Datum. | Keine eigene Transaktion, kein `BeginTransactionAsync`, kein `SaveChangesAsync`, kein Commit/Rollback. Die Methode lädt vorhandene Aggregate ggf. per `FirstOrDefaultAsync`, fügt neue Aggregatentities mit `_db.PostingAggregates.Add(agg)` hinzu und verändert sie im ChangeTracker. Das XML-Dokumentation in Z. 49 beschreibt den Aufrufer als verantwortlich für `SaveChanges`. | `Amount == 0m` führt zu sofortigem Return (Z. 52). `agg.Add(posting.Amount)` wird unverändert mit dem vorzeichenbehafteten Betrag aufgerufen (Z. 92). Negative Beträge werden daher algebraisch addiert; es gibt kein `Math.Abs` und keine Deltaberechnung gegenüber einem früheren Betrag. |
| `RebuildForUserAsync(Guid userId, Action<int,int> progressCallback, CancellationToken ct)` Z. 128-241 | `public` | Löscht alle Aggregatzeilen im Benutzer-Scope, berechnet sie aus den aktuellen Postings neu und setzt anschließend `Account.CurrentBalance` aus der Rohsumme der Bankpostings neu. | Keine eigene explizite Transaktion und kein Commit/Rollback. Persistenzfolge: `ExecuteDeleteAsync` in Z. 137-142; batchweise `SaveChangesAsync` beim Einfügen in Z. 207-208 und Z. 216-217; abschließendes `SaveChangesAsync` nach den Kontosalden in Z. 240. | Ruft `Account.AdjustBalance(delta)` in Z. 237 auf, wobei `delta = val - acc.CurrentBalance` ist (Z. 234). `val` ist die Gruppensumme `Sum(x => x.Amount)` aller Bankpostings des Kontos (Z. 223-227). Bei Konten ohne Bankpostings wird `0m` verwendet (Z. 232). |

## `UpsertForPostingAsync`: exakte Aggregatbildung

Datei: `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs`, Z. 50-117

| Aspekt | Ist-Zustand |
|---|---|
| Nullbeträge | Ein Posting mit `posting.Amount == 0m` wird vollständig ignoriert (Z. 52). Es werden weder vorhandene Aggregate gelesen noch neue angelegt oder verändert. |
| Valuta-Fallback | Wenn `posting.ValutaDate == DateTime.MinValue` ist, wird das übergebene Posting selbst per `posting.SetValutaDate(posting.BookingDate)` mutiert (Z. 53-54). |
| Perioden | Für jedes Posting werden immer `Month`, `Quarter`, `HalfYear` und `Year` verarbeitet (Z. 55-56). |
| Datumsarten | Pro Periode werden ein Booking-Aggregat und ein Valuta-Aggregat fortgeschrieben (je nach `PostingKind` Z. 97-112). |
| Aggregatschlüssel | Der Schlüssel besteht aus `Kind`, genau einer fachlichen Dimension je nach Postingkind (`AccountId`, `ContactId`, `SavingsPlanId` oder `SecurityId`/`SecuritySubType`), `Period`, `PeriodStart` und `DateKind` (Z. 63-71 bzw. 75-84). |
| Lokale/DB-Suche | Zuerst wird `_db.PostingAggregates.Local` durchsucht (Z. 63-71); bei einem Miss wird die Datenbank per `FirstOrDefaultAsync` abgefragt (Z. 75-84). |
| Neuanlage | Fehlt die Zeile, wird `new PostingAggregate(...)` erzeugt und mit `_db.PostingAggregates.Add(agg)` hinzugefügt (Z. 87-91). |
| Fortschreibung | Danach wird genau einmal `agg.Add(posting.Amount)` ausgeführt (Z. 92). Es gibt keine Prüfung, ob dasselbe Posting bereits zuvor fortgeschrieben wurde, und keine Speicherung eines bereits angewendeten Betrags. |
| Vorzeichen | Das Vorzeichen von `posting.Amount` bleibt unverändert erhalten. Positive Beträge erhöhen die Summe, negative Beträge verringern sie algebraisch. |
| Speicherung | Die Methode ruft `SaveChangesAsync` nicht auf. Persistenz entsteht erst durch einen späteren Speichervorgang des Aufrufers. |
| Salden | Die Methode ruft `Account.AdjustBalance` nicht auf. |

## `RebuildForUserAsync`: exakte Verarbeitungsreihenfolge

Datei: `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs`, Z. 128-241

| Schritt | Zeilen | Ist-Zustand |
|---|---:|---|
| Benutzer-Scope laden | Z. 131-134 | IDs aller konten-, kontakt-, sparplan- und security-Entities des Benutzers werden mit `AsNoTracking` geladen. |
| Aggregate löschen | Z. 137-142 | Bestehende `PostingAggregates`, deren eine Dimension zum Benutzer-Scope gehört, werden mit `ExecuteDeleteAsync` set-basiert gelöscht. |
| Postings laden | Z. 145-151 | Relevante Postings werden minimal projiziert und mit `AsNoTracking` geladen. Es werden Kind, Dimensions-IDs, Booking-/Valuta-Datum, `Amount` und `SecuritySubType` gelesen. |
| In-Memory-Verdichtung | Z. 153-186 | Pro Posting werden alle vier Perioden sowie jeweils Booking- und Valuta-Aggregat in einem Dictionary summiert. `Amount == 0m` wird übersprungen (Z. 159). Das Vorzeichen bleibt unverändert erhalten; die Summe ist `curr + p.Amount` (Z. 177-184). |
| Valuta-Fallback im Rebuild | Z. 166 | `DateTime.MinValue` wird nur für die Berechnung durch `BookingDate` ersetzt; das Posting selbst wird nicht mutiert. |
| Batch-Insert | Z. 188-218 | Nicht-nullsummige Aggregatwerte werden als neue `PostingAggregate`-Zeilen in Batches von 500 eingefügt. Bei vollem Batch erfolgt `SaveChangesAsync` in Z. 207-208, der Restbatch in Z. 216-217. |
| Fortschritt | Z. 210, 220 | Nach jedem gespeicherten vollen Batch wird `progressCallback(processed,total)` aufgerufen; am Ende `progressCallback(total,total)`. |
| Kontosalden-Rohsumme | Z. 222-228 | Für jedes Konto des Benutzers wird `Balance = g.Sum(x => x.Amount)` über alle Bankpostings berechnet. Die Query filtert nur `Kind == PostingKind.Bank`, vorhandene `AccountId` und Konten des Benutzers; es gibt keinen Ausschluss stornierter oder stornierender Postings und keine Stichtagsbegrenzung. |
| Saldenangleichung | Z. 229-239 | Alle Accounts des Benutzers werden getrackt geladen. Pro Konto wird `delta = val - acc.CurrentBalance` gebildet. Nur bei `delta != 0m` wird `acc.AdjustBalance(delta)` aufgerufen. Dadurch entspricht der Zielwert anschließend der berechneten Rohsumme bzw. `0m` bei fehlenden Bankpostings. |
| Abschließendes Speichern | Z. 240 | `SaveChangesAsync` speichert die Saldenänderungen. |
| Transaktionalität | Gesamte Methode | Es gibt kein `BeginTransactionAsync`, kein explizites Commit und kein explizites Rollback. Löschen, Batch-Inserts und Saldenupdate sind separate Persistenzschritte im selben `DbContext`. |

`Account.AdjustBalance(decimal delta)` selbst addiert das übergebene Delta vorzeichenerhaltend: `CurrentBalance += delta; Touch();` (`FinanceManager.Domain/Accounts/Account.cs`, Z. 129-133).

## `ReversePreliminaryPostingsAsync`: Ist-Zustand

Die Methode liegt nicht in `PostingReversalService.cs`, sondern in `FinanceManager.Infrastructure/Statements/StatementDraftService.Preliminary.cs`, Z. 65-115. Sie wird aus `StatementDraftService.BookCoreAsync` nur dann aufgerufen, wenn der zu buchende Draft nicht vorläufig ist: `if (!draft.IsPreliminary) { await ReversePreliminaryPostingsAsync(...); }` (`StatementDraftService.cs`, Z. 2609-2612).

| Methode / Zeilen | Sichtbarkeit | Zweck | Transaktions- und Speicherfolge | Betrags- und Vorzeichenbehandlung |
|---|---|---|---|---|
| `ReversePreliminaryPostingsAsync(Guid accountId, Guid ownerUserId, HashSet<Guid> securityIdsToInvalidate, CancellationToken ct)` Z. 65-115 | `private` | Ersetzt unumkehrte vorläufige Buchungen eines Bankkontos samt ihren Gruppenpostings durch Nullbetrags-Marker und markiert Originale als storniert. | Keine eigene Transaktion, kein eigenes `SaveChangesAsync`, kein Commit/Rollback innerhalb der Methode. Beim relationalen Provider läuft sie innerhalb der von `BookAsync` in `StatementDraftService.cs` Z. 2454 geöffneten Transaktion; `BookCoreAsync` wird in Z. 2458 aufgerufen, der Commit folgt in Z. 2459 und ein Rollback in Z. 2463. Im InMemory-Zweig Z. 2444-2452 wird `BookCoreAsync` ohne Transaktion ausgeführt. | Für jedes Original wird ein Reversal mit `amount: 0m` (Z. 98) und `quantity: null` (Z. 103) erzeugt. Das Original wird per `original.ZeroAmount()` auf `0m` gesetzt (Z. 108). Es wird kein negativer Betrag erzeugt. `Account.AdjustBalance` wird nicht aufgerufen. |
| `UpsertAggregatesAsync(Domain.Postings.Posting posting, CancellationToken ct)` (`StatementDraftService.Aggregates.cs` Z. 6-9) | `private` | Delegiert die Aggregatfortschreibung beim normalen Buchen an `_aggregateService.UpsertForPostingAsync`. | Keine eigene Speicherung. | Reicht den Betrag unverändert weiter. |

### Verarbeitungsdetails der vorläufigen Ersetzung

| Aspekt | Ist-Zustand |
|---|---|
| Auswahl der Ausgangspostings | Zunächst werden unumkehrte vorläufige Bankpostings des Kontos geladen: `AccountId == accountId`, `Kind == Bank`, `IsPreliminary`, `!ReversedByPostingId.HasValue` (Z. 67-69). |
| Gruppenerweiterung | Aus diesen Bankpostings werden die distinct `GroupId`s gebildet (Z. 76). Anschließend werden alle unumkehrten Postings dieser Gruppen geladen, ohne erneutes `IsPreliminary`-Kriterium (Z. 77-79). |
| Security-Cache-Kandidaten | Für alle Security-Postings dieser Gruppen werden die Security-Ids in `securityIdsToInvalidate` gesammelt (Z. 81-84). |
| Gruppen-ID der Marker | Für jedes einzelne Originalposting wird eine eigene neue `newGroupId` erzeugt (Z. 88). Die Marker einer ursprünglichen Gruppe erhalten daher nicht gemeinsam dieselbe neue Gruppen-ID. |
| Referenzen und Datum | Kind, Account-, Contact-, SavingsPlan- und Security-Referenz, Booking-/Valuta-Datum, Recipient, Description und SecuritySubType werden vom Original übernommen (Z. 91-102). |
| Markerbetrag | `amount` ist fest `0m` (Z. 98). Es erfolgt keine invertierte Betragsbuchung. |
| Menge | `quantity` ist fest `null` (Z. 103). |
| Subject | Das Subject erhält wie beim manuellen Storno den Präfix `REVERSAL:` bzw. den Text `REVERSAL` (Z. 99). |
| Vorläufigkeitsflag | Der Marker wird mit `.SetIsPreliminary(false)` als nicht vorläufig markiert (Z. 104-105). |
| Verlinkung | Das Original wird mit `original.SetReversedBy(reversal, ownerUserId)` als storniert markiert (Z. 109), der Marker mit `reversal.SetReversalFor(original)` als Storno des Originals (Z. 110). |
| Nullung des Originals | `original.ZeroAmount()` (Z. 108) sichert den bisherigen Betrag in `OriginalAmount` und setzt `Amount` auf `0m`; die Domainmethode steht in `FinanceManager.Domain/Postings/Posting.cs` Z. 495-503. |
| Aggregat-Aufrufe | Für jedes Paar werden nacheinander `_aggregateService.UpsertForPostingAsync(reversal, ct)` und `_aggregateService.UpsertForPostingAsync(original, ct)` aufgerufen (Z. 112-113). |
| Tatsächliche Aggregatwirkung | Da sowohl der Marker als auch das genullte Original zum Aufrufzeitpunkt `Amount == 0m` haben, kehrt `UpsertForPostingAsync` jeweils sofort zurück (`PostingAggregateService.cs` Z. 52). Die beiden Aufrufe verändern im Ist-Zustand keine Aggregatbeträge. |
| Saldenwirkung | In `ReversePreliminaryPostingsAsync` gibt es keinen `Account.AdjustBalance`-Aufruf und keine andere Saldenfortschreibung. |
| Speicherung | Die Methode speichert nicht selbst. Ihre Änderungen werden erst durch spätere `SaveChangesAsync`-Aufrufe des umgebenden Buchungslaufs persistent. In `BookCoreAsync` erfolgen sichtbare Speicherpunkte u. a. bei Teilbuchung Z. 2809 und Z. 2815 sowie bei vollständiger Buchung Z. 2836; zusätzliche fachliche Speicherungen können in aufgerufenen Hilfsfunktionen erfolgen. |

Zum Vergleich des umgebenden Buchungspfads, ohne diesen vollständig zu inventarisieren: Beim normalen Erzeugen einer Bank-/Kontaktbuchung in `CreateBankAndContactPostingAsync` werden die Aggregat-Upserts unmittelbar nach dem Hinzufügen der Postings aufgerufen (`StatementDraftService.cs` Z. 2644-2651), und der Kontosaldo wird für die Bankbuchung mit `account.AdjustBalance(amount)` angepasst, wenn `amount != 0m` ist (Z. 2659-2663).

## `PostingTypeEvaluator`: Relevanz und Methodenbestand

Datei: `FinanceManager.Domain/Postings/PostingTypeEvaluator.cs`

| Methode / Zeilen | Sichtbarkeit | Zweck | Betrags-/Vorzeichenbehandlung |
|---|---|---|---|
| `NormalizeUmlauts(string? text)` Z. 19-27 | `public static` | Ersetzt deutsche Umlaute und `ß` durch ASCII-ähnliche Schreibweisen. | Keine Betragsoperation. |
| `NormalizeForRuleMatch(string? text)` Z. 34-35 | `public static` | Normalisiert Text für Regelmatching: Umlaute, Lowercase und Whitespace-Entfernung. | Keine Betragsoperation. |
| `Evaluate(IReadOnlyCollection<AccountPostingRule> rules, string? subject, string? bookingDescription, decimal amount)` Z. 48-66 | `public static` | Prüft zuerst Account-Posting-Rules in `OrderIndex`-Reihenfolge; ohne Regelmatch erfolgt Fallback auf das Betragsvorzeichen. | `EvaluateByAmountSign(amount)` ist der Fallback (Z. 65). |
| `EvaluateByAmountSign(decimal amount)` Z. 74-75 | `public static` | Klassifiziert allein anhand des Betragsvorzeichens. | `amount < 0m` ergibt `BankPostingType.Outflow`; `0m` und positive Beträge ergeben `BankPostingType.Inflow`. |
| `Resolve(BankPostingType proposed, decimal amount)` Z. 84-85 | `public static` | Behält einen bereits angegebenen Typ bei und nutzt das Betragsvorzeichen nur bei `Unspecified`. | Nur `BankPostingType.Unspecified` löst die Vorzeichenklassifizierung aus. |

Einordnung im untersuchten Ausschnitt:

- `PostingReversalService.cs` und `PostingAggregateService.cs` verwenden `PostingTypeEvaluator` nicht direkt.
- `CreateReversalPosting` ruft `SetPostingType` nicht auf. Die `Posting`-Entity initialisiert `PostingType` standardmäßig mit `BankPostingType.Unspecified` (`FinanceManager.Domain/Postings/Posting.cs` Z. 277); die invertierte Betragsumkehr führt im manuellen Storno daher nicht automatisch zu einer neuen Typklassifizierung.
- Auch `ReversePreliminaryPostingsAsync` ruft `SetPostingType` nicht auf.
- Der Evaluator wird im umgebenden Buchungspfad beim normalen Erzeugen von Bankpostings verwendet, z. B. `.SetPostingType(PostingTypeEvaluator.Resolve(e.PostingType, amount))` in `StatementDraftService.cs` Z. 2644-2649 und analog in Z. 2984-2989.

## Zentrale Aufrufmatrix

| Verarbeitung | `BeginTransactionAsync` | `SaveChangesAsync` | `UpsertForPostingAsync` | `AdjustBalance` | Commit / Rollback |
|---|---|---|---|---|---|
| `PostingReversalService.ReversePostingAsync` | Ja, Z. 116, `ReadCommitted` | Z. 171; innerhalb Draft-Erzeugung Z. 590; Z. 187 | Ja, nur für Reversal-Postings, Z. 182-185 | Nein | Commit Z. 204; Rollback Z. 214 mit `CancellationToken.None`; Tracker-Reset Z. 226 |
| `StatementDraftService.ReversePreliminaryPostingsAsync` | Keine eigene Transaktion | Kein eigenes Speichern | Ja für Marker und genulltes Original, Z. 112-113; beide wegen `Amount == 0m` ohne Aggregatwirkung | Nein | Nutzt beim relationalen Provider die äußere `BookAsync`-Transaktion: Begin Z. 2454, Commit Z. 2459, Rollback Z. 2463 |
| `PostingAggregateService.UpsertForPostingAsync` | Nein | Nein | Methode selbst | Nein | Kein Commit/Rollback |
| `PostingAggregateService.RebuildForUserAsync` | Nein | Ja, batchweise Z. 207-208 und Z. 216-217; Salden Z. 240 | Nein; berechnet Summen direkt | Ja, Z. 237 mit delta zur Rohsumme | Kein explizites Commit/Rollback |
| `StatementDraftService.CreateBankAndContactPostingAsync` (normaler Buchungspfad, Kontext) | Keine eigene Transaktion; läuft innerhalb `BookAsync` | Kein eigenes direktes Speichern an dieser Stelle | Ja über `UpsertAggregatesAsync`, Z. 2649 und 2651 | Ja für Bankbetrag ungleich null, Z. 2659-2663 | Commit/Rollback durch äußere `BookAsync`-Transaktion |

## Datei- und Zeilenindex der wichtigsten Ist-Zustände

| Thema | Fundstelle |
|---|---|
| Invertierte manuelle Stornobeträge | `FinanceManager.Infrastructure/Postings/PostingReversalService.cs` Z. 483-498 |
| Manuelles Gruppenstorno / gemeinsame neue Gruppen-ID | `FinanceManager.Infrastructure/Postings/PostingReversalService.cs` Z. 155-168, Z. 500 |
| Aggregatfortschreibung im manuellen Storno | `FinanceManager.Infrastructure/Postings/PostingReversalService.cs` Z. 181-187 |
| Fehlende Saldenfortschreibung im manuellen Storno | kein `AdjustBalance`-Aufruf in `FinanceManager.Infrastructure/Postings/PostingReversalService.cs` |
| Nullbetrags-Ersetzung vorläufiger Buchungen | `FinanceManager.Infrastructure/Statements/StatementDraftService.Preliminary.cs` Z. 86-114 |
| Nullung unter Erhalt von `OriginalAmount` | `FinanceManager.Domain/Postings/Posting.cs` Z. 495-503 |
| Ignorieren von Nullbeträgen in Aggregaten | `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs` Z. 52 |
| Additive, vorzeichenerhaltende Aggregatfortschreibung | `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs` Z. 92 |
| Rebuild-Aggregatsummen aus Rohpostings | `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs` Z. 157-185 |
| Rebuild-Kontosalden als Rohsumme der Bankpostings | `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs` Z. 222-240 |
| Implementierung von `Account.AdjustBalance` | `FinanceManager.Domain/Accounts/Account.cs` Z. 129-133 |
| Vorzeichenfallback für Bankbuchungstypen | `FinanceManager.Domain/Postings/PostingTypeEvaluator.cs` Z. 74-75 |
