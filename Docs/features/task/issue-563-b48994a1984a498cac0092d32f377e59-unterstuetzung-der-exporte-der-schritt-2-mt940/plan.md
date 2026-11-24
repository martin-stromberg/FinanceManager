# Umsetzungsplan: Schritt 2 — Import der MT940-Textdatei (SWIFT)

## Übersicht

Die bestehende Kontoauszugs-Import-Pipeline (`IStatementFile` → `IStatementFileParser` → `StatementParseResult` → `StatementDraft` → Klassifikation/Buchung) wird um den MT940-Textexport der Sparkasse (`.TXT`, SWIFT-Tag-Struktur) erweitert. Ein neuer `TextStatementFile`-Ableger `Sparkasse_MT940_StatementFile` erkennt die Dateien an ihrer SWIFT-Blockstruktur (`:20:`/`:25:`/`:60`); ein neuer `BaseStatementFileParser`-Ableger `Sparkasse_MT940_StatementFileParser` parst die `:61:`-Umsatzsätze samt zeilenübergreifenden `:86:`-Narrativfeldern und führt alle Tagesblöcke einer Datei zu **einem** `StatementParseResult` zusammen. Die fehlende IBAN wird aus `:25:` `BLZ/Kontonummer` per mod-97-Verfahren abgeleitet. `ImportFormat` erhält das neue Member `Mt940` (= 4, appended). Betroffen sind `FinanceManager.Infrastructure/Statements/Files/`, `…/Parsers/`, `ServiceCollectionExtensions.cs`, `StatementDraftService` (Fallback-Parserliste), `FinanceManager.Shared/Dtos/Statements/ImportFormat.cs`, `FinanceManager.Tests/Statements/`, `FinanceManager.Tests/Common/EnumCoverageTests.cs`, `FinanceManager.Tests.E2E/Tests/Import/` und `Docs/help/kontoauszuege-und-import/`.

## Scope-Klärung

Verbindliche fachliche Abgrenzung vor der Umsetzung — übernommen bzw. konkretisiert aus `requirement.md` und Projektplan Schritt 2:

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Eine hochgeladene MT940-Textdatei; fachlich „ein Export je Datei" — alle `:20:`-Tagesblöcke werden zu **einem** `StatementParseResult` zusammengeführt (kein Entwurf je Tagesblock). `EntryNumber` durchgehend 1..n in Dateireihenfolge |
| Auslösende Ereignisse | Nutzeraktion: Einzelupload (`POST /api/statement-drafts/upload`, `#Import` im UI) oder Massenimport (`POST /api/statement-drafts/mass-import`). Kein automatisierter Abruf |
| Erwartete Wirkung | `StatementDraft` mit allen Umsätzen aller Tagesblöcke: `BookingDate` aus dem `MMDD`-Buchungsdatum, `ValutaDate` aus dem `YYMMDD`-Valutadatum, `Amount` mit `C`/`D`-Vorzeichen (Dezimalkomma), `PostingDescription` aus `:86:` `?00`, `Subject` aus `:86:` `?20`ff. (roh konkatatiert, bytegleich zum CSV-`Verwendungszweck`), `RecipientName` aus `?32`(ff.), `CurrencyCode` aus `:60:`; automatische Kontozuordnung über die mod-97-abgeleitete `Header.IBAN`; im Massenimport-Prüf-Dialog `AccountStatement` mit Bank „Sparkasse" |
| Umgang mit fehlenden Objekten | Konto ohne IBAN-Treffer: `DetectedAccountId` bleibt `null` → bestehender Zuordnungsdialog; schlägt zusätzlich die IBAN-Ableitung fehl (`:25:` nicht im `BLZ/Kto`-Schema), bleibt `Header.IBAN` leer und `ClassifyHeader` greift über `AccountName` = `BLZ/Kontonummer`-Rohform (`Iban ==`/`EndsWith`, danach Ein-Konto-Fallback). Fehlende optionale `:86:`-Unterfelder (`?30`/`?31`/`?32`, einzelne `?2x`, `?10`, `?00`) und ganz fehlendes `:86:`: Satz wird mit den vorhandenen Angaben erzeugt, nicht verworfen. Datei passt auf kein Format: `null`-Rückgabe → „nicht erkannt"-Pfad |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Kein camt.052-ZIP-Import | Entwicklungsschritt 3 des Projektplans | bestätigt |
| 2 | Keine Änderung an der Schritt-1-CSV-Implementierung (`Sparkasse_Csv_StatementFile`, `Sparkasse_CSV_StatementFileParser`) und am bestehenden `Sparkasse_PDF`-Pfad | Projektvorgabe „Keine Änderungen an Bestandslogik" | bestätigt |
| 3 | Keine Riester-spezifische Fachlogik bzw. -Erkennung — die Bewegungen laufen als gewöhnliche Umsätze in die bestehende Klassifikation | Projektvorgabe: Erkennung über Dateistruktur, nicht über Verwendungszweck-Inhalt | bestätigt |
| 4 | Keine Änderungen an Klassifikation, Duplikaterkennung (`BookingDate` + `Subject` + `Amount`), Buchungslogik, Draft-Datenmodell oder Upload-UI | Projektvorgabe; keine neuen persistierten Felder → AGENT.md-Backup-Regeln greifen nicht; keine EF-Migration (`ImportFormat.Mt940` ist reine Enum-Erweiterung, `int`-Persistenz) | bestätigt |
| 5 | Keine institutsspezifische Erkennung (kein Abgleich auf BIC `WELADED1MST`, BLZ `40050150` o. ä.) | Projektvorgabe: generische Erkennung über SWIFT-Tag-Struktur — funktioniert für MT940-Exporte generell | bestätigt |
| 6 | Keine Unterstützung der SWIFT-Nachrichtenhülle (`{1:F01…}{2:…}{4:`-Envelope, `:-{4:`-Blöcke, `:NS:`-Header): Dateien, die nicht mit der reinen `:20:`-Tag-Struktur beginnen, werden **nicht** beansprucht und landen im „nicht erkannt"-Pfad | Belegte Sparkasse-Exporte enthalten ausschließlich die Plain-Tag-Form (`_scraptchpad/*-umsMT940.TXT`); eine Envelope-Toleranz würde die Signatur lockern (Vorab-Suche nach `:20:` statt erster Zeile) und ist spekulativ ohne Belegdatei. Fachlich vertretbar, weil „nicht erkannt" der definierte Neutralpfad ist; erweiterbar, falls später ein Envelope-Beleg vorliegt | bestätigt (Auftraggeber 2026-11-24) |
| 7 | Gegenpartei-BIC (`?30`) und Gegenkonto (`?31`) werden gelesen, aber nicht in den Entwurf übernommen | `StatementMovement`/`StatementDraftEntry` besitzen kein Gegenkonto-Feld; Datenmodell-Änderungen sind ausgeschlossen (Ausschluss 4) — analog Schritt-1-Ausschluss (Gegenkonto-Spalten der CSV) | bestätigt |
| 8 | Keine automatische `ImportFormat`-Belegung in der Pipeline: `ImportFormat.Mt940` ist Commit-Metadatum, das der Aufrufer übergibt (`StatementDraftCommitRequest.Format` via `POST …/commit`, MCP-Argument `importFormat` — `Enum.TryParse` akzeptiert neue Member automatisch). Ein `StatementDraft.DetectedFormat`-Feld **existiert nicht** (Code-Suche ohne Treffer); der UI-„Buchen"-Pfad (`POST …/book` → `BookAsync`) überträgt ohnehin kein Format und erzeugt keinen `StatementImport` | Verbindliche Projektentscheidung (project-plan.md „Offene Punkte" Nr. 3): kein Ableitungsbau — Mechanismus in `inventory/logic.md` §5 verifiziert | bestätigt |
| 9 | Zweistellige Jahre (`YYMMDD`) folgen derselben festen Pivotregel wie Schritt 1 (`JJ ≤ 49` → 20xx, `JJ ≥ 50` → 19xx); Daten ab 2050 würden ins 20. Jahrhundert gelegt | Feste, dokumentierte Pivotregel (Konsistenz mit `SparkasseCsvFormat.TwoDigitYearPivot` und der impliziten `de-DE`-Semantik der Template-Parser) — bewusste, dokumentierte Grenze | bestätigt |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Dateityp-Namenskonvention | `Sparkasse_MT940_StatementFile` in `Files/` (Ableitung von `TextStatementFile`) | „Sparkasse" im Klassennamen ist Pflicht, damit `MassImportOrchestrator.ResolveStatementService` (`MassImportOrchestrator.cs`:271–274) `Contains("Sparkasse")` → `("sparkasse", "Sparkasse")` greift; der Name enthält weder `Wuestenrot`/`Barclays`/`ING`/`Backup` — die Prüfreihenfolge trifft eindeutig |
| Parser-Name / -Basis | `Sparkasse_MT940_StatementFileParser`, Ableitung von `BaseStatementFileParser` — **nicht** `TemplateStatementFileParser` | Die Template-Engine arbeitet zeilen-/sektionsbasiert (`keyvalue`/`table`) und kann keine `:86:`-Unterfelder auflösen, die mitten im Token zeilenumgebrochen werden (`?2` + `1001…` = `?21` „001") — eigenes Tag-Aggregations-Modell nötig |
| Formathelfer | `internal static class SparkasseMt940Format` in `FinanceManager.Infrastructure/Statements/Files/` | Einzige Quelle der Formatsignatur und Zerlegung: Tag-Zeilen-Erkennung (`^:\d{2}[A-Z]?:`), Tag-Extraktion, `:61:`-Satz-Zerlegung, `:86:`-Unterfeld-Auflösung, `YYMMDD`-Datumsprüfung mit Pivotregel, mod-97-IBAN-Ableitung. Geteilt von `Sparkasse_MT940_StatementFile.Load` und dem Parser; `internal` ist per `InternalsVisibleTo` (`FinanceManager.Infrastructure.csproj`:12) direkt testbar. `SparkasseCsvFormat.IsBlankLine` wird für die Leerzeilen-Toleranz **wiederverwendet** (gleiche Assembly) |
| Erkennungssignatur (`Load`) | `base.Load` (Encoding/Binär-Erkennung) **+** auf den decodierten Zeilen: (1) erste nicht-leere Zeile muss ein `:20:`-Tag sein; (2) bis zum ersten Blockende (`-`-Zeile) bzw. EOF muss eine `:25:`-Tag-Zeile vorkommen; (3) bis dahin auch eine `:60F:`- oder `:60M:`-Tag-Zeile | `:`-Tag-Struktur am Zeilenanfang ist für Text-/CSV-/JSON-Dateien praktisch eindeutig; das Trio `:20:`+`:25:`+`:60` im ersten Block ist strikt genug, dass beliebige Texte, Sparkasse-CSVs (quotierte Header), ING-CSVs (`Umsatzanzeige;`), Backup-JSON (`{`) und PDFs (Binärablehnung vorab) nicht beansprucht werden. Führende Leerzeilen (Belegdatei beginnt mit CRLF-Leerzeile) und ein abschließendes `-` ohne Zeilenumbruch werden toleriert (`ReadContent` liefert beides als Zeilen) |
| Zeilen→Tag-Aggregation | Ein Tag beginnt mit einer `:NN:`-Zeile (`^:\d{2}[A-Z]?:` — deckt `:20:`, `:25:`, `:28C:`, `:60F:`, `:61:`, `:62F:`, `:86:` ab); jede folgende Nicht-Tag-/Nicht-`-`-Zeile wird **ohne Trennzeichen** an den laufenden Tag-Inhalt angehängt; eine Zeile mit exakt `-` (getrimmt) beendet den Block; Leerzeilen werden global übersprungen | Der Beleg bricht `:86:` mitten im Unterfeld-Token um (`…?2` + `1001?22…` → `?21` = „001"); nur trennzeichenloses Zusammenfügen rekonstruiert das Token exakt — ein `\r\n`- oder Leerzeichen-Join würde `?21` zerstören. Dieselbe Regel gilt uniform für alle Tags; unbelegte `:61:`-Fortsetzungszeilen (Supplementary Details) werden dadurch in den ignorierten Referenzteil geklebt und schaden keinem Zielfeld |
| `:61:`-Zerlegung | Positionsbasiert auf dem zusammengefügten Inhalt: `YYMMDD` (6 Ziffern, Pflicht) → Valutadatum; optionales `MMDD` (nächste 4 Zeichen Ziffern → Buchungsdatum-Teil; weniger als 4 Ziffern vor der Marke = struktureller Fehler); Marke 1–2 Buchstaben: `RC`/`RD`/`EC`/`ED` (Zwei-Zeichen-Marken zuerst prüfen), sonst `C`/`D` + optionaler einstelliger Funds-Code-Buchstabe (Buchstabe ≠ Ziffer direkt vor dem Betrag); Betrag `Ziffern+[,]Ziffern+` mit Dezimalkomma (ohne Tausenderpunkt, `de-DE`-Semantik); Transaktionscode `N` + 3 alphanumerische Zeichen (z. B. `N071`); Referenzteil (`16x` bis `//`-Bankreferenz oder Ende) wird verworfen | Beleg `2611031102CR139,00N071NONREF`: `261103` Valuta + `1102` Buchung + `C` + Funds-Code `R` + `139,00` + `N071` + `NONREF`. `CR` (Credit + Funds-Code `R`) vs. `RC` (Reversal Credit) ist nur bei Zwei-Zeichen-Marken-vor-Ein-Zeichen-Auswertung eindeutig |
| Vorzeichen- und Markenregel | `C` → `+Betrag`, `D` → `−Betrag`; **`RC` → `−Betrag`** (Reversal einer Gutschrift = Belastung), **`RD` → `+Betrag`** (Reversal einer Belastung = Gutschrift); `EC`/`ED` (Expected/vorgemerkt) → **kein Eintrag** (Skip mit `LogInformation`) | Standard-Reversal-Semantik des MT940-Formats; im Beleg treten ausschließlich `C`-Marken auf, die Entscheidung ist dokumentiert und per Theory-Test gepinnt. `EC`/`ED` sind keine gebuchten Umsätze und fallen unter die „nur gebuchte Umsätze"-Regel |
| Transaktionscode-Regel („N-Codes ohne Umsatzcharakter") | Positivliste: Code = `N` + 3 alphanumerische Zeichen → Eintrag. Negativliste: nicht-`N`-Präfixe (`S`, `F`, sonstige) und die `E`-Marken `EC`/`ED` → kein Eintrag (Skip mit `LogInformation`). Innerhalb der `N`-Familie gibt es **keine** Negativliste — alle `Nxxx` gelten als umsatzwirksam | Konkrete Festlegung der Requirement-Regel; der Beleg enthält nur `N071`. Es sind keine umsatzlosen `N`-Codes dokumentiert; bleibt eine Bank-interne Nicht-Umsatz-Kennzeichnung später bekannt, ist die Positivliste punktuell einzugrenzen (Risiken) |
| Jahreszuordnung des `MMDD`-Buchungsdatums | `BookingYear = ValutaYear`; ist `(MM,DD)` des Buchungstags **größer** als `(MM,DD)` des Valutatags, wird `BookingYear = ValutaYear − 1` gesetzt (Jahreswechsel: Valuta `260103` + Buchung `1231` → 31.12.2025). Fehlt `MMDD`, gilt `BookingDate = ValutaDate` | Die `MMDD`-Angabe trägt kein Jahr; im Beleg liegt der Buchungstag stets vor/bei der Valuta (z. B. `0901`/`0902`). Die Regel bildet den einzig belegten Jahreswechsel-Fall (Buchung Dezember, Valuta Januar) korrekt ab und ändert am Gleichjahr-Fall nichts. Mit zwei Theory-Fällen gepinnt |
| `:86:`-Unterfeld-Auflösung | Auf dem zeilenübergreifend zusammengefügten Inhalt: optionaler führender Geschäftsvorfallcode (3 Ziffern direkt vor dem ersten `?`, z. B. `166` — gelesen, ungenutzt); danach `?NN`-Segmente — **Segmentgrenze ist `?` + 2 Ziffern**, Inhalt läuft bis zur nächsten `?NN`-Marke oder zum Ende. Mapping: `?00` → `PostingDescription` (Buchungstext; optionales `?34` wird per Leerzeichen angehängt), `?20`–`?29` in Reihenfolge **ungetrimmt konkatatiert** → `Subject`, `?30` BIC (gelesen, ungenutzt), `?31` Konto/IBAN (gelesen, ungenutzt), `?32` + `?33` konkatatiert → `Counterparty`. `:86:` ohne vorangehendes `:61:` im selben Block → ignoriert (Warnung); fehlendes `:86:` → `Subject` = `string.Empty`, `PostingDescription`/`Counterparty` = `null` | Bytegleichheit des `Subject` mit dem CSV-`Verwendungszweck` (`MREF+E045409186905.12.20170001CRED+DE47ZZZ00000078566`) ist Voraussetzung der formatübergreifenden Duplikaterkennung (`BookingDate` + `Subject` + `Amount`); der Umbruch ist deshalb exakt zu rekonstruieren — kein Trim/Normalize der Einzelteile. `?20`-`?29` deckt alle Verwendungszweck-Teilfelder des Sparkasse-Exports ab |
| Ergebnis-Modell | Genau **ein** `StatementParseResult` je Datei: `Header.AccountNumber` = `:25:`-Rohwert (`40050150/0454091869`), `Header.BankCode` = BLZ-Anteil vor `/` (soweit parsebar), `Header.IBAN` = abgeleitete IBAN oder `null`, `Header.PeriodStart`/`PeriodEnd` = Datum des ersten `:60:`- bzw. letzten `:62:`-Tags (soweit parsebar), `Description` leer. Movements aller Blöcke in Dateireihenfolge, `EntryNumber` 1..n. Weicht ein späteres `:25:` vom ersten ab: `LogWarning`, Einträge werden trotzdem zusammengeführt (kein Mehr-Result) | Requirement „Ein Ergebnis je Datei" ist bindend; der belegte Export enthält identische `:25:`-Werte je Block. Die Devianz-Regel (erste `:25:` gewinnt, warnend) ist die robuste Auslegung für den unbelegten Mehrkonten-Fall — eine Gruppierung je `:25:` würde der Schritt-Definition widersprechen |
| mod-97-IBAN-Ableitung (`SparkasseMt940Format.TryDeriveGermanIban`) | `:25:`-Auswertung: (a) `^\d{8}/\d{1,10}$` → BBAN = `BLZ` + KontoNr linksbündig mit `0` auf 10 Stellen aufgefüllt; Prüfziffer über `BBAN + "131400"` (D=13, E=14, Check `00`) → `98 − (Rest mod 97)` zweistellig → `IBAN = "DE" + Check + BBAN` (zeichenweise mod-97-Schleife, kein `BigInteger` nötig). (b) Inhalt ist bereits eine IBAN (`^[A-Z]{2}\d{2}[A-Z0-9]{11,30}$`, Whitespace-tolerant) → direkt übernehmen. (c) Sonst → `IBAN = null`, `AccountNumber` = Rohwert | Verifiziertes Beispiel `40050150/0454091869` → `DE60400501500454091869` (deckt sich mit `Auftragskonto` der CSV-Pendants). Scheitert die Ableitung, bleibt `Header.IBAN` leer statt eine falsche IBAN zu setzen — `ClassifyHeader`-Fallback (`AccountName`/`Iban.EndsWith`/Ein-Konto-Regel) und der Zuordnungsdialog greifen unverändert |
| `CurrencyCode` je Movement | Währung des eigenen Blocks aus `:60:`/` :60M:` (Positionsaufbau `C/D` + `YYMMDD` + `CCC` + Betrag, z. B. `C260803EUR30653,36` → `EUR`); nicht parsebar → `null` (Draft-Default `EUR` greift) | Beleg nutzt `EUR` konsistent; blockweise Zuordnung ist die korrekte Semantik für den unbelegten Mehrwährungs-Fall |
| Fehlersemantik | All-or-nothing je Datei: strukturelle Verletzung (erste Nicht-Leerzeile ≠ `:20:`, Inhalt außerhalb jedes Tags, `:61:` mit unparsebarem Datum/Betrag/Marke, `:61:` ohne `:25:` im bisherigen Kontext) → `null` für die Datei. Fachliche Skips: `EC`/`ED`, nicht-`N`-Codes, `:60F:`/`:60M:`/`:62F:`/`:62M:`/`:64:`/`:65:`/`:20:`/`:25:`/`:28C:` (keine Umsätze), `:86:` ohne `:61:`, fehlende optionale `:86:`-Unterfelder. 0 Umsätze → `null` („nicht erkannt"-Konvention, identisch zur CSV-Regel) | Schritt-1-Präzedenzfall (beschädigt → `null`; fachlich skippbar → Satz auslassen; optional fehlend → Satz trotzdem). Der Parser fängt alle Exceptions → `null` (Konvention) |
| DI-Registrierungsposition | `IStatementFileParser`: `Sparkasse_MT940_StatementFileParser` direkt nach `Sparkasse_CSV_StatementFileParser` (`ServiceCollectionExtensions.cs`:109). `IStatementFile`: `Sparkasse_MT940_StatementFile` direkt nach `Sparkasse_Csv_StatementFile` (:147). `StatementDraftService`-Konstruktor-Fallbackliste: nach `Sparkasse_CSV_StatementFileParser` (`StatementDraftService.cs`:140) | „Neue Typen appended" — Erkennungsreihenfolge der `StatementFileFactory` und die Parser-Probeschleife bleiben für alle Bestandsformate unverändert |
| `ImportFormat`-Erweiterung | `Mt940 = 4` **am Ende** von `ImportFormat` (`ImportFormat.cs`:6–15) mit XML-Doc; `EnumCoverageTests.ImportFormat_Values` (`EnumCoverageTests.cs`:243–248) um `nameof(ImportFormat.Mt940)` ergänzt | `StatementImport.Format` persistiert als `int` — Anhängen ist zwingend (kein Umnummerieren). resx-Befund **verifiziert**: `ImportFormat` hat keine UI-gerenderten Anzeigetexte (kein resx-Schlüssel in `FinanceManager.Web/Resources`; `ServiceDisplayName` im Massenimport ist Codestring; MCP-Fehlermeldung baut die Werteliste dynamisch aus `Enum.GetNames`) → nichts zu pflegen |
| Encoding-Strategie | Keine eigene Implementierung — `TextStatementFile.Load` (BOM UTF-8/UTF-16 vor NUL-Byte-Ablehnung, striktes UTF-8, Round-Trip-Fallback cp1252/850/28591/437) wird per `base.Load` wiederverwendet | Belegdatei ist reines ASCII ⊂ striktes UTF-8; cp1252-Umlaute in `?32`-Namen gehen über die Legacy-Codepage-Stufe — per Test abgesichert |

## Programmabläufe

### Einzelupload → StatementDraft (Happy Path)

1. `StatementDraftsController.UploadAsync` (`StatementDraftsController.cs`:182–209) übergibt die `.TXT`-Bytes unverändert an `StatementDraftService.CreateDraftAsync` (kein Extension-/Content-Type-Check).
2. `StatementFileFactory.Load` iteriert die DI-registrierten `IStatementFile` in Registrierungsreihenfolge; `Sparkasse_MT940_StatementFile.Load` ruft `base.Load` (Encoding-Erkennung, Binär-Ablehnung), liest die Zeilen über `ReadContent`, prüft die Signatur (erste nicht-leere Zeile `:20:`, `:25:` und `:60F:`/`:60M:` im ersten Block) → `true`.
3. Parser-Probeschleife in `CreateDraftAsync` (`StatementDraftService.cs`:476–481): alle Bestandsparser lehnen den Typ ab (`CanParse`/`is`-Checks) bzw. scheitern am JSON-Parse (`Backup_JSON_StatementFileParser` — kein Typecheck, aber `JsonSerializer` wirft → `catch` → `null`); `Sparkasse_MT940_StatementFileParser.Parse` aggregiert Zeilen zu Tags/Blöcken, parst `:61:`/`:86:`/`:60:`/`:62:`/`:25:`, führt die Movements zusammen → ein `StatementParseResult` mit `Header` (rohe `:25:`, mod-97-IBAN).
4. `CreateDraftHeader` (`StatementDraftService.cs`:1034–1077) erzeugt den `StatementDraft` (`AccountName` = `40050150/0454091869`), setzt `DetectedAccountId` über `Header.IBAN` = `DE60400501500454091869` → `Account.Iban`/`AccountLinkedIbans`; kein Treffer → `null` (Zuordnungsdialog / `ClassifyHeader`-Fallbacks).
5. `draft.AddEntry` je `StatementMovement` (`StatementDraftService.cs`:624–639): `BookingDate`, `Amount`, `Subject ?? ""`, `RecipientName` aus `Counterparty`, `ValutaDate`, `CurrencyCode`, `PostingDescription` → `BookingDescription`.
6. `FinishDraftAsync`/`ClassifyInternalAsync` (`StatementDraftService.Classification.cs`:184–246): Duplikatmarkierung gegen `Postings`/`StatementEntries`, Postenart, Kontakt-/Sparplan-/Wertpapier-Zuordnung — unverändert.

Beteiligte Komponenten: `StatementDraftsController`, `StatementFileFactory`, `Sparkasse_MT940_StatementFile`, `SparkasseMt940Format`, `Sparkasse_MT940_StatementFileParser`, `StatementDraftService`, `StatementDraft`, `Account`.

### Massenimport → Bankname „Sparkasse"

1. `MassImportOrchestrator.AnalyzeFile` (`MassImportOrchestrator.cs`:230–262): `IStatementFileFactory.Load` → `Sparkasse_MT940_StatementFile` gewinnt.
2. Probeschleife über alle `IStatementFileParser`: MT940-Parser liefert Result mit `Movements.Any()` → `MassImportFileType.AccountStatement`.
3. `ResolveStatementService("Sparkasse_MT940_StatementFile")` → `Contains("Sparkasse")` → `("sparkasse", "Sparkasse")` — Anzeige „Sparkasse" im Prüf-Dialog.

### Duplikaterkennung beim Re-Import (auch formatübergreifend)

1. Erneuter Upload desselben Exports oder des CSV-Pendants: gleiche `BookingDate` + `Subject` + `Amount`-Kombinationen — `Subject` ist bytegleich zum CSV-`Verwendungszweck` (`MREF+…`-Token).
2. `ClassifyInternalAsync` matcht gegen `Postings` (kontogebunden) und `StatementEntries` (kontounabhängig) → `AlreadyBooked` statt Doppelbuchung.

### Nicht-erkannt-Pfad (Fremdformat)

1. `Sparkasse_MT940_StatementFile.Load` liefert `false` (erste Nicht-Leerzeile ≠ `:20:`, fehlende `:25:`/`:60`-Tags, Binärinhalt) → nächster Dateityp; endet die Liste → `null`.
2. Massenimport: `Unknown` + Review-Dialog; Einzelupload: kein Draft. Parserseitig: Fremdtyp oder strukturelle Verletzung → `null`.

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `SparkasseMt940Format` (`FinanceManager.Infrastructure/Statements/Files/SparkasseMt940Format.cs`) | `internal static` Hilfsklasse | Einzige Quelle des Formats: `IsTagLine`/`TryParseTag` (Zeilen-Tag `^:\d{2}[A-Z]?:` → Tag-Name + Inhalt), `IsBlockEnd` (`-`), `TryParseStatementLine61` (`YYMMDD`/`MMDD`/Marke+Funds-Code/Betrag/`N`-Code/Referenz → Record mit `ValutaDate`, `BookingDate` inkl. Jahresregel, `Amount`, Transaktionscode, Skip-Flag), `ParseTag86` (GVC + `?NN`-Segmente → strukturierte Unterfelder), `TryParseBalanceTag60` (D/C + `YYMMDD` + Währung + Betrag), `ParseSwiftDate` (`YYMMDD` mit Pivot 49), `TryDeriveGermanIban` (mod-97 + IBAN-Erkennung) |
| `Sparkasse_MT940_StatementFile` (`Files/Sparkasse_MT940_StatementFile.cs`) | Klasse (`TextStatementFile`-Ableitung) | `Load`: `base.Load` + Signaturprüfung (erste nicht-leere Zeile `:20:`; `:25:` und `:60F:`/`:60M:` im ersten Block) via `SparkasseMt940Format`; sonst `false` |
| `Sparkasse_MT940_StatementFileParser` (`Parsers/Sparkasse_MT940_StatementFileParser.cs`) | Klasse (`BaseStatementFileParser`-Ableitung) | `Parse`: Typprüfung (`is not Sparkasse_MT940_StatementFile` → `null`), Zeilen→Tag/Block-Aggregation, `:61:`/`:86:`-Verarbeitung mit oben festgelegter Toleranz-/Fehlersemantik, Mehrblock-Zusammenführung zu einem `StatementParseResult` (`EntryNumber` 1..n), `Header`-Befüllung inkl. IBAN-Ableitung; `ParseDetails` delegiert an `Parse` |
| `Sparkasse_MT940_StatementFileTests_Load` (`FinanceManager.Tests/Statements/`) | Testklasse | Erkennungs-/Negativfälle, Encoding, `StatementFileFactory`-Auflösung in Produktivreihenfolge in beide Richtungen |
| `Sparkasse_MT940_StatementFileParserTests_FieldMapping` (`FinanceManager.Tests/Statements/`) | Testklasse | `:61:`-Zerlegung, Jahreszuordnung/Jahreswechsel, Vorzeichen-/Marken-Regeln, `:86:`-Multiline-Extraktion, Subject-Bytegleichheit, Currency, Header-Felder |
| `Sparkasse_MT940_StatementFileParserTests_Filtering` (`FinanceManager.Tests/Statements/`) | Testklasse | `E`-Marken-/Nicht-`N`-Code-Skips, fehlende optionale `:86:`-Unterfelder, Salden ohne Einträge, alle Fehlerfälle → `null` |
| `Sparkasse_MT940_StatementFileParserTests_Grouping` (`FinanceManager.Tests/Statements/`) | Testklasse | Mehrblock-Datei → ein Result, Reihenfolgetreue, `EntryNumber`, `:25:`-Devianz-Regel, Leerzeilen-/Blockende-Toleranzen |
| `SparkasseMt940FormatTests_Iban` (`FinanceManager.Tests/Statements/`) | Testklasse | Direkte Helper-Tests der IBAN-Ableitung (belegte + berechnete Werte, mod-97-Selbstprüfung `IBAN mod 97 == 1`, Grenzfälle) — `internal` ist via `InternalsVisibleTo` testbar |
| `StatementDraftServiceTests_SparkasseMt940` (`FinanceManager.Tests/Statements/`) | Testklasse | `CreateDraftAsync` Ende-zu-Ende (In-Memory-SQLite): ein Draft mit allen Blöcken, Auto-Kontozuordnung via abgeleiteter IBAN, Fallback ohne Konto, `AlreadyBooked` |
| `SparkasseMt940ImportPlaywrightTests` (`FinanceManager.Tests.E2E/Tests/Import/`) | E2E-Testklasse | Realer `.TXT`-Upload über `#Import`, Draft-Nachweis, Buchung, Re-Import-Duplikat, Fremd-Textdatei-Negativfall (s. E2E-Abschnitt) |

## Änderungen an bestehenden Klassen

### `ServiceCollectionExtensions` (`FinanceManager.Infrastructure/ServiceCollectionExtensions.cs`)

- **Neue Registrierungen:** `services.AddScoped<IStatementFileParser, Sparkasse_MT940_StatementFileParser>()` unmittelbar nach `Sparkasse_CSV_StatementFileParser` (akt. Z. 109); `services.AddScoped<IStatementFile, Sparkasse_MT940_StatementFile>()` unmittelbar nach `Sparkasse_Csv_StatementFile` (akt. Z. 147) — Reihenfolge der Bestandstypen unverändert.

### `StatementDraftService` (`FinanceManager.Infrastructure/Statements/StatementDraftService.cs`)

- **Fallback-Parserliste:** `new Sparkasse_MT940_StatementFileParser(NullLogger<Sparkasse_MT940_StatementFileParser>.Instance)` an die Liste in :133–141 anhängen (greift, wenn keine `IStatementFileParser` injiziert wurden).

### `ImportFormat` (`FinanceManager.Shared/Dtos/Statements/ImportFormat.cs`)

- **Neues Member:** `Mt940 = 4` appended (XML-Doc „SWIFT MT940 text file"); bestehende Werte unverändert.

### `EnumCoverageTests` (`FinanceManager.Tests/Common/EnumCoverageTests.cs`)

- **`ImportFormat_Values` (:243–248):** `nameof(ImportFormat.Mt940)` ergänzen — AGENT.md-Pflicht, der Test schlägt sonst fehl.

### `MassImportOrchestratorTests` (`FinanceManager.Tests/Statements/MassImportOrchestratorTests.cs`)

- **Neue Testmethode:** `ProcessAsync_ShouldReportAccountStatement_WithBankSparkasse_ForSparkasseMt940` — gemockte `IStatementFileFactory` liefert den geladenen `Sparkasse_MT940_StatementFile`, echte Parser-Instanz; Assertion `AccountStatement` + `sparkasse`/`Sparkasse` (Muster :283–338).

### Hilfedoku (`Docs/help/kontoauszuege-und-import/`)

- **`beschreibung.md`:** Erkannte Sparkasse-Formate um die MT940-Textdatei ergänzen; die Aussagen „Andere Sparkasse-Exportformate (reine Text- oder XML-Dateien) werden derzeit nicht erkannt" (Z. 17 in `ablauf-anwender.md` bzw. Z. 54) korrigieren — die MT940-Textdatei wird jetzt erkannt; verbleibende Nicht-Formate: camt.052-XML/ZIP (Schritt 3).
- **`ablauf-anwender.md`:** Abschnitt „1. Datei importieren" — Hinweis auf die unverändert hochladbare MT940-Textdatei.
- **`ablauf-technisch.md`:** Abschnitt „Formaterkennung" — `Sparkasse_MT940_StatementFile` (Signatur `:20:`+`:25:`+`:60`), `Sparkasse_MT940_StatementFileParser` (Tag-Aggregation mit trennzeichenlosem Multiline-Join, `:61:`-Zerlegung, `:86:`-Unterfelder, `N`-Code-/Marken-Regeln, ein Ergebnis je Datei), mod-97-IBAN-Ableitung aus `:25:`.
- **`business-rules.md`:** Neue Regeln — „MT940-Textexporte ergeben einen Entwurf je Datei" (Tagesblöcke werden zusammengeführt), „Kontozuordnung bei MT940 über mod-97-abgeleitete IBAN" (Fallback: AccountName/Zuordnungsdialog), „Nur gebuchte `N`-gekennzeichnete `:61:`-Sätze werden importiert" (`E`-Marken und Salden erzeugen keine Einträge), „Zweistellige Jahre folgen der Pivotregel" (Verweis auf die CSV-Regel).

### `changes.log` / `Docs/RELEASE_NOTES.md`

- **`changes.log`:** Neuer datierter Eintrag im Stil des Schritt-1-Eintrags (Erkennung, Parser, IBAN-Ableitung, `ImportFormat.Mt940`, Doku-Hinweis).
- **`Docs/RELEASE_NOTES.md`:** Je ein Bullet unter „What's New" (en) und „Neuerungen" (de) — MT940-Textdatei unverändert hochladbar, automatische Format-/Bank-/Kontoerkennung.

## Datenbankmigrationen

Keine. Es werden keine persistierten Felder oder Entitäten hinzugefügt; `ImportFormat.Mt940` ist eine reine Enum-Erweiterung (EF persistiert `StatementImport.Format` implizit als `int`, kein `HasConversion` — `AppDbContext.cs`:547–551). AGENT.md-Regeln zu Backup-DTOs greifen nicht; `EnumCoverageTests`-Ergänzung ist jedoch Pflicht.

## Validierungsregeln

| Feld / Objekt | Regel | Fehlerfall |
|---------------|-------|------------|
| Dateistruktur (`Sparkasse_MT940_StatementFile.Load`) | Erste nicht-leere Zeile = `:20:`-Tag; im ersten Block (bis `-` oder EOF) `:25:`- und `:60F:`/`:60M:`-Tag vorhanden | `Load` → `false` (nächster Dateityp; ggf. „nicht erkannt") |
| Tag-Aggregation (Parser) | Nicht-Tag-/Nicht-`-`-Zeilen gehören zum laufenden Tag (trennzeichenlos); Inhalt ohne geöffneten Tag (nach `-` bzw. Dateianfang) ist struktureller Fehler | `Parse` → `null` für die Datei |
| `:61:` `YYMMDD` | Exakt 6 Ziffern, gültiges Datum, Pivot 49 | Nicht parsebar → `Parse` → `null` |
| `:61:` `MMDD` (Buchung) | Optional; 4 Ziffern + gültiger Monat/Tag; Jahr = Valutajahr, bei `MMDD` > Valuta-`MMDD` → Vorjahr; fehlend → `ValutaDate` | Vorhanden, aber ungültig → `Parse` → `null` |
| `:61:` Marke | `C`/`D`/`RC`/`RD`/`EC`/`ED` + optionaler Funds-Code-Buchstabe; `RC` → `−`, `RD` → `+`; `EC`/`ED` → Skip (kein Eintrag) | Unbekannte/fehlende Marke → `Parse` → `null` |
| `:61:` Betrag | Ziffern + Dezimalkomma + Ziffern (`de-DE`-Dezimalkomma, kein Tausendertrenner) | Nicht parsebar (inkl. fehlendem `,`) → `Parse` → `null` |
| `:61:` Transaktionscode | `N` + 3 alphanumerische Zeichen → Eintrag; sonstige Präfixe (`S`/`F`/…) → Skip | — |
| `:61:` Referenz (`16x`, `//`-Bankreferenz, Supplementary) | Gelesen, aber ohne Zielfeld — wird verworfen | — |
| `:86:` | Gehört zum letzten `:61:` des Blocks; `?NN`-Segmente (`?` + 2 Ziffern = Segmentgrenze), optionaler 3-stelliger GVC davor; `:86:` ohne `:61:` → ignoriert; unvollständige Unterfelder → Satz wird mit den vorhandenen Angaben erzeugt | Kein Fehlerfall — nur Toleranz |
| `:25:` | `BLZ/Kto` (`\d{8}/\d{1,10}`) → mod-97-IBAN; bereits-IBAN-Form → direkt; sonst → `IBAN` leer, `AccountName`-Fallback | Kein struktureller Fehler — Fallback-Pfad |
| `:60F:`/` :60M:`/`:62F:`/`:62M:`/`:64:`/`:65:`/`:20:`/`:28C:` | Salden-/Metadatenzeilen erzeugen keine Einträge; `:60:`/` :62:`-Datum und -Währung werden für `CurrencyCode`/`PeriodStart`/`PeriodEnd` tolerant gelesen | Parsefehler → Warnung, kein `null` |
| Datei gesamt | 0 verbliebene Umsätze → `Parse` → `null`; Parser fängt alle Exceptions → `null` | „nicht erkannt"-Konvention |

## Konfigurationsänderungen

Keine.

## Seiteneffekte und Risiken

- **Kollisionsmatrix (beide Richtungen):**
  - *MT940-TXT wird beansprucht von:* nur `Sparkasse_MT940_StatementFile` — alle Bestandstypen fallen vorher oder lehnen ab: PDF-Typen (`%PDF`-Signatur), `ING_Csv_StatementFile` (kein `Bank;ING` in den ersten 10 Zeilen), `Backup_JSON_StatementFile` (erste Zeile `""` → `JsonDocument.Parse` wirft → `false`; auch ohne Leerzeile ist `:20:` kein JSON), `Sparkasse_Csv_StatementFile` (`:20:` ist nicht quotiert → `TrySplitQuotedCsvLine` → `false`). Parserseitig: alle Parser typgeprüft (`CanParse`/`is`) bzw. `Backup_JSON_StatementFileParser` scheitert am JSON-Parse → `null`.
  - *Fremdformate werden NICHT von MT940 beansprucht:* Sparkasse-CSV (erste Zeile `"Auftragskonto";…` ≠ `:20:`), ING-CSV (`Umsatzanzeige;…`), Backup-JSON (`{`), PDF (Binärablehnung), beliebige Textdateien (kein `:20:`/`:25:`/`:60`-Trio), MT940-CSV-Pendant von Schritt 1 (quotierter Header).
  - Beidseitige Negativtests in `Sparkasse_MT940_StatementFileTests_Load` (`FactoryLoad_*` in Produktivreihenfolge).
- **`:86:`-Umbruch mitten im Token:** zentraler Fehlermechanismus — trennzeichenloser Tag-Join vor der `?NN`-Segmentierung ist Pflicht; der Test `Parse_ShouldReconstructWrappedSubfields` pinnt den belegten Umbruch (`?2`+`1001`, `?31` über zwei Zeilen) gegen den exakten Belegwert.
- **Subject-Bytegleichheit:** `?20`ff. roh konkatieren — Trim/Normalize auf Einzelteile würde die formatübergreifende Duplikaterkennung (CSV↔MT940, `Subject` `OrdinalIgnoreCase`) brechen; Test gegen `MREF+E045409186905.12.20170001CRED+DE47ZZZ00000078566`.
- **Jahreswechsel `MMDD`:** belegt ist nur der Gleichjahr-Fall; die Regel „Buchungsmonat > Valutamonat → Vorjahr" deckt den Standard-Fall Dez→Jan ab und ist per Theory gepinnt. Restrisiko: ein Bank-Export mit Buchung **nach** Valuta (unbelegt) würde fälschlich ein Jahr zurückgelegt — dokumentiert.
- **Reversal-Marken `RC`/`RD` unbelegt:** Beleg enthält nur `C` (+Funds-Code `R`); Entscheidung `RC` → negativ/`RD` → positiv (Standard-Semantik) dokumentiert und per Theory gepinnt. `EC`/`ED` → Skip.
- **`N`-Code-Positivliste:** alle `Nxxx` gelten als umsatzwirksam; nicht dokumentierte Bank-interne Nicht-Umsatz-Codes würden als Einträge erscheinen — enger gefasst, sobald ein Gegenbeleg vorliegt (Risiko niedrig: `:61:` ist per Definition saldenwirksam; die Saldenkette des Belegs ist konsistent).
- **Encoding:** ASCII-Beleg ⊂ striktes UTF-8; cp1252-Umlaute in `?32`-Namen über die Legacy-Codepage-Stufe von `TextStatementFile` — per Test abgesichert; `RegisterProvider` im Test (Muster Schritt 1).
- **Monats-Splitting:** „ein Draft" gilt unter dem Default `ImportSplitMode.MonthlyOrFixed` (Schwelle 250 ≫ 3); bei `ImportSplitMode.Monthly` entstünden drei Drafts — unveränderte Bestandslogik, Default-Nutzer für Akzeptanztests ausreichend.
- **Mehr-`:25:`-Datei (unbelegt):** Header = erste `:25:`, Devianz → Warnung, Merge bleibt — dokumentierte Auslegung von „ein Ergebnis je Datei".
- **Pivot-Grenze 2050:** identisch zu Schritt 1 (Scope-Ausschluss 9).
- **Bestehende Tests:** `EnumCoverageTests.ImportFormat_Values` muss um `Mt940` ergänzt werden (schlägt sonst); alle übrigen Suiten unberührt. Ausgangszustand Inventur: `~Statement`-Filterlauf 296/296 grün.

## Umsetzungsreihenfolge

1. **`SparkasseMt940Format` anlegen** (`Files/SparkasseMt940Format.cs`)
   - Voraussetzungen: Keine
   - Beschreibung: `internal static` Hilfsklasse — Tag-Erkennung (`IsTagLine`/`TryParseTag`/`IsBlockEnd`), `ParseSwiftDate` (`YYMMDD`, Pivot 49), `TryParseStatementLine61` (inkl. `MMDD`-Jahresregel und Marken-Auswertung), `ParseTag86` (`?NN`-Segmente + GVC), `TryParseBalanceTag60`, `TryDeriveGermanIban` (mod-97, zeichenweise Rest-Schleife). XML-Dokumentation der Regeln (Multiline-Join, Pivot, Reversal-Semantik).

2. **`Sparkasse_MT940_StatementFile` anlegen** (`Files/Sparkasse_MT940_StatementFile.cs`)
   - Voraussetzungen: Schritt 1
   - Beschreibung: `TextStatementFile`-Ableitung; `Load` = `base.Load` + Signaturprüfung (erste nicht-leere Zeile `:20:`; `:25:` und `:60F:`/`:60M:` bis zum ersten `-`); XML-Dokumentation (generische MT940-Erkennung, keine Institutsbindung).

3. **`Sparkasse_MT940_StatementFileParser` anlegen** (`Parsers/Sparkasse_MT940_StatementFileParser.cs`)
   - Voraussetzungen: Schritte 1–2
   - Beschreibung: `BaseStatementFileParser`-Ableitung; `Parse` = Typprüfung → Zeilen→Tag/Block-Aggregation → `:61:`-/` :86:`-/` :60:`-/` :62:`-/` :25:`-Verarbeitung → ein `StatementParseResult` (`EntryNumber` 1..n, `Header` mit `:25:`-Rohwert + mod-97-IBAN); Fehler-/Toleranzsemantik gemäß „Validierungsregeln"; `ParseDetails` delegiert. XML-Doku zur Subject-Bytegleichheit (Duplikatvoraussetzung) und Reversal-Regel.

4. **`ImportFormat` erweitern + `EnumCoverageTests`**
   - Voraussetzungen: Keine
   - Beschreibung: `Mt940 = 4` in `ImportFormat.cs` appended; `ImportFormat_Values` in `EnumCoverageTests.cs` ergänzt. resx: verifiziert kein Bedarf (keine UI-Anzeigetexte für `ImportFormat`).

5. **DI-Registrierungen** (`ServiceCollectionExtensions.cs`, `StatementDraftService.cs`)
   - Voraussetzungen: Schritte 2–3
   - Beschreibung: Parser nach :109, Dateityp nach :147, Fallback-Parserliste :133–141 appended.

6. **Unit-Tests anlegen** (`FinanceManager.Tests/Statements/`)
   - Voraussetzungen: Schritte 1–5; `NullLogger<T>`, `Encoding.RegisterProvider`, In-Memory-SQLite-Setup und `InternalsVisibleTo` vorhanden
   - Beschreibung: Sechs Testklassen (Load, FieldMapping, Filtering, Grouping, Format-IBAN, DraftService) mit Inline-MT940-Inhalten (anonymisierte Belegstruktur, CRLF); plus `MassImportOrchestratorTests`-Ergänzung.

7. **E2E-Tests anlegen** (`FinanceManager.Tests.E2E/Tests/Import/SparkasseMt940ImportPlaywrightTests.cs`)
   - Voraussetzungen: Schritte 1–5; Playwright-Infrastruktur vorhanden
   - Beschreibung: Szenarien gemäß Abschnitt „E2E-Tests".

8. **Hilfedoku + `changes.log` + `Docs/RELEASE_NOTES.md`**
   - Voraussetzungen: Schritte 1–5
   - Beschreibung: Vier Hilfedateien wie oben; `changes.log`-Eintrag; Release-Notes de/en.

## Tests

### Neue Tests

Testinhalte inline im Testcode (anonymisierte Belegstruktur: Konto `40050150/0454091869` → IBAN `DE60400501500454091869`, Gegenpartei `Stromberg, Martin`, `MREF+E045409186905.12.20170001CRED+DE47ZZZ00000078566`), CRLF-Zeilenenden, führende Leerzeile und abschließendes `-` wie im Original.

| Test / Hilfsmethode | Testklasse | Was wird geprüft? |
|--------------------|------------|---------------------|
| `CreateMt940Bytes(content, encoding)` | Hilfsmethode je Testklasse | Bytes aus Inline-MT940; cp1252 via `Encoding.RegisterProvider` + `GetEncoding(1252)` |
| `Block/…` Builder | Hilfsmethoden je Testklasse | Block-Template `:20:`/`:25:`/`:28C:`/`:60F:`/`:61:`/`:86:`/`:62F:`/`-` mit parametrisierten `:61:`-/`:86:`-Inhalten |
| `Load_ShouldReturnTrue_ForMultiBlockFile` | `…_Load` | Belegstruktur (3 Blöcke, führende Leerzeile, abschließendes `-` ohne EOL) → `true` |
| `Load_ShouldReturnTrue_ForSingleBlock` | `…_Load` | Minimaler Einzelblock → `true` |
| `Load_ShouldReturnFalse_WhenMissingTag25Or60` | `…_Load` | `:20:` allein ohne `:25:` bzw. `:60` → `false` (Signaturstrenge) |
| `Load_ShouldReturnFalse_WhenFirstLineNotTag20` | `…_Load` | Fremder Zeilenanfang (`:25:`-zuerst, beliebiger Text) → `false` |
| `Load_ShouldReturnFalse_ForSparkasseCsv` | `…_Load` | Quotierte Schritt-1-CSV wird nicht beansprucht |
| `Load_ShouldReturnFalse_ForIngCsv` | `…_Load` | `Bank;ING`-Datei → `false` |
| `Load_ShouldReturnFalse_ForBackupJson` | `…_Load` | Backup-NDJSON → `false` |
| `Load_ShouldReturnFalse_ForPlainText` / `ForPdfBytes` | `…_Load` | Beliebiger Text ohne Tags / Binärbytes → `false` |
| `Load_ShouldDetectCp1252_AndDecodeUmlauts` | `…_Load` | cp1252-Bytes mit Umlaut im `?32`-Namen → `Load` true, `ReadContent` liefert korrektes Zeichen |
| `FactoryLoad_ShouldResolveMt940` | `…_Load` | `ServiceCollection` in Produktivreihenfolge inkl. appended MT940-Typ → `Sparkasse_MT940_StatementFile` |
| `FactoryLoad_ShouldStillResolveExistingTypes_ForForeignFiles` | `…_Load` | Gegenrichtung: Sparkasse-CSV → `Sparkasse_Csv_StatementFile`, ING-CSV → `ING_Csv_StatementFile`, Backup → `Backup_JSON_StatementFile` (MT940 appended) |
| `Parse_ShouldMapAllFields_ForEvidenceRecord` | `…_FieldMapping` | `BookingDate` 01.09.2026, `ValutaDate` 02.09.2026, `Amount` +139,00m, `Subject` = `MREF+E045409186905.12.20170001CRED+DE47ZZZ00000078566` (bytegleich CSV-`Verwendungszweck`), `PostingDescription` = `SONST.GUTSCHRIFT`, `Counterparty` = `Stromberg, Martin`, `CurrencyCode` = `EUR` |
| `Parse_ShouldReconstructWrappedSubfields` | `…_FieldMapping` | `:86:`-Umbruch `?2`+`1001` und `?31` über zwei Zeilen → `?21` = `001`, `?31` = `DE38500105175423366608`; Subject exakt |
| `Parse_ShouldSetHeaderFields_FromTag25` | `…_FieldMapping` | `Header.AccountNumber` = `40050150/0454091869`, `Header.BankCode` = `40050150`, `Header.IBAN` = `DE60400501500454091869` |
| `Parse_ShouldApplyDebitCreditSign` | `…_FieldMapping` | `[Theory]`: `C` → +, `D` → − |
| `Parse_ShouldApplyReversalSign_ForRcRd` | `…_FieldMapping` | `[Theory]`: `RC` → −Betrag, `RD` → +Betrag (dokumentierte Reversal-Semantik) |
| `Parse_ShouldDistinguishFundsCode_FromReversalMark` | `…_FieldMapping` | `[Theory]`: `CR`/`CM`/`DR` → Funds-Code-Auswertung (`CR` → +, `DR` → −), nicht als `RC`/`RD` verwechselt |
| `Parse_ShouldDeriveBookingYear_FromValuta` | `…_FieldMapping` | `[Theory]`: `261103`+`1102` → 02.11.2026 (gleiches Jahr); `260103`+`1231` → 31.12.2025 (Jahreswechsel: Buchung Dez, Valuta Jan → Vorjahr) |
| `Parse_ShouldFallbackBookingDateToValuta_WhenMmddMissing` | `…_FieldMapping` | `:61:260902C139,00N071NONREF` → `BookingDate` = `ValutaDate` |
| `Parse_ShouldUseBlockCurrency` | `…_FieldMapping` | `CurrencyCode` aus dem `:60:` des eigenen Blocks |
| `Parse_ShouldSkipTag61_WhenExpectedMark` | `…_Filtering` | `[Theory]` `EC`/`ED` → kein Eintrag; mit einem `C`-Satz zusammen bleibt 1 Movement |
| `Parse_ShouldSkipTag61_WhenNonNCode` | `…_Filtering` | Transaktionscode ≠ `N`+3 (`S`/`F`-Präfix) → Skip |
| `Parse_ShouldProduceMovement_WhenTag86Missing` | `…_Filtering` | `:61:` ohne `:86:` → Movement mit `Subject` = `string.Empty`, `Counterparty`/`PostingDescription` = `null` |
| `Parse_ShouldProduceMovement_WhenOptional86SubfieldsMissing` | `…_Filtering` | `:86:` nur mit `?00` (ohne `?30`-`?32`, ohne `?2x`) → Movement trotzdem; `Counterparty` = `null`, `Subject` = `string.Empty` |
| `Parse_ShouldNotProduceEntries_ForBalanceAndMetaTags` | `…_Filtering` | `:60F:`/`:62F:`/`:28C:`/`:20:`/`:25:` erzeugen keine Movements (nur `:61:` zählt) |
| `Parse_ShouldReturnNull_WhenTag61Malformed` | `…_Filtering` | `[Theory]`: ungültiges `YYMMDD`, ungültiges `MMDD`, fehlende/ falsche Marke, Betrag ohne `,` → `null` (All-or-nothing) |
| `Parse_ShouldReturnNull_WhenNoMovements` | `…_Filtering` | Datei nur mit Salden (kein einziger `:61:`-Eintrag) → `null` |
| `Parse_ShouldReturnNull_ForForeignStatementFileType` | `…_Filtering` | `FakeLineStatementFile`/anderer `IStatementFile`-Typ → `null` |
| `Parse_ShouldReturnNull_WhenStructureBroken` | `…_Filtering` | Inhalt außerhalb jedes Tags (freie Zeile nach `-`) → `null` |
| `Parse_ShouldReturnSingleResult_ForMultipleBlocks` | `…_Grouping` | 3 `:20:`-Blöcke → genau 1 `StatementParseResult` mit 3 Movements |
| `Parse_ShouldPreserveFileOrder_AndNumberEntries` | `…_Grouping` | Movements in Dateireihenfolge über Blockgrenzen, `EntryNumber` = 1..n |
| `Parse_ShouldUseFirstTag25_WhenBlocksDiffer` | `…_Grouping` | Abweichende `:25:` in Block 2 → ein Result, `Header` = erste `:25:` (dokumentierte Regel) |
| `Parse_ShouldTolerateBlankLines_AndTrailingDash` | `…_Grouping` | Führende/zwischenliegende Leerzeilen + `-` ohne abschließenden Zeilenumbruch |
| `TryDeriveGermanIban_ShouldComputeCheckDigits` | `SparkasseMt940FormatTests_Iban` | `[Theory]`: `40050150/0454091869` → `DE60400501500454091869` (belegt); weitere BLZ/Kto-Paare mit berechneten IBANs |
| `TryDeriveGermanIban_ShouldPadAccountTo10Digits` | `SparkasseMt940FormatTests_Iban` | Kürzere Kontonummer → linksbündig `0`-Auffüllung; Ausgabe validiert (`IBAN mod 97 == 1`-Selbstprüfung) |
| `TryDeriveGermanIban_ShouldReturnFalse_ForNonDerivable` | `SparkasseMt940FormatTests_Iban` | `[Theory]`: Konto > 10 Stellen, nicht-numerisch, BLZ ≠ 8 Stellen → `false` → `Header.IBAN` bleibt `null` (Parser-Assertions ergänzend) |
| `CreateDraftAsync_ShouldCreateSingleDraft_WithAllMovements` | `StatementDraftServiceTests_SparkasseMt940` | 3 Blöcke → **ein** Draft, 3 Entries, `DetectedAccountId` = Konto mit `DE60400501500454091869`, Feldwerte korrekt |
| `CreateDraftAsync_ShouldCreateDraft_WithoutDetectedAccount_WhenIbanUnknown` | `StatementDraftServiceTests_SparkasseMt940` | Kein Konto → Draft, `DetectedAccountId` = `null` |
| `CreateDraftAsync_ShouldMarkAlreadyBooked_WhenMatchingEntryExists` | `StatementDraftServiceTests_SparkasseMt940` | Geseedter `StatementEntry` (BookingDate + `MREF+…`-Subject + 139,00) → `AlreadyBooked`; belegt die Cross-Format-Duplikatgleichheit (CSV→MT940) |
| `ProcessAsync_ShouldReportAccountStatement_WithBankSparkasse_ForSparkasseMt940` | `MassImportOrchestratorTests` (Ergänzung) | `AnalyzeFile` → `AccountStatement`, `ServiceKey` = `sparkasse`, `ServiceDisplayName` = `Sparkasse` |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `EnumCoverageTests.ImportFormat_Values` | `Mt940` muss assertiert werden (AGENT.md-Pflicht; schlägt sonst fehl) |
| `MassImportOrchestratorTests` | Eine neue Testmethode (s. oben) — keine Änderung bestehender Methoden |
| `Sparkasse_Csv_StatementFileTests_Load.CreateProductionOrderFactory`-Muster | Wird in der neuen MT940-Load-Klasse mit appended `Sparkasse_MT940_StatementFile` gespiegelt — keine Änderung am Schritt-1-Test selbst |

Darüber hinaus: keine. Signaturen und Verhalten der Bestandstypen bleiben unverändert.

### E2E-Tests (primärer Funktionsnachweis)

Der tatsächliche Benutzerfluss (Upload der `.TXT` über die echte UI → Draft → Buchung) wird durch Playwright-Tests nachgewiesen. Wiederverwendete Infrastruktur: `PlaywrightWebAppFixture`/`PlaywrightBrowserSession`, `AuthGateway.LoginAsync`, `TestUserSeeder`, `AccountsApiSeedHelper.CreateAccountAsync` (Konto mit IBAN `DE60400501500454091869`), `BrowserApiHelper` (`PostMultipartAsync`, `GetJsonAsync`, `PostJsonAsync`, `PostWithStatusAsync`), UI-Selektoren `#Import input[type=file]`, `.import-success`, `.mass-import-dialog`; href-Assertion **ohne** führenden Slash (`card/statement-drafts/`, Vorbild `SparkasseCsvImportPlaywrightTests.cs`:93); 428-Retry-Pattern beim Buchen (:253–264).

| Priorität | Szenario | Testklasse / Methode | Abgedecktes Akzeptanzkriterium |
|-----------|----------|----------------------|-------------------------------|
| Pflicht | Happy Path: `.TXT` (Belegstruktur, `text/plain`) über `#Import` hochladen → Direktimport ohne Review-Dialog → Draft-Detail mit 3 Einträgen über drei Monate (01.09./01.10./02.11.2026, je +139,00 `EUR`, `SONST.GUTSCHRIFT`, `MREF+…`-Subject, `Stromberg, Martin`) → Auto-Kontozuordnung via `DE60400501500454091869` → Kontakt zuordnen → buchen → Postings | `SparkasseMt940ImportPlaywrightTests.UploadSparkasseMt940_ViaUi_ShouldImportAndBook` | Ein `StatementDraft` mit allen drei Umsätzen, korrekte Daten/Beträge/Texte, automatische Kontozuordnung, buchbar → `StatementEntry` |
| Pflicht | Re-Import derselben Datei nach Buchung → alle Einträge `AlreadyBooked` | `…UploadSparkasseMt940_Reimport_ShouldMarkDuplicates` | Duplikatmarkierung statt Doppelbuchung |
| Pflicht | Fremd-Textdatei (`.txt` ohne SWIFT-Tags) → Review-Dialog „nicht erkannt", kein Draft | `…UploadForeignText_ViaUi_ShouldShowUnknownInReviewDialog` | Fremdformate unberührt |
| Optional | Massenimport-Dialog zeigt die `.TXT` als `AccountStatement` mit Bank „Sparkasse" (UI-seitig; Logik durch `MassImportOrchestratorTests` gedeckt) | — | „Sparkasse"-Anzeige (nur falls UI-Nachweis gewünscht; primär durch Unit-Test abgedeckt) |

Welche bestehenden E2E-Tests müssen angepasst werden?

Keine. `HomeMassImportPlaywrightTests` und `SparkasseCsvImportPlaywrightTests` bleiben unverändert gültig (die bekannte Baseline-Abweichung `/card/statement-drafts/` mit führendem Slash ist dokumentierter Baseline-Fehler, nicht Teil dieses Schritts).

## Akzeptanzszenarien

| # | Akzeptanzkriterium (requirement.md) | Nachweis |
|---|--------------------------------------|----------|
| 1 | Upload der belegten `*-umsMT940.TXT` erzeugt **einen** `StatementDraft` mit allen drei Umsätzen (Buchung 01.09./01.10./02.11.2026, Valuta 02.09./02.10./03.11.2026, je +139,00 EUR Gutschrift, `SONST.GUTSCHRIFT`, `MREF+…`-Verwendungszweck, `Stromberg, Martin`, BIC `INGDDEFFXXX`, Konto `DE38500105175423366608`, `EUR`) | Unit `Parse_ShouldMapAllFields_ForEvidenceRecord`, `Parse_ShouldReturnSingleResult_ForMultipleBlocks`; Service `CreateDraftAsync_ShouldCreateSingleDraft_WithAllMovements`; E2E `UploadSparkasseMt940_ViaUi_ShouldImportAndBook` |
| 2 | Automatische Kontozuordnung über abgeleitete IBAN `DE60400501500454091869`; ohne Konto Zuordnungsdialog/`AccountName`-Fallback | Unit `TryDeriveGermanIban_*`, `Parse_ShouldSetHeaderFields_FromTag25`; Service `CreateDraftAsync_ShouldCreateSingleDraft_WithAllMovements` + `…WithoutDetectedAccount`; E2E Happy Path (Konto geseedet) |
| 3 | Saldenzeilen (`:60F:`/`:62F:`) erzeugen keine Einträge | Unit `Parse_ShouldNotProduceEntries_ForBalanceAndMetaTags` |
| 4 | Erneuter Upload → `AlreadyBooked` statt Doppelbuchung | Service `…ShouldMarkAlreadyBooked_WhenMatchingEntryExists`; E2E `…_Reimport_ShouldMarkDuplicates` |
| 5 | Fremdformate unberührt (ING-CSV, Sparkasse-CSVs, PDFs, Backup-JSON, Textdatei ohne Tags → „nicht erkannt") | Unit `Load_ShouldReturnFalse_*`, `FactoryLoad_ShouldStillResolveExistingTypes_*`, Parser-`null`-Tests; E2E `UploadForeignText_…` |
| 6 | Massenimport zeigt `AccountStatement` + „Sparkasse" | Unit `ProcessAsync_ShouldReportAccountStatement_WithBankSparkasse_ForSparkasseMt940` |
| 7 | Zeilen klassifizier-/buchbar (Commit → `StatementEntry`); `EnumCoverageTests` kennt `Mt940` | E2E `…_ShouldImportAndBook` (`/book` → Postings); `EnumCoverageTests.ImportFormat_Values` |
| 8 | Unit-Suite grün; neue Tests: Mehrblock→ein Ergebnis, IBAN-Ableitung, `C`/`D`-Vorzeichen, `:86:`-Extraktion inkl. Umbruch, fehlende optionale Unterfelder, führende Leerzeilen, Negativfälle | Neue Suiten `…_FieldMapping`, `…_Filtering`, `…_Grouping`, `SparkasseMt940FormatTests_Iban`; Ziel `dotnet test FinanceManager.Tests` = grün |
| 9 | Hilfedoku aktualisiert | `beschreibung.md`, `ablauf-anwender.md`, `ablauf-technisch.md`, `business-rules.md`, `changes.log`, `Docs/RELEASE_NOTES.md` (de/en) |

## Offene Punkte

Keine. Die Frage zur SWIFT-Nachrichtenhülle wurde am 2026-11-24 mit dem Auftraggeber entschieden: **Nein** — Scope-Ausschluss 6 ist damit bestätigt (Envelope-Dateien landen im „nicht erkannt"-Pfad). Die verbindlichen Vorgaben aus Projektplan/Requirement (generische Tag-Erkennung, ein Ergebnis je Datei, mod-97-IBAN-Ableitung, `ImportFormat.Mt940`, `C`/`D`-Vorzeichen, nur gebuchte `N`-Sätze, Toleranz optionaler `:86:`-Felder, Kollisionsfreiheit, Bankname „Sparkasse") sind vollständig in Designentscheidungen, Validierungsregeln und Tests konkretisiert; die verbleibenden Implementierungsfragen (Multiline-Join, `MMDD`-Jahresregel, `RC`/`RD`-/`EC`/`ED`-Semantik, `N`-Code-Positivliste, `:25:`-Devianz-Regel, `?30`/`?31`-Nicht-Mapping, `EntryNumber`-Regel) sind in diesem Plan entschieden.
