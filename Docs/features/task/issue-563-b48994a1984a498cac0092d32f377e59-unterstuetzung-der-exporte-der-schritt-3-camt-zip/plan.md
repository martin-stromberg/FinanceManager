# Umsetzungsplan — Schritt 3: Import der camt.052-Archive (XML in ZIP, v2 und v8)

Stand: Branch `task/issue-563-b48994a1984a498cac0092d32f377e59-unterstuetzung-der-exporte-der-schritt-3-camt-zip`, nach Schritt 2 (Commit `c32f728d` ff.).
Grundlagen: [requirement.md](requirement.md), [inventory.md](inventory.md) mit `inventory/pipeline.md`, `inventory/camt-evidence.md`, `inventory/security.md`, `inventory/tests.md`, Projektplan Schritt 3 (`Docs/projects/task/issue-563-…-unterstuetzung-der-exporte-der/project-plan.md`).

## 1. Ziel

Das camt.052-Exportarchiv der Sparkasse (ZIP, je Buchungstag eine XML-Datei `JJJJ.MM.TT.xml` mit einem `BkToCstmrAcctRpt`-Report, Namespaces `camt.052.001.02` und `camt.052.001.08`) wird unverändert über die bestehende Import-Pipeline hochgeladen und erzeugt je enthaltener Konto-IBAN einen `StatementDraft` mit allen gebuchten Umsätzen (`<Sts>` = `BOOK`). Erkennung ist generisch über ZIP-Signatur + camt-Namespace (keine BIC-/BLZ-/Institutsbindung); Schutzlimits analog `BackupService` sichern das Entpacken ab; `ImportFormat` erhält `Camt = 5`; im Massenimport erscheint die Bank als „Sparkasse". Keine Änderung an Bestandslogik (Klassifikation, Duplikaterkennung, Buchung, Draft-Modell, Upload-UI, `TextStatementFile`, `BackupService`).

## 2. Betroffene Dateien

### Neu

| Datei | Inhalt |
|-------|--------|
| `FinanceManager.Infrastructure/Statements/Files/Sparkasse_Camt_StatementFile.cs` | `IStatementFile` für camt-ZIP-Archive; `BaseStatementFile`-Ableitung (Binärmuster `PdfStatementFile`, **nicht** `TextStatementFile`). `Load` = PK-Gate → `SparkasseCamtFormat.TryExtractEntries` (Metadaten-Validierung + bounded Extraction) → ≥1 Eintrag mit `SparkasseCamtFormat.IsCamtDocument` → `true`, Einträge in `XmlEntries` cachen. `ReadContent()` liefert je Eintrag den XML-Text (Semantik §4.2). |
| `FinanceManager.Infrastructure/Statements/Files/SparkasseCamtFormat.cs` | `internal static` Format-Helper (Muster `SparkasseMt940Format`): Limit-Konstanten, ZIP-Metadaten-Validierung, bounded Entry-Extraction, camt-Namespace-Erkennung (`IsCamtDocument`), gehärtete `XmlReaderSettings`, XML-Feldextraktion (`TryParseReport`, `CamtReport`/`CamtEntry`-Records). Enthält `internal sealed record CamtArchiveEntry(string Name, byte[] Content)` als Datenkanal Dateityp → Parser. |
| `FinanceManager.Infrastructure/Statements/Parsers/Sparkasse_Camt_StatementFileParser.cs` | `BaseStatementFileParser`-Ableitung; Typcheck `is not Sparkasse_Camt_StatementFile → null`; iteriert `XmlEntries`, parst je Eintrag per `XDocument` über gehärtetem `XmlReader`, sammelt `BOOK`-Movements, gruppiert je Konto-Kennung, liefert `List<StatementParseResult>`; `ParseDetails` → `Parse`. |

### Geändert

| Datei | Fundstelle | Änderung |
|-------|-----------|----------|
| `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs` | nach Z. 110 (`Sparkasse_MT940_StatementFileParser`) | `services.AddScoped<IStatementFileParser, Sparkasse_Camt_StatementFileParser>();` **append** |
| `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs` | nach Z. 149 (`Sparkasse_MT940_StatementFile`), vor Z. 150 `IStatementFileFactory` | `services.AddScoped<IStatementFile, Sparkasse_Camt_StatementFile>();` **append** — Erkennungsreihenfolge der Bestandstypen unverändert |
| `FinanceManager.Infrastructure/Statements/StatementDraftService.cs` | Konstruktor-Fallbackliste Z. 133–142 | `new Sparkasse_Camt_StatementFileParser(NullLogger<Sparkasse_Camt_StatementFileParser>.Instance)` **append** |
| `FinanceManager.Shared/Dtos/Statements/ImportFormat.cs` | nach `Mt940 = 4` | `Camt = 5` append + XML-Doc („ISO 20022 camt statement archive (XML in ZIP)") |
| `FinanceManager.Tests/Common/EnumCoverageTests.cs` | `ImportFormat_Values`, Z. 243–249 | `nameof(…ImportFormat.Camt)` ergänzen (`AGENT.md`-Pflicht) |

### Neu (Tests)

| Datei | Zweck |
|-------|-------|
| `FinanceManager.Tests/Statements/Sparkasse_Camt_StatementFileTests_Load.cs` | Signatur-/Namespace-Erkennung, Negativfälle, Limit-Verletzungen, Factory-Auflösung in beide Richtungen (Muster `Sparkasse_MT940_StatementFileTests_Load.cs` inkl. `CreateProductionOrderFactory` um den neuen Typ appended) |
| `FinanceManager.Tests/Statements/Sparkasse_Camt_StatementFileParserTests_FieldMapping.cs` | Feld-Mapping beider Namespace-Versionen inkl. aller Strukturabweichungen |
| `FinanceManager.Tests/Statements/Sparkasse_Camt_StatementFileParserTests_Filtering.cs` | `BOOK`-Statusfilter, überspringbare vs. archiv-verwerfende Inhalte |
| `FinanceManager.Tests/Statements/Sparkasse_Camt_StatementFileParserTests_Grouping.cs` | Mehr-Report-Merge je Konto, IBAN-Gruppierung, `EntryNumber` |
| `FinanceManager.Tests/Statements/StatementDraftServiceTests_SparkasseCamt.cs` | `CreateDraftAsync` e2e in-memory: ein Draft je Archiv, `DetectedAccountId` via IBAN, `AlreadyBooked` bei Re-Import (Muster `StatementDraftServiceTests_SparkasseMt940.cs`) |
| `FinanceManager.Tests/Statements/MassImportOrchestratorTests.cs` | neuer Test `…_ForSparkasseCamt` appended (Muster Z. 346–408) |
| `FinanceManager.Tests.E2E/Tests/Import/SparkasseCamtZipImportPlaywrightTests.cs` | E2E: UI-Upload eines im Test gebauten ZIP, Draft-Detail, Buchen, Re-Import-Duplikate, Fremd-ZIP im Review-Dialog (Muster `SparkasseMt940ImportPlaywrightTests.cs`) |

### Dokumentation (Phase 12)

| Datei | Änderung |
|-------|----------|
| `Docs/help/kontoauszuege-und-import/beschreibung.md` | Funktionsweise + Beispiele um camt-ZIP ergänzen; Z. 56 „Andere Sparkasse-Exportformate (XML- oder ZIP-Dateien) werden derzeit nicht erkannt" **korrigieren**; Einschränkungen um camt-Punkte (nur gebuchte Umsätze, Archivgrenzen) erweitern |
| `Docs/help/kontoauszuege-und-import/ablauf-anwender.md` | Z. 19: camt-ZIP-Upload beschreiben, den Satz „…werden derzeit nicht erkannt" korrigieren |
| `Docs/help/kontoauszuege-und-import/ablauf-technisch.md` | neue Absätze zu `Sparkasse_Camt_StatementFile`/`SparkasseCamtFormat`/`Sparkasse_Camt_StatementFileParser` (Erkennung, Schutzlimits, XXE-Härtung, Mapping, Gruppierung) — Muster Z. 33–35 |
| `Docs/help/kontoauszuege-und-import/business-rules.md` | neue Regeln: camt-ZIP nur gebuchte Umsätze; Archiv = Verarbeitungseinheit mit Gruppierung je `Acct/Id/IBAN`; deterministische `Subject`-Regel; Schutzlimits/sichere Ablehnung (Format: `**Beschreibung:**`/`**Umsetzung:**`) |
| `changes.log` | neuer Eintrag oben (deutsch, Muster MT940-Eintrag 2026-11-24) |
| `Docs/RELEASE_NOTES.md` | je ein Bullet in „What's New" (en) und „Neuerungen" (de) |

Verifiziert **ohne** Änderungsbedarf: `index.md`, `api.md`, `troubleshooting.md`, `datenmodell.md` (keine Formatlisten; `api.md`-/troubleshooting-Treffer betreffen den Export-Parameter), resx-Dateien (`ImportFormat` wird nicht lokalisiert gerendert — Befund Schritt 2 bestätigt).

## 3. Geordnete Änderungsschritte

1. **`SparkasseCamtFormat` anlegen** (`internal static`, `Files`-Namespace): Limit-Konstanten (§4.3), `HasZipSignature`, `TryExtractEntries` (Archiv öffnen, Metadaten validieren, bounded extrahieren, Größen-Mismatch prüfen), `IsCamtDocument` (XmlReader-Peek: `Document` + `camt.052.001.*`-Namespace + `BkToCstmrAcctRpt`), `SafeXmlReaderSettings`, XML-Feldextraktion LocalName-basiert, DTO-Records (`CamtArchiveEntry`, `CamtReport`, `CamtNtry`).
2. **`Sparkasse_Camt_StatementFile` anlegen**: `BaseStatementFile`-Ableitung; `Load` orchestriert Gate→Extract→Detect und befüllt `internal IReadOnlyList<CamtArchiveEntry> XmlEntries`; `ReadContent()` je Eintrag ein XML-Dokument-String (§4.2).
3. **`Sparkasse_Camt_StatementFileParser` anlegen**: Typcheck, `XDocument`-Parsing über `SafeXmlReaderSettings` + `MemoryStream`, Mapping/Gruppierung/All-or-nothing (§4.4).
4. **`ImportFormat.Camt = 5`** append.
5. **DI**: zwei Appends in `ServiceCollectionExtensions`, ein Append in der `StatementDraftService`-Fallbackliste.
6. **`EnumCoverageTests.ImportFormat_Values`** ergänzen.
7. **Unit-Tests** schreiben (Testplan §5): Load, FieldMapping, Filtering, Grouping, Service, MassImport.
8. **E2E-Test** `SparkasseCamtZipImportPlaywrightTests`.
9. **Dokumentation** (Phase 12): Hilfedoku (4 Dateien), `changes.log`, `RELEASE_NOTES.md`.
10. **Absicherungslauf**: `dotnet build` + `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --filter "FullyQualifiedName~Statement"` (Microsoft.Testing.Platform — Filter direkt, kein `--logger`) + Gesamtsuite.

## 4. Designentscheidungen

### 4.1 Klassenstruktur und Datenkanal

- **Dateityp** `Sparkasse_Camt_StatementFile : BaseStatementFile` — Binärmuster wie `PdfStatementFile`; `TextStatementFile` bleibt unangetastet (NUL-Heuristik lehnt jedes ZIP ab, `TextStatementFile.cs:76–80`). Namenskonvention `Sparkasse_…_StatementFile` liefert im Massenimport den Banknamen „Sparkasse" (`MassImportOrchestrator.cs:271–274`) ohne Codeänderung.
- **Parser** `Sparkasse_Camt_StatementFileParser : BaseStatementFileParser` — Konventionen der Schritte 1/2: Typcheck → `null`, try/catch → `LogError` → `null`, `ParseDetails` delegiert an `Parse`, All-or-nothing bei Strukturverletzungen.
- **Parser-Datenkanal — ENTSCIDEN:** Der Parser konsumiert **nicht** `ReadContent()`, sondern `XmlEntries` (`internal IReadOnlyList<CamtArchiveEntry>` mit `byte[] Content` je Eintrag) auf dem konkreten Dateityp. Begründung: (a) `XmlReader` auf dem Byte-Stream wertet BOM und `encoding`-Deklaration korrekt aus — ein `string`-Kanal würde die Deklaration zum Stolperstein machen; (b) `FileBytes` ist `protected` und bleibt es — kein Interface-/Basis-Änderung nötig; (c) `InternalsVisibleTo("FinanceManager.Tests")` (`FinanceManager.Infrastructure.csproj:12`) macht den Member testbar; (d) `Load` extrahiert bereits validiert und bounded — doppeltes Entpacken entfällt.

### 4.2 `ReadContent()`-Semantik — ENTSCHIEDEN

`ReadContent()` liefert **je Archiveintrag einen String mit dem vollständigen XML-Dokument** (UTF-8-dekodiert, Eintragsreihenfolge). Nicht konkateniert (ergäbe ein invalide Multi-Root-„Dokument" und verlöre Eintragsgrenzen), nicht leer (die XML-Texte *sind* der Textinhalt des Archivs — der Vertrag `IEnumerable<string>` bleibt ehrlich, nützlich für Logging/Debugging). Explizit dokumentiert: Der camt-Parser nutzt diesen Kanal **nicht** (§4.1); kein Bestandsparser kann den Typ je erreichen (alle prüfen konkrete Typen). Vor erstem erfolgreichem `Load` bzw. bei leerem `XmlEntries` → leere Sequenz.

### 4.3 Schutzlimits — konkrete Werte (analog `BackupSecurityOptions`, `BackupService.cs:870–891`)

| Limit | Wert | Begründung |
|-------|------|-----------|
| `MaxCompressedZipBytes` | 10_000_000 (10 MB) | entspricht der Upload-Decke (`[RequestSizeLimit(10_000_000)]`, `MassImportOptions.MaxBytesPerFile`); größere Archive kommen gar nicht an |
| `MaxZipEntries` | **400** | ein Eintrag je Buchungstag → >13 Monate Tagesreports; Belegarchive haben 3 — großzügig über jedem plausiblen Exportzeitraum |
| `MaxUncompressedBytesPerEntry` | 10_000_000 (10 MB) | belegte Tagesreports ~2 KB; selbst sehr volle Tage bleiben weit darunter |
| `MaxTotalUncompressedBytes` | 50_000_000 (50 MB) | absoluter Zip-Bomben-Deckel über alle Einträge (Ratio-Check allein ließe bis 250 MB zu) |
| `MaxCompressionRatio` | 25 | wie `BackupService` (Belegarchive ≈ 2,3); je Eintrag, nur bei `CompressedLength > 0` |
| Eintragsnamen | flach + `*.xml` | `Path.GetFileName(entry.FullName) != entry.FullName` → verworfen (Traversal `/`, `\`, `..`, `C:`); zusätzlich `EndsWith(".xml", OrdinalIgnoreCase)` — verbannt implizit Verzeichniseinträge, `backup*.ndjson`, **verschachtelte ZIPs** und jede Nicht-XML-Datei |

**Wo die Limits greifen — ENTSCIDEN: komplett in `Load`** (Dateityp), nicht im Parser. Reihenfolge: (1) `null`/leer → `false`; (2) PK-Gate: `fileBytes[0..1] == 0x50 0x4B` (billig, schließt >99 % aller Uploads sofort aus — ein `PK`-Präfix, das `ZipArchive` nicht öffnen kann, fällt ohnehin bei (3)); (3) `MaxCompressedZipBytes`; (4) `new ZipArchive(MemoryStream, Read)` — `InvalidDataException` → `false` (Muster `BackupService.cs:379–387`); (5) `Entries.Count == 0` / `> MaxZipEntries` → `false`; (6) **Metadaten-Validierung aller Einträge** (Namen, `CompressedLength`/`Length` ≥ 0, Caps je Eintrag, Ratio, Summe `Length` ≤ `MaxTotalUncompressedBytes`) — *vor* dem ersten Entpacken; (7) bounded Extraction je Eintrag (`CopyBounded`-Muster `BackupService.cs:536`, Byte-Cap + Ist-vs.-Deklariert-Mismatch → `false`). Limit-Verletzung = `Load` `false` („nicht erkannt") — die Statement-Konvention, **keine** Exception wie `BackupValidationException`. Der Parser entpackt nicht erneut (`XmlEntries` ist das Ergebnis); `Load` bleibt idempotent/re-entrant (setzt `XmlEntries` je Aufruf neu — wichtig für den `AddStatementDetailsAsync`-Doppel-`Load`, `StatementDraftService.cs:364–379`).

### 4.4 Erkennungsregel — konkret

`Load` = `true` genau dann, wenn nach bestandener Limit-Validierung **mindestens ein Eintrag** `IsCamtDocument` erfüllt:

- `IsCamtDocument(byte[])`: `XmlReader.Create(stream, SafeXmlReaderSettings)` → `MoveToContent` → Root-Element `LocalName == "Document"` **und** `NamespaceURI` beginnt mit `urn:iso:std:iso:20022:tech:xsd:camt.052.001.`; dann weiter bis zum ersten Kind-Element auf Tiefe 1 → `LocalName == "BkToCstmrAcctRpt"`. `XmlException`/`InvalidDataException`/Ende vor Fund → `false`.
- **Namespace allein reicht nicht — `BkToCstmrAcctRpt` ist Pflicht** (Requirement: „mit `BkToCstmrAcctRpt`-Struktur"): `Document` ist der generische ISO-20022-Container, der Report-Knoten trennt camt.052-Bank-to-Customer-Reports von anderem XML im selben Namespace-Raum. Kosten: zwei Elemente — kein Voll-Parsing in der Erkennung (nur Peek bis Tiefe 1).
- Versionsgenerisch: Präfix- statt Vollmatch (`…camt.052.001.` + beliebige Versionsziffern) — belegt sind `.02`/`.08`, andere Versionen sind weder gefordert noch ausgeschlossen.
- **Kollisionsmatrix** (alle → `false`): Backup-ZIP (`backup*.ndjson` → `.xml`-Regel bzw. fehlender camt-Namespace), Fremd-ZIP ohne camt-XML, leeres ZIP (`Count == 0`), kaputtes Archiv (`InvalidDataException`), ZIP mit Fremd-XML (kein camt-Eintrag), Nicht-`.xml`-Einträge, Traversal-Namen, Limit-Brüche, Nicht-ZIP-Dateien (PK-Gate). Umgekehrt claimt kein Bestandstyp ein ZIP (NUL-Heuristik / `%PDF`-Gate).

### 4.5 XML-Parsing und Feld-Mapping

- **LocalName-agnostisch** (`el.Elements().FirstOrDefault(e => e.Name.LocalName == "…")` über kleine Helper `Child`/`Children`): deckt v2 (`.02`) und v8 (`.08`) sowie die belegten Strukturabweichungen (`<Sts>`-Text vs. `<Sts><Cd>`, `<BIC>` vs. `<BICFI>`, `<Pty>`-Wrapper, `BkTxCd` mit/ohne `Domn`) mit einem Codepfad ab — keine versionierten `XNamespace`-Pfade. Namespace-Prüfung nur an der Wurzel (Erkennung).
- **XXE-Härtung** (`SafeXmlReaderSettings`, einzige Instanz in `SparkasseCamtFormat`): `DtdProcessing = Prohibit`, `XmlResolver = null`, `MaxCharactersFromEntities = 0` — Erst-Parsen nutzerhochgeladener XML im Projekt (Neuland, `inventory/security.md` §2).
- **Verarbeitungseinheit = Archiv; Gruppierung je `Rpt/Acct/Id/IBAN`** (Präzedenz `Sparkasse_CSV_StatementFileParser.BuildResults`, Z. 228–255): ein `StatementParseResult` je Konto in Reihenfolge des ersten Auftretens; `EntryNumber` 1-basiert je Result. Iteration: je Eintrag `BkToCstmrAcctRpt/Rpt`-Elemente (Mehrfach-`Rpt`/Paginierung toleriert).
- **Konto-Fallback — ENTSCIDEN:** `Acct/Id/IBAN` fehlt → `Acct/Id/Othr/Id` als Gruppenschlüssel + `AccountNumber`, `Header.IBAN = null` (Zuordnungsdialog greift unverändert). `Rpt` ganz ohne `Acct/Id` → strukturelle Verletzung → Archiv `null`.
- **`<Ntry>`-Mapping:**

  | camt | Ziel | Regel |
  |------|------|-------|
  | `Sts` (Text **oder** `Cd`-Kind) | Filter | `OrdinalIgnoreCase == "BOOK"`, sonst Eintrag überspringen — **vor** jeder Feldwert-Auswertung (CSV-Präzedenz) |
  | `BookgDt/Dt` | `BookingDate` | ISO `JJJJ-MM-TT`, `InvariantCulture`; fehlend/unparsebar → **Archiv `null`** |
  | `ValDt/Dt` | `ValutaDate` | fehlend → `BookgDt`; vorhanden, aber unparsebar → Archiv `null` |
  | `Amt` (+`Ccy`-Attribut) | `Amount`, `CurrencyCode` | `decimal`, invariant, Dezimalpunkt; `Ccy`-Fallback `Acct/Ccy`; fehlend/unparsebar → Archiv `null` |
  | `CdtDbtInd` | Vorzeichen | `CRDT` → +, `DBIT` → −; fehlend/anderer Wert → Archiv `null` |
  | `AddtlNtryInf` | `PostingDescription` | Wortlaut unverändert (`SONST.GUTSCHRIFT`/`SONSTIGE GUTSCHRIFT`) |
  | Referenzen | `Subject` | **Regel:** erstes `NtryDtls/TxDtls/Refs/Prtry` mit `Tp` = `FI-UMSATZ-ID` → dessen `Ref`; sonst `Ntry/AcctSvcrRef` unverändert (inkl. Literal `NONREF`); sonst `null`. Deterministisch → Re-Upload-Duplikaterkennung greift; **keine** Bytegleichheit zu CSV/MT940 möglich/gefordert (camt-XML hat kein `EndToEndId`/`MREF`/`CRED`) |
  | `RltdPties` | `Counterparty` | `CRDT` → `Dbtr`, `DBIT` → `Cdtr`; Name = erster `Nm`-Nachfahre im Parteielement (deckt `Dbtr/Nm` und `Dbtr/Pty/Nm` ab); Gegenseite fehlt → andere Seite als Fallback → sonst `null` |
  | `RltdPties`-IBANs, `RltdAgts`-BICs, `BkTxCd` (`NTRF+166+7035+000`/`Domn`), `Cdtr/…/Othr/Id` (Gläubiger-ID) | — | **gelesen, nicht gemappt** — kein Zielfeld im Draft-Modell (MT940-Präzedenz `SparkasseMt940Format.cs:355–359`); dokumentiert |
  | `Bal` (`PRCD`/`OPBD`/`CLBD` u. a.) | `PeriodStart`/`PeriodEnd` | **keine** Movements; `Bal/Dt/Dt`-Minimum → `PeriodStart`, Maximum → `PeriodEnd` je Kontogruppe (MT940-Präzedenz `:60:`/`:62:`); fehlend → `null` |

- **All-or-nothing vs. Toleranz — ENTSCHIDEN:** kaputtes XML / `XmlException` in einem Eintrag, `Rpt` ohne `Acct/Id`, `BOOK`-`Ntry` ohne/ mit unparsebarem `BookgDt`, `Amt` oder `CdtDbtInd` → ganzes Archiv `null` (MT940/CSV-Präzedenz). Tolerant (Eintrag/Feld-Ebene): Nicht-`BOOK`-`Ntry` (skip), nicht-camt-XML-Einträge im ZIP (skip — Erkennung verlangte nur ≥1), fehlende Optionale (`Refs`, `RltdPties`/`RltdAgts`, `ValDt`, `AddtlNtryInf`, `NtryDtls`-Bestandteile, `BkTxCd`, Paginierung), `TxDtls/Amt`-Wiederholung (v8), gemischte Namespace-Versionen in einem Archiv. **Keine gebuchten `Ntry` insgesamt → `null`** (kein leerer Draft).
- **Header:** `IBAN` = Konto-IBAN (oder `null` beim `Othr`-Fallback), `AccountNumber` = IBAN bzw. `Othr/Id` (CSV-Präzedenz: IBAN auch als AccountNumber), `BankCode` = `null` (kein passender Wert: `Acct/Svcr/…/Othr/Id` ist die UmsStId `DE126118025`, die BIC keine BLZ), `Description` = `""`, `IsPreview`/`IsError` = `false`.

### 4.6 Enum und Registrierung

- `ImportFormat.Camt = 5` appended; `EnumCoverageTests.ImportFormat_Values` ergänzt; **kein** resx (Befund Schritt 2 verifiziert: keine `ImportFormat`-/`Mt940`-Treffer in `FinanceManager.Web/Resources/*.resx`). Aufrufer-Übergabe über `StatementDraftCommitRequest.Format`/MCP `importFormat` (`Enum.TryParse` akzeptiert automatisch) — keine automatische Formatableitung.
- Drei Registrierungsstellen, alle **append** (Reihenfolge Bestand unverändert): Parser nach `ServiceCollectionExtensions.cs:110`, Dateityp nach Z. 149, Fallbackliste `StatementDraftService.cs:141` ff.

## 5. Testplan

Gemeinsamer Testbau (je Klasse): `CreateZip(params (string Name, string Xml)[])` via `System.IO.Compression.ZipArchive` auf `MemoryStream`; Inline-XML-Templates `CamtV2Doc`/`CamtV8Doc` nach Belegvorlage (`2026.09.01.xml` — parametrisierbar: IBAN, Datum, Betrag, `CdtDbtInd`, `Sts`, `AcctSvcrRef`, `AddtlNtryInf`, optionale Blöcke).

### 5.1 `Sparkasse_Camt_StatementFileTests_Load`

- positiv: v2- und v8-Archiv (je 3 Einträge), Einzel-XML-Archiv, gemischte v2/v8-Einträge.
- negativ: Nicht-ZIP-Bytes (`PK` fehlt: Text, CSV, PDF-Bytes, Backup-ndjson-Bytes); leeres ZIP; kaputtes ZIP (PK-Präfix + Trunkat); ZIP mit `backup.ndjson`-Eintrag; Fremd-ZIP (`.txt`-Einträge); ZIP mit Fremd-XML (anderer Namespace, `Document` ohne `BkToCstmrAcctRpt`, `BkToCstmrAcctRpt` ohne camt-Namespace); Nicht-`.xml`-Eintrag neben camt-XML; Verzeichnis-/Traversal-Eintragsname; >400 Einträge; Ratio > 25 (hochkomprimierbares XML); Einzel-/Gesamt-Uncompressed-Überschreitung; deklarierte≠tatsächliche Größe.
- Factory (Produktionsreihenfolge + camt appended): camt-ZIP → `Sparkasse_Camt_StatementFile`; Fremd-Backup-ZIP → `null`; Bestandsformate (Sparkasse-CSV, ING-CSV, Backup-ndjson, MT940-TXT) → weiterhin eigene Typen.

### 5.2 Parser — FieldMapping

- v2: `Sts`-Text, `BIC`, `Dbtr/Nm`, `AcctSvcrRef`=`NONREF`→ Subject-Regel, `SONST.GUTSCHRIFT`, `PRCD`/`CLBD`-Salden → `PeriodStart`/`PeriodEnd`.
- v8: `Sts/Cd`, `BICFI`, `Dbtr/Pty/Nm`, `AcctSvcrRef`=FI-UMSATZ-ID, `TxDtls/Amt`, `BkTxCd/Domn`, `SONSTIGE GUTSCHRIFT`, `OPBD`/`CLBD`.
- beide: `BookgDt`/`ValDt` ISO, `Amt`+`Ccy`, `CRDT`+ / `DBIT`−, `Header.IBAN`/`AccountNumber`, `Counterparty`-Wahl je Richtung, Subject-Fallback `Prtry`→`AcctSvcrRef`→`null`, fehlende `ValDt`→`BookgDt`, fehlende Optionale (`Refs`, `RltdPties`, `AddtlNtryInf`, `NtryDtls`), `EntryNumber` 1-basiert.

### 5.3 Parser — Filtering

- `Ntry` mit `Sts`≠`BOOK` (Text- und `Cd`-Variante, z. B. `PDNG`) wird übersprungen; Archiv mit ausschließlich Nicht-`BOOK` → `null`; `<Bal>` erzeugt nie Movements; Fremd-XML-Eintrag im ZIP wird übersprungen; `Ntry` ohne `BookgDt`/`Amt`/`CdtDbtInd` → Archiv `null`; Fremdtyp (z. B. `Sparkasse_MT940_StatementFile`) → `null`.

### 5.4 Parser — Grouping

- 3 Reports gleiche IBAN → 1 Result, 3 Movements, Reihenfolge = Eintrags-/Dokumentreihenfolge; 2 IBANs über Einträge verteilt → 2 Results in Erstauftrittsreihenfolge; `Othr/Id`-Fallback-Gruppierung; `Rpt` ohne `Acct/Id` → `null`.

### 5.5 Service / Massenimport / Enum

- `StatementDraftServiceTests_SparkasseCamt`: Archiv-Upload → 1 Draft, 3 Einträge (01.09./01.10./02.11.2026, 139,00 EUR, Gegenpartei `Stromberg, Martin`, jeweiliger Buchungstext, `DetectedAccountId` via `DE60400501500454091869`); ohne Konto → Draft mit `DetectedAccountId = null`; Re-Import → `AlreadyBooked` (Subject-Determinismus).
- `MassImportOrchestratorTests` (append): camt-ZIP → `AccountStatement`, `sparkasse`/`Sparkasse`.
- `EnumCoverageTests`: `Camt`.

### 5.6 E2E `SparkasseCamtZipImportPlaywrightTests`

ZIP im Test via `ZipArchive` bauen (Inline-v2-XML, 3 Tagesreports) → `SetInputFilesAsync` → `.import-success` ohne Review-Dialog → Draft: `DetectedAccountId`, 3 Einträge (`139,00 EUR`, `SONST.GUTSCHRIFT`, `Stromberg, Martin`, Subject = FI-UMSATZ-ID) → Kontakt setzen → `BookDraftAsync` (428-Retry) → Postings; Re-Upload → alle `AlreadyBooked`; Fremd-ZIP → `.mass-import-dialog` mit Fehlergrund.

### 5.7 Akzeptanzkriterien-Mapping

| Akzeptanz (requirement.md) | Absicherung |
|---------------------------|-------------|
| Upload beider Belegarchive → 1 Draft, 3 Umsätze mit korrekten Daten/Beträgen/Text/Gegenpartei/Subject | FieldMapping v2+v8; `StatementDraftServiceTests`; E2E |
| Automatische Kontozuordnung via `Rpt/Acct/Id/IBAN`; Fallback Zuordnungsdialog | Service-Tests (`DetectedAccountId` gesetzt/null) |
| `<Bal>` erzeugt keine Einträge | Filtering |
| Re-Upload → `AlreadyBooked` | Service-Test + E2E (Subject-Determinismus) |
| Nicht-camt-ZIPs/leer/kaputt/Fremdformate sicher abgelehnt; Limits greifen; Bestand unverändert | Load-Tests (komplette Kollisionsmatrix) + Factory-Beide-Richtungen |
| Massenimport „Sparkasse" | Orchestrator-Test |
| Klassifizier-/buchbar; `EnumCoverageTests` kennt `Camt` | E2E Buchen; Enum-Test |
| Unit-Suite grün; camt-Tests decken beide Versionen, Merge/Gruppierung, BOOK, CRDT/DBIT, Optionale, Negativfälle, Limits | §5.1–5.6 |
| Hilfedoku aktualisiert | §6 |

## 6. Doku-Plan (Phase 12)

1. `beschreibung.md`: Funktionsweise-Absatz (Z. 13) um camt-ZIP erweitern; Beispiel-Bullet; **Z. 56 korrigieren** — camt.052-ZIP wird erkannt, verbleibende Einschränkung neu formulieren (nur `camt.052`-Archive; lose XML-Dateien weiterhin nicht); neue Einschränkungspunkte: nur gebuchte Umsätze, ein Entwurf je Konto, Archiv-Schutzlimits.
2. `ablauf-anwender.md` Z. 19: camt-ZIP-Upload (unverändert, je Konto ein Entwurf) ergänzen; „derzeit nicht erkannt" korrigieren.
3. `ablauf-technisch.md`: Abschnitt zum camt-Typ (PK+Namespace-Erkennung, Limit-Übersicht, XXE-Härtung, `XmlEntries`-Kanal, LocalName-Parsing, Subject-Regel, Gruppierung, Fallbackliste-Eintrag).
4. `business-rules.md`: neue Regeln — „camt.052-Archive liefern nur gebuchte Umsätze", „camt.052-Archiv erzeugt einen Entwurf je Konto", „camt-Subject stammt aus FI-UMSATZ-ID/AcctSvcrRef", „camt-Archive unterliegen Schutzlimits beim Entpacken".
5. `changes.log`: Eintrag oben (Muster MT940-Block 2026-11-24).
6. `Docs/RELEASE_NOTES.md`: en+de Bullet (Muster MT940-Zeilen).

## 7. Risiken und Absicherungen

| Risiko | Absicherung |
|--------|-------------|
| **XXE** (erste Nutzer-XML-Verarbeitung) | `DtdProcessing.Prohibit`, `XmlResolver = null`, `MaxCharactersFromEntities = 0`; zentrale `SafeXmlReaderSettings`; Test mit `<!DOCTYPE`/Entity-Deklaration → `null`/`false` |
| **ZIP-Bomben** | Ratio ≤25 je Eintrag + absolute Caps je Eintrag (10 MB) und gesamt (50 MB) + bounded Copy + Deklariert-vs.-Ist-Mismatch |
| **Path-Traversal / verschachtelte ZIPs / Nicht-XML-Einträge** | Flachnamen-Check + `.xml`-Whitelist je Eintrag |
| **Große Archive** | PK-Gate vor Archiv-Öffnen; Metadaten-Validierung vor Entpacken; 10-MB-Upload-Decke begrenzt Input ohnehin; Erkennung parst nur bis Tiefe 1 (Peek), kein Voll-XML-Scan in `Load`-Erkennung — die Bounded-Extraction selbst ist durch die Caps begrenzt |
| **Encoding** | Byte-Kanal (`XmlEntries`) → `XmlReader` honoriert BOM + `encoding`-Deklaration (UTF-8 belegt); Fehldeklaration → `XmlException` → konventionell `null` |
| **Reentrancy/Doppel-`Load`** | `XmlEntries` wird je `Load` neu gesetzt; `AddStatementDetailsAsync`-Zweitladung harmlos |
| **Fehlzuordnung `Subject`** | deterministische Regel dokumentiert (FI-UMSATZ-ID → `AcctSvcrRef` → `null`); Re-Upload-Duplikate per Unit-Test + E2E belegt; Abwesenheit von `EndToEndId`/`MREF`/`CRED` in camt dokumentiert (keine Cross-Format-Duplikaterkennung möglich) |
| **Kollision Backup-ZIP** | `.xml`-Eintragsnamen-Whitelist + Namespace-`BkToCstmrAcctRpt`-Pflicht; Backup-Pfad unverändert (eigene API) |
| **Sync `Load`-Contract** | synchrones Entpacken bounded durch Limits; kein API-Bruch |

## 8. Explizit nicht im Umfang

- Kein Export; keine Riester-Fachlogik/-Erkennung.
- Kein camt.053/054/055 und keine anderen ISO-20022-Varianten — die Präfix-Erkennung `camt.052.001.*` ist bewusst versionstolerant, das Mapping ist nur für die belegte `BkToCstmrAcctRpt`-Struktur ausgelegt.
- Keine lose (ungezipte) camt-XML-Datei — nur XML **im** ZIP (lose XMLs bleiben „nicht erkannt", `TextStatementFile`-Pfad).
- Keine Aufbereitung/Anzeige der einzelnen Tages-XMLs außerhalb des Imports.
- Keine neuen persistierten Felder/Entitäten → Backup-DTO-Regeln (`AGENT.md`) nicht tangiert; keine EF-Migration.
- Keine Änderung an `TextStatementFile`, Schritt-1-/2-Implementierungen, `Sparkasse_PDF`-Pfad, `BackupService`/Restore, Draft-Modell, Duplikaterkennung, Klassifikation, Upload-UI, resx.
- Kein Counterparty-IBAN/-BIC-Mapping (kein Zielfeld — read-but-not-mapped, MT940-Präzedenz).

## 9. Offene Punkte

Keine produktentscheidungsrelevanten Restfragen — alle in der Aufgabe genannten Designfragen sind oben entschieden. Zur Kenntnisnahme dokumentierte Festlegungen, die bei abweichender fachlicher Erwartung eskaliert werden müssten:

1. **`Rpt` ohne `Acct/Id/IBAN`:** `Othr/Id`-Fallback als Gruppenschlüssel (`Header.IBAN = null` → Zuordnungsdialog); `Rpt` ganz ohne `Acct/Id` → Archiv `null`. Begründung: generische camt-Realität (IBAN optional im Schema) bei beibehaltener All-or-nothing-Konvention.
2. **camt.053/.054:** bleiben unerkannt (Namespace-Präfix `camt.052.001.*` + `BkToCstmrAcctRpt` schließt sie strukturell aus); Status: entschieden/ausgeschlossen durch Requirement-Abgrenzung.
3. **`Subject` bei `AcctSvcrRef` = `NONREF`:** der Literawert wird übernommen — Duplikatschutz bleibt korrekt, da `BookingDate` + `Amount` mit im Kriterium stecken; kein Handlungsbedarf.

## 10. Aufgabenliste (Implementierung)

- [ ] `SparkasseCamtFormat` (Limits, Extraction, `IsCamtDocument`, `SafeXmlReaderSettings`, XML-Helper, Records)
- [ ] `Sparkasse_Camt_StatementFile` (`Load`, `XmlEntries`, `ReadContent`)
- [ ] `Sparkasse_Camt_StatementFileParser`
- [ ] `ImportFormat.Camt` + `EnumCoverageTests`
- [ ] DI: 2× `ServiceCollectionExtensions` + Fallbackliste `StatementDraftService`
- [ ] Unit-Tests §5.1–5.5
- [ ] E2E-Test §5.6
- [ ] Hilfedoku (4 Dateien) + `changes.log` + `RELEASE_NOTES.md` (Phase 12)
- [ ] `dotnet test … --filter "FullyQualifiedName~Statement"` + Gesamtsuite grün
