# Anforderung – Schritt 1: Import der Sparkasse-Umsatz-CSV (drei Header-Varianten)

**Quelle:** Projekt „Unterstützung der Exporte der Sparkasse" (Issue #563), Entwicklungsschritt 1 gemäß `Docs/projects/task/issue-563-b48994a1984a498cac0092d32f377e59-unterstuetzung-der-exporte-der/project-plan.md`, Abschnitt „Schritt 1". Dort getroffene Entscheidungen gelten als verbindliche Vorgaben.

## Fachliche Zusammenfassung

Die bestehende Kontoauszugs-Import-Pipeline (`IStatementFile` → `IStatementFileParser` → `StatementParseResult` → `StatementDraft` → Klassifikation/Buchung) wird um den Umsatz-CSV-Export der Sparkasse erweitert. Ein neuer textbasierter `IStatementFile`-Typ erkennt die Dateien an ihrer Header-Struktur, ein neuer `IStatementFileParser` bildet die drei belegten Header-Varianten (17, 16 und 11 Spalten) über headernamenbasierte Spaltenzuordnung auf `StatementParseResult` ab. Der Anwender lädt die Exportdatei unverändert hoch; Format-, Bank- und Kontozuordnung erfolgen automatisch.

## Fachlicher Scope

- **Verarbeitungseinheit:** eine vom Anwender hochgeladene Sparkasse-Umsatz-CSV-Datei (Text, `;`-getrennt, alle Felder doppelt quotiert, eine Headerzeile). Enthält die Datei mehrere `Auftragskonto`-Werte, ist die Verarbeitungseinheit fachlich „Umsätze je Auftragskonto" — je Konto entsteht ein `StatementParseResult` (Sammeldatei-Konvention analog `ING_CSV_StatementFileParser`).
- **Unterstützte Varianten (durch Beispieldateien belegt):**
  - „CSV" (`*-umsatz-csv.CSV`): 17 Spalten inkl. abschließender Spalte `Kategorie`.
  - „camt.052 v2/v8 als CSV" (`*-umsatz-camt52v2.CSV`, `*-umsatz-camt52v8.CSV`): je 16 Spalten ohne `Kategorie`; beide Dateien sind inhaltlich identisch — eine Verarbeitung deckt beide ab.
  - „MT940 als CSV" (`*-umsatz-mt940.CSV`): 11 Spalten; `Verwendungszweck` enthält den MT940-Verweis-Token (`MREF+…CRED+…`), Gegenkonto steht in den Spalten `Kontonummer`/`BLZ` (die faktisch IBAN- bzw. BIC-Werte enthalten).
- **Auslösende Ereignisse:** Nutzeraktion — Einzelupload oder Massenimport der Datei über die bestehende Kontoauszugs-Import-Funktion. Kein automatisierter Abruf, kein Zeitplan-Trigger.
- **Erwartete Wirkung:** Ein `StatementDraft` je `Auftragskonto` mit allen gebuchten Umsätzen: Buchungsdatum, Valutadatum (`TT.MM.JJ`, zweistelliges Jahr nach fester, dokumentierter Pivotregel — Beleg `02.11.26` → 02.11.2026), Betrag mit Vorzeichen (Dezimalkomma, positiv = Gutschrift), Buchungstext, `Verwendungszweck` als `Subject` (Duplikatkriterium, konsistent zu befüllen), Gegenpartei, Währung. Der Entwurf wird über `Header.IBAN` → `Account.Iban`/`AccountLinkedIbans` dem Bankkonto zugeordnet und ist anschließend klassifizier- und buchbar; im Massenimport-Prüf-Dialog erscheint die Datei als `AccountStatement` mit Bank „Sparkasse".
- **Umgang mit fehlenden Objekten:**
  - **Bankkonto nicht gefunden:** kein Konto wird angelegt; es greift unverändert der bestehende Zuordnungsdialog des Massenimports bzw. die manuelle Zuordnung.
  - **Kein passender Dateityp/Parser:** die Datei landet konventionsgemäß im „nicht erkannt"-Pfad (`null`-Rückgabe); keine Ausnahme, kein Teildatensatz.
  - **Fehlende optionale Felder** (z. B. leerer `Verwendungszweck`, fehlendes `Valutadatum`): die Zeile wird mit den vorhandenen Angaben erzeugt, nicht verworfen.
- **Auswahl-/Identifikationsanforderungen:** keine manuelle Formatauswahl — die Zuordnung erfolgt automatisch über `IStatementFile.Load` (Header-Erkennung) und die Parser-Reihenfolge. Voraussetzung: Kollisionsfreiheit in beide Richtungen — der neue Typ darf ING-CSV (`Bank;ING`), PDFs, `Backup_JSON_StatementFile` und beliebige Fremd-CSVs nicht beanspruchen; bestehende `IStatementFile`-Typen dürfen die Sparkasse-CSVs nicht fälschlich laden.
- **Scope-Ausschlüsse:**
  - Kein MT940-SWIFT-Textimport (`.TXT` mit `:20:`/`:61:`/`:86:`) — Schritt 2 des Projekts.
  - Kein camt.052-XML/ZIP-Import — Schritt 3 des Projekts.
  - Kein PDF-Import der Sparkasse (bestehender `Sparkasse_PDF`-Pfad bleibt unverändert) und keine Riester-spezifische Fachlogik — Bewegungen laufen als gewöhnliche Umsätze in die bestehende Klassifikation.
  - Keine Änderungen an Klassifikation, Duplikaterkennung, Buchungslogik, Draft-Datenmodell oder Upload-UI.
  - Keine institutsspezifische Erkennung — die Zuordnung erfolgt über die Header-Struktur, nicht über BIC/BLZ der Sparkasse Münsterland Ost.
  - Keine neue `ImportFormat`-Enum-Erweiterung in diesem Schritt (CSV nutzt den Bestandspfad; `Mt940`/`Camt` sind den Schritten 2/3 vorbehalten).

## Betroffene Klassen und Komponenten

- **Neu — `FinanceManager.Infrastructure/Statements/Files/`:** ein `IStatementFile`-Typ für die Sparkasse-Umsatz-CSV, abgeleitet von `TextStatementFile` (Encoding-Erkennung UTF-8/UTF-16/cp1252 u. a. wiederverwenden). Der Klassenname muss „Sparkasse" enthalten, damit `MassImportOrchestrator.ResolveStatementService` (`MassImportOrchestrator.cs`, ~Zeile 264) im Prüf-Dialog den Banknamen „Sparkasse" anzeigt. `Load` prüft die Header-Signatur (`;`-getrennt, quotiert, Sparkasse-Spaltenschema mit `Auftragskonto`/`Buchungstag`/`Info`).
- **Neu — `FinanceManager.Infrastructure/Statements/Parsers/`:** ein `IStatementFileParser` (Konvention: Ableitung von `BaseStatementFileParser`), der alle drei Header-Varianten über **headernamenbasierte** Spaltenzuordnung verarbeitet; `Parse`/`ParseDetails` liefern ein `StatementParseResult` je `Auftragskonto` bzw. `null` bei Fremdformaten.
- **`FinanceManager.Infrastructure/ServiceCollectionExtensions.cs`:** Registrierung des neuen `IStatementFile` (Zeilen ~140–145) und `IStatementFileParser` (Zeilen ~103–108) so, dass die Erkennungsreihenfolge der `StatementFileFactory` für Bestandsformate unverändert bleibt.
- **`FinanceManager.Tests/Statements/`:** neue Parser-Tests mit Inline-Inhalten analog `StatementParserAdapterTests.cs` (Vorlage: die `_scraptchpad`-CSV-Dateien) — drei Header-Varianten, Pivot-Jahr, Vorzeichen, cp1252-Encoding, Sammeldatei-Gruppierung, Statusfilter, Negativfälle (ING-CSV, Backup-JSON, beliebige CSV ohne Sparkasse-Header → `null`).
- **`Docs/help/kontoauszuege-und-import/`:** Ergänzung der unterstützten Sparkasse-CSV-Varianten (v. a. `ablauf-technisch.md`, ggf. `ablauf-anwender.md`).
- **Unverändert genutzte Bestandsmechanismen:** `StatementFileFactory` (erste passende `IStatementFile` gewinnt), `MassImportOrchestrator` (Parser-Probeschleife, `ResolveStatementService`), `StatementDraftService` (Kontozuordnung über `Header.IBAN`, Duplikatmarkierung über `BookingDate` + `Amount` + `Subject`).
- **AGENT.md-Regeln:** keine neuen persistierten Felder/Entitäten und keine neuen Enum-Mitglieder — Backup-DTO- und `EnumCoverageTests`-Regeln greifen nicht; `OwnerUserId`-Bindung ist über die bestehende Pipeline gewahrt. Neue UI-Texte (falls nötig) in `Resources/*.resx` für de + en.

## Implementierungsansatz

- **Dateityp:** `TextStatementFile`-Ableitung; `Load` delegiert zunächst an `base.Load` (Encoding-Erkennung inkl. cp1252) und prüft anschließend die Headerzeile auf das Sparkasse-Spaltenschema. Damit ist die Kollisionsfreiheit zu ING/Backup/PDF in beide Richtungen gegeben (ING prüft `Bank;ING`, Backup JSON-Struktur, PDFs scheitern an der Binärablehnung von `TextStatementFile`).
- **Parser:** dedizierter CSV-Parser statt XML-Templates — die drei Varianten unterscheiden sich im Spaltenlayout, daher erfolgt die Zuordnung über die Headernamen der ersten Zeile (positionsunabhängig). Feld-Mapping je Datenzeile: `Buchungstag`/`Valutadatum` (`TT.MM.JJ`, Pivotregel für zweistellige Jahre festlegen und im Code/den Tests dokumentieren), `Buchungstext` → `PostingDescription`, `Verwendungszweck` → `Subject`/`Description`, `Beguenstigter/Zahlungspflichtiger` → Gegenpartei (`SourceName`), `Betrag` mit Vorzeichen und Dezimalkomma → `Amount`, `Waehrung` → `CurrencyCode`, `Auftragskonto` → `Header.IBAN`/`AccountNumber`. Bei der 11-Spalten-Variante gelten `Kontonummer`/`BLZ` als Gegenkonto-Angaben.
- **Statusfilter:** nur Zeilen mit `Info` = `Umsatz gebucht` werden zu `StatementMovement`s; andere Statuszeilen werden ignoriert.
- **Sammeldateien:** Gruppierung der Datenzeilen nach `Auftragskonto`; je Gruppe ein `StatementParseResult` mit eigenem `StatementHeader`.
- **Fehlerpfad:** Fremde oder beschädigte Dateien liefern `null` (etablierte Konvention); ein `StatementParseResult` ohne `Movements` wird pipeline-seitig ohnehin ignoriert (`MassImportOrchestrator`, ~Zeile 244).
- **Registrierung:** neue Typen am Ende der jeweiligen DI-Listen ergänzen; die Erkennungsreihenfolge für Bestandsformate bleibt dadurch unverändert.

## Konfiguration

Keine neue Konfiguration erforderlich. Die Formatunterstützung ist fest im Code verdrahtet (wie bei allen bestehenden Bank-Parsern); weder Feature-Flag noch Benutzereinstellung ist gefordert.

## Akzeptanzkriterien

- Upload jeder der vier belegten CSV-Dateien (17-, 16-×2-, 11-Spalten-Variante) über die Import-UI erzeugt einen `StatementDraft` mit allen drei Beispiel-Umsätzen: korrekte Buchungs-/Valutadaten (2026!), Beträge mit korrektem Vorzeichen (`139,00 EUR` als Gutschrift), Buchungstext, Verwendungszweck, Gegenpartei „Stromberg, Martin", Währung `EUR`.
- Der Draft wird automatisch dem Bankkonto mit IBAN `DE60400501500454091869` zugeordnet; ohne passendes Konto greift der bestehende Zuordnungsdialog bzw. die manuelle Zuordnung.
- Erneuter Upload desselben Zeitraums markiert die Zeilen als Duplikate (`AlreadyBooked`) statt Doppelbuchungen zu erzeugen.
- ING-CSV-, PDF- und Backup-Dateien werden weiterhin korrekt erkannt und nicht dem Sparkasse-CSV-Pfad zugeordnet; unbekannte CSVs landen wie bisher im „nicht erkannt"-Pfad.
- Im Massenimport werden die Dateien als `AccountStatement` mit Bank „Sparkasse" angezeigt.
- Die importierten Zeilen lassen sich klassifizieren und buchen (Commit → `StatementEntry`); Unit-Test-Suite `FinanceManager.Tests` bleibt grün, neue Tests decken die Kriterien ab.

## Offene Fragen

Keine. Die im Projektplan getroffenen Entscheidungen (headernamenbasierte Spaltenzuordnung, feste dokumentierte Pivotregel für zweistellige Jahre, nur `Umsatz gebucht`, Sammeldatei-Gruppierung je `Auftragskonto`, cp1252-Absicherung, Bankname „Sparkasse" über den Klassennamen, unveränderte Erkennungsreihenfolge, kein PDF/kein Riester-Spezialfall) sind verbindliche Vorgaben. Die konkrete Wahl der Pivotregel ist eine Implementierungsentscheidung, die im Code dokumentiert und durch Tests belegt wird — keine Kundenrückfrage erforderlich.
