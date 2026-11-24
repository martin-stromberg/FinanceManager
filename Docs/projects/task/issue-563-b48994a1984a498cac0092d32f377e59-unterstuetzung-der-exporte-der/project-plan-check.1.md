# Projektplan-Prüfung – Unterstützung der Exporte der Sparkasse (Issue #563)

## Ergebnis

**Status:** Projektplan lückenhaft

## Abgleich Anforderung ↔ Entwicklungsschritte

| Anforderung | Schritt(e) | Abgedeckt? |
|---|---|---|
| CSV-Familie: drei Header-Varianten (17/16/11 Spalten), vier belegte Dateien, headernamenbasierte Spaltenzuordnung | 1 | Ja |
| MT940-Textdatei (`.TXT`, mehrere `:20:`-Tagesblöcke → **ein** Draft) | 2 | Ja |
| camt.052 v2 + v8 als XML-in-ZIP (Archiv als Verarbeitungseinheit → ein Draft je Konto) | 3 | Ja |
| Feld-Mapping CSV: `Buchungstag`/`Valutadatum` (`TT.MM.JJ` mit dokumentierter Pivotregel, Beleg 2026), `Buchungstext`, `Verwendungszweck`→`Subject`, Gegenpartei, `Betrag` mit Vorzeichen (Dezimalkomma), `Waehrung`, `Auftragskonto`→`Header.IBAN` | 1 | Ja |
| Feld-Mapping MT940: `:61:`/`?`-Unterfelder der `:86:`, Vorzeichen über `C`/`D`, `:25:` `BLZ/Kontonummer` → mod-97-IBAN (`Header.IBAN`, `Header.AccountNumber` bleibt erhalten) | 2 | Ja |
| Feld-Mapping camt: `<Ntry>` (`BookgDt`/`ValDt`, `Amt` + `CdtDbtInd`, `AddtlNtryInf`, `RltdPties`, `Acct/Id/IBAN`→`Header.IBAN`), beide Namespace-Varianten inkl. belegter Strukturabweichungen | 3 | Ja |
| Nur gebuchte Umsätze (`Info` = `Umsatz gebucht` / `Sts` = `BOOK`) | 1, 3 (für MT940 begründet entbehrlich: `:61:`-Sätze sind gebuchte Umsätze) | Ja |
| Automatische Format-/Bankerkennung ohne manuelle Auswahl; Kollisionsfreiheit zu `ING_Csv` (`Bank;ING`), PDF-Typen, `Backup_JSON` in **beide** Richtungen | 1–3 (Negativfälle explizit je Schritt) | Ja |
| Kontozuordnung über `Header.IBAN` → `Account.Iban`/`AccountLinkedIbans`; bei Misserfolg bestehender Zuordnungsdialog | 1–3 | Ja |
| Sammeldateien: Gruppierung je Konto → ein `StatementParseResult` je Konto | 1 (+3 analog für Reports unterschiedlicher IBANs) | Ja |
| Fehlende optionale Felder: Eintrag trotzdem erzeugen, kein Zeilenverwurf | 1 explizit; in Schritt 2 (optionale `:86:`-Unterfelder) und Schritt 3 (optionale `Refs`/`RltdPties`) nicht genannt | Teilweise |
| Fehlerpfad: fremde/beschädigte Dateien → `null`/„nicht erkannt", kein Draft, kein leerer Draft bei leerem/Fremd-ZIP | 1–3 | Ja |
| Wiederholimport/überschneidende Zeiträume: Duplikat-Markierung statt Doppelbuchung (Voraussetzung: konsistente `Subject`-Befüllung) | 1–3 (je Schritt als Akzeptanzkriterium + `Subject`-Hinweis) | Ja |
| Massenimport: `AccountStatement` mit Bankname „Sparkasse" (Namenskonvention `ResolveStatementService`) | 1–3 | Ja |
| Klassifizier-/buchbar über bestehende Pipeline (Commit → `StatementEntry`) ohne Änderung an Klassifikation/Buchungslogik | 1–3 + Entscheidung 6 | Ja |
| Parser-Tests analog `StatementParserAdapterTests` mit Inline-Inhalten, inkl. Erkennungs-/Negativtests | 1–3 | Ja |
| Encoding-Absicherung (cp1252-Fall für Umlaute) | 1 | Ja |
| Hilfedoku `Docs/help/kontoauszuege-und-import/` ergänzen | 1–3 | Ja |
| `ImportFormat`-Erweiterung (`Mt940`, `Camt`) inkl. `EnumCoverageTests` + resx de/en (Plan-eigene, mit Auftraggeber entschiedene Erweiterung; requirement-Annahme „keine Enum-Änderung" war ausdrücklich auf Abweichung anzuwenden) | 2, 3 | Ja |
| Konkrete Commit-Zuordnung des `ImportFormat`-Werts (wer setzt `Mt940`/`Camt` beim Buchen) | „Offene Punkte" nennt nur „Zuordnung erfolgt in den Schritten"; kein Schritt benennt die Stelle | Teilweise |
| Nicht-Ziele: keine Export-Funktion, keine Riester-Fachlogik, keine weiteren ISO-Formate, kein generischer ZIP-Importer, keine Zeitraum-/Filterauswahl, keine Änderung an Klassifikation/Duplikat/Buchung/Draft-Modell/Upload-UI, `Sparkasse_PDF` unverändert, keine institutsspezifische Erkennung | Gesamtziel + Entscheidungen 4–6 + Schritt 3 | Ja |
| Konfiguration: keine neue Konfiguration | implizit (nur DI-Registrierung, kein Config-Bedarf eingeführt) | Ja |
| Benutzerbezug (`OwnerUserId`-gebundene Pipeline), keine Backup-/EF-Auswirkungen | Übersicht des Plans | Ja |

## Abhängigkeitsprüfung

- Schritt 1: keine Abhängigkeiten. Schritt 2: keine fachlichen, zeitlich nach 1. Schritt 3: keine fachlichen, zeitlich nach 2. — Nur Rückverweise auf frühere Schritte, zyklenfrei.
- Die Einordnung ist plausibel begründet: gleiche Registrierungs- und Testbereiche (Vermeidung von Umbaukonflikten), Abbaupfad nach Nutzerwert/Risiko (CSV → MT940 → camt-ZIP). Jeder Schritt ist eigenständig lieferbar (voller vertikaler Strang: Dateityp, Parser, DI, Tests, Doku) und erfüllt die Lifecycle-Anforderungen (fachlicher Scope, Auslöser → sichtbare Wirkung, prüfbare Akzeptanzkriterien vom Upload bis zur Buchung).

## Fehlende oder unvollständige Punkte

- [ ] **Regel „kein Zeilenverwurf wegen optionaler Felder" fehlt in Schritt 2 und 3.** Die Anforderung (requirement.md, „Umgang mit fehlenden Objekten": Eintrag wird mit vorhandenen Angaben erzeugt, kein Verwerfen wegen optionaler Felder) ist nur in Schritt 1 explizit („Optionale Felder dürfen leer sein, ohne dass die Zeile verworfen wird"). Für MT940 (optionale `:86:`-Unterfelder `?30`/`?31`/`?32`) und camt (`Refs`, `RltdPties`) ist sie als eigenständige Lifecycle-Eingabe nicht spezifiziert; die Akzeptanzkriterien würden einen Verwurf nicht erkennen, da die Beispieldateien alle Felder füllen.
- [ ] **`ImportFormat`-Zuordnung beim Commit ist unterbestimmt.** Das Format ist kein Parser-/Draft-Attribut: `CommitAsync(draftId, ownerUserId, accountId, format)` (`StatementDraftService.cs` Z. 1428) erhält es ausschließlich als Aufrufer-Parameter (`StatementDraftCommitRequest.Format`, `StatementDraftsController` Z. 551; MCP `importFormat`-Argument in `FmStatementDraftBookTool`); `StatementDraft` speichert kein Format, der UI-Buchungspfad nutzt `BookAsync` ganz ohne Format. Der Plan („Offene Punkte" Z. 123) sagt nur „die Zuordnung erfolgt in den Schritten", ohne zu benennen, wo sie erfolgt (Aufruferwahl vs. Ableitung aus dem `IStatementFile`-Typ). Für die Schritte 2/3 bleibt unklar, ob neben der Enum-Erweiterung eine Ableitungsstelle zu bauen ist oder der Wert rein aufruferseitig gesetzt wird.

## Hinweise

- **Stichproben-Verifikation der Plan-Fakten (alle bestanden):** `StatementHeader.AccountNumber`/`IBAN` (`IStatementFileParser.cs` Z. 17/23) und die `StatementMovement`-Felder (`BookingDate`, `ValutaDate`, `Amount`, `Subject`, `Counterparty`, `CurrencyCode`) existieren wie im Plan angenommen. `MassImportOrchestrator.ResolveStatementService` (Z. 264–292) leitet den Banknamen tatsächlich aus dem `IStatementFile`-Klassennamen ab (`Contains("Sparkasse")` → „Sparkasse"). `ImportFormat` kennt exakt `Csv`/`Pdf`/`Backup`/`Reversal` (`ImportFormat.cs` Z. 6–16); `EnumCoverageTests` existiert und pinnt die Memberliste (`EnumCoverageTests.cs` Z. 243–248). `TextStatementFile` lehnt Binärinhalt per NUL-Byte-Heuristik ab (Z. 50–53). DI-Reihenfolgen: Parser Z. 103–108, Dateitypen Z. 140–146 in `ServiceCollectionExtensions.cs`. `Header.IBAN`→`Account.Iban`/`AccountLinkedIbans` in `CreateDraftHeader` (~Z. 1053) und Duplikatabgleich über `BookingDate`/`Amount`/`Subject` in `StatementDraftService.Classification.cs` (~Z. 184) sind wie beschrieben. `ING_CSV_StatementFileParser` liefert bei Sammelkonten tatsächlich mehrere `StatementParseResult`.
- **Upload-UI ist ZIP-/TXT-tauglich:** Das Ribbon-`InputFile` (`Ribbon.razor` Z. 345/353) hat kein `accept`-Attribut; die 10-MB-/50-Dateien-Limits der Upload-Strecken sind für die ~3-KB-Archive unkritisch. Kein Konflikt mit dem Nicht-Ziel „keine Upload-UI-Änderung".
- **Erkennungstiefe des ZIP-Typs ist intern uneinheitlich formuliert:** Entscheidung 4 verlangt „ZIP-Signatur + camt-Namespace", Schritt 3 sagt „erkennt das Archiv an der ZIP-Signatur (`PK`)". Nach `Load`-Semantik würde ein reiner PK-Check jedes ZIP (auch ein Backup-ZIP) dem camt-Typ zuordnen; funktional endet es gleich (Parser → `null` → „nicht erkannt"), aber die Trennung Dateityp-Erkennung vs. Parser-Erkennung sollte in Schritt 3 präzisiert werden. `Backup_JSON_StatementFile` ist ein `TextStatementFile` (NDJSON-Header), kein ZIP-Typ — kein echter Kollisionskonflikt.
- **Fallback-Parserliste beachten:** Der `StatementDraftService`-Konstruktor enthält eine Parser-Fallback-Liste ohne DI-Injektion (Z. 133–139), die schon heute keinen `Sparkasse_PDF_StatementFileParser` enthält. Neue Parser, die nur per DI registriert werden, fehlen dort ebenso — relevant nur für direkt instanziierte Services (bestimmte Tests); im Plan nicht erwähnt.
- **Zur AGENT.md-Enum-Regel** gehört neben `EnumCoverageTests` der Hook `.githooks/enum-coverage-check.py` (jeder Member muss in ≥1 Test referenziert sein); durch die geplanten `nameof(...)`-Einträge in `EnumCoverageTests` plus Parser-/Commit-Tests dürfte das erfüllt sein — im Schritt nicht explizit benannt.
- Kleine Unschärfen ohne Lückencharakter: camt-„Verwendungszweck/`Refs` → `Subject"` benennt das konkrete XML-Element nicht explizit (Befund nennt `Refs/Prtry` als FI-Referenz); MT940-Reversal-Marken `RC`/`RD` sind nicht belegt und daher nicht im Scope; „anonymisierte" Testinhalte sind in Schritt 1 nur implizit über „analog `StatementParserAdapterTests`" gefordert.
