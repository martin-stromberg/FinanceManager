# Bestandsaufnahme: `SavingsPlanService.ReportActualBalanceAsync`

## Untersuchter Ausschnitt

Primär untersucht wurde `FinanceManager.Infrastructure/Savings/SavingsPlanService.cs`, Methode `ReportActualBalanceAsync` in den Zeilen 625-672. Zur eindeutigen Einordnung der erzeugten Posting- und Aggregatdaten wurden zusätzlich die unmittelbar verwendeten Verträge und Implementierungen in `FinanceManager.Domain/Postings/Posting.cs`, `FinanceManager.Domain/Postings/PostingAggregate.cs`, `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs`, `FinanceManager.Shared/Dtos/SavingsPlans/SavingsPlanPostingSubType.cs` und `FinanceManager.Shared/Dtos/SavingsPlans/SavingsPlanRequests.cs` herangezogen.

## Methodenübersicht

| Methode | Datei / Zeilen | Sichtbarkeit / Art | Ist-Verhalten im untersuchten Ablauf |
|---|---:|---|---|
| `SavingsPlanService.ReportActualBalanceAsync(Guid id, Guid ownerUserId, decimal reportedBalance, CancellationToken ct)` | `FinanceManager.Infrastructure/Savings/SavingsPlanService.cs:625-672` | `public async Task<SavingsPlanActualReportResponse>` | Prüft Plan und Kontoverlinkungen, berechnet die Differenz zum akkumulierten Plansaldo, erzeugt ein Korrekturposting, speichert es und schreibt anschließend optional Aggregate fort. |
| Unmittelbar aufgerufene private Hilfsmethoden von `ReportActualBalanceAsync` | `FinanceManager.Infrastructure/Savings/SavingsPlanService.cs` | — | Nicht vorhanden. Die Methode ruft keine private Hilfsmethode der Klasse auf. Die vorhandene private Hilfsmethode `ComputeSchedule` (`SavingsPlanService.cs:395-566`) gehört zur Analyselogik und wird von `ReportActualBalanceAsync` nicht aufgerufen. |
| `Posting.SetSavingsPlanSubType(SavingsPlanPostingSubType subType)` | `FinanceManager.Domain/Postings/Posting.cs:265-270` | `public Posting` | Setzt die Eigenschaft `SavingsPlanSubType`, ruft `Touch()` auf und gibt dieselbe `Posting`-Instanz zurück. |
| `PostingAggregateService.UpsertForPostingAsync(Posting posting, CancellationToken ct)` | `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs:50-117` | `public async Task` | Fortschreibung der Periodenaggregate für ein Posting im DbContext; die Methode enthält selbst keinen `SaveChangesAsync`-Aufruf. |
| Lokale Funktion `Upsert(...)` innerhalb von `UpsertForPostingAsync` | `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs:61-93` | lokale Funktion | Sucht ein passendes Aggregat zuerst in `_db.PostingAggregates.Local`, dann in der Datenbank, legt es bei Bedarf an und addiert `posting.Amount`. |
| `PostingAggregate.Add(decimal delta)` | `FinanceManager.Domain/Postings/PostingAggregate.cs:143-148` | `public void` | Ignoriert `delta == 0m`; sonst wird `Amount += delta` ausgeführt und `Touch()` aufgerufen. |

## Ablauf und Speicherfolge von `ReportActualBalanceAsync`

| Schritt | Zeilen | Ist-Zustand |
|---|---:|---|
| Plan laden | 627 | Der Sparplan wird mit `_db.SavingsPlans.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id && p.OwnerUserId == ownerUserId, ct)` geladen. Die Abfrage filtert auf Plan-ID und `OwnerUserId`. |
| Plan vorhanden | 628 | Ist der Plan nicht vorhanden oder gehört er nicht zum übergebenen Benutzer, wird `new ArgumentException("Savings plan not found", nameof(id))` geworfen. |
| Kontoverlinkungen prüfen | 630-631 | Mit `_db.SavingsPlanAccountLinks.AsNoTracking().AnyAsync(l => l.SavingsPlanId == id, ct)` wird nur das Vorhandensein mindestens einer Verlinkung zur Plan-ID geprüft. |
| Verlinkte Konten ablehnen | 632-635 | Bei mindestens einer Verlinkung wird `InvalidOperationException("Actual-balance reports are only allowed for savings plans without linked accounts")` geworfen; es wird dann kein Posting erzeugt. |
| Stichtag für die bestehende Summe | 637 | `today` ist `DateTime.Today`. |
| Akkumulierten Betrag berechnen | 638-640 | Summiert werden `Amount`-Werte aller Postings mit `SavingsPlanId == id`, `Kind == PostingKind.SavingsPlan` und `BookingDate <= today`. Die Abfrage enthält keinen Filter auf `SavingsPlanSubType`, `ReversedByPostingId`, `ReversalForPostingId` oder `IsPreliminary`. |
| Differenz berechnen | 641 | `difference = reportedBalance - accumulated`. Es gibt keine Fallunterscheidung oder Ablehnung für positive, negative oder nullwertige Differenzen. |
| Buchungsdatum des Korrekturpostings | 643-645 | `now` ist `DateTime.UtcNow.Date`. Der Kommentar beschreibt die Buchung zum heutigen Datum für die aktuelle Sicht. Die Summenabfrage verwendet zuvor `DateTime.Today`; das neue Posting verwendet `DateTime.UtcNow.Date`. |
| Posting erzeugen | 646-661 | Ein `Posting` wird erzeugt und unmittelbar mit `.SetSavingsPlanSubType(SavingsPlanPostingSubType.ActualReport)` markiert. Details siehe Abschnitt „Posting-Erzeugung“. |
| Posting dem DbContext hinzufügen | 662 | `_db.Postings.Add(posting)`. |
| Erster Speichervorgang | 663 | `await _db.SaveChangesAsync(ct)` speichert das neue Posting, bevor die Aggregatfortschreibung aufgerufen wird. |
| Aggregatservice prüfen | 665 | Die Aggregatfortschreibung erfolgt nur, wenn `_aggregateService != null` ist. |
| Aggregatfortschreibung aufrufen | 667 | `await _aggregateService.UpsertForPostingAsync(posting, ct)`. |
| Zweiter Speichervorgang | 668 | `await _db.SaveChangesAsync(ct)` speichert die durch die Aggregatfortschreibung vorgenommenen DbContext-Änderungen. Dieser Aufruf erfolgt nur im nicht-`null`-Fall des Aggregatservices. |
| Rückgabe | 671 | Rückgabe ist `new SavingsPlanActualReportResponse(posting.Id, difference, accumulated + difference)`. |

## Posting-Erzeugung im Detail

Der Konstruktoraufruf in `SavingsPlanService.cs:646-660` verwendet die `Posting`-Konstruktorüberladung `Posting(...)` aus `FinanceManager.Domain/Postings/Posting.cs:108-145`.

| Konstruktorparameter / Feld | Übergebener Wert in `ReportActualBalanceAsync` | Zeilen |
|---|---|---:|
| `sourceId` | `id`; Kommentar: „the plan itself is the origin of the correction“ | `SavingsPlanService.cs:647` |
| `kind` | `PostingKind.SavingsPlan` | `SavingsPlanService.cs:648` |
| `accountId` | `null` | `SavingsPlanService.cs:649` |
| `contactId` | `null` | `SavingsPlanService.cs:650` |
| `savingsPlanId` | `id` | `SavingsPlanService.cs:651` |
| `securityId` | `null` | `SavingsPlanService.cs:652` |
| `bookingDate` | `now` (`DateTime.UtcNow.Date`) | `SavingsPlanService.cs:653`, `645` |
| `valutaDate` | `now` (`DateTime.UtcNow.Date`) | `SavingsPlanService.cs:654`, `645` |
| `amount` | `difference` | `SavingsPlanService.cs:655`, `641` |
| `subject` | `"Istmeldung"` | `SavingsPlanService.cs:656` |
| `recipientName` | `null` | `SavingsPlanService.cs:657` |
| `description` | `null` | `SavingsPlanService.cs:658` |
| `securitySubType` | `null` | `SavingsPlanService.cs:659` |
| `quantity` | `null` | `SavingsPlanService.cs:660` |
| `SavingsPlanSubType` | `SavingsPlanPostingSubType.ActualReport` per Fluent-Aufruf | `SavingsPlanService.cs:661` |

Weitere vom verwendeten `Posting`-Konstruktor gesetzte Ist-Werte:

| Feld | Ist-Wert | Zeilen |
|---|---|---:|
| `SourceId` | `Guards.NotEmpty(sourceId, nameof(sourceId))` | `Posting.cs:124` |
| Zielreferenz-Validierung | Ausnahme, wenn `accountId`, `contactId`, `savingsPlanId` und `securityId` alle `null` sind; hier ist `savingsPlanId` gesetzt | `Posting.cs:125-128` |
| `AccountId` | `null` | `Posting.cs:130` in Verbindung mit `SavingsPlanService.cs:649` |
| `ContactId` | `null` | `Posting.cs:131` in Verbindung mit `SavingsPlanService.cs:650` |
| `SavingsPlanId` | Plan-ID `id` | `Posting.cs:132` in Verbindung mit `SavingsPlanService.cs:651` |
| `SecurityId` | `null` | `Posting.cs:133` in Verbindung mit `SavingsPlanService.cs:652` |
| `GroupId` | `Guid.Empty`; Kommentar: wird über `SetGroup` gesetzt | `Posting.cs:141` |
| `ParentId` | `null` | `Posting.cs:143` |
| `OriginalAmount` | `null` | `Posting.cs:144` |

`SavingsPlanPostingSubType.ActualReport` ist derzeit der einzige Enum-Wert und hat den numerischen Wert `0` (`FinanceManager.Shared/Dtos/SavingsPlans/SavingsPlanPostingSubType.cs:7-14`). Die Enum-Dokumentation beschreibt den Wert als manuelle Korrekturbuchung für die Istmeldung, die nur für Sparpläne ohne verlinkte Konten zulässig ist, keine Kontobewegung erzeugt und von Budget-Ist-Werten ausgeschlossen ist (`SavingsPlanPostingSubType.cs:9-13`).

## `AccountId`-Bezug und Kontosalden

| Aspekt | Ist-Zustand | Zeilen |
|---|---|---:|
| `AccountId` des erzeugten Postings | Der dritte Konstruktorparameter ist `null`; damit wird `Posting.AccountId` auf `null` gesetzt. | `SavingsPlanService.cs:649`, `Posting.cs:130` |
| Verlinkte Konten | Bereits das Vorhandensein eines Eintrags in `SavingsPlanAccountLinks` für die Plan-ID führt zum Abbruch mit `InvalidOperationException`. | `SavingsPlanService.cs:630-635` |
| Laden eines `Account`-Datensatzes | In `ReportActualBalanceAsync` wird kein `Account` geladen. | `SavingsPlanService.cs:625-672` |
| Änderung von `Account.CurrentBalance` | In `ReportActualBalanceAsync` gibt es keinen Aufruf von `AdjustBalance` und keine sonstige Zuweisung oder Aktualisierung eines Kontosaldos. | `SavingsPlanService.cs:625-672` |
| Aggregatdimension Konto | Für `PostingKind.SavingsPlan` ruft `UpsertForPostingAsync` die lokale Funktion mit `accountId: null` auf. | `PostingAggregateService.cs:105-108` |

`SavingsPlanAccountLink` ist eine explizite Many-to-many-Verknüpfung zwischen `SavingsPlan` und `Account`; das Paar `(SavingsPlanId, AccountId)` ist laut Klassendokumentation eindeutig, und Verknüpfungen sind nur zwischen Plan und Konto desselben Besitzers zulässig (`FinanceManager.Domain/Savings/SavingsPlanAccountLink.cs:5-12`). Die Prüfung in `ReportActualBalanceAsync` verwendet jedoch nur `l.SavingsPlanId == id`; eine zusätzliche Owner-Bedingung ist in dieser Abfrage nicht enthalten (`SavingsPlanService.cs:630-631`).

## `UpsertForPostingAsync` im Ist-Zustand

| Aspekt | Ist-Zustand | Zeilen |
|---|---|---:|
| Nullbeträge | `if (posting.Amount == 0m) { return; }`: Für ein Posting mit Betrag `0m` wird keine Aggregatzeile gesucht, erzeugt oder verändert. | `PostingAggregateService.cs:52` |
| Valutadatum-Fallback | Ist `posting.ValutaDate == DateTime.MinValue`, wird es auf `posting.BookingDate` gesetzt. Das hier erzeugte ActualReport-Posting erhält bereits im Konstruktor `ValutaDate = now`. | `PostingAggregateService.cs:53-54`, `SavingsPlanService.cs:654` |
| Perioden | Fortgeschrieben werden `AggregatePeriod.Month`, `Quarter`, `HalfYear` und `Year`. | `PostingAggregateService.cs:55` |
| Periodenstarts | Pro Periode werden `bookingStart` aus `posting.BookingDate` und `valutaStart` aus `posting.ValutaDate` berechnet. | `PostingAggregateService.cs:58-59` |
| Aggregatschlüssel | Die Suche verwendet `Kind`, `AccountId`, `ContactId`, `SavingsPlanId`, `SecurityId`, `SecuritySubType`, `Period`, `PeriodStart` und `DateKind`. `SavingsPlanSubType` ist nicht Teil dieses Schlüssels. | `PostingAggregateService.cs:63-71`, `75-84` |
| Lokale Suche | Zuerst wird `_db.PostingAggregates.Local` durchsucht. | `PostingAggregateService.cs:63-71` |
| Datenbanksuche | Wenn lokal nichts gefunden wurde, wird `_db.PostingAggregates.FirstOrDefaultAsync(...)` ausgeführt. | `PostingAggregateService.cs:73-85` |
| Neue Aggregatzeile | Bei weiterhin fehlendem Aggregat wird ein `PostingAggregate` erzeugt und `_db.PostingAggregates.Add(agg)` aufgerufen. | `PostingAggregateService.cs:87-91` |
| Betragsfortschreibung | Anschließend wird `agg.Add(posting.Amount)` ausgeführt. | `PostingAggregateService.cs:92` |
| SavingsPlan-Fall | Für `PostingKind.SavingsPlan` werden je Periode zwei Upserts ausgeführt: einer mit `AggregateDateKind.Booking` und einer mit `AggregateDateKind.Valuta`; jeweils mit `accountId: null`, `contactId: null`, `savingsPlanId: posting.SavingsPlanId`, `securityId: null`, `securitySubType: null`. | `PostingAggregateService.cs:105-108` |
| Speicherung | Die XML-Dokumentation der Methode nennt die Aktualisierung im Speicher und dass Aufrufer für `SaveChanges` verantwortlich sind. Im Methodenrumpf `UpsertForPostingAsync` ist kein `SaveChangesAsync`-Aufruf enthalten. | `PostingAggregateService.cs:43-50`, `50-117` |

Da das erzeugte ActualReport-Posting `BookingDate == ValutaDate` hat, unterscheiden sich Booking- und Valuta-Upsert nur durch `DateKind`. Pro Periode sind daher bis zu zwei betroffene Aggregatzeilen vorhanden beziehungsweise anzulegen: eine für `AggregateDateKind.Booking` und eine für `AggregateDateKind.Valuta`. Über die vier Perioden ergibt das bis zu acht betroffene Aggregatzeilen je Ausführung, sofern `difference != 0m` ist.

`PostingAggregate.Add` addiert negative und positive Deltas auf `Amount`; bei `delta == 0m` erfolgt keine Änderung (`FinanceManager.Domain/Postings/PostingAggregate.cs:143-148`).

## `SaveChangesAsync` und Transaktionen

| Aspekt | Ist-Zustand | Zeilen |
|---|---|---:|
| Erster `SaveChangesAsync` | Speichert das neue Posting unmittelbar nach `_db.Postings.Add(posting)`. | `SavingsPlanService.cs:662-663` |
| Zweiter `SaveChangesAsync` | Speichert nach `UpsertForPostingAsync` die Aggregatänderungen; er wird nur ausgeführt, wenn `_aggregateService != null` ist. | `SavingsPlanService.cs:665-668` |
| Explizite Datenbanktransaktion in der Methode | In `ReportActualBalanceAsync` ist weder `BeginTransaction` noch ein vergleichbarer transaktionaler Block enthalten. | `SavingsPlanService.cs:625-672` |
| `TransactionScope` in der Methode | Nicht vorhanden. | `SavingsPlanService.cs:625-672` |
| Transaktionale Klammer zwischen Posting- und Aggregatspeicherung | Im untersuchten Methodenrumpf nicht vorhanden; die beiden `SaveChangesAsync`-Aufrufe stehen als getrennte Speichervorgänge nacheinander im Code. Ein etwaiger äußerer Transaktionskontext ist in dieser Methode nicht sichtbar. | `SavingsPlanService.cs:662-668` |
| Aggregatservice ohne Injektion | Der Konstruktorparameter ist optional: `IPostingAggregateService? aggregateService = null`. Ohne injizierte Instanz wird nur das Posting gespeichert; der Aggregatblock entfällt. | `SavingsPlanService.cs:24`, `665-669` |
| Tatsächliche DI-Registrierung | `ISavingsPlanService` wird als `SavingsPlanService` und `IPostingAggregateService` als `PostingAggregateService` jeweils scoped registriert. | `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs:112`, `120` |
| Direkter HTTP-Controlleraufruf | `SavingsPlansController.ReportActualBalanceAsync` ruft `_service.ReportActualBalanceAsync(...)` direkt auf; in den sichtbaren Controllerzeilen ist keine eigene Transaktionseröffnung enthalten. | `FinanceManager.Web/Controllers/SavingsPlansController.cs:347-353` |

## Fachliche Bedingungen und Datenannahmen im Ist-Zustand

| Bedingung / Datenannahme | Ist-Zustand | Zeilen |
|---|---|---:|
| Besitzerprüfung | Der Plan wird nur über `Id` und `OwnerUserId` geladen; ein fremder Plan führt wie ein nicht vorhandener Plan zu `ArgumentException`. | `SavingsPlanService.cs:627-628` |
| Aktivstatus | Es gibt keine Prüfung von `plan.IsActive`; archivierte/inaktive Pläne werden im untersuchten Code nicht gesondert abgelehnt. | `SavingsPlanService.cs:625-672` |
| Verlinkte Konten | Jede vorhandene Kontoverlinkung zum Plan führt zu `InvalidOperationException`; die Istmeldung ist dann nicht möglich. | `SavingsPlanService.cs:630-635` |
| Vorherige akkumulierte Summe | Summe aller `PostingKind.SavingsPlan`-Postings des Plans mit `BookingDate <= DateTime.Today`. | `SavingsPlanService.cs:637-640` |
| Vorherige Istmeldungen | Da kein `SavingsPlanSubType`-Filter vorhanden ist, gehen bereits vorhandene ActualReport-Postings nach denselben Datums- und Kind-Kriterien in die Summe ein. | `SavingsPlanService.cs:638-640` |
| Storno-Kennzeichen | `ReversedByPostingId` und `ReversalForPostingId` werden in der Summenabfrage nicht ausgewertet. | `SavingsPlanService.cs:638-640` |
| Vorläufigkeitskennzeichen | `IsPreliminary` wird in der Summenabfrage nicht ausgewertet. | `SavingsPlanService.cs:638-640` |
| Positive Differenz | Ein `reportedBalance` über `accumulated` erzeugt ein positives Korrekturposting. | `SavingsPlanService.cs:641`, `655` |
| Negative Differenz | Ein `reportedBalance` unter `accumulated` erzeugt ein negatives Korrekturposting. | `SavingsPlanService.cs:641`, `655` |
| Differenz `0m` | Auch bei `reportedBalance == accumulated` wird ein Posting mit `Amount == 0m` hinzugefügt und im ersten Speichervorgang gespeichert. `UpsertForPostingAsync` kehrt bei diesem Betrag ohne Aggregatänderung zurück. | `SavingsPlanService.cs:641`, `655`, `662-663`; `PostingAggregateService.cs:52` |
| ActualReport-Subtyp | Das Posting wird durchgängig mit `SavingsPlanPostingSubType.ActualReport` markiert. | `SavingsPlanService.cs:661`; `Posting.cs:265-270` |
| Aggregatgruppierung des Subtyps | `SavingsPlanSubType` ist kein Gruppierungskriterium der Aggregatfortschreibung; ActualReport-Beträge werden daher in denselben SavingsPlan-Aggregatschlüssel wie andere Sparplanpostings desselben Plans und Zeitraums addiert. | `PostingAggregateService.cs:63-71`, `75-84`, `105-108` |
| Rückgabewert | `DifferenceAmount` ist die berechnete Differenz; `AccumulatedAmount` ist `accumulated + difference`. Der Response-Typ dokumentiert diesen Wert als akkumulierten Planbetrag nach der Korrektur, gleich dem gemeldeten Saldo. | `SavingsPlanService.cs:671`; `SavingsPlanRequests.cs:109-116` |
| Kontobewegung | Das erzeugte Posting hat `AccountId == null`; die Methode ändert keinen Kontosaldo. | `SavingsPlanService.cs:649`; `Posting.cs:130`; `SavingsPlanService.cs:625-672` |
