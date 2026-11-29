← [Zurück zur Übersicht](index.md)

# Kontoauszüge und Import — API

## Übersicht

Die Schnittstelle wird über `StatementDraftsController` und `StatementDraftEntriesController` bereitgestellt.

## Endpunkte / Methoden

### `POST /api/statement-drafts/upload`

**Beschreibung:** Upload einer Datei und Erzeugung eines Entwurfs.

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

### `POST /api/statement-drafts/{draftId}/classify`

**Beschreibung:** Startet Klassifikation für einen Entwurf.

### `GET /api/statement-drafts/{draftId}/validate`

**Beschreibung:** Liefert Validierungsergebnis.

### `POST /api/statement-drafts/{draftId}/book`

**Beschreibung:** Verbucht den Entwurf.

### `POST /api/statement-drafts/{draftId}/entries/{entryId}/book`

**Beschreibung:** Verbucht eine einzelne Entwurfszeile. Die Postenart der Zeile wird dabei auf den erzeugten Bankposten übertragen; ist keine bestimmt, entscheidet das Betragsvorzeichen.

### `POST /api/statement-drafts/{draftId}/entries/{entryId}/save-all`

**Beschreibung:** Speichert die Felder einer Entwurfszeile atomar (`StatementDraftSaveEntryAllRequest`). Der optionale Parameter `postingType` (`BankPostingType`) setzt die Postenart manuell; `null` lässt den bisherigen Wert unverändert. Ein manuell gesetzter Wert markiert die Zeile (`isPostingTypeManual = true`) und wird bei späteren Klassifizierungen nicht überschrieben.

**Fehler:**

| Code | Ursache |
|------|---------|
| 400/409 | `postingType` mit Wert `Unspecified` oder undefiniertem Enum-Wert (`Err_InvalidArgument`/Validierungsfehler) |
| 404 | Entwurf oder Zeile existiert nicht bzw. gehört nicht zum Benutzer |

Über die optionalen Felder `splitDraftId` bzw. `clearSplit` desselben Requests lässt sich die Split-Zuordnung der Zeile alternativ setzen bzw. auflösen (gleiche Semantik wie der Endpunkt `…/split`).

### `POST /api/statement-drafts/{draftId}/entries/{entryId}/split`

**Beschreibung:** Setzt oder löst die Split-Zuordnung einer Entwurfszeile (`StatementDraftSetSplitDraftRequest` mit `splitDraftId`; `null` löst die Zuordnung). Die Zeile verweist damit als Eltern-Zeile auf einen Kind-Entwurf, der indirekt über sie mitgebucht wird — Voraussetzungen und Rahmenbedingungen (Zahlungsvermittler-Kontakt, `UploadGroupId`-Unterschiedlichkeit, einmalige Verknüpfbarkeit, `CreditCard`-Ausnahme) siehe [Business Rules](business-rules.md). Die Antwort (`StatementDraftSetEntrySplitDraftResultDto`) enthält die aktualisierte Zeile sowie `splitSum` und `diff` — die Summe der Split-Gruppe im Abgleich zum Zeilenbetrag.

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
