# Anforderung – Schritt 3: Import der camt.052-Archive (XML in ZIP, v2 und v8)

## Quelle

- Issue #563 „Unterstützung der Exporte der Sparkasse" (`issue.md`).
- Projektplan `Docs/projects/task/issue-563-b48994a1984a498cac0092d32f377e59-unterstuetzung-der-exporte-der/project-plan.md`, Abschnitt „Schritt 3" sowie „Grobe Vorgehensentscheidungen" Punkte 4 (Erkennung über Dateistruktur), 5 (fachliche Vorgaben aus Dateibefund) und 6 (keine Änderung an Bestandslogik).
- Beispieldateien `_scraptchpad/20260831-20261102-454091869-camt52v2Booked.ZIP` und `_scraptchpad/20260831-20261102-454091869-camt52v8Booked.ZIP`.

## Ausgangslage / Kundenziel

Der Anwender lädt das unveränderte camt.052-Exportarchiv der Sparkasse (ZIP, je Buchungstag eine XML-Datei) im Kontoauszugs-Import hoch — Einzelupload oder Massenimport, **kein manuelles Entpacken** — und erhält einen `StatementDraft` mit den Einträgen aller enthaltenen Tages-Reports. Das Archiv wird automatisch als camt.052 erkannt und dem richtigen Konto zugeordnet; die Einträge lassen sich wie gewohnt klassifizieren und buchen.

## Beleg aus den Beispieldateien

Beide Archive enthalten exakt drei XML-Einträge — **eine Datei je Buchungstag** im Namensschema `JJJJ.MM.TT.xml` (`2026.09.01.xml`, `2026.10.01.xml`, `2026.11.02.xml`; je ~1,9–2,1 KB unkomprimiert, ~870–905 B komprimiert). Jede XML-Datei enthält genau einen `BkToCstmrAcctRpt`-Report mit einer `<Rpt>` und genau einer `<Ntry>`; die Saldenkette `30653,36 → +139,00 → 30792,36 → +139,00 → 30931,36 → +139,00 → 31070,36` ist über die Reports beider Archive konsistent.

**Gemeinsame Struktur beider Versionen (Auszug `2026.09.01.xml`):**

- `<Document xmlns="urn:iso:std:iso:20022:tech:xsd:camt.052.001.NN">` → `<BkToCstmrAcctRpt>` → `GrpHdr` + `Rpt`.
- `Rpt/Acct/Id/IBAN` = `DE60400501500454091869`, `Rpt/Acct/Ccy` = `EUR`, `Rpt/Acct/Svcr/FinInstnId` = `WELADED1MST` / `SPARKASSE MUENSTERLAND OST`.
- Zwei `<Bal>`-Salden je Report (Eröffnungs- und Schlusssaldo, z. B. `30653.36` @ 2026-08-31 und `30792.36` @ 2026-09-01) — **keine Umsätze**.
- `<Ntry>`: `<Amt Ccy="EUR">139.00</Amt>`, `<CdtDbtInd>CRDT</CdtDbtInd>`, `<BookgDt><Dt>2026-09-01</Dt></BookgDt>`, `<ValDt><Dt>2026-09-02</Dt></ValDt>` (ISO `JJJJ-MM-TT`); Folgedateien 2026-10-01/02 bzw. 2026-11-02/03.
- `Ntry/NtryDtls/TxDtls/Refs/Prtry`: `<Tp>FI-UMSATZ-ID</Tp>`, `<Ref>2026-09-01-00.04.15.622214</Ref>` (je Report eigene Referenz: `…794691` bzw. `2026-10-31-00.10.30.923086`).
- `TxDtls/RltdPties`: `Dbtr/Nm` = `Stromberg, Martin` mit `DbtrAcct/Id/IBAN` = `DE38500105175423366608`; `Cdtr/Nm` = `Martin Stromberg` mit `CdtrAcct/Id/IBAN` = eigene IBAN und `Id/PrvtId/Othr/Id` = `DE47ZZZ00000078566` (Gläubiger-ID aus dem `CRED+`-Token der CSV-/MT940-Pendants).
- `TxDtls/RltdAgts`: `DbtrAgt` = `INGDDEFFXXX`, `CdtrAgt` = `WELADED1MST`.
- `TxDtls/BkTxCd/Prtry`: `<Cd>NTRF+166+7035+000</Cd>`, `Issr` = `DK` (entspricht GVC `166` + Primanota `7035` der MT940-Pendants). Zusätzlich steht auf `<Ntry>`-Ebene ein leeres `<BkTxCd/>`.

**Belegte Strukturabweichungen v2 (`camt.052.001.02`) ↔ v8 (`camt.052.001.08`):**

| Aspekt | v2 | v8 |
|--------|----|----|
| Namespace | `…camt.052.001.02` | `…camt.052.001.08` |
| Status | `<Sts>BOOK</Sts>` (Text) | `<Sts><Cd>BOOK</Cd></Sts>` (Code-Wrapper) |
| BIC-Element | `<BIC>` (in `Acct/Svcr` und `RltdAgts`) | `<BICFI>` |
| `RltdPties`-Parteien | `Dbtr/Nm` direkt | `Dbtr/Pty/Nm` (zusätzlicher `<Pty>`-Wrapper, auch bei `Cdtr`) |
| `BkTxCd` in `TxDtls` | nur `Prtry` | `Domn` (`PMNT`/`RCDT`/`ESCT`) **plus** `Prtry` |
| `TxDtls` | ohne eigenes `Amt` | wiederholt `<Amt Ccy="EUR">139.00</Amt>` |
| `AcctSvcrRef` | `NONREF` | `2026-09-01-00.04.15.622214` (= `FI-UMSATZ-ID`) |
| Saldenart-Codes | `PRCD` + `CLBD` | `OPBD` + `CLBD` |
| Paginierung/Sequenz | `MsgPgntn` im `GrpHdr`, `ElctrncSeqNb` im `Rpt` | `RptPgntn` im `Rpt` |
| `AddtlNtryInf` | `SONST.GUTSCHRIFT` | `SONSTIGE GUTSCHRIFT` |

Der `AddtlNtryInf`-Wortlaut unterscheidet sich belegt je Version und wird jeweils als Buchungstext übernommen.

## Funktionale Anforderungen

- **Erkennung über ZIP-Signatur + camt-Namespace:** Ein neuer `IStatementFile`-Typ erkennt das Archiv an der `PK`-Signatur und daran, dass mindestens ein ZIP-Eintrag ein XML-Dokument im Namespace `urn:iso:std:iso:20022:tech:xsd:camt.052.001.*` mit `BkToCstmrAcctRpt`-Struktur enthält — generisch, **nicht** über BIC/BLZ (`WELADED1MST`/`40050150`), Institutsnamen oder Riester-Merkmale gebunden. `TextStatementFile` lehnt Binärinhalte weiterhin ab; an dieser Binärablehnung ändert der Schritt nichts.
- **Beide Namespace-Versionen verarbeiten:** `camt.052.001.02` und `camt.052.001.08` inklusive der oben belegten Strukturabweichungen (`<Sts>`-Text vs. `<Sts><Cd>`-Wrapper, `<BIC>` vs. `<BICFI>`, `RltdPties` mit und ohne `<Pty>`-Wrapper, `BkTxCd` mit/ohne `Domn`, versionsabhängiger `AddtlNtryInf`-Wortlaut). Weitere camt.052-Versionen sind weder gefordert noch auszuschließen — mindestens die beiden belegten müssen funktionieren.
- **Verarbeitungseinheit = ganzes Archiv:** Die Einträge aller Tages-Reports desselben Kontos werden zu **einem** `StatementParseResult`/einem `StatementDraft` zusammengeführt (ein Ergebnis je Archiv — analog zur MT940-Regel „ein Ergebnis je Datei"). Enthalten die Reports unterschiedliche IBANs (`Rpt/Acct/Id/IBAN`), wird nach Konto gruppiert und je Konto ein Ergebnis geliefert (Sammeldatei-Regel konsistent zu Schritt 1/2).
- **Feld-Mapping je `<Ntry>`:**
  - `BookgDt/Dt` → `BookingDate`, `ValDt/Dt` → `ValueDate` (ISO `JJJJ-MM-TT`; fehlendes `ValDt` darf auf `BookgDt` zurückfallen).
  - `Amt` (+ `Ccy`-Attribut) → `Amount`/Währung; Vorzeichen über `CdtDbtInd` (`CRDT` = Gutschrift positiv, `DBIT` = Belastung negativ).
  - `AddtlNtryInf` → Buchungstext (versionsabhängiger Wortlaut `SONST.GUTSCHRIFT`/`SONSTIGE GUTSCHRIFT` wird unverändert übernommen).
  - Referenzangaben (`Refs/Prtry/Ref` mit `FI-UMSATZ-ID`, `AcctSvcrRef`) → `Subject`; die Befüllung muss stabil und konsistent sein (Voraussetzung der Duplikaterkennung `BookingDate` + `Subject` + `Amount`).
  - `RltdPties` → Gegenpartei: die dem eigenen Konto gegenüberstehende Seite (bei `CRDT` der `Dbtr` — belegt `Stromberg, Martin`, `DE38500105175423366608`; bei `DBIT` der `Cdtr`), inkl. deren IBAN und BIC aus `RltdAgts`.
  - `Rpt/Acct/Id/IBAN` → `Header.IBAN` (Kontozuordnung unverändert über `Account.Iban`/`AccountLinkedIbans`).
- **Nur gebuchte Einträge:** Nur `<Ntry>` mit Status `BOOK` werden importiert (`<Sts>BOOK</Sts>` bzw. `<Sts><Cd>BOOK</Cd></Sts>` je Version); andere Status werden ignoriert. `<Bal>`-Salden sind keine Umsätze und erzeugen keine Einträge.
- **Toleranz:** Optionale Elemente (`Refs`, `RltdPties`/`RltdAgts`, `ValDt`, `AddtlNtryInf`, `NtryDtls`-Bestandteile, `BkTxCd`, Paginierung u. a.) dürfen fehlen — die `<Ntry>` wird mit den Pflichtangaben (Datum, Betrag, `CdtDbtInd`) erzeugt und nicht verworfen.
- **Schutzlimits analog `BackupService`:** Beim Entpacken gelten Schutzlimits derselben Kategorien wie `BackupSecurityOptions` (`FinanceManager.Infrastructure/Backups/BackupService.cs`: `MaxCompressedZipBytes` 100 MB, `MaxUncompressedNdjsonBytes` 250 MB, `MaxZipEntries`, `MaxCompressionRatio` 25, Eintragsnamen-Prüfung) mit an das camt-Archiv angepassten Werten — ein camt-Archiv enthält zulässigerweise **viele** Einträge (je Buchungstag einer), während das Backup genau einen erlaubt. Das Entpacken erfolgt im Speicher; präparierte Archive (Zip-Bomben, Path-Traversal-Eintragsnamen, deklarierte/tatsächliche Größenabweichungen) dürfen die Pipeline nicht belasten.
- **Nicht-erkannt-Fälle ohne Draft:** Ein ZIP ohne parsebares camt-XML (z. B. Backup-ZIP, beliebiges Fremdarchiv), ein leeres ZIP und ein beschädigtes Archiv gelten als **nicht erkannt** (`Load` = `false` bzw. Parser = `null`) — es entsteht kein leerer Draft und keine Fehlzuordnung zu einem anderen Format. Schutzlimit-Überschreitungen werden sicher abgelehnt.
- **Bankname „Sparkasse":** Im Massenimport-Prüf-Dialog wird der Bankname „Sparkasse" angezeigt (`MassImportOrchestrator.ResolveStatementService` leitet ihn aus dem `IStatementFile`-Klassennamen ab — Namenskonvention `Sparkasse_..._StatementFile` wie in Schritt 1/2).
- **`ImportFormat`-Erweiterung:** `ImportFormat` (`FinanceManager.Shared/Dtos/Statements/ImportFormat.cs`) wird um `Camt` erweitert; `EnumCoverageTests` (`ImportFormat_Values`, `FinanceManager.Tests/Common/EnumCoverageTests.cs`) wird um das Member ergänzt. resx-Anzeigetexte sind nicht erforderlich — der Befund aus Schritt 2 (kein resx-Treffer, `ImportFormat` wird nicht lokalisiert gerendert) ist verifiziert. Der Wert wird dem Commit vom Aufrufer übergeben (`StatementDraftCommitRequest.Format` bzw. MCP-Argument `importFormat`); eine automatische Formatableitung existiert nicht.
- **Hilfedoku:** `Docs/help/kontoauszuege-und-import/` wird um den camt-ZIP-Import ergänzt (unverändertes Hochladen des Archivs, ein Entwurf je Konto, nur gebuchte Umsätze); die bisherige Einschränkung „XML- oder ZIP-Dateien werden derzeit nicht erkannt" (`beschreibung.md`) ist entsprechend zu korrigieren.

## Nichtfunktionale Anforderungen

- **Kollisionsfreiheit in beide Richtungen:** Weder beansprucht der neue camt-ZIP-Pfad Fremdformate — insbesondere **Backup-ZIPs** (erzeugte wie hochgeladene `*.zip`-Backups mit `backup*.ndjson`), beliebige andere ZIP-Archive und Fremd-XMLs, Sparkasse-CSVs, die MT940-Textdatei, ING-CSV, PDFs, Backup-JSON — noch laden bestehende `IStatementFile`-/`IStatementFileParser`-Implementierungen die camt-Archive fälschlich. Nicht erkannte Dateien erzeugen konventionsgemäß `null`.
- **Keine Änderung an Bestandslogik:** Klassifikation, Duplikaterkennung (`BookingDate` + `Subject` + `Amount`), Buchungslogik, Draft-Datenmodell und Upload-UI bleiben unverändert; die Implementierungen der Schritte 1 und 2 (Sparkasse-CSV, MT940), der `Sparkasse_PDF`-Pfad und die gesamte Backup-Funktion (`BackupService`, Restore-Pfad) werden nicht angefasst. `TextStatementFile` bleibt textbasiert — die ZIP-Verarbeitung erfolgt ausschließlich im neuen Dateityp.
- **Generische Erkennung:** Keine Bindung an BIC `WELADED1MST`, BLZ `40050150` oder Riester-Merkmale — der Parser funktioniert für camt.052-Archive generell.
- **Konsistente `Subject`-Befüllung:** Die aus den Referenzangaben gebildete `Subject`-Befüllung ist deterministisch — ein erneuter Upload desselben Archivs muss dieselben `Subject`-Werte erzeugen, damit die bestehende Duplikaterkennung greift.
- **Erkennungsreihenfolge:** DI-Registrierung der neuen `IStatementFile`-/`IStatementFileParser`-Implementierungen in `ServiceCollectionExtensions` ohne Veränderung der Erkennungsreihenfolge für Bestandsformate.
- **Ressourcenschonung:** Archive werden vollständig im Speicher verarbeitet; es findet keine Dateiablage außerhalb der bestehenden Upload-Strecke statt, und Schutzlimits begrenzen Speicher- und Verarbeitungsaufwand je Upload.

## Akzeptanzkriterien

- Upload jedes der beiden belegten ZIP-Archive (`*-camt52v2Booked.ZIP`, `*-camt52v8Booked.ZIP`) über die Import-UI — ohne manuelles Entpacken — erzeugt **einen** `StatementDraft` mit allen drei Umsätzen aus den drei Tages-Reports:
  - Buchungsdaten 01.09. / 01.10. / 02.11.2026, Valutadaten 02.09. / 02.10. / 03.11.2026 (ISO-Daten aus `BookgDt`/`ValDt`);
  - je `139,00 EUR` als **Gutschrift** (positiv, `CdtDbtInd` = `CRDT`), Währung `EUR`;
  - versionsabhängiger Buchungstext: `SONST.GUTSCHRIFT` (v2) bzw. `SONSTIGE GUTSCHRIFT` (v8);
  - Gegenpartei `Stromberg, Martin` (IBAN `DE38500105175423366608`, BIC `INGDDEFFXXX`);
  - `Subject` stabil befüllt (Beleg-Referenzen: `FI-UMSATZ-ID` `2026-09-01-00.04.15.622214` u. a. bzw. `AcctSvcrRef` `NONREF`/Referenzwert je Version).
- Der Draft wird automatisch dem Bankkonto mit IBAN `DE60400501500454091869` (`Rpt/Acct/Id/IBAN`) zugeordnet; ohne passendes Konto greift der bestehende Zuordnungsdialog.
- `<Bal>`-Salden (`PRCD`/`OPBD`/`CLBD`) erzeugen keine Einträge.
- Erneuter Upload desselben Archivs markiert die Zeilen als Duplikate (`AlreadyBooked`) statt Doppelbuchungen zu erzeugen.
- Nicht-camt-ZIPs (inkl. Backup-ZIPs), leere und beschädigte Archive sowie Fremdformate (Sparkasse-CSVs, MT940-TXT, ING-CSV, PDFs, Backup-JSON) werden nicht erkannt bzw. sicher abgelehnt; die Schutzlimits (Eintragszahl, Größen, Kompressionsratio) greifen nachweisbar; bestehende Formate und die Backup-Funktion bleiben unverändert funktionsfähig.
- Im Massenimport werden die Archive als `AccountStatement` mit Bank „Sparkasse" angezeigt.
- Die importierten Zeilen lassen sich klassifizieren und buchen (Commit → `StatementEntry`); `EnumCoverageTests` kennt `ImportFormat.Camt`.
- Unit-Test-Suite `FinanceManager.Tests` bleibt grün; neue camt-Tests (analog `StatementParserAdapterTests`, mit Inline-XML in im Test erzeugten ZIP-Containern) decken ab: beide Namespace-Versionen inkl. `Sts`-/`BIC(FI)`-/`Pty`-Varianten, Mehr-Reports-Zusammenführung je Konto und Gruppierung nach IBAN, Statusfilter `BOOK`, `CRDT`/`DBIT`-Vorzeichen, fehlende optionale Elemente, Negativfälle (leeres ZIP, ZIP ohne camt, Fremd-XML, beschädigtes Archiv → `null`), Schutzlimit-Überschreitung.
- Hilfedoku aktualisiert.

## Abgrenzung

- Kein Export — ausschließlich Import über die bestehende Pipeline.
- Keine Riester-Fachlogik bzw. -Erkennung; die Bewegungen laufen als gewöhnliche Umsätze in die bestehende Klassifikation.
- Keine Änderung an den Schritt-1-/Schritt-2-Implementierungen (Sparkasse-CSV, MT940-Text), am `Sparkasse_PDF`-Pfad, am `BackupService`/Restore oder an `TextStatementFile`.
- Keine neuen persistierten Felder/Entitäten — Backup-Regeln (`AGENT.md`) greifen nur bei Abweichung.
- Kein camt.053/055 oder weitere ISO-20022-Varianten; keine Aufbereitung der XML-Einzeldateien außerhalb des ZIP-Imports.

## Offene Punkte

Keine — Schrittdefinition, Dateibefund beider Namespace-Versionen und die CSV-/MT940-Pendants liefern alle fachlich benötigten Festlegungen (inkl. Feld-Mapping, Statusfilter, Gruppierungsregel und Schutzlimit-Kategorien).
