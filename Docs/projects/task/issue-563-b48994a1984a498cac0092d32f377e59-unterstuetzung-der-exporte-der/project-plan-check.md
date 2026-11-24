# Projektplan-Prüfung – Unterstützung der Exporte der Sparkasse (Issue #563)

## Ergebnis

**Status:** Projektplan vollständig

## Abgleich Anforderung ↔ Entwicklungsschritte

| Anforderung | Schritt(e) | Abgedeckt? |
|---|---|---|
| CSV-Familie: drei Header-Varianten (17/16/11 Spalten), vier belegte Dateien, headernamenbasierte Spaltenzuordnung | 1 | Ja |
| MT940-Textdatei (`.TXT`, mehrere `:20:`-Tagesblöcke → **ein** Draft) | 2 | Ja |
| camt.052 v2 + v8 als XML-in-ZIP (Archiv als Verarbeitungseinheit → ein Ergebnis je Konto, unverändertes Hochladen ohne Entpacken) | 3 | Ja |
| Feld-Mapping CSV: `Buchungstag`/`Valutadatum` (`TT.MM.JJ` mit dokumentierter Pivotregel, Beleg `02.11.26` → 2026), `Buchungstext`, `Verwendungszweck`→`Subject`, Gegenpartei, `Betrag` mit Vorzeichen (Dezimalkomma), `Waehrung`, `Auftragskonto`→`Header.IBAN` | 1 | Ja |
| Feld-Mapping MT940: `:61:`-Satz (Datum `YYMMDD`, Valuta, Betrag, Vorzeichen `C`/`D`), `:86:`-Unterfelder (`?00`/`?20` ff./`?30`/`?31`/`?32`), `:25:` `BLZ/Kontonummer` → mod-97-IBAN (`Header.IBAN`, `Header.AccountNumber` bleibt erhalten), Saldenzeilen keine Einträge | 2 | Ja |
| Feld-Mapping camt: `<Ntry>` (`BookgDt`/`ValDt`, `Amt` + `CdtDbtInd`, `AddtlNtryInf` versionsabhängig, `Refs`→`Subject`, `RltdPties`, `Acct/Id/IBAN`→`Header.IBAN`), beide Namespace-Varianten inkl. aller belegten Strukturabweichungen (`<Sts>`-Form, `BIC`/`BICFI`, `<Pty>`-Wrapper, `BkTxCd`-`Domn`) | 3 | Ja |
| Nur gebuchte Umsätze (`Info` = `Umsatz gebucht` / `Sts` = `BOOK`; bei MT940 begründet entbehrlich) | 1–3 | Ja |
| Automatische Format-/Bankerkennung ohne manuelle Auswahl; Kollisionsfreiheit zu `ING_Csv` (`Bank;ING`), PDF-Typen, `Backup_JSON` in **beide** Richtungen | 1–3 (Negativfälle je Schritt explizit) | Ja |
| Kontozuordnung über `Header.IBAN` → `Account.Iban`/`AccountLinkedIbans`; bei Misserfolg `AccountName`-Fallback/bestehender Zuordnungsdialog, kein Anlegen von Konten | 1–3 | Ja |
| Sammeldateien: Gruppierung je Konto → ein `StatementParseResult` je Konto (analog `ING_CSV_StatementFileParser`) | 1 (+3 analog für Reports unterschiedlicher IBANs) | Ja |
| Fehlende optionale Felder: Eintrag trotzdem erzeugen, kein Zeilenverwurf | **1–3** (Schritt 1 Z. 30; Schritt 2 Z. 59 optionale `:86:`-Unterfelder; Schritt 3 Z. 88 optionale `Refs`/`RltdPties`/`ValDt`/`AddtlNtryInf`) — jeweils auch als Testfall gefordert | Ja |
| Fehlerpfad: fremde/beschädigte Dateien → `null`/„nicht erkannt", kein Draft, kein leerer Draft bei leerem/Fremd-ZIP | 1–3 | Ja |
| Wiederholimport/überschneidende Zeiträume: Duplikat-Markierung statt Doppelbuchung (Voraussetzung: konsistente `Subject`-Befüllung — in Entscheidung 6 festgeschrieben) | 1–3 (je Schritt Akzeptanzkriterium) | Ja |
| Massenimport: `AccountStatement` mit Bankname „Sparkasse" (Namenskonvention `ResolveStatementService`), nicht erkannte Dateien im Prüf-Dialog | 1–3 | Ja |
| Klassifizier-/buchbar über bestehende Pipeline (Commit → `StatementEntry`) ohne Änderung an Klassifikation/Buchungslogik | 1–3 + Entscheidung 6 | Ja |
| Parser-Tests analog `StatementParserAdapterTests` mit Inline-Inhalten, inkl. Erkennungs-/Negativtests; im Test erzeugte ZIP-Container; Schutzlimit-Überschreitung | 1–3 | Ja |
| Encoding-Absicherung (cp1252-Fall für Umlaute) | 1 | Ja |
| Hilfedoku `Docs/help/kontoauszuege-und-import/` ergänzen | 1–3 | Ja |
| `ImportFormat`-Erweiterung (`Mt940`, `Camt`) inkl. `EnumCoverageTests` + resx de/en (aufraggeberseitig entschieden, requirement-Annahme „keine Enum-Änderung" greift als Abweichungsklausel) | 2, 3 | Ja |
| Konkrete Commit-Zuordnung des `ImportFormat`-Werts | 2, 3 (Z. 63/91) + „Offene Punkte" Nr. 3: Wert wird vom Aufrufer über `StatementDraftCommitRequest.Format`/`importFormat`-MCP-Argument übergeben; keine pipeline-seitige Ableitung — im Code verifiziert (`StatementDraftCommitRequest.cs` Z. 9, `FmStatementDraftBookTool.cs` Z. 221 `Enum.TryParse`) | Ja |
| Nicht-Ziele: keine Export-Funktion, keine Riester-Fachlogik, keine weiteren ISO-Formate, kein generischer ZIP-Importer, keine Zeitraum-/Filterauswahl, keine Änderung an Klassifikation/Duplikat/Buchung/Draft-Modell/Upload-UI, `Sparkasse_PDF` unverändert, keine institutsspezifische Erkennung | Gesamtziel + Entscheidungen 4–6 + Schritt-3-Scope | Ja |
| Konfiguration: keine neue Konfiguration | implizit (nur DI-Registrierung) | Ja |
| Benutzerbezug (`OwnerUserId`-gebundene Pipeline), keine Backup-/EF-Auswirkungen | Übersicht des Plans | Ja |

## Abhängigkeitsprüfung

- Schritt 1: keine Abhängigkeiten. Schritt 2: keine fachlichen, zeitlich nach 1. Schritt 3: keine fachlichen, zeitlich nach 2. — Nur Rückverweise auf frühere Schritte, zyklenfrei.
- Die Einordnung ist plausibel: gleiche Registrierungs- und Testbereiche (Vermeidung von Umbaukonflikten), Abbaupfad nach Nutzerwert/Risiko (CSV → MT940 → camt-ZIP). Jeder Schritt ist eigenständig lieferbar (voller vertikaler Strang: Dateityp, Parser, DI-Registrierung, Tests, Hilfedoku) und erfüllt die Lifecycle-Anforderungen (fachlicher Scope, Auslöser Upload → sichtbare Wirkung `StatementDraft`, prüfbare Akzeptanzkriterien vom Upload über Kontozuordnung und Duplikate bis zur Buchung).

## Fehlende oder unvollständige Punkte

Keine.

## Hinweise

- **Verifizierung der beiden Nachschärfungen (beide geschlossen):** (1) Die Optional-Felder-Regel ist jetzt in Schritt 2 (Z. 59: optionale `:86:`-Unterfelder `?30`/`?31`/`?32`, `?20` ff. — „die `:61:`-Zeile wird nicht verworfen") und Schritt 3 (Z. 88: `Refs`/`RltdPties`/`ValDt`/`AddtlNtryInf` — „wird mit den Pflichtangaben erzeugt") explizit formuliert und jeweils als Testfall gefordert (Z. 65, Z. 93). (2) Die `ImportFormat`-Zuordnung ist jetzt bestimmt: kein Ableitungsbau — der Aufrufer übergibt den Wert über `StatementDraftCommitRequest.Format` (Controller) bzw. `importFormat` (MCP-Tool `FmStatementDraftBookTool` Z. 221, `Enum.TryParse` akzeptiert neue Member automatisch); Enum-Erweiterung + `EnumCoverageTests` + resx-Pflicht sind den Schritten 2/3 zugeordnet, `Csv` bleibt für die CSV-Familie („Offene Punkte" Nr. 3, Z. 123).
- **Stale Formulierung in der Plan-Übersicht (Z. 9):** „keine neuen … Enum-Mitglieder vorgesehen" steht im Widerspruch zu den Schritten 2/3, die `ImportFormat` verbindlich um `Mt940`/`Camt` erweitern. Fachlich folgenlos (die Schritte decken `EnumCoverageTests`/resx ab), aber beim weiteren Plan-Lesefluss beachten — die Schritte sind maßgeblich.
- **„Ein Draft" vs. Draft-Splitting:** `CreateDraftAsync` splittet Entwürfe nach User-Settings (`ImportSplitMode`, `ImportMonthlySplitThreshold`; inventory/logic.md Z. 91, enums.md `ImportSplitMode`). Die Beispiel-MT940/camt-Daten liegen in drei Kalendermonaten — bei `Monthly`-/ `MonthlyOrFixed`-Einstellung entstünden systembedingt drei Drafts. Das Akzeptanzkriterium „ein `StatementDraft`" meint die Parser-Ebene (ein `StatementParseResult` je Konto) und gilt unter Default-Split-Einstellungen (`FixedSize`); im Lifecycle bei der Abnahme die Einstellung beachten. Kein Plan-Eingriff nötig, da Draft-Splitting Bestandslogik ist (Nicht-Ziel „keine Änderung").
- **Erkennungstiefe des ZIP-Typs weiterhin intern uneinheitlich:** Entscheidung 4 verlangt „ZIP-Signatur + camt-Namespace", Schritt 3 (Z. 86) sagt nur „erkennt das Archiv an der ZIP-Signatur (`PK`)". Funktional unkritisch (Parser → `null` → „nicht erkannt"; `Backup_JSON_StatementFile` ist Text-NDJSON, kein ZIP) — aus check.1 übernommen, weiterhin Hinweis-Niveau.
- **MT940-`:61:`-Vorzeichenmarke:** Der Dateibefund notiert `CR` in der `:61:`-Struktur (requirement.md Z. 94); der Plan sagt „Vorzeichen über `C`/`D`". Ob `CR` als Reversal- oder Credit-Markierung zu lesen ist, klärt sich an der Beispieldatei — das Akzeptanzkriterium „139,00 EUR als Gutschrift" deckt Fehldeutungen testseitig ab.
- **Konstruktor-Fallback-Parserliste:** `StatementDraftService` (Z. 131–138) baut ohne DI-Parser-Injektion eine Default-Liste, die schon heute `Sparkasse_PDF` nicht enthält; neue DI-registrierte Parser fehlen dort ebenso — relevant nur für direkt instanziierte Services (bestimmte Tests). Aus check.1 übernommen.
- **AGENT.md-Enum-Regel:** Neben `EnumCoverageTests` prüft `.githooks/enum-coverage-check.py`, dass jeder Member in ≥1 Test referenziert ist; durch die geplanten `nameof(...)`-Einträge plus Parser-/Commit-Tests erfüllt — im Schritt nicht explizit benannt.
- **Verifikations-Stichproben (alle bestanden):** `StatementDraftCommitRequest(Guid AccountId, ImportFormat Format)` (`StatementDraftCommitRequest.cs` Z. 9); `FmStatementDraftBookTool` parst `importFormat` via `Enum.TryParse<ImportFormat>` (Z. 221) und nennt die Memberliste in der Fehlermeldung — neue Member sind damit aufruferseitig ohne Codeänderung nutzbar; `CommitAsync(..., ImportFormat format, ...)` (`StatementDraftService.cs` Z. 1428); `EnumCoverageTests` pinnt die vier bisherigen Member (Z. 243–248). Keine `ImportFormat`-resx-Schlüssel im Repo — die Plan-Formulierung „resx-Anzeigetexte … sofern UI-gerendert" ist korrekt konditioniert.
- **Kleine Unschärfen ohne Lückencharakter:** camt-`Subject`-Quelle nennt das konkrete Element (`Refs/Prtry` als FI-Referenz) nicht explizit; „anonymisierte" Testinhalte sind in Schritt 1 nur implizit über „analog `StatementParserAdapterTests`" gefordert; MT940-Reversal-Marken `RC`/`RD` unbelegt → nicht im Scope.
