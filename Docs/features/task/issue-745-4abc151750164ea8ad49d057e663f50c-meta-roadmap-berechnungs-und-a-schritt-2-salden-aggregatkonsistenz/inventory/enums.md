# Bestandsaufnahme: Relevante Enums

Untersucht wurden die Enum-Dateien unter `FinanceManager.Shared/Dtos/Postings`, `FinanceManager.Shared/Dtos/SavingsPlans` und `FinanceManager.Shared/Dtos/Securities`, soweit sie Postings oder Stornos betreffen. Zusätzlich aufgenommen sind die in `PostingAggregate.cs` deklarierten Aggregat-Enums, weil sie die untersuchten Perioden-/Aggregatfelder typisieren.

## `PostingKind`

Quelle: `FinanceManager.Shared/Dtos/Postings/PostingKind.cs:6-27`

| Wert | Numerischer Wert | Bedeutung laut XML-Dokumentation |
|---|---:|---|
| `Bank` | 0 | Posting bezogen auf ein Bankkonto (`PostingKind.cs:8-11`). |
| `Contact` | 1 | Posting bezogen auf einen Kontakt/eine Person oder Organisation (`PostingKind.cs:13-16`). |
| `SavingsPlan` | 2 | Posting bezogen auf einen Sparplan (`PostingKind.cs:18-21`). |
| `Security` | 3 | Posting bezogen auf ein Wertpapier/Investmentinstrument (`PostingKind.cs:23-26`). |

Verwendung im untersuchten Modell: `Posting.Kind` (`Posting.cs:183`) und `PostingAggregate.Kind` (`PostingAggregate.cs:92`).

## `BankPostingType`

Quelle: `FinanceManager.Shared/Dtos/Postings/BankPostingType.cs:6-32`

| Wert | Numerischer Wert | Bedeutung laut XML-Dokumentation |
|---|---:|---|
| `Unspecified` | 0 | Kein Buchungstyp bestimmt; Standardwert, auch für Nicht-Bankpostings und noch nicht klassifizierte Einträge (`BankPostingType.cs:8-11`). |
| `Inflow` | 1 | Eingehende Buchung mit positivem Betrag (`BankPostingType.cs:13-16`). |
| `Outflow` | 2 | Ausgehende Buchung mit negativem Betrag (`BankPostingType.cs:18-21`). |
| `Interest` | 3 | Zinsbuchung (`BankPostingType.cs:23-26`). |
| `Tax` | 4 | Steuerbuchung (`BankPostingType.cs:28-31`). |

Verwendung im untersuchten Modell: `Posting.PostingType` mit Initialwert `BankPostingType.Unspecified` (`Posting.cs:272-277`).

## `ReversalValidationErrorKind`

Quelle: `FinanceManager.Shared/Dtos/Postings/ReversalValidationErrorKind.cs:7-32`

| Wert | Numerischer Wert | Bedeutung laut XML-Dokumentation |
|---|---:|---|
| `NotFound` | 0 | Das Posting existiert nicht (`ReversalValidationErrorKind.cs:9-10`). |
| `OwnerNotResolvable` | 1 | Über keine Referenz des Postings oder seiner Gruppe kann ein Besitzer aufgelöst werden (`ReversalValidationErrorKind.cs:12-13`). |
| `InconsistentOwners` | 2 | Die Posting-Referenzen oder die Gruppe gehören inkonsistenten Besitzern (`ReversalValidationErrorKind.cs:15-16`). |
| `NotAuthorized` | 3 | Der anfragende Benutzer ist nicht Besitzer des Postings (`ReversalValidationErrorKind.cs:18-19`). |
| `AlreadyReversed` | 4 | Das Posting wurde bereits storniert (`ReversalValidationErrorKind.cs:21-22`). |
| `IsReversal` | 5 | Das Posting ist selbst eine Stornobuchung und kann nicht erneut storniert werden (`ReversalValidationErrorKind.cs:24-25`). |
| `PartiallyReversedGroup` | 6 | Ein Mitglied der Postinggruppe ist bereits storniert; die XML-Dokumentation nennt eine All-or-nothing-Policy (`ReversalValidationErrorKind.cs:27-28`). |
| `NoBankDraftSource` | 7 | Die Postinggruppe enthält kein Bankposting mit Konto als Grundlage für den Storno-Entwurf (`ReversalValidationErrorKind.cs:30-31`). |

Verwendung im untersuchten Vertragsumfeld: index-ausgerichtet zu den Textfehlern in `ReversalValidationDto.ErrorKinds` (`ReversalValidationDto.cs:13-18`).

## `SavingsPlanPostingSubType`

Quelle: `FinanceManager.Shared/Dtos/SavingsPlans/SavingsPlanPostingSubType.cs:7-15`

| Wert | Numerischer Wert | Bedeutung laut XML-Dokumentation |
|---|---:|---|
| `ActualReport` | 0 | Istmeldung: manuelle Korrekturbuchung, die den akkumulierten Sparplanbetrag an einen gemeldeten realen Saldo anpasst. Nur für Sparpläne ohne verknüpfte Konten zulässig. Erzeugt keine Kontobewegung und ist von Budget-Istwerten ausgeschlossen (`SavingsPlanPostingSubType.cs:9-14`). |

Verwendung im untersuchten Modell: `Posting.SavingsPlanSubType` (`Posting.cs:252-258`). Die Enum-Datei dokumentiert außerdem, dass Postings ohne Subtyp reguläre Beitrags- oder Auszahlungspostings sind (`SavingsPlanPostingSubType.cs:3-6`).

## `SecurityPostingSubType`

Quelle: `FinanceManager.Shared/Dtos/Securities/SecurityPostingSubType.cs:6-18`

| Wert | Numerischer Wert | Bedeutung laut XML-Dokumentation |
|---|---:|---|
| `Buy` | 0 | Kauf (`SecurityPostingSubType.cs:8-9`). |
| `Sell` | 1 | Verkauf (`SecurityPostingSubType.cs:10-11`). |
| `Dividend` | 2 | Dividende (`SecurityPostingSubType.cs:12-13`). |
| `Fee` | 3 | Gebühr (`SecurityPostingSubType.cs:14-15`). |
| `Tax` | 4 | Steuer (`SecurityPostingSubType.cs:16-17`). |

Verwendung im untersuchten Modell: `Posting.SecuritySubType` (`Posting.cs:247-250`) und `PostingAggregate.SecuritySubType` (`PostingAggregate.cs:114-117`).

## `SecurityTransactionType`

Quelle: `FinanceManager.Shared/Dtos/Securities/SecurityTransactionType.cs:6-14`

| Wert | Numerischer Wert | Bedeutung laut XML-Dokumentation |
|---|---:|---|
| `Buy` | 0 | Kauftransaktion (`SecurityTransactionType.cs:8-9`). |
| `Sell` | 1 | Verkaufstransaktion (`SecurityTransactionType.cs:10-11`). |
| `Dividend` | 2 | Dividendentransaktion (`SecurityTransactionType.cs:12-13`). |

Die Enum-Datei beschreibt Transaktionstypen für Wertpapierpostings. In den untersuchten Entitäten `Posting` und `PostingAggregate` kommt `SecurityTransactionType` nicht als persistierte Eigenschaft vor; dort wird stattdessen `SecurityPostingSubType` gespeichert.

## `AggregatePeriod`

Quelle: `FinanceManager.Domain/Postings/PostingAggregate.cs:8-29`

Dieser Enum liegt nicht unter `FinanceManager.Shared`, sondern direkt in `PostingAggregate.cs`.

| Wert | Numerischer Wert | Bedeutung laut XML-Dokumentation |
|---|---:|---|
| `Month` | 0 | Monatliche Aggregation (`PostingAggregate.cs:10-13`). |
| `Quarter` | 1 | Quartalsweise Aggregation (`PostingAggregate.cs:15-18`). |
| `HalfYear` | 2 | Halbjährliche Aggregation (`PostingAggregate.cs:20-23`). |
| `Year` | 3 | Jährliche Aggregation (`PostingAggregate.cs:25-28`). |

Verwendung im untersuchten Modell: `PostingAggregate.Period` (`PostingAggregate.cs:129-132`).

## `AggregateDateKind`

Quelle: `FinanceManager.Domain/Postings/PostingAggregate.cs:34-45`

Dieser Enum liegt ebenfalls direkt in `PostingAggregate.cs`.

| Wert | Numerischer Wert | Bedeutung laut XML-Dokumentation |
|---|---:|---|
| `Booking` | 0 | Für die Aggregation wird das Buchungsdatum verwendet (`PostingAggregate.cs:36-39`). |
| `Valuta` | 1 | Für die Aggregation wird das Valuta-/Wertstellungsdatum verwendet (`PostingAggregate.cs:41-44`). |

Verwendung im untersuchten Modell: `PostingAggregate.DateKind` (`PostingAggregate.cs:119-122`). Der Konstruktor-Default ist `AggregateDateKind.Booking` (`PostingAggregate.cs:75`).
