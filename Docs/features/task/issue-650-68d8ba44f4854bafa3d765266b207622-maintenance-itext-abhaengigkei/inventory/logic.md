# Logik

## `SetupImportService`

Datei: `FinanceManager.Infrastructure/Setup/SetupImportService.cs`

Die Klasse liegt im globalen Namespace, ist `public sealed` und implementiert `ISetupImportService`. Sie importiert NDJSON-Backups der Version 3, remappt alte Backup-IDs auf neu erzeugte Entitäten und meldet Fortschritt über ein eigenes Event.

| Methode / Member | Sichtbarkeit | Zeile | Kurzbeschreibung |
|---|---|---:|---|
| `SetupImportService(...)` | `public` | 46 | Konstruktor mit `AppDbContext`, `IStatementDraftService`, `IPostingAggregateService`, `ILogger<SetupImportService>` und optionalem `IAttachmentService`; ohne Attachment-Service wird die interne No-op-Implementierung verwendet. |
| `ProgressChanged` | `public event` | 162 | Fortschrittsereignis vom Typ `EventHandler<ImportProgress>?`. |
| `ImportAsync(Guid, Stream, bool, CancellationToken)` | `public async` | 175 | Liest die erste NDJSON-Zeile als Backup-Metadaten, akzeptiert nur `Type == "Backup"` und `Version >= 2` und ruft für Version 3 `ImportVersion3` auf. |
| `ImportVersion3(string, Guid, bool, CancellationToken)` | `private async` | 196 | Vollständiger Backup-Import: optional vorheriges Leeren der Benutzerdaten, danach sektionenweises Deserialisieren und Neuanlegen der Entitäten mit ID-Remapping; schließt mit Aggregat-Neuaufbau über `IPostingAggregateService.RebuildForUserAsync`. |
| `RemapCsvIds(string?, IReadOnlyDictionary<Guid, Guid>)` | `private static` | 1586 | Mappt kommagetrennte alte IDs auf neue IDs, verwirft nicht mappbare IDs und dedupliziert das Ergebnis. |
| `GetPeriodStart(DateTime, AggregatePeriod)` | `private static` | 1598 | Bestimmt den Periodenbeginn für Monat, Quartal, Halbjahr oder Jahr. |
| `RebuildAggregatesForUserAsync(Guid, CancellationToken)` | `private async` | 1611 | Ältere/lokale Aggregat-Neuaufbau-Implementierung; im aktuellen Rumpf der Datei wird sie nicht aufgerufen. |
| `BackupMeta` | `private sealed class` | 1708 | Hilfs-DTO für die erste NDJSON-Zeile mit `Type` und `Version`. |

Abonnierte Events: keine in `SetupImportService`.

Publizierte Events: `ProgressChanged`; die Invoke-Aufrufe verteilen sich über den Importablauf, beginnend in Zeile 211. `BackupService.ApplyAsync` abonniert das Event in `FinanceManager.Infrastructure/Backups/BackupService.cs:333-336` und leitet die Fortschrittswerte an den eigenen `progressCallback` weiter.

Aufrufer und Einbindung:

- `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs:115` registriert `ISetupImportService` scoped auf `SetupImportService`.
- `FinanceManager.Infrastructure/Setup/AutoInitializationService.cs:147-164` verwendet `ISetupImportService.ImportAsync` beim `backup-import` aus dem `init`-Verzeichnis.
- `FinanceManager.Infrastructure/Backups/BackupService.cs:323-340` erzeugt für den Restore manuell eine Instanz und ruft `ImportAsync(..., replaceExisting: true, ...)`.

### iText-Bezug

- Zeile 16 enthält `using iText.StyledXmlParser.Jsoup.Nodes;`.
- Im Dateirumpf wurde kein expliziter `iText.*`-Bezeichner gefunden.
- Zusätzlich wurden alle öffentlich dokumentierten Typnamen aus `iText.StyledXmlParser.Jsoup.Nodes` der installierten Version 9.8.1.1 geprüft (`Attribute`, `Attributes`, `CDataNode`, `Comment`, `DataNode`, `Document`, `DocumentType`, `Element`, `Entities`, `EntitiesData`, `FormElement`, `Node`, `NodeUtils`, `OutputSettings`, `PseudoTextElement`, `Syntax`, `TextNode`, `XmlDeclaration`). Kein einziger dieser Typnamen kommt als eigenständiges Token in `SetupImportService.cs` vor.
- Es gibt daher im Ausgangstand keine erkennbare fachliche Verwendung eines iText-Typs in dieser Klasse; die using-Direktive selbst ist die einzige echte iText-Referenz im C#-Produktivcode.

## `PdfStatementFile` als vorhandene PDF-Verarbeitung ohne iText

Datei: `FinanceManager.Infrastructure/Statements/Files/PdfStatementFile.cs`

| Methode / Member | Sichtbarkeit | Zeile | Kurzbeschreibung |
|---|---|---:|---|
| `PdfStatementFile(ILogger)` | `public` | 22 | Konstruktor der PDF-Statement-Datei. |
| `LineParsingMode` | `public enum` | 32 | Modi `TextOnly`, `TablesOnly`, `TextAndTables`. |
| `ParsingMode` | `public` Property | 53 | Steuert die Zeilen-/Tabelleninterpretation. |
| `MinTableColumnSpaceSize` | `public` Property | 57 | Mindestanzahl zusammenhängender Leerzeichen zur Spaltenerkennung. |
| `Load(string, byte[])` | `public override` | 69 | Validiert PDF-Signatur/EOF und öffnet die Datei zur Strukturprüfung mit `UglyToad.PdfPig.PdfDocument.Open` (Zeilen 132–145). |
| `ReadContent()` | `public override` | 157 | Extrahiert Text- und Tabellenzeilen aus PDF-Seiten mit PdfPig-Wortgeometrie. |
| `GetRawLine(...)` | `private static` | 322 | Rekonstruiert positionsabhängige Rohzeilen aus PdfPig-`Word`-Objekten. |

Diese Klasse ist die bestehende produktive PDF-Lese-/Validierungslogik und verwendet PdfPig, nicht iText.

## `HelpContentRenderer` und der lexikalische `IText`-Treffer

Datei: `FinanceManager.Web/Services/Help/HelpContentRenderer.cs`

`HelpContentRenderer` nutzt AngleSharp (`using AngleSharp.Dom;` Zeile 2, `using AngleSharp.Html.Parser;` Zeile 3). In `RenderSanitizedNode` (Zeilen 85–93) wird das AngleSharp-Interface `IText` in einem Pattern-Matching-Ast verwendet. Das ist kein Bezug zum iText-Paket, aber ein case-insensitiver Suchtreffer auf den Begriff `IText`.