# Dateibefund — camt.052-Belegarchive (Schritt 3)

Verifiziert per `unzip -lv`, `xxd` und Vollauszug der enthaltenen XMLs aus `_scraptchpad/20260831-20261102-454091869-camt52v2Booked.ZIP` und `…-camt52v8Booked.ZIP` (Branch-Stand `c32f728d`).

## 1. Container-Befund

| Merkmal | v2-Archiv | v8-Archiv |
|---------|-----------|-----------|
| Signatur | `PK\x03\x04` (`50 4B 03 04`), danach Version `14 00`, Flag `08 08` | identisch |
| Einträge | 3 × `JJJJ.MM.TT.xml`: `2026.09.01.xml`, `2026.10.01.xml`, `2026.11.02.xml` | identische Namen |
| Eintragsgrößen | je 1.963 B unkomprimiert, 871–875 B komprimiert (~56 %, Defl:N) | je 2.101 B, 904–905 B (~57 %) |
| Verzeichnisse | keine — flache Eintragsnamen, keine `..`- oder `/`-Bestandteile | keine |
| Kompressionsratio | ≈ 2,25 | ≈ 2,32 |

Beide Archive: **eine XML-Datei je Buchungstag**, jede mit genau einem `BkToCstmrAcctRpt`-Report, genau einer `<Ntry>` und zwei `<Bal>` (Eröffnungs-/Schlusssaldo — keine Umsätze). Saldenkette über beide Archive konsistent: `30653,36 → +139,00 → 30792,36 → +139,00 → 30931,36 → +139,00 → 31070,36`.

## 2. Namespace-URIs (exakt)

- v2: `urn:iso:std:iso:20022:tech:xsd:camt.052.001.02` (Root `Document`, `xmlns:xsi`, `xsi:schemaLocation="… camt.052.001.02.xsd"`)
- v8: `urn:iso:std:iso:20022:tech:xsd:camt.052.001.08` (analog `camt.052.001.08.xsd`)

Erkennungs-Anker generisch: Namespace-Präfix `urn:iso:std:iso:20022:tech:xsd:camt.052.001.` + Wurzelstruktur `Document/BkToCstmrAcctRpt` (Requirement §FR-1: nicht an BIC `WELADED1MST`, BLZ `40050150` oder Institutsnamen binden).

## 3. XML-Struktur (Beleg `2026.09.01.xml`)

Gemeinsames Gerüst beider Versionen:

```
Document → BkToCstmrAcctRpt → GrpHdr (MsgId, CreDtTm, [v2: MsgPgntn])
  → Rpt (Id, [v2: ElctrncSeqNb | v8: RptPgntn], CreDtTm)
    → Acct/Id/IBAN = DE60400501500454091869, Acct/Ccy = EUR
      Acct/Svcr/FinInstnId: BIC|BICFI = WELADED1MST, Nm = SPARKASSE MUENSTERLAND OST, Othr/Id = DE126118025 (UmsStId)
    → Bal ×2 (Tp/CdOrPrtry/Cd = PRCD|OPBD + CLBD; Amt, CdtDbtInd=CRDT, Dt/Dt)
    → Ntry
      Amt Ccy="EUR" = 139.00
      CdtDbtInd = CRDT
      Sts = BOOK            (v2: Textkind | v8: <Sts><Cd>BOOK</Cd></Sts>)
      BookgDt/Dt = 2026-09-01
      ValDt/Dt   = 2026-09-02
      AcctSvcrRef = NONREF  (v2) | = FI-UMSATZ-ID (v8)
      BkTxCd (leer auf Ntry-Ebene)
      NtryDtls/TxDtls
        Refs/Prtry: Tp = FI-UMSATZ-ID, Ref = 2026-09-01-00.04.15.622214
        [v8: Amt Ccy="EUR" 139.00 wiederholt]
        BkTxCd/[v8: Domn(PMNT/RCDT/ESCT) +] Prtry: Cd = NTRF+166+7035+000, Issr = DK
        RltdPties: Dbtr[v8:/Pty]/Nm = "Stromberg, Martin"; DbtrAcct/Id/IBAN = DE38500105175423366608
                   Cdtr[v8:/Pty]/Nm = "Martin Stromberg"; Cdtr/Id/PrvtId/Othr/Id = DE47ZZZ00000078566
                   CdtrAcct/Id/IBAN = eigene IBAN
        RltdAgts: DbtrAgt/FinInstnId/BIC|BICFI = INGDDEFFXXX; CdtrAgt = WELADED1MST
      AddtlNtryInf = SONST.GUTSCHRIFT (v2) | SONSTIGE GUTSCHRIFT (v8)
```

Abweichende Referenzen je Folgedatei (belegt):

| Datei | BookgDt | ValDt | `Refs/Prtry/Ref` (FI-UMSATZ-ID) | `AcctSvcrRef` v2 | `AcctSvcrRef` v8 |
|-------|---------|-------|-------------------------------|------------------|------------------|
| 2026.09.01.xml | 2026-09-01 | 2026-09-02 | `2026-09-01-00.04.15.622214` | `NONREF` | `2026-09-01-00.04.15.622214` |
| 2026.10.01.xml | 2026-10-01 | 2026-10-02 | `2026-10-01-00.09.15.794691` | `NONREF` | `2026-10-01-00.09.15.794691` |
| 2026.11.02.xml | 2026-11-02 | 2026-11-03 | `2026-10-31-00.10.30.923086` | `NONREF` | `2026-10-31-00.10.30.923086` |

## 4. Versions-Dualismus v2 ↔ v8 (alle belegt)

| Aspekt | v2 (`camt.052.001.02`) | v8 (`camt.052.001.08`) |
|--------|----------------------|----------------------|
| `Ntry/Sts` | `<Sts>BOOK</Sts>` (Text) | `<Sts><Cd>BOOK</Cd></Sts>` (Wrapper) |
| BIC-Element | `<BIC>` (Acct/Svcr, RltdAgts) | `<BICFI>` |
| `RltdPties`-Parteien | `Dbtr/Nm` direkt | `Dbtr/Pty/Nm` (`<Pty>`-Wrapper, auch Cdtr) |
| `TxDtls/BkTxCd` | nur `Prtry` | `Domn` (`PMNT`/`RCDT`/`ESCT`) **plus** `Prtry` |
| `TxDtls/Amt` | — | `<Amt Ccy="EUR">139.00</Amt>` wiederholt |
| `AcctSvcrRef` | `NONREF` | FI-UMSATZ-ID-Wert |
| Saldenart | `PRCD` + `CLBD` | `OPBD` + `CLBD` |
| Paginierung | `MsgPgntn` (GrpHdr) + `ElctrncSeqNb` (Rpt) | `RptPgntn` (Rpt) |
| `AddtlNtryInf` | `SONST.GUTSCHRIFT` | `SONSTIGE GUTSCHRIFT` |

## 5. Feld-Mapping (camt → Modell)

`StatementMovement`/`StatementHeader`: `FinanceManager.Application/Statements/IStatementFileParser.cs:11–169`; Draft-Übernahme `StatementDraftService.cs:630–639`.

| camt-Element | Ziel | Bemerkung |
|--------------|------|-----------|
| `Ntry/BookgDt/Dt` | `BookingDate` | ISO `JJJJ-MM-TT`, InvariantCulture |
| `Ntry/ValDt/Dt` | `ValutaDate` | fehlend → `BookgDt` (Requirement) |
| `Ntry/Amt` + `Ccy`-Attribut | `Amount`, `CurrencyCode` | Dezimalpunkt (`139.00`), `decimal` invariant |
| `Ntry/CdtDbtInd` | Vorzeichen | `CRDT` +, `DBIT` − |
| `Ntry/AddtlNtryInf` | `PostingDescription` | Wortlaut versionsabhängig, unverändert |
| `TxDtls/Refs/Prtry[.//Tp='FI-UMSATZ-ID']/Ref`, `Ntry/AcctSvcrRef` | `Subject` | deterministisch; Regel s. u. |
| `RltdPties` Gegenseite | `Counterparty` | CRDT → `Dbtr` (Beleg „Stromberg, Martin"), DBIT → `Cdtr`; IBAN/BIC der Gegenseite **ohne Zielfeld** im Modell (MT940-Präzedenz: read-but-not-mapped, `SparkasseMt940Format.cs:355–359`) |
| `Rpt/Acct/Id/IBAN` | `Header.IBAN` (+ `AccountNumber` nach CSV-Präzedenz) | Kontozuordnung unverändert `Account.Iban`/`AccountLinkedIbans` |
| `<Bal>`-Salden | — | **keine** Movements; Datumsangaben können optional `PeriodStart`/`PeriodEnd` speisen (MT940-Präzedenz `:60:`/`:62:`) |
| `Ntry/Sts` | Filter | nur `BOOK`; andere Status ignorieren (v2 Text / v8 `Cd`) |
| `BkTxCd/Prtry/Cd` (`NTRF+166+7035+000`) | — | gelesen, nicht gemappt (enthält GVC 166 + Primanota 7035; kein Zielfeld) |
| `CreDtTm`, `MsgId`, Paginierung | — | irrelevant |

## 6. Subject-Konsistenz — Referenzbeleg

In den Beleg-XMLs existieren **keine** `EndToEndId`, `InstrId`, `TxId`, `MREF`-/`CRED`-Token. Vergleich der Pendants (selbe Bewegung, drei Exportformate):

| Format | Subject-Quelle | Wert |
|--------|----------------|------|
| camt.052-CSV (v2/v8) | `Verwendungszweck`-Spalte | `""` (leer — `20261121-454091869-umsatz-camt52v{2,8}.CSV`) |
| MT940-TXT / MT940-CSV | `:86:?20`ff / `Verwendungszweck` | `MREF+E045409186905.12.20170001CRED+DE47ZZZ00000078566` |
| **camt.052-XML** | `Refs/Prtry[FI-UMSATZ-ID]/Ref` bzw. `AcctSvcrRef` | `2026-09-01-00.04.15.622214` o. ä. |

→ **Bytegleichheit zum CSV/MT940-Subject ist nicht erreichbar** — die Gegenpartei- und Mandats-Token stehen im camt-XML nicht als `Refs`-Elemente (nur die Gläubiger-ID `DE47ZZZ00000078566` liegt in `Cdtr/Id/PrvtId/Othr/Id`). Gefordert ist allein **archivinterner Determinismus**: gleiches ZIP → gleiche Subjects → Re-Upload-Duplikaterkennung (BookingDate+Subject+Amount, `Classification.cs:184–246`) greift. Eine plausible Regel: `Prtry/Ref` (Tp=`FI-UMSATZ-ID`) bevorzugt; sonst `AcctSvcrRef` (ggf. Literal `NONREF` behandeln); sonst `string.Empty`. Festlegung in der Planung.

## 7. Gruppierung / Ergebnisregel

Alle Reports beider Belegarchive tragen dieselbe `Rpt/Acct/Id/IBAN` → **ein** `StatementParseResult` je Archiv (3 Movements). Abweichende IBANs je Report → Gruppierung je IBAN, Reihenfolge = erstes Auftreten (Präzedenz `Sparkasse_CSV_StatementFileParser.BuildResults`, Z. 228–255). `EntryNumber` 1-basiert je Result (Präzedenz `Sparkasse_MT940_StatementFileParser.BuildResult`, Z. 299–302).
</content>
