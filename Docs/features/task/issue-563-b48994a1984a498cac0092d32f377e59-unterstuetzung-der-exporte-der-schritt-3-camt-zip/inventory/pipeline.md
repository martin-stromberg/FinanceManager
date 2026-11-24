# Pipeline — Bestandsaufnahme Schritt 3 (camt-ZIP)

Detaillierter Befund der Verarbeitungsstrecke für diesen Schritt: Vertrag, Upload-Pfad, Erkennung, Orchestrierung, Registrierungspunkte.

## 1. `IStatementFile`-Vertrag — was bekommt der Dateityp?

`FinanceManager.Infrastructure/Statements/Files/IStatementFile.cs:9–29`:

```csharp
public interface IStatementFile
{
    string FileName { get; }
    bool Load(string fileName, byte[] fileBytes);      // synchron! byte[] Rohbytes
    IEnumerable<string> ReadContent();                 // Textzeilen-Kontrakt
}
```

- **`Load` ist synchron `bool`** — anders als im Aufgabenbrief skizziert (`Task<bool>`); kein `Stream`, kein `ContentType`, kein `CancellationToken`. Die Datei kommt als **vollständiges `byte[]`** an — ZIP-Bytes unverändert.
- **`ReadContent()` liefert `IEnumerable<string>`** — der Vertrag ist zeilenbasiert. Für einen ZIP-Container ist die Semantik eine Design-Entscheidung (z. B. XML-Text der Einträge oder typspezifischer Zugriff; alle Parser prüfen den konkreten Typ und würden `ReadContent` des camt-Typs nie generisch lesen).
- `BaseStatementFile` (`Files/BaseStatementFile.cs:41–53`): speichert `FileBytes`/`FileName`, `Load` virtual → `true`, `ReadContent` abstrakt. `PdfStatementFile` zeigt das Muster für Binärtypen: `base.Load` + Signaturprüfung (`%PDF-`, `PdfStatementFile.cs:69–80` ff.).

### Warum Text binär ablehnt (unverändert lassen!)

`TextStatementFile.Load` (`Files/TextStatementFile.cs:42–144`):
1. `base.Load` → null/leer → `false`.
2. BOM-Checks zuerst (UTF-8 `EF BB BF`, UTF-16 LE `FF FE`, BE `FE FF`) — Z. 55–72.
3. **NUL-Byte-Heuristik (Z. 76–80):** irgendein `0x00` → `false`. ZIP-Local-Header `PK\x03\x04` enthält zwingend Null-Bytes (Version-Flag-Felder, CRC) → jedes ZIP scheitert hier.
4. Striktes UTF-8 → Legacy-Codepages (1252/850/28591/437, Round-Trip) → permissiver UTF-8-Fallback.

→ Der camt-Typ erbt von `BaseStatementFile` (Binärmuster `PdfStatementFile`), **nicht** von `TextStatementFile`. An `TextStatementFile` wird nichts geändert (Requirement + Schrittplan).

## 2. Fabrik und Erkennungsreihenfolge

`StatementFileFactory.Load` (`Files/StatementFileFactory.cs:33–41`): iteriert `serviceProvider.GetServices<IStatementFile>()` in **DI-Registrierungsreihenfolge**; erster `Load == true` gewinnt; sonst `null`. `fileName`/Endung fließen **nicht** ein — nur der Inhalt.

**Aktuelle Registrierung** (`ServiceCollectionExtensions.cs:142–150`, appended-Historie sichtbar):

| Pos. | Typ | Erkennung |
|------|-----|-----------|
| 1 | `Barclays_PDF_StatementFile` | `%PDF` + `BAWAG AG`/`Barclays Bank Ireland PLC` |
| 2 | `Sparkasse_PDF_StatementFile` | `%PDF` + `Sparkasse`-Prefix + Trennlinien |
| 3 | `ING_PDF_StatementFile` | `%PDF` + `ING-DiBa AG` |
| 4 | `ING_Csv_StatementFile` | Text + `Bank;ING` in ersten 10 Zeilen |
| 5 | `Wuestenrot_PDF_StatementFile` | `%PDF` + `Wüstenrot Bausparkasse AG` |
| 6 | `Backup_JSON_StatementFile` | Text + erste Zeile JSON `Type=="Backup" && Version>=2` (`ING_Csv_StatementFile.cs:38–72`) |
| 7 | `Sparkasse_Csv_StatementFile` (Schritt 1) | Text + vollquotierte Header-Zeile mit `RequiredHeaderNames` (`SparkasseCsvFormat.cs:17–34`) |
| 8 | `Sparkasse_MT940_StatementFile` (Schritt 2) | Text + `:20:`-Signatur (`SparkasseMt940Format.HasMt940Signature`, Z. 101–145) |

→ Position 9 für den camt-Typ ist appended-konform. Kollisionen in Richtung „Bestand claimt camt-ZIP": unmöglich — alle Text-Typen verwerfen Binärinhalte per NUL-Heuristik, alle PDF-Typen verlangen `%PDF-`. Gegenrichtung (camt-Typ claimt Fremdes): nur abhängig von der eigenen Prüftiefe (PK + Namespace — siehe security.md).

## 3. Upload-Pfad — kommen `.ZIP`/`application/zip` durch?

**Ja — verifiziert ohne Filter an allen Stellen:**

| Strecke | Fundstelle | Prüfungen |
|---------|-----------|-----------|
| `POST /api/statement-drafts/upload` | `FinanceManager.Web/Controllers/StatementDraftsController.cs:182–209` | `IFormFile`, `[RequestSizeLimit(10_000_000)]`; `file.Length==0` → 400; sonst `CopyToAsync` → `byte[]` → `CreateDraftAsync`. **Keine** Extension-/ContentType-Prüfung. |
| `POST /api/statement-drafts/mass-import` | `StatementDraftsController.cs:219–249` | `MassImportBatchRequestDto` mit `byte[] Content`; `[MassImportRequestSizeLimit]` (Body ≤150 MB); `MaxFiles`=50, `MaxBytesPerFile`=10 MB, `MaxTotalContentBytes`=100 MB (`FinanceManager.Web/Infrastructure/MassImport/MassImportOptions.cs:8–26`). |
| Ribbon „Import" (Entwurfsliste) | `ViewModels/StatementDrafts/StatementDraftsListViewModel.cs:204–236` | `InputFile.GetMultipleFiles()` — **kein `accept`-Attribut**; `OpenReadStream(10_000_000)` je Datei. |
| Startseiten-Massenimport | `ViewModels/Home/HomeViewModel.cs:257–267, 283–331` | `IBrowserFile.OpenReadStream(10_000_000)`; `MassImportFileUploadDto{FileId, FileName, ContentType, Content}` — `ContentType` wird nur mitgesendet (`MassImportDtos.cs:97–107`), nie gefiltert; in `MassImportOrchestrator.AnalyzeFile` (Z. 253) geht er nur in den `SecurityPriceImportContext`. |
| MCP-Import | `Mcp/Tools/FmStatementDraftImportTool.cs` (`MassImportAsync`) | gleiche Batch-Logik, `contentBase64`; Limits aus `MassImportOptions`. |

`accept`-Attribute existieren nur bei `AttachmentsPanel.razor:37` und `SecurityPriceImportPanel.razor:12` (`.csv,text/csv`) — unbeteiligt.

**Konsequenz:** ZIP-Bytes kommen unverändert beim `IStatementFile` an; die 10-MB-Decke je Datei wirkt bereits vor dem camt-spezifischen Limit. `OpenReadStream(10_000_000)` schlägt bei >10 MB clientseitig fehl.

## 4. Parser-Schicht und Orchestrierung

- `IStatementFileParser` (`Parsers/IStatementFileParser.cs`): `Parse`/`ParseDetails(IStatementFile)` → `IReadOnlyList<StatementParseResult>?`; **`null` = nicht erkannt** (Contract-Kommentar). `BaseStatementFileParser` liefert Logging-Helfer (`Parsers/BaseStatementFileParser.cs`).
- `StatementDraftService.CreateDraftAsync` (`StatementDraftService.cs:473–487`): `factory.Load` → `.Select(reader => reader.Parse(statementFile))` → `.Where(results is not null)` → `SelectMany` → `.Where(Movements.Any())`. Mehrere Parser dürfen theoretisch liefern — faktisch claimt der Typ-Check exakt einen. Danach Sortierung `BookingDate`,`Subject` (Z. 526–529), Draft-Splitting via User-Settings, `CreateDraftHeader` (Z. 1031 ff.: `Header.IBAN` → `Account.Iban`/`AccountLinkedIbans`-Join, Owner-gefiltert), `AddEntry` je Movement (Z. 630–639).
- **Duplikaterkennung** (`StatementDraftService.Classification.cs:184–246`): `MarkAlreadyBooked`, wenn `BookingDate.Date` + `Subject` (`OrdinalIgnoreCase`) + `Amount` gegen gebuchte `StatementEntries`/`Postings` matchen. Subject-Determinismus ist funktionale Voraussetzung.
- **Detail-Fallback** (`StatementDraftService.cs:364–379`): `AddStatementDetailsAsync` — lädt die Datei **erneut** via Factory und probiert `ParseDetails`; nur Wertpapier-Nachreichung (Subject ⊇ `Security.Identifier`). Läuft nur, wenn `Parse` kein Result mit Movements lieferte; ein camt-Typ braucht dort nichts Besonderes (`ParseDetails`→`Parse`-Delegation wie Schritt 1/2).
- `MassImportOrchestrator.AnalyzeFile` (`MassImportOrchestrator.cs:230–262`): leer → `Unknown`; `factory.Load`→`null` oder kein Parser-Result → `TryResolveByContent` (Security-Preis-Pfad) → `SecurityPrices`/`Unknown`. `ResolveStatementService` (Z. 264–292) leitet den Banknamen aus dem **`IStatementFile`-Klassennamen** ab: `Contains("Sparkasse")` → `("sparkasse","Sparkasse")` — Namenskonvention `Sparkasse_…_StatementFile` erzeugt den geforderten Anzeigenamen ohne Codeänderung.
- Security-Price-Fallback kann kein ZIP claimen: `IngSecurityPriceImportService.TryInspectContent` (Z. 71–77, 99–139) parst CSV und verlangt Zeile 2 `Zeit;<Name>`.

## 5. Einschleusspunkte (aktuelle Zeilen, Stand nach Schritt 2)

`ServiceCollectionExtensions.AddInfrastructure` (`FinanceManager.Infrastructure/ServiceCollectionExtensions.cs`):

- **Parser** (scoped, Reihenfolge = Versuchskaskade in `CreateDraftAsync`/`AnalyzeFile`): Z. 103 `ING_CSV`, 104 `ING_PDF`, 105 `Barclays_PDF`, 106 `Sparkasse_PDF`, 107 `Wuestenrot`, 108 `Backup_JSON`, **109 `Sparkasse_CSV`, 110 `Sparkasse_MT940`** → camt-Parser append an Z. 111.
- **Dateitypen** (scoped, Reihenfolge = `StatementFileFactory`-Priorität): Z. 142–148 Bestand, **148 `Sparkasse_Csv`, 149 `Sparkasse_MT940`** → camt-Typ append an Z. 150 vor `IStatementFileFactory` (Z. 150).
- **Konstruktor-Fallbackliste** `StatementDraftService` (`StatementDraftService.cs:133–142`): wenn `readers` null/leer, wird eine Default-Liste gebaut — enthält seit Schritt 2 `Sparkasse_CSV_` (Z. 140) und `Sparkasse_MT940_StatementFileParser` (Z. 141); **nicht** `Sparkasse_PDF_StatementFileParser`. camt-Parser hier analog ergänzen (Konsistenz, betrifft nur direkt instanziierte Services/Tests).

## 6. Datenmodell und Mapping-Ziele

`FinanceManager.Application/Statements/IStatementFileParser.cs`:

| Typ | Felder (relevant) | Zeilen |
|-----|-------------------|--------|
| `StatementHeader` | `AccountNumber`, `IBAN?`, `BankCode?`, `AccountHolder?`, `PeriodStart?`, `PeriodEnd?`, `Description` | 11–54 |
| `StatementMovement` | `EntryNumber`, `BookingDate`, `Amount` (decimal), `Subject?`, `Counterparty?`, `ValutaDate`, `PostingDescription?`, `CurrencyCode?`, `IsPreview`, `IsError`, `ContactId`, `Quantity?`, `TaxAmount?`, `FeeAmount?` | 59–142 |
| `StatementParseResult` | `Header`, `Movements` (`IReadOnlyCollection`) | 147–169 |

**Kein Feld für Gegenpartei-IBAN/BIC** — MT940 liest `?30`/`?31` ohne Mapping (Kommentar `SparkasseMt940Format.cs:355–359`: „the draft model has no counterparty account fields"); `AddEntry` (`StatementDraftService.cs:630–639`) mapt `Counterparty`→`RecipientName`.

`Parse` liefert `IReadOnlyList<StatementParseResult>` — **Mehr-Ergebnisse je Datei sind etabliert** (ING-Sammelauszug je `IBAN;`-Block, Schritt-1-CSV je `Auftragskonto`); camt gruppiert analog je `Rpt/Acct/Id/IBAN`.

## 7. Enum-Pfad

- `FinanceManager.Shared/Dtos/Statements/ImportFormat.cs`: `Csv=0`, `Pdf=1`, `Backup=2`, `Reversal=3`, `Mt940=4` → **`Camt=5` appended** (kein Renumbersing nötig).
- `FinanceManager.Tests/Common/EnumCoverageTests.cs:243–249` `ImportFormat_Values` — `nameof(…Camt)` ergänzen (Test schlägt sonst fehl; `AGENT.md`-Pflicht).
- resx **nicht nötig** (verifiziert): kein `*.resx` unter `FinanceManager.Web/Resources/` enthält `ImportFormat`-/`Mt940`-Texte; das Enum wird nirgends lokalisiert gerendert — Befund aus Schritt 2 bestätigt.
- Aufrufer: `StatementDraftCommitRequest.Format` (`FinanceManager.Shared/Dtos/Statements/StatementDraftCommitRequest.cs`) und MCP `importFormat` (`FmStatementDraftBookTool.cs:96, 218–224` → `Enum.TryParse` — `Camt` automatisch akzeptiert; Fehlertext listet `Enum.GetNames` dynamisch). Keine automatische Formatableitung.
</content>
