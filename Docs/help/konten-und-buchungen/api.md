← [Zurück zur Übersicht](index.md)

# Konten und Buchungen — API

## Übersicht

Die API für diesen Bereich wird primär über `AccountsController` und `PostingsController` bereitgestellt.

## Authentifizierung

Die Endpunkte erfordern einen authentifizierten Benutzer über das JWT-Bearer-Schema der REST-API. Die Benutzer-ID wird ausschließlich serverseitig aus dem Token bestimmt; sie kann nicht als Parameter übergeben werden.

## Endpunkte / Methoden

### `GET /api/accounts`

**Beschreibung:** Liefert Konten des angemeldeten Benutzers.

### `POST /api/accounts`

**Beschreibung:** Legt ein Konto an. Sammelkonten können dabei direkt markiert werden.

### `PUT /api/accounts/{id}`

**Beschreibung:** Aktualisiert ein Konto inklusive Sammelkonto-Flag und Kontotyp. Request `AccountUpdateRequest`; relevante Felder:

| Name | Typ | Pflicht | Beschreibung |
|------|-----|---------|--------------|
| `type` | `AccountType?` | Nein | Neuer Kontotyp; fehlend/`null` lässt den gespeicherten Typ unverändert |
| `confirmRuleBoundTypeChange` | `bool` | Nein | Explizite Bestätigung, wenn der Typ von oder zu einem regelgebundenen Typ wechselt (`RuleBoundAccountTypes`, aktuell nur `CreditCard`); ohne `true` wird der Update abgelehnt |

**Fehler:**

| Code | Ursache |
|------|---------|
| 400 `Err_AccountTypeChangeRequiresConfirmation` | Typwechsel mit Regelbeteiligung ohne `confirmRuleBoundTypeChange: true` |
| 400 `Err_Invalid_type` | `type` enthält einen undefinierten Enum-Wert |
| 404 | Konto existiert nicht oder gehört nicht zum Benutzer |

### `GET /api/accounts/{id}/aggregates/split`

**Beschreibung:** Liefert die monatliche Einnahmen/Ausgaben-Splitserie des Kontos als `AggregateSplitSeriesDto`, berechnet aus den `Postings` (Monatsgruppierung nach `BookingDate` in UTC): `points` (aufsteigend, je Punkt `periodStart`, `income` ≥ 0 als Summe der positiven und `expense` ≤ 0 als Summe der negativen Beträge), `currentMonthIncome`/`currentMonthExpense` (laufender Kalendermonat), `previousMonthIncome`/`previousMonthExpense` (`null`, wenn der Vormonat keine Daten hat), `yearToDateIncome`/`yearToDateExpense` und `year` (laufendes Kalenderjahr, jeweils bis heute). Implementiert in `PostingTimeSeriesService.GetMonthlySplitAsync`.

**Parameter (Query):**

| Name | Typ | Pflicht | Beschreibung |
|------|-----|---------|--------------|
| `take` | `int` | Nein | Maximale Anzahl Monate (Default 36, Clamp 1–200) |
| `maxYearsBack` | `int?` | Nein | Begrenzung der Serie auf die letzten n Jahre (Clamp 1–10) |

**Fehler:**

| Code | Ursache |
|------|---------|
| 404 | Konto existiert nicht oder gehört nicht zum Benutzer |

### `GET /api/accounts/{id}/linked-ibans`

**Beschreibung:** Liefert die verknüpften IBANs eines Sammelkontos.

### `POST /api/accounts/{id}/linked-ibans`

**Beschreibung:** Fügt eine verknüpfte IBAN hinzu.

### `DELETE /api/accounts/{id}/linked-ibans/{iban}`

**Beschreibung:** Entfernt eine verknüpfte IBAN.

### `GET /api/accounts/{id}/posting-rules`

**Beschreibung:** Liefert die Kontierungsregeln des Kontos als Liste von `AccountPostingRuleDto` (`Id`, `Field`, `Pattern`, `PostingType`, `OrderIndex`), sortiert nach `OrderIndex`. Regelfeld `Field` ist `PostingRuleField` (`Subject` = Verwendungszweck, `BookingDescription` = Buchungsbeschreibung), `PostingType` ist `BankPostingType` (`Inflow`, `Outflow`, `Interest`, `Tax`).

**Fehler:**

| Code | Ursache |
|------|---------|
| 404 | Konto existiert nicht oder gehört nicht zum Benutzer (`Err_NotFound`) |

### `POST /api/accounts/{id}/posting-rules`

**Beschreibung:** Legt eine Kontierungsregel an oder aktualisiert eine bestehende. Request `AccountPostingRuleUpsertRequest` (`Id?`, `Field`, `Pattern`, `PostingType`, `OrderIndex?`): `Id = null` erzeugt eine neue Regel, mit gesetzter `Id` wird die bestehende Regel aktualisiert. `Pattern` ist Pflicht (max. 200 Zeichen, wird getrimmt), `PostingType` muss ein definierter Wert ungleich `Unspecified` sein; ein leeres `OrderIndex` hängt neue Regeln ans Ende (`max + 1`).

**Rückgabe:** `204 No Content`.

**Fehler:**

| Code | Ursache |
|------|---------|
| 400 | Ungültiges Feld, leeres/zu langes Pattern oder `PostingType = Unspecified` (`Err_InvalidArgument`/`ValidationProblem`) |
| 404 | Konto existiert nicht oder gehört nicht zum Benutzer (`Err_NotFound`) |

### `DELETE /api/accounts/{id}/posting-rules/{ruleId}`

**Beschreibung:** Entfernt eine Kontierungsregel des Kontos.

**Fehler:**

| Code | Ursache |
|------|---------|
| 404 | Konto oder Regel existiert nicht bzw. gehört nicht zum Benutzer (`Err_NotFound`) |

### `POST /api/accounts/{id}/posting-types/reclassify`

**Beschreibung:** Reiht einen Hintergrundtask vom Typ `BackgroundTaskType.ReevaluatePostingTypes` ein, der die Postenart aller `PostingKind.Bank`-Postings des Kontos anhand der Kontierungsregeln (Fallback: Betragsvorzeichen) neu bewertet. Der Task trägt `{"accountId":"…"}` als Payload; `allowDuplicate: false` verhindert parallele Läufe für dasselbe Konto.

**Rückgabe:** `202 Accepted` mit `BackgroundTaskInfo`; Fortschritt über die üblichen Hintergrundtask-Statusendpunkte.

**Fehler:**

| Code | Ursache |
|------|---------|
| 404 | Konto existiert nicht oder gehört nicht zum Benutzer (`Err_NotFound`) |

### `GET /api/postings/account/{accountId}`

**Beschreibung:** Liefert Buchungen zu einem Konto. Das `PostingServiceDto` enthält mit `postingType` (`BankPostingType`) die Postenart des Bankpostens; bei Nicht-Bankpostings und Buchungen ohne bestimmte Postenart lautet sie `Unspecified`.

### `GET /api/postings/account/{accountId}/export`

**Beschreibung:** Exportiert Buchungen des Kontos.

### `POST /api/postings/{id}/reverse`

**Beschreibung:** Storniert die vollständige Buchungsgruppe des angefragten Postens. Für jedes Gruppenmitglied wird eine Gegenbuchung mit negiertem Betrag und gegebenenfalls negierter Menge erzeugt; zusätzlich entsteht ein Reversal-`StatementDraft` auf Basis der Bankbuchung der Originalgruppe. Auch Wertpapier-, Kontakt- und Sparplanposten ohne eigene `AccountId` können angefragt werden, wenn ihre Gruppe eine Bankbuchung mit Konto enthält.

**Parameter:**

| Name | Typ | Pflicht | Beschreibung |
|------|-----|---------|--------------|
| `id` | `Guid` (Route) | Ja | ID eines beliebigen Originalpostens der zu stornierenden Buchungsgruppe |

**Rückgabe:** `200 OK` mit `ReversalResultDto`

| Feld | Typ | Beschreibung |
|------|-----|--------------|
| `reversedPostingIds` | `Guid[]` | IDs aller stornierten Originalposten der Gruppe |
| `createdReversalIds` | `Guid[]` | IDs der neu erzeugten Gegenbuchungen; alle tragen eine gemeinsame neue Gruppen-ID |
| `statementDraftId` | `Guid` | ID des zur Abstimmung erzeugten Reversal-Entwurfs |

**Fehler:**

| Status | Ursache |
|--------|---------|
| `400 Bad Request` | Der Posten ist selbst eine Gegenbuchung, die Gruppe ist teilstorniert oder enthält keine Bankbuchung mit Konto |
| `404 Not Found` | Das Posting existiert nicht, gehört einem anderen Benutzer oder seine Besitzverhältnisse sind nicht vollständig verifizierbar — Existenznormalisierung: diese Fälle sind für den Aufrufer bewusst ununterscheidbar, damit die Existenz fremder Buchungen nicht erprobt werden kann |
| `409 Conflict` | Das Ziel oder ein beanspruchtes Gruppenmitglied wurde bereits storniert — einschließlich eines verlorenen gleichzeitigen Storno-Rennens. Die ProblemDetails-Antwort trägt `code = "Err_AlreadyReversed"` und `retryable = false`; diese Endlage darf nicht erneut ausgelöst werden |
| `409 Conflict` | Vorübergehender Schreibkonflikt mit einer gleichzeitigen Datenbankänderung. Die ProblemDetails-Antwort trägt `code = "Err_ConcurrencyConflict"` und `retryable = true`; der Vorgang wurde vollständig zurückgerollt und kann nach kurzer Wartezeit erneut aufgerufen werden |

### `GET /api/postings/{id}/validate-reversal`

**Beschreibung:** Prüft dieselben fachlichen Bedingungen wie die Stornierung, ohne Daten zu ändern. Für fachliche Ergebnisse — auch für fehlende, fremde oder nicht stornierbare Posten — liefert der Endpunkt regulär `200 OK` mit einem DTO; er verwendet keine `500`-Antwort für diese Fälle.

**Parameter:**

| Name | Typ | Pflicht | Beschreibung |
|------|-----|---------|--------------|
| `id` | `Guid` (Route) | Ja | ID des zu prüfenden Postens |

**Rückgabe:** `200 OK` mit `ReversalValidationDto`

| Feld | Typ | Beschreibung |
|------|-----|--------------|
| `isValid` | `bool` | `true`, wenn die Buchungsgruppe durch den angemeldeten Benutzer storniert werden kann |
| `errors` | `string[]` | Menschenlesbare Fehlermeldungen; der Text ist kein stabiler Maschinenvertrag und kann umformuliert werden |
| `errorKinds` | `int[]` | Maschinenlesbare Fehlerarten, indexgleich zu `errors`; additives Vertragsmitglied. Ältere Antworten ohne das Feld sind wie eine leere Liste zu behandeln und bedeuten „nicht klassifiziert“ |

`errorKinds` enthält numerische Werte von `ReversalValidationErrorKind`:

| Wert | Name | Bedeutung |
|-----:|------|-----------|
| 0 | `NotFound` | Das Posting existiert nicht |
| 1 | `OwnerNotResolvable` | Über keine Referenz des Postens oder seiner Gruppe kann ein Besitzer aufgelöst werden, oder mindestens eine Referenz verweist auf eine nicht mehr vorhandene Zielentität, sodass die Gruppe nicht vollständig prüfbar ist |
| 2 | `InconsistentOwners` | Vorhandene Referenzen des Postens oder seiner Gruppe gehören unterschiedlichen Besitzern |
| 3 | `NotAuthorized` | Der angemeldete Benutzer ist nicht der eindeutig aufgelöste Besitzer |
| 4 | `AlreadyReversed` | Der angefragte Posten wurde bereits storniert |
| 5 | `IsReversal` | Der angefragte Posten ist selbst eine Gegenbuchung |
| 6 | `PartiallyReversedGroup` | Mindestens ein Gruppenmitglied ist bereits storniert; die All-or-nothing-Regel verbietet den Rest |
| 7 | `NoBankDraftSource` | Die Gruppe enthält keine Bankbuchung mit Konto als Grundlage des Reversal-Entwurfs |

**Existenznormalisierung:** Die existenz- und besitzklassifizierten Ergebnisse (`NotFound`, `NotAuthorized`, `OwnerNotResolvable`, `InconsistentOwners`) werden in der öffentlichen Antwort zu einer einheitlichen negativen Antwort eingedampft — `errorKinds: [0]` mit generischem Fehlertext — und sind damit untereinander ununterscheidbar. Eine unterscheidbare Antwort würde die Existenz oder den Integritätszustand fremder Buchungen offenbaren. Die detaillierten Arten verbleiben allein serverseitig (z. B. für die MCP-Fehlerklassifikation); fachliche Ablehnungen eines verifizierbar eigenen Postens (`AlreadyReversed`, `IsReversal`, `PartiallyReversedGroup`, `NoBankDraftSource`) bleiben unverändert detailliert.

**Beispiel einer fachlichen Ablehnung:**

```json
{
  "isValid": false,
  "errors": [
    "Cannot reverse posting 5f0b5dd5-0000-4000-8000-000000000000: the posting group contains no bank posting with an account as basis for the reversal"
  ],
  "errorKinds": [7]
}
```

## Fehler

Typische Fehler sind ungültige IDs, fehlende Berechtigung und fachliche Validierungsfehler bei Stornierungen. Die konkrete Statusabbildung der Storno-Endpunkte ist in den jeweiligen Endpunktabschnitten beschrieben.
