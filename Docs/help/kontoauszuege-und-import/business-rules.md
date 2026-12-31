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

## Verbuchung ist gegen Mehrfachausführung und Teilzustände gesichert

**Beschreibung:** Die Verbuchung eines Entwurfs oder einer einzelnen Entwurfszeile muss gegen gleichzeitige Wiederholung abgesichert sein und darf Buchungsbestand, Kontosalden und Auswertungsaggregate niemals getrennt voneinander dauerhaft ändern.

**Bedingungen:**
- Pro Benutzer und Entwurf wird vor der eigentlichen Ausführung eine serverseitige Buchungssperre beansprucht. Eine Sperre gehört genau einem Lauf und wird nach dessen Ende wieder freigegeben.
- Bei relationalen Datenbanken laufen die fachliche Ausführung, die Kontosaldofortschreibung, die Aggregatfortschreibung und gegebenenfalls die Ersetzung vorläufiger Buchungen in derselben Datenbanktransaktion.

**Verhalten:**
- Bereits erfolgreich verarbeitete Entwurfszeilen werden nicht erneut gebucht. Ein erneuter expliziter Versuch endet nicht wiederholbar mit `BOOKING_ALREADY_PROCESSED`.
- Kann die Buchungssperre oder eine benötigte Datenbankressource nicht rechtzeitig beansprucht werden, endet der neue Versuch wiederholbar mit `BOOKING_IN_PROGRESS`, ohne eine zusätzliche Teilbuchung auszuführen.
- Nach einem Fehler vor dem endgültigen Speichern wird die Transaktion vollständig zurückgerollt; nach dem Speichern wird auch ein nachträglicher Fehler nicht als erfolgreiche Buchung ausgegeben. Dadurch ist für den Aufrufer entweder der vollständig fortgeschriebene oder der vollständig unveränderte Zustand maßgeblich.
- Vorgemerkte (`IsAnnounced`) und bereits gebuchte Zeilen sind keine Buchungsziele. Bei der Buchung des gesamten Entwurfs werden sie ausgelassen; eine explizit angeforderte angekündigte Zeile wird mit `BOOKING_ENTRY_ANNOUNCED` abgelehnt, eine explizit angeforderte bereits gebuchte Zeile mit `BOOKING_ALREADY_PROCESSED`.
- Ein als Aufteilung zugeordneter Kind-Entwurf ist weder als Ganzes noch zeilenweise direkt buchbar (`BOOKING_SPLIT_CHILD_DIRECT`); die Buchung erfolgt ausschließlich über die zugeordnete Eltern-Zeile.

**Umsetzung:** `StatementDraftService.BookAsync` mit Buchungssperre, Transaktionsklammer, Fehlererkennung und zentraler Fortschreibung der Kontosalden beziehungsweise Aggregate; die fachlichen Sperren liegen in `BookCoreAsync`.

## Ersetzung vorläufiger Buchungen ist atomar und genau einmal wirksam

**Beschreibung:** Beim Buchen eines echten, nicht vorläufigen Kontoauszugs werden die noch offenen vorläufigen Buchungen desselben Kontos automatisch neutralisiert. Diese Ersetzung ist Teil der Buchungstransaktion und darf weder doppelt noch teilweise wirken.

**Bedingungen:**
- Die Ersetzung läuft nur für ein vorhandenes Buchungskonto und nur, wenn der zu buchende Entwurf selbst nicht als vorläufig markiert ist.
- Ausgangspunkt sind alle nicht stornierten vorläufigen Bankpostings des Kontos; anschließend werden alle nicht stornierten Postings ihrer Buchungsgruppen einbezogen, damit auch Kontakt-, Sparplan- und Wertpapierposten derselben vorläufigen Vorgänge nachvollziehbar abgeschlossen werden.
- Bei relationalen Datenbanken läuft die Ersetzung in derselben Transaktion wie die eigentliche Kontoauszugsbuchung.

**Verhalten:**
- Je Originalposten entsteht ein Marker mit denselben fachlichen Referenzen, `REVERSAL:`-Betreff, Betrag `0` und leerer Menge. Der Originalposten behält seinen früheren Betrag in `OriginalAmount`, wird selbst auf Betrag `0` gesetzt und bidirektional mit dem Marker verknüpft.
- Bei relationalen Datenbanken wird jeder Originalposten in deterministischer ID-Reihenfolge durch ein guardiertes `ExecuteUpdateAsync` mit `ReversedByPostingId == null` beansprucht. Aktualisiert das Update nicht genau eine Zeile, hat ein konkurrierender Buchungslauf gewonnen; die eigene Transaktion wird vollständig zurückgerollt und der Aufruf als wiederholbares `BOOKING_IN_PROGRESS` gemeldet. SQLite-Lock-Contention während dieses Claims erhält dieselbe wiederholbare Klassifikation.
- Der frühere Betrag wird genau einmal mit negativem Vorzeichen in den Aggregaten korrigiert. Für Bankpostings wird zusätzlich genau dieser negative Betrag auf den Kontosaldo angewendet; mehrere Deltas desselben Kontos werden zunächst netto zusammengefasst und je Konto nur einmal angewendet.
- Betroffene Wertpapier-Ids werden für die Cache-Invalidierung nach erfolgreichem Commit gesammelt, damit Auswertungen nicht veraltet bleiben, wenn der echte Auszug dasselbe Wertpapier nicht erneut enthält.
- Ein Fehler vor dem Commit verwirft neue Buchungen, Ersetzungsmarker, Betragskorrekturen, Salden und Aggregate gemeinsam. Es kann daher weder ein dauerhaft neutralisierter vorläufiger Posten ohne echte Buchung noch eine echte Buchung mit doppelt fortgeschriebenem vorläufigem Betrag entstehen.

**Umsetzung:** `StatementDraftService.ReversePreliminaryPostingsAsync` und `ClaimPreliminaryPostingForReplacementAsync` für Auswahl, Marker und atomaren Claim; `IPostingAggregateService.ApplyAmountDeltaAsync` für negative Aggregatdeltas; `AccountBalanceDeltaApplier.ApplyAsync` für nettierte, genau-einmalige Saldenmutationen innerhalb der bestehenden Transaktion.

## Klassifikation kann nachbearbeitet werden

**Beschreibung:** Automatische Zuordnungen sind nur Vorschläge und können manuell geändert werden.

**Bedingungen:**
- Entwurfszeile existiert im Benutzerkontext.

**Verhalten:**
- Manuelle Zuordnung überschreibt automatische Klassifikation.
- Änderungen fließen in die nächste Validierung/Buchung ein.

**Umsetzung:** `SetEntryContactAsync`, `AssignSavingsPlanAsync`, `SetEntrySecurityAsync`, `UpdateEntryCoreAsync`.

## Kontaktzuordnung erfolgt nur bei eindeutigem Kandidaten

**Beschreibung:** Die automatische Kontakterkennung darf keine implizite First-Match-Entscheidung mehr treffen. Zunächst werden alle zutreffenden Kontaktkandidaten gesammelt; nur genau ein distinkter Kontakt führt zu einer automatischen Zuordnung.

**Bedingungen:**
- Ausgewertet werden `RecipientName` im Modus `ContactMatchNormalizationMode.Recipient` sowie — nur in der zweiten Phase eines eindeutig erkannten Zahlungsvermittlers — `Subject` im Modus `PaymentSubject`. `BookingDescription` gehört nicht zur Kontakt-/Alias-Suche.
- Namen- und Alias-Treffer werden gemeinsam gesammelt und je Kontakt dedupliziert. Derselbe Kontakt über Name und Alias zählt nur einmal; zwei verschiedene Kontakte erzeugen immer Mehrdeutigkeit.
- Ein leerer oder whitespace-only Suchtext erzeugt keine Namen- oder Alias-Kandidaten. Catch-all-Aliasmuster matchen deshalb keine leeren Empfänger.
- Ein Kontaktname muss im normalisierten Suchtext enthalten sein; Alias-Muster werden als verankerte Wildcard-Muster ausgewertet. Der zweite whitespace-freie Alias-Durchlauf wird nur ausgeführt, wenn der verbatim Durchlauf insgesamt keinen Kandidaten ergeben hat.

**Verhalten:**
- Genau ein Kandidat: bestehende Zuordnungs- und Sonderlogik wird angewendet (Self-/Bank-Kontakte, Kostenneutralität, Zahlungsvermittler).
- Mehrere distinkte Recipient-Kandidaten: keine Zuordnung, keine Kontierung und keine Auswertung des Verwendungszwecks.
- Eindeutiger Zahlungsvermittler im Recipient plus mehreren distinkten Subject-Kandidaten: keine Zuordnung — auch nicht des Vermittlers.
- Eindeutiger Zahlungsvermittler ohne Subject-Treffer: Vermittler wird wie bisher zugeordnet, aber nicht kontiert.
- Mehrdeutigkeit entfernt eine vorhandene nicht manuelle Kontaktzuordnung; ein älteres automatisches First-Match-Ergebnis bleibt dadurch nicht als Scheinzuordnung bestehen.
- Kein Treffer entfernt eine bestehende Zuordnung nicht; sie bleibt mit dem durch den Klassifikationsreset gesetzten Status erhalten.

**Umsetzung:** `ContactMatcher.FindCandidates`/`ResolveAssignment`, `ContactAssignmentMatchKind`, `StatementDraftService.TryAutoAssignContact`.

## Mehrdeutigkeit unterdrückt Known-Contact-Automatik und wird aktuell aufgelöst

**Beschreibung:** Bei Mehrdeutigkeit ist eine manuelle Auswahl erforderlich. Die automatische Kontaktanlage aus dem Known-Contact-Katalog darf diese Entscheidung nicht umgehen. Die Auswahlkandidaten sind eine aktuelle Auflösungshilfe und werden nicht historisiert.

**Bedingungen:**
- Die Entscheidung der automatischen Kontaktprüfung ist `AmbiguousRecipient` oder `AmbiguousPaymentIntermediarySubject`.
- Die Detailkarte wird für eine vorhandene Entwurfszeile geladen.

**Verhalten:**
- `TryAutoCreateKnownContactAsync` wird bei Mehrdeutigkeit nicht ausgeführt.
- `GetEntryContactCandidatesAsync` berechnet die Kandidaten read-only gegen die aktuellen Kontakt- und Alias-Stammdaten. Ohne aktuelle Mehrdeutigkeit ist die Liste leer; fehlende Entries oder ein fehlender Self-Kontakt liefern ebenfalls eine leere Liste.
- Die Kandidaten werden nicht persistiert. Stammdatenänderungen können daher die beim nächsten Laden angebotene Liste verändern.
- Die Kandidatenliste enthält Id und Anzeigename sowie zur Unterscheidung Kontakttyp, Kategorienamen, Beschreibung und Trefferinformationen (`MatchedByName`, `MatchedByAlias`, `MatchedPatterns`). Kategorienamen werden strikt owner-gefiltert aufgelöst.
- Es gibt keine zusätzliche Mehrdeutigkeitsmarkierung in Liste, Ribbon oder Log; der nicht kontierte/offene Status und die Kandidaten im Kontakt-Lookup der Detailkarte sind der vorgesehene Wirkungsort.

**Umsetzung:** `StatementDraftService.GetEntryContactCandidatesAsync`, `ContactCandidateDto`, `StatementDraftEntryDetailDto.ContactCandidates`, `StatementDraftEntryCardViewModel.QueryLookupAsync`.

## Kontakt-Lookup zeigt Kandidaten nur bei leerer Suche

**Beschreibung:** Die Detailkarte nutzt das vorhandene Kontakt-Auswahlfeld als Auflösungsassistenten, ohne die normale Freitextsuche zu verändern.

**Bedingungen:**
- Lookup-Typ ist `Contact`.
- Der Query ist leer oder whitespace-only.
- Das geladene Detail enthält mindestens einen Kontaktkandidaten.

**Verhalten:**
- Unter diesen Bedingungen werden ausschließlich die eintragsspezifischen Kandidaten angeboten — auch dann, wenn bereits ein Kontakt gesetzt ist, weil die Liste zugleich der Korrektur einer Mehrdeutigkeit dient.
- Die Liste wird nicht auf die generische Paging-Größe zugeschnitten; alle Kandidaten bleiben verfügbar und das Overlay ist scrollbar.
- Die Detailzeile kann Kontakttyp, Namenstreffer, Aliastreffer samt Muster, Kategorie und Beschreibung enthalten.
- Sobald Text eingegeben wird oder keine Kandidaten vorhanden sind, greift die bisherige generische Kontaktsuche beziehungsweise alphabetische Kontaktliste.
- Die Kontakt-Neuanlage aus dem Lookup bleibt verfügbar und erzeugt eine manuelle Zuordnung.

**Umsetzung:** `StatementDraftEntryCardViewModel.QueryLookupAsync`/`BuildContactCandidateDetail`, `GenericCardPage.OnLookupFocusAsync`, `ParentAssignmentService.AssignContactToStatementDraftEntryAsync`.

## Manuelle Kontaktzuordnung ist reklassifikationsgeschützt

**Beschreibung:** Eine explizit gewählte Kontaktzuordnung ist maßgeblich und darf durch spätere automatische Klassifizierungen weder ersetzt noch entfernt werden. Die Provenienz wird durch `IsContactManual` persistiert.

**Bedingungen:**
- Die Entwurfszeile trägt einen Kontakt und `IsContactManual = true`.
- Die Zeile ist nicht bereits gebucht. Vorgemerkte Zeilen werden zusätzlich vollständig von der Kontaktverarbeitung ausgenommen.

**Verhalten:**
- Die automatische Namen-/Alias-Suche wird übersprungen; die Fremdbank-/Self-Umlenkung wird nicht erneut angewendet.
- Nach dem statusseitigen Reset wird die Zeile mit dem vorhandenen Kontakt wieder als kontiert geführt.
- `IsCostNeutral` wird nur dann wieder auf `true` gesetzt, wenn der manuell gewählte Kontakt der Self-Kontakt des Besitzers ist; bei jedem anderen manuell gewählten Kontakt bleibt es `false`.
- Ein manueller Kontakt an einer vorgemerkten Zeile bleibt unverändert, der Status geht auf `Announced` zurück; erst die endgültige Zeile wird wieder normal ausgewertet.
- `ClearContact` oder ein bewusstes Zurücksetzen des Eintrags löscht die Provenienz.
- Kontakt-Merges erhalten die Provenienz des ursprünglichen Eintrags; Backup-Restore übernimmt sie aus dem Backup. Altdaten und alte Backups ohne Provenienzangabe gelten als automatisch (`false`).

**Umsetzung:** `StatementDraftEntry.IsContactManual`, `MarkAccounted(contactId, manual)`, `AssignContactWithoutAccounting(contactId, manual)`, `ContactService.MergeAsync`, `SetupImportService`.

## Provenienz hängt vom Mutationspfad ab

**Beschreibung:** Nicht jede technische Kontaktsetzung ist eine manuelle Entscheidung. Die Provenienz wird deshalb je Produktivpfad festgelegt; die Entität verhindert zusätzlich unbeabsichtigtes Überschreiben bei unverändertem Kontakt.

**Bedingungen:**
- `MarkAccounted(contactId, manual)` und `AssignContactWithoutAccounting(contactId, manual)` verwenden dieselbe Regel: explizites `manual: true` setzt immer manuell; bei geänderter Id wird der übergebene Wert übernommen; bei unveränderter Id und `manual: false` bleibt die bisherige Provenienz erhalten.

**Verhalten:**
- `SetEntryContactAsync` markiert jede nicht-leere explizite Setzung als manuell — auch die bewusste erneute Setzung derselben Id.
- `SaveEntryAllAsync` markiert nur eine geänderte nicht-leere Id als manuell; eine unveränderte Id behält ihre bisherige Provenienz. Dadurch friert das bloße Speichern anderer Felder keine Automatikzuordnung ein. Eine korrekte Automatikzuordnung kann bei Bedarf über den Einzelendpunkt oder durch Wechsel auf eine andere und zurück auf die gewünschte Id ausdrücklich bestätigt werden.
- `fm_statement_draft_complete` nutzt `SaveEntryAllAsync`; eine dort gefüllte Kontaktlücke ist damit reklassifikationsfest, unverändert mitgesendete Werte behalten ihre Provenienz. Bereits belegte abweichende Kontaktfelder sind für das Completion-Werkzeug keine Lücke und werden nicht geändert.
- Create-and-assign aus dem Lookup ist manuell; die automatische Pipeline, Known-Contact-Anlage, Storno-Vorbelegungen und Initialisierungsdaten sind automatisch.
- Batch-Statussetzung und Split-Parent-Ausgleich ändern die Kontakt-Id nicht und erhalten die Provenienz automatisch.

**Umsetzung:** `StatementDraftService.SetEntryContactAsync`/`SaveEntryAllAsync`, `ParentAssignmentService`, `FmStatementDraftCompleteTool`, `StatementDraftEntry`-Provenienzregel.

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
- Import desselben Zeitraums als camt.052-Archiv: das `Subject` folgt der camt-eigenen Referenzregel (`FI-UMSATZ-ID`/`AcctSvcrRef`) und weicht von den CSV- und MT940-Werten ab → keine formatübergreifende Duplikatmarkierung; innerhalb des camt-Formats greift die Erkennung wegen der deterministischen Regel.

**Umsetzung:** `Sparkasse_CSV_StatementFileParser` (unveränderte `Verwendungszweck`-Übernahme in `Subject`), `SparkasseMt940Format.ParseTag86` (unveränderte `?20`-Konkatenation), `SparkasseCamtFormat` (camt-`Subject`-Regel), `StatementDraftService.ClassifyInternalAsync` (Duplikatkriterium `BookingDate` + `Subject` + `Amount`).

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

## camt.052-Archive liefern nur gebuchte Umsätze

**Beschreibung:** Beim Import des camt.052-ZIP-Archivs der Sparkasse werden ausschließlich Einträge (`Ntry`) mit dem Status `BOOK` übernommen; Einträge mit anderem Status (z. B. `PDNG`) werden übersprungen.

**Bedingungen:**
- Die Datei wurde als camt.052-Archiv erkannt: ZIP-Container innerhalb der Schutzlimits, in dem mindestens ein Eintrag die camt-Dokumentsignatur erfüllt (`Document`-Wurzel in einem `camt.052.001.*`-Namespace mit `BkToCstmrAcctRpt`-Kind).
- Der Status liegt als `<Sts>BOOK</Sts>` (Namespace-Version 2) oder `<Sts><Cd>BOOK</Cd></Sts>` (Version 8) vor; der Vergleich ist unabhängig von der Groß-/Kleinschreibung.

**Verhalten:**
- Status `BOOK`: Der Eintrag wird als Entwurfszeile übernommen.
- Sonst: Der Eintrag wird übersprungen, bevor seine Feldinhalte ausgewertet werden.
- Enthält das gesamte Archiv keinen gebuchten Eintrag, wird kein Entwurf erzeugt — die Datei gilt als nicht importierbar.
- Ein gebuchter Eintrag mit fehlendem oder unparsebarem `BookgDt`, `Amt` oder `CdtDbtInd` verwirft das gesamte Archiv.

**Umsetzung:** `SparkasseCamtFormat.IsBookedEntry`/`TryParseReport` und `Sparkasse_Camt_StatementFileParser`.

## camt.052-Archiv erzeugt einen Entwurf je Konto

**Beschreibung:** Das camt.052-Archiv ist die Verarbeitungseinheit: alle XML-Einträge werden gemeinsam gelesen und nach der Konto-Kennung ihrer Reports gruppiert; je enthaltenem Konto entsteht ein eigener Entwurf.

**Bedingungen:**
- Gruppierungsschlüssel ist `Rpt/Acct/Id/IBAN`; ein fehlender oder leerer `IBAN`-Wert fällt auf `Rpt/Acct/Id/Othr/Id` zurück.
- Ein Report ganz ohne `Acct/Id` ist eine Strukturverletzung und verwirft das gesamte Archiv.

**Verhalten:**
- Je Konto entsteht ein `StatementParseResult` in Reihenfolge des ersten Auftretens; die Einträge werden je Entwurf fortlaufend ab 1 nummeriert.
- `Header.IBAN` trägt die Konto-IBAN; beim `Othr/Id`-Fallback bleibt sie leer und der Zuordnungsdialog greift. `AccountNumber` erhält den Gruppierungsschlüssel, `BankCode` bleibt leer (camt.052 führt keine Bankleitzahl).
- `Bal`-Salden-Elemente erzeugen keine Einträge; ihr frühestes bzw. spätestes Datum liefert `PeriodStart`/`PeriodEnd` des Entwurfs.
- Archiveinträge ohne camt-Signatur (fremdes XML) werden toleriert und übersprungen.

**Umsetzung:** `Sparkasse_Camt_StatementFileParser.ParseInternal`/`BuildResults` (Kontogruppen), `SparkasseCamtFormat.TryParseReport` (Konto-Fallback `IBAN` → `Othr/Id`).

## camt-Subject stammt aus FI-UMSATZ-ID oder AcctSvcrRef

**Beschreibung:** Der `Subject`-Wert einer camt-Entwurfszeile folgt einer festen Referenzregel und ist damit deterministisch; eine Bytegleichheit mit den `Subject`-Werten der CSV- und MT940-Exporte existiert nicht.

**Bedingungen:**
- Der Eintrag ist ein gebuchter Umsatz (`Sts` = `BOOK`).

**Verhalten:**
- Das erste `Refs/Prtry` mit `Tp` = `FI-UMSATZ-ID` liefert seinen `Ref`-Wert als `Subject`.
- Fehlt eine solche Referenz, wird `AcctSvcrRef` unverändert übernommen — einschließlich des Literals `NONREF`.
- Fehlt auch `AcctSvcrRef`, bleibt `Subject` leer.
- Da das camt-Format kein `MREF`-Token führt, greift die Duplikaterkennung nur formatintern: Ein erneuter Import desselben camt-Archivs markiert die Zeilen als `AlreadyBooked`; derselbe Zeitraum als CSV- oder MT940-Export erzeugt abweichende `Subject`-Werte und damit neue Zeilen.

**Umsetzung:** `SparkasseCamtFormat.TryParseReport`/`TryParseNtry` (`FiUmsatzIdType`, `AcctSvcrRef`-Fallback), `StatementDraftService.ClassifyInternalAsync` (Duplikatkriterium `BookingDate` + `Subject` + `Amount`).

## camt.052-Archive unterliegen Schutzlimits beim Entpacken

**Beschreibung:** Beim Laden eines camt.052-Archivs werden Sicherheitsgrenzen erzwungen, bevor der erste Eintrag entpackt wird; ein Archiv, das eine Grenze verletzt oder beschädigt ist, gilt als nicht erkannt — nicht als Fehler.

**Bedingungen:**
- Maximal 10 MB komprimierte Archivgröße, höchstens 400 Einträge, je Eintrag maximal 10 MB unkomprimiert, insgesamt höchstens 50 MB unkomprimiert und ein Kompressionsverhältnis bis 25 je Eintrag.
- Eintragsnamen müssen flache `*.xml`-Dateinamen sein; Traversal-Segmente, Verzeichniseinträge und verschachtelte Archive werden abgewiesen.

**Verhalten:**
- Die Metadaten aller Einträge werden vor dem Entpacken validiert; jede Verletzung bricht die Erkennung ab.
- Einträge werden mit begrenzter Kopie entpackt; ein Abweichen des tatsächlichen vom deklarierten Volumen verwirft das Archiv.
- Grenzverletzungen und beschädigte Archive liefern „nicht erkannt" (`Load` = `false`), niemals eine Exception.
- Das XML-Parsing läuft unter gehärteten Leseeinstellungen (DTDs verboten, Resolver deaktiviert) und ist gegen XXE- und Entity-Expansion-Angriffe abgesichert.

**Umsetzung:** `Sparkasse_Camt_StatementFile.Load`, `SparkasseCamtFormat.HasZipSignature`/`TryExtractEntries`/`SafeXmlReaderSettings`.
## Aufteilung (Split) einer Entwurfszeile

**Beschreibung:** Eine Entwurfszeile (Eltern-Zeile) kann über `SplitDraftId` auf einen anderen Entwurf (Kind- bzw. Split-Entwurf) verweisen, der dann nicht eigenständig, sondern indirekt über diese Eltern-Zeile mitgebucht wird — typischer Fall: die Kreditkartenabrechnung als Split der Abbuchungszeile auf dem Girokonto.

**Bedingungen:**
- Die Eltern-Zeile trägt einen Kontakt (`ContactId`), der als Zahlungsvermittler gekennzeichnet ist (`Contact.IsPaymentIntermediary`); ohne Kontakt bzw. ohne Zahlungsvermittler-Merkmal steht die Zuordnung nicht zur Verfügung.
- Stammen Eltern- und Kind-Entwurf beide aus demselben Upload (beide tragen dieselbe `UploadGroupId`), wird die Zuordnung abgelehnt — ein Entwurf kann nicht seine eigene Upload-Gruppe als Split referenzieren; Entwürfe ohne Upload-Gruppe (`UploadGroupId = null`) sind als Split zulässig.
- Der Kind-Entwurf darf noch nicht als Split verlinkt sein (einmalige Verknüpfbarkeit).
- `GetAssignmentCandidatesAsync` liefert offene eigene Entwürfe ohne Konto oder mit einem eigenen `CreditCard`-Konto, ohne Selbstbezug und ohne stillen 200er-Cap. Bereits als Split verknüpfte Entwürfe (auf die ein `SplitDraftId`-Verweis zeigt) werden aus der Kandidatenliste ausgefiltert; der bestehende In-use-Guard bleibt beim Zuordnen zusätzlich wirksam. `SetEntrySplitDraftAsync` prüft Selbstbezug und Kontotyp vor der Mutation erneut — Kontotyp sowohl des gewählten Entwurfs als auch aller Entwürfe seiner Upload-Gruppe. Andere oder nicht auf den Besitzer auflösbare Konten sind unzulässig.

**Verhalten:**
- Die Validierung meldet `SPLIT_CYCLE_DETECTED` bei zyklischen `SplitDraftId`-Verweisen und `SPLIT_DRAFT_HAS_ACCOUNT`, wenn in der Split-Gruppe des Kind-Entwurfs — alle Entwürfe mit gleicher `UploadGroupId` im Status `Draft` sowie der referenzierte Kind-Entwurf selbst; hat der Kind-Entwurf keine Upload-Gruppe (`UploadGroupId = null`), besteht die Split-Gruppe nur aus ihm selbst — ein Entwurf ein Nicht-`CreditCard`-Konto trägt (`CreditCard`-Zuordnungen sind ausdrücklich erlaubt).
- Die Kontotypprüfung traversiert auch verarbeitete verschachtelte Split-Verweise und Upload-Gruppen, unabhängig vom Zahlungsvermittler-Merkmal. Historisch ungültige Zuordnungen erzeugen vor der Buchung einen Fehler, den `forceWarnings` nicht übergeht. Fehlende oder fremde Kind-Entwürfe ergeben `SPLIT_DRAFT_NOT_FOUND`.
- `SPLIT_AMOUNT_MISMATCH` wird gemeldet, wenn die Summe der Zeilen dieser Split-Gruppe — ohne Zeilen im Status `AlreadyBooked` — nicht dem Betrag der Eltern-Zeile entspricht; umgekehrt meldet `INTERMEDIARY_NO_SPLIT` eine Eltern-Zeile mit Zahlungsvermittler-Kontakt, aber ohne `SplitDraftId`.
- Auf der Zeilenkarte zeigen die Felder „Zugeordneter Betrag" (`SplitSum`) und „Differenz" den Abgleich der Split-Gruppensumme zum Eltern-Betrag; die Anzeige summiert dabei alle Zeilen aller Entwürfe der Split-Gruppe (bei `UploadGroupId = null` nur die des Kind-Entwurfs) ohne Statusfilter und kann daher bei teilweise gebuchten Gruppen von der Validierungssumme abweichen.
- Beim Buchen des Eltern-Entwurfs verbucht `BookSplitDraftGroupAsync` die Split-Gruppe des Kind-Entwurfs (alle Entwürfe mit gleicher `UploadGroupId` im Status `Draft` sowie der referenzierte Kind-Entwurf; bei `UploadGroupId = null` nur der Kind-Entwurf selbst) auf das Konto des Eltern-Entwurfs: Der Bankposten der Eltern-Zeile erhält Betrag `0`, die Buchungen der Kind-Zeilen verweisen auf die Eltern-Posten.
- Die Zuordnung wird per Ribbon-Aktion „Aufteilungsaufzug zuordnen" im `AssignStatementOverlay` gesetzt und über „Kontoauszugzuordnung entfernen" wieder aufgelöst (`ClearSplitDraft`).

**Umsetzung:** `StatementDraftService.SetEntrySplitDraftAsync`/`ValidateCoreAsync`/`BookSplitDraftGroupAsync`/`GetSplitGroupSumAsync`, `StatementDraftEntry.AssignSplitDraft`/`ClearSplitDraft`, `AssignStatementOverlay`, REST `POST …/entries/{entryId}/split`; MCP-Spiegelung (`MCP_SPLIT_UNRESOLVED`, `MCP_SPLIT_SUM_MISMATCH`) siehe [MCP-Server](../mcp-server/business-rules.md).

## Kreditkarten-Abrechnungen buchen nur indirekt

**Beschreibung:** Auszugsentwürfe eines Kontos vom Typ `CreditCard` (Kreditkarten-Abrechnungskonto) sind niemals eigenständig buch- oder committbar — sie werden ausschließlich indirekt als Split einer Eltern-Auszugszeile gebucht.

**Bedingungen:**
- `DetectedAccountId` des Entwurfs verweist auf ein Konto vom Typ `CreditCard`.

**Verhalten:**
- Solange keine Entwurfszeile den Entwurf über `SplitDraftId` referenziert, meldet die Validierung `CARD_REQUIRES_PARENT`.
- `CommitAsync` wirft für `CreditCard`-Zielkonten eine `InvalidOperationException`; die direkte Buchung des Split-Kind-Entwurfs lehnt `BookCoreAsync` ab.
- `SetAccountAsync` erlaubt auf einem bereits als Split-Kind verlinkten Entwurf nachträglich nur noch `CreditCard`-Konten — die Zuordnung eines anderen Kontotyps wird abgelehnt.
- Gebucht wird stets über die Eltern-Zeile: Die Buchungen der Kartenabrechnung landen auf dem Konto des Eltern-Entwurfs (siehe Regel „Aufteilung (Split) einer Entwurfszeile").

**Umsetzung:** `StatementDraftService` (`ValidateCoreAsync`, `CommitAsync`, `BookCoreAsync`, `SetAccountAsync`); API-/MCP-Mapping `Err_StatementDraft_CardRequiresParent`, Details siehe [MCP-Server — Business Rules](../mcp-server/business-rules.md).
