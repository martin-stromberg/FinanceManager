# Anforderung – Schritt 2: Import der MT940-Textdatei (SWIFT)

## Quelle

- Issue #563 „Unterstützung der Exporte der Sparkasse" (`issue.md`).
- Projektplan `Docs/projects/task/issue-563-b48994a1984a498cac0092d32f377e59-unterstuetzung-der-exporte-der/project-plan.md`, Abschnitt „Schritt 2" sowie „Grobe Vorgehensentscheidungen" Punkte 4 (Erkennung über Dateistruktur), 5 (fachliche Vorgaben aus Dateibefund) und 6 (keine Änderung an Bestandslogik).
- Beispieldatei `_scraptchpad/20261121-454091869-umsMT940.TXT` (909 Byte, ASCII, CRLF-Zeilenenden).

## Ausgangslage / Kundenziel

Der Anwender lädt die unveränderte MT940-Exportdatei der Sparkasse (`.TXT`) im Kontoauszugs-Import hoch — Einzelupload oder Massenimport — und erhält **einen** `StatementDraft` mit allen Umsätzen aller enthaltenen Tagesblöcke. Die Datei wird automatisch als MT940 erkannt und dem richtigen Konto zugeordnet; die Einträge lassen sich wie gewohnt klassifizieren und buchen.

## Beleg aus der Beispieldatei (`*-umsMT940.TXT`)

Dateibefund: ASCII-Text, CRLF-Zeilenenden, Datei **beginnt mit einer Leerzeile** und endet mit `-` ohne abschließenden Zeilenumbruch. Inhalt: drei Auszugsblöcke — **ein Block je Buchungstag** — jeweils abgeschlossen durch eine `-`-Zeile:

```
:20:STARTUMSE
:25:40050150/0454091869
:28C:00000/001
:60F:C260803EUR30653,36
:61:2609020901CR139,00N071NONREF
:86:166?00SONST.GUTSCHRIFT?107035?20MREF+E045409186905.12.20170?2
1001?22CRED+DE47ZZZ00000078566?30INGDDEFFXXX?31DE3850010517542336
6608?32Stromberg, Martin
:62F:C260901EUR30792,36
-
```

(Blöcke 2 und 3 analog: `:60F:` 01.09. bzw. 01.10. mit `30792,36`/`30931,36`, `:61:2610021001…` bzw. `:61:2611031102…`, `:62F:` 01.10. `30931,36` bzw. 02.11. `31070,36`. Die Saldenkette `30653,36 → +139,00 → 30792,36 → … → 31070,36` ist konsistent.)

Konkrete Belege für das Feld-Mapping:

- `:25:` enthält nur `BLZ/Kontonummer` (`40050150/0454091869`), **keine IBAN**.
- `:61:`: `YYMMDD` Valutadatum, `MMDD` Buchungsdatum, `C`-/`D`-Vorzeichen (hier `CR` vor dem Betrag = Gutschrift), Betrag mit Dezimalkomma (`139,00`), Transaktionsschlüssel (`N071`), Referenz (`NONREF`). Beleg `:61:2611031102CR139,00…` → Buchungstag 02.11.2026, Valuta 03.11.2026 — konsistent zu den CSV-Pendanten (`Buchungstag`/`Valutadatum` der `*-umsatz-*.CSV`).
- `:86:` wird mitten in Unterfeldern zeilenumgebrochen (`?2` + `1001…` = `?21` mit Inhalt `001`; `?31` über `…542336` + `6608` = `DE38500105175423366608`) — Umbruch ist vor der Unterfeld-Auswertung aufzulösen. Unterfelder: Geschäftsvorfallcode `166`, `?00` = `SONST.GUTSCHRIFT`, `?10` = `7035`, `?20`/`?21`/`?22` = Verwendungszweck (konkateniert `MREF+E045409186905.12.20170001CRED+DE47ZZZ00000078566` — identisch zur `Verwendungszweck`-Spalte der CSV-Pendants), `?30` = BIC `INGDDEFFXXX`, `?31` = Gegenkonto `DE38500105175423366608`, `?32` = `Stromberg, Martin`.

## Funktionale Anforderungen

- **Erkennung über MT940-Tag-Struktur:** Die Datei wird an der SWIFT-Blockstruktur (`:20:`/`:25:`/`:60F:`/`:61:`/`:62F:`/`-`-Blockende) erkannt — generisch, nicht über BIC/BLZ oder Institutsmerkmale gebunden. Führende Leerzeilen und sonstige Whitespace-Toleranzen des Formats sind zu berücksichtigen.
- **Ein Ergebnis je Datei:** Alle `:20:`-Blöcke (je Buchungstag einer) gehören zu einem Export und liefern gemeinsam **ein** `StatementParseResult`/einen `StatementDraft` — nicht je Tagesblock ein Entwurf.
- **Feld-Mapping je `:61:`-Satz:**
  - `BookingDate` aus dem Buchungsdatum (die `MMDD`-Angabe nach dem Valuta-`YYMMDD`), `ValueDate` aus dem `YYMMDD`.
  - `Amount`: Betrag mit Dezimalkomma; Vorzeichen über das `C`/`D`-Kennzeichen (`C` = Gutschrift positiv, `D` = Belastung negativ; Kennzeichenvarianten wie belegtes `CR` bzw. optionale Funds-Code-/Reversal-Anteile tolerant behandeln).
  - `N…`-Transaktionscodes ohne Umsatzcharakter sind keine Einträge.
- **`:86:`-Zuordnung:** `?00` → Buchungstext; `?20` ff. (fortlaufende Unterfelder, zeilenumbruchsübergreifend) → `Subject` (Verwendungszweck); `?30` (BIC), `?31` (Konto/IBAN), `?32` (Name) → Gegenpartei.
- **Toleranz:** Optionale `:86:`-Unterfelder (`?30`/`?31`/`?32`, einzelne `?2x`-Teile, `?10` u. a.) dürfen fehlen — der `:61:`-Eintrag wird mit den vorhandenen Angaben erzeugt und nicht verworfen.
- **Saldenzeilen keine Einträge:** `:60F:`/`:62F:` (Anfangs-/Endsaldo) erzeugen keine `StatementEntry`-Zeilen.
- **Kontozuordnung ohne IBAN:** Aus `:25:` `BLZ/Kontonummer` wird die deutsche IBAN per mod-97-Verfahren abgeleitet (`DE` + Prüfziffer + BLZ + 10-stellige Kontonummer) und als `Header.IBAN` gesetzt; `BLZ/Kontonummer` bleibt als `Header.AccountNumber` erhalten. Verifiziertes Beispiel: `40050150/0454091869` → `DE60400501500454091869` (deckt sich mit `Auftragskonto` der CSV-Pendants). Schlägt Ableitung oder IBAN-Abgleich fehl, greifen unverändert `AccountName`-Fallback und Zuordnungsdialog.
- **Nur gebuchte Umsätze:** Die Datei enthält ausschließlich gebuchte `:61:`-Sätze; ein camt-artiges `BOOK`-Statusfilter-Problem existiert nicht.
- **Bankname „Sparkasse":** Im Massenimport-Prüf-Dialog wird der Bankname „Sparkasse" angezeigt (`MassImportOrchestrator.ResolveStatementService` leitet ihn aus dem `IStatementFile`-Klassennamen ab — Namenskonvention aus Schritt 1 beachten).
- **`ImportFormat`-Erweiterung:** `ImportFormat` (`FinanceManager.Shared/Dtos/Statements/ImportFormat.cs`) wird um `Mt940` erweitert; `EnumCoverageTests` (`ImportFormat_Values`, `FinanceManager.Tests/Common/EnumCoverageTests.cs`) wird um das Member ergänzt. resx-Anzeigetexte de/en sind zu pflegen, sofern `ImportFormat` in der UI lokalisiert gerendert wird (aktueller Befund: kein resx-Treffer — im Lifecycle verifizieren). Der Wert wird dem Commit vom Aufrufer übergeben (`StatementDraftCommitRequest.Format` bzw. MCP-Argument `importFormat`); eine automatische Formatableitung existiert nicht.
- **Hilfedoku:** `Docs/help/kontoauszuege-und-import/` wird um das MT940-Format ergänzt.

## Nichtfunktionale Anforderungen

- **Kollisionsfreiheit in beide Richtungen:** Weder beansprucht der neue MT940-Pfad Fremdformate (ING-CSV `Bank;ING`, Sparkasse-CSVs aus Schritt 1, PDFs, Backup-JSON, beliebige Textdateien ohne SWIFT-Tags) noch laden bestehende `IStatementFile`-/`IStatementFileParser`-Implementierungen die MT940-Datei fälschlich. Nicht erkannte Dateien erzeugen konventionsgemäß `null`.
- **Keine Änderung an Bestandslogik:** Klassifikation, Duplikaterkennung (`BookingDate` + `Subject` + `Amount`), Buchungslogik, Draft-Datenmodell und Upload-UI bleiben unverändert; der bestehende `Sparkasse_PDF`-Pfad und die Schritt-1-CSV-Implementierung werden nicht angefasst.
- **Generische Erkennung:** Keine Bindung an BIC `WELADED1MST`, BLZ `40050150` oder Riester-Merkmale — der Parser funktioniert für MT940-Exporte generell.
- **Konsistente `Subject`-Befüllung:** Der aus `?20` ff. zusammengesetzte Verwendungszweck ist stabil und vorzugsweise identisch zum CSV-Pendant zu befüllen (Duplikatvoraussetzung); die Kontozuordnung läuft unverändert über `Header.IBAN` → `Account.Iban`/`AccountLinkedIbans`.
- **Erkennungsreihenfolge:** DI-Registrierung der neuen `IStatementFile`-/`IStatementFileParser`-Implementierungen in `ServiceCollectionExtensions` ohne Veränderung der Erkennungsreihenfolge für Bestandsformate.

## Akzeptanzkriterien

- Upload der belegten Datei `*-umsMT940.TXT` über die Import-UI erzeugt **einen** `StatementDraft` mit allen drei Umsätzen aus den drei Tagesblöcken: Buchungsdaten 01.09. / 01.10. / 02.11.2026 (Valuta 02.09. / 02.10. / 03.11.2026), je `139,00 EUR` als **Gutschrift** (positiv), Buchungstext `SONST.GUTSCHRIFT`, Verwendungszweck `MREF+E045409186905.12.20170001CRED+DE47ZZZ00000078566`, Gegenpartei `Stromberg, Martin` (BIC `INGDDEFFXXX`, Konto `DE38500105175423366608`), Währung `EUR`.
- Der Draft wird dank abgeleiteter IBAN automatisch dem Konto `DE60400501500454091869` zugeordnet; ohne passendes Konto greift der bestehende Zuordnungsdialog bzw. der `AccountName`-Fallback.
- Saldenzeilen (`:60F:`/`:62F:`) erzeugen keine Einträge.
- Erneuter Upload desselben Zeitraums markiert die Zeilen als Duplikate (`AlreadyBooked`) statt Doppelbuchungen zu erzeugen.
- Fremdformate bleiben unberührt: ING-CSV, Sparkasse-CSVs, PDFs und Backup-Dateien werden weiterhin korrekt erkannt; beliebige Textdateien ohne SWIFT-Tags landen im „nicht erkannt"-Pfad.
- Im Massenimport wird die Datei als `AccountStatement` mit Bank „Sparkasse" angezeigt.
- Die importierten Zeilen lassen sich klassifizieren und buchen (Commit → `StatementEntry`); `EnumCoverageTests` kennt `ImportFormat.Mt940`.
- Unit-Test-Suite `FinanceManager.Tests` bleibt grün; neue MT940-Tests (analog `StatementParserAdapterTests`) decken ab: Mehrblock-Datei → ein Ergebnis, IBAN-Ableitung, `C`/`D`-Vorzeichen, `:86:`-Feldextraktion inkl. Umbruch, fehlende optionale Unterfelder, führende Leerzeilen, Negativfälle (`null`).
- Hilfedoku aktualisiert.

## Abgrenzung

- Kein Export — ausschließlich Import über die bestehende Pipeline.
- Keine Riester-Fachlogik bzw. -Erkennung; die Bewegungen laufen als gewöhnliche Umsätze in die bestehende Klassifikation.
- Keine Änderung an „MT940 als CSV" (11-Spalten-Variante, Schritt 1) oder am camt.052-ZIP-Import (Schritt 3).
- Keine neuen persistierten Felder/Entitäten — Backup-Regeln greifen nur bei Abweichung.

## Offene Punkte

Keine — Schrittdefinition, Dateibefund und CSV-Pendants liefern alle fachlich benötigten Festlegungen (inkl. Datumszuordnung Buchungstag/Valuta und verifizierter IBAN-Ableitung).
