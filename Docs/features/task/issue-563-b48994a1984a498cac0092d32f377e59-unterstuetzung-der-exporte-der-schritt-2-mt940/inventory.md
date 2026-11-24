# Bestandsaufnahme — Schritt 2: Import der MT940-Textdatei (SWIFT)

Faktische Inventur des Ist-Zustands für den MT940-Import, ergänzend zur Projekt-Bestandsaufnahme
(`Docs/projects/task/issue-563-b48994a1984a498cac0092d32f377e59-unterstuetzung-der-exporte-der/inventory.md` + `inventory/`).
Diese Schritt-Inventur dokumentiert nur das **Delta seit der Projekt-Inventur** (Schritt 1 ist inzwischen gemergt)
sowie die für MT940 konkret relevanten Fundstellen. Stand: Branch
`task/issue-563-b48994a1984a498cac0092d32f377e59-unterstuetzung-der-exporte-der-schritt-2-mt940`,
HEAD `4d55ef72` (Merge `0c43cf5e` „Sparkasse-Umsatz-CSV", Feature `130c44ff`).

## Detaildokumente

- [inventory/interfaces.md](inventory/interfaces.md) — Einschleusspunkte mit Fundstellen (`Datei:Zeile`)
- [inventory/logic.md](inventory/logic.md) — Schritt-1-Vorbilder, Datenmodell-Mapping, Duplikaterkennung, Namenskonvention, Enum-Pfad
- [inventory/tests.md](inventory/tests.md) — Testmuster, Ausgangszustand (geführter Lauf + Projekt-Baseline), E2E-Infrastruktur

## Delta seit Projekt-Inventur (durch Schritt 1, Commit `130c44ff`)

| Änderung | Fundstelle |
|----------|------------|
| Neuer Dateityp `Sparkasse_Csv_StatementFile` (Erkennung: erste nicht-leere Zeile = vollquotierte CSV-Headerzeile mit Pflichtspalten) | `FinanceManager.Infrastructure/Statements/Files/Sparkasse_Csv_StatementFile.cs`:17–46 |
| Neuer Format-Helper `SparkasseCsvFormat` (Signatur, Quoting, `IsBlankLine` mit `U+FEFF`-Toleranz, `ParseTwoDigitYearDate` Pivot 49) | `FinanceManager.Infrastructure/Statements/Files/SparkasseCsvFormat.cs`:11–222 |
| Neuer Parser `Sparkasse_CSV_StatementFileParser` (headernamenbasiert, Gruppierung je `Auftragskonto`, nur „Umsatz gebucht") | `FinanceManager.Infrastructure/Statements/Parsers/Sparkasse_CSV_StatementFileParser.cs`:19–259 |
| **BOM-Erkennung vor NUL-Heuristik verschoben** (UTF-8/UTF-16-BOM wird jetzt vor der Binärablehnung geprüft — relevant für MT940-Dateien mit BOM) | `FinanceManager.Infrastructure/Statements/Files/TextStatementFile.cs`:55–80 |
| `IStatementFileParser`-Registrierung: `Sparkasse_CSV` an Position 7 **nach** `Backup_JSON` appended | `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs`:109 |
| `IStatementFile`-Registrierung: `Sparkasse_Csv` an Position 7 **nach** `Backup_JSON` appended | `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs`:147 |
| Konstruktor-Fallback-Parserliste: `Sparkasse_CSV` appended (weiterhin **ohne** `Sparkasse_PDF`) | `FinanceManager.Infrastructure/Statements/StatementDraftService.cs`:133–141 |
| Tests: 5 neue Unit-Testklassen + E2E-Klasse `SparkasseCsvImportPlaywrightTests` + `MassImportOrchestratorTests`-Erweiterung | `FinanceManager.Tests/Statements/Sparkasse_*.cs`, `FinanceManager.Tests.E2E/Tests/Import/` |

## Pipeline-Aufbau für diesen Schritt

Die bestehende Kette bleibt unverändert; MT940 dockt an denselben drei Stellen an wie Schritt-1-CSV:

```
byte[] (Upload/Massenimport/MCP)
  → StatementFileFactory.Load            (IStatementFile-Reihenfolge = DI-Registrierung)
  → alle IStatementFileParser.Parse      (null = nicht erkannt; erstes Result mit Movements gewinnt)
  → StatementParseResult(s)              (Header + Movements)
  → StatementDraftService.CreateDraftAsync → StatementDraft(+Entries, Splitting, Klassifikation)
  → Commit/Book                          (ImportFormat nur übergebene Metadaten-Marke)
```

Konkret neu zu schaffen (Namenskonvention siehe unten):

1. `Sparkasse_MT940_StatementFile : TextStatementFile` — `Load` prüft die SWIFT-Tag-Struktur
   (erste nicht-leere Zeilen: `:20:`-Blockanfang, `:25:`-Kontozeile; genaue Signatur ist Planungsgegenstand,
   muss so streng sein, dass beliebige Textdateien nicht beansprucht werden).
2. `Sparkasse_MT940_StatementFileParser : BaseStatementFileParser` — `Parse`/`ParseDetails`
   (eigenes Parsing; `TemplateStatementFileParser` ist **nicht** geeignet: seine Sektions-/Zeilen-Engine
   kann keine zeilenübergreifenden `:86:`-Unterfelder, die MT940 mitten im Token umbricht).
3. Ggf. interner Format-Helper analog `SparkasseCsvFormat` (z. B. `Mt940Format`: Tag-Erkennung,
   `:61:`-Zerlegung, `:86:`-Unterfeld-Extraktion mit Umbruch-Auflösung, mod-97-IBAN-Ableitung).
4. Registrierungen appended (Details [interfaces.md](inventory/interfaces.md) §3).

## Bestehende Konventionen (für MT940 verbindlich)

- **Erkennung über `null`:** `IStatementFile.Load` `false` / `IStatementFileParser.Parse` `null` = „nicht erkannt"; keine Exceptions, keine Teilergebnisse. `Sparkasse_CSV_StatementFileParser.Parse`:44–57 fängt alle Exceptions → `null`.
- **DI-Registrierung = Erkennungspriorität:** neue Typen werden **appended** (nach `Backup_JSON`), damit Bestandsformate ihre Priorität behalten. Kollisionsfreiheit in beide Richtungen ist per Test zu belegen (Muster: `Sparkasse_Csv_StatementFileTests_Load`:208–241 `FactoryLoad_*` mit Produktivreihenfolge).
- **All-or-nothing vs. Toleranz (Schritt-1-Präzedenzfall):** strukturell beschädigte Datensätze → `null` für die ganze Datei (kein Partial-Import); fachlich skippbare Zeilen (`Info != „Umsatz gebucht"`, hier: `N…`-Codes ohne Umsatzcharakter, `:60F:`/`:62F:`-Salden) → Satz auslassen; fehlende **optionale** Felder (`:86:`-Unterfelder `?30`/`?31`/`?32`, einzelne `?2x`) → Satz trotzdem erzeugen (Requirement §„Toleranz").
- **Ein `StatementParseResult` je Datei:** alle `:20:`-Tagesblöcke einer Datei werden zu **einem** Result gemergt (anders als die CSV-Gruppierung je `Auftragskonto` — Requirement: „Ein Ergebnis je Datei"). `EntryNumber` durchgehend 1..n.
- **Namenskonvention Bankname:** `MassImportOrchestrator.ResolveStatementService` (`MassImportOrchestrator.cs`:264–292) leitet den Banknamen per `Contains("Sparkasse")` aus dem **`IStatementFile`-Klassennamen** ab → Klasse muss `Sparkasse_*_StatementFile` heißen (`Sparkasse_MT940_StatementFile`), damit der Prüf-Dialog „Sparkasse" anzeigt. `ServiceKey` = `sparkasse`.
- **Kontozuordnung:** `CreateDraftHeader` (`StatementDraftService.cs`:1054–1077) matched `Header.IBAN` exakt gegen `Account.Iban`, dann `AccountLinkedIbans`; sekundär `ClassifyHeader` (`StatementDraftService.Classification.cs`:508–556) gegen `draft.AccountName` (= `Header.AccountNumber`) mit `Iban ==` bzw. `Iban.EndsWith` (genau 1 Treffer), danach Ein-Konto-Fallback. Die MT940-IBAN-Ableitung (mod-97 aus `:25:` `BLZ/Kto`) setzt `Header.IBAN`; `Header.AccountNumber` behält die Rohform `BLZ/Kontonummer` (Requirement).
- **Duplikaterkennung:** `ClassifyInternalAsync` (`StatementDraftService.Classification.cs`:184–246) markiert `AlreadyBooked` bei Gleichheit von `BookingDate.Date` + `Subject` (OrdinalIgnoreCase) + `Amount` (gegen `Postings` des erkannten Kontos und kontounabhängig gegen `StatementEntries`). Konsequenz: `Subject` muss stabil und **identisch zum CSV-Pendant** befüllt werden — `?20`-ff.-Unterfelder roh konkatieren (`MREF+E045409186905.12.20170001CRED+DE47ZZZ00000078566`), kein Trim/Normalize auf Einzelteile.
- **Commit-Metadaten:** `ImportFormat` wird dem Commit vom Aufrufer übergeben — `StatementDraftCommitRequest.Format` (`FinanceManager.Shared/Dtos/Statements/StatementDraftCommitRequest.cs`:9) via `POST …/commit` (`StatementDraftsController.cs`:549–555) bzw. MCP-Argument `importFormat` (`FmStatementDraftBookTool.cs`:96, `Enum.TryParse` dynamisch bei :221–224). Pipeline-seitig keine Formatableitung; UI-„Buchen" (`POST …/book`, :915) geht über `BookAsync` und erzeugt **keinen** `StatementImport` (nur `CommitAsync` :1429–1475 erzeugt `StatementImport` + `StatementEntry`).

## Test-Ausgangszustand

Geführt (diese Inventur): `dotnet test FinanceManager.Tests --filter "FullyQualifiedName~Statement"` →
**296 gesamt / 0 fehlgeschlagen / 0 übersprungen, „Bestanden!"**, Dauer ~36 s (Details [tests.md](inventory/tests.md)).

Projekt-Baseline (Projekt-Inventur §4, vor Schritt 1 bei `776ab2db`): Unit **2511**/0/0, Integration **179**/0/0,
E2E 176 ausgeführt mit 9 bekannten Fehlschlägen (überwiegend Playwright-Timeouts; inkl. der ING-href-Assertion
„/card/statement-drafts/" mit führendem Slash — korrekte Konvention ohne führenden Slash, so wie Schritt 1 es in
`SparkasseCsvImportPlaywrightTests.cs`:93 verwendet). Zwischenstand inkl. Schritt-1-Tests: ~2553 Unit-Tests
(Baseline 2511 + Schritt-1-Zuwachs — nicht neu gezählt; der `~Statement`-Filterlauf umfasst 296).

## Risiken / Hinweise für die Planung

- **`:86:`-Zeilenumbruch mitten im Unterfeld (Multiline-Tags):** in der Belegdatei wird `?2`…`?31` zeilenübergreifend
  getrennt (`…?2` + `1001…` = `?21` „001"; `?31` über `…542336` + `6608` = `DE38500105175423366608`). Die
  Umbruch-Auflösung muss **vor** der Unterfeld-Auswertung den Tag-Inhalt vervollständigen — naives
  zeilenweises `?NN`-Splitting scheitert. Regel: eine Fortsetzungszeile beginnt nicht mit `:NN:`-Tag und gehört
  zum vorigen Tag-Block; das Ende eines Blocks ist die `-`-Zeile.
- **`:61:`-Vorzeichenvarianten:** belegt ist `CR` vor dem Betrag. Nach MT940-Spezifikation existieren neben
  `C`/`D` auch Reversal-Marken `RC`/`RD`/`EC`/`ED` und optionale Funds-Code-Zeichen — `CR` (Credit + Funds-Code
  `R`) von `RC` (Reversal Credit) unterscheiden; Requirement verlangt tolerante Behandlung der Varianten.
  Reversal-Logik (Vorzeichenumkehr) ist im Plan zu entscheiden/dokumentieren.
- **`N…`-Codes ohne Umsatzcharakter:** Requirement §„Feld-Mapping" — `:61:`-Sätze, deren
  Transaktionsschlüssel keinen Umsatz kennzeichnet, sind keine Einträge. Die konkrete Positiv-/Negativliste der
  Schlüssel ist im Plan festzulegen (Beleg enthält nur `N071`).
- **Encoding:** Beispieldatei ist reines ASCII (909 Byte, verifiziert `file`/Byte-Scan) → strikte UTF-8-Prüfung in
  `TextStatementFile.Load` akzeptiert sie (ASCII ⊂ UTF-8). CRLF wird von `ReadContent` gesplittet
  (`TextStatementFile.cs`:168, `"\r\n"`/`"\n"`, `StringSplitOptions.None` — Leerzeilen bleiben erhalten).
- **Führende Leerzeile + Dateiende `-` ohne Zeilenumbruch:** verifiziert per Byte-Scan (`\r\n` zu Beginn,
  `…\r\n-` am Ende). `ReadContent` liefert die führende Leerzeile als leeren String und das abschließende
  `-` als letzte Zeile — Erkennung und Blockende-Behandlung müssen beides tolerieren (vgl.
  `SparkasseCsvFormat.IsBlankLine`-Muster für die Blank-Line-Toleranz).
- **`:25:` ohne IBAN:** `Header.IBAN` muss per mod-97 aus `BLZ` + 10-stelliger Kontonummer abgeleitet werden
  (`40050150/0454091869` → `DE60400501500454091869`, verifiziert). Schlägt die Ableitung fehl (kein `BLZ/Kto`-Schema,
  keine deutsche IBAN ableitbar), bleibt `Header.IBAN` leer — `ClassifyHeader` greift dann über
  `AccountName`/`EndsWith` (Achtung: `Iban.EndsWith("40050150/0454091869")` kann nie matchen;
  ob `Header.AccountNumber` die Rohform oder nur die Kontonummer trägt, beeinflusst den EndsWith-Fallback —
  Requirement schreibt die Rohform `BLZ/Kontonummer` vor).
- **Monats-Splitting:** die drei Umsätze der Belegdatei liegen in drei Kalendermonaten. Mit User-Setting
  `ImportSplitMode.Monthly` entstünden **drei** Drafts; „ein StatementDraft" gilt unter dem Default
  `MonthlyOrFixed` (Schwelle 250 ≫ 3). Akzeptanztests müssen das Setting berücksichtigen (Default-Nutzer
  reicht aus; Split-Verhalten bleibt unverändert bestehende Logik).
- **Mehrfach-`:25:`-Konten in einer Datei:** Beleg hat identisches `:25:` in allen Blöcken; für abweichende
  Konten je Block ist im Plan zu entscheiden (naheliegend: Gruppierung je `:25:` analog der CSV-
  `Auftragskonto`-Gruppierung — „ein Ergebnis je Datei" ist für den Belegfall bindend).
- **Enum-Wert appenden:** `ImportFormat` (`ImportFormat.cs`:6–15) wird um `Mt940 = 4` **am Ende** ergänzt —
  `StatementImport.Format` persistiert EF-seitig als `int` (kein `HasConversion`, `AppDbContext.cs`:547–551),
  `StatementImportBackupDto` serialisiert den Enum-Wert (Backup-Kompatibilität). `EnumCoverageTests`
  `ImportFormat_Values` (`EnumCoverageTests.cs`:243–248) muss das Member assertieren, sonst schlägt der Test fehl.
- **resx-Befund verifiziert:** `ImportFormat` hat **keine** UI-Anzeigetexte — keine resx-Schlüssel für
  Enum-Member vorhanden (Volltextsuche über `FinanceManager.Web/Resources` + Razor: nur
  `Validation_Message_InvalidDateFormat` in `Pages.resx`:2262; `ServiceDisplayName` im Massenimport-Dialog
  ist ein hartcodierter Codewert, `Home.razor`:100). Die MCP-Fehlermeldung baut die Werteliste dynamisch aus
  `Enum.GetNames` (`FmStatementDraftBookTool.cs`:224) → kein resx-Bedarf für `Mt940`.
- **Nicht-erkannt-Pfad bei 0 Umsätzen:** eine MT940-Datei, die der `IStatementFile`-Typ beansprucht, aber keine
  `:61:`-Sätze liefert, erzeugt konventionsgemäß `null` → Einzelupload läuft in `AddStatementDetailsAsync`
  ins Leere (kein Draft), Massenimport meldet `Unknown` („File type could not be recognized") — identisch zum
  CSV-Verhalten bei ausschließlich ungebuchten Zeilen; kein neuer Pfad nötig.
- **Kein Eingriff in Bestandscode:** Klassifikation, Buchung, Draft-Datenmodell, Upload-UI, `Sparkasse_PDF`-Pfad
  und Schritt-1-CSV bleiben unverändert; AGENT.md-Pflichten (Backup-Vollständigkeit) greifen nicht — es kommen
  keine persistierten Felder hinzu. EF-Migration entfällt (Enum-Wert ist keine Schemaänderung).
