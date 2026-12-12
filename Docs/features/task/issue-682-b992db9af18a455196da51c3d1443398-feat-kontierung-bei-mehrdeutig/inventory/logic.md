# Logik und Verarbeitungsflüsse – Kontakt-Mehrdeutigkeit

Diese Datei dokumentiert den bestehenden Klassifikations-, API-, MCP- und UI-Fluss. Sie beschreibt den Ist-Zustand; die offenen fachlichen Entscheidungen stehen in `requirement.md` und werden hier nur dort referenziert, wo der Ist-Zustand die Entscheidung unmittelbar beeinflusst.

## Kernpipeline: `StatementDraftService.Classification`
Datei: `FinanceManager.Infrastructure/Statements/StatementDraftService.Classification.cs`

### Gesamtfluss `ClassifyInternalAsync`

| Schritt | Zeilen | Beschreibung |
|---------|--------|--------------|
| Header-Klassifikation | 153-155 | `ClassifyHeader` versucht zuerst das Konto zu erkennen. |
| Entries laden | 157 | Alle Entries des Entwurfs oder nur `entryId`, falls eine Einzelklassifikation angefordert wurde. |
| Kontakte laden | 159-162 | Alle Kontakte des Owners werden **ohne explizite Sortierung** materialisiert. `selfContact` wird per `First(c => c.Type == ContactType.Self)` erwartet. |
| Aliase laden | 163-168 | Alias-Patterns werden nach `ContactId` gruppiert in ein `Dictionary<Guid, List<string>>` geladen. Dictionary- und Listenreihenfolge sind damit Teil der impliziten First-Match-Reihenfolge. |
| Kontext laden | 169-230 | Sparpläne, User-Setting `KnownContactAutoCreateEnabled`, aktive Securities, historische Buchungen/StatementEntries für Duplikaterkennung, Bankkonto, Bankkontakt und Posting-Rules. |
| Entry-Reset | 232-237 | Jeder nicht `AlreadyBooked` markierte Eintrag wird per `ResetOpen()` zurückgesetzt, bevor die Automatik läuft. |
| Duplikaterkennung | 239-246 | Historisch bereits gebuchte Buchungen werden als `AlreadyBooked` markiert und übersprungen. |
| Posting-Type | 248 | `ApplyAutomaticPostingType` läuft vor der Kontaktlogik. |
| Announced-Skip | 250-254 | Vorgemerkte Entries werden nicht weiter automatisch zugeordnet. |
| Kontaktlogik | 256-260 | `TryAutoAssignContact`; falls kein `ContactId` entsteht und die Nutzereinstellung aktiv ist, `TryAutoCreateKnownContactAsync`. |
| Sparplan/Security | 261-263 | Danach laufen Sparplan- und Security-Heuristiken. Security-Matching wird u. a. davon beeinflusst, ob bereits ein nicht-bank Kontakt gesetzt ist (Zeilen 266-277). |

Wichtig: Die Pipeline persistiert ihre Mutationsergebnisse; sie ist kein reines Matching. Eine spätere Kandidaten-Neuberechnung für UI/MCP kann daher nicht einfach dieselbe Methode ausführen, ohne Daten zu verändern.

### `TryAutoAssignContact`
Zeilen 397-424

| Aspekt | Ist-Verhalten |
|--------|---------------|
| Normalisierung | `RecipientName` wird lowercased, am Ende getrimmt und umlautnormalisiert (`ä→ae`, `ö→oe`, `ü→ue`, `ß→ss`). |
| Erstes Matching | `AssignContact(..., normalizedRecipient)` wird aufgerufen und kann den Entry bereits mutieren. |
| Payment-Intermediary | Wenn der gefundene Kontakt `IsPaymentIntermediary` ist, wird ein zweites `AssignContact` mit normalisiertem `Subject` ausgeführt (Zeilen 406-410). |
| Fremdbank | Wenn ein `ContactType.Bank` gefunden wird, der nicht der `bankContactId` des erkannten Kontos entspricht, wird `IsCostNeutral=true` gesetzt und der Self-Kontakt kontiert (Zeilen 411-415). |
| Self-Treffer | Ein direkter Self-Treffer setzt `IsCostNeutral=true` und kontiert den Self-Kontakt (Zeilen 416-423). |
| Sonstiger Treffer | Ein normaler Treffer wird per `MarkAccounted` kontiert (Zeile 422). |

Für die geforderte Mehrdeutigkeitserkennung ist entscheidend, dass hier aktuell nur eine einzelne `matchedContactId` existiert. Die Sonderlogik ist daher implizit auf „genau ein Ergebnis" ausgelegt, obwohl dieses Ergebnis faktisch nur der erste Treffer ist.

### `AssignContact`
Zeilen 436-498

Aktueller Matching-Ablauf:

| Stufe | Zeilen | Ist-Verhalten |
|-------|--------|---------------|
| Exact-Name | 443-446 | Eine Exact-Match-Abfrage wird berechnet, aber sofort wieder überschrieben. Diese Stufe ist funktional tot. |
| Contains-Name | 447-450 | `FirstOrDefault()` über Kontakte, deren normalisierter Name im Suchtext enthalten ist. Das Ergebnis ist `Guid.Empty`, wenn kein Treffer existiert, weil die Quelle `IEnumerable<Guid>` nicht nullable ist. |
| Priorisierung | 452-455 | Bei einem Contains-Namens-Treffer wird die Alias-Schleife gar nicht betreten. Namen und Aliase konkurrieren daher nicht als Mehrdeutigkeit. |
| Alias-Pass 1 | 452-476 | Verbatim-Suchtext wird gegen jedes Alias-Pattern als vollständig verankertes Wildcard-Regex geprüft (`*`→`.*`, `?`→`.`); der erste Treffer in Dictionary-/Pattern-Reihenfolge gewinnt. |
| Alias-Pass 2 | 456-459 | Nur wenn Pass 1 keinen Treffer hatte, wird der Suchtext whitespace-frei erneut geprüft. |
| Fallback | 478 | `secondaryContactId` ist faktisch dasselbe Contains-Ergebnis und dient als Absicherung gegen `Guid.Empty`. |
| Mutation | 480-495 | Die Methode markiert den Entry selbst: Bank-Fallback bei leerem `RecipientName`, `AssignContactWithoutAccounting` bei Payment-Intermediary, sonst `MarkAccounted`. |

Konsequenzen für die Anforderung:

- „Distinct candidates" existieren nicht als Zwischengröße.
- Ein Kontakt, der über Name **und** Alias passt, kann gar nicht als Doppeltreffer desselben Kontakts erkannt werden, weil das Matching nach dem ersten Treffer abbricht.
- Zwei passende Kontakte im Contains-Matching werden nie gesammelt; die Lade-Reihenfolge entscheidet.
- Zwei Kontakte mit kollidierenden Alias-Patterns werden nie gesammelt; die Dictionary-Reihenfolge entscheidet.
- Wegen der internen Mutation ist `AssignContact` nicht als read-only Matcher für UI/MCP wiederverwendbar.

### Leerer Empfänger und Bank-Fallback

Zeilen 481-484: Wenn `RecipientName` leer ist und eine gültige `bankContactId` existiert, wird der Bankkontakt unabhängig vom Matching kontiert. Das ist kein Kandidatenmatch im engeren Sinne, sondern eine Kontosonderregel. Diese Regel muss bei einer Kandidatenlogik klar von Namen-/Alias-Kandidaten getrennt bleiben.

### Known-Contact-Katalog

`TryAutoCreateKnownContactAsync` (Zeilen 326-385):

| Aspekt | Ist-Verhalten |
|--------|---------------|
| Auslöser | Nur wenn nach der normalen Kontaktlogik `entry.ContactId` noch `null` ist und `KnownContactAutoCreateEnabled` aktiv ist (`ClassifyInternalAsync`, Zeilen 172-176, 257-260). |
| Matchinggrundlage | `RecipientName`, `Subject` und `BookingDescription` werden gemeinsam an `IKnownContactCatalog.FindMatchAsync` übergeben (Zeilen 340-345). |
| Kontaktanlage | Existiert kein gleichnamiger Kontakt, wird ein neuer `Contact` angelegt (Zeilen 352-360). |
| Alias-Anlage | Neue Alias-Patterns werden ergänzt, Duplikate case-insensitive vermieden (Zeilen 362-382). |
| Rekursion | Danach wird `TryAutoAssignContact` erneut ausgeführt (Zeile 384). |

`KnownContactCatalog.FindMatchAsync` (`FinanceManager.Infrastructure/Contacts/KnownContactCatalog.cs:44-83`) ist bereits mehrdeutigkeitsbewusst: Er gruppiert Matches nach Katalogname, nimmt maximal zwei distinkte Matches (`Take(2)`) und liefert bei `matches.Count != 1` `null` (Zeilen 63-73). Das ist das einzige vorhandene fachliche Vorbild für „bei Mehrdeutigkeit keine Automatik".

### Security-Matching als Präzedenzfall

`TryAutoAssignSecurity` (Zeilen 266-323) sammelt bereits alle passenden Securities (Zeilen 303-307). Bei genau einem Treffer wird es gesetzt; bei mehreren wird ebenfalls der erste gesetzt, aber der Entry anschließend per `ResetOpen()` wieder geöffnet (Zeilen 309-318). Das ist kein vollständiges Vorbild für die Kontaktanforderung, weil dort gar kein Kontakt zugewiesen werden soll, zeigt aber, dass Mehrfachtreffer in dieser Pipeline bereits fachlich als Problem erkannt werden.

## Reklassifikations- und Erzeugungspfade

### Service-Eintrittspunkte

| Methode | Datei / Zeilen | Klassifikationsverhalten |
|---------|----------------|--------------------------|
| `CreateEmptyDraftAsync` | `FinanceManager.Infrastructure/Statements/StatementDraftService.cs:1091-1103` | Legt leeren Entwurf an und klassifiziert sofort alle Entries. |
| `FinishDraftAsync` | `StatementDraftService.cs:1105-1112` | Persistiert importierte Entwürfe und klassifiziert sofort; wird beim Upload/Parsing verwendet. |
| `AddEntryAsync` | `StatementDraftService.cs:1405-1420` | Fügt manuellen Eintrag hinzu und klassifiziert gezielt diesen Entry (`entry.Entity.Id`). |
| `ClassifyAsync` | `StatementDraftService.cs:1503-1524` | Klassifiziert alle nicht-committeten Entwürfe des Owners oder einen Entwurf/einen Entry; speichert nach jedem Entwurf. |
| `SetAccountAsync` | `StatementDraftService.cs:1534-1555` | Setzt `DetectedAccountId` und klassifiziert den gesamten Entwurf neu. |
| `SetDescriptionAsync` | `StatementDraftService.cs:3102-3114` | Aktualisiert die Beschreibung und klassifiziert den gesamten Entwurf neu. |

Zusätzlich rufen Import-/Batch-Pfade dieselbe interne Pipeline auf bzw. erzeugen Entries, die anschließend klassifiziert werden. Für die Anforderung ist wichtig: Die neue Logik gilt automatisch auch für viele bestehende UI-/Importpfade, sobald sie in `TryAutoAssignContact`/`AssignContact` liegt.

### HTTP-Endpunkte

Datei: `FinanceManager.Web/Controllers/StatementDraftsController.cs`

| Endpunkt | Zeilen | Verhalten |
|----------|--------|-----------|
| `POST api/statement-drafts/classify` | 273-282 | Enqueuet den Hintergrundtask „Classify all drafts". |
| `GET api/statement-drafts/classify/status` | 256-266 | Status des Hintergrundtasks. |
| `POST api/statement-drafts/{draftId}/classify` | 502-516 | Klassifiziert den Entwurf synchron und gibt `StatementDraftDetailDto` zurück. |
| `POST api/statement-drafts/{draftId}/entries/{entryId}/classify-entry` | 1104-1121 | Klassifiziert einen Entry synchron. |
| `GET api/statement-drafts/{draftId}/entries/{entryId}` | 436-470 | Liefert `StatementDraftEntryDetailDto` für die Detailkarte; hier werden Nachbar-IDs, Splitdaten und `BankContactId` ergänzt. Derzeit keine Kontakt-Kandidaten. |
| `POST api/statement-drafts/{draftId}/entries/{entryId}/contact` | 585-594 | Setzt/löscht manuell den Kontakt und gibt den aktualisierten Entry inkl. `BudgetImpact` zurück. |
| `POST api/statement-drafts/{draftId}/entries/{entryId}/save-all` | 999 ff. | Atomare Detailkarten-Speicherung; in der Praxis der zentrale Speicherpfad der Entry-Card. |

### Hintergrundtask und Initialisierung

- `FinanceManager.Web/Services/ClassificationTaskExecutor.cs:56` ruft `draftService.ClassifyAsync(draft.DraftId, null, context.UserId, ct)` pro Entwurf auf. Damit gilt jede Verhaltensänderung auch für die Massenaktion „Alle klassifizieren".
- `FinanceManager.Infrastructure/Setup/AutoInitializationService.cs:364` klassifiziert importierte Entwürfe im Demodaten-/Auto-Setup-Pfad.

## MCP-Vorschlagslogik

### `McpSuggestionMatching`
Datei: `FinanceManager.Web/Mcp/McpSuggestionMatching.cs`

| Methode | Zeilen | Beschreibung |
|---------|--------|--------------|
| `NormalizeUmlauts` | 21-29 | Replik der Umlautnormalisierung. |
| `NormalizeSearchText` | 37-38 | Replik der lower/trim-Normalisierung. |
| `AliasPatternMatches` | 48-58 | Replik der Wildcard-zu-Regex-Prüfung. |
| `MatchContactId` | 70-109 | First-Match-Replik: enthältener Kontaktname gewinnt; erst danach Alias-Patterns in zwei Pässen. |
| `NormalizeForSecurityMatch` | 117-121 | Replik der Security-Normalisierung. |
| `RemoveWhitespace` | 128-130 | Hilfsfunktion für andere MCP-Heuristiken. |

`MatchContactId` unterscheidet sich in Details bereits bewusst/defensiv vom Pipeline-Code: Leere Kontaktnamen werden nicht gematcht und leerer Suchtext bricht früh ab (Zeilen 75-86). Der Dokumentationskommentar beschreibt die Methode dennoch als „faithful replica" der Pipeline.

### `FmStatementDraftAnalyzeTool`
Datei: `FinanceManager.Web/Mcp/Tools/FmStatementDraftAnalyzeTool.cs` (Zeilen 258-313)

Der Analyzer erzeugt read-only Kontaktvorschläge:

1. `RecipientName` normalisieren und `MatchContactId` ausführen.
2. Bei Payment-Intermediary auf `Subject` nachmatchen.
3. Fremdbank auf Self + `proposedCostNeutral` abbilden.
4. Empty-Recipient-Bank-Fallback abbilden.
5. Wenn nichts passt, optional den Known-Contact-Katalog nutzen.

Der Kommentar nennt explizit die EP-04-Invariante: Vorschläge dürfen keine Benutzerdaten persistieren. Daher kann MCP die produktive Pipeline nicht direkt ausführen. Für die neue Kandidatenlogik ist ein reiner, shared Matcher oder eine zweite nachweislich gleichwertige Implementierung erforderlich.

`FmContactsSuggestTool` nutzt `MatchContactId` ebenfalls (`FinanceManager.Web/Mcp/Tools/FmContactsSuggestTool.cs:167-177`). Eine geänderte Matching-Semantik betrifft daher nicht nur den Draft-Analyzer.

## UI-Fluss der Entry-Detailkarte

### Aufbau des Kontakt-Feldes

`StatementDraftEntryCardViewModel.BuildFields` (`FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntryCardViewModel.cs:78-139`) erzeugt das Kontakt-Feld in Zeile 104:

```csharp
new CardField("Card_Caption_StatementDrafts_Contact", CardFieldKind.Text,
    text: _contactName,
    editable: !isLocked,
    lookupType: "Contact",
    lookupField: "Name",
    valueId: entry.ContactId,
    allowAdd: true,
    recordCreationNameSuggestion: entry.RecipientName)
```

Es gibt kein eintragsspezifisches Lookup-Markerfeld. Das Feld ist generisch als `"Contact"` deklariert; nur das konkrete ViewModel weiß, welcher Draft/Entry dahintersteht.

### Laden und Cachen der Detaildaten

- `_entryDetail` ist ein privates Feld (`StatementDraftEntryCardViewModel.cs:28`).
- `LoadAsync` ruft `ApiClient.StatementDrafts_GetEntryAsync(DraftId, EntryId, ...)` auf und cached das Ergebnis in `_entryDetail` (Zeilen 327-336).
- Nach `save-all` wird das Detail erneut geladen und `_entryDetail`/`Entry` ersetzt (Zeilen 813-819).
- `BankContactId` aus `_entryDetail` steuert bereits die Security-Felder (Zeilen 128-138). Das beweist, dass das Detail-DTO der etablierte Transportweg für eintragsbezogene Zusatzinformationen ist.

### Lookup-Verhalten im generischen Card-Renderer

Datei: `FinanceManager.Web/Components/Pages/GenericCardPage.razor`

| Methode | Zeilen | Ist-Verhalten |
|---------|--------|---------------|
| `OnLookupFocusAsync` | 505-519 | Beim Fokussieren wird immer eine Empty-Query ausgeführt: `Provider.QueryLookupAsync(f, string.Empty, 0, 10)`. Genau dieser Hook ist in der Anforderung benannt. |
| `OnLookupInputAsync` | 485-503 | Bei jedem Tastenschlag wird `Provider.QueryLookupAsync(f, q, 0, 10)` aufgerufen. |
| `OnSelectLookupAsync` | 521-530 | Auswahl setzt `ValueId`/Text, validiert, schließt das Lookup und triggert Reload. |

Das Lookup-Rendering selbst nutzt `.lookup-item`-Zeilen und `input.card-input`; E2E-Tests greifen auf diese Struktur zu.

### Generische Kontakt-Lookup-Implementierung

`BaseViewModel.QueryLookupAsync` (`FinanceManager.Web/ViewModels/Common/BaseViewModel.cs:426-456`) dispatcht nach `LookupType`. Für `"Contact"` geht es an `QueryContactLookupAsync` (Zeilen 437-438).

`QueryContactLookupAsync` (Zeilen 458-472):

- ist `private`, nicht direkt überschreibbar,
- parst optional `LookupFilter` `Type=...`,
- ruft `api.Contacts_ListAsync(skip, take, typeFilter, false, q)` auf,
- mappt alle Kontakte zu `LookupItem(c.Id, c.Name)`.

`Contacts_ListAsync` landet serverseitig in `ContactsController.ListAsync` (`FinanceManager.Web/Controllers/ContactsController.cs:67-90`) und `ContactService.ListAsync` (`FinanceManager.Infrastructure/Contacts/ContactService.cs:135-172`). Dort wird bei leerem Query nicht gefiltert, alphabetisch nach `Name` sortiert und gepaged. Das heutige Empty-Query-Ergebnis ist also die allgemeine, alphabetische Kontaktliste — genau das Verhalten, das bei vorhandenen Kandidaten ersetzt werden soll.

Wichtige Erweiterungsstelle: `QueryLookupAsync` selbst ist `public virtual` (Zeile 426). Das `StatementDraftEntryCardViewModel` kann daher den Empty-Query-Fall für das Kontakt-Field überschreiben, ohne den generischen Renderer oder andere Kontakt-Lookups zu ändern. Dazu muss das ViewModel die Kandidaten entweder bereits in `_entryDetail` haben oder separat abrufen können.

### Manuelle Auflösung und Speicherung

Die manuelle Auswahl bleibt bestehen:

- Einzelendpunkt `SetEntryContactAsync` (`StatementDraftsController.cs:585-594`) ruft `entry.MarkAccounted(contactId)` bzw. `entry.ClearContact()` im Service (`StatementDraftService.cs:1566-1586`).
- Die Entry-Card nutzt typischerweise den atomaren `save-all`-Pfad (`StatementDraftEntryCardViewModel.cs:785-819`) mit `StatementDraftSaveEntryAllRequest`.

Nach einer manuellen Auswahl ist der Kontakt also voll kontiert; es ist kein separates „Mehrdeutigkeit aufgelöst"-Flag vorhanden.

## Verhalten bei Reklassifikation manuell gesetzter Kontakte

Der aktuelle Zustand ist differenziert und für offene Frage 6 relevant:

1. `ResetOpen()` setzt den Status zurück und löscht Kostenneutralität, aber **nicht** `ContactId` (`StatementDraft.cs:507-512`).
2. Wenn die Automatik danach einen Kontakt findet, wird `ContactId` mit dem Automatch überschrieben und `Status=Accounted` gesetzt.
3. Wenn die Automatik nichts findet, bleibt ein vorheriges `ContactId` erhalten, aber der Status bleibt `Open`/`Announced`; der Eintrag ist damit trotz gesetzter `ContactId` nicht mehr zwingend kontiert.
4. Die Known-Contact-Anlage wird nur ausgelöst, wenn `ContactId is null` (`StatementDraftService.Classification.cs:257-260`).

Damit ist „manuelle Kontakte dürfen nicht verändert werden" derzeit nicht sauber implementiert, aber auch nicht vollständig gelöscht. Die Anforderung muss festlegen, welcher Teil dieses Verhaltens beibehalten oder korrigiert wird.

## Datentransport-Alternativen im Ist-Kontext

Die Anforderung lässt Persistenz und Neuberechnung offen. Der Ist-Zustand zeigt folgende Konsequenzen:

| Ansatz | Betroffene Logik |
|--------|------------------|
| Kandidaten beim Klassifizieren persistieren | `StatementDraftEntry`-Modell, EF-Migration, Backup-DTO/Import, Klassifikationspipeline, Detail-Endpunkt, MCP. Vorteil: UI und Klassifikation sehen denselben historischen Erkennungsstand. Nachteil: größte Querschnittsänderung. |
| Kandidaten beim Detail-Loading on-the-fly berechnen | Reiner Matcher muss aus der mutierenden Pipeline extrahiert oder dupliziert werden; `GetEntryAsync` braucht Kontakte+Aliase+Bankkontext; MCP muss denselben Matcher nutzen. Vorteil: keine Migration/Backup. Nachteil: Ergebnis kann sich nach Stammdatenänderungen nachträglich ändern. |
| Separater Kandidaten-Endpunkt | Lookup/ViewModel müsste lazy zusätzliche Daten abrufen; gleiche Matcher-Anforderung, aber kein größerer Detail-DTO-Vertrag. |

Unabhängig von der Wahl ist die zentrale strukturelle Voraussetzung dieselbe: das Kontakt-Matching muss als reine, kandidatenliefernde Operation von der Entry-Mutation getrennt oder verlässlich in allen drei Kontexten synchron gehalten werden.

## Besondere Ist-Details und Risiken

- **Unsortierte Kontaktliste:** `_db.Contacts.AsNoTracking().Where(...).ToListAsync()` ohne `OrderBy` (Zeilen 159-161). First-Match ist daher technisch nicht stabil spezifiziert.
- **Leere Kontaktnamen:** In der Pipeline kann `searchText.Contains(NormalizeUmlauts(c.Name))` bei leerem/whitespace Namen trivial zutreffen; `Contact` verlangt zwar nicht-leeren Namen, aber Whitespace-only wird je nach Guard-Verhalten/Altbestand nicht zwingend ausgeschlossen. MCP filtert solche Namen explizit aus.
- **Exact-Match-Totcode:** Zeilen 443-446 deuten auf eine frühere oder geplante Exact-Priorisierung hin, die heute nicht existiert.
- **Matching-Basis:** Direktes Kontaktmatching nutzt nur `RecipientName` und bei Payment-Intermediary `Subject`; `BookingDescription` ist nur im Known-Contact-Katalog enthalten. Offene Frage 3 betrifft daher eine echte fachliche Erweiterung, nicht bloß eine Dokumentation bestehender Praxis.
- **Mehrdeutigkeit nicht sichtbar:** Weder Status, Liste, Ribbon noch Log unterscheiden derzeit „kein Treffer" von „mehrere Treffer"; beides fällt heute entweder auf keinen Treffer oder einen willkürlichen Treffer zusammen.
