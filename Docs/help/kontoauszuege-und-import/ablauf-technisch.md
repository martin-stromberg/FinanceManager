← [Zurück zur Übersicht](index.md)

# Kontoauszüge und Import — Technischer Ablauf

## Übersicht

Der Import besteht aus Upload, Draft-Erstellung, Klassifikation, Validierung und Buchung. Die Orchestrierung erfolgt über `StatementDraftsController` und `StatementDraftService`.

## Ablauf

### 1. Upload und Draft-Erstellung

Datei-Upload wird angenommen und in Entwürfe überführt.

Beteiligte Komponenten:
- `StatementDraftsController.Upload` / `StatementDraftsController.MassImport`
- `StatementDraftService.CreateEmptyDraftAsync`
- `StatementDraftService.AddEntryAsync`

#### Formaterkennung

`IStatementFileFactory` erkennt den Dateityp, anschließend versuchen die registrierten `IStatementFileParser` der Reihe nach, die Datei zu lesen — die Parser der Bankformate arbeiten dabei überwiegend positionsbasiert über XML-Templates. Für den ING-CSV-Export existieren in `ING_CSV_StatementFileParser._Templates` zwei Templates:

- Altes Layout (9 Spalten): `Buchung;Valuta;Auftraggeber/Empfänger;Buchungstext;Verwendungszweck;Saldo;Währung;Betrag;Währung`
- Neues Layout (10 Spalten, ab ca. September 2026): zusätzliche Spalte `Referenz` zwischen `Verwendungszweck` und `Saldo`; die Spalte wird verworfen (`variable=''`).

Die Templates werden sequenziell versucht; ein Formatfehler (z. B. `FormatException` beim `Betrag`) verwirft das Template und das nächste wird probiert. Gelingt kein Template, gilt die Datei im Massenimport als `Unknown` und erscheint im Review-Dialog mit lokalisierter Meldung `MassImport_Validation_UnknownFileType`.

Zusätzlich werden die Umsatz-CSV-Exporte der Sparkasse unterstützt. `Sparkasse_Csv_StatementFile` (Ableitung von `TextStatementFile`, dessen Encoding-Erkennung wiederverwendet wird: BOM-basiert UTF-8/UTF-16, danach striktes UTF-8, schließlich die erste verlustfrei lesbare Legacy-Codepage, etwa Windows-1252 — die BOM-Prüfung läuft vor der NUL-Byte-Binärablehnung, sodass UTF-16-Dateien mit BOM erkannt werden) erkennt die Dateien an ihrer Header-Signatur: Die erste nicht-leere Zeile muss eine vollständig quotierte `;`-CSV-Zeile sein und den gemeinsamen Pflichtkern aller drei belegten Varianten enthalten (`Auftragskonto`, `Buchungstag`, `Valutadatum`, `Buchungstext`, `Verwendungszweck`, `Beguenstigter/Zahlungspflichtiger`, `Betrag`, `Waehrung`, `Info`). Die drei Varianten — der vollständige Export mit abschließender Spalte `Kategorie`, der camt.052-CSV-Export ohne `Kategorie` und der reduzierte MT940-CSV-Export mit den Gegenkonto-Spalten `Kontonummer`/`BLZ` — unterscheiden sich in Anzahl und Namen der Zusatzspalten; die Erkennung ist daher instituts- und positionsunabhängig.

`Sparkasse_CSV_StatementFileParser` (Ableitung von `BaseStatementFileParser`, nicht templatebasiert) ordnet die Spalten ausschließlich über die Headernamen zu (`SparkasseCsvFormat.TryGetHeaderIndexMap`). Er verarbeitet nur Zeilen mit `Info` = `Umsatz gebucht` — der Statusfilter greift vor der Auswertung der Feldinhalte, jedoch erst nach der strukturellen Prüfung der Zeile (vollständiges Quoting, Feldzahl gleich der Headerzahl) —, parst `Buchungstag`/`Valutadatum` im strengen Format `TT.MM.JJ` mit fester Pivotregel (Jahre 00–49 → 20xx, 50–99 → 19xx; ein leeres `Valutadatum` fällt auf das `Buchungstag` zurück), liest `Betrag` mit deutscher Dezimalkomma-Konvention inkl. Vorzeichen und übernimmt den `Verwendungszweck` unverändert als `Subject` (beim MT940-Export der `MREF+…`-Token, damit die Duplikaterkennung deterministisch bleibt). Die Zeilen werden nach `Auftragskonto` gruppiert; je Konto entsteht ein `StatementParseResult`, dessen `Header.IBAN`/`AccountNumber` aus dem `Auftragskonto`-Wert befüllt wird — darüber greift die bestehende Kontozuordnung. Beschädigte Dateien (abweichende Feldzahl, nicht parsebares Pflichtfeld) liefern `null` für die gesamte Datei. Im Massenimport wird der Bankname „Sparkasse" aus dem Klassennamen des Dateityps abgeleitet (`MassImportOrchestrator.ResolveStatementService`). Der Parser ist zudem in der internen Fallback-Parserliste des `StatementDraftService` eingetragen, die greift, wenn keine `IStatementFileParser`-Instanzen injiziert wurden.

### 2. Klassifikation und Zuordnung

Entwurfszeilen werden automatisiert oder manuell ergänzt.

Beteiligte Komponenten:
- `StatementDraftService.ClassifyAsync`
- `StatementDraftService.SetEntryContactAsync`
- `StatementDraftService.AssignSavingsPlanAsync`
- `StatementDraftService.SetEntrySecurityAsync`

#### Postenart-Ermittlung

`ClassifyInternalAsync` lädt neben dem erkannten Konto (`draft.DetectedAccountId`) dessen `AccountPostingRule`-Einträge (sortiert nach `OrderIndex`). Für jede Entwurfszeile mit `IsPostingTypeManual == false` ruft `ApplyAutomaticPostingType` die zentrale Domänenlogik `PostingTypeEvaluator.Evaluate(rules, entry.Subject, entry.BookingDescription, entry.Amount)` auf: Die Regeln werden in `OrderIndex`-Reihenfolge (Tiebreak `Id`) geprüft; das konfigurierte Textfeld und das `Pattern` werden identisch normalisiert (`NormalizeForRuleMatch`: Umlaut-Ersetzung, `ToLowerInvariant`, Whitespace-Entfernung) und per Teilstring-Abgleich verglichen — der erste Treffer liefert die `PostingType` der Regel. Ohne Treffer greift `EvaluateByAmountSign` (`Amount < 0` → `Outflow`, sonst `Inflow`). Die zuvor private `NormalizeUmlauts`-Implementierung wurde in `PostingTypeEvaluator` verlagert; die bestehenden Klassifikationsaufrufe delegieren dorthin.

Manuell gesetzte Postenarten sind durch `StatementDraftEntry.IsPostingTypeManual` geschützt: `SaveEntryAllAsync` setzt bei übergebenem `postingType` im `StatementDraftSaveEntryAllRequest` den Wert mit `entry.SetPostingType(value, manual: true)` und weist `Unspecified` als ungültig ab. `UpdateEntryCoreAsync` und `ApplyBatchEntryUpdatesAsync` bewerten Entries ohne manuelles Flag nach Kernfeldänderungen erneut (`ReevaluatePostingTypeAsync`), sodass automatisch ermittelte Werte aktuell bleiben.

Beteiligte Komponenten:
- `PostingTypeEvaluator` (`Evaluate`, `EvaluateByAmountSign`, `Resolve`, `NormalizeForRuleMatch`, `NormalizeUmlauts`)
- `StatementDraftService.ClassifyInternalAsync` / `ApplyAutomaticPostingType` / `ReevaluatePostingTypeAsync` / `LoadPostingRulesAsync`
- `StatementDraftService.SaveEntryAllAsync` / `UpdateEntryCoreAsync` / `ApplyBatchEntryUpdatesAsync`
- `StatementDraftEntry.SetPostingType` / `IsPostingTypeManual`
- `StatementDraftEntryCardViewModel` — `CardField` „Postenart" (`lookupType: "Enum:BankPostingType"`, `lookupFilter: "Exclude=Unspecified"`)
- `BaseViewModel.QueryEnumLookup` — generischer `Exclude=<Member>`-Filter für Enum-Lookups
- `GenericCardPage.razor` — Enum-Options-Prefetch pro `LookupType` + `LookupFilter`

### 3. Validierung und Buchung

Der Entwurf wird geprüft und in Buchungen geschrieben. Beim Buchen überträgt `CreateBankAndContactPostingAsync` die Postenart der Entwurfszeile auf den erzeugten `PostingKind.Bank`-Posting (`posting.SetPostingType(PostingTypeEvaluator.Resolve(e.PostingType, amount))` — ein `Unspecified`-Wert fällt auf die Vorzeichenlogik zurück); `BookSplitDraftGroupAsync` handhabt Split-Buchungen analog. Der `PostingKind.Contact`-Gegenposten bleibt `Unspecified`.

Beteiligte Komponenten:
- `StatementDraftService.ValidateAsync`
- `StatementDraftService.BookAsync`
- `StatementDraftService.CommitAsync`
- `StatementDraftService.CreateBankAndContactPostingAsync` / `BookSplitDraftGroupAsync` — `SetPostingType`-Übertrag auf den Bankposten
- `PostingsQueryService` / `PostingsController` — `PostingType`-Projektion in `PostingServiceDto`

### 4. Export der Entwurfszeilen

Die Detailseite eines Entwurfs (`/card/statement-drafts/{id}`) bietet im Ribbon die Gruppe `Ribbon_Group_Export` mit den Aktionen `ExportCsv` und `ExportXlsx`. Die Aktionen lösen über `RaiseUiActionRequested` ein UI-Ereignis aus; `CardPage.razor` baut daraus die Download-URL `/api/statement-drafts/{draftId}/export?format=csv|xlsx` und hängt aktive Filter der eingebetteten Eintragsliste (`Search`, `RangeFrom`, `RangeTo`) als Parameter `q`, `from` und `to` an. Der Download wird per JS-Anchor-Klick gestartet; schlägt die JS-Interop fehl, dient `NavigateTo(url, forceLoad: true)` als Fallback.

Der Endpunkt `StatementDraftsController.ExportAsync` prüft das Format (`ExportRequestHelper.TryParseFormat`; leer = CSV), liest das Zeilenlimit aus `Exports:MaxRows` (`ExportRequestHelper.GetMaxRows`, Standard `DefaultMaxRows = 50_000`) und prüft Besitz und Anzeigename über `IStatementDraftService.GetDraftHeaderAsync`. Als Dateiname dient `StatementDraft_{Name}_{yyyyMMddHHmm}.{ext}`, wobei `Name` aus `Description` mit Fallback `OriginalFileName` gebildet und über `ExportRequestHelper.SanitizeFileName` bereinigt wird. CSV wird gestreamt (`StreamCallbackResult` + `IStatementDraftExportService.StreamCsvAsync`), für XLSX wird die Datei vollständig erzeugt (`IStatementDraftExportService.GenerateAsync` via `ExportFileHelper.WriteXlsx`, Arbeitsblatt `Entries`).

`StatementDraftExportService` filtert `StatementDraftEntries` auf die `DraftId`, optional auf einen Datumsbereich (`BookingDate >= From`, `< To + 1 Tag`) und einen Suchbegriff (`EF.Functions.Like` auf `Subject`, `RecipientName`, `BookingDescription`). Die Sortierung erfolgt nach `EntryNumber`, dann `Id`. `ContactId`, `SavingsPlanId` und `SecurityId` werden auf die Entitäten des Eigentümers aufgelöst und als Namen exportiert. Die CSV-Datei verwendet `;` als Trenner und UTF-8 mit BOM; Datumswerte werden als `yyyy-MM-dd`, Beträge mit `InvariantCulture` geschrieben.

Beteiligte Komponenten:
- `StatementDraftCardViewModel.GetRibbonRegisterDefinition` — Ribbon-Gruppe `Ribbon_Group_Export` mit den Aktionen `ExportCsv`/`ExportXlsx`
- `CardPage.razor` (`case "ExportCsv"`/`case "ExportXlsx"`) — URL-Aufbau inkl. Listenfilter und Download-Auslösung
- `StatementDraftsController.ExportAsync` — Endpunkt `GET api/statement-drafts/{draftId}/export`
- `IStatementDraftExportService` / `StatementDraftExportService` — `QueryAsync`, `CountAsync`, `StreamCsvAsync`, `GenerateAsync`
- `ExportRequestHelper` — `TryParseFormat`, `GetMaxRows`, `SanitizeFileName`
- `ExportFileHelper` — `WriteCsvAsync`, `WriteXlsx`, `CsvEscape`, Namensauflösung (`ResolveContactNamesAsync`, `ResolveSavingsPlanNamesAsync`, `ResolveSecurityNamesAsync`)

## Diagramm

```mermaid
flowchart TD
    A[Datei-Upload] --> B[Draft erzeugen]
    B --> C[Klassifizieren]
    C --> D{Validierung ok?}
    D -- Ja --> E[Buchen]
    D -- Nein --> F[Manuell korrigieren]
    F --> C
```

## Fehlerbehandlung

- Ungültige Datei- oder Zuordnungsdaten führen zu Validierungsfehlern.
- Nicht autorisierte Draft-Zugriffe werden abgewiesen.
- Laufende Hintergrundjobs (Klassifikation/Bulk-Booking) besitzen Status- und Cancel-Endpunkte.
- Beim Export werden ungültige Formate (`Invalid format`) und eine Überschreitung des Zeilenlimits (`Export limit exceeded`) mit HTTP 400 beantwortet; fehlende oder fremde Entwürfe liefern HTTP 404.
