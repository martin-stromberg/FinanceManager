# Umsetzungsplan: Schritt 1 — Import der Sparkasse-Umsatz-CSV (drei Header-Varianten)

## Übersicht

Die bestehende Kontoauszugs-Import-Pipeline (`IStatementFile` → `IStatementFileParser` → `StatementParseResult` → `StatementDraft` → Klassifikation/Buchung) wird um den Umsatz-CSV-Export der Sparkasse erweitert. Ein neuer `TextStatementFile`-Ableger `Sparkasse_Csv_StatementFile` erkennt die Dateien an ihrer quotierten Header-Struktur; ein neuer `BaseStatementFileParser`-Ableger `Sparkasse_CSV_StatementFileParser` bildet die drei belegten Header-Varianten (17, 16 und 11 Spalten) über headernamenbasierte Spaltenzuordnung auf ein `StatementParseResult` je `Auftragskonto` ab. Betroffen sind `FinanceManager.Infrastructure/Statements/Files/`, `…/Parsers/`, `ServiceCollectionExtensions.cs`, `FinanceManager.Tests/Statements/`, `FinanceManager.Tests.E2E/Tests/Import/` und `Docs/help/kontoauszuege-und-import/`.

## Scope-Klärung

Verbindliche fachliche Abgrenzung vor der Umsetzung — übernommen bzw. konkretisiert aus dem Abschnitt `Fachlicher Scope` der `requirement.md`:

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Eine hochgeladene Sparkasse-Umsatz-CSV-Datei; fachlich „Umsätze je `Auftragskonto`" — je Konto ein `StatementParseResult` (Sammeldatei-Konvention analog `ING_CSV_StatementFileParser`) |
| Auslösende Ereignisse | Nutzeraktion: Einzelupload (`POST /api/statement-drafts/upload`, `#Import` im UI) oder Massenimport (`POST /api/statement-drafts/mass-import`). Kein automatisierter Abruf |
| Erwartete Wirkung | `StatementDraft` je `Auftragskonto` mit allen gebuchten Umsätzen (`Info` = `Umsatz gebucht`): `BookingDate`/`ValutaDate` (`TT.MM.JJ` mit fester Pivotregel), `Amount` mit Vorzeichen, `BookingDescription` aus `Buchungstext`, `Subject` aus `Verwendungszweck`, `RecipientName` aus `Beguenstigter/Zahlungspflichtiger`, `CurrencyCode`; automatische Kontozuordnung über `Header.IBAN`; im Massenimport-Prüf-Dialog `AccountStatement` mit Bank „Sparkasse" |
| Umgang mit fehlenden Objekten | Bankkonto ohne IBAN-Treffer: kein Konto anlegen, `DetectedAccountId` bleibt `null` → bestehender Zuordnungsdialog. Datei passt auf kein Format: `null`-Rückgabe → „nicht erkannt"-Pfad (`Unknown` + Review-Dialog), keine Ausnahme, kein Teildatensatz. Optionale Felder leer (`Verwendungszweck`, `Valutadatum`, Gegenpartei): Zeile wird mit den vorhandenen Angaben erzeugt, nicht verworfen |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Kein MT940-SWIFT-Textimport (`.TXT` mit `:20:`/`:61:`/`:86:`) | Entwicklungsschritt 2 des Projektplans | bestätigt |
| 2 | Kein camt.052-XML/ZIP-Import | Entwicklungsschritt 3 des Projektplans | bestätigt |
| 3 | Kein Sparkasse-PDF-Import (bestehender `Sparkasse_PDF`-Pfad bleibt unverändert) und keine Riester-spezifische Fachlogik — Bewegungen laufen als gewöhnliche Umsätze in die bestehende Klassifikation | Projektvorgabe: Erkennung über Dateistruktur, nicht über Institut oder Verwendungszweck-Inhalt | bestätigt |
| 4 | Keine Änderungen an Klassifikation, Duplikaterkennung, Buchungslogik, Draft-Datenmodell oder Upload-UI | Projektvorgabe „Keine Änderungen an Bestandslogik" | bestätigt |
| 5 | Keine institutsspezifische Erkennung (kein BIC/BLZ-Abgleich auf die Sparkasse Münsterland Ost) | Projektvorgabe: generische Erkennung über Header-Struktur — funktioniert für Umsatzexporte beliebiger Sparkassen | bestätigt |
| 6 | Keine `ImportFormat`-Enum-Erweiterung (CSV nutzt `Csv`; `Mt940`/`Camt` erst in Schritten 2/3) | Projektplan; `EnumCoverageTests` bleibt unverändert | bestätigt |
| 7 | Keine manuelle Formatauswahl durch den Anwender | Zuordnung erfolgt automatisch über `IStatementFile.Load`-Signatur und Parser-Reihenfolge | bestätigt |
| 8 | Gegenkonto-IBAN/BIC der Gegenpartei (Spalten `Kontonummer/IBAN` + `BIC (SWIFT-Code)` bzw. `Kontonummer` + `BLZ`) wird nicht in den Entwurf übernommen | `StatementMovement`/`StatementDraftEntry` besitzen kein Gegenkonto-Feld; Datenmodell-Änderungen sind ausgeschlossen (Ausschluss 4) | bestätigt |
| 9 | Duplikaterkennung greift nicht formatübergreifend: Importiert ein Anwender denselben Zeitraum in zwei verschiedenen CSV-Varianten, unterscheiden sich die `Subject`-Werte (leer vs. `MREF+`-Token), sodass `AlreadyBooked` nicht ausgelöst wird | `Subject` ist Duplikatkriterium (`BookingDate` + `Subject` + `Amount`); eine Normalisierung über die Varianten hinweg ist nicht möglich, weil die 17-/16-Spalten-Varianten gar keinen Verwendungszweck liefern. Innerhalb eines Formats ist die Erkennung stabil (gleiche Datei → gleicher `Subject`) | bestätigt (2026-11-23) |
| 10 | Buchungstage ab dem Jahr 2050 werden der Pivotregel folgend ins 20. Jahrhundert gelegt (`JJ ≥ 50` → `19JJ`) | Feste, dokumentierte Pivotregel (TwoDigitYearMax-Semantik, Pivot 49) — bewusste Grenze; realer Sparkasse-Export ab 2050 betroffen | bestätigt (2026-11-23) |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Dateityp-Namenskonvention | `Sparkasse_Csv_StatementFile` in `Files/` (Ableitung von `TextStatementFile`) | Spiegelt `ING_Csv_StatementFile`; „Sparkasse" im Klassennamen ist Pflicht, damit `MassImportOrchestrator.ResolveStatementService` (`MassImportOrchestrator.cs`:271–274) `Contains("Sparkasse")` → `("sparkasse", "Sparkasse")` greift |
| Parser-Basisklasse | `BaseStatementFileParser` (nicht `TemplateStatementFileParser`) | Die drei Varianten unterscheiden sich im Spaltenlayout; positionsbasierte XML-Templates würden drei Template-Blöcke brauchen und könnten umbenannte/umgestellte Spalten nicht abfangen. Headernamenbasierte Zuordnung deckt alle Varianten mit einer Verarbeitung ab (Projektplan-Vorgabe) |
| Parser-Name | `Sparkasse_CSV_StatementFileParser` | Spiegelt `ING_CSV_StatementFileParser` (Dateityp `…_Csv_…`, Parser `…_CSV_…`) |
| Formathelfer | `internal static class SparkasseCsvFormat` im Namespace `FinanceManager.Infrastructure.Statements.Files` | Kapselt die einzige Quelle der Formatsignatur (Pflicht-Headernamen, quotierter CSV-Zeilensplitter, Header→Index-Map). Wird von `Sparkasse_Csv_StatementFile.Load` und `Sparkasse_CSV_StatementFileParser` gemeinsam genutzt — vermeidet doppelte Signaturdefinition |
| Erkennungssignatur | Erste nicht-leere Zeile muss als vollständig quotierte `;`-CSV-Zeile lesbar sein und den Pflichtkern aller drei Varianten enthalten: `Auftragskonto`, `Buchungstag`, `Valutadatum`, `Buchungstext`, `Verwendungszweck`, `Beguenstigter/Zahlungspflichtiger`, `Betrag`, `Waehrung`, `Info` (namensbasiert, Reihenfolge egal, `OrdinalIgnoreCase`) | Gemeinsamer Kern aller drei belegten Varianten; strenger als die Minimalanforderung (`Auftragskonto`/`Buchungstag`/`Info`) und dadurch kollisionssicher gegenüber Fremd-CSVs. Die Varianten werden **nicht** bei der Erkennung unterschieden — die Differenzierung (17 vs. 16 vs. 11 Spalten, `Kategorie`, `Kontonummer/IBAN`+`BIC (SWIFT-Code)` vs. `Kontonummer`+`BLZ`) entfällt, weil der Parser ausschließlich per Headername indiziert und die differierenden Spalten ohnehin verwirft |
| Kollisionsfreiheit | Beide Richtungen strukturell gesichert: neue Signatur verlangt Quoting + Pflichtkern → ING-CSV (unquotiert, `Bank;ING`, kein `Auftragskonto`), Backup-JSON (erste Zeile JSON), PDFs (Binär-Ablehnung in `TextStatementFile`), beliebige CSVs (fehlende Pflichtheader) laden `false`. Umgekehrt: `ING_Csv_StatementFile` sucht `Bank;ING` (kommt nicht vor), `Backup_JSON_StatementFile` scheitert am JSON-Parse, PDF-Typen an der `%PDF`-Signatur; Bestandsparser prüfen `CanParse` per `IsAssignableFrom` auf ihre konkreten Typen und beanspruchen `Sparkasse_Csv_StatementFile` nicht | Durch Code-Inspection belegt (`inventory/logic.md`); zusätzlich werden die neuen Typen am Ende der DI-Listen registriert, sodass selbst eine theoretische Doppelerkennung den Bestandstyp gewinnen ließe. Beidseitige Negativtests sichern das Verhalten |
| Pivotregel `TT.MM.JJ` | Fester Pivot 49 nach `Calendar.TwoDigitYearMax`-Semantik: `JJ ∈ 00–49 → 20JJ`, `JJ ∈ 50–99 → 19JJ`. Deterministisch im Parser implementiert (Konstante), nicht über das mutable Kultur-`TwoDigitYearMax` | Entspricht der .NET-Standardsemantik (`GregorianCalendar.TwoDigitYearMax` = 2049), die `DateTime.Parse(value, de-DE)` in `TemplateStatementFileParser.ParseVariable` (Z. 432/435) implizit bereits nutzt — konsistent zum Bestand. Beleg: `02.11.26` → 02.11.2026, `03.11.26` → 03.11.2026. Eine rollierende Fensterregel wurde verworfen, weil eine *feste* dokumentierte Regel gefordert ist. Grenze dokumentiert (Scope-Ausschluss 10) |
| `Subject`-Befüllung | `Verwendungszweck`-Inhalt wird unverändert übernommen: leer → `string.Empty` (Konvention `AddEntry`: `Subject ?? string.Empty`); bei der 11-Spalten-Variante bleibt der `MREF+…CRED+…`-Token vollständig als `Subject` stehen — keine Aufbereitung | Duplikatkriterium (`BookingDate.Date` + `Subject` OrdinalIgnoreCase + `Amount`) braucht einen stabilen, deterministischen Wert: identischer Re-Import derselben Datei/Variante erzeugt identische `Subject`-Werte → `AlreadyBooked` greift. Token-Aufbereitung (z. B. Extraktion der Mandatsreferenz) würde Information verlieren, ohne formatübergreifende Duplikaterkennung zu ermöglichen (17-/16-Spalten-Varianten liefern kein Äquivalent) — Scope-Ausschluss 9 |
| `Buchungstext`-Semantik | `Buchungstext` → `StatementMovement.PostingDescription` → `BookingDescription`; `Verwendungszweck` → `Subject` | Exakt die `TemplateStatementFileParser.ParseVariable`-Konvention (`Buchungstext`→`PostingDescription`, `Verwendungszweck`→`Description`→`Subject`, `Auftraggeber/Empfänger`→`SourceName`→`Counterparty`) |
| Gegenkonto-Spalten | `Kontonummer/IBAN`, `BIC (SWIFT-Code)` (17/16 Spalten) sowie `Kontonummer`, `BLZ` (11 Spalten) werden ignoriert | Kein Zielfeld im Datenmodell (Scope-Ausschluss 8); die 11er-Bezeichnung ist irreführend (enthält faktisch IBAN/BIC) — namensbasiert ohnehin korrekt indiziert |
| `Header`-Befüllung | `Header.IBAN` = `Header.AccountNumber` = `Auftragskonto`-Wert (getrimmt); `BankCode`, `AccountHolder`, `PeriodStart`/`End`, `Description` unbelegt | `Header.IBAN` steuert die Kontozuordnung (`Account.Iban`/`AccountLinkedIbans`, `StatementDraftService.cs`:1053–1076); `AccountNumber` wird als `StatementDraft.AccountName` übernommen (ING-Konvention: IBAN als AccountNumber). Keine weiteren Kontoangaben in der Datei vorhanden; `Description` leer → Draft-Description fällt auf den Dateinamen zurück |
| Fehlersemantik des Parsers | All-or-nothing je Datei: beschädigte Datenzeile (Feldzahl ≠ Headerzahl, Pflichtfeld `Buchungstag`/`Betrag` nicht parsebar) → `null` für die Datei; `Info ≠ „Umsatz gebucht"` → Zeile wird vor der Feldauswertung übersprungen; leere Zeilen übersprungen; keine verbliebenen Movements → `null` | „Beschädigte Dateien liefern `null`" ist die etablierte Konvention (Requirement/Plan); Statusfilter vor Feldparsen verhindert, dass anders strukturierte Nicht-Buchungszeilen den Import kippen |
| DI-Registrierungsposition | `IStatementFileParser`: `Sparkasse_CSV_StatementFileParser` nach `Backup_JSON_StatementFileParser` (akt. Z. 108). `IStatementFile`: `Sparkasse_Csv_StatementFile` nach `Backup_JSON_StatementFile` (akt. Z. 145, vor der `IStatementFileFactory`-Registrierung Z. 146) | „Neue Typen am Ende" — Erkennungsreihenfolge der `StatementFileFactory` für alle Bestandsformate bleibt unverändert (verbindliche Vorgabe) |
| Encoding-Strategie | Keine eigene Implementierung — `TextStatementFile.Load` (NUL-Byte-Ablehnung, BOM UTF-8/UTF-16LE/BE, striktes UTF-8, Round-Trip-Fallback cp1252/850/28591/437) wird per `base.Load` wiederverwendet | cp1252-Absicherung existiert bereits (`TextStatementFile.cs`:92–116); Testpflicht: mindestens ein cp1252-Fall mit Umlauten in Gegenpartei/Verwendungszweck (Bytes via `Encoding.GetEncoding(1252)` nach `Encoding.RegisterProvider`) |

## Programmabläufe

### Einzelupload → StatementDraft (Happy Path)

1. `StatementDraftsController.UploadAsync` übergibt die Rohbytes unverändert an `StatementDraftService.CreateDraftAsync` (kein Extension-/Content-Type-Check).
2. `StatementFileFactory.Load` iteriert die DI-registrierten `IStatementFile`; `Sparkasse_Csv_StatementFile.Load` ruft `base.Load` (Encoding-Erkennung inkl. cp1252, Binär-Ablehnung), liest die erste nicht-leere Zeile über `ReadContent` und prüft via `SparkasseCsvFormat.TryGetHeaderIndexMap` den Pflichtkern → `true`.
3. Parser-Probeschleife in `CreateDraftAsync` (`StatementDraftService.cs`:474–480): `Sparkasse_CSV_StatementFileParser.Parse` prüft den Typ (`is Sparkasse_Csv_StatementFile`), baut die Header→Index-Map, iteriert Datenzeilen: leere Zeilen überspringen, `Info`-Filter anwenden, Felder mappen, nach `Auftragskonto` gruppieren → je Gruppe ein `StatementParseResult` (`StatementHeader` + `StatementMovement`s mit fortlaufendem `EntryNumber`).
4. `CreateDraftHeader` erzeugt je Result einen `StatementDraft` (Original-Bytes als Attachment), setzt `DetectedAccountId` über `Header.IBAN` → `Account.Iban`/`AccountLinkedIbans` (owner-gefiltert); kein Treffer → `null` (Zuordnungsdialog).
5. `draft.AddEntry` je `StatementMovement` (`StatementDraftService.cs`:623–638); `FinishDraftAsync` persistiert und startet `ClassifyInternalAsync` (Duplikatmarkierung, Postenart, Kontakt-/Sparplan-/Wertpapier-Zuordnung).
6. Anwender sieht den Draft, klassifiziert nach Bedarf und bucht → `StatementEntry`-Sätze.

Beteiligte Klassen/Komponenten: `StatementDraftsController`, `StatementFileFactory`, `Sparkasse_Csv_StatementFile`, `SparkasseCsvFormat`, `Sparkasse_CSV_StatementFileParser`, `StatementDraftService`, `StatementDraft`, `Account`.

### Massenimport → Bankname „Sparkasse"

1. `MassImportOrchestrator.AnalyzeFile` (`MassImportOrchestrator.cs`:230–262): `IStatementFileFactory.Load` → `Sparkasse_Csv_StatementFile` gewinnt.
2. Probeschleife über alle `IStatementFileParser`: `Sparkasse_CSV_StatementFileParser.Parse` liefert Results mit `Movements.Any()` → `MassImportFileType.AccountStatement`.
3. `ResolveStatementService("Sparkasse_Csv_StatementFile")` → `Contains("Sparkasse")` → `("sparkasse", "Sparkasse")` — Anzeige „Sparkasse" im Prüf-Dialog.

Beteiligte Klassen/Komponenten: `MassImportOrchestrator`, `StatementFileFactory`, `Sparkasse_Csv_StatementFile`, `Sparkasse_CSV_StatementFileParser`.

### Duplikaterkennung beim Re-Import

1. Erneuter Upload derselben Datei: gleiche `BookingDate` + `Subject` + `Amount`-Kombinationen.
2. `ClassifyInternalAsync` (`StatementDraftService.Classification.cs`:184–246) matcht gegen `Postings`/`StatementEntries` → `MarkAlreadyBooked()` → Eintragsstatus `AlreadyBooked` statt Doppelbuchung.

### Nicht-erkannt-Pfad (Fremdformat)

1. `Sparkasse_Csv_StatementFile.Load` liefert `false` (fehlende Pflichtheader, fehlendes Quoting, Binärinhalt) → `StatementFileFactory` probiert den nächsten Typ; endet die Liste → `null`.
2. Massenimport: `Unknown` + Review-Dialog mit lokalisierter Meldung; Einzelupload: kein Draft, kein Teildatensatz.
3. Parser-Seite: Fremd-`IStatementFile`-Typ oder abweichender Header → `Parse` → `null` (Probeschleife geht weiter).

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `SparkasseCsvFormat` (`FinanceManager.Infrastructure/Statements/Files/SparkasseCsvFormat.cs`) | `internal static` Hilfsklasse | Formatkonstanten und -helfer: `RequiredHeaderNames` (9 Pflichtheader, `OrdinalIgnoreCase`), `TrySplitQuotedCsvLine` (zerlegt `"…";"…"`-Zeilen inkl. `""`-Escaping; `false` bei unquotierten/malformierten Zeilen), `TryGetHeaderIndexMap` (Header→Index-Map oder `false` bei fehlendem Pflichtkern), `ParseTwoDigitYearDate` (Pivotregel 49), `InfoBookedText` (`"Umsatz gebucht"`). Einzige Quelle der Formatsignatur |
| `Sparkasse_Csv_StatementFile` (`Files/Sparkasse_Csv_StatementFile.cs`) | Klasse (`TextStatementFile`-Ableitung) | `Load`: `base.Load` + erste nicht-leere Zeile muss den Pflichtkern liefern (`SparkasseCsvFormat.TryGetHeaderIndexMap`); sonst `false` |
| `Sparkasse_CSV_StatementFileParser` (`Parsers/Sparkasse_CSV_StatementFileParser.cs`) | Klasse (`BaseStatementFileParser`-Ableitung) | `Parse`: Typprüfung → Header-Map → Zeilenverarbeitung (Leerzeilen skip → `Info`-Filter → `SparkasseCsvFormat.TrySplitQuotedCsvLine` → Feld-Mapping → Pflichtfeld-Parsen) → Gruppierung je `Auftragskonto` → `IReadOnlyList<StatementParseResult>`; `null` bei Fremdtyp, fehlendem Pflichtkern, beschädigter Datenzeile oder leerem Ergebnis. `ParseDetails` delegiert an `Parse` |
| `Sparkasse_Csv_StatementFileTests_Load` (`FinanceManager.Tests/Statements/`) | Testklasse | Erkennung der drei Varianten, Negativfälle (ING-CSV, Backup-JSON, PDF-Binär, Fremd-CSV, leer), Encoding (cp1252, UTF-8-BOM, UTF-16), Factory-Auflösung in beide Richtungen |
| `Sparkasse_CSV_StatementFileParserTests_FieldMapping` (`FinanceManager.Tests/Statements/`) | Testklasse | Feld-Mapping je Variante: Datum/Pivot, Vorzeichen, `Subject` (leer + `MREF+`-Token), Gegenpartei, Währung, `ValutaDate`-Fallback, Header-Felder |
| `Sparkasse_CSV_StatementFileParserTests_Filtering` (`FinanceManager.Tests/Statements/`) | Testklasse | `Info`-Statusfilter, Leerzeilen, Fehlerfälle → `null`, Fremdtyp → `null` |
| `Sparkasse_CSV_StatementFileParserTests_Grouping` (`FinanceManager.Tests/Statements/`) | Testklasse | Sammeldatei-Gruppierung je `Auftragskonto`, Reihenfolgetreue, `EntryNumber` |
| `StatementDraftServiceTests_SparkasseCsv` (`FinanceManager.Tests/Statements/`) | Testklasse | Service-Level `CreateDraftAsync` mit Inline-Sparkasse-CSV-Bytes (In-Memory-SQLite, manuell registrierte `IStatementFile`/`IStatementFileParser` wie in `StatementDraftServiceTests`): Kontozuordnung über IBAN, Duplikatmarkierung |
| `SparkasseCsvImportPlaywrightTests` (`FinanceManager.Tests.E2E/Tests/Import/`) | E2E-Testklasse | Realer Browser-Upload über `#Import`, Draft-Nachweis, Re-Import-Duplikat, Fremd-CSV-Negativfall (s. E2E-Abschnitt) |

## Änderungen an bestehenden Klassen

### `ServiceCollectionExtensions` (`FinanceManager.Infrastructure/ServiceCollectionExtensions.cs`)

- **Neue Registrierungen:** `services.AddScoped<IStatementFileParser, Sparkasse_CSV_StatementFileParser>()` unmittelbar nach `Backup_JSON_StatementFileParser` (akt. Z. 108); `services.AddScoped<IStatementFile, Sparkasse_Csv_StatementFile>()` unmittelbar nach `Backup_JSON_StatementFile` (akt. Z. 145) — Reihenfolge der Bestandstypen unverändert.

### `MassImportOrchestratorTests` (`FinanceManager.Tests/Statements/`)

- **Neue Testmethode:** `ProcessAsync_ShouldReportAccountStatement_WithBankSparkasse_ForSparkasseCsv` — `AnalyzeFile`-Ergebnis `MassImportFileType.AccountStatement` + DisplayName „Sparkasse" für eine Inline-Sparkasse-CSV.

### `ablauf-technisch.md` (`Docs/help/kontoauszuege-und-import/`)

- **Geänderter Abschnitt:** „Formaterkennung" — Ergänzung des Sparkasse-CSV-Formats: drei Header-Varianten (17/16/11 Spalten), vollständig quotierte `;`-CSV, headernamenbasierte Spaltenzuordnung über `SparkasseCsvFormat`, Pivotregel für `TT.MM.JJ`, `Info`-Filter `Umsatz gebucht`, Gruppierung je `Auftragskonto`.

### `ablauf-anwender.md` (`Docs/help/kontoauszuege-und-import/`)

- **Geänderter Abschnitt:** „1. Datei importieren" — kurzer Hinweis, dass die Sparkasse-Umsatzexporte („CSV", „camt.052 als CSV", „MT940 als CSV") unverändert hochgeladen werden können.

## Datenbankmigrationen

Keine. Es werden keine persistierten Felder oder Entitäten hinzugefügt — die AGENT.md-Regeln zu Backup-DTOs und `EnumCoverageTests` greifen nicht (`ImportFormat` bleibt unverändert).

## Validierungsregeln

| Feld / Objekt | Regel | Fehlerfall |
|---------------|-------|------------|
| Headerzeile (`Sparkasse_Csv_StatementFile.Load`) | Erste nicht-leere Zeile muss vollständig quotiert sein und alle 9 Pflichtheadernamen enthalten (OrdinalIgnoreCase, Reihenfolge egal) | `Load` → `false` (nächster Dateityp; ggf. „nicht erkannt") |
| Datenzeile (Parser) | Feldzahl muss exakt der Headerzahl entsprechen (`TrySplitQuotedCsvLine`) | `Parse` → `null` für die Datei (beschädigt) |
| `Info` | Nur Zeilen mit Wert `Umsatz gebucht` (OrdinalIgnoreCase, getrimmt) erzeugen `StatementMovement`s; Filterung vor Feldparsen | Zeile wird übersprungen; bleiben keine Zeilen → `Parse` → `null` |
| `Buchungstag` | `TT.MM.JJ` exakt, Pivotregel 49 (`JJ ≤ 49` → 20xx, `JJ ≥ 50` → 19xx) | Nicht parsebar → `Parse` → `null` |
| `Valutadatum` | `TT.MM.JJ` mit Pivotregel; **leer → Fallback `BookingDate`** | Nicht-leer und nicht parsebar → `Parse` → `null` |
| `Betrag` | `decimal.Parse` mit `de-DE` (Dezimalkomma), Vorzeichen bleibt erhalten | Nicht parsebar → `Parse` → `null` |
| `Verwendungszweck`, `Beguenstigter/Zahlungspflichtiger`, `Waehrung` | Optional; leer → `Subject` = `string.Empty`, `Counterparty` = `null`, `CurrencyCode` = `null` (Draft-Default `EUR`) | Kein Fehler — Zeile wird mit vorhandenen Angaben erzeugt |
| `Auftragskonto` | Nicht-leer je Datenzeile (Gruppierungsschlüssel, `OrdinalIgnoreCase`-normalisiert) | Leer → Zeile wird übersprungen und als Warnung geloggt |

## Konfigurationsänderungen

Keine.

## Seiteneffekte und Risiken

- **Erkennungsreihenfolge:** Die neuen Typen stehen am Ende der DI-Listen; Bestandsformate werden unverändert in derselben Reihenfolge geprüft. Kein Risiko für ING/Barclays/Wüstenrot/PDF/Backup.
- **Fremd-CSV-Kollision:** Eine Fremd-CSV mit identischem Pflichtheader-Kern und Vollquoting würde beansprucht — fachlich unwahrscheinlich (distinctive Sparkasse-Spaltennamen); der Parser akzeptiert zudem nur exakt `TT.MM.JJ`-Datumswerte und Dezimalkomma-Beträge und fällt sonst auf `null` zurück.
- **Duplikaterkennung bei leerem `Subject`:** In den 17-/16-Spalten-Dateien ist `Verwendungszweck` leer → `Subject` = `string.Empty`; zwei gleichbeträgige Buchungen am selben Tag ohne Zweck wären nicht unterscheidbar — identisch zur Bestandssemantik anderer Formate (Duplikatkriterium unverändert).
- **cp1252-Round-Trip-Mehrdeutigkeit:** `TextStatementFile` wählt die erste verlustfrei round-trippende Codepage (1252 vor 850/28591/437) — für Sparkasse-Exporte korrekt; dokumentiertes Bestandsverhalten.
- **Bestehende Tests:** Keine Anpassungen erwartet; `EnumCoverageTests` unberührt (keine neuen Enum-Member). Baseline: Statements-Teilsuite 150/150 grün (Inventur).

## Umsetzungsreihenfolge

1. **`SparkasseCsvFormat` anlegen** (`Files/SparkasseCsvFormat.cs`)
   - Voraussetzungen: Keine
   - Beschreibung: `internal static` Hilfsklasse mit `RequiredHeaderNames`, `InfoBookedText`, `TrySplitQuotedCsvLine`, `TryGetHeaderIndexMap`, `ParseTwoDigitYearDate` (Pivot 49, dokumentiert).

2. **`Sparkasse_Csv_StatementFile` anlegen** (`Files/Sparkasse_Csv_StatementFile.cs`)
   - Voraussetzungen: Schritt 1
   - Beschreibung: `TextStatementFile`-Ableitung; `Load` = `base.Load` + Pflichtkern-Prüfung der ersten nicht-leeren Zeile über `SparkasseCsvFormat.TryGetHeaderIndexMap`; XML-Dokumentation (drei Varianten, generisch — keine Institutsbindung).

3. **`Sparkasse_CSV_StatementFileParser` anlegen** (`Parsers/Sparkasse_CSV_StatementFileParser.cs`)
   - Voraussetzungen: Schritte 1–2
   - Beschreibung: `BaseStatementFileParser`-Ableitung; `Parse` implementiert Typprüfung, Header-Map, Statusfilter, Feld-Mapping, `Auftragskonto`-Gruppierung und Fehler-`null`-Semantik; `ParseDetails` delegiert. Kommentar-Dokumentation der Pivotregel und des unveränderten `MREF+`-`Subject`.

4. **DI-Registrierung** (`ServiceCollectionExtensions.cs`)
   - Voraussetzungen: Schritte 2–3
   - Beschreibung: `Sparkasse_CSV_StatementFileParser` nach `Backup_JSON_StatementFileParser` (akt. Z. 108); `Sparkasse_Csv_StatementFile` nach `Backup_JSON_StatementFile` (akt. Z. 145).

5. **Unit-Tests anlegen** (`FinanceManager.Tests/Statements/`)
   - Voraussetzungen: Schritte 1–4; Testinfrastruktur (`NullLogger<T>`, `Encoding.RegisterProvider`, In-Memory-SQLite-Setup analog `StatementDraftServiceTests`) ist vorhanden
   - Beschreibung: Vier neue Testklassen (Load, FieldMapping, Filtering, Grouping) mit anonymisierten Inline-CSV-Inhalten nach Vorlage der `_scraptchpad`-Dateien; plus `StatementDraftServiceTests_SparkasseCsv` und eine Ergänzung in `MassImportOrchestratorTests`.

6. **E2E-Tests anlegen** (`FinanceManager.Tests.E2E/Tests/Import/SparkasseCsvImportPlaywrightTests.cs`)
   - Voraussetzungen: Schritte 1–4; Playwright-Infrastruktur (`PlaywrightWebAppFixture`, `AuthGateway`, `TestUserSeeder`, `AccountsApiSeedHelper`, `BrowserApiHelper`, `#Import input[type=file]`) ist vorhanden
   - Beschreibung: E2E-Szenarien gemäß Abschnitt „E2E-Tests".

7. **Hilfedoku ergänzen** (`Docs/help/kontoauszuege-und-import/`)
   - Voraussetzungen: Schritte 1–4
   - Beschreibung: `ablauf-technisch.md` (Abschnitt „Formaterkennung") und `ablauf-anwender.md` (Abschnitt „Datei importieren") um die Sparkasse-CSV-Varianten ergänzen.

## Tests

### Neue Tests

Inline-CSV-Inhalte werden anonymisiert aus den `_scraptchpad`-Vorlagen übernommen (eigene Test-IBANs/-BICs/-Namen, z. B. `DE44500105170648489890`, `Musterperson, Max`, `MREF+E000000000001.01.20200001CRED+DE00ZZZ00000000000`), CRLF-Zeilenenden wie in den Originalen.

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `CreateSparkasseCsvBytes(content, encoding)` | Hilfsmethode (je Testklasse lokal, analog `CreateIngCsvBytes`) | Bytes aus Inline-CSV; für cp1252 `Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)` + `GetEncoding(1252)` |
| `Load_ShouldReturnTrue_For17ColumnVariant` | `Sparkasse_Csv_StatementFileTests_Load` | Signatur der 17-Spalten-Variante |
| `Load_ShouldReturnTrue_For16ColumnVariant` | `Sparkasse_Csv_StatementFileTests_Load` | Signatur der camt52-CSV-Variante (v2/v8 identisch — ein Fall) |
| `Load_ShouldReturnTrue_For11ColumnVariant` | `Sparkasse_Csv_StatementFileTests_Load` | Signatur der MT940-CSV-Variante |
| `Load_ShouldReturnFalse_ForIngCsv` | `Sparkasse_Csv_StatementFileTests_Load` | `Bank;ING`-Datei wird nicht beansprucht |
| `Load_ShouldReturnFalse_ForBackupJson` | `Sparkasse_Csv_StatementFileTests_Load` | Backup-NDJSON wird nicht beansprucht |
| `Load_ShouldReturnFalse_ForPdfBytes` | `Sparkasse_Csv_StatementFileTests_Load` | `%PDF-`-Binärbytes (NUL-Byte-Ablehnung) |
| `Load_ShouldReturnFalse_ForGenericCsv` | `Sparkasse_Csv_StatementFileTests_Load` | Beliebige CSV ohne Pflichtkern |
| `Load_ShouldReturnFalse_ForUnquotedHeader` | `Sparkasse_Csv_StatementFileTests_Load` | Gleiche Headernamen ohne Quoting → `false` |
| `Load_ShouldDetectCp1252_AndDecodeUmlauts` | `Sparkasse_Csv_StatementFileTests_Load` | cp1252-Bytes mit Umlaut → `Load` true, `ReadContent` liefert korrektes Zeichen |
| `FactoryLoad_ShouldResolveSparkasseCsv_ForAllVariants` | `Sparkasse_Csv_StatementFileTests_Load` | `ServiceCollection` mit allen `IStatementFile` in Produktivreihenfolge → `StatementFileFactory.Load` liefert `Sparkasse_Csv_StatementFile` |
| `FactoryLoad_ShouldStillResolveExistingTypes_ForForeignFiles` | `Sparkasse_Csv_StatementFileTests_Load` | Gegenrichtung: ING-CSV-Bytes → `ING_Csv_StatementFile`; Backup-Bytes → `Backup_JSON_StatementFile` |
| `Parse_ShouldMapAllFields_For17ColumnVariant` | `Sparkasse_CSV_StatementFileParserTests_FieldMapping` | `BookingDate` 02.11.2026, `ValutaDate` 03.11.2026, `Amount` +139,00m, `Subject` `string.Empty`, `Counterparty`, `PostingDescription` `SONST.GUTSCHRIFT`, `CurrencyCode` `EUR` |
| `Parse_ShouldMapFields_For16ColumnVariant` | `Sparkasse_CSV_StatementFileParserTests_FieldMapping` | Gleiche Assertions ohne `Kategorie`-Spalte |
| `Parse_ShouldKeepMt940TokenAsSubject_For11ColumnVariant` | `Sparkasse_CSV_StatementFileParserTests_FieldMapping` | `Subject` enthält den `MREF+…CRED+…`-Token unverändert; `Kontonummer`/`BLZ` werden ignoriert |
| `Parse_ShouldApplyPivotRule_ForTwoDigitYear` | `Sparkasse_CSV_StatementFileParserTests_FieldMapping` | `[Theory]`: `26`→2026, `00`→2000, `49`→2049, `50`→1950, `99`→1999 |
| `Parse_ShouldKeepNegativeSign_ForDebitAmount` | `Sparkasse_CSV_StatementFileParserTests_FieldMapping` | `"-206,44"` → `Amount` -206,44m |
| `Parse_ShouldFallbackValutaDateToBookingDate_WhenEmpty` | `Sparkasse_CSV_StatementFileParserTests_FieldMapping` | Leeres `Valutadatum` → `ValutaDate` = `BookingDate` |
| `Parse_ShouldSetHeaderFields_FromAuftragskonto` | `Sparkasse_CSV_StatementFileParserTests_FieldMapping` | `Header.IBAN` und `Header.AccountNumber` = `Auftragskonto` |
| `Parse_ShouldDecodeCp1252Umlaut_ForCounterparty` | `Sparkasse_CSV_StatementFileParserTests_FieldMapping` | cp1252-Bytes → `Counterparty` mit korrektem Umlaut (Ende-zu-Ende über `Load` + `Parse`) |
| `Parse_ShouldSkipRows_WhenInfoNotBooked` | `Sparkasse_CSV_StatementFileParserTests_Filtering` | `[Theory]` mit `Vorgemerkt`/leerem `Info` — nur `Umsatz gebucht` landet in `Movements` |
| `Parse_ShouldReturnNull_WhenNoBookedRows` | `Sparkasse_CSV_StatementFileParserTests_Filtering` | Alle Zeilen gefiltert → `null` |
| `Parse_ShouldSkipEmptyLines` | `Sparkasse_CSV_StatementFileParserTests_Filtering` | Leerzeilen zwischen Datenzeilen werden ignoriert |
| `Parse_ShouldReturnNull_ForForeignStatementFileType` | `Sparkasse_CSV_StatementFileParserTests_Filtering` | `FakeLineStatementFile`/anderer `IStatementFile`-Typ → `null` |
| `Parse_ShouldReturnNull_WhenRowFieldCountDiffers` | `Sparkasse_CSV_StatementFileParserTests_Filtering` | Datenzeile mit abweichender Feldzahl → `null` |
| `Parse_ShouldReturnNull_WhenRequiredFieldUnparseable` | `Sparkasse_CSV_StatementFileParserTests_Filtering` | `[Theory]`: defektes `Buchungstag` bzw. `Betrag` → `null` |
| `Parse_ShouldReturnSingleResult_ForSingleAccount` | `Sparkasse_CSV_StatementFileParserTests_Grouping` | Ein `Auftragskonto` → genau ein `StatementParseResult` |
| `Parse_ShouldReturnResultPerAccount_ForSammeldatei` | `Sparkasse_CSV_StatementFileParserTests_Grouping` | Zwei `Auftragskonto`-Werte (verschachtelte Zeilen) → zwei Results mit eigenem `Header.IBAN` |
| `Parse_ShouldPreserveFileOrder_AndNumberEntries` | `Sparkasse_CSV_StatementFileParserTests_Grouping` | Movements in Dateireihenfolge, `EntryNumber` fortlaufend je Result |
| `ProcessAsync_ShouldReportAccountStatement_WithBankSparkasse_ForSparkasseCsv` | `MassImportOrchestratorTests` (Ergänzung) | `AnalyzeFile` → `AccountStatement` + DisplayName „Sparkasse" |
| `CreateDraftAsync_ShouldCreateEntries_AndDetectAccount_ForSparkasseCsv` | `StatementDraftServiceTests_SparkasseCsv` | In-Memory-Setup: Konto mit Test-IBAN → Draft mit 3 Entries, `DetectedAccountId` gesetzt, Feldwerte korrekt |
| `CreateDraftAsync_ShouldCreateDraft_WithoutDetectedAccount_WhenIbanUnknown` | `StatementDraftServiceTests_SparkasseCsv` | Kein Konto → Draft dennoch erzeugt, `DetectedAccountId` = `null` |
| `CreateDraftAsync_ShouldMarkAlreadyBooked_WhenMatchingEntryExists` | `StatementDraftServiceTests_SparkasseCsv` | Bestehender `StatementEntry`/`Posting` mit gleichem `BookingDate`+`Subject`+`Amount` → Entry `AlreadyBooked` |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `MassImportOrchestratorTests` | Eine neue Testmethode (s. oben) — keine Änderung bestehender Methoden |

Darüber hinaus: keine. Signaturen, Verhalten und Datenstrukturen der Bestandstypen bleiben unverändert; `StatementParserAdapterTests` läuft unverändert weiter (die dortige Fremdformat-`null`-Prüfung gilt weiterhin für alle Bestandsparser).

### E2E-Tests (primärer Funktionsnachweis)

Das Feature ist ein nutzergetriebener Import — der tatsächliche Benutzerfluss (Upload über die echte UI → Draft → Buchung) wird durch Playwright-Tests nachgewiesen. Wiederverwendete Infrastruktur: `PlaywrightWebAppFixture`/`PlaywrightBrowserSession`, `AuthGateway.LoginAsync`, `TestUserSeeder` (User + Self-Contact), `AccountsApiSeedHelper.CreateAccountAsync` (Konto mit der Test-IBAN), `BrowserApiHelper.PostMultipartAsync`/`GetJsonAsync`/`PostJsonAsync`/`PostWithStatusAsync` (Upload-, Draft-Detail- und Buchungs-Endpunkte), UI-Selektoren `#Import input[type=file]`, `.import-success`, `.mass-import-dialog` — identisch zu `HomeMassImportPlaywrightTests`.

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | Happy Path: 17-Spalten-CSV über die echte UI (`#Import`) hochladen → Direktimport ohne Review-Dialog (`.import-success` + Draft-Link) → Draft-Detailseite zeigt 3 Einträge → Kontakt zuordnen → buchen → `Posting`s existieren | `SparkasseCsvImportPlaywrightTests.UploadSparkasseCsv_ViaUi_ShouldImportAndBook` | Upload erzeugt `StatementDraft` mit allen Umsätzen (Daten 2026, `+139,00 EUR`, Gegenpartei, `EUR`); automatische Kontozuordnung; klassifizier-/buchbar → `StatementEntry` | Nachweis des kompletten Benutzerflusses inkl. UI-Upload und Buchung — Unit-Tests decken nur den Parser |
| Pflicht | Re-Import desselben Zeitraums nach erfolgreicher Buchung → neue Draft-Einträge mit Status `AlreadyBooked` statt Doppelbuchung | `SparkasseCsvImportPlaywrightTests.UploadSparkasseCsv_Reimport_ShouldMarkDuplicates` | Duplikatmarkierung beim erneuten Upload | Duplikatverhalten entsteht erst im Zusammenspiel Parser → Draft → Klassifikation gegen gebuchte Sätze |
| Pflicht | Fehlzuordnungs-Negativfall: Fremd-CSV (quotiert, aber ohne `Auftragskonto`-Pflichtkern) über die UI → Review-Dialog mit „nicht erkannt"-Meldung, kein Draft | `SparkasseCsvImportPlaywrightTests.UploadForeignCsv_ViaUi_ShouldShowUnknownInReviewDialog` | Unbekannte CSVs landen im „nicht erkannt"-Pfad | Verifiziert, dass die neue Signatur keine Fremd-CSVs beansprucht — sichtbar im echten UI-Dialog |
| Optional | 11-Spalten-Variante (MT940-CSV) per API-Upload → Draft mit `MREF+`-`Subject` | `SparkasseCsvImportPlaywrightTests.UploadSparkasseMt940Csv_ViaApi_ShouldCreateDraft` | Alle belegten Varianten importierbar | Variantenbreite; API-Upload reicht (UI-Pfad durch Pflichttest abgedeckt) |

Welche bestehenden E2E-Tests müssen angepasst werden?

Keine. `HomeMassImportPlaywrightTests` (u. a. `UploadIngCsvNewFormat_ViaUi_ShouldImportWithoutReviewDialog`, `UploadUnrecognizedFile_ViaUi_…`) bleibt unverändert gültig — ING-CSV und generische Fremddateien werden weiterhin über die Bestandspfade behandelt.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path Einzelupload | Anwender lädt `*-umsatz-csv.CSV` (17 Spalten) im Import-Widget hoch | Benutzer angemeldet; Konto mit IBAN `DE60400501500454091869` existiert; kein Draft vorhanden | UI-Upload → `Sparkasse_Csv_StatementFile` erkennt → Parser gruppiert → `StatementDraft` + Klassifikation → Detailseite → Kontakt zuordnen → Buchen | `.import-success` mit Draft-Link; Draft enthält 3 Einträge (01.09./01.10./02.11.2026, je `+139,00 EUR`, `SONST.GUTSCHRIFT`, Gegenpartei); `DetectedAccountId` gesetzt; nach Buchung `StatementEntry`-Sätze auf dem Konto | E2E `UploadSparkasseCsv_ViaUi_ShouldImportAndBook`; Unit-Tests FieldMapping/Grouping |
| 2 | Massenimport mit Bankanzeige | Anwender lädt die 11-Spalten-CSV über den Massenimport hoch | Benutzer angemeldet; Konto vorhanden oder nicht | Massenupload → `AnalyzeFile` → `AccountStatement`, Service „Sparkasse" | Prüf-Dialog (sofern Prüfung nötig) bzw. Ergebnis zeigt Bank „Sparkasse"; Draft je `Auftragskonto` | Unit `MassImportOrchestratorTests`; E2E `UploadSparkasseMt940Csv_ViaApi_ShouldCreateDraft` |
| 3 | Duplikat beim Re-Import | Anwender lädt dieselbe Datei erneut hoch | Zeitraum bereits importiert und gebucht | Upload → Draft-Erzeugung → `ClassifyInternalAsync` | Einträge als `AlreadyBooked` markiert, keine Doppelbuchung | E2E `UploadSparkasseCsv_Reimport_ShouldMarkDuplicates`; Unit `…ShouldMarkAlreadyBooked_WhenMatchingEntryExists` |
| 4 | Konto nicht zuordenbar | Upload einer Sparkasse-CSV ohne vorhandenes Konto zur `Auftragskonto`-IBAN | Kein Konto mit passender IBAN | Upload → Draft-Erzeugung → `CreateDraftHeader` findet kein `Account.Iban`/`AccountLinkedIbans`-Match | Draft existiert, `DetectedAccountId` = `null`; bestehender Zuordnungs-/Prüfdialog greift — kein automatisch angelegtes Konto | Unit `…ShouldCreateDraft_WithoutDetectedAccount_WhenIbanUnknown` |
| 5 | Fremdformat unverändert | Upload ING-CSV / Backup-JSON / PDF / beliebige CSV | wie bisher | Upload → `Sparkasse_Csv_StatementFile.Load` = `false` → Bestandstyp gewinnt bzw. `Unknown` | ING/PDF/Backup importieren wie bisher; generische CSV erscheint im Review-Dialog als nicht erkannt | Unit `Load_ShouldReturnFalse_*`, `FactoryLoad_ShouldStillResolveExistingTypes_*`; E2E `UploadForeignCsv_ViaUi_ShouldShowUnknownInReviewDialog`; bestehende E2E-Tests bleiben grün |

## Offene Punkte

Keine.

Die im Projektplan getroffenen Entscheidungen (headernamenbasierte Spaltenzuordnung, feste dokumentierte Pivotregel, nur `Umsatz gebucht`, Sammeldatei-Gruppierung je `Auftragskonto`, cp1252-Absicherung, Bankname „Sparkasse" über den Klassennamen, unveränderte Erkennungsreihenfolge, kein PDF/kein Riester-Spezialfall) sind verbindlich umgesetzt; die verbleibenden Implementierungsentscheidungen (Pivot 49, `Subject` = unveränderter `Verwendungszweck`-Inhalt, All-or-nothing-Fehlersemantik, `ValutaDate`-Fallback) sind unter „Designentscheidungen" festgelegt. Die Scope-Ausschlüsse 9 und 10 wurden am 2026-11-23 vom Anwender bestätigt.
