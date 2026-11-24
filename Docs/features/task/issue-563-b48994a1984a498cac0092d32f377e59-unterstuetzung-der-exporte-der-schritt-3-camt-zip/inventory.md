# Bestandsaufnahme — Schritt 3: Import der camt.052-Archive (XML in ZIP, v2 und v8)

Faktische Inventur des Ist-Zustands spezifisch für Schritt 3 (camt-ZIP-Import). Ergänzt die Projekt-Bestandsaufnahme unter `Docs/projects/task/issue-563-…-unterstuetzung-der-exporte-der/inventory.md`, die vor den Schritten 1+2 erstellt wurde — dieser Befund erfasst den aktuellen Stand **nach** Schritt 2. Stand: Branch `task/issue-563-b48994a1984a498cac0092d32f377e59-unterstuetzung-der-exporte-der-schritt-3-camt-zip`, Commit `c32f728dd6f6dbbe76b7cbf3a9c5dc3103153877`. Nur Analyse — keine Produktivcode- oder Teständerungen.

## Detaildokumente

- [inventory/pipeline.md](inventory/pipeline.md) — `IStatementFile`-Vertrag, Upload-Strecke (keine ContentType-/Endungsfilter), `StatementFileFactory`, DI-Registrierung, Orchestrierung (`StatementDraftService`, `MassImportOrchestrator`), `ImportFormat`-Enum-Pfad
- [inventory/camt-evidence.md](inventory/camt-evidence.md) — Dateibefund der beiden Beleg-ZIPs (Einträge, Größen, Namespaces), Feld-Mapping-Tabelle, Subject-Referenzbeleg, Versions-Dualismus v2↔v8
- [inventory/security.md](inventory/security.md) — `BackupService`-ZIP-Limits als Vorbild (Fundstellen + konkrete Werte), XXE-/XML-Sicherheit, Kollisionsmatrix
- [inventory/tests.md](inventory/tests.md) — Testkonventionen der Schritte 1+2, Baseline-Lauf (385/385 grün)

## Pipeline-Aufbau für diesen Schritt (Ist + Ansatz)

```
Upload (byte[], keine Endungs-/ContentType-Filter, ≤10 MB je Datei)
  → StatementFileFactory.Load(fileName, fileBytes)          // DI-Reihenfolge, erster Load==true gewinnt
    → NEU: Sparkasse_Camt(? )_StatementFile : BaseStatementFile   // NICHT TextStatementFile!
        Load: PK\x03\x04-Signatur + ≥1 ZIP-Eintrag mit camt.052-Namespace-XML
      → IStatementFileParser.Parse → List<StatementParseResult>?  // null = nicht erkannt
        → NEU: Sparkasse_Camt_StatementFileParser : BaseStatementFileParser
        → ein Result je Konto-IBAN (Sammeldatei-Regel wie Schritt 1)
      → StatementDraftService.CreateDraftAsync → StatementDraft(s) + Klassifikation/Duplikate
```

**Kernbefund:** `IStatementFile.Load(string fileName, byte[] fileBytes)` ist **synchron** und erhält die Datei als `byte[]` (`FinanceManager.Infrastructure/Statements/Files/IStatementFile.cs:21`) — die ZIP-Bytes kommen unverändert an (kein Stream, kein ContentType, kein Encoding). Der Vertrag ist vom Aufgabenbrief anders beschrieben (`Task<bool>`) — faktisch synchron.

**`TextStatementFile` bleibt unverändert:** Die Binärablehnung läuft über die NUL-Byte-Heuristik in `TextStatementFile.Load` (`TextStatementFile.cs:76–80`). Ein ZIP enthält zwingend `0x00`-Bytes → wird von allen textbasierten Typen (`ING_Csv_`, `Backup_JSON_`, `Sparkasse_Csv_`, `Sparkasse_MT940_StatementFile`) verworfen. Der neue camt-Typ muss daher von `BaseStatementFile` erben (wie `PdfStatementFile`), nicht von `TextStatementFile`.

**Erkennungsort = `IStatementFile`-Layer:** Nach dem Muster der Schritte 1+2 gehört die Erkennung (PK-Signatur + mind. ein XML-Eintrag im Namespace `urn:iso:std:iso:20022:tech:xsd:camt.052.001.*` mit `BkToCstmrAcctRpt`) in `Load` des neuen Dateityps; der Parser prüft zusätzlich den Typ (`is not Sparkasse_…_StatementFile → null`) und parst Inhalt tolerant gegen `null`. Beides zusammen erzeugt die geforderte Doppelabsicherung (`Load` = `false` bzw. `Parse` = `null`).

## Zentrale Fundstellen (Ist, nach Schritt 2)

| Aspekt | Fundstelle | Befund |
|--------|-----------|--------|
| `IStatementFile`-Vertrag | `FinanceManager.Infrastructure/Statements/Files/IStatementFile.cs:9–29` | `bool Load(string, byte[])` + `IEnumerable<string> ReadContent()` + `string FileName` |
| Basis für Binärtypen | `Files/BaseStatementFile.cs:41–53` | `FileBytes`/`FileName` speichern, `Load` virtual → `true` |
| Binärablehnung Text | `Files/TextStatementFile.cs:76–80` | `0x00`-Byte → `false`; BOM-Checks davor (Z. 55–72) |
| Fabrik | `Files/StatementFileFactory.cs:33–41` | DI-Iteration, erster `Load==true`; **nur Inhalt, keine Endung** |
| Muster Dateityp (Schritt 2) | `Files/Sparkasse_MT940_StatementFile.cs:39–47` | `base.Load` + Signaturprüfung über Format-Helper |
| Format-Helper (Schritt 2) | `Files/SparkasseMt940Format.cs` (627 Z., `internal static`) | Signatur + Einzelfunktionen + DTO-Records; `TryDeriveGermanIban` (Z. 509–546, mod-97) |
| Muster Parser (Schritt 2) | `Parsers/Sparkasse_MT940_StatementFileParser.cs` | All-or-nothing, `null`-Konvention, `ParseDetails`→`Parse`, `EntryNumber` 1-basiert |
| Sammeldatei-Gruppierung (Schritt 1) | `Parsers/Sparkasse_CSV_StatementFileParser.cs:84–121, 228–255` | Gruppierung je `Auftragskonto` → ein `StatementParseResult` je Konto, Reihenfolge = erstes Auftreten |
| DI-Registrierung Parser | `ServiceCollectionExtensions.cs:103–110` | 8 Parser; Sparkasse-CSV (Z. 109) + MT940 (Z. 110) **appended** |
| DI-Registrierung Dateitypen | `ServiceCollectionExtensions.cs:142–149` | 8 Typen; Sparkasse-CSV (Z. 148) + MT940 (Z. 149) **appended**; Factory Z. 150 |
| Parser-Fallbackliste | `StatementDraftService.cs:133–142` | Konstruktor-Fallback ohne DI enthält Schritt-1/2-Parser — camt-Parser hier analog ergänzen |
| Import-Einstieg | `StatementDraftService.cs:473–487` | `factory.Load` → alle Parser `Parse` → Results mit `Movements.Any()` |
| Detail-Fallback | `StatementDraftService.cs:364–379` | `AddStatementDetailsAsync` lädt Datei **erneut** und ruft `ParseDetails` (läuft nur, wenn `Parse` leer blieb) |
| Massenimport-Analyse | `MassImportOrchestrator.cs:230–262` | `factory.Load` → Parser → `AccountStatement` + Bankname |
| Banknamen-Ableitung | `MassImportOrchestrator.cs:264–292` | `Contains("Sparkasse")` → `("sparkasse","Sparkasse")` (Z. 271–274) — **Klassennamen-Konvention `Sparkasse_…_StatementFile` genügt** |
| Enum | `FinanceManager.Shared/Dtos/Statements/ImportFormat.cs` | `Csv=0…Mt940=4` → `Camt=5` appended |
| Enum-Test | `FinanceManager.Tests/Common/EnumCoverageTests.cs:243–249` | `ImportFormat_Values` assertiert vollständige Memberliste |
| Datenmodell | `FinanceManager.Application/Statements/IStatementFileParser.cs` | `StatementHeader` (Z. 11–54), `StatementMovement` (Z. 59–142), `StatementParseResult` (Z. 147–169) |
| Draft-Eintrag-Mapping | `StatementDraftService.cs:630–639` | `AddEntry(BookingDate, Amount, Subject, Counterparty→RecipientName, ValutaDate, CurrencyCode, PostingDescription, IsPreview, …)` |
| Duplikaterkennung | `StatementDraftService.Classification.cs:184–246` | `BookingDate.Date` + `Subject` (OrdinalIgnoreCase) + `Amount` |
| Backup-ZIP-Limits | `FinanceManager.Infrastructure/Backups/BackupService.cs:366–471, 870–891` | `MaxCompressedZipBytes` 100 MB, `MaxUncompressedNdjsonBytes` 250 MB, `MaxZipEntries` **1**, `MaxCompressionRatio` 25, Eintragsnamen-Whitelist, Größen-/Ratio-Prüfung, bounded Copy |
| Upload-Strecke | `Controllers/StatementDraftsController.cs:182–209, 219–249`; `ViewModels/StatementDrafts/StatementDraftsListViewModel.cs:204–236`; `ViewModels/Home/HomeViewModel.cs:257–267, 283–319` | **Keine Endungs-/ContentType-Filter an keiner Stelle** — `.ZIP`/`application/zip` passieren unverändert als `byte[]` |

## Konventionen (aus Schritten 1+2 bestätigt)

- **„Nicht erkannt" = `null`/leer, nie Exception:** `IStatementFile.Load` → `false`; `IStatementFileParser.Parse`/`ParseDetails` → `null` (`BaseStatementFileParser`-Contract). Kein leerer Draft, keine Fehlzuordnung.
- **Appended-Registrierung:** Neue `IStatementFile`-/`IStatementFileParser`-Implementierungen werden ans **Ende** der DI-Listen angehängt (Z. 109–110 bzw. 148–149 sind Beleg) — die Erkennungsreihenfolge der Bestandsformate bleibt unverändert.
- **Namenskonvention:** `Sparkasse_…_StatementFile` (PascalCase-Inneres gemischt: `Sparkasse_Csv_`, `Sparkasse_MT940_`, `Sparkasse_PDF_`); zugehöriger Parser `Sparkasse_…_StatementFileParser`; Format-Helper `Sparkasse…Format` als `internal static` im `Files`-Namespace.
- **All-or-nothing vs. Toleranz:** Strukturelle Verletzungen (kaputte Pflichtfelder) → ganze Datei `null` (MT940-Parser, CSV-Parser identisch); optionale Inhalte fehlen → Feld leer lassen bzw. Zeile überspringen (Status-Filter `BOOK`/`Umsatz gebucht`, leere `Refs`, fehlendes `ValDt`/`AddtlNtryInf`).
- **`ParseDetails` → `Parse` delegieren** (beide Schritt-1/2-Parser).
- **Ein Result je Konto:** CSV-Parser gruppiert nach `Auftragskonto` (Mehr-Ergebnisse), MT940-Parser liefert genau ein Result je Datei — camt gruppiert nach `Rpt/Acct/Id/IBAN`.
- **Subject-Determinismus:** `Subject` wird für die Duplikaterkennung byte-stabil befüllt (MT940: `?20`ff ungetrimmt konkateniert, bytegleich zum CSV-`Verwendungszweck`); `Subject` ist `string?`, `AddEntry` mapt `?? string.Empty` (`StatementDraftService.cs:633`).

## Dateibefund (Kurzfassung — Details in camt-evidence.md)

Beide Belegarchive (`_scraptchpad/20260831-20261102-454091869-camt52v{2,8}Booked.ZIP`):

- `PK\x03\x04`-Signatur, je **3 Einträge** `JJJJ.MM.TT.xml` (`2026.09.01/.10.01/.11.02.xml`), flach (keine Verzeichniseinträge), Deflate, je ~1,9–2,1 KB unkomprimiert / ~870–905 B komprimiert (Ratio ≈ 2,3).
- Namespaces: `urn:iso:std:iso:20022:tech:xsd:camt.052.001.02` bzw. `….08`; Wurzel `Document` → `BkToCstmrAcctRpt` → `GrpHdr` + `Rpt` mit je genau **einer** `<Ntry>` + zwei `<Bal>` (keine Umsätze).
- Alle Reports beider Archive: gleiche Konto-IBAN `DE60400501500454091869`, Währung `EUR`, Saldenkette konsistent.

## Test-Ausgangszustand

- Befehl: `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --filter "FullyQualifiedName~Statement"` → **385 Tests: 385 bestanden / 0 fehlgeschlagen / 0 übersprungen** (~39 s, Exit 0), Branch-Stand c32f728d. Details: [inventory/tests.md](inventory/tests.md).
- Testprojekte laufen unter Microsoft.Testing.Platform (`global.json`); Filterargumente direkt (kein `--logger` nötig).

## Risiken / Hinweise für die Planung

1. **`ReadContent()`-Semantik des neuen Typs festlegen.** Der Vertrag verlangt `IEnumerable<string>`; kein Bestandsparser wird den camt-Typ je konsumieren (alle `CanParse`/Typ-Prüfungen zielen auf konkrete Klassen). Der Parser wird praktisch über ein typspezifisches Mitglied (z. B. entpackte Einträge) zugreifen müssen — `ReadContent()` kann leer bleiben oder die XML-Texte liefern; die Entscheidung gehört in die Planung (Tests zu `AddStatementDetailsAsync`-Fallback beachten: lädt die Datei erneut und ruft `ParseDetails` → Delegation an `Parse` genügt).
2. **Upload-ContentType ist verifiziert unkritisch:** Keine Stelle filtert `.zip`/`application/zip` — weder Controller (`[RequestSizeLimit]` nur Größe, 10 MB/Datei) noch Blazor (`InputFile` ohne `accept`), noch MCP. Die 10-MB-Decke greift auch für ZIP-Archive; das Backup-100-MB-Limit gilt **nicht** auf dieser Strecke.
3. **ZIP-Limits sind formatbezogen anzupassen:** `BackupSecurityOptions.MaxZipEntries = 1` passt nicht — camt-Archive haben legitimerweise viele Einträge (je Buchungstag einer). Die Kategorien (komprimierte Gesamt-/Eintragsgröße, unkomprimierte Größe, Eintragszahl, Ratio ≤25, Eintragsnamen-Prüfung auf Pfadbestandteile) sind analog umzusetzen, die Werte formatgerecht zu wählen. `System.IO.Compression.ZipArchive` ist BCL (`net10.0`) und im selben Projekt bereits in Nutzung (`BackupService.cs:131, 382`).
4. **XXE ist Neuland:** Bisher parst das Projekt ausschließlich **eigene** XML-Templates via `XmlDocument.LoadXml` (`TemplateStatementFileParser.cs:52, 63`); hochgeladene Nutzer-XMLs wurden nie geparst. Für camt sind harte `XmlReaderSettings` nötig (`DtdProcessing.Prohibit`, `XmlResolver = null`, kein `MaxCharactersFromEntities`-Missbrauch) — `System.Xml.Linq` (`XDocument`) ist im Projekt noch ungenutzt, aber BCL-verfügbar.
5. **Namespace-Dualismus:** `camt.052.001.02` und `.08` mit belegten Strukturabweichungen (`Sts`-Text vs. `Sts/Cd`, `BIC` vs. `BICFI`, `Pty`-Wrapper in `RltdPties`, `Domn` in `BkTxCd`, `MsgPgntn`/`ElctrncSeqNb` vs. `RptPgntn`, `PRCD` vs. `OPBD`, `AddtlNtryInf`-Wortlaut). Local-Name-basiertes Lesen oder versionierte `XNamespace`-Behandlung ist vorzusehen; Erkennung generisch auf `camt.052.001.*` (nicht versionsfest verdrahtet, nicht an `WELADED1MST`/BLZ gebunden).
6. **Subject-Konsistenz:** In den Beleg-XMLs existiert **kein** `EndToEndId`, `InstrId`, `TxId` oder `MREF`/`CRED`-Token — nur `Refs/Prtry[Tp=FI-UMSATZ-ID]/Ref` (je Report eindeutig, z. B. `2026-09-01-00.04.15.622214`) und `AcctSvcrRef` (v2 `NONREF`, v8 = FI-UMSATZ-ID). Bytegleichheit zum CSV-`Verwendungszweck` ist **nicht** erreichbar (CSV-camt52 leer, MT940 `MREF+…CRED+…`); gefordert ist nur archivinterne Determinismus für Re-Uploads (BookingDate+Subject+Amount). Regel (z. B. `Prtry/Ref` bevorzugt, `AcctSvcrRef` außer `NONREF` als Fallback) ist in der Planung festzulegen.
7. **Gegenpartei-IBAN/BIC ohne Zielfeld:** `StatementMovement`/`StatementDraftEntry` tragen nur `Counterparty`→`RecipientName` (Name). MT940-Präzedenz: `?30`/`?31` „read but not mapped". Die Anforderung nennt IBAN/BIC „inkl." — real abbildbar ist nur der Name, sofern nichts am Draft-Modell geändert wird (Abgrenzung: „keine Änderung an Bestandslogik").
8. **Kollisionsmatrix** (Details in security.md): Backup-ZIPs (`backup*.ndjson`-Einträge) und Fremdarchive enthalten kein camt.052-Namespace-XML → Erkennung muss Namespace-Inhalt prüfen, nicht nur `PK`. Kaputte Archive → `InvalidDataException` aus `new ZipArchive` → `Load`=`false`. Der ING-Security-Price-Inspector (`IngSecurityPriceImportService.cs:71–77, 99–139`) ist CSV-basiert (`Zeit;`-Header) und kann Binärinhalte nicht claimen.
9. **Doppelter `Load`-Aufruf im Detail-Fallback:** `AddStatementDetailsAsync` (`StatementDraftService.cs:366`) lädt die Datei erneut über die Factory — ein camt-ZIP ohne gebuchte Bewegungen würde zweimal entsichert gelesen (harmlose Mehrarbeit, kein Fehler).
10. **`AccountNumber` vs. `IBAN` im Header:** CSV-Parser setzt `IBAN` **und** `AccountNumber` auf die IBAN; MT940 setzt `AccountNumber` auf die rohe `:25:`-Kennung plus abgeleitete `IBAN`. Für camt liegt die IBAN direkt vor (`Rpt/Acct/Id/IBAN`) — keine mod-97-Ableitung nötig; Kontozuordnung läuft unverändert über `Account.Iban`/`AccountLinkedIbans` (`StatementDraftService.cs:1031` ff., `ClassifyHeader`).
</content>
