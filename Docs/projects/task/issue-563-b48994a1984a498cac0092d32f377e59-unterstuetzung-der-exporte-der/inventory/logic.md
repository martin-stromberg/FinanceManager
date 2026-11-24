# Logik — Bestandsaufnahme (Issue #563)

Analyse der Dateityp-Erkennung (`IStatementFile`), der Parser (`IStatementFileParser`), der Orchestrierung (`StatementDraftService`, `MassImportOrchestrator`) und der Upload-/Registrierungsstellen.

## 1. Dateityperkennung (`FinanceManager.Infrastructure/Statements/Files/`)

### `StatementFileFactory`
Datei: `FinanceManager.Infrastructure/Statements/Files/StatementFileFactory.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `Load(string fileName, byte[] fileBytes)` | public | Iteriert `serviceProvider.GetServices<IStatementFile>()` in **DI-Registrierungsreihenfolge** und liefert die erste Instanz, deren `Load` `true` zurückgibt; sonst `null`. Weder `fileName` noch Dateiendung fließen in die Erkennung ein — nur der Inhalt. |

Erkennungsreihenfolge (aus `ServiceCollectionExtensions.cs`, Zeilen 140–145): `Barclays_PDF_StatementFile` → `Sparkasse_PDF_StatementFile` → `ING_PDF_StatementFile` → `ING_Csv_StatementFile` → `Wuestenrot_PDF_StatementFile` → `Backup_JSON_StatementFile`.

### `BaseStatementFile`
Datei: `FinanceManager.Infrastructure/Statements/Files/BaseStatementFile.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `Load(fileName, fileBytes)` | public virtual | Speichert `fileBytes` (`ArgumentNullException` bei null) und `fileName`; gibt `true` zurück. |
| `ReadContent()` | public abstract | Abstrakt; liefert Zeilen. |

### `TextStatementFile`
Datei: `FinanceManager.Infrastructure/Statements/Files/TextStatementFile.cs` — Erweitert `BaseStatementFile`. `DetectedEncoding` (Property, Default UTF-8).

`Load`-Ablauf (Zeilen 40–139):
1. `base.Load` → `null`/leer → `false`.
2. **Binär-Heuristik:** jede `0x00`-Byte → `false` (Binärdateien wie ZIP/PDF werden hier abgelehnt — es gibt **keine** Magic-Byte-Prüfung für ZIP `PK\x03\x04`).
3. **BOM-Erkennung:** UTF-8 (`EF BB BF`), UTF-16 LE (`FF FE`), UTF-16 BE (`FE FF`) → `true` mit entsprechender `DetectedEncoding`.
4. Striktes UTF-8-Decoding (`throwOnInvalidBytes`) → `true`.
5. Legacy-Codepages `1252, 850, 28591, 437` mit Round-Trip-Prüfung (erste verlustfreie gewinnt) → `true`.
6. Permissive UTF-8-Fallback, wenn Ergebnis nicht-whitespace → `true`; sonst `false`.

`ReadContent` (Zeilen 148–169): dekodiert mit `DetectedEncoding`, splittet auf `"\r\n"`/`"\n"` (Leerzeilen bleiben erhalten).

### Spezialisierte `IStatementFile`-Implementierungen

| Klasse | Datei | Basis | Erkennung in `Load` |
|--------|-------|-------|---------------------|
| `ING_Csv_StatementFile` | `Files/ING_Csv_StatementFile.cs` (Z. 11–34) | `TextStatementFile` | Erste 10 Zeilen: eine Zeile enthält `Bank;ING`. |
| `Backup_JSON_StatementFile` | `Files/ING_Csv_StatementFile.cs` (Z. 38–72) | `TextStatementFile` | Erste Zeile als JSON mit `Type == "Backup"` und `Version >= 2`. |
| `PdfStatementFile` | `Files/PdfStatementFile.cs` | `BaseStatementFile` | `%PDF-`-Signatur in den ersten ~20 Bytes + `%%EOF` im Tail (nur Log) + Öffnen via `UglyToad.PdfPig`. `ReadContent`: Wortextraktion, Zeilen-Clustering (Top-Toleranz 3.0), spaltenweises Rohzeilen-Rendering, Feldsplit bei `MinTableColumnSpaceSize`+ Leerzeichen → Pipe-getrennte Zeilen. `ParsingMode`: `TextOnly`/`TablesOnly`/`TextAndTables`. |
| `ING_PDF_StatementFile` | `Files/ING_PDF_StatementFile.cs` | `PdfStatementFile` | Erste Zeile beginnt mit `ING-DiBa AG`; `MinTableColumnSpaceSize = 3`. |
| `Sparkasse_PDF_StatementFile` | `Files/Sparkasse_PDF_StatementFile.cs` | `PdfStatementFile` | Mind. 2 Zeilen nur aus `-`; vor erster Trennzeile eine Zeile mit Prefix `Sparkasse` (OrdinalIgnoreCase). |
| `Barclays_PDF_StatementFile` | `Files/Barclays_PDF_StatementFile.cs` | `PdfStatementFile` | Erste 10 Zeilen beginnen mit `BAWAG AG` oder `Barclays Bank Ireland PLC`; `MinTableColumnSpaceSize = 2`. |
| `Wuestenrot_PDF_StatementFile` | `Files/Wuestenrot_PDF_StatementFile.cs` | `PdfStatementFile` | Erste 10 Zeilen beginnen mit `Wüstenrot Bausparkasse AG`; `MinTableColumnSpaceSize = 2`. |

**Bestätigte Lücke:** Kein ZIP-/`IStatementFile`-Container-Typ und kein MT940-Texttyp; `TextStatementFile` lehnt Binärinhalte ab. Sparkasse-CSV würde aktuell **keinem** `IStatementFile` zugeordnet (Sparkasse-Erkennung existiert nur für PDF).

## 2. Parser (`FinanceManager.Infrastructure/Statements/Parsers/`)

### `BaseStatementFileParser`
Datei: `Parsers/BaseStatementFileParser.cs` — abstrakte Basis mit `Parse`/`ParseDetails` (Rückgabe `IReadOnlyList<StatementParseResult>?`; **`null` = Datei nicht erkannt**) und Logging-Helfern.

### `TemplateStatementFileParser`
Datei: `Parsers/TemplateStatementFileParser.cs` (736 Zeilen) — generische Engine für XML-Templates.

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `Parse(IStatementFile)` | public override | `CanParse`-Typprüfung → Templates sequenziell: Sektionen-Zustandsmaschine (`ignore`/`keyvalue`/`table`/`dynTable` via `ParseMode`), Zeilen → `StatementMovement`s; Exception in einem Template → nächstes Template; liefert ein `StatementParseResult` mit `GlobalDraftData`-Header oder `null`. |
| `ParseDetails(IStatementFile)` | public override | Delegiert an `Parse`. |
| `CanParse(IStatementFile)` | protected abstract | Typprüfung auf die passende `IStatementFile`-Klasse (`IsAssignableFrom`). |
| `ProcessFoundRecord(StatementMovement)` | protected virtual | Hook zur Nachbearbeitung eines Satzes (Default: unverändert). |
| `OnBeforeParseLine(ref string)` | protected virtual | Hook vor jeder Zeile (Zeilen-Normalisierung/State). |
| `OnTableFinished()` | protected virtual | Footer/Aggregat-Hook (Default `null`). |
| `ParseVariable(...)` | protected | Mapping Templatevariable → Feld: `BankAccountNo`→`Header.AccountNumber` (Whitespace-stripped), `PostingDate`/`ValutaDate`→`DateTime.Parse` de-DE, `SourceName`→`Counterparty` (akkumulierend), `PostingDescription`, `Description`→`Subject`, `CurrencyCode`, `Amount`→`decimal` de-DE ×`multiplier`. |
| `ParseTableRecord(string)` | protected virtual | Tabellenzeile → Felder (`field`) und Regexgruppen (`regExp`, benannte Gruppen = Variablennamen; `type='additional'` = Folgezeilen via `_RecordDelay`). `FinishRecord` setzt `IsPreview` und verwirft Leersätze. |

Template-Elemente: `<section type='ignore|keyvalue|table|dynTable' endKeyword='…' containsheader='true' fieldSeparator='…' recordLength='…' removeDuplicates='…' stopOnError='…'>`, `<key name variable mode>`, `<field name variable length multiplier>`, `<regExp pattern multiplier type maxoccur>`, `<ignore keyword>`, `<replacements><replace from to>` (Text-Normalisierung z. B. `Ueberweisung`→`Überweisung`).

### Konkrete Parser

| Klasse | Datei | Erkennung (`CanParse`) | Inhalt |
|--------|-------|------------------------|--------|
| `ING_CSV_StatementFileParser` | `Parsers/ING_CSV_StatementFileParser.cs` | `ING_Csv_StatementFile` (+ interne `InlineING_CsvStatementFile`) | 2 Templates (9-Spalten-Layout `Valuta` und 10-Spalten-Layout `Wertstellungsdatum`+`Referenz`). `Parse` splittet Sammelauszüge: Blöcke ab Zeilen `IBAN;…` → ein `StatementParseResult` je Block (privater Inline-Wrapper `InlineING_CsvStatementFile`). |
| `ING_PDF_StatementFileParser` | `Parsers/ING_PDF_StatementFileParser.cs` (450 Z.) | `ING_PDF_StatementFile` | 2 Templates (Girokonto + Sparbrief/`alter Saldo`-Layout). `Parse` ergänzt `Header.IBAN` aus `AccountNumber`, wenn dieser mit `DE` beginnt. `ParseDetails`: Regex-Extraktion von Wertpapierdaten (ISIN, Nominale, Steuern KESt/SolZ/KiSt, Provision, Buy/Sell/Dividend) → ein Movement mit `Quantity`/`TaxAmount`/`FeeAmount`; `null` wenn kein `Amount`. `OnBeforeParseLine` normalisiert `IBAN …/Kontonummer\|…`-Zeilen; `ProcessFoundRecord` bereinigt `\|` und leitet `PostingDescription` aus Präfix-Liste ab. |
| `Sparkasse_PDF_StatementFileParser` | `Parsers/Sparkasse_PDF_StatementFileParser.cs` (174 Z.) | `Sparkasse_PDF_StatementFile` | 1 Template: `keyvalue`-Sektion (`IBAN`, Separator `:`) + Tabellen-RegExp `dd.mm(.yyyy)?\|Text\|Betrag±`. `OnBeforeParseLine`: Anrede (`Herrn`/`Frau`) → `_contactName`; `per …` → `_referenceDate`. `ProcessFoundRecord`: `ClearPDFTableValue`, `CorrectDate` (jahreslose Datumsangaben an Referenzdatum), `CheckSetSelfCounterparty` („Eigenleistung"), `ExtractPostingdescriptionFromCounterparty` (12-Präfix-Liste), `IsPreview`. **Nur für PDF-Kontoauszüge — kein Bezug zu den neuen CSV/MT940/camt-Exporten.** |
| `Barclays_PDF_StatementFileParser` | `Parsers/Barclays_PDF_StatementFileParser.cs` | `Barclays_PDF_StatementFile` | 1 Template, `fieldSeparator='#None#'`, ein `regExp` für `Datum\|Valuta\|Name\|Betrag`. |
| `Wuestenrot_StatementFileParser` | `Parsers/Wuestenrot_StatementFileParser.cs` | `Wuestenrot_PDF_StatementFile` | 1 Template: `keyvalue` (`Kontonummer` always, `IBAN` onlywhenempty) + 4 `regExp` inkl. `type='additional'` für `SourceName`-Folgezeilen. |
| `Backup_JSON_StatementFileParser` | `Parsers/Backup_JSON_StatementFileParser.cs` | implizit (deserialisiert Backup-NDJSON; Fehler → `null`) | `Load`: erste Zeile = Versionsheader, Rest JSON `BackupData` (`BankAccounts`, `BankAccountLedgerEntries`, `BankAccountJournalLines`) → `Header.IBAN` aus `BankAccounts[0].IBAN`, `Description = "Backup eingelesen am …"`. `ReadData`: Movements aus LedgerEntries + JournalLines (Betrag 0 wird übersprungen), inkl. `ContactId` aus `SourceContact.UID`. `Parse`/`ParseDetails` fangen **alle** Exceptions → `null`. |
| `DoubleToleranceComparer` | `Parsers/DoubleToleranceComparer.cs` | — | `IEqualityComparer<double>` mit Toleranz; wird in `PdfStatementFile.ReadContent` instanziiert (Zeile 188), die eigentliche Zeilen-Clusterung nutzt dort jedoch den sequenziellen Näherungscheck. |

## 3. Orchestrierung

### `StatementDraftService` (`FinanceManager.Infrastructure/Statements/`)
Partial class über `StatementDraftService.cs` + `*.Classification/.BatchUpdate/.Mapping/.Preliminary/.Aggregates.cs`.

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `CreateDraftAsync(ownerUserId, originalFileName, fileBytes, ct)` | public (`StatementDraftService.cs`:471) | `statementFileFactory.Load` → alle registrierten `IStatementFileParser.Parse` → Liste aller Results mit `Movements.Any()`. Bei keinem Result → Fallback `AddStatementDetailsAsync`. Pro Result: Sortierung `BookingDate`,`Subject`; Draft-Splitting nach User-Settings (`ImportSplitMode`, `ImportMaxEntriesPerDraft`=250, `ImportMonthlySplitThreshold`, `ImportMinEntriesPerDraft`); `CreateDraftHeader` → `AddEntry` je Movement → `FinishDraftAsync` (Persistieren + `ClassifyInternalAsync`). Setzt `LastImportSplitInfo`. |
| `AddStatementDetailsAsync(...)` | public (Z. 362) | Parst via `ParseDetails`; matched `Movements.First().Subject` auf aktive `Security.Identifier`; wendet `ApplySecurityDetails` auf passende Draft-Entries an (Wertpapier-Detailpfad, Konto optional via `Header.IBAN`). |
| `CreateDraftHeader(...)` | private (Z. 1031) | `new StatementDraft(ownerUserId, fileName, Header.AccountNumber, Header.Description)`; Original-Upload als Attachment (Systemkategorie „Kontoauszüge"/„Bank statements"). **Kontozuordnung:** `Account.Iban == Header.IBAN` (Owner-gefiltert), sonst `AccountLinkedIbans`-Join. |
| `ClassifyHeader(draft, …)` | private (`Classification.cs`:508) | Sekundäre Kontozuordnung, wenn `DetectedAccountId` leer: `Iban == AccountName` → `Iban.EndsWith(AccountName)` (genau 1 Treffer) → `AccountLinkedIbans` → bei leerem `AccountName` und genau 1 Konto des Owners → Zuordnung. |
| `ClassifyInternalAsync(draft, entryId, ownerUserId, ct)` | private (`Classification.cs`:153) | Klassifikation je Draft: **Duplikaterkennung** (Z. 184–246): Referenzliste aus `Postings` (`Kind=Bank`, `AccountId=DetectedAccountId`, `BookingDate >=` ältestes Draft-Datum) und `StatementEntries` (`BookingDate >=` Schwelle, kontounabhängig); Entry wird `MarkAlreadyBooked()`, wenn `BookingDate.Date`, `Subject` (OrdinalIgnoreCase) und `Amount` matchen (bzw. `Posting.Amount==0 && OriginalAmount==entry.Amount`). Danach `ApplyAutomaticPostingType`, `TryAutoAssignContact`, ggf. `TryAutoCreateKnownContactAsync`, `TryAutoAssignSavingsPlan`, `TryAutoAssignSecurity`. |
| `CommitAsync(draftId, ownerUserId, accountId, format, ct)` | public (Z. 1428) | `CreditCard`-Konto → Exception. Legt `StatementImport` + `StatementEntry`-Zeilen an, `MarkCommitted()`, Attachments → Konto. `ImportFormat` wird übergeben, nicht ermittelt. |
| `LastImportSplitInfo` | public Property (Z. 72) | Split-Metadaten des letzten `CreateDraftAsync`-Aufrufs (scoped Service). |

**Konstruktor-Fallback** (Z. 131–138): ohne injizierte Parser-Liste wird eine Default-Liste gebaut — `ING_PDF`, `ING_CSV`, `Wuestenrot`, `Barclays_PDF`, `Backup_JSON` — **ohne** `Sparkasse_PDF_StatementFileParser` (DI-registrierte Liste enthält alle sechs).

### `MassImportOrchestrator`
Datei: `FinanceManager.Infrastructure/Statements/MassImportOrchestrator.cs` (`IMassImportOrchestrator` aus `FinanceManager.Application/Statements/IMassImportOrchestrator.cs`)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ProcessAsync(ownerUserId, request, traceId, ct)` | public (Z. 51) | Pro Upload `AnalyzeFile`; Entscheidungen (Excluded/SelectedSecurityId) anwenden; `IsDialogRequired` → ggf. `RequiresConfirmation`-Result ohne Ausführung; danach `ImportStatementAsync` (→ `IStatementDraftService.CreateDraftAsync`, alle Draft-Ids) oder `ImportSecurityPricesAsync`; Audit-Log je Datei. |
| `AnalyzeFile(upload, activeSecurities)` | private (Z. 230) | Leerer Inhalt → `Unknown` „File is empty."; `IStatementFileFactory.Load` → `null` → Wertpapier-Pfad (`ISecurityPriceImportServiceFactory.TryResolveByContent`) → `SecurityPrices` oder `Unknown` „File type could not be recognized."; erkannte Datei → **alle** Parser `Parse` versuchen, erstes Result mit Movements → `AccountStatement` + `ResolveStatementService`. |
| `ResolveStatementService(statementFileTypeName)` | private static (Z. 264) | Bankname aus dem **`IStatementFile`-Klassennamen** (nicht Parser): `Contains("Wuestenrot")`→`("wuestenrot","Wüstenrot")`, `"Sparkasse"`→`("sparkasse","Sparkasse")`, `"Barclays"`→`("barclays","Barclays")`, `"ING"`→`("ing","ING")`, `"Backup"`→`("backup","Backup")`, sonst `("statement","Statement")`. |
| `IsDialogRequired(policy, files)` | private static (Z. 342) | `AlwaysConfirm` oder irgendeine Datei `Unknown`/`!CanImport`/Security ohne Zuordnung → Prüf-Dialog „Massenimport prüfen". |
| `GuessSecurity`/`ContainsToken`/`NormalizeName` | private static | Wertpapier-Namensheuristik (nicht Statements-relevant). |

### `StatementImportQueryService`
Datei: `FinanceManager.Infrastructure/Statements/StatementImportQueryService.cs` — Read-only-Zugriff auf committed `StatementImport`/`StatementEntry`; Besitzerableitung `StatementImport.AccountId` → `Account.OwnerUserId`; `MaxTake = 200`.

## 4. DI-Registrierung

`ServiceCollectionExtensions.AddInfrastructure` (`FinanceManager.Infrastructure/ServiceCollectionExtensions.cs`):

- Zeilen 103–108 (`IStatementFileParser`, scoped, in dieser Reihenfolge): `ING_CSV_StatementFileParser`, `ING_PDF_StatementFileParser`, `Barclays_PDF_StatementFileParser`, `Sparkasse_PDF_StatementFileParser`, `Wuestenrot_StatementFileParser`, `Backup_JSON_StatementFileParser`.
- Zeilen 140–145 (`IStatementFile`, scoped — Reihenfolge = Erkennungspriorität der `StatementFileFactory`): `Barclays_PDF_StatementFile`, `Sparkasse_PDF_StatementFile`, `ING_PDF_StatementFile`, `ING_Csv_StatementFile`, `Wuestenrot_PDF_StatementFile`, `Backup_JSON_StatementFile`.
- Zeile 146: `IStatementFileFactory` → `new StatementFileFactory(sp)`; Zeilen 99–102: `IStatementDraftService`, `IStatementImportQueryService`, `IMassImportOrchestrator`, `IBudgetImpactEvaluationService`.

## 5. Upload-/Import-Stellen (`FinanceManager.Web`, `FinanceManager.Shared`)

| Stelle | Datei | Rahmenbedingungen |
|--------|-------|-------------------|
| `POST /api/statement-drafts/upload` | `Controllers/StatementDraftsController.cs`:182–209 (`UploadAsync`) | Multipart `IFormFile file`; `[RequestSizeLimit(10_000_000)]` (10 MB); **keine** Extension-/Content-Type-Prüfung — Datei wird vollständig als `byte[]` an `CreateDraftAsync` weitergereicht. |
| `POST /api/statement-drafts/mass-import` | `Controllers/StatementDraftsController.cs`:219–249 (`ProcessMassImportAsync`) | JSON `MassImportBatchRequestDto` (base64-freie Rohbytes im DTO); `[MassImportRequestSizeLimit]` setzt `MaxRequestBodySize` auf `MassImportOptions.MaxRequestBytes` (Default 150 MB); Validierung: `MaxFiles`=50, `MaxBytesPerFile`=10 MB, `MaxTotalContentBytes`=100 MB (`FinanceManager.Web/Infrastructure/MassImport/MassImportOptions.cs`, Defaults decken sich mit `appsettings.json` Z. 68–72). |
| Ribbon „Import" (Übersichtsseite) | `ViewModels/StatementDrafts/StatementDraftsListViewModel.cs`:195–236 | `InputFile` (multiple, ohne `accept`-Filter) → `OpenReadStream(10_000_000)` → `IUploadFilesViewModel.UploadFilesAsync("statementdraft", …)` → `UploadFileAsync` → `ApiClient.StatementDrafts_UploadAsync`. |
| Startseiten-Massenimport | `ViewModels/Home/HomeViewModel.cs`:283–339 (`ProcessMassImportSelectionAsync`) | `IBrowserFile.OpenReadStream(10_000_000)` → `MassImportFileUploadDto{FileId, FileName, ContentType, Content}` → `ApiClient.StatementDrafts_ProcessMassImportAsync`; Dialog „Massenimport prüfen" bei `PendingMassImport` (`Components/Pages/Home.razor`). |
| MCP-Import-Tool | `Mcp/Tools/FmStatementDraftImportTool.cs` (`MassImportAsync`, Z. 257–329) | Gleiche Batch-Logik wie `/mass-import` über `_massImportOrchestrator`; Limits aus `MassImportOptions` + `MaxFileCount`-Cap; Dateiinhalte als `contentBase64`. |

**Fazit Upload-Strecke:** Der Dateiname/Content-Type spielt bei der Erkennung **keine** Rolle — nur `fileBytes` entscheiden. Es gibt keine Extension-Whitelist: ein `.ZIP`-Upload würde unverändert in der Pipeline landen (und aktuell an der `TextStatementFile`-Binärheuristik bzw. allen Typen scheitern).

## 6. ZIP-/MT940-/camt-Bestand im Repo

- **ZIP:** `System.IO.Compression.ZipArchive` wird nur in `Infrastructure/Backups/BackupService.cs` (Backup-Erstellung Z. 131; Restore-Validierung `ValidateAndReadBackupAsync`/`ValidateEntry` Z. 366–454) und in `FinanceManager.Tests.E2E/Infrastructure/PlaywrightWebAppFixture.cs` (Update-Pakete) genutzt. Schutzlimits im `BackupService` via `BackupSecurityOptions` (Z. 873–888): `MaxUploadBytes`/`MaxCompressedZipBytes` 100 MB, `MaxUncompressedNdjsonBytes` 250 MB, `MaxZipEntries` **1**, `MaxCompressionRatio` 25, `AllowedEntryNames` `["backup.ndjson"]`, `AllowedEntryPrefixes` `["backup-"]`. **Keine** ZIP-Verarbeitung in der Statement-Pipeline.
- **MT940 / camt / ISO 20022 / SWIFT:** keine Parsing-Logik im gesamten Repo (Treffer nur in der XML-Doku des Felds `StatementImport.Format`: „CSV, MT940, etc."). Kein einschlägiges NuGet-Paket; XML-Verarbeitung nur über BCL (`System.Xml` im `TemplateStatementFileParser`, `DocumentFormat.OpenXml` für XLSX-Exporte).

## 7. Benutzerdokumentation (`Docs/help/kontoauszuege-und-import/`)

Die Hilfeseiten beschreiben die Pipeline generisch (`ablauf-technisch.md` „Formaterkennung": `IStatementFileFactory` → `IStatementFileParser` mit XML-Templates, sequenzieller Template-Fallback, `Unknown`-Markierung im Massenimport-Dialog) und nennen als konkretes Format lediglich den ING-CSV-Export mit seinen zwei Templates. Sparkasse-Formate, MT940 oder camt-Archive sind dort nicht dokumentiert.
