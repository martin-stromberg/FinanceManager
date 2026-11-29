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

## Aufteilung (Split) einer Entwurfszeile

**Beschreibung:** Eine Entwurfszeile (Eltern-Zeile) kann über `SplitDraftId` auf einen anderen Entwurf (Kind- bzw. Split-Entwurf) verweisen, der dann nicht eigenständig, sondern indirekt über diese Eltern-Zeile mitgebucht wird — typischer Fall: die Kreditkartenabrechnung als Split der Abbuchungszeile auf dem Girokonto.

**Bedingungen:**
- Die Eltern-Zeile trägt einen Kontakt (`ContactId`), der als Zahlungsvermittler gekennzeichnet ist (`Contact.IsPaymentIntermediary`); ohne Kontakt bzw. ohne Zahlungsvermittler-Merkmal steht die Zuordnung nicht zur Verfügung.
- Stammen Eltern- und Kind-Entwurf beide aus demselben Upload (beide tragen dieselbe `UploadGroupId`), wird die Zuordnung abgelehnt — ein Entwurf kann nicht seine eigene Upload-Gruppe als Split referenzieren; Entwürfe ohne Upload-Gruppe (`UploadGroupId = null`) sind als Split zulässig.
- Der Kind-Entwurf darf noch nicht als Split verlinkt sein (einmalige Verknüpfbarkeit).
- Serverseitig muss `DetectedAccountId` des Kind-Entwurfs `null` oder ein `CreditCard`-Konto sein (`SetEntrySplitDraftAsync`); das Auswahl-Overlay bietet dem Anwender davon nur offene Entwürfe ohne Kontozuordnung (`DetectedAccountId == null`) als Kandidaten an.

**Verhalten:**
- Die Validierung meldet `SPLIT_CYCLE_DETECTED` bei zyklischen `SplitDraftId`-Verweisen und `SPLIT_DRAFT_HAS_ACCOUNT`, wenn in der Split-Gruppe des Kind-Entwurfs — alle Entwürfe mit gleicher `UploadGroupId` im Status `Draft` sowie der referenzierte Kind-Entwurf selbst; hat der Kind-Entwurf keine Upload-Gruppe (`UploadGroupId = null`), besteht die Split-Gruppe nur aus ihm selbst — ein Entwurf ein Nicht-`CreditCard`-Konto trägt (`CreditCard`-Zuordnungen sind ausdrücklich erlaubt).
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
