# Projektplan – Unterstützung der Exporte der Sparkasse (Issue #563)

## Übersicht

**Projekttitel:** Unterstützung der Exporte der Sparkasse im Kontoauszugs-Import (Issue #563)

**Gesamtziel:** Die im Online-Banking der Sparkasse angebotenen Umsatzexporte werden über die bestehende Import-Pipeline (`IStatementFile` → `IStatementFileParser` → `StatementParseResult` → `StatementDraft` → Klassifikation/Buchung) einlesbar. Konkret belegt sind drei Formatfamilien in sechs Dateivarianten: Sparkasse-Umsatz-CSV in drei Header-Varianten (17/16/11 Spalten), MT940 als SWIFT-Textdatei sowie camt.052 v2 und v8 als XML-in-ZIP-Archiv. Der Anwender lädt die Exportdatei unverändert hoch; Format- und Bankzuordnung erfolgen automatisch, das Ergebnis ist ein `StatementDraft` mit korrekten Einträgen (Datum, Valuta, Betrag mit Vorzeichen, Buchungstext, Verwendungszweck, Gegenpartei, Währung), der wie gewohnt klassifiziert und gebucht werden kann. Es geht ausschließlich um den **Import** — keine Export-Funktion der Anwendung, keine Riester-spezifische Fachlogik.

**Betroffene Bereiche:** `FinanceManager.Infrastructure/Statements/Files/` (neue `IStatementFile`-Implementierungen inkl. erstmals ZIP-fähigem Dateityp — `TextStatementFile` lehnt Binär ab), `FinanceManager.Infrastructure/Statements/Parsers/` (neue `IStatementFileParser`), `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs` (DI-Registrierung; Reihenfolge der `IStatementFile` ist erkennungsrelevant), `MassImportOrchestrator.ResolveStatementService` (Bankname wird aus dem `IStatementFile`-Klassennamen abgeleitet — Namenskonvention beachten), `FinanceManager.Tests/Statements/` (Parser-Tests analog `StatementParserAdapterTests`), `Docs/help/kontoauszuege-und-import/` (Anwenderdokumentation). Keine neuen persistierten Felder oder Entitäten vorgesehen (Backup-Regeln greifen nur bei Abweichung); `ImportFormat` wird in den Schritten 2/3 um `Mt940`/`Camt` erweitert (`EnumCoverageTests` + resx, bestätigte Entscheidung). Benutzerbezug ist über die bestehende `OwnerUserId`-gebundene Pipeline gewahrt.

## Grobe Vorgehensentscheidungen

1. **Zerlegung nach Formatfamilie, nicht nach Dateivariante:** drei Entwicklungsschritte — (a) Sparkasse-CSV-Familie, (b) MT940-Text, (c) camt.052-ZIP. Die Aufteilung folgt der Container-/Parsing-Technologie, nicht dem Bankmenü: Die „MT940 als CSV"-Datei ist faktisch eine dritte CSV-Header-Variante (11 Spalten, `;`-getrennt, quotiert) und wird deshalb der CSV-Familie zugeordnet, nicht dem MT940-Schritt — sie teilt mit den anderen CSV-Varianten Encoding-Erkennung, Zeilenstruktur und die headernamenbasierte Spaltenzuordnung, während der MT940-Schritt SWIFT-Tag-Blöcke (`:20:`/`:61:`/`:86:`) parst. Umgekehrt wäre eine Zusammenfassung von MT940-Text und camt-ZIP falsch, weil beide völlig unterschiedliche Erkennungs- und Verarbeitungswege brauchen.
2. **Reihenfolge nach Nutzerwert und Risiko:** Die CSV-Familie zuerst — sie deckt vier der sechs belegten Dateivarianten ab, ist der im Export-Dialog am prominentesten angebotene Standardfall und erfordert keine neue Containertechnologie. MT940 danach — textbasiert, aber mit der Besonderheit fehlender IBAN (Kontozuordnung muss gelöst werden). Das camt-ZIP zuletzt — es bringt mit ZIP-Verarbeitung (bisher nicht in der Statement-Pipeline vorhanden), Sicherheitslimits beim Entpacken und zwei abweichenden XML-Namespace-Versionen das größte Neuland-Risiko. Da jeder Schritt eigenständig lieferbar ist, ergibt sich automatisch ein Abbaupfad: bei Aufwandsdruck kann das Projekt nach Schritt 1 oder 2 mit einer fachlich sinnvollen Teilleistung enden.
3. **Kein separater Infrastruktur-/Erkennungsschritt:** Die Pipeline ist bereits generisch — `StatementFileFactory` iteriert DI-registrierte `IStatementFile`, alle `IStatementFileParser` werden nacheinander probiert (`null` = „nicht erkannt" ist die etablierte Konvention). Jeder Schritt liefert seinen kompletten vertikalen Strang (Dateityp, Parser, Registrierung, Tests, Hilfedoku); ein vorgelagerter „Basis-Schritt" ohne eigenen Formatnutzen wäre nicht unabhängig abnehmbar und wird bewusst vermieden.
4. **Erkennung über Dateistruktur, nicht über das Institut:** Die Zuordnung erfolgt über Header-Namen (CSV), SWIFT-Tag-Struktur (MT940) bzw. ZIP-Signatur + camt-Namespace — niemals über BIC/BLZ der Sparkasse Münsterland Ost und niemals über den Riester-Verwendungszweck. Damit funktionieren die Parser generisch für Sparkasse-Umsatzexporte; eine Riester-Erkennung ist nicht erforderlich (die Bewegungen laufen als gewöhnliche Umsätze in die bestehende Klassifikation). Kollisionsfreiheit zu `ING_Csv_StatementFile` (`Bank;ING`), den PDF-Typen und `Backup_JSON_StatementFile` ist je Schritt nachzuweisen — in beide Richtungen (neue Typen dürfen Fremdformate nicht beanspruchen, bestehende Typen dürfen die Sparkasse-Dateien nicht fälschlich laden).
5. **Fachliche Vorgaben aus dem Dateibefund (in den Schritten verbindlich):** Kontozuordnung bei MT940 über aus `BLZ/Kontonummer` (`:25:`) mod-97-berechneter deutscher IBAN — an der Beispieldatei verifizierbar (`40050150` + `0454091869` → `DE60400501500454091869`); schlägt sie fehl, greift ohne Änderung der bestehende Zuordnungsdialog. Zweistellige Jahre der CSVs (`TT.MM.JJ`) nach fester, dokumentierter Pivotregel interpretieren. Verarbeitungseinheit beim camt-ZIP ist das Archiv als Ganzes (alle Tages-Reports eines Kontos → ein Ergebnis, Schutzlimits analog `BackupService`). Sammeldateien: Gruppierung nach `Auftragskonto`/IBAN → ein Ergebnis je Konto (analog `ING_CSV_StatementFileParser`). Nur gebuchte Umsätze importieren (`Info` = `Umsatz gebucht` bzw. `<Sts>BOOK</Sts>`); nicht erkannte oder fremde Dateien erzeugen konventionsgemäß keinen Draft (`null`).
6. **Keine Änderungen an Bestandslogik:** Klassifikation, Duplikaterkennung (`BookingDate` + `Subject` + `Amount` — Voraussetzung: konsistente `Subject`-Befüllung je Format), Buchungslogik, Draft-Datenmodell und Upload-UI bleiben unverändert; der bestehende `Sparkasse_PDF`-Pfad wird nicht angefasst. Neue UI-Texte — falls erforderlich — in `Resources/*.resx` (de + en).

## Entwicklungsschritte

### Schritt 1: Import der Sparkasse-Umsatz-CSV (drei Header-Varianten)

Der Anwender kann jede der belegten Sparkasse-CSV-Varianten unverändert im Kontoauszugs-Import hochladen — Einzelupload oder Massenimport — und erhält einen `StatementDraft` mit allen gebuchten Umsätzen.

**Fachlicher Umfang:**

- Unterstützt werden die drei Header-Varianten der Sparkasse-Umsatz-CSV: (a) „CSV" (`*-umsatz-csv.CSV`, 17 Spalten inkl. `Kategorie`), (b) „camt.052 v2/v8 als CSV" (`*-umsatz-camt52v2.CSV`, `*-umsatz-camt52v8.CSV`, je 16 Spalten ohne `Kategorie`; beide Dateien sind inhaltlich identisch — die v2/v8-Unterscheidung wirkt sich in der CSV-Darstellung nicht aus), (c) „MT940 als CSV" (`*-umsatz-mt940.CSV`, 11 Spalten; `Verwendungszweck` enthält den MT940-Verweis-Token `MREF+…CRED+…`, Gegenkonto in den Spalten `Kontonummer`/`BLZ`, die faktisch IBAN- bzw. BIC-Werte enthalten).
- Erkennung über die Header-Struktur (`;`-getrennt, alle Felder doppelt quotiert, Sparkasse-Spaltenschema mit `Auftragskonto`/`Buchungstag`/`Info`); die **Spaltenzuordnung erfolgt anhand der Headernamen, nicht positionsbasiert** — nur so sind alle drei Varianten mit einer Verarbeitung abdeckbar. Fremdformate (ING-CSV mit `Bank;ING`, PDFs, Backup-JSON, beliebige andere CSVs) dürfen weder vom neuen Dateityp noch vom Parser beansprucht werden; umgekehrt dürfen bestehende `IStatementFile`-Typen die Sparkasse-CSVs nicht fälschlich laden.
- Feld-Mapping je Umsatzzeile: `Buchungstag`/`Valutadatum` (Format `TT.MM.JJ` — **zweistelliges Jahr nach fester, dokumentierter Pivotregel interpretieren**, Beleg `02.11.26` → 02.11.2026), `Buchungstext`, `Verwendungszweck` (als `Subject` — Duplikatkriterium, konsistent befüllen), `Beguenstigter/Zahlungspflichtiger` (Gegenpartei), `Betrag` mit Vorzeichen (Dezimalkomma, positiv = Gutschrift), `Waehrung`. Optionale Felder dürfen leer sein, ohne dass die Zeile verworfen wird.
- **Nur gebuchte Umsätze importieren:** nur Zeilen mit `Info` = `Umsatz gebucht`; andere Statuszeilen werden ignoriert.
- **Sammeldateien:** `Auftragskonto` steht je Zeile; Dateien mit mehreren Konten werden gruppiert und liefern ein `StatementParseResult` je Konto (Konvention analog `ING_CSV_StatementFileParser`). Die Kontozuordnung läuft anschließend unverändert über `Header.IBAN` → `Account.Iban`/`AccountLinkedIbans`.
- Encoding: die Beispieldateien sind ASCII; die bestehende `TextStatementFile`-Erkennung deckt UTF-8/UTF-16/cp1252 u. a. ab — mindestens ein cp1252-Fall (Umlaute in Gegenpartei/Verwendungszweck) ist testseitig abzusichern.
- Der im Massenimport-Prüf-Dialog angezeigte Bankname muss „Sparkasse" lauten (`MassImportOrchestrator.ResolveStatementService` leitet ihn aus dem `IStatementFile`-Klassennamen ab — entsprechend benennen); die Registrierung der neuen `IStatementFile`-/`IStatementFileParser`-Implementierungen in `ServiceCollectionExtensions` erfolgt so, dass die Erkennungsreihenfolge der `StatementFileFactory` für bestehende Formate unverändert bleibt.
- Hilfedoku `Docs/help/kontoauszuege-und-import/` um die unterstützten Sparkasse-CSV-Varianten ergänzen.
- Parser-Tests mit Inline-Inhalten analog `StatementParserAdapterTests` (Vorlage: Inhalte der `_scraptchpad`-CSV-Dateien): alle drei Header-Varianten, Pivot-Jahr, Vorzeichen, cp1252-Encoding, Sammeldatei-Gruppierung, Statusfilter, Negativfälle (ING-CSV, Backup-JSON, beliebige CSV ohne Sparkasse-Header → `null`).

**Akzeptanzkriterien:**

- Upload jeder der vier belegten CSV-Dateien (17-, 16-×2-, 11-Spalten-Variante) über die Import-UI erzeugt einen `StatementDraft` mit allen drei Beispiel-Umsätzen: korrekte Buchungs-/Valutadaten (2026!), Beträge mit korrektem Vorzeichen (`139,00 EUR` als Gutschrift), Buchungstext, Verwendungszweck, Gegenpartei „Stromberg, Martin", Währung `EUR`.
- Der Draft wird automatisch dem Bankkonto mit IBAN `DE60400501500454091869` zugeordnet; ohne passendes Konto greift der bestehende Zuordnungsdialog bzw. die manuelle Zuordnung.
- Erneuter Upload desselben Zeitraums markiert die Zeilen als Duplikate (`AlreadyBooked`) statt Doppelbuchungen zu erzeugen.
- ING-CSV-, PDF- und Backup-Dateien werden weiterhin korrekt erkannt und nicht dem Sparkasse-CSV-Pfad zugeordnet; unbekannte CSVs landen wie bisher im „nicht erkannt"-Pfad.
- Im Massenimport werden die Dateien als `AccountStatement` mit Bank „Sparkasse" angezeigt.
- Die importierten Zeilen lassen sich klassifizieren und buchen (Commit → `StatementEntry`); Unit-Test-Suite `FinanceManager.Tests` bleibt grün, neue Tests decken die Kriterien ab.

**Abhängigkeiten:** Keine.

**Betroffene Bereiche:** `FinanceManager.Infrastructure/Statements/Files/`, `FinanceManager.Infrastructure/Statements/Parsers/`, `ServiceCollectionExtensions.cs`, `FinanceManager.Tests/Statements/`, `Docs/help/kontoauszuege-und-import/`.

### Schritt 2: Import der MT940-Textdatei (SWIFT)

Der Anwender kann die MT940-Exportdatei der Sparkasse (`.TXT`) unverändert hochladen und erhält **einen** `StatementDraft` mit allen Umsätzen aller enthaltenen Tagesblöcke.

**Fachlicher Umfang:**

- Unterstützt wird die SWIFT-MT940-Textdatei (`*-umsMT940.TXT`, ASCII, CRLF, Datei kann mit Leerzeile beginnen): mehrere `:20:`-Auszugsblöcke — **ein Block je Buchungstag** — jeweils mit `:25:` (Konto), `:60F:`/`:62F:` (Anfangs-/Endsaldo) und Umsätzen in `:61:` + `:86:`. Alle Blöcke einer Datei gehören zu einem Export und ergeben gemeinsam ein Ergebnis (keine mehreren Entwürfe).
- Erkennung über die MT940-Tag-Struktur; beliebige andere Textdateien, die CSV-Varianten und bestehende Formate dürfen nicht fälschlich beansprucht werden.
- Feld-Mapping je `:61:`-Satz: Buchungsdatum (`YYMMDD`), Valutadatum, Betrag mit Dezimalkomma, Vorzeichen über `C`/`D` (Gutschrift positiv, Belastung negativ); die `:86:`-Unterfelder liefern Buchungstext (`?00`), Verwendungszweck (`?20` ff. → `Subject`), Gegenpartei (`?30` BIC, `?31` Konto, `?32` Name). Optionale `:86:`-Unterfelder (Gegenpartei `?30`/`?31`/`?32`, einzelne Verwendungszweck-Teile `?20` ff.) dürfen fehlen — der Eintrag wird mit den vorhandenen Angaben erzeugt, die `:61:`-Zeile wird nicht verworfen. Saldenzeilen (`:60F:`/`:62F:`) sind keine Umsätze und werden nicht als Einträge importiert.
- **Kontozuordnung ohne IBAN:** `:25:` liefert nur `BLZ/Kontonummer`. Der Parser leitet daraus die deutsche IBAN per mod-97-Verfahren ab (`DE` + Prüfziffer + BLZ + 10-stellige Kontonummer) und setzt sie als `Header.IBAN`; `BLZ/Kontonummer` bleibt als `Header.AccountNumber` erhalten. Verifizierung am Beispiel: `40050150/0454091869` → `DE60400501500454091869`. Schlägt die Ableitung oder der IBAN-Abgleich fehl, greifen unverändert der `AccountName`-Fallback und der Zuordnungsdialog.
- Nur gebuchte Umsätze (die Datei enthält ausschließlich gebuchte `:61:`-Sätze; ein Statusfilter-Problem wie bei camt `BOOK` existiert hier nicht — `N`-Transaktionscodes ohne Umsatzcharakter sind keine Einträge).
- Bankname „Sparkasse" im Massenimport-Prüf-Dialog (Namenskonvention wie Schritt 1); Registrierung ohne Veränderung der Erkennungsreihenfolge für Bestandsformate.
- `ImportFormat` wird um `Mt940` erweitert (bestätigte Entscheidung): neues Member in `FinanceManager.Shared/Dtos/Statements/ImportFormat.cs`, `EnumCoverageTests` um das Member ergänzen und resx-Anzeigetexte de/en pflegen, sofern `ImportFormat` in der UI lokalisiert gerendert wird (im Lifecycle zu prüfen, z. B. `StatementImportQueryService`-Anzeigepfade). Der Wert wird dem Commit vom Aufrufer übergeben (`StatementDraftCommitRequest.Format` bzw. MCP-Tool-Argument `importFormat` — `Enum.TryParse` akzeptiert neue Member automatisch); eine automatische Formatableitung existiert pipeline-seitig nicht — für den neuen Wert genügt daher die Enum-Erweiterung samt Tests, damit Aufrufer ihn übergeben können.
- Hilfedoku `Docs/help/kontoauszuege-und-import/` um das MT940-Format ergänzen.
- Parser-Tests analog `StatementParserAdapterTests` (Inline-Inhalt nach Vorlage von `*-umsMT940.TXT`): Mehrblock-Datei → ein Ergebnis mit allen Umsätzen, IBAN-Ableitung, C/D-Vorzeichen, `:86:`-Feldextraktion, fehlende optionale `:86:`-Unterfelder, führende Leerzeilen, Negativfälle (Textdateien ohne SWIFT-Tags, ING-CSV → `null`).

**Akzeptanzkriterien:**

- Upload der belegten MT940-Datei über die Import-UI erzeugt **einen** `StatementDraft`, der alle drei Umsätze aus den drei Tagesblöcken enthält — mit korrekten Daten (01.09./01.10./02.11.2026), Beträgen `139,00 EUR` als Gutschriften, Buchungstext, Verwendungszweck und Gegenpartei „Stromberg, Martin".
- Der Draft wird dank abgeleiteter IBAN automatisch dem Konto `DE60400501500454091869` zugeordnet.
- Saldenzeilen erzeugen keine Einträge; erneuter Upload markiert Duplikate statt Doppelbuchungen.
- Fremdformate bleiben unberührt (keine Fehlzuordnung in beide Richtungen); Massenimport zeigt „Sparkasse".
- Unit-Tests bleiben grün, neue MT940-Tests inkl. Negativfälle vorhanden; Hilfedoku aktualisiert.

**Abhängigkeiten:** Keine fachlichen; zeitlich nach Schritt 1 eingeordnet (gleiche Registrierungs- und Testbereiche, vermeidet Umbaukonflikte).

**Betroffene Bereiche:** `FinanceManager.Infrastructure/Statements/Files/`, `FinanceManager.Infrastructure/Statements/Parsers/`, `ServiceCollectionExtensions.cs`, `FinanceManager.Tests/Statements/`, `Docs/help/kontoauszuege-und-import/`.

### Schritt 3: Import der camt.052-Archive (XML in ZIP, v2 und v8)

Der Anwender kann das camt.052-Exportarchiv der Sparkasse (ZIP, je Buchungstag eine XML-Datei) **unverändert** hochladen — kein manuelles Entpacken — und erhält einen `StatementDraft` mit den Einträgen aller enthaltenen Tages-Reports.

**Fachlicher Umfang:**

- Unterstützt werden die belegten ZIP-Archive `*-camt52v2Booked.ZIP` und `*-camt52v8Booked.ZIP`: das Archiv enthält je Buchungstag eine XML-Datei (`JJJJ.MM.TT.xml`) mit je einem `BkToCstmrAcctRpt`-Report. Zwei Namespace-Varianten müssen verarbeitet werden: `camt.052.001.02` und `camt.052.001.08` mit belegten Strukturabweichungen (`<Sts>BOOK</Sts>` als Text vs. `<Sts><Cd>BOOK</Cd></Sts>`, `<BIC>` vs. `<BICFI>`, `RltdPties` mit `<Pty>`-Wrapper, `BkTxCd` mit `Domn` plus `Prtry`, versionsabhängiger `AddtlNtryInf`-Wortlaut `SONST.GUTSCHRIFT` bzw. `SONSTIGE GUTSCHRIFT` — der Wortlaut wird als Buchungstext übernommen).
- **Erstmals ZIP in der Statement-Pipeline:** ein eigener `IStatementFile`-Typ erkennt das Archiv an der ZIP-Signatur (`PK`) — `TextStatementFile` lehnt Binärinhalte ab, daran ändert dieser Schritt nichts. Die enthaltenen XMLs werden im Speicher gelesen; beim Entpacken gelten Schutzlimits analog `BackupService` (maximale Eintragszahl, Gesamtgröße, Kompressionsratio), damit präparierte Archive die Pipeline nicht belasten. Ein ZIP ohne parsebares camt-XML oder ein leeres Archiv gilt als nicht erkannt — kein leerer Draft.
- **Verarbeitungseinheit = Archiv als Ganzes:** die Einträge aller Tages-Reports desselben Kontos werden zu einem Ergebnis zusammengeführt (ein Draft); Reports unterschiedlicher IBANs liefern je Konto ein Ergebnis (konsistent zur Sammeldatei-Regel aus Schritt 1).
- Feld-Mapping je `<Ntry>`: `BookgDt`/`ValDt` (ISO `JJJJ-MM-TT`), `Amt` mit Vorzeichen über `CdtDbtInd` (`CRDT` positiv / `DBIT` negativ), `AddtlNtryInf` (Buchungstext), Verwendungszweck/`Refs` → `Subject` (konsistent zur Duplikaterkennung), Gegenpartei aus `RltdPties` (Name + IBAN/BIC), Konto aus `Acct/Id/IBAN` → `Header.IBAN`. Optionale camt-Elemente (`Refs`, `RltdPties`, `ValDt`, `AddtlNtryInf` u. a.) dürfen fehlen — die `<Ntry>` wird mit den Pflichtangaben (Datum, Betrag, `CdtDbtInd`) erzeugt und nicht verworfen. **Nur gebuchte Einträge** (`Sts` = `BOOK`); andere Status ignorieren.
- Erkennung kollisionsfrei: Backup-ZIP-Inhalte und beliebige andere Archive dürfen nicht als camt interpretiert werden; die Backup-Funktion bleibt unverändert.
- Bankname „Sparkasse" im Massenimport-Prüf-Dialog (Namenskonvention wie Schritt 1); Registrierung ohne Veränderung der Erkennungsreihenfolge für Bestandsformate.
- `ImportFormat` wird um `Camt` erweitert (bestätigte Entscheidung): neues Member in `FinanceManager.Shared/Dtos/Statements/ImportFormat.cs`, `EnumCoverageTests` um das Member ergänzen und resx-Anzeigetexte de/en pflegen, sofern `ImportFormat` in der UI lokalisiert gerendert wird (im Lifecycle zu prüfen, z. B. `StatementImportQueryService`-Anzeigepfade). Der Wert wird dem Commit vom Aufrufer übergeben (`StatementDraftCommitRequest.Format` bzw. MCP-Tool-Argument `importFormat` — `Enum.TryParse` akzeptiert neue Member automatisch); eine automatische Formatableitung existiert pipeline-seitig nicht — für den neuen Wert genügt daher die Enum-Erweiterung samt Tests, damit Aufrufer ihn übergeben können.
- Hilfedoku `Docs/help/kontoauszuege-und-import/` um den camt-ZIP-Import (unverändertes Hochladen des Archivs) ergänzen.
- Parser-Tests analog `StatementParserAdapterTests`: beide Namespace-Versionen mit Inline-XML-Inhalten und im Test erzeugten ZIP-Containern, Mehr-Reports-Zusammenführung je Konto, Statusfilter `BOOK`, Vorzeichen `CRDT`/`DBIT`, fehlende optionale Elemente (`Refs`/`RltdPties`/`ValDt`/`AddtlNtryInf`), Negativfälle (leeres ZIP, ZIP ohne camt, Fremd-XML → `null`), Schutzlimit-Überschreitung.

**Akzeptanzkriterien:**

- Upload jedes der beiden belegten ZIP-Archive über die Import-UI (ohne manuelles Entpacken) erzeugt **einen** `StatementDraft` mit allen drei Umsätzen aus den drei Tages-Reports: korrekte ISO-Daten (01.09./01.10./02.11.2026), `139,00 EUR` als Gutschriften, versionsabhängiger Buchungstext, Verwendungszweck, Gegenpartei, Währung `EUR`.
- Automatische Kontozuordnung über die IBAN aus `Acct/Id/IBAN` (`DE60400501500454091869`); ohne passendes Konto greift der Zuordnungsdialog.
- Nicht-camt-ZIPs, beschädigte Archive und Fremdformate werden nicht erkannt bzw. sicher abgelehnt (Schutzlimits); bestehende Formate und die Backup-Funktion bleiben unverändert funktionsfähig.
- Erneuter Upload markiert Duplikate; Massenimport zeigt „Sparkasse"; importierte Zeilen sind klassifizier- und buchbar.
- Unit-Tests bleiben grün, camt-Tests inkl. Negativ-/Limit-Fälle vorhanden; Hilfedoku aktualisiert.

**Abhängigkeiten:** Keine fachlichen; zeitlich nach Schritt 2 eingeordnet (größtes technisches Neuland — ZIP-Handling — zuletzt, gleiche Registrierungs- und Testbereiche).

**Betroffene Bereiche:** `FinanceManager.Infrastructure/Statements/Files/` (neuer ZIP-fähiger Dateityp), `FinanceManager.Infrastructure/Statements/Parsers/`, `ServiceCollectionExtensions.cs`, `FinanceManager.Tests/Statements/`, `Docs/help/kontoauszuege-und-import/`.

## Übersichtstabelle

| # | Titel | Abhängigkeiten | Betroffene Bereiche |
|---|-------|----------------|---------------------|
| 1 | Import der Sparkasse-Umsatz-CSV (drei Header-Varianten) | Keine | Statements/Files, Statements/Parsers, ServiceCollectionExtensions, Tests, Hilfedoku |
| 2 | Import der MT940-Textdatei (SWIFT) | Keine fachlichen (zeitlich nach 1) | Statements/Files, Statements/Parsers, ServiceCollectionExtensions, Tests, Hilfedoku |
| 3 | Import der camt.052-Archive (XML in ZIP, v2 + v8) | Keine fachlichen (zeitlich nach 2) | Statements/Files (ZIP-fähig), Statements/Parsers, ServiceCollectionExtensions, Tests, Hilfedoku |

## Offene Punkte

Die meisten offenen Fragen der Anforderung sind durch den Schrittzuschnitt bzw. den Dateibefund bereits fachlich entschieden und oben als verbindliche Vorgaben festgeschrieben: MT940-Kontozuordnung per mod-97-IBAN-Ableitung (Schritt 2), ZIP-Verarbeitung im `IStatementFile`-Layer mit `BackupService`-analogen Limits (Schritt 3), Pivotregel für zweistellige Jahre (Schritt 1), kein Riester-Spezial-Handling der Buchungstexte, Sammeldatei-Gruppierung je Konto, cp1252-Encoding-Absicherung in Tests und Import nur gebuchter Umsätze. Verbleibend entscheidungsbedürftig:

Die folgenden drei Punkte wurden mit dem Auftraggeber geklärt (2026-11-23); die Entscheidungen sind verbindlich:

1. **Gesamtumfang — ENTSCHIEDEN: alle drei Formatfamilien.** Alle sechs belegten Dateivarianten werden in den Schritten 1–3 umgesetzt (Beispieldateien liegen vollständig vor). Die Schrittfolge CSV → MT940 → camt bleibt der Abbaupfad, falls doch geteilt werden müsste.
2. **Gültigkeitsbereich — ENTSCHIEDEN: generisch.** Die Parser erkennen Sparkasse-Umsatzexporte über die Dateistruktur, nicht über `WELADED1MST`/BLZ oder Riester-Merkmale. Eine Riester-Spezialbehandlung ist ausdrücklich nicht gewünscht; falls sie künftig gefordert wird, ist sie ein Follow-up mit neuen Beispieldateien.
3. **Commit-Metadaten `ImportFormat` — ENTSCHIEDEN: Enum erweitern.** `ImportFormat` wird um passende Werte für die neuen Formate ergänzt (z. B. `Mt940`, `Camt`; konkrete Werte legt der jeweilige Schritt fest). Dabei sind `EnumCoverageTests` und resx-Anzeigetexte (de/en) nach `AGENT.md` mitzupflegen. Die Zuordnung erfolgt in den Schritten, die das jeweilige Format einführen (Schritt 2 → `Mt940`, Schritt 3 → `Camt`) — konkret: Enum-Erweiterung in `FinanceManager.Shared/Dtos/Statements/ImportFormat.cs`, Ergänzung der `EnumCoverageTests` sowie resx-Anzeigetexte de/en (sofern UI-gerendert); der Wert wird beim Commit über die Aufrufer-Parameter `StatementDraftCommitRequest.Format` (Controller) bzw. `importFormat` (MCP-Tool) übergeben — eine automatische Formatableitung existiert pipeline-seitig nicht. Für die CSV-Familie bleibt es bei `Csv`.
