# Projektanforderung – Unterstützung der Exporte der Sparkasse (Issue #563)

**Quelle:** GitHub-Issue #563 „Unterstützung der Exporte der Sparkasse" (siehe `issue.md`), Beispieldateien unter `_scraptchpad/` (7 Dateien, faktisch untersucht — Befund unten).

**Branch:** `task/issue-563-b48994a1984a498cac0092d32f377e59-unterstuetzung-der-exporte-der`

## Ziel

Die vom Online-Banking der Sparkasse angebotenen Exporte der Kontobewegungen (Umsätze) sollen über den bestehenden Kontoauszugs-Import des FinanceManager einlesbar sein: `IStatementFile` (Dateityperkennung) → `IStatementFileParser` → `StatementParseResult` → `StatementDraft` → Klassifikation/Buchung. Der konkrete Anlass ist ein Riester-Vertrag; die untersuchten Dateien sind jedoch reguläre Umsatzexporte des Kontos (Erkennungsmerkmale sind Formatstruktur, nicht der Vertragszweck). Es geht ausschließlich um den **Import** — nicht um eine Export-Funktion der Anwendung.

## Fachliche Anforderungen

### Unterstützte Formatfamilien (durch Beispieldateien belegt)

Der Export-Dialog liefert faktisch drei Formatfamilien in sechs Dateivarianten:

1. **Sparkasse-Umsatz-CSV** (Text, `;`-getrennt, alle Felder doppelt quotiert), in **drei Header-Varianten**, die alle erkannt werden müssen:
   - Variante „CSV" (`*-umsatz-csv.CSV`): 17 Spalten inkl. abschließender Spalte `Kategorie`.
   - Variante „camt.052 v2 als CSV" (`*-umsatz-camt52v2.CSV`) und Variante „camt.052 v8 als CSV" (`*-umsatz-camt52v8.CSV`): je 16 Spalten ohne `Kategorie`; beide Dateien sind inhaltlich **identisch** (MD5-gleich) — die Unterscheidung v2/v8 wirkt sich in der CSV-Darstellung nicht aus.
   - Variante „MT940 als CSV" (`*-umsatz-mt940.CSV`): 11 Spalten; `Verwendungszweck` enthält den MT940-Verweis-Token (`MREF+…CRED+…`); Gegenkonto in den Spalten `Kontonummer`/`BLZ` (die in der Beispieldatei IBAN- bzw. BIC-Werte enthalten).
   - Gemeinsamkeiten: deutsches Zahlen-/Datumsformat (`TT.MM.JJ` mit **zweistelligem Jahr**, Dezimalkomma), Betrag mit Vorzeichen (Gutschrift positiv), Währungsspalte, `Info`-Spalte mit Status `Umsatz gebucht`, `Auftragskonto` = eigene IBAN.
2. **MT940** (SWIFT-Textdatei, `.TXT`): mehrere `:20:`-Auszugsblöcke — **ein Block je Buchungstag** mit Anfangs-/Endsaldo (`:60F:`/`:62F:`), Umsatz in `:61:` + `:86:`. Kontoangabe in `:25:` nur als `BLZ/Kontonummer`, **keine IBAN**.
3. **camt.052 (ISO 20022) als ZIP-Archiv**: je Buchungstag eine XML-Datei im Archiv (`JJJJ.MM.TT.xml`), jeweils ein `BkToCstmrAcctRpt`-Report für dasselbe Konto. Zwei Namespace-Varianten: `camt.052.001.02` (v2) und `camt.052.001.08` (v8) mit leicht abweichender Struktur (siehe Befund).

### Fachlicher Scope

- **Verarbeitungseinheit:** eine vom Anwender hochgeladene Exportdatei der Sparkasse. Bei den CSV-/MT940-Varianten entspricht das einer Textdatei; bei camt.052 ist die Verarbeitungseinheit das **ZIP-Archiv als Ganzes** (die enthaltenen Tages-Reports gehören zu einem einzigen Export).
- **Auslösende Ereignisse:** Nutzeraktion — Upload einer oder mehrerer Dateien im Kontoauszugs-Import (Einzelexport oder Massenimport über die bestehende Ribbon-/Import-Funktion). Kein automatisierter Abruf, kein Zeitplan-Trigger.
- **Erwartete Wirkung:** Für jede unterstützte Datei entsteht ein `StatementDraft` mit korrekten `StatementEntry`-Zeilen (Buchungsdatum, Valutadatum, Betrag mit Vorzeichen, Buchungstext, Verwendungszweck, Gegenpartei, Währung). Der Entwurf wird — wie bei den bestehenden Bank-Parsern — automatisch der Bank und (soweit ermittelbar) dem Bankkonto des Anwenders zugeordnet und ist anschließend klassifizier- und buchbar.
- **Umgang mit fehlenden Objekten:**
  - **Bankkonto nicht gefunden:** Die automatische Kontozuordnung läuft über `Header.IBAN` → `Account.Iban` bzw. `AccountLinkedIbans` (`StatementDraftService`, ~Zeile 1053). Schlägt sie fehl, greift der bestehende Zuordnungsdialog des Massenimports („Massenimport prüfen"). Der Parser legt keine Konten an.
  - **Kein passender Parser/Dateityp:** Datei wird wie bisher als nicht erkannt gemeldet („Der Dateityp konnte nicht erkannt werden."); keine Ausnahme, kein Teildatensatz.
  - **Fehlende optionale Felder** (z. B. leerer `Verwendungszweck`, fehlendes `Valutadatum`): Eintrag wird mit den vorhandenen Angaben erzeugt; kein Verwerfen der Zeile wegen optionaler Felder.
  - **ZIP ohne parsebares camt-XML / leeres ZIP:** gilt als nicht erkannt (siehe oben), kein leerer Draft.
- **Scope-Ausschlüsse:** siehe Abschnitt „Explizite Nicht-Ziele".

### Auswahl-/Identifikationsanforderungen

- Der Anwender wählt keine Formatvariante manuell aus — die Zuordnung erfolgt **automatisch** über Dateityp (`IStatementFile.Load`) und Parsererkennung. Voraussetzung: die Erkennungsmerkmale dürfen nicht mit `ING_Csv_StatementFile` (`Bank;ING`), den PDF-Dateitypen oder `Backup_JSON_StatementFile` kollidieren.
- Kontoidentifikation: CSV- und camt-Dateien liefern die eigene IBAN (`Auftragskonto` bzw. `Acct/Id/IBAN`); MT940 liefert nur `BLZ/Kontonummer` (offener Punkt, siehe unten).

## Betroffene Bereiche

- `FinanceManager.Infrastructure/Statements/Files/` — neue `IStatementFile`-Implementierungen für die Sparkasse-CSV-Varianten, die MT940-Textdatei und das camt-ZIP (ZIP-Handling existiert in der Import-Pipeline bisher nicht; `TextStatementFile` lehnt Binärdateien ab). **Namenskonvention beachten:** `MassImportOrchestrator.ResolveStatementService` (`MassImportOrchestrator.cs`, ~Zeile 264) leitet den im Prüf-Dialog angezeigten Banknamen aus dem Klassennamen ab — Klassen mit „Sparkasse" im Namen werden automatisch als „Sparkasse" angezeigt.
- `FinanceManager.Infrastructure/Statements/Parsers/` — neue `IStatementFileParser`-Implementierung(en) analog `ING_CSV_StatementFileParser`; plausibel: ein Parser für die CSV-Familie (drei Header-Varianten), ein MT940-Parser, ein camt-Parser für beide Namespace-Versionen (Architektur-Detail, nicht Teil der Anforderung).
- `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs` — Registrierung der neuen `IStatementFile`-/`IStatementFileParser`-Implementierungen (Zeilen ~103–108 und ~140–146). Die Reihenfolge der `IStatementFile`-Registrierung ist relevant, da `StatementFileFactory` die erste passende Implementierung nimmt.
- `FinanceManager.Tests/Statements/` — Parser-Tests mit anonymisierten Beispielinhalten analog `StatementParserAdapterTests` (Inhalte der `_scraptchpad`-Dateien als Testvorlage; keine persistenten Testdateien nötig — bestehende Tests nutzen Inline-Inhalte).
- `Docs/help/kontoauszuege-und-import/` — Ergänzung der unterstützten Dateiformate in der Anwenderdokumentation.
- **AGENT.md-Regeln:** Es werden voraussichtlich **keine** neuen persistierten Felder, Entitäten oder Enum-Mitglieder benötigt (Parser sind zustandslos) — Backup-DTO- und `EnumCoverageTests`-Regeln greifen damit nicht (Annahme, bei Abweichung anzuwenden). Benutzerbezug ist gewahrt, da die bestehende Pipeline bereits `OwnerUserId`-gebunden arbeitet. Neue UI-Texte (falls z. B. neue Fehlermeldungen nötig) in `Resources/*.resx` für de + en.

## Abläufe

1. **Standard-Import:** Anwender exportiert im Online-Banking der Sparkasse die Umsätze (beliebiges angebotenes Format) und lädt die Datei unverändert im Kontoauszugs-Import hoch. `StatementFileFactory` erkennt den Dateityp, der zuständige `IStatementFileParser` liefert `StatementParseResult`(s), ein `StatementDraft` wird angelegt und dem Bankkonto zugeordnet. Anschließend: Klassifikation, Prüfung, Buchung wie gewohnt.
2. **ZIP-Import (camt.052):** Der Anwender lädt das ZIP unverändert hoch (kein manuelles Entpacken). Alle enthaltenen camt-XML-Reports werden gelesen; die Einträge desselben Kontos werden zu einem `StatementDraft` zusammengeführt.
3. **Mehrtages-MT940:** Eine MT940-Datei mit mehreren `:20:`-Blöcken (ein Block je Buchungstag) ergibt **einen** `StatementDraft` mit allen Umsätzen — nicht mehrere Entwürfe.
4. **Wiederholter Import / überschneidende Zeiträume:** Die vorhandene Duplikaterkennung in der Klassifikation (`StatementDraftService.Classification.cs`, ~Zeile 184: Abgleich über `BookingDate`, `Amount`, `Subject` gegen `Postings` und `StatementEntries`) markiert erneut importierte Zeilen als Duplikate; sie werden nicht doppelt gebucht. Voraussetzung: die Parser füllen `Subject` (Verwendungszweck) je Format konsistent.
5. **Massenimport:** Sparkasse-Dateien funktionieren im Massenimport; nicht erkannte Dateien landen im bestehenden Prüf-Dialog.
6. **Fehlerpfad:** Fremde/beschädigte Dateien werden nicht erkannt und erzeugen keinen Entwurf (Parser geben `null` zurück — bestehende Konvention).

## Konfiguration

Keine neue Konfiguration erforderlich. Die Formatunterstützung ist fest im Code verdrahtet (wie bei allen bestehenden Bank-Parsern); die Auswahl des Parsers erfolgt automatisch über die Formaterkennung. Vom Issue ist kein Schalter, kein Feature-Flag und keine Benutzereinstellung gefordert.

## Akzeptanzkriterien

- Jede der sechs Dateivarianten aus `_scraptchpad/` (drei CSV-Header-Varianten, MT940-Text, camt.052-v2-ZIP, camt.052-v8-ZIP) lässt sich über den Standard-Import einlesen und erzeugt einen `StatementDraft` mit korrekten Einträgen: Buchungsdatum, Valutadatum, Betrag mit korrektem Vorzeichen, Buchungstext, Verwendungszweck, Gegenpartei, Währung.
- Die Format-/Bankerkennung ordnet die Dateien den neuen Sparkasse-Parsern zu — keine Fehlzuordnung zu `ING`, `Barclays`, `Wuestenrot`, `Sparkasse_PDF` (PDF) oder `Backup`.
- Umgekehrt gilt: bestehende Fremdformate werden von den neuen Parsern nicht fälschlich akzeptiert (Parser geben `null` zurück).
- Ein camt-ZIP ergibt einen Entwurf, der die Einträge **aller** enthaltenen Tages-Reports umfasst; eine MT940-Datei mit mehreren Tagesblöcken ergibt einen Entwurf mit allen Umsätzen.
- Das zweistellige Jahr der CSV-Daten (`TT.MM.JJ`) wird korrekt interpretiert (Beleg: `02.11.26` → 02.11.2026).
- Parser-Tests analog `FinanceManager.Tests/Statements/StatementParserAdapterTests.cs` mit anonymisierten Beispielinhalten je Format; Erkennungs-/Negativtests inklusive.
- Die importierten Bewegungen lassen sich wie gewohnt klassifizieren und buchen; erneuter Import identischer Zeiträume erzeugt Duplikat-Markierungen statt Doppelbuchungen.

## Explizite Nicht-Ziele

- **Keine Export-Funktion** der Anwendung (die „Unterstützung der Exporte" meint den Import der Bank-Exporte).
- **Keine Riester-spezifische Fachlogik:** Eigenbeiträge, Zulagen, Kosten- oder Steuerzeilen werden als gewöhnliche Kontobewegungen importiert (Datum/Betrag/Text); ihre fachliche Zuordnung obliegt der bestehenden Klassifikation (Postenart, Kontierungsregeln, Kontakte). Die Beispieldateien enthalten ohnehin nur Gutschriften vom Typ `SONST.GUTSCHRIFT`.
- **Keine Unterstützung weiterer ISO-Formate** (z. B. camt.053-Kontoauszüge, pain.*) oder anderer Sparkassen-Angebote (PDF-Kontoauszüge, DTA), die nicht durch Beispieldateien belegt sind. Der vorhandene `Sparkasse_PDF`-Parser bleibt unverändert; die im Issue aufgeworfene Frage nach dessen Wiederverwendbarkeit entfällt, weil der belegte Export-Dialog kein PDF anbietet.
- **Keine Zeitraum- oder Filterauswahl** in der Anwendung — der Zeitraum wird beim Export in der Bank gewählt.
- **Kein generischer ZIP-Importer** für beliebige Archive — nur der belegte Sparkasse-Aufbau (camt.052-XMLs) wird unterstützt.
- **Keine Änderungen** an Klassifikation, Duplikaterkennung, Buchungslogik, Draft-Datenmodell oder Upload-UI.
- **Keine institutsspezifische Sonderbehandlung** der Sparkasse Münsterland Ost — die Erkennung erfolgt über die Dateistruktur, nicht über BIC/BLZ (Vorschlag, siehe offene Fragen).

## Befund zu den Beispieldateien

Alle sieben Dateien unter `_scraptchpad/` wurden faktisch untersucht (Inhalt, Encoding, Struktur; ZIP-Inhalte temporär im Speicher gelesen, keine Entpack-Artefakte). Gemeinsamer Datenbestand: Konto `DE60400501500454091869` (BLZ `40050150`, Kontonummer `0454091869`) bei der Sparkasse Münsterland Ost (BIC `WELADED1MST`); drei monatliche Gutschriften à `139,00 EUR` (`SONST.GUTSCHRIFT`, Gegenpartei „Stromberg, Martin", IBAN `DE38500105175423366608`, BIC `INGDDEFFXXX`, Gläubiger-ID `DE47ZZZ00000078566`) mit Buchungstagen 01.09./01.10./02.11.2026. **Achtung Datumsfalle:** Die CSV-Datumsangaben `02.11.26` usw. sind zweistellig; die Jahreszahl 2026 ist nur über die MT940- (`:61:26…`) und camt-Daten (`2026-09-01`) sowie den Dateinamen belegt.

| Datei | Format/Container | Encoding | Struktur | Datensätze | Besonderheiten |
|---|---|---|---|---|---|
| `20261121-454091869-umsatz-csv.CSV` (934 B) | CSV-Text | ASCII (UTF-8-kompatibel, kein BOM), LF-Zeilenenden | `;`-Trenner, alle Felder `"…"`-quotiert, 1 Headerzeile, **17 Spalten**: `Auftragskonto;Buchungstag;Valutadatum;Buchungstext;Verwendungszweck;Glaeubiger ID;Mandatsreferenz;Kundenreferenz (End-to-End);Sammlerreferenz;Lastschrift Ursprungsbetrag;Auslagenersatz Ruecklastschrift;Beguenstigter/Zahlungspflichtiger;Kontonummer/IBAN;BIC (SWIFT-Code);Betrag;Waehrung;Info;Kategorie` | 3 Umsätze | Einzige Variante mit `Kategorie`-Endspalte; `Info` = `Umsatz gebucht`; Datum `TT.MM.JJ`; Betrag `139,00` (Dezimalkomma, positiv = Gutschrift) |
| `20261121-454091869-umsatz-camt52v2.CSV` (913 B) | CSV-Text | ASCII, kein BOM, LF | Wie oben, aber **16 Spalten** (ohne `Kategorie`) | 3 Umsätze | **MD5-identisch** mit der v8-CSV — v2/v8 unterscheiden sich in der CSV-Darstellung nicht |
| `20261121-454091869-umsatz-camt52v8.CSV` (913 B) | CSV-Text | ASCII, kein BOM, LF | Identisch zur v2-CSV | 3 Umsätze | s. o. |
| `20261121-454091869-umsatz-mt940.CSV` (800 B) | CSV-Text | ASCII, kein BOM, LF | **11 Spalten**: `Auftragskonto;Buchungstag;Valutadatum;Buchungstext;Verwendungszweck;Beguenstigter/Zahlungspflichtiger;Kontonummer;BLZ;Betrag;Waehrung;Info` | 3 Umsätze | CSV-Abbild der MT940-Daten: `Verwendungszweck` enthält Verweis-Token `MREF+E045409186905.12.20170001CRED+DE47ZZZ00000078566`; Spalte `BLZ` enthält faktisch den **BIC** (`INGDDEFFXXX`), `Kontonummer` die IBAN |
| `20261121-454091869-umsMT940.TXT` (909 B) | MT940/SWIFT-Text | ASCII, CRLF | 3 Auszugsblöcke (`:20:`…`-`), **ein Block je Buchungstag**; `:25:` = `40050150/0454091869` (BLZ/Kto, **keine IBAN**); `:60F:`/`:62F:` Salden; `:61:` = `YYMMDD`+`MMDD`+`CR`+Betrag+`N071`+`NONREF`; `:86:` mit `?`-Unterfeldern (`166` GVC, `?00` Buchungstext, `?10` Bankschlüssel `7035`, `?20`+ Verwendungszweck, `?30` BIC, `?31` Konto, `?32` Name) | 3 Umsätze in 3 Blöcken | Datei beginnt mit Leerzeile; mehrere `:20:STARTUMSE`-Abschnitte in einer Datei; Betrag mit Dezimalkomma, Vorzeichen via `C`/`D` |
| `20260831-20261102-454091869-camt52v2Booked.ZIP` (3002 B) | ZIP mit 3 XMLs (`2026.09.01.xml`, `2026.10.01.xml`, `2026.11.02.xml`) | XML UTF-8 | Namespace `camt.052.001.02`, `BkToCstmrAcctRpt` je XML, 1 `<Ntry>` je Datei; Salden `PRCD`/`CLBD`; `<Sts>BOOK</Sts>` (Text); `<BIC>`; `AddtlNtryInf` = `SONST.GUTSCHRIFT`; DK-`BkTxCd` `NTRF+166+7035+000` | je XML 1 Umsatz | ISO-Datum `JJJJ-MM-TT`, Punkt-Dezimal, Vorzeichen via `CdtDbtInd` (`CRDT`/`DBIT`); `BookgDt`/`ValDt`; Konto `Acct/Id/IBAN`; FI-Referenz in `Refs/Prtry` |
| `20260831-20261102-454091869-camt52v8Booked.ZIP` (3096 B) | ZIP mit 3 XMLs | XML UTF-8 | Namespace `camt.052.001.08`; strukturelle Abweichungen zu v2: `<Sts><Cd>BOOK</Cd></Sts>`, `<BICFI>` statt `<BIC>`, `RltdPties` mit `<Pty>`-Wrapper, `BkTxCd` mit `Domn` (`PMNT/RCDT/ESCT`) **plus** `Prtry`, `AcctSvcrRef` gefüllt | je XML 1 Umsatz | `AddtlNtryInf` lautet **`SONSTIGE GUTSCHRIFT`** (abweichender Wortlaut zu v2 `SONST.GUTSCHRIFT`) — Buchungstexte sind versionsabhängig |

**Folgerungen aus dem Befund:**

- Der offene Punkt „Welche Formate bietet der Export-Dialog an?" ist für dieses Institut belegt: **CSV, MT940 (als TXT und als CSV-Abbild), camt.052 v2 und v8 (jeweils als XML-in-ZIP und als CSV-Abbild)**. Ob der Dialog weitere Optionen enthält, ist den Dateien nicht zu entnehmen.
- Die drei CSV-Varianten unterscheiden sich nur im Spaltenlayout — ein Parser kann alle drei abdecken, wenn die Spaltenzuordnung anhand der Headernamen erfolgt (nicht positionsbasiert).
- MT940 enthält keine IBAN — die automatische Kontozuordnung (`Header.IBAN`-Abgleich) greift dort nicht ohne Zusatzlogik.
- Die camt-ZIPs verlangen eine ZIP-Verarbeitung, die es in der Pipeline bisher nicht gibt (`TextStatementFile` lehnt Binärinhalt ab).

## Offene Fragen

1. **Umfang: alle Formate oder MVP?** — Das Issue lässt offen, ob zunächst ein Format genügt. **Vorschlag:** alle sechs belegten Varianten, weil die drei Formatfamilien sauber abgrenzbar sind, Beispiele vorliegen und die CSV-Familie (Hauptfall) ohnehin alle drei Header-Varianten in einem Parser abdeckt. Bei Aufwandsdruck Reihenfolge: CSV-Familie → MT940 → camt-ZIP.
2. **Kontozuordnung bei MT940 ohne IBAN?** — `:25:` liefert nur `BLZ/Kontonummer`. **Vorschlag:** deutsche IBAN per mod-97-Verfahren aus BLZ + 10-stelliger Kontonummer berechnen (`DE` + Prüfziffer + BLZ + KtoNr); die Korrektheit ist an der Beispieldatei verifizierbar (`40050150` + `0454091869` → `DE60400501500454091869`, deckt sich mit der belegten IBAN). Alternativ `AccountLinkedIbans`-/Kontonummer-Matching — aufwendiger und fehleranfälliger.
3. **ZIP-Verarbeitung im `IStatementFile`-Layer?** — **Vorschlag:** eigene `IStatementFile`-Implementierung, die das ZIP (PK-Magic-Bytes) erkennt, die enthaltenen XMLs im Speicher liest und je Konto/IBAN zu einem `StatementParseResult` zusammenführt (gleiche IBAN in allen Beispiel-XMLs → ein Draft). Schutzlimits analog `BackupService` (Anzahl/Größe der Einträge) sind zu beachten.
4. **Zweistellige Jahre in den CSVs (`TT.MM.JJ`)?** — **Vorschlag:** Pivotregel festlegen und dokumentieren (naheliegend: `.NET`-Standard-Pivot bzw. Banking-übliche Jahrhundertableitung; die Beispiele liefern nur `26` → 2026). Kein Kundenrückfrage-Blocker, muss aber in der Implementierung entschieden werden.
5. **Gilt die Anforderung nur für den Riester-Vertrag / diese Sparkasse oder allgemein?** — **Vorschlag:** Parser generisch für Sparkasse-Umsatzexporte auslegen (Erkennung über Header- bzw. Namespace-Struktur, nicht über `WELADED1MST`), da die Formate institutsübergreifend standardisiert sind; keine Riester-Erkennung nötig.
6. **Riester-spezifische Buchungstexte** (Zulagen, Entgelt-/Kostenabschluss, Steuerzeilen) sind in den Beispieldateien **nicht enthalten**. **Vorschlag:** kein Spezial-Handling — diese Bewegungen laufen über das generische Feld-Mapping und die bestehende Klassifikation. Nur falls der Kunde eine abweichende Behandlung (z. B. automatische Postenart `Steuer`/`Eingang` je Textschlüssel) wünscht, wären weitere Beispieldateien zu beschaffen.
7. **Sammeldateien:** `Auftragskonto` steht je CSV-Zeile und könnte theoretisch mehrere Konten je Datei enthalten (Beleg nur Einzelkonto). **Vorschlag:** Parser gruppiert nach `Auftragskonto`/IBAN und liefert — analog `ING_CSV_StatementFileParser` für Sammelkonten — ein `StatementParseResult` je Konto.
8. **Encoding echter Exporte:** Die Beispiele sind rein ASCII; reale Exporte können Umlaute enthalten (Sparkasse transkribiert zwar Headernamen `Glaeubiger`/`Waehrung`, nicht zwingend Daten). Die Encoding-Erkennung von `TextStatementFile` (UTF-8/UTF-16/cp1252/…) deckt das ab — **Annahme**, in Tests mit mindestens einem cp1252-Fall absichern.
9. **Statusfilterung:** Alle Beispiele enthalten nur gebuchte Umsätze (`Info` = `Umsatz gebucht`, `Sts` = `BOOK`, Dateinamen `…Booked`). Ob der Dialog auch vorgemerkte Umsätze exportiert, ist unbelegt. **Vorschlag:** nur gebuchte Einträge importieren; Nicht-`BOOK`-/`Umsatz gebucht`-Zeilen ignorieren (bei camt gäbe es ohnehin ein separates `…Booked`- vs. `…Pending`-Angebot).
