# Interfaces — Schritt 2 (MT940)

Einschleusspunkte der Import-Pipeline mit konkreten Fundstellen (Stand HEAD `4d55ef72`). Ergänzend zu
`Docs/projects/…/inventory/interfaces.md` (Contracts unverändert; hier nur die für MT940 berührten Stellen).

## 1. `IStatementFile` / Dateityp-Erkennung

| Fundstelle | Relevanz für MT940 |
|------------|--------------------|
| `FinanceManager.Infrastructure/Statements/Files/IStatementFile.cs` | Contract: `FileName`, `Load(fileName, fileBytes) → bool`, `ReadContent() → IEnumerable<string>`. Unverändert. |
| `FinanceManager.Infrastructure/Statements/Files/TextStatementFile.cs`:42–144 | Basisklasse des neuen Typs. `Load`: BOM-Prüfung (UTF-8 `EF BB BF` :55–60, UTF-16 LE `FF FE` :61–66, UTF-16 BE `FE FF` :67–72) **vor** NUL-Byte-Heuristik (:76–80) — Schritt-1-Änderung; striktes UTF-8 :83–95; Codepages 1252/850/28591/437 Round-Trip :100–121; permissiver UTF-8-Fallback :125–140. ASCII-MT940 geht über die strikte UTF-8-Stufe. |
| `FinanceManager.Infrastructure/Statements/Files/TextStatementFile.cs`:153–174 | `ReadContent`: Split auf `"\r\n"`/`"\n"` mit `StringSplitOptions.None` — führende Leerzeile der Belegdatei kommt als leere Zeile an, abschließendes `-` ohne EOL als letzte Zeile. |
| `FinanceManager.Infrastructure/Statements/Files/StatementFileFactory.cs`:33–41 | Iteriert `serviceProvider.GetServices<IStatementFile>()` in DI-Reihenfolge; erster `Load == true` gewinnt; sonst `null`. Weder Dateiname noch Endung relevant. |
| `FinanceManager.Infrastructure/Statements/Files/Sparkasse_Csv_StatementFile.cs`:37–46 | Vorbild: `base.Load` + Signaturprüfung auf erste nicht-leere Zeile. |
| `FinanceManager.Infrastructure/Statements/Files/ING_Csv_StatementFile.cs`:27–33, :54–71 | Fremdformat-Belege für Kollisionsfreiheit: ING braucht `Bank;ING` in den ersten 10 Zeilen; `Backup_JSON` parst erste Zeile als JSON (schlägt bei leerer erster Zeile der MT940-Datei fehl → `false`). |
| `FinanceManager.Infrastructure/Statements/Files/PdfStatementFile.cs` + `Sparkasse_PDF_StatementFile.cs` | PDF-Typen scheitern an fehlender `%PDF-`-Signatur → keine Kollision mit MT940-Text. |

## 2. `IStatementFileParser` / Parser

| Fundstelle | Relevanz für MT940 |
|------------|--------------------|
| `FinanceManager.Application/Statements/IStatementFileParser.cs`:11–54 | `StatementHeader`: `AccountNumber`, `IBAN`, `BankCode`, `AccountHolder`, `PeriodStart`, `PeriodEnd`, `Description`. Für MT940: `IBAN` = abgeleitete IBAN, `AccountNumber` = `BLZ/Kontonummer` (Rohform), `BankCode` = BLZ-Anteil möglich. |
| `FinanceManager.Application/Statements/IStatementFileParser.cs`:59–142 | `StatementMovement`: `EntryNumber`, `BookingDate`, `Amount`, `Subject`, `Counterparty`, `ValutaDate`, `PostingDescription`, `CurrencyCode`, `IsPreview`, `IsError`, `ContactId`, `Quantity`, `TaxAmount`, `FeeAmount`. MT940 nutzt: `BookingDate` (aus `MMDD`-Teil), `ValutaDate` (aus `YYMMDD`), `Amount` (`C`/`D`-Vorzeichen), `Subject` (`?20`ff.), `Counterparty` (`?32`), `PostingDescription` (`?00`), `CurrencyCode` (aus `:60F:`/`EUR`), `EntryNumber` (fortlaufend). |
| `FinanceManager.Application/Statements/IStatementFileParser.cs`:147–169 | `StatementParseResult(header, movements)` — ein Result je Datei für MT940. |
| `FinanceManager.Infrastructure/Statements/Parsers/BaseStatementFileParser.cs`:34–41 | Abstrakte `Parse`/`ParseDetails` → `IReadOnlyList<StatementParseResult>?`; `null` = nicht erkannt. Logging-Helfer `LogWarning`/`LogError`/`LogInformation`/`LogDebug` :49–86. |
| `FinanceManager.Infrastructure/Statements/Parsers/Sparkasse_CSV_StatementFileParser.cs`:42–66 | Vorbild: Typcheck `is not Sparkasse_Csv_StatementFile → null`; try/catch → `null`; `ParseDetails` delegiert an `Parse`. Für MT940 analog mit `is not Sparkasse_MT940_StatementFile`. |
| `FinanceManager.Infrastructure/Statements/Parsers/TemplateStatementFileParser.cs` | **Nicht** als Basis geeignet — zeilenbasierte `keyvalue`/`table`-Engine kann keine multiline-`:86:`-Unterfelder. |
| `FinanceManager.Infrastructure/Statements/Parsers/ING_CSV_StatementFileParser.cs` | Referenz für Mehr-Result-Splitting je Konto (`Sammelauszug`) — für MT940 nur relevant, falls `:25:` je Block abweicht (Planungsentscheidung). |
| `FinanceManager.Infrastructure/Statements/Parsers/Backup_JSON_StatementFileParser.cs` | Referenz „nicht-template"-Parser; fängt alle Exceptions → `null`. |

## 3. Orchestrierung / DI

| Fundstelle | Relevanz für MT940 |
|------------|--------------------|
| `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs`:103–109 | `IStatementFileParser`-Registrierung (Reihenfolge): ING_CSV :103, ING_PDF :104, Barclays_PDF :105, Sparkasse_PDF :106, Wuestenrot :107, Backup_JSON :108, **Sparkasse_CSV :109** → MT940-Parser appended (neue Zeile nach :109). |
| `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs`:141–148 | `IStatementFile`-Registrierung: Barclays_PDF :141, Sparkasse_PDF :142, ING_PDF :143, ING_Csv :144, Wuestenrot_PDF :145, Backup_JSON :146, **Sparkasse_Csv :147** → MT940-Typ appended (neue Zeile nach :147). `IStatementFileFactory` :148. |
| `FinanceManager.Infrastructure/Statements/StatementDraftService.cs`:109–142 | Konstruktor: `IEnumerable<IStatementFileParser>? readers` optional; Fallback-Liste :133–141 = ING_PDF, ING_CSV, Wuestenrot, Barclays_PDF, Backup_JSON, **Sparkasse_CSV :140** (nach Schritt 1; weiterhin ohne `Sparkasse_PDF`) → MT940-Parser zusätzlich appenden. |
| `FinanceManager.Infrastructure/Statements/StatementDraftService.cs`:472–649 | `CreateDraftAsync`: `statementFileFactory.Load` :475; Parser-Schleife :476–481 (alle Parser, `SelectMany`, `Movements.Any()`); Fallback `AddStatementDetailsAsync` :485 (ParseDetails/Wertpapierpfad); Sortierung `BookingDate`,`Subject` :525–528; Splitting nach `ImportSplitMode` :533–599; `CreateDraftHeader` :614; `AddEntry`-Mapping :624–639 (Movement → DraftEntry: `Subject ?? ""`, `contact?.Name ?? Counterparty`, `ValutaDate`, `CurrencyCode`, `PostingDescription`, `IsPreview`). |
| `FinanceManager.Infrastructure/Statements/StatementDraftService.cs`:1032–1080 | `CreateDraftHeader`: `new StatementDraft(ownerUserId, fileName, Header.AccountNumber, Header.Description)` :1034; Kontozuordnung `Account.Iban == Header.IBAN` :1054–1061, `AccountLinkedIbans`-Join :1064–1075. |
| `FinanceManager.Infrastructure/Statements/StatementDraftService.Classification.cs`:153–246 | `ClassifyInternalAsync`: Duplikat-Referenzliste aus `Postings` (`Kind=Bank`, `AccountId=DetectedAccountId`, `BookingDate >=` ältestes Draft-Datum) :196–202 und `StatementEntries` (kontounabhängig) :205–210; Match-Kriterium :239–244 → `MarkAlreadyBooked()`. |
| `FinanceManager.Infrastructure/Statements/StatementDraftService.Classification.cs`:508–556 | `ClassifyHeader`-Fallback: `Iban == AccountName` :513, `Iban.EndsWith(AccountName)` genau-1-Treffer :518–523, `AccountLinkedIbans` :531–544, Ein-Konto-Fallback :546–556. |
| `FinanceManager.Infrastructure/Statements/StatementDraftService.cs`:1429–1475 | `CommitAsync`: `StatementImport(accountId, format, OriginalFileName)` :1445 + `StatementEntry`-Zeilen :1451–1462; `CreditCard`-Konto → `InvalidOperationException` :1437–1443. |
| `FinanceManager.Infrastructure/Statements/MassImportOrchestrator.cs`:34–49 | Konstruktor: `IEnumerable<StatementParser>` (using-Alias :9 für `IStatementFileParser`) — DI liefert alle registrierten Parser. |
| `FinanceManager.Infrastructure/Statements/MassImportOrchestrator.cs`:230–262 | `AnalyzeFile`: leerer Inhalt → `Unknown` :232–235; `IStatementFileFactory.Load` :237; bei erkannter Datei alle Parser → erstes Result mit `Movements.Any()` :240–250 → `AccountStatement` + `ResolveStatementService`; sonst Wertpapier-Fallback :253–261 → `SecurityPrices`/`Unknown`. |
| `FinanceManager.Infrastructure/Statements/MassImportOrchestrator.cs`:264–292 | `ResolveStatementService`: `Contains("Sparkasse")` → `("sparkasse", "Sparkasse")` :271–274 — Klassenname des **`IStatementFile`-Typs** (nicht des Parsers). |

## 4. Upload-/Commit-Strecken

| Fundstelle | Relevanz für MT940 |
|------------|--------------------|
| `FinanceManager.Web/Controllers/StatementDraftsController.cs`:182–209 | `POST /api/statement-drafts/upload`: `IFormFile` → `byte[]` → `CreateDraftAsync`; Limit 10 MB; keine Extension-/Content-Type-Prüfung (`.TXT` passt durch). |
| `FinanceManager.Web/Controllers/StatementDraftsController.cs`:219–249 | `POST /api/statement-drafts/mass-import`: `MassImportBatchRequestDto` → `IMassImportOrchestrator.ProcessAsync`; Limits 50 Dateien / 10 MB je Datei / 100 MB gesamt. |
| `FinanceManager.Web/Controllers/StatementDraftsController.cs`:549–555 | `POST /api/statement-drafts/{id}/commit`: `StatementDraftCommitRequest` (enthält `Format`) → `IStatementDraftService.CommitAsync`. |
| `FinanceManager.Web/Controllers/StatementDraftsController.cs`:915–955 | `POST /api/statement-drafts/{id}/book` (UI-„Buchen") → `BookAsync` — ohne `ImportFormat`, erzeugt keine `StatementImport`. |
| `FinanceManager.Shared/Dtos/Statements/StatementDraftCommitRequest.cs`:9 | `record StatementDraftCommitRequest(Guid AccountId, ImportFormat Format)`. |
| `FinanceManager.Shared/Dtos/Statements/ImportFormat.cs`:6–15 | Enum `Csv=0, Pdf=1, Backup=2, Reversal=3` → `Mt940` appended (`= 4`); `StatementImport.Format` persistiert EF-seitig implizit als `int` (`AppDbContext.cs`:547–551 kein `HasConversion`) → Anhängen am Ende ist zwingend (kein Umordnen/Umnumerieren). |
| `FinanceManager.Shared/Dtos/Statements/StatementImportQueryDtos.cs`:23 | `StatementImportListItemDto(..., ImportFormat Format, ...)` — Format wird im Import-Verlauf exponiert (API), aber nirgends lokalisiert gerendert (resx-Befund siehe inventory.md). |
| `FinanceManager.Web/Mcp/Tools/FmStatementDraftBookTool.cs`:96, :217–262 | MCP-Commit-Modus: `importFormat` (optional mit `accountId`); `Enum.TryParse<ImportFormat>(ignoreCase)` :221 → `Mt940` automatisch akzeptiert; Fehlertext baut Liste via `Enum.GetNames` :224. |
| `FinanceManager.Web/Mcp/Tools/FmStatementDraftPrepareBookingTool.cs`:360–365 | `applyHint.requiredArguments = { draftId, accountId, importFormat, forceWarnings }` — verweist nur auf den Argumentnamen, keine Werteliste. |
| `FinanceManager.Web/Mcp/Tools/FmStatementDraftImportTool.cs` (`MassImportAsync` ~:257–329) | MCP-Massenimport über `_massImportOrchestrator` — profitiert automatisch von DI-Registrierung. |
| `FinanceManager.Web/Components/Pages/Home.razor`:99–100 | Massenimport-Prüf-Dialog rendert `file.ServiceDisplayName` direkt (kein resx) → „Sparkasse" erscheint automatisch. |
| `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftsListViewModel.cs`:195–236 | Ribbon „Import" (Übersicht) → `UploadFilesAsync("statementdraft", …)` → `/upload`; `OpenReadStream(10_000_000)`, kein `accept`-Filter → `.TXT` funktioniert. |
| `FinanceManager.Web/ViewModels/Home/HomeViewModel.cs`:283–339 | Startseiten-Massenimport → `ProcessMassImportSelectionAsync` → `/mass-import`. |

## 5. Betroffene Domain-Typen (read-only für diesen Schritt)

| Fundstelle | Relevanz |
|------------|----------|
| `FinanceManager.Domain/Statements/StatementDraft.cs`:149–176 | `AddEntry(bookingDate, amount, subject, recipientName, valutaDate, currencyCode, bookingDescription, isAnnounced, isCostNeutral)` — Ziel der Movement-Migration. |
| `FinanceManager.Domain/Statements/StatementDraft.cs`:289–315 | `StatementDraftEntry`-Ctor: `CurrencyCode` default `"EUR"` :310 — MT940 `:60F:`-Währung kann als `CurrencyCode` durchgereicht werden, sonst greift der Default. |
| `FinanceManager.Domain/Statements/StatementDraft.cs`:68 | `StatementDraft.AccountName` = `Header.AccountNumber` — Treibstoff des `ClassifyHeader`-Fallbacks. |
| `FinanceManager.Domain/Statements/StatementEntry.cs`:29, :49–119 | Committed-Entry: `BookingDate`, `ValutaDate`, `Amount`, `Subject`, `RawHash`, `RecipientName`, `CurrencyCode`, `BookingDescription`, `IsAnnounced`, `IsCostNeutral`. |
| `FinanceManager.Domain/Statements/StatementImport.cs`:21, :39, :72–90 | `Format` (ImportFormat) — Commit-Marke + Backup-DTO. |
| `FinanceManager.Shared/Dtos/Statements/MassImportDtos.cs`:24–39 | `MassImportFileType`: `Unknown=0`, `AccountStatement=1`, `SecurityPrices=2` — MT940 landet in `AccountStatement`. |
| `FinanceManager.Shared/Dtos/Statements/StatementDraftEntryStatus.cs` | Enthält u. a. `AlreadyBooked` — Zielstatus der Duplikaterkennung. |
| `FinanceManager.Shared/Dtos/Statements/ImportSplitMode.cs`:6–14 | `FixedSize=0`, `Monthly=1`, `MonthlyOrFixed=2` (User-Default `MonthlyOrFixed`, `User.cs`:27/53/71/90). |
