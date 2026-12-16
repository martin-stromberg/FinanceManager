← [Zurück zur Übersicht](index.md)

# Konten und Buchungen — Datenmodell

## Entitäten

### `Account`

| Eigenschaft | Typ | Beschreibung |
|-------------|-----|--------------|
| `Id` | `Guid` | Konto-ID |
| `OwnerUserId` | `Guid` | Eigentümer |
| `Type` | `AccountType` | Kontotyp: `Giro` (Giro-/Kontokorrentkonto), `Savings` (Sparkonto) oder `CreditCard` (Kreditkarten-Abrechnungskonto — dessen Auszugsentwürfe nur indirekt als Split einer Eltern-Auszugszeile gebucht werden, siehe [Kontoauszüge und Import](../kontoauszuege-und-import/business-rules.md)) |
| `Name` | `string` | Kontobezeichnung |
| `Iban` | `string?` | Optionale IBAN |
| `CurrentBalance` | `decimal` | Aktueller Kontostand |
| `BankContactId` | `Guid` | Referenz auf Bankkontakt |
| `SecurityProcessingEnabled` | `bool` | Aktiviert Wertpapierverarbeitung |
| `IsCollectionAccount` | `bool` | Markiert ein Konto als Sammelkonto |
| `SymbolAttachmentId` | `Guid?` | Symbol des Kontos: entweder eine echte `Attachment`-Id (hochgeladenes Bild, `AttachmentRole.Symbol`) oder eine fest kodierte Katalog-GUID des `StandardSymbolCatalog` — Katalog-GUIDs besitzen keinen Anhangs-Datensatz; `AttachmentsController.DownloadAsync` löst sie auf die statische Datei unter `wwwroot/icons/symbols/` auf |

### `AccountLinkedIban`

| Eigenschaft | Typ | Beschreibung |
|-------------|-----|--------------|
| `Id` | `Guid` | Verknüpfungs-ID |
| `AccountId` | `Guid` | Zugehöriges Sammelkonto |
| `Iban` | `string` | Verknüpfte Unter-IBAN |

### `AccountPostingRule`

Kontierungsregel eines Bankkontos: ordnet einer Buchung eine Postenart zu, wenn ein gewähltes Textfeld den Suchtext enthält. Der Besitzerbezug ergibt sich über das Konto (`Account.OwnerUserId`); die Entität trägt selbst kein `OwnerUserId`.

| Eigenschaft | Typ | Beschreibung |
|-------------|-----|--------------|
| `Id` | `Guid` | Regel-ID |
| `AccountId` | `Guid` | Zugehöriges Bankkonto |
| `Field` | `PostingRuleField` | Geprüftes Textfeld: `Subject` (Verwendungszweck) oder `BookingDescription` (Buchungsbeschreibung) |
| `Pattern` | `string` (max. 200) | Suchtext, der im gewählten Feld enthalten sein muss |
| `PostingType` | `BankPostingType` | Ziel-Postenart bei Regeltreffer (`Inflow`, `Outflow`, `Interest`, `Tax`) |
| `OrderIndex` | `int` | Auswertungsreihenfolge; die zutreffende Regel mit dem kleinsten Wert gewinnt |

### `Posting`

| Eigenschaft | Typ | Beschreibung |
|-------------|-----|--------------|
| `Id` | `Guid` | Buchungs-ID |
| `GroupId` | `Guid` | Fachliche Buchungsgruppe; `Guid.Empty` kennzeichnet einen ungroupierten Einzelposten |
| `Kind` | `PostingKind` | Art der Buchung |
| `AccountId` | `Guid?` | Zugeordnetes Konto |
| `ContactId` | `Guid?` | Zugeordneter Kontakt |
| `SavingsPlanId` | `Guid?` | Zugeordneter Sparplan |
| `SecurityId` | `Guid?` | Zugeordnetes Wertpapier |
| `BookingDate` | `DateTime` | Buchungsdatum |
| `ValutaDate` | `DateTime` | Valutadatum |
| `Amount` | `decimal` | Betrag |
| `PostingType` | `BankPostingType` | Postenart des Bankpostens (`Inflow`, `Outflow`, `Interest`, `Tax`); `Unspecified` bei Nicht-Bankpostings |
| `ReversedByPostingId` | `Guid?` | Referenz auf die Gegenbuchung, wenn dieser Originalposten storniert wurde |
| `ReversalForPostingId` | `Guid?` | Referenz auf Original bei Storno |
| `ReversedByUserId` | `Guid?` | Benutzer, der die Stornierung des Originalpostens ausgelöst hat |
| `ReversedAtUtc` | `DateTime?` | UTC-Zeitpunkt der Stornierung des Originalpostens |

Invariante: Mindestens eine der vier Zielreferenzen `AccountId`, `ContactId`, `SavingsPlanId` oder `SecurityId` muss gesetzt sein. Der `Posting`-Konstruktor wirft bei vier `null`-Referenzen eine `ArgumentException`, und der Datenbank-Check-Constraint `CK_Postings_HasReference` lehnt `INSERT`/`UPDATE` mit vier `NULL`-Referenzspalten ab. Der Besitzerbezug ergibt sich indirekt über die referenzierten Aggregate (alle mit `OwnerUserId`); ein `Posting` trägt selbst kein `OwnerUserId`.

## Beziehungen

- Ein `Account` hat viele `Posting`-Einträge.
- Ein `Account` kann mehrere `AccountLinkedIban`-Einträge besitzen.
- Ein `Account` kann mehrere `AccountPostingRule`-Einträge besitzen (kaskadierendes Löschen mit dem Konto).
- Ein `Account` kann über `SavingsPlanAccountLink` mit mehreren Sparplänen verknüpft sein (n:m; ein Sparplan kann umgekehrt mehrere Konten bedienen lassen).
- Eine `Posting`-Zeile kann optional auf Kontakt, Sparplan oder Wertpapier verweisen.
- Alle `Posting`-Zeilen mit derselben nicht-leeren `GroupId` bilden eine fachliche Buchungsgruppe, die bei einer Stornierung vollständig gemeinsam umgekehrt wird.
- `ReversedByPostingId` verweist vom Original auf seine Gegenbuchung; `ReversalForPostingId` verweist umgekehrt von der Gegenbuchung auf das Original.

## Diagramm

```mermaid
erDiagram
    ACCOUNT ||--o{ POSTING : "enthaelt"
    ACCOUNT ||--o{ ACCOUNT_LINKED_IBAN : "verknuepft"
    ACCOUNT ||--o{ ACCOUNT_POSTING_RULE : "kontiert mit"
    ACCOUNT ||--o{ SAVINGS_PLAN_ACCOUNT_LINK : "verknuepft"
    SAVINGS_PLAN ||--o{ SAVINGS_PLAN_ACCOUNT_LINK : "verknuepft"
    CONTACT ||--o{ POSTING : "optional"
    SAVINGS_PLAN ||--o{ POSTING : "optional"
    SECURITY ||--o{ POSTING : "optional"
    POSTING ||--o| POSTING : "storniert"
```
