# Logik — Bestandsaufnahme (Schritt 1: Sparkasse-CSV)

## Dateitypen (`FinanceManager.Infrastructure/Statements/Files/`)

## `BaseStatementFile`
Datei: `Files/BaseStatementFile.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `Load(fileName, fileBytes)` | public virtual (Z. 41–46) | Speichert `FileBytes`/`FileName`; `ArgumentNullException` bei `fileBytes == null`; liefert stets `true`. |
| `ReadContent()` | public abstract (Z. 53) | Zeilenlieferant der Ableitungen. |

`FileBytes` ist `protected` (Z. 24), `FileName`/`Logger` public.

## `TextStatementFile`
Datei: `Files/TextStatementFile.cs` — Basisklasse für den neuen Sparkasse-CSV-Typ.

| Methode / Member | Sichtbarkeit | Kurzbeschreibung |
|------------------|-------------|------------------|
| `DetectedEncoding` | public Property (Z. 26) | Erkannter Zeichensatz, Default UTF-8. |
| `Load(fileName, fileBytes)` | public override (Z. 40–139) | Encoding-Erkennung: NUL-Byte → `false` (Binär-Ablehnung, Z. 50–55); BOM UTF-8/UTF-16LE/BE (Z. 57–75); striktes UTF-8 (Z. 77–90); Round-Trip-Test gegen Codepages `1252, 850, 28591, 437` in dieser Reihenfolge (Z. 92–116, `Encoding.RegisterProvider` Z. 93); permissiver UTF-8-Fallback (Z. 118–135). Leere/`null`-Bytes → `false` (Z. 45–46). |
| `ReadContent()` | public override (Z. 148–169) | Dekodiert mit `DetectedEncoding`, splittet auf `"\r\n"`/`"\n"` ohne Trim/Leerzeilenfilter. |

## `ING_Csv_StatementFile` / `Backup_JSON_StatementFile`
Datei: `Files/ING_Csv_StatementFile.cs` — Vorlagen für `Load`-Muster (`base.Load` + Signaturprüfung über `ReadContent`).

| Typ / Methode | Beschreibung |
|---------------|--------------|
| `ING_Csv_StatementFile.Load` (Z. 27–33) | `base.Load` → `ReadContent().Take(10).Any(line => line.Contains("Bank;ING"))`. |
| `Backup_JSON_StatementFile.Load` (Z. 54–71) | `base.Load` → erste Zeile als JSON parsen; `Type=="Backup" && Version>=2`; `catch → false`. |

## `PdfStatementFile` / `Sparkasse_PDF_StatementFile` (u. a.)
Dateien: `Files/PdfStatementFile.cs`, `Files/Sparkasse_PDF_StatementFile.cs`

- `PdfStatementFile.Load` (Z. 69–147): `%PDF-`-Signatur in den ersten ~20 Bytes + PdfPig-Öffnungstest → `false` für alle Textdateien (CSV kann nicht fälschlich laden). `ReadContent` extrahiert `|`-getrennte Tabellenzeilen (Z. 157–320).
- `Sparkasse_PDF_StatementFile.Load` (Z. 34–83): PDF-Load + Heuristik „mind. 2 Bindestrich-Trennzeilen und `Sparkasse`-Zeile vor dem ersten Trenner". PDF-Ableitungen `ING_PDF` (Z. 31), `Barclays_PDF` (Z. 42), `Wuestenrot_PDF` (Z. 41) mit eigenen `Load`-Overrides.

## `StatementFileFactory`
Datei: `Files/StatementFileFactory.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `Load(fileName, fileBytes)` | public (Z. 33–41) | Iteriert `serviceProvider.GetServices<IStatementFile>()` in DI-Reihenfolge; **erste** Instanz mit `Load() == true` gewinnt; sonst `null`. |

## Parser (`FinanceManager.Infrastructure/Statements/Parsers/`)

## `BaseStatementFileParser`
Datei: `Parsers/BaseStatementFileParser.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `Parse(statementFile)` | public abstract (Z. 34) | Liefert `IReadOnlyList<StatementParseResult>?` — `null` = nicht erkannt. |
| `ParseDetails(statementFile)` | public abstract (Z. 41) | Detail-Parsing (Wertpapier-Details); Konvention: delegiert auf `Parse` wenn kein Detailformat. |
| `LogWarning`/`LogError`/`LogInformation`/`LogDebug` | protected (Z. 49–86) | Logger-Helfer. |

## `TemplateStatementFileParser`
Datei: `Parsers/TemplateStatementFileParser.cs` — XML-Template-Engine; für den Sparkasse-CSV-Parser (headernamenbasiert) laut Requirement **nicht** die Basisklasse der Wahl, dokumentiert die `StatementMovement`-Befüllungskonvention.

| Methode / Member | Sichtbarkeit | Kurzbeschreibung |
|------------------|-------------|------------------|
| `CanParse(statementFile)` | protected abstract (Z. 35) | Typprüfung je Parser (`IsAssignableFrom` auf den konkreten `IStatementFile`-Typ). |
| `Parse` (Z. 46–95) | public override | `CanParse` → Templates der Reihe nach; erste Template mit ≥1 Record gewinnt → `[new StatementParseResult(GlobalDraftData, resultList)]`; kein Treffer → `null`. |
| `ParseDetails` (Z. 115–118) | public override | Delegiert an `Parse`. |
| `ParseVariable` (Z. 424–453) | protected | Variablen→Feld-Mapping: `BankAccountNo`→`Header.AccountNumber`, `PostingDate`→`BookingDate` (`de-DE`), `ValutaDate`→`ValutaDate`, `SourceName`→`Counterparty`, `PostingDescription`→`PostingDescription`, `Description`→`Subject`, `CurrencyCode`→`CurrencyCode`, `Amount`→`Amount` (`de-DE`, Dezimalkomma). |
| `ParseMode` | protected enum (Z. 130–162) | `None`/`Ignore`/`KeyValue`/`Table`/`TableHeader`/`DynamicTable`. |
| `OnBeforeParseLine`/`OnTableFinished`/`ProcessFoundRecord` | protected virtual | Erweiterungspunkte. |

## `ING_CSV_StatementFileParser`
Datei: `Parsers/ING_CSV_StatementFileParser.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `CanParse` | protected override (Z. 86–89) | `ING_Csv_StatementFile` + interne `InlineING_CsvStatementFile`. |
| `Parse` | public override (Z. 98–139) | Sammeldatei-Konvention: Blockstart = Zeile `IBAN;…`; >1 Block → je Block `InlineING_CsvStatementFile` + `base.Parse` → **ein `StatementParseResult` je Konto**; sonst direkt `base.Parse`. Leere Result-Liste → `null`. |
| `ParseDetails` | public override (Z. 146–147) | Delegiert an `Parse`. |

## Weitere Parser (Kollisionsverhalten)

- `Barclays_PDF_StatementFileParser.CanParse` (`Barclays_PDF_StatementFileParser.cs`:44–47): nur `Barclays_PDF_StatementFile`.
- `Sparkasse_PDF_StatementFileParser.CanParse` (`Sparkasse_PDF_StatementFileParser.cs`:54–57): nur `Sparkasse_PDF_StatementFile`.
- `Wuestenrot_StatementFileParser.CanParse` (`Wuestenrot_StatementFileParser.cs`:54–57): nur `Wuestenrot_PDF_StatementFile` — Achtung Namensasymmetrie: Parser heißt `Wuestenrot_StatementFileParser` (ohne `PDF`), Dateityp `Wuestenrot_PDF_StatementFile`.
- `ING_PDF_StatementFileParser.CanParse` (`ING_PDF_StatementFileParser.cs`:366–369): nur `ING_PDF_StatementFile`.
- `Backup_JSON_StatementFileParser` (`Backup_JSON_StatementFileParser.cs`): direkt `IStatementFileParser`, kein `CanParse`; Content-basierte Erkennung (Backup-NDJSON), `null` bei Fremdformat.

Konsequenz: ein neuer `Sparkasse_…_Csv_StatementFile`-Typ wird von **keinem** Bestandsparser beansprucht (Typprüfung bzw. Backup-JSON-Struktur). Umgekehrt darf der neue `Load` keine ING-CSV (`Bank;ING`), Backup-JSON oder fremde CSVs laden — Header-Signaturprüfung wie im Muster `ING_Csv_StatementFile`/`Backup_JSON_StatementFile`.

## DI-Registrierung (`FinanceManager.Infrastructure/ServiceCollectionExtensions.cs`)

| Zeilen | Registrierung (Reihenfolge = Erkennungsreihenfolge) |
|--------|-----------------------------------------------------|
| 103–108 | `IStatementFileParser`: `ING_CSV` → `ING_PDF` → `Barclays_PDF` → `Sparkasse_PDF` → `Wuestenrot` → `Backup_JSON` |
| 140–145 | `IStatementFile`: `Barclays_PDF` → `Sparkasse_PDF` → `ING_PDF` → `ING_Csv` → `Wuestenrot_PDF` → `Backup_JSON` |
| 146 | `IStatementFileFactory` → `StatementFileFactory(sp)` |
| ~99–101 | `IStatementDraftService` → `StatementDraftService`, `IMassImportOrchestrator` → `MassImportOrchestrator` |

Neue Typen konventionsgemäß **am Ende** der jeweiligen Listen registrieren, damit die Erkennungsreihenfolge für Bestandsformate unverändert bleibt (Requirement/Plan-Vorgabe).

## `MassImportOrchestrator` (`FinanceManager.Infrastructure/Statements/MassImportOrchestrator.cs`)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `AnalyzeFile(upload, activeSecurities)` | private (Z. 230–262) | Leere Datei → `Unknown`. `IStatementFileFactory.Load` → Parser-Probeschleife über alle `IStatementFileParser.Parse`, `SelectMany` aller nicht-`null`-Results, `FirstOrDefault(result => result.Movements.Any())` (Z. 237–244) → `MassImportFileType.AccountStatement` + Bank-Name; sonst Security-Prices-Pfad bzw. `Unknown` „File type could not be recognized." |
| `ResolveStatementService(statementFileTypeName)` | private static (Z. 264–292) | Bankanzeige aus **Klassenname** des gewinnenden `IStatementFile`: `Contains("Wuestenrot")`→`("wuestenrot","Wüstenrot")`; `Contains("Sparkasse")`→`("sparkasse","Sparkasse")` (Z. 271–274); `Contains("Barclays")`→Barclays; `Contains("ING")`→ING; `Contains("Backup")`→Backup; sonst `("statement","Statement")`. → Neuer Typ braucht „Sparkasse" im Klassennamen. |

## `StatementDraftService` (`FinanceManager.Infrastructure/Statements/StatementDraftService.cs` + `.Classification.cs`)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `CreateDraftAsync(ownerUserId, originalFileName, fileBytes, ct)` | public (Z. 471–648) | `statementFileFactory.Load` → alle `IStatementFileParser.Parse`, **alle** Results mit `Movements.Any()` (Z. 474–480); kein Result → Fallback `AddStatementDetailsAsync` (Z. 484). Pro Result: Sortierung `BookingDate`/`Subject` (Z. 524–527); Draft-Splitting nach User-Settings `ImportSplitMode`/`ImportMaxEntriesPerDraft` (250)/`ImportMonthlySplitThreshold`/`ImportMinEntriesPerDraft` (Z. 500–598); `CreateDraftHeader` + `AddEntry` je Movement (Z. 623–638) + `FinishDraftAsync` (Persist + `ClassifyInternalAsync`, Z. 1102–1109). |
| `CreateDraftHeader` | private (Z. 1031–1079) | `StatementDraft` aus `Header.AccountNumber`/`Header.Description`; Original-Bytes als Attachment; `Header.IBAN` → `Accounts.FirstOrDefault(a => a.OwnerUserId == ownerUserId && a.Iban == IBAN)` (Z. 1053–1059), sonst `AccountLinkedIbans`-Join owner-gefiltert (Z. 1063–1074) → `SetDetectedAccount`. Kein Treffer → `DetectedAccountId` bleibt `null` (Bestands-Zuordnungsdialog greift). |
| `AddStatementDetailsAsync` | public (Z. 362–440) | Detail-Fallback: `ParseDetails`-Probeschleife; Wertpapier-Detail-Anreicherung. |
| `ClassifyInternalAsync` | private (`Classification.cs`:153–…) | **Duplikaterkennung** Z. 184–246: Referenzliste aus `Postings` (`Kind==Bank`, `AccountId==DetectedAccountId`, `BookingDate >= ältestes Draft-Datum`) + `StatementEntries` (kontounabhängig, gleiche Datumsschwelle); `MarkAlreadyBooked()` wenn `BookingDate.Date` + `Subject` (OrdinalIgnoreCase) + `Amount` matchen (Sonderfall `Posting.Amount==0 && OriginalAmount==entry.Amount`, Z. 239–242). Danach `ApplyAutomaticPostingType`, `TryAutoAssignContact`, `TryAutoAssignSavingsPlan`/`Security`. |

## Upload-Strecke (nur soweit für diesen Schritt relevant)

| Stelle | Ort | Fakten |
|--------|-----|--------|
| `POST /api/statement-drafts/upload` | `FinanceManager.Web/Controllers/StatementDraftsController.cs`:182–209 | `[RequestSizeLimit(10_000_000)]` (10 MB); `IFormFile`; **keine** Extension-/Content-Type-Prüfung — Bytes gehen unverändert an `CreateDraftAsync`. |
| `POST /api/statement-drafts/mass-import` | `StatementDraftsController.cs`:219–249 | `[MassImportRequestSizeLimit]`; applikative Checks `MaxFiles` (50), `MaxBytesPerFile` (10 MB), `MaxTotalContentBytes` (100 MB) — Defaults `FinanceManager.Web/Infrastructure/MassImport/MassImportOptions.cs`:15–26, `appsettings.json`:68–72. |
| UI-Einzel-/Multiupload | `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftsListViewModel.cs` | `InputFile` ohne `accept`-Filter, `OpenReadStream(10_000_000)`. |

## Beispieldateien (Vorlagen für Tests)

`_scraptchpad/` (untracked) enthält die vier belegten Varianten — alle `;`-getrennt, **alle Felder doppelt quotiert**, eine Headerzeile:

| Datei | Header-Spalten |
|-------|----------------|
| `20261121-454091869-umsatz-csv.CSV` | 17 Spalten: `"Auftragskonto";"Buchungstag";"Valutadatum";"Buchungstext";"Verwendungszweck";"Glaeubiger ID";"Mandatsreferenz";"Kundenreferenz (End-to-End)";"Sammlerreferenz";"Lastschrift Ursprungsbetrag";"Auslagenersatz Ruecklastschrift";"Beguenstigter/Zahlungspflichtiger";"Kontonummer/IBAN";"BIC (SWIFT-Code)";"Betrag";"Waehrung";"Info";"Kategorie"` |
| `20261121-454091869-umsatz-camt52v2.CSV` / `…-camt52v8.CSV` | je 16 Spalten: identisch zur 17er-Variante **ohne** `"Kategorie"` (beide Dateien inhaltlich gleich). |
| `20261121-454091869-umsatz-mt940.CSV` | 11 Spalten: `"Auftragskonto";"Buchungstag";"Valutadatum";"Buchungstext";"Verwendungszweck";"Beguenstigter/Zahlungspflichtiger";"Kontonummer";"BLZ";"Betrag";"Waehrung";"Info"` — `Verwendungszweck` trägt MT940-Token (`MREF+…CRED+…`); `Kontonummer`/`BLZ` enthalten faktisch IBAN/BIC des Gegenkontos. |

Gemeinsame Fakten: Datum `TT.MM.JJ` (zweistelliges Jahr, Beleg `02.11.26`/`03.11.26` → 2026), Betrag Dezimalkomma mit Vorzeichen (`"139,00"`), `Info` = `"Umsatz gebucht"` (Statusfilter), `Auftragskonto` = `DE60400501500454091869`.
