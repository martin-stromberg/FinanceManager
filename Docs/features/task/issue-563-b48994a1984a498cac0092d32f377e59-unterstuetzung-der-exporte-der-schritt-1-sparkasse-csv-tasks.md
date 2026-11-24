# Tasks: Schritt 1 — Import der Sparkasse-Umsatz-CSV (drei Header-Varianten)

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Logik | `SparkasseCsvFormat` als `internal static` Hilfsklasse in `Files/` anlegen (`RequiredHeaderNames`, `InfoBookedText`, `TrySplitQuotedCsvLine`, `TryGetHeaderIndexMap`, `ParseTwoDigitYearDate` mit Pivot 49) | Offen | — |
| 2 | Logik | `Sparkasse_Csv_StatementFile` in `Files/` anlegen (`TextStatementFile`-Ableitung; `Load` = `base.Load` + Pflichtkern-Prüfung der ersten nicht-leeren Zeile) | Offen | — |
| 3 | Logik | `Sparkasse_CSV_StatementFileParser` in `Parsers/` anlegen (`BaseStatementFileParser`-Ableitung; Typprüfung, Header-Map, `Info`-Filter, Feld-Mapping, `Auftragskonto`-Gruppierung, `null`-Fehlersemantik; `ParseDetails` delegiert) | Offen | — |
| 4 | Logik | `ParseTwoDigitYearDate`-Pivotregel (49) und unveränderte `MREF+`-`Subject`-Übernahme im Parser-Code dokumentieren | Offen | — |
| 5 | Konfiguration/DI | `IStatementFileParser`-Registrierung `Sparkasse_CSV_StatementFileParser` nach `Backup_JSON_StatementFileParser` in `ServiceCollectionExtensions.cs` (akt. Z. 108) | Offen | — |
| 6 | Konfiguration/DI | `IStatementFile`-Registrierung `Sparkasse_Csv_StatementFile` nach `Backup_JSON_StatementFile` in `ServiceCollectionExtensions.cs` (akt. Z. 145) | Offen | — |
| 7 | Tests | `Sparkasse_Csv_StatementFileTests_Load` anlegen (Varianten-Erkennung, Negativfälle ING/Backup/PDF/Fremd-CSV/unquotiert, cp1252-Encoding, Factory-Auflösung in beide Richtungen) | Offen | — |
| 8 | Tests | `Sparkasse_CSV_StatementFileParserTests_FieldMapping` anlegen (Feld-Mapping je Variante, Pivot-Theory, Vorzeichen, `MREF+`-`Subject`, `ValutaDate`-Fallback, Header-Felder, cp1252-Umlaut) | Offen | — |
| 9 | Tests | `Sparkasse_CSV_StatementFileParserTests_Filtering` anlegen (`Info`-Statusfilter, Leerzeilen, Fremdtyp → `null`, Feldzahl-/Parse-Fehler → `null`) | Offen | — |
| 10 | Tests | `Sparkasse_CSV_StatementFileParserTests_Grouping` anlegen (Sammeldatei je `Auftragskonto`, Dateireihenfolge, `EntryNumber`) | Offen | — |
| 11 | Tests | `StatementDraftServiceTests_SparkasseCsv` anlegen (Draft-Erzeugung, IBAN-Kontozuordnung, Draft ohne Konto-Treffer, `AlreadyBooked`-Markierung) | Offen | — |
| 12 | Tests | `MassImportOrchestratorTests` um `ProcessAsync_ShouldReportAccountStatement_WithBankSparkasse_ForSparkasseCsv` ergänzen | Offen | — |
| 13 | E2E-Tests | `SparkasseCsvImportPlaywrightTests.UploadSparkasseCsv_ViaUi_ShouldImportAndBook` anlegen (UI-Upload 17-Spalten → `.import-success` → Draft → Kontakt → Buchen → Postings) | Offen | — |
| 14 | E2E-Tests | `SparkasseCsvImportPlaywrightTests.UploadSparkasseCsv_Reimport_ShouldMarkDuplicates` anlegen (Re-Import nach Buchung → `AlreadyBooked`) | Offen | — |
| 15 | E2E-Tests | `SparkasseCsvImportPlaywrightTests.UploadForeignCsv_ViaUi_ShouldShowUnknownInReviewDialog` anlegen (Fremd-CSV ohne Pflichtkern → Review-Dialog) | Offen | — |
| 16 | E2E-Tests | `SparkasseCsvImportPlaywrightTests.UploadSparkasseMt940Csv_ViaApi_ShouldCreateDraft` anlegen (11-Spalten-Variante via `PostMultipartAsync` → Draft mit `MREF+`-`Subject`) | Offen | — |
| 17 | Dokumentation | `Docs/help/kontoauszuege-und-import/ablauf-technisch.md`: Abschnitt „Formaterkennung" um Sparkasse-CSV (drei Varianten, quotierte `;`-CSV, headernamenbasiert, Pivotregel, `Info`-Filter, `Auftragskonto`-Gruppierung) ergänzen | Offen | — |
| 18 | Dokumentation | `Docs/help/kontoauszuege-und-import/ablauf-anwender.md`: Hinweis auf unterstützte Sparkasse-Umsatzexporte im Abschnitt „Datei importieren" ergänzen | Offen | — |
