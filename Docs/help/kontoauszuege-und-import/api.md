← [Zurück zur Übersicht](index.md)

# Kontoauszüge und Import — API

## Übersicht

Die Schnittstelle wird über `StatementDraftsController` und `StatementDraftEntriesController` bereitgestellt.

## Endpunkte / Methoden

### `GET /api/statement-drafts/{draftId}/assignment-candidates`

**Beschreibung:** Authentifizierter Kandidatenabruf für einen eigenen Eltern-Entwurf. `draftId` ist dessen Kennung; der Besitzer stammt aus dem Authentifizierungskontext. Der relative Clientaufruf `StatementDrafts_GetAssignmentCandidatesAsync` liefert `StatementDraftAssignmentCandidateDto[]` mit `draftId` und `originalFileName`.

Die Antwort enthält alle eigenen Entwürfe im Status `Draft`, außer dem Eltern-Entwurf, deren `DetectedAccountId` leer ist oder auf ein eigenes `CreditCard`-Konto verweist. Sortierung: `CreatedUtc`, `Description`, `Id`; kein Paging und kein stiller 200er-Cap. Andere Kontotypen sowie fehlende oder fremde Konten sind ausgeschlossen. Bereits als Split verknüpfte Entwürfe (auf die ein `SplitDraftId`-Verweis zeigt) werden ausgefiltert; der In-use-Guard bleibt beim Zuordnen zusätzlich wirksam.

**Status:** `200` mit Array (gegebenenfalls leer); `404`, wenn der Eltern-Entwurf fehlt oder fremd ist. Unauthentifizierte Aufrufe unterliegen der Controller-Authentifizierung (`401`). Keine neue Konfiguration oder Persistenz.

### `POST /api/statement-drafts/upload`

**Beschreibung:** Upload einer Datei und Erzeugung eines Entwurfs. Die Anfrage ist auf 10 MB begrenzt.

**Fehler:**

| Status | Ursache |
|--------|---------|
| `400 Bad Request` | Fehlende oder leere Datei (`Err_Invalid_File`) |
| `413 Payload Too Large` | Die Datei überschreitet die Upload-Begrenzung; die Oberfläche zeigt dafür „Die ausgewählte Datei ist zu groß." |

### `POST /api/statement-drafts/mass-import`

**Beschreibung:** Massenimport mehrerer Dateien.

**Größenlimits (Konfiguration `MassImport`):**

|| Schlüssel | Standard | Begrenzung |
|---|-----------|----------|-------------|
|| `MassImport:MaxRequestBytes` | `150000000` | Gesamte Request-Body-Größe (ca. 143 MB) |
|| `MassImport:MaxFiles` | `50` | Dateianzahl pro Batch |
|| `MassImport:MaxBytesPerFile` | `10485760` | Rohbytes pro Datei (10 MB) |
|| `MassImport:MaxTotalContentBytes` | `104857600` | Summe aller Dateiinhalte (100 MB) |

**Fehler:**

|| Code | Ursache |
||------|---------|
|| 400 | Keine Datei im Request (`Err_Invalid_File`) |
|| 400 | Zu viele Dateien (`Err_MassImport_TooManyFiles`) |
|| 400 | Einzeldatei zu groß (`Err_MassImport_FileTooLarge`) |
|| 400 | Gesamtgröße überschritten (`Err_MassImport_BatchTooLarge`) |
|| 413 | Request-Body überschreitet `MassImport:MaxRequestBytes` |

### `GET /api/statement-drafts/{draftId}/entries/{entryId}`

**Beschreibung:** Liefert die Detailansicht einer Entwurfszeile (`StatementDraftEntryDetailDto`) einschließlich Navigation, Split-Abgleich und Bankkontakt. Seit der eindeutigkeitsbasierten Kontakterkennung enthält die Antwort zusätzlich die init-only Property `contactCandidates`.

**Rückgabe (Auszug):**

| Feld | Typ | Beschreibung |
|------|-----|--------------|
| `entry` | `StatementDraftEntryDto` | Die Entwurfszeile; `entry.isContactManual` kennzeichnet eine explizit geschützte Kontaktzuordnung |
| `contactCandidates` | `ContactCandidateDto[]` | Aktuell mehrdeutige Kontaktkandidaten, alphabetisch sortiert; immer ein Array, ohne Mehrdeutigkeit leer. Die Liste wird bei jedem Aufruf read-only gegen die aktuellen Kontakt- und Alias-Stammdaten neu berechnet und ist nicht persistiert. |
| `contactCandidates[].contactId` | `Guid` | Kontakt-Id des Kandidaten |
| `contactCandidates[].name` | `string` | Anzeigename |
| `contactCandidates[].type` | `ContactType?` | Kontakttyp, wenn bekannt |
| `contactCandidates[].categoryName` | `string?` | Owner-gefiltert aufgelöster Kategoriename |
| `contactCandidates[].description` | `string?` | Kontaktbeschreibung |
| `contactCandidates[].matchedByName` / `matchedByAlias` | `bool` | Treffer über Kontaktname bzw. Alias-Muster |
| `contactCandidates[].matchedPatterns` | `string[]?` | Gematchte Alias-Muster; beim service-seitigen Ergebnis leer statt `null`, das optionale DTO-Feld bleibt aus Kompatibilitätsgründen optional |
| `isSplitDraft` | `bool` | `true`, wenn der enthaltende Entwurf selbst einer Entwurfszeile als Aufteilung zugeordnet ist; solche Kind-Entwürfe sind nicht direkt buchbar. Das Feld ist additiv und wird bei älteren Serialisierungsständen als `false` gelesen |

`contactCandidates` ist nur bei den Entscheidungsarten `AmbiguousRecipient` und `AmbiguousPaymentIntermediarySubject` gefüllt. Bei einem eindeutigen Treffer, keinem Treffer, fehlendem Entwurf, einer fehlenden Zeile oder fehlendem Self-Kontakt liefert die Service-Methode eine leere Liste; der Controller beantwortet eine fehlende oder fremde Zeile selbst weiterhin mit `404`.

### `POST /api/statement-drafts/{draftId}/entries/{entryId}/contact`

**Beschreibung:** Setzt oder löscht den Kontakt einer Entwurfszeile explizit (`StatementDraftSetContactRequest` mit `contactId`). Eine nicht-leere Setzung kontiert die Zeile und gilt immer als manuelle Provenienz (`isContactManual = true`) — auch bei unveränderter Kontakt-Id. `contactId = null` löscht Kontakt und Provenienz; bei nicht bereits gebuchten Zeilen geht der Status je nach Vormerkung auf `Open` oder `Announced` zurück, bei bereits gebuchten Zeilen bleibt er `AlreadyBooked`.

**Fehler:**

| Code | Ursache |
|------|---------|
| 404 | Entwurf, Zeile oder Kontakt existiert nicht beziehungsweise gehört nicht zum Benutzer |

### `POST /api/statement-drafts/{draftId}/classify`

**Beschreibung:** Startet Klassifikation für einen Entwurf.

### `GET /api/statement-drafts/{draftId}/validate`

**Beschreibung:** Liefert Validierungsergebnis. Die Kontotypregel für Split-Kinder wird kontaktunabhängig auch über verarbeitete verschachtelte Verweise und Upload-Gruppen erneut geprüft. Historische ungültige Kontozuordnungen melden `SPLIT_DRAFT_HAS_ACCOUNT` als `Error`; fehlende oder fremde Kinder melden `SPLIT_DRAFT_NOT_FOUND`. Die Buchung bleibt bei diesen Fehlern auch mit `forceWarnings` gesperrt.

### `POST /api/statement-drafts/{draftId}/book`

**Beschreibung:** Verbucht den Entwurf. Die erzeugten Buchungen, die Kontosaldofortschreibung, die Aggregatfortschreibung und eine eventuelle Ersetzung vorläufiger Buchungen desselben Kontos werden in einer gemeinsamen Alles-oder-nichts-Ausführung persistiert.

**Fehler:**

| Status | Ursache |
|--------|---------|
| `400 Bad Request` | Fachliche Prüffehler verhindern die Buchung; `forceWarnings` hebt nur Warnungen, keine Fehler auf |
| `409 Conflict` | Bereits verarbeitet (`code = "BOOKING_ALREADY_PROCESSED"`, `retryable = false`) oder gleichzeitige Buchung beziehungsweise vorübergehender Datenbank-Schreibkonflikt (`code = "BOOKING_IN_PROGRESS"`, `retryable = true`); beide Antworten sind ProblemDetails und tragen zusätzlich `traceId` |
| `428 Precondition Required` | Warnungen erfordern eine erneute Ausführung mit `forceWarnings=true` |

Die reguläre Antwort ist `BookingResult`. Die additiven Felder `errorCode` und `retryable` kennzeichnen maschinenlesbare Buchungsfehler im Antwortkörper — insbesondere `BOOKING_ENTRY_ANNOUNCED` und `BOOKING_SPLIT_CHILD_DIRECT` jeweils mit `retryable = false`. `BOOKING_IN_PROGRESS` und `BOOKING_ALREADY_PROCESSED` werden dagegen nicht als regulärer `400`-Körper ausgeliefert, sondern als oben beschriebene `409`-ProblemDetails normalisiert.

### `POST /api/statement-drafts/{draftId}/entries/{entryId}/book`

**Beschreibung:** Verbucht eine einzelne Entwurfszeile. Die Postenart der Zeile wird dabei auf den erzeugten Bankposten übertragen; ist keine bestimmt, entscheidet das Betragsvorzeichen.

**Fehler:** Wie bei der Buchung des gesamten Entwurfs. Bereits gebuchte Zeilen melden `BOOKING_ALREADY_PROCESSED` nicht wiederholbar; angekündigte Zeilen bleiben fachlich blockiert, bis die Bank sie ausgeführt hat; ein als Aufteilung zugeordneter Kind-Entwurf kann weder als Ganzes noch zeilenweise direkt gebucht werden.

### `POST /api/statement-drafts/{draftId}/entries/{entryId}/save-all`

**Beschreibung:** Speichert die Felder einer Entwurfszeile atomar (`StatementDraftSaveEntryAllRequest`). `contactId` trägt den effektiven Kontaktwert: `null` löscht Kontakt und Provenienz; eine geänderte nicht-leere Kontakt-Id kontiert die Zeile und markiert die Zuordnung als manuell (`isContactManual = true`); eine unveränderte Kontakt-Id behält ihre bisherige Provenienz und stuft eine automatische Zuordnung nicht allein durch das Mitspeichern anderer Felder hoch. Der optionale Parameter `postingType` (`BankPostingType`) setzt die Postenart manuell; `null` lässt den bisherigen Wert unverändert. Ein manuell gesetzter Wert markiert die Zeile (`isPostingTypeManual = true`) und wird bei späteren Klassifizierungen nicht überschrieben.

**Fehler:**

| Code | Ursache |
|------|---------|
| 400/409 | `postingType` mit Wert `Unspecified` oder undefiniertem Enum-Wert (`Err_InvalidArgument`/Validierungsfehler) |
| 404 | Entwurf oder Zeile existiert nicht bzw. gehört nicht zum Benutzer |

Über die optionalen Felder `splitDraftId` bzw. `clearSplit` desselben Requests lässt sich die Split-Zuordnung der Zeile alternativ setzen bzw. auflösen (gleiche Semantik wie der Endpunkt `…/split`).

### `POST /api/statement-drafts/{draftId}/entries/{entryId}/split`

**Beschreibung:** Setzt oder löst die Split-Zuordnung einer Entwurfszeile (`StatementDraftSetSplitDraftRequest` mit `splitDraftId`; `null` löst die Zuordnung). Die Zeile verweist damit als Eltern-Zeile auf einen Kind-Entwurf, der indirekt über sie mitgebucht wird — Voraussetzungen und Rahmenbedingungen (Zahlungsvermittler-Kontakt, `UploadGroupId`-Unterschiedlichkeit, einmalige Verknüpfbarkeit, `CreditCard`-Ausnahme) siehe [Business Rules](business-rules.md). Selbstbezug und ein inzwischen unzulässiger Kontotyp — am gewählten Entwurf oder an einem Entwurf derselben Upload-Gruppe — werden serverseitig abgelehnt (`409`, `Err_InvalidState`). Die Antwort (`StatementDraftSetEntrySplitDraftResultDto`) enthält die aktualisierte Zeile sowie `splitSum` und `diff` — die Summe der Split-Gruppe im Abgleich zum Zeilenbetrag.

**Fehler:**

| Code | Ursache |
|------|---------|
| 404 | Entwurf oder Zeile existiert nicht bzw. gehört nicht zum Benutzer, oder der Entwurf ist nicht im Status `Draft` |
| 409 | Ungültiger Zustand (`Err_InvalidState`): Zeile ohne Kontakt, Kontakt kein Zahlungsvermittler, Kind-Entwurf nicht gefunden, bereits verlinkt, aus derselben `UploadGroupId` oder mit einem Nicht-`CreditCard`-Konto verknüpft |

### `POST /api/statement-draft-entries/batch-update`

**Beschreibung:** Führt Batch-Änderungen auf Entwurfszeilen aus. Ein direktes Setzen der Postenart ist über den Batch-Pfad nicht vorgesehen; automatisch ermittelte Werte werden nach Kernfeldänderungen (Betrag, Verwendungszweck, Buchungsbeschreibung) neu bewertet, sofern die Zeile nicht manuell gesetzt wurde.

### `GET /api/statement-drafts/{draftId}/export`

**Beschreibung:** Exportiert die Einträge eines Kontoauszug-Entwurfs als CSV- oder XLSX-Datei. Der Dateiname folgt dem Muster `StatementDraft_{Name}_{yyyyMMddHHmm}.{ext}`; als `Name` dient die Beschreibung des Entwurfs, ersatzweise der ursprüngliche Dateiname.

**Parameter (Query):**

| Name | Typ | Pflicht | Beschreibung |
|------|-----|---------|--------------|
| `format` | `string` | Nein | `csv` (Standard bei fehlendem/leerem Wert) oder `xlsx`; Groß-/Kleinschreibung wird ignoriert |
| `from` | `DateTime` | Nein | Untere Grenze für `BookingDate` (einschließlich) |
| `to` | `DateTime` | Nein | Obere Grenze für `BookingDate` (einschließlich des gesamten Tages) |
| `q` | `string` | Nein | Suchbegriff; filtert `Subject`, `RecipientName` und `BookingDescription` (Teilstringsuche) |

**Rückgabe:**

| Typ | Beschreibung |
|-----|--------------|
| `text/csv; charset=utf-8` | Gestreamte CSV-Datei (`;`-Trenner, UTF-8 mit BOM) |
| `application/vnd.openxmlformats-officedocument.spreadsheetml.sheet` | XLSX-Datei mit Arbeitsblatt `Entries` |

**Exportierte Spalten (CSV und XLSX identisch):**

`EntryNumber; BookingDate; ValutaDate; Amount; Currency; Subject; RecipientName; Description; Status; IsAnnounced; IsCostNeutral; Contact; SavingsPlan; Security; SecurityTransactionType; SecurityQuantity; SecurityFeeAmount; SecurityTaxAmount`

Die Spalten `Contact`, `SavingsPlan` und `Security` enthalten die aufgelösten Namen der zugeordneten Entitäten. Die Zeilen sind nach `EntryNumber` sortiert; die Anzahl ist durch den Konfigurationsschlüssel `Exports:MaxRows` (Standard 50.000) begrenzt.

**Beispiel:**

```
GET /api/statement-drafts/3fa85f64-5717-4562-b3fc-2c963f66afa6/export?format=xlsx&from=2026-01-01&to=2026-01-31&q=amazon
```

**Fehler:**

| Code | Ursache |
|------|---------|
| 400 | `format` ist weder `csv` noch `xlsx` (`Invalid format`) |
| 400 | Zeilenzahl überschreitet `Exports:MaxRows` (`Export limit exceeded`) |
| 404 | Entwurf existiert nicht oder gehört nicht zum angemeldeten Benutzer |

## Fehler

Typische Fehler: ungültige Draft-ID, fehlender Kontokontext, unvollständige Zuordnung, Validierungsfehler. Beim Export zusätzlich: ungültiges Format (`Invalid format`) und Überschreitung des Zeilenlimits (`Export limit exceeded`).
