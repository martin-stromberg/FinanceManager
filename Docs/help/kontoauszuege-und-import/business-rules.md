← [Zurück zur Übersicht](index.md)

# Kontoauszüge und Import — Business Rules

## Draft vor Buchung validieren

**Beschreibung:** Entwürfe müssen vor der Verbuchung fachlich geprüft werden.

**Bedingungen:**
- Entwurf gehört zum Benutzer.
- Pflichtzuordnungen sind vollständig.

**Verhalten:**
- Wenn valide: Buchung darf ausgeführt werden.
- Sonst: Validierungsfehler und keine Verbuchung.

**Umsetzung:** `StatementDraftService.ValidateAsync` und `StatementDraftService.BookAsync`.

## Klassifikation kann nachbearbeitet werden

**Beschreibung:** Automatische Zuordnungen sind nur Vorschläge und können manuell geändert werden.

**Bedingungen:**
- Entwurfszeile existiert im Benutzerkontext.

**Verhalten:**
- Manuelle Zuordnung überschreibt automatische Klassifikation.
- Änderungen fließen in die nächste Validierung/Buchung ein.

**Umsetzung:** `SetEntryContactAsync`, `AssignSavingsPlanAsync`, `SetEntrySecurityAsync`, `UpdateEntryCoreAsync`.

## Klassifizierung ermittelt die Postenart

**Beschreibung:** Jede Entwurfszeile erhält bei der Klassifizierung eine Postenart (`BankPostingType`), die später auf den gebuchten Bankposten übertragen wird.

**Bedingungen:**
- Der Entwurf gehört zum Benutzer.
- Es werden die `AccountPostingRule`-Einträge des erkannten Kontos (`draft.DetectedAccountId`) ausgewertet; ohne erkanntes Konto bleibt die Regelliste leer.
- Entries mit `AlreadyBooked`-Status werden nicht bewertet; Entries mit `IsPostingTypeManual` werden übersprungen.

**Verhalten:**
- Regeltreffer: die Postenart der ersten zutreffenden Regel in `OrderIndex`-Reihenfolge (auch `Interest`/`Tax` unabhängig vom Betragsvorzeichen).
- Kein Regeltreffer: `Amount < 0` → `Outflow`, sonst `Inflow` (Betrag 0 = `Inflow`).
- Nach Kernfeldänderungen (Betrag, Verwendungszweck, Buchungsbeschreibung über `UpdateEntryCoreAsync`/`ApplyBatchEntryUpdatesAsync`) wird die Postenart automatisch ermittelter Entries neu bewertet.
- Beim Buchen übernimmt der `PostingKind.Bank`-Posting die Postenart der Zeile; `Unspecified` fällt auf das Betragsvorzeichen zurück. Gegenpostings anderer `PostingKind`s bleiben `Unspecified`.

**Umsetzung:** `StatementDraftService.ClassifyInternalAsync` (`ApplyAutomaticPostingType`), `PostingTypeEvaluator.Evaluate`/`Resolve`, `StatementDraftService.CreateBankAndContactPostingAsync`/`BookSplitDraftGroupAsync`.

## Manuell gesetzte Postenart ist überschreibgeschützt

**Beschreibung:** Der Anwender kann die Postenart einer Entwurfszeile auf der Entry-Karte manuell wählen; der Wert gilt dann als fixiert.

**Bedingungen:**
- Die Zeile ist nicht gesperrt (nicht `IsAnnounced`, nicht `AlreadyBooked`).
- Der gewählte Wert ist ein definierter `BankPostingType` ungleich `Unspecified` — `Unspecified` ist in der Auswahlliste nicht enthalten und wird serverseitig abgewiesen.

**Verhalten:**
- `SaveEntryAllAsync` setzt `entry.SetPostingType(value, manual: true)` und damit `IsPostingTypeManual = true`.
- Spätere Klassifizierungsläufe (`ClassifyAsync`, `SetAccountAsync`, Re-Import) und Batch-Updates ändern den manuell gesetzten Wert nicht.
- Es gibt keinen Pfad zum Zurücksetzen des Flags auf „automatisch" — eine neue automatische Bewertung ist nach manuellem Setzen nicht vorgesehen.

**Umsetzung:** `StatementDraftService.SaveEntryAllAsync` (Parameter `postingType` im `StatementDraftSaveEntryAllRequest`), `StatementDraftEntry.IsPostingTypeManual`, `StatementDraftEntryCardViewModel` (Enum-Lookup `Enum:BankPostingType` mit `Exclude=Unspecified`).

## Massenänderungen werden gemeinsam gespeichert

**Beschreibung:** Im Massenänderungsmodus für Kontoauszugsentwürfe können Bearbeitungen, Löschvormerkungen und neue Zeilen in einem gemeinsamen Speichervorgang übernommen werden.

**Bedingungen:**
- Der Entwurf gehört zum Benutzer.
- Der Entwurf befindet sich im Entwurfsstatus.
- Betroffene Bestandszeilen sind editierbar.
- Jede bearbeitbare Zeile ist vollständig gültig: Buchungsdatum, Valutadatum, Betrag (ungleich `0`) sowie mindestens Buchungstext *oder* Verwendungszweck müssen vorhanden sein.
- Empfänger ist optional; fehlt er, wird der Name des Bankkontakts als vorausgefüllter Platzhalter angeboten.
- Das Valutadatum wird vom Buchungsdatum übernommen, solange es leer ist oder bisher mit dem Buchungsdatum übereingestimmt hat.

**Verhalten:**
- Zum Löschen vorgemerkte Zeilen verschwinden sofort aus der Tabelle, werden aber erst beim Speichern gelöscht.
- Eine leere Eingabezeile am Tabellenende ermöglicht das Erfassen neuer Entwurfszeilen.
- Abbrechen verwirft lokale Bearbeitungen, Löschvormerkungen und neue noch nicht gespeicherte Zeilen.
- Speichern übernimmt alle gültigen Änderungen gemeinsam; bei einem Validierungsfehler wird keine Teiländerung übernommen.
- Bereits gebuchte Zeilen können im Massenänderungsmodus nicht gelöscht werden. Angekündigte Zeilen bleiben nicht editierbar, können aber zum Löschen vorgemerkt werden.
- Unvollständige Zeilen werden beim Verlassen der Zeile validiert und durch ein Hinweissymbol vor dem Buchungsdatum markiert.
- Der Speichern-Button im Ribbon wird nur dann aktiviert, wenn alle sichtbaren bearbeitbaren Zeilen gültig sind.

**Umsetzung:** QuickEdit-Speicherung der Kontoauszugsentwurfszeilen über den erweiterten Batch-Speicherpfad.

## Mobile Entwurfszeilen zeigen relevante Zuordnungen

**Beschreibung:** Die mobile Kontoauszugsansicht stellt Entwurfszeilen als Karten dar und zeigt die wichtigsten Buchungsinformationen ohne horizontales Scrollen.

**Bedingungen:**
- Die Ansicht wird auf einem mobilen Viewport verwendet.
- Eine Entwurfszeile besitzt Datum, Betrag und optionale Zuordnungen.

**Verhalten:**
- Datum und Betrag werden in einer gemeinsamen zweispaltigen Zeile angezeigt.
- Bereits gebuchte Einträge werden optisch abgeschwächt dargestellt.
- Ein zugewiesener Kontakt wird nur angezeigt, wenn er vom Bankkonto-Kontakt und vom Self-Kontakt abweicht.
- Der Empfänger wird nur angezeigt, wenn kein Kontakt zugewiesen ist und ein Empfänger vorhanden ist.
- Ein zugewiesener Sparplan wird angezeigt.
- Ein zugewiesenes Wertpapier wird angezeigt; die Buchungsart steht direkt daneben in Klammern.
- Lange Datei- und Textwerte brechen innerhalb der Karte um.

**Umsetzung:** `StatementDraftEntriesListViewModel` liefert die mobilen Listenzeilen; `GenericListPage` rendert die mobile Kartenstruktur.

## Massenimport-Batches sind größenbegrenzt

**Beschreibung:** Der Massenimport-Endpunkt erzwingt konfigurierbare Obergrenzen für Anzahl und Größe der hochgeladenen Dateien.

**Bedingungen:**
- `Files.Count` muss zwischen 1 und `MassImport:MaxFiles` (Standard 50) liegen.
- Jede Datei darf höchstens `MassImport:MaxBytesPerFile` (Standard 10 MB) Rohbytes enthalten.
- Die Summe aller Dateiinhalte darf `MassImport:MaxTotalContentBytes` (Standard 100 MB) nicht überschreiten.
- Der gesamte Request-Body ist über `MassImport:MaxRequestBytes` (Standard ca. 143 MB) begrenzt.

**Verhalten:**
- Verstoß gegen Dateianzahl, Einzelgröße oder Gesamtinhalt: `400 ApiErrorDto` mit `Err_MassImport_TooManyFiles`, `Err_MassImport_FileTooLarge` bzw. `Err_MassImport_BatchTooLarge`.
- Überschreitung des Body-Limits: `413` noch vor dem Einlesen des Requests.
- Gültige Batches werden unverändert an den Orchestrierer übergeben.

**Umsetzung:** `MassImportRequestSizeLimitAttribute`/`-Filter` setzt `IHttpMaxRequestBodySizeFeature`; die applikativen Checks liegen in `StatementDraftsController.ProcessMassImportAsync` über `MassImportOptions`.

## Massenimport-Prüfdialog zeigt nicht importierbare Dateien

**Beschreibung:** Dateien, die beim Massenimport nicht zugeordnet oder nicht importiert werden können, werden im Prüfdialog sichtbar mit Grund angezeigt.

**Bedingungen:**
- Mindestens eine Datei im Upload-Batch ist nicht importierbar oder benötigt eine Benutzerentscheidung (Dialog-Policy `AlwaysConfirm` oder `OnMissingInformation`).

**Verhalten:**
- Nicht importierbare Dateien erscheinen abgeschwächt (`muted-row`) mit ihrer `ValidationMessage`; für `MassImportFileType.Unknown` wird die lokalisierte Meldung `MassImport_Validation_UnknownFileType` angezeigt.
- Die Finalisierungs-Warnung „Die Aktion kann nicht rückgängig gemacht werden." erscheint nur, wenn mindestens eine nicht ausgeschlossene, importierbare Datei im Batch vorhanden ist.

**Umsetzung:** `Home.razor` (Dialog-Listendarstellung) und `HomeViewModel.ConfirmMassImportAsync` (konditionale Bestätigung).

## Export umfasst alle Entwurfszeilen

**Beschreibung:** Der CSV-/XLSX-Export eines Kontoauszug-Entwurfs dient der externen Analyse und enthält alle Einträge — auch bereits gebuchte und angekündigte Zeilen, die in den Summen der Kartenansicht nicht berücksichtigt werden.

**Bedingungen:**
- Der Entwurf gehört zum anfragenden Benutzer.
- Die Anzahl der exportierten Zeilen darf das konfigurierte Limit `Exports:MaxRows` (Standard 50.000) nicht überschreiten.

**Verhalten:**
- Aktive Filter der Eintragsliste (`q`-Suchbegriff, `from`/`to`-Datumsbereich) werden auf den Export angewendet; ohne Filter werden alle Einträge exportiert.
- Die Zeilen werden in der Reihenfolge des Auszugs (`EntryNumber`) sortiert.
- Zugeordnete Kontakte, Sparpläne und Wertpapiere werden zu lesbaren Namen aufgelöst; der `Status` wird als eigene Spalte exportiert.
- Bei Überschreitung des Zeilenlimits wird der Export mit HTTP 400 (`Export limit exceeded`) abgelehnt.

**Umsetzung:** `StatementDraftsController.ExportAsync` sowie `StatementDraftExportService` (`StreamCsvAsync`/`GenerateAsync`); das Format wird über `ExportRequestHelper.TryParseFormat` geprüft.

## Sammelauszüge erzeugen mehrere Entwürfe

**Beschreibung:** Wenn ein Import mehrere Auszüge für unterschiedliche IBANs enthält, wird für jede IBAN ein eigener Entwurf erzeugt.

**Bedingungen:**
- Die Datei wird als Sammelauszug erkannt.

**Verhalten:**
- Jeder erkannte Auszug wird separat gespeichert.
- Unbekannte IBANs werden ohne Kontozuordnung abgelegt.

**Umsetzung:** `IStatementFileParser` und `StatementDraftService`.

## Verknüpfte IBANs werden für die Zuordnung berücksichtigt

**Beschreibung:** Wenn eine importierte IBAN bereits an einem Sammelkonto hinterlegt ist, wird der Entwurf automatisch diesem Konto zugeordnet.

**Bedingungen:**
- Das Zielkonto ist als Sammelkonto markiert.
- Die IBAN ist als verknüpfte IBAN gespeichert.

**Verhalten:**
- Die Kontozuordnung wird ohne Rückfrage gesetzt.
- Ist keine Verknüpfung vorhanden, bleibt der Entwurf unzugeordnet.

**Umsetzung:** `StatementDraftService` und `AccountService.GetLinkedIbansAsync`.

## Sparkasse-CSV-Exporte liefern nur gebuchte Umsätze

**Beschreibung:** Beim Import der Umsatz-CSV-Exporte der Sparkasse werden ausschließlich Zeilen mit dem Status „Umsatz gebucht" übernommen; andere Statuszeilen (z. B. vorgemerkte Umsätze) werden verworfen, bevor ihre Feldinhalte ausgewertet werden.

**Bedingungen:**
- Die Datei wurde an der Header-Signatur erkannt: vollständig quotierte `;`-CSV, deren erste nicht-leere Zeile den Pflichtkern der Spaltennamen enthält (`Auftragskonto`, `Buchungstag`, `Valutadatum`, `Buchungstext`, `Verwendungszweck`, `Beguenstigter/Zahlungspflichtiger`, `Betrag`, `Waehrung`, `Info`).
- Die Datenzeile besteht die strukturelle Prüfung (vollständiges Quoting, Feldzahl gleich der Headerzahl); eine strukturell beschädigte Zeile verwirft die gesamte Datei.

**Verhalten:**
- Wenn `Info` = `Umsatz gebucht` (Groß-/Kleinschreibung egal): Die Zeile wird als Entwurfszeile übernommen.
- Sonst: Die Zeile wird vor jeder Feldwert-Auswertung übersprungen.
- Enthält die Datei keine gebuchte Zeile, wird kein Entwurf erzeugt — die Datei gilt als nicht importierbar.
- Zeilen ohne `Auftragskonto`-Wert werden übersprungen und als Warnung protokolliert.

**Umsetzung:** `Sparkasse_CSV_StatementFileParser` (`SparkasseCsvFormat.InfoBookedText`, `TryGetHeaderIndexMap`, `TrySplitQuotedCsvLine`).

## Zweistellige Jahreszahlen im Sparkasse-Export folgen einer festen Pivotregel

**Beschreibung:** `Buchungstag` und `Valutadatum` der Sparkasse-CSV-Exporte liegen im strengen Format `TT.MM.JJ` vor; die zweistellige Jahreszahl wird nach einer festen, dokumentierten Regel in ein vierstelliges Jahr überführt.

**Bedingungen:**
- Der Wert entspricht exakt dem Muster `TT.MM.JJ` (acht Zeichen, Punkte als Trenner).
- Ein leeres `Valutadatum` ist zulässig und fällt auf das `Buchungstag` zurück.

**Verhalten:**
- Jahre `00`–`49` werden als `2000`–`2049` gelesen, Jahre `50`–`99` als `1950`–`1999` (Semantik analog `Calendar.TwoDigitYearMax` mit Pivot 2049).
- Ein nicht parsebares `Buchungstag` oder ein befülltes, nicht parsebares `Valutadatum` führt zur Ablehnung der gesamten Datei.
- Buchungstage ab dem Jahr 2050 würden der Regel folgend ins 20. Jahrhundert gelegt — eine bewusste, dokumentierte Grenze des Formats.

**Umsetzung:** `SparkasseCsvFormat.ParseTwoDigitYearDate` (fester Pivot 49, konsistent zur impliziten `de-DE`-Auswertung der Template-Parser).

## Duplikaterkennung beim Sparkasse-CSV-Import wirkt innerhalb eines Exportformats

**Beschreibung:** Die Duplikatmarkierung bereits gebuchter Zeilen greift zuverlässig, wenn derselbe Zeitraum im selben Exportformat erneut importiert wird; formatübergreifend ist sie nicht möglich.

**Bedingungen:**
- Duplikatkriterium ist die Kombination aus Buchungsdatum, Verwendungszweck (`Subject`) und Betrag.
- Der `Verwendungszweck` wird unverändert übernommen; die Exportvarianten liefern unterschiedliche Inhalte (leer bzw. der MT940-Referenztoken `MREF+…`).

**Verhalten:**
- Erneuter Import derselben Datei oder derselben Variante: identische `Subject`-Werte → die Zeilen werden als `AlreadyBooked` markiert statt erneut gebucht.
- Import desselben Zeitraums in einer anderen Variante: abweichende `Subject`-Werte → keine Duplikatmarkierung, die Zeilen erscheinen als neue Buchungen.
- Import desselben Zeitraums als MT940-Textdatei: die `?20`-Unterfelder liefern denselben `MREF+…`-Verwendungszweck wie die Variante „MT940 als CSV" → die Duplikatmarkierung greift auch über diese Dateiformate hinweg.

**Umsetzung:** `Sparkasse_CSV_StatementFileParser` (unveränderte `Verwendungszweck`-Übernahme in `Subject`), `SparkasseMt940Format.ParseTag86` (unveränderte `?20`-Konkatenation), `StatementDraftService.ClassifyInternalAsync` (Duplikatkriterium `BookingDate` + `Subject` + `Amount`).

## MT940-Textexporte liefern nur gebuchte N-gekennzeichnete Sätze

**Beschreibung:** Beim Import der MT940-Textdatei der Sparkasse werden ausschließlich `:61:`-Sätze mit `N`-Transaktionscode und ohne `EC`/`ED`-Marke übernommen; vorgemerkte Umsätze sowie Salden- und Metatags erzeugen keine Entwurfszeilen.

**Bedingungen:**
- Die Datei wurde an der Tag-Signatur erkannt: erste nicht-leere Zeile `:20:`, im ersten Block (bis zum Blockende-`-` bzw. Dateiende) `:25:` und `:60F:`/`:60M:`.
- Der `:61:`-Satz ist strukturell wohlgeformt; ein beschädigter Satz verwirft die gesamte Datei.

**Verhalten:**
- `C` und `RD` erzeugen positive Beträge (Gutschrift), `D` und `RC` negative (Belastung) — die Reversal-Marken kehren die Grundrichtung um.
- `EC`/`ED`-Marken (vorgemerkte Umsätze) und Transaktionscodes ohne `N`-Präfix (z. B. `S`/`F`) werden übersprungen.
- Salden- und Metatags (`:20:`/`:28C:`/`:60F:`/`:60M:`/`:62F:`/`:62M:`/`:64:`/`:65:`) erzeugen keine Einträge; `:60:`/`:62:` liefern lediglich Währung und Zeitraum des Entwurfs.
- Enthält die Datei keinen gebuchten Umsatz, wird kein Entwurf erzeugt — die Datei gilt als nicht importierbar.

**Umsetzung:** `Sparkasse_MT940_StatementFileParser` und `SparkasseMt940Format.TryParseStatementLine61` (`Mt940StatementLine.ProducesMovement`).

## MT940-Textexporte ergeben einen Entwurf je Datei

**Beschreibung:** Alle Tagesblöcke (`:20:`-Blöcke) einer MT940-Datei werden zu einem einzigen Entwurf zusammengeführt; ein hochgeladener Export erzeugt genau ein Ergebnis.

**Bedingungen:**
- Vor dem ersten `:61:`-Satz muss eine `:25:`-Kontokennung stehen — ein `:61:` ohne vorherige `:25:` verwirft die gesamte Datei.
- Blöcke enden mit einer `-`-Zeile; Leerzeilen und ein abschließendes `-` ohne Zeilenumbruch sind zulässig.

**Verhalten:**
- Die Einträge behalten ihre Dateireihenfolge über Blockgrenzen hinweg und werden fortlaufend von 1 an nummeriert.
- Weichen `:25:`-Kontokennungen der Blöcke voneinander ab, gilt die erste; die Abweichung wird als Warnung protokolliert, der Merge bleibt.
- Ein `:86:`-Tag gehört zum unmittelbar vorhergehenden `:61:`-Satz seines Blocks; ein `:86:` ohne `:61:` oder zu einem übersprungenen `:61:` wird ignoriert.

**Umsetzung:** `Sparkasse_MT940_StatementFileParser` (`AggregateBlocks`, `BuildResult`).

## Kontozuordnung bei MT940 erfolgt über eine mod-97-abgeleitete IBAN

**Beschreibung:** Die `:25:`-Kontokennung des MT940-Exports wird für die automatische Kontozuordnung in eine IBAN überführt; schlägt die Ableitung fehl, greifen der Kontoname-Fallback und der Zuordnungsdialog.

**Bedingungen:**
- `:25:` trägt entweder bereits eine IBAN oder die Form `BLZ/Kontonummer` (achtstellige BLZ, ein- bis zehnstellige Kontonummer).

**Verhalten:**
- `BLZ/Kontonummer`: Die Kontonummer wird links auf zehn Stellen aufgefüllt und die deutsche IBAN per mod-97-Verfahren berechnet.
- Bereits-IBAN-Form: Der Wert wird direkt übernommen.
- Weder die eine noch die andere Form: `Header.IBAN` bleibt leer; der Entwurf geht ohne automatische Kontozuordnung in den Zuordnungsdialog.

**Umsetzung:** `SparkasseMt940Format.TryDeriveGermanIban` und `Sparkasse_MT940_StatementFileParser.BuildResult`.

## Zweistellige Jahreszahlen im MT940-Export folgen derselben Pivotregel

**Beschreibung:** Valuta- und Buchungsdaten der `:61:`-Sätze sowie die Salden-Daten liegen im SWIFT-Format `YYMMDD` vor; die zweistellige Jahreszahl wird mit derselben festen Pivotregel wie bei den Sparkasse-CSV-Exporten überführt.

**Bedingungen:**
- Der Wert besteht aus exakt sechs Ziffern und bildet ein gültiges Datum.
- Das optionale `MMDD`-Buchungsdatum trägt keine Jahresangabe; fehlt es, gilt das Valutadatum als Buchungsdatum.

**Verhalten:**
- Jahre `00`–`49` werden als `2000`–`2049` gelesen, Jahre `50`–`99` als `1950`–`1999`.
- Ein `MMDD`-Buchungsdatum erhält das Jahr des Valutadatums; liegt Buchungstag/-monat nach dem Valutadatum, gilt das Vorjahr (Buchung im Dezember, Valuta im Januar).
- Ein nicht parsebares `:61:`-Datum führt zur Ablehnung der gesamten Datei; ein nicht parsebares Salden-Datum wird nur als Warnung protokolliert.
- Buchungstage ab dem Jahr 2050 würden der Regel folgend ins 20. Jahrhundert gelegt — dieselbe dokumentierte Grenze wie beim CSV-Format.

**Umsetzung:** `SparkasseMt940Format.ParseSwiftDate`/`TryParseStatementLine61` (fester Pivot 49, identisch zu `SparkasseCsvFormat.ParseTwoDigitYearDate`).
