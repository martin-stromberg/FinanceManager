# Logik — Schritt 2 (MT940)

Schritt-1-Vorbilder im Detail, Datenmodell-Mapping, Konventionen und die für MT940 relevanten
Eigenheiten des Belegformats.

## 1. Schritt-1-Vorbilder (als Muster zu übernehmen)

### `Sparkasse_Csv_StatementFile` — Dateityp
`FinanceManager.Infrastructure/Statements/Files/Sparkasse_Csv_StatementFile.cs`:17–46

- Klasse erbt `TextStatementFile`, Konstruktor nimmt `ILogger<T>` → `base(logger)`.
- `Load` = `base.Load` (Encoding/Binär-Erkennung) **+** formatspezifische Signatur auf dem
  decodierten Zeilenstrom: erste nicht-leere Zeile (`SparkasseCsvFormat.IsBlankLine`-tolerant)
  muss die Format-Signatur erfüllen. Für MT940: erste nicht-leere Zeile(n) müssen die
  SWIFT-Blockstruktur tragen (`:20:`-Blockanfang; `:25:`-Zeile als verstärkendes Merkmal).

### `SparkasseCsvFormat` — interner Format-Helper
`FinanceManager.Infrastructure/Statements/Files/SparkasseCsvFormat.cs`:11–222

| Mitglied | Zeile | Übertragbares Muster |
|----------|-------|----------------------|
| `RequiredHeaderNames` | :17–28 | Format-Signatur als dokumentierte Konstante — für MT940: Pflicht-Tag-Struktur. |
| `IsBlankLine` | :43–44 | `null`/Whitespace/`U+FEFF`-Rest als Leerzeile — direkt für die führende Leerzeile der MT940-Datei wiederverwendbar (Helper ist `internal static`, gleiche Assembly). |
| `TrySplitQuotedCsvLine` | :75–143 | Strikte Struktur-Validierung mit `out`-Parameter-Muster. |
| `TryGetHeaderIndexMap` | :159–187 | Signaturprüfung = Struktur **+** Pflichtmerkmale. |
| `ParseTwoDigitYearDate` | :196–221 | Strenge Positionsprüfung + fester Pivot 49 (`TwoDigitYearPivot` :54) — **MT940 braucht denselben Pivot** für `YYMMDD` in `:61:` und `:60F:`/`:62F:` (`260803` → 2026); die Methode parst `TT.MM.JJ`, für `YYMMDD` ist ein eigenes Gegenstück nötig (Pivot-Regel wiederverwenden/dokumentieren). |

### `Sparkasse_CSV_StatementFileParser` — Parser
`FinanceManager.Infrastructure/Statements/Parsers/Sparkasse_CSV_StatementFileParser.cs`:19–259

| Aspekt | Zeile | Muster für MT940 |
|--------|-------|------------------|
| Typcheck + Exception→`null` | :44–57 | `is not Sparkasse_MT940_StatementFile → null`; `ParseInternal` in try/catch, `LogError` → `null`. |
| `ParseDetails` → `Parse` | :65–66 | Delegation (kein Wertpapier-Detailpfad für MT940). |
| Erste nicht-leere Zeile finden | :70–75 | `lines.FindIndex(l => !SparkasseCsvFormat.IsBlankLine(l))` — identisch anwendbar (führende Leerzeile). |
| All-or-nothing | :95–99, :173–195 | Strukturell beschädigter Pflicht-Satz (`:61:` ohne parsebares Datum/Betrag) → `null` für die Datei; Logging `LogWarning` mit Positionsangabe. |
| Fachlicher Skip | :158–161, :163–168 | `Info != „Umsatz gebucht"` → Zeile überspringen, `return true` ohne Movement — Pendant: `:60F:`/`:62F:`/`:20:`/`:25:`/`:28C:` sind keine Umsätze; `N…`-Codes ohne Umsatzcharakter skippen. |
| Feld-Toleranz | :179–189 | Optionales Feld (`Valutadatum` leer → `bookingDate`) — Pendant: optionale `:86:`-Unterfelder. |
| `Subject` unverändert | :197–210 | Kommentar :197–199 begründet explizit die unveränderte Übernahme wegen Duplikaterkennung — für `?20`ff.-Konkatenation dieselbe Regel (kein Trim/Normalize der Einzelteile). |
| Ergebnisaufbau | :228–255 | `EntryNumber` 1-basiert fortlaufend; `StatementParseResult(header, movements)`; `null` bei 0 Movements :232–235. MT940: ein Result (oder je `:25:`-Gruppe — Planungsfrage). |
| Header-Befüllung | :246–250 | `IBAN` + `AccountNumber` — MT940: `IBAN` = mod-97-Ableitung, `AccountNumber` = `BLZ/Kontonummer`-Rohform. |

### `ING_CSV_StatementFileParser` / `Backup_JSON_StatementFile`
- `ING_CSV_StatementFileParser` ist die Referenz für **Mehrfach-`StatementParseResult`** (je Konto ein Result, privater Inline-`IStatementFile`-Wrapper `InlineING_CsvStatementFile` je Block) — relevant, falls MT940-Dateien mit abweichenden `:25:`-Konten je Block ebenfalls je Konto gruppiert werden sollen (Requirement bindet nur den Belegfall „ein Ergebnis je Datei").
- `Backup_JSON_StatementFile` sitzt in `ING_Csv_StatementFile.cs`:38–72 (nicht in eigener Datei) — Ko-Location kleiner Typen ist geduldet, Schritt 1 wählte aber eigene Dateien; MT940 sollte dem Schritt-1-Layout folgen (`Files/Sparkasse_MT940_StatementFile.cs`, `Parsers/Sparkasse_MT940_StatementFileParser.cs`, ggf. `Files/Mt940Format.cs` oder `Parsers/`-naher Helper).

## 2. Datenmodell-Mapping für MT940

Belegfelder → `StatementMovement` → `StatementDraftEntry` → `StatementEntry`:

| MT940-Quelle | `StatementMovement` | DraftEntry/Entry-Feld | Belegwert |
|--------------|---------------------|------------------------|-----------|
| `:61:` `MMDD` (nach `YYMMDD`, gleiches Jahr) | `BookingDate` | `BookingDate` | `1102` → 02.11.2026 |
| `:61:` `YYMMDD` | `ValutaDate` | `ValutaDate` | `261103` → 03.11.2026 |
| `:61:` `C`/`D`-Marke + Betrag (Dezimalkomma) | `Amount` | `Amount` | `CR139,00` → `+139,00` |
| `:60F:`-Währung (`EUR`) | `CurrencyCode` | `CurrencyCode` (Default „EUR" sonst) | `EUR` |
| `:86:` `?00` | `PostingDescription` | `BookingDescription` | `SONST.GUTSCHRIFT` |
| `:86:` `?20`…`?2x` konkat. (umbruchbereinigt) | `Subject` | `Subject` | `MREF+E045409186905.12.20170001CRED+DE47ZZZ00000078566` |
| `:86:` `?32` | `Counterparty` | `RecipientName` | `Stromberg, Martin` |
| `:86:` `?30`/`?31` (BIC/Konto) | — (kein Feld) | landet in `BookingDescription` nicht — ggf. in `Subject`/`Counterparty`? Requirement: „→ Gegenpartei"; `?31` hat **kein** dediziertes Zielfeld — im Plan festlegen (naheliegend: `Counterparty` = `?32`; `?30`/`?31` ungenutzt oder dokumentarisch). |
| `:61:` `N`-Schlüssel + Referenz (`N071NONREF`) | — (kein Zielfeld) | — | `N071`, `NONREF` |
| `:86:` Geschäftsvorfallcode (`166`), `?10` | — | — | `166`, `7035` |
| `:25:` `BLZ/Kontonummer` | `Header.AccountNumber` (+`BankCode`) | `StatementDraft.AccountName` | `40050150/0454091869` |
| `:25:` mod-97-Ableitung | `Header.IBAN` | Kontozuordnung | `DE60400501500454091869` |
| `:60F:`/`:62F:` (Salden), `:20:`, `:28C:` | — | keine Entries | `STARTUMSE`, `00000/001` |

- `EntryNumber`: fortlaufend 1..n über **alle** Blöcke (Requirement „ein Ergebnis").
- `IsPreview`/`IsError`/`ContactId`/`Quantity`/`TaxAmount`/`FeeAmount`: ungenutzt (`false`/`Empty`/`null`).
- `Header.Description`: optional — wird zur `StatementDraft.Description`; leer lassen oder Formatname (Beleg: `:20:` enthält nur `STARTUMSE`; CSV-Pendants setzen keine Description — Beleg für Leerlassen: `BuildResults` :246–250 setzt nur `IBAN`/`AccountNumber`).

## 3. Duplikaterkennung — Konsequenz für `Subject`

`ClassifyInternalAsync` (`StatementDraftService.Classification.cs`):184–246:

- Referenzmenge 1: `Postings` mit `Kind == Bank` **und** `AccountId == draft.DetectedAccountId`, `BookingDate >=` ältestes Draft-Datum (:194–202) — nur aktiv, wenn das Konto erkannt wurde.
- Referenzmenge 2: `StatementEntries` mit `BookingDate >=` Schwelle, **kontounabhängig** (:205–210) — greift auch ohne Kontozuordnung und macht Cross-Format-Duplikate (CSV-Import ↔ MT940-Import) erkennbar.
- Match (:239–244): `BookingDate.Date` gleich **und** `Subject` gleich (`OrdinalIgnoreCase`) **und** (`Amount` gleich **oder** `Posting.Amount == 0 && OriginalAmount == entry.Amount`) → `entry.MarkAlreadyBooked()`; Treffer werden vor `ApplyAutomaticPostingType`/Kontaktzuordnung `continue`d.

Konsequenz: `Subject` muss für denselben Umsatz aus MT940-Text und CSV-Export **bytegleich** sein
(`MREF+E045409186905.12.20170001CRED+DE47ZZZ00000078566`). `?20`ff. ist ungetrimmt zu konkatieren;
die umbruchbedingte Zerstückelung (`?2`+`1001`) muss exakt rekonstruiert werden.

## 4. Namenskonvention Bankname

`MassImportOrchestrator.ResolveStatementService` (`MassImportOrchestrator.cs`:264–292) wertet
`statementFile.GetType().Name` (Zeile 248) aus:

| `Contains` (OrdinalIgnoreCase) | ServiceKey | DisplayName |
|--------------------------------|------------|-------------|
| `Wuestenrot` | `wuestenrot` | `Wüstenrot` |
| `Sparkasse` | `sparkasse` | `Sparkasse` |
| `Barclays` | `barclays` | `Barclays` |
| `ING` | `ing` | `ING` |
| `Backup` | `backup` | `Backup` |
| sonst | `statement` | `Statement` |

→ Neue `IStatementFile`-Klasse muss **`Sparkasse_` im Namen tragen** (Schritt-1-Konvention:
`Sparkasse_Csv_StatementFile`; für MT940: `Sparkasse_MT940_StatementFile`), damit der Prüf-Dialog
„Sparkasse" anzeigt. Achtung: `Contains("ING")` prüft vor „Statement"-Fallback, aber **nach**
`Sparkasse` — `Sparkasse_MT940_StatementFile` enthält kein `ING`/`Barclays`/`Wuestenrot`/`Backup`,
die Zuordnung ist eindeutig. Der Parser-Name ist für den Banknamen irrelevant, sollte aber parallel
lauten (`Sparkasse_MT940_StatementFileParser`).

## 5. Enum-Pfad `ImportFormat`

- `FinanceManager.Shared/Dtos/Statements/ImportFormat.cs`:6–15 — `Csv=0, Pdf=1, Backup=2, Reversal=3`; `Mt940` am Ende appended (`= 4`). Werte bleiben persistent (EF `int`-Spalte, `StatementImportBackupDto.Format`) — niemals bestehende Nummern ändern.
- `FinanceManager.Tests/Common/EnumCoverageTests.cs`:243–248 — `ImportFormat_Values` assertiert die vollständige Memberliste via `AssertValues<>` → `nameof(ImportFormat.Mt940)` ergänzen, sonst schlägt der Test.
- UI-Rendering: verifiziert **kein** resx-Bedarf — keine Enum-Anzeigetexte für `ImportFormat` in `FinanceManager.Web/Resources` (Suche über alle `.resx`: kein Treffer; `Home.razor`/Massenimport-Dialog zeigt `ServiceDisplayName`-Codestring, nicht den Enum).
- Commit-Pfade: `StatementDraftCommitRequest.Format` (Controller :549–555 → `CommitAsync`), MCP `importFormat` (`FmStatementDraftBookTool.cs`:96, :221–224 — `Enum.TryParse` + dynamische `Enum.GetNames`-Fehlerliste → `Mt940` ohne Codeänderung akzeptiert). Der UI-„Buchen"-Pfad (`BookAsync`) überträgt kein Format — erzeugt auch keine `StatementImport`.

## 6. MT940-Struktur der Belegdatei (verifizierter Befund)

`_scraptchpad/20261121-454091869-umsMT940.TXT`: 909 Byte, ASCII (`file`: „ASCII text, with CRLF line terminators"; Byte-Scan: alle Bytes < 0x80), beginnt mit leerer CRLF-Zeile, endet mit `-` ohne Zeilenumbruch. Drei `:20:`-Blöcke (je Buchungstag einer), jeweils `-` als Blockende:

```
:20:STARTUMSE          – Referenz (konstant)
:25:40050150/0454091869 – BLZ/Kontonummer (kein IBAN!)
:28C:00000/001         – Auszugsnummer/Seite
:60F:C260803EUR30653,36 – Anfangssaldo (C/D + YYMMDD + Währung + Betrag)
:61:2609020901CR139,00N071NONREF – Umsatz: YYMMDD + MMDD + CR + Betrag + N-Code + Ref
:86:166?00SONST.GUTSCHRIFT?107035?20MREF+E045409186905.12.20170?2  ← Umbruch
1001?22CRED+DE47ZZZ00000078566?30INGDDEFFXXX?31DE3850010517542336  ← mitten
6608?32Stromberg, Martin                                            ← im Unterfeld
:62F:C260901EUR30792,36 – Endsaldo
-                      – Blockende
```

Belegte `:61:`-Zerlegung: `260902` `0901` `CR` `139,00` `N071` `NONREF` → Valuta 02.09.2026,
Buchung 01.09.2026 (Jahr aus dem Valuta-Jahr abgeleitet; `MMDD` kann ins Folgejahr laufen —
`261103`/`1102` = Valuta 03.11., Buchung 02.11. — Jahreswechsel-Fall `YYMMDD`=Dez., `MMDD`=Jan. ist
im Plan zu behandeln: Monat des Buchungstags > Monat des Valutatags → Folgejahr? tatsächlich
Buchungstag liegt **vor** Valuta, d. h. bei Dez→Jan-Rollüber wäre Buchungsjahr = Valutajahr − 1?
Beleg: gleiches Jahr. Entscheidung dokumentieren).

Belegte `:86:`-Unterfelder (nach Umbruch-Auflösung):
`166` Geschäftsvorfallcode, `?00`=`SONST.GUTSCHRIFT`, `?10`=`7035`, `?20`=`MREF+E045409186905.12.20170`,
`?21`=`001`, `?22`=`CRED+DE47ZZZ00000078566`, `?30`=`INGDDEFFXXX`, `?31`=`DE38500105175423366608`,
`?32`=`Stromberg, Martin`.

Saldenkette `30653,36 → +139,00 → 30792,36 → … → 31070,36` ist konsistent (Kreuzvalidierung möglich,
aber nicht gefordert).
