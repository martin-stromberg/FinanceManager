# Planprüfung — Schritt 2 (MT940-Import)

**Ergebnis: vollständig**

Geprüft: `plan.md` (Stand Branch `task/issue-563-…-schritt-2-mt940`) gegen `requirement.md`,
`inventory/` (`interfaces.md`, `logic.md`, `tests.md`, `inventory.md`), Projektplan Schritt 2
(`Docs/projects/task/issue-563-…/project-plan.md`:51–77), Belegdatei
`_scraptchpad/20261121-454091869-umsMT940.TXT` (Byte-Scan, 909 Bytes, ASCII, CRLF) und den
Referenz-Code. Prüfdatum: 2026-11-24.

## Befundliste

### 1. Vollständigkeit gegen requirement.md

Alle Akzeptanzkriterien (requirement.md:65–73) sind je auf konkrete Plan-Schritte und benannte
Tests gemappt — die Akzeptanzszenarien-Tabelle (plan.md:288–296) deckt alle 9 Kriterien
lückenlos ab:

| Anforderung | Plan-Fundstelle | Test-Nachweis |
|-------------|------------------|----------------|
| Erkennung über Tag-Struktur, generisch, Leerzeilen-Toleranz | Design „Erkennungssignatur" (plan.md:39), Ausschluss 5/6 | `Load_ShouldReturnTrue_*`, `Load_ShouldReturnFalse_*`, `FactoryLoad_*` |
| Ein `StatementParseResult`/Draft je Datei | Scope-Tabelle (plan.md:13), „Ergebnis-Modell" (plan.md:46) | `Parse_ShouldReturnSingleResult_ForMultipleBlocks`, `…PreserveFileOrder_AndNumberEntries`, `CreateDraftAsync_ShouldCreateSingleDraft_*` |
| `:61:`-Feldmapping (`YYMMDD`/`MMDD`, Dezimalkomma, `C`/`D`, `N`-Code-Filter) | plan.md:41–44, Validierungsregeln :142–147 | `…_FieldMapping`-Suite, `Parse_ShouldApplyDebitCreditSign`, `Parse_ShouldSkipTag61_WhenNonNCode` |
| `:86:`-Zuordnung `?00`/`?20`ff/`?32`, Multiline | plan.md:40, :45 | `Parse_ShouldMapAllFields_ForEvidenceRecord`, `Parse_ShouldReconstructWrappedSubfields` |
| Toleranz fehlender `:86:`-Unterfelder / fehlendem `:86:` | plan.md:16, :148 | `Parse_ShouldProduceMovement_WhenTag86Missing`, `…WhenOptional86SubfieldsMissing` |
| Salden keine Einträge | plan.md:49, :150 | `Parse_ShouldNotProduceEntries_ForBalanceAndMetaTags` |
| mod-97-IBAN-Ableitung + Fallback | plan.md:47, :149 | `TryDeriveGermanIban_*`, `Parse_ShouldSetHeaderFields_FromTag25`, `…WithoutDetectedAccount` |
| Bankname „Sparkasse" im Massenimport | plan.md:36 | `ProcessAsync_ShouldReportAccountStatement_WithBankSparkasse_ForSparkasseMt940` |
| `ImportFormat.Mt940` + `EnumCoverageTests` + resx-Prüfung | plan.md:51, Umsetzung Schritt 4 | `EnumCoverageTests.ImportFormat_Values`-Ergänzung; resx-Bedarf verifiziert negativ (keine `ImportFormat`-Schlüssel in `FinanceManager.Web/Resources`, `ServiceDisplayName` ist Codestring `Home.razor`:100, MCP baut Liste dynamisch `FmStatementDraftBookTool.cs`:224) |
| Hilfedoku | plan.md:120–125 | `beschreibung.md`, `ablauf-anwender.md` (inkl. Korrektur der „derzeit nicht erkannt"-Aussage Z. 17), `ablauf-technisch.md`, `business-rules.md` (Z. 54), `changes.log`, `Docs/RELEASE_NOTES.md` |
| Duplikate → `AlreadyBooked` | plan.md:73–76 | `…ShouldMarkAlreadyBooked_WhenMatchingEntryExists`, E2E `…_Reimport_ShouldMarkDuplicates` |
| Kollisionsfreiheit beide Richtungen | Kollisionsmatrix plan.md:159–162 | `FactoryLoad_ShouldStillResolveExistingTypes_ForForeignFiles` + Parser-`null`-Tests |

Alle Einschleusspunkte erfasst: DI×3 (`ServiceCollectionExtensions.cs`:109 Parser / :147
`IStatementFile`, `StatementDraftService.cs`:133–141 Fallback-Liste — Fallback-Liste greift
nachweislich nur bei fehlender Injektion, `:133`), Enum (`ImportFormat.cs`, `Mt940 = 4`
appended — korrekt, `StatementImport.Format` hat kein `HasConversion`,
`AppDbContext.cs`:547–551), `EnumCoverageTests.cs`:243–248, Hilfedoku, `changes.log`,
`RELEASE_NOTES.md`. MCP-Commit-Pfad (`FmStatementDraftBookTool.cs`:96, :221–224) benötigt
nachweislich keine Änderung (`Enum.TryParse` + `Enum.GetNames` dynamisch).
Offene Punkte im Plan: 0 (Envelope-Frage 2026-11-24 mit Auftraggeber entschieden, Ausschluss 6).

### 2. Korrektheit technischer Annahmen (gegen Code verifiziert)

- **Belegdatei stimmt mit Plan überein** (Byte-Scan): beginnt mit CRLF-Leerzeile, drei
  `:20:`-Blöcke je mit `:25:`/`:28C:`/`:60F:`/`:61:`/`:86:`/`:62F:`/`-`, endet mit `-` ohne
  EOL; `:86:`-Umbrüche `…?2`␍␊`1001?22…` (→ `?21`=`001`) und `?31…542336`␍␊`6608` (→
  `DE38500105175423366608`) exakt wie angenommen; `:61:`-Marke `CR` = `C`+Funds-Code `R`.
- **Signatur kollisionsfrei**: „erste nicht-leere Zeile `:20:` + `:25:` + `:60F:`/`:60M:` im
  ersten Block" — gegen alle Bestandsformate verifiziert: `Sparkasse_Csv_StatementFile`
  (quotierter Header, `TryGetHeaderIndexMap` lehnt `:20:` ab), `ING_Csv_StatementFile`
  (`Bank;ING` in ersten 10 Zeilen, `ING_Csv_StatementFile.cs`:27–33 — `INGDDEFFXXX` im
  `:86:`-Inhalt matcht nicht), `Backup_JSON_StatementFile` (`JsonDocument.Parse` der ersten
  Zeile wirft bei leerer Zeile bzw. `:20:` → `false`, `ING_Csv_StatementFile.cs`:54–71),
  PDF-Typen (Binärablehnung). Parserseitig sind alle Bestandsparser typgeprüft
  (`CanParse` auf konkrete Typen in ING/Wuestenrot/Barclays/Sparkasse-PDF-Parsern, `is not`
  in `Sparkasse_CSV_StatementFileParser.cs`:44); `Backup_JSON_StatementFileParser` hat keinen
  Typecheck, scheitert aber nachweislich an `JsonSerializer` → `catch` → `null`.
- **`BaseStatementFileParser` passt**: existiert mit abstraktem `Parse`/`ParseDetails` +
  Logging-Helfern; Schritt-1-Vorbild `Sparkasse_CSV_StatementFileParser :
  BaseStatementFileParser` bestätigt. `TemplateStatementFileParser` korrekt verworfen
  (zeilenbasierte Engine kann keinen Token-Umbruch).
- **`InternalsVisibleTo` vorhanden**: `FinanceManager.Infrastructure.csproj`:12 → `internal
  static SparkasseMt940Format` ist direkt testbar; `SparkasseCsvFormat.IsBlankLine`
  (`SparkasseCsvFormat.cs`:43–44) ist `internal static` gleicher Assembly — Wiederverwendung
  korrekt.
- **Namenskonvention verifiziert**: `MassImportOrchestrator.ResolveStatementService`
  (`MassImportOrchestrator.cs`:264–292) wertet `statementFile.GetType().Name` (:248) per
  `Contains` (OrdinalIgnoreCase) aus — Reihenfolge Wuestenrot → **Sparkasse** (:271–274) →
  Barclays → ING → Backup. `Sparkasse_MT940_StatementFile` enthält keinen der übrigen
  Marker → „Sparkasse" eindeutig (kein `_`-Split, `Contains` — Plan beschreibt das korrekt).
- **`EnumCoverageTests`**: `ImportFormat_Values` (:243–248) assertiert vollständige
  Memberliste via `AssertValues<>` → `Mt940`-Ergänzung ist Pflicht und geplant.
- **Jahresregel konsistent**: `MMDD` > Valuta-`MMDD` → Vorjahr bildet den Beleg korrekt ab
  (`0901`≤`0902`, `1001`≤`1002`, `1102`≤`1103` → Gleichjahr) und deckt den Standard-
  Jahreswechsel (Buchung Dez., Valuta Jan.) ab; Restrisiko (Buchung nach Valuta) dokumentiert
  (plan.md:165) + Theory-Test.
- **mod-97-Beispiel nachgerechnet**: `40050150`/`0454091869` → BBAN `400501500454091869`,
  `98 − (BBAN+„131400" mod 97)` = 60 → `DE60400501500454091869` — stimmt exakt.
- **`ReadContent`/`TextStatementFile`**: Split auf `"\r\n"`/`"\n"` mit
  `StringSplitOptions.None` (:168) liefert führende Leerzeile als leere Zeile und `-` ohne
  EOL als letzte Zeile — Plan-Annahme korrekt; Encoding-Stufen (BOM → strikt UTF-8 →
  cp1252/850/28591/437-Round-Trip → permissiv) wie beschrieben (:55–140).
- **Verbindliche Projektplan-Vorgaben eingehalten**: generische Erkennung ohne
  Institutsbindung (Ausschluss 5), ein Ergebnis je Datei, mod-97-IBAN, keine
  Bestandsänderung (Ausschlüsse 2/4), Reihenfolge appended (DI :109/:147 verifiziert),
  `ImportFormat`-Entscheidung (Projektplan „Offene Punkte" Nr. 3 → Ausschluss 8),
  `N`-Code-Regel und `C`/`D`-Vorzeichen umgesetzt.
- **Scope**: keine unerwünschten Nebenänderungen geplant; Ausschlüsse 1–9 bestätigt und
  begründet (kein camt, keine Schritt-1-/PDF-Änderung, keine Datenmodell-/Klassifikations-/
  UI-Änderung, kein Envelope-Support, keine automatische Formatableitung, Pivot-Regel
  konsistent zu `TwoDigitYearPivot` = 49, `SparkasseCsvFormat.cs`:54).

### 3. Hinweise (keine Lücken — betroffene Fälle landen im definierten Neutralpfad bzw. sind dokumentierte Entscheidungen)

1. **BOM/`U+FEFF`-Rest auf der ersten Tag-Zeile nicht adressiert**: `TextStatementFile`
   dekodiert BOM-Dateien, der `U+FEFF`-Rest verbleibt aber am Anfang der ersten decodierten
   Zeile; das Schritt-1-Vorbild toleriert ihn explizit in der Signatur
   (`TrySplitQuotedCsvLine` skippt `U+FEFF`, `SparkasseCsvFormat.cs` ~:84, mit BOM-Tests
   `Sparkasse_Csv_StatementFileTests_Load.cs`:185–200). Der Plan verankert `^:\d{2}[A-Z]?:`
   ohne FEFF-Toleranz → eine BOM-führende MT940-Datei läuft in den „nicht erkannt"-Pfad
   (neutral, kein Fehl-Import). Empfehlung: FEFF-Toleranz in `IsTagLine`/Signatur analog
   Schritt 1 vorsehen oder bewusst als Ausschluss + Negativtest dokumentieren — aktuell
   weder entschieden noch testseitig gepinnt.
2. **`?33`/`?34` über Beleg hinaus**: Plan hängt `?34` an `PostingDescription` und `?33` an
   `Counterparty` (plan.md:45) — weder im Beleg noch im Requirement enthalten. Dokumentiert,
   harmlos (kein Datenmodell-Eingriff); die Testliste enthält keinen dedizierten
   `?33`/`?34`-Fall — ggf. in `Parse_ShouldMapAllFields`/`?NN`-Theory mit abdecken.
3. **`PeriodStart`/`PeriodEnd` ohne Assertion**: Ergebnis-Modell (plan.md:46) spezifiziert
   beide aus erstem `:60:`/letztem `:62:`; kein Test in der Tabelle assertiert sie — kleine
   Testergänzung naheliegend (Requirement fordert sie nicht zwingend).
4. **Nur-LF-Datei**: `ReadContent` splittet `\n` — funktional abgedeckt; die Inline-Tests
   sind auf CRLF festgelegt. Ein LF-only-Fall wäre eine billige Theory-Ergänzung.
5. **Führender Whitespace auf Tag-Zeilen** (`␣:20:`) wird nicht toleriert (`^`-Anker) —
   Beleg enthält keinen; „sonstige Whitespace-Toleranzen" (requirement.md:40) ist weit
   genug ausgelegt, landet aber im Neutralpfad. Bewusste Strenge vertretbar.
6. **Referenz-Kleinigkeiten**: E2E-428-Retry liegt bei `SparkasseCsvImportPlaywrightTests.cs`:256
   (Plan nennt :253–264 — Bereich stimmt); Zeilenangaben sonst verifiziert exakt.
