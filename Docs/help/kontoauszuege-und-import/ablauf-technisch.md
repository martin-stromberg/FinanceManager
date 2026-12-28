← [Zurück zur Übersicht](index.md)

# Kontoauszüge und Import — Technischer Ablauf

## Übersicht

Der Import besteht aus Upload, Draft-Erstellung, Klassifikation, Validierung und Buchung. Die Orchestrierung erfolgt über `StatementDraftsController` und `StatementDraftService`.

## Ablauf

### 1. Upload und Draft-Erstellung

Datei-Upload wird angenommen und in Entwürfe überführt.

Beteiligte Komponenten:
- `StatementDraftsController.Upload` / `StatementDraftsController.MassImport`
- `StatementDraftService.CreateEmptyDraftAsync`
- `StatementDraftService.AddEntryAsync`

#### Formaterkennung

`IStatementFileFactory` erkennt den Dateityp, anschließend versuchen die registrierten `IStatementFileParser` der Reihe nach, die Datei zu lesen — die Parser der Bankformate arbeiten dabei überwiegend positionsbasiert über XML-Templates. Für den ING-CSV-Export existieren in `ING_CSV_StatementFileParser._Templates` zwei Templates:

- Altes Layout (9 Spalten): `Buchung;Valuta;Auftraggeber/Empfänger;Buchungstext;Verwendungszweck;Saldo;Währung;Betrag;Währung`
- Neues Layout (10 Spalten, ab ca. September 2026): zusätzliche Spalte `Referenz` zwischen `Verwendungszweck` und `Saldo`; die Spalte wird verworfen (`variable=''`).

Die Templates werden sequenziell versucht; ein Formatfehler (z. B. `FormatException` beim `Betrag`) verwirft das Template und das nächste wird probiert. Gelingt kein Template, gilt die Datei im Massenimport als `Unknown` und erscheint im Review-Dialog mit lokalisierter Meldung `MassImport_Validation_UnknownFileType`.

Zusätzlich werden die Umsatz-CSV-Exporte der Sparkasse unterstützt. `Sparkasse_Csv_StatementFile` (Ableitung von `TextStatementFile`, dessen Encoding-Erkennung wiederverwendet wird: BOM-basiert UTF-8/UTF-16, danach striktes UTF-8, schließlich die erste verlustfrei lesbare Legacy-Codepage, etwa Windows-1252 — die BOM-Prüfung läuft vor der NUL-Byte-Binärablehnung, sodass UTF-16-Dateien mit BOM erkannt werden) erkennt die Dateien an ihrer Header-Signatur: Die erste nicht-leere Zeile muss eine vollständig quotierte `;`-CSV-Zeile sein und den gemeinsamen Pflichtkern aller drei belegten Varianten enthalten (`Auftragskonto`, `Buchungstag`, `Valutadatum`, `Buchungstext`, `Verwendungszweck`, `Beguenstigter/Zahlungspflichtiger`, `Betrag`, `Waehrung`, `Info`). Die drei Varianten — der vollständige Export mit abschließender Spalte `Kategorie`, der camt.052-CSV-Export ohne `Kategorie` und der reduzierte MT940-CSV-Export mit den Gegenkonto-Spalten `Kontonummer`/`BLZ` — unterscheiden sich in Anzahl und Namen der Zusatzspalten; die Erkennung ist daher instituts- und positionsunabhängig.

`Sparkasse_CSV_StatementFileParser` (Ableitung von `BaseStatementFileParser`, nicht templatebasiert) ordnet die Spalten ausschließlich über die Headernamen zu (`SparkasseCsvFormat.TryGetHeaderIndexMap`). Er verarbeitet nur Zeilen mit `Info` = `Umsatz gebucht` — der Statusfilter greift vor der Auswertung der Feldinhalte, jedoch erst nach der strukturellen Prüfung der Zeile (vollständiges Quoting, Feldzahl gleich der Headerzahl) —, parst `Buchungstag`/`Valutadatum` im strengen Format `TT.MM.JJ` mit fester Pivotregel (Jahre 00–49 → 20xx, 50–99 → 19xx; ein leeres `Valutadatum` fällt auf das `Buchungstag` zurück), liest `Betrag` mit deutscher Dezimalkomma-Konvention inkl. Vorzeichen und übernimmt den `Verwendungszweck` unverändert als `Subject` (beim MT940-Export der `MREF+…`-Token, damit die Duplikaterkennung deterministisch bleibt). Die Zeilen werden nach `Auftragskonto` gruppiert; je Konto entsteht ein `StatementParseResult`, dessen `Header.IBAN`/`AccountNumber` aus dem `Auftragskonto`-Wert befüllt wird — darüber greift die bestehende Kontozuordnung. Beschädigte Dateien (abweichende Feldzahl, nicht parsebares Pflichtfeld) liefern `null` für die gesamte Datei. Im Massenimport wird der Bankname „Sparkasse" aus dem Klassennamen des Dateityps abgeleitet (`MassImportOrchestrator.ResolveStatementService`). Der Parser ist zudem in der internen Fallback-Parserliste des `StatementDraftService` eingetragen, die greift, wenn keine `IStatementFileParser`-Instanzen injiziert wurden.

Schließlich wird die MT940-Textdatei der Sparkasse (`.TXT`-Datei im SWIFT-Tag-Format) unterstützt. `Sparkasse_MT940_StatementFile` (Ableitung von `TextStatementFile`, dessen Encoding-Erkennung wiederverwendet wird) erkennt die Dateien an ihrer Tag-Signatur (`SparkasseMt940Format.HasMt940Signature`): Die erste nicht-leere Zeile muss ein `:20:`-Tag sein, und der erste Block — alles bis zum ersten Blockende-`-` bzw. zum Dateiende — muss ein `:25:`- und ein `:60F:`- oder `:60M:`-Tag enthalten. Die Erkennung ist rein strukturell und damit instituts-, BIC- und bankleitzahlunabhängig; führende Leerzeilen, ein als `U+FEFF` dekodierter BOM-Rest auf der ersten Zeile und ein abschließendes `-` ohne Zeilenumbruch werden toleriert.

`Sparkasse_MT940_StatementFileParser` (Ableitung von `BaseStatementFileParser`) aggregiert die physischen Zeilen zunächst zu logischen Tags (`AggregateBlocks`): Nicht-Tag-Zeilen werden trennzeichenlos an den laufenden Tag-Inhalt angehängt, sodass auch mitten im Token umgebrochene `:86:`-Unterfelder exakt rekonstruiert werden; Inhalt außerhalb eines Tags verwirft die gesamte Datei. Aus den `:61:`-Sätzen (`SparkasseMt940Format.TryParseStatementLine61`) entstehen nur gebuchte Umsätze — `C`/`D` liefern das Vorzeichen, die Reversal-Marken `RC`/`RD` kehren es um, `EC`/`ED`-Marken (vorgemerkte Umsätze) und Transaktionscodes ohne `N`-Präfix werden übersprungen. Valuta- und Buchungsdatum folgen dem `YYMMDD`-Format mit derselben Pivotregel wie die CSV-Exporte (Jahre 00–49 → 20xx, 50–99 → 19xx); das optionale `MMDD`-Buchungsdatum erhält das Jahr des Valutadatums bzw. bei Monatswechsel über die Jahresgrenze das Vorjahr. Ein zum `:61:` gehörender `:86:`-Tag (`ParseTag86`) liefert `Subject` (`?20`–`?29` unverändert aneinandergehängt — bytegleich zum CSV-`Verwendungszweck`, Voraussetzung der formatübergreifenden Duplikaterkennung), `PostingDescription` (`?00`/`?34`) und `Counterparty` (`?32`/`?33`); ein `:86:` ohne vorhergehendes `:61:` wird ignoriert. Salden- und Metatags (`:20:`/`:28C:`/`:60F:`/`:60M:`/`:62F:`/`:62M:`/`:64:`/`:65:`) erzeugen keine Einträge; `:60:`- und `:62:`-Tags liefern tolerant Währung und Zeitraum. Alle Tagesblöcke einer Datei werden zu einem einzigen `StatementParseResult` zusammengeführt — ein Upload ergibt einen Entwurf mit fortlaufender `EntryNumber` in Dateireihenfolge. `Header.IBAN` wird aus der ersten `:25:`-Kontokennung übernommen oder per mod-97-Verfahren aus `BLZ/Kontonummer` abgeleitet (`TryDeriveGermanIban`); schlägt die Ableitung fehl, bleibt die IBAN leer und der Kontoname-Fallback bzw. der Zuordnungsdialog greift. Abweichende `:25:`-Werte späterer Blöcke werden als Warnung protokolliert — es gilt die erste Kennung. Strukturverletzungen und ein beschädigter `:61:`-Satz liefern `null` für die gesamte Datei; der Parser ist ebenfalls in der internen Fallback-Parserliste des `StatementDraftService` eingetragen.

Als weiteres Format wird das camt.052-Archiv der Sparkasse unterstützt — ein ZIP-Container, der je Buchungstag ein ISO-20022-XML-Dokument trägt, belegt in den Namespaces `camt.052.001.02` und `camt.052.001.08`. `Sparkasse_Camt_StatementFile` (Ableitung von `BaseStatementFile` nach dem Binärmuster von `PdfStatementFile` — die NUL-Byte-Heuristik von `TextStatementFile` würde jeden ZIP-Container ablehnen) erkennt die Datei an der `PK`-Signatur, den Archiv-Schutzlimits und mindestens einem Eintrag mit der camt-Dokumentsignatur (`SparkasseCamtFormat.IsCamtDocument`): `Document`-Wurzel in einem `camt.052.001.*`-Namespace mit `BkToCstmrAcctRpt`-Kind — die Erkennung ist rein strukturell und damit instituts-, BIC- und bankleitzahlunabhängig. Die Schutzlimits werden in `Load` erzwungen (`SparkasseCamtFormat.TryExtractEntries`): maximal 10 MB komprimiert, höchstens 400 Einträge, je Eintrag maximal 10 MB unkomprimiert, insgesamt höchstens 50 MB und ein Kompressionsverhältnis bis 25 je Eintrag; zulässig sind ausschließlich flache `*.xml`-Eintragsnamen (Traversal-Segmente, Verzeichniseinträge und verschachtelte Archive werden abgewiesen). Die Metadaten aller Einträge werden vor dem ersten Entpacken validiert; jede Limit-Verletzung und jedes beschädigte Archiv liefert `false` („nicht erkannt"), niemals eine Exception. Die extrahierten Einträge stehen dem Parser über den typisierten `XmlEntries`-Kanal als Bytes bereit, damit `XmlReader` BOM und `encoding`-Deklaration je Dokument auswerten kann; `ReadContent` liefert ergänzend einen XML-Text je Eintrag. Im Massenimport wird der Bankname „Sparkasse" wie bei den übrigen Formaten aus dem Klassennamen abgeleitet.

`Sparkasse_Camt_StatementFileParser` (Ableitung von `BaseStatementFileParser`) parst jeden Archiveintrag als XML unter den gehärteten `SparkasseCamtFormat.SafeXmlReaderSettings` (DTDs verboten, Resolver deaktiviert — Schutz gegen XXE- und Entity-Expansion-Angriffe); Einträge ohne camt-Dokumentsignatur werden übersprungen, da die Erkennung nur mindestens ein camt-Dokument fordert. Die Feldauswertung arbeitet localname-basiert (`Child`/`Children`) und deckt damit beide belegten Namespace-Versionen einschließlich ihrer Strukturabweichungen (etwa `<Sts>BOOK</Sts>` in Version 2 gegenüber `<Sts><Cd>BOOK</Cd></Sts>` in Version 8) mit einem Codepfad ab. Aus den `Ntry`-Elementen entstehen nur gebuchte Umsätze (`Sts` = `BOOK`); Einträge mit anderem Status werden übersprungen. Die Reports werden nach `Acct/Id/IBAN` gruppiert — ein fehlender oder leerer `IBAN`-Wert fällt auf `Acct/Id/Othr/Id` zurück —, sodass ein hochgeladenes Archiv je Konto ein `StatementParseResult` in Reihenfolge des ersten Auftretens ergibt, mit je Entwurf fortlaufender `EntryNumber` ab 1. `Subject` folgt einer deterministischen Referenzregel: das erste `Refs/Prtry` mit `Tp` = `FI-UMSATZ-ID` liefert seinen `Ref`-Wert, sonst wird `AcctSvcrRef` unverändert übernommen (inklusive des Literals `NONREF`), sonst bleibt `Subject` leer — eine Bytegleichheit mit den `Subject`-Werten der CSV- und MT940-Exporte existiert nicht, die Duplikaterkennung greift daher nur formatintern. `Bal`-Salden-Elemente erzeugen keine Einträge und liefern lediglich `PeriodStart`/`PeriodEnd` (frühestes bzw. spätestes Salden-Datum je Konto). Der Header trägt die Konto-IBAN (beim `Othr/Id`-Fallback leer — der Zuordnungsdialog greift), den Gruppierungsschlüssel als `AccountNumber` und keine Bankleitzahl (camt.052 führt keine BLZ). Strukturverletzungen — ein Report ohne `Acct/Id` oder ein gebuchter Eintrag mit fehlendem bzw. unparsebarem `BookgDt`, `Amt` oder `CdtDbtInd` — liefern `null` für das gesamte Archiv; ein Archiv ohne gebuchte Umsätze erzeugt keinen Entwurf. Der Parser ist ebenfalls in der internen Fallback-Parserliste des `StatementDraftService` eingetragen.

### 2. Klassifikation und Zuordnung

Entwurfszeilen werden automatisiert oder manuell ergänzt.

Beteiligte Komponenten:
- `StatementDraftService.ClassifyAsync`
- `StatementDraftService.SetEntryContactAsync`
- `StatementDraftService.AssignSavingsPlanAsync`
- `StatementDraftService.SetEntrySecurityAsync`

#### Kontaktzuordnung mit Eindeutigkeitsprüfung

Die Kontaktzuordnung nutzt den zentralen, zustandslosen `ContactMatcher`. Pipeline, Detail-API und MCP-Werkzeuge rufen dieselbe Implementierung auf; es existiert keine abweichende Matching-Replik mehr.

1. `StatementDraftService.ClassifyInternalAsync` lädt Kontakte und `AliasName`-Muster strikt owner-gefiltert. Für jede nicht bereits gebuchte Entwurfszeile wird zunächst `StatementDraftEntry.ResetOpen()` ausgeführt; Duplikate werden wie bisher über `MarkAlreadyBooked()` ausgenommen. Vorgemerkte Zeilen (`IsAnnounced`) werden vor jeder Kontaktverarbeitung übersprungen und behalten Kontakt sowie Provenienz unverändert.
2. `ContactMatcher.FindCandidates` normalisiert den jeweiligen Suchtext nach `ContactMatchNormalizationMode`: `Recipient` = `ToLowerInvariant().TrimEnd()` plus Umlautumschreibung, `PaymentSubject` = nur `ToLowerInvariant().TrimEnd()` (bewusst beibehaltene historische Asymmetrie). Ein leerer oder whitespace-only Suchtext erzeugt keine Kandidaten.
3. Im ersten Matching-Durchlauf werden Namenstreffer (`Contains` des umlaut-normalisierten Kontaktnamens, `OrdinalIgnoreCase`) und vollverankerte Alias-Wildcard-Treffer (`*` → `.*`, `?` → `.`, `RegexOptions.IgnoreCase`) gemeinsam gesammelt und je Kontakt dedupliziert. Nur wenn dieser Durchlauf keinen einzigen Kandidaten ergibt, folgt ein zweiter Alias-Durchlauf gegen die whitespace-freie Variante des Suchtexts. Dadurch konkurriert ein rein whitespace-freier Treffer nicht mit einem verbatim Treffer eines anderen Kontakts. Leere Namen und leere Muster werden ignoriert; die Ergebnisliste ist alphabetisch nach Name und stabil nach Id sortiert.
4. `ContactMatcher.ResolveAssignment` bildet daraus eine reine `ContactAssignmentDecision`. Mehrere distinkte Recipient-Kandidaten ergeben `AmbiguousRecipient`; bei einem eindeutig erkannten Zahlungsvermittler werden Subject-Kandidaten geprüft, und mehrere distinkte Subject-Kandidaten ergeben `AmbiguousPaymentIntermediarySubject`. Mehrdeutigkeit liefert niemals eine automatische `ContactId`. Die Sonderregeln bleiben erhalten: leerer Empfänger mit Bankkontakt → `EmptyRecipientBankFallback`, eindeutige Fremdbank → kostenneutrale Umlenkung auf den Self-Kontakt, eindeutiger Zahlungsvermittler ohne Subject-Treffer → Zuordnung ohne Kontierung (`AssignWithoutAccounting`), eindeutiger Subject-Endkontakt → Kontierung beziehungsweise bei erneutem Intermediary Zuordnung ohne Kontierung.
5. `TryAutoAssignContact` mutiert erst nach dieser Entscheidung. Bei `AmbiguousRecipient` oder `AmbiguousPaymentIntermediarySubject` entfernt `ClearContact()` eine vorhandene nicht manuelle Zuordnung, sodass alte First-Match-Ergebnisse nicht weiterbestehen; der Status folgt dem vorherigen Reset und bleibt `Open`. Bei `None` bleibt eine vorhandene nicht manuelle Zuordnung unverändert erhalten. Bei eindeutiger Entscheidung ruft die Pipeline `MarkAccounted(contactId, manual: false)` oder `AssignContactWithoutAccounting(contactId, manual: false)` und setzt `IsCostNeutral` entsprechend der Entscheidung.
6. Erkannte Mehrdeutigkeit unterdrückt `TryAutoCreateKnownContactAsync`; die automatische Known-Contact-Erzeugung darf die manuelle Eindeutigkeitsentscheidung nicht erneut automatisieren.
7. Ein manuell geschützter Kontakt (`IsContactManual && ContactId.HasValue`) umgeht die automatische Suche vollständig. Die Pipeline markiert die Zeile mit dem vorhandenen Kontakt erneut als kontiert, wendet keine Fremdbank-/Self-Umlenkung an und stellt `IsCostNeutral` nach dem vorherigen `ResetOpen()` nur dann wieder her, wenn der manuell gewählte Kontakt der Self-Kontakt des Besitzers ist.

```mermaid
flowchart TD
    A[Entwurfszeile klassifizieren] --> B{Bereits gebucht oder vorgemerkt?}
    B -- Ja --> Z[Keine Kontaktmutation]
    B -- Nein --> C{Manueller Kontakt geschuetzt?}
    C -- Ja --> D[Bestehenden Kontakt erneut kontieren]
    C -- Nein --> E[ContactMatcher.ResolveAssignment]
    E --> F{Entscheidung}
    F -- Eindeutig --> G[Kontakt zuordnen bzw. kontieren]
    F -- Mehrdeutig --> H[Nicht manuelle Zuordnung entfernen; Entry offen]
    F -- Kein Treffer --> I[Bestehende automatische Zuordnung belassen]
    H --> J[Kein Known-Contact-Auto-Create]
```

Beteiligte Komponenten:
- `ContactMatcher` (`FindCandidates`, `NormalizeSearchText`, `ResolveAssignment`)
- `ContactMatchSource`, `ContactMatchCandidate`, `ContactAssignmentDecision`, `ContactAssignmentMatchKind`, `ContactMatchNormalizationMode`
- `StatementDraftService.Classification` (`ClassifyInternalAsync`, `TryAutoAssignContact`, `TryAutoCreateKnownContactAsync`)
- `StatementDraftEntry` (`MarkAccounted`, `AssignContactWithoutAccounting`, `ClearContact`, `ResetOpen`, `IsContactManual`)

#### Provenienz manueller Kontaktzuordnungen

`StatementDraftEntry.IsContactManual` speichert, ob die aktuelle Kontaktzuordnung explizit durch einen Benutzerauftrag entstanden ist. Die Entitätsmethoden `MarkAccounted(contactId, manual)` und `AssignContactWithoutAccounting(contactId, manual)` folgen einer gemeinsamen Regel: Explizites `manual: true` setzt das Flag immer; bei geänderter Kontakt-Id wird der übergebene Wert übernommen; bei unveränderter Kontakt-Id und `manual: false` bleibt die bisherige Provenienz erhalten. `ClearContact()` löscht Kontakt und Provenienz.

Die verbindlichen Produktivpfade sind:

- `SetEntryContactAsync`: Jede nicht-leere explizite Kontaktsetzung gilt als manuell (`manual: true`), auch bei unveränderter Id; Leeren löscht die Provenienz.
- `SaveEntryAllAsync`: Eine geänderte nicht-leere Kontakt-Id gilt als manuell; eine unveränderte Id behält ihre bisherige Provenienz, weil der atomare Speicherpfad nicht erkennen kann, ob derselbe Wert bewusst bestätigt oder nur mitgesendet wurde. Der MCP-Schreibpfad `fm_statement_draft_complete` nutzt dieselbe Methode; eine dort gefüllte Kontaktlücke wird daher reklassifikationsfest.
- `ParentAssignmentService.AssignContactToStatementDraftEntryAsync` (create-and-assign aus dem Lookup): Die neue Zuordnung gilt als manuell; der idempotente No-op bei bereits gleicher Id verändert nichts.
- `ContactService.MergeAsync`: Der Merge überträgt die Kontakt-Id auf den Zielkontakt, liest `IsContactManual` vorher und erhält damit die ursprüngliche Provenienz.
- Automatische Pipeline, Known-Contact-Auto-Create, Storno-Vorbelegungen und Demo-/Initialisierungsdaten gelten als automatisch (`manual: false`).
- Batch-Statussetzung und Split-Parent-Ausgleich verwenden unveränderte Kontakt-Ids und erhalten die Provenienz über die Entitätsregel.
- `SetupImportService` übernimmt `IsContactManual` aus dem Backup; alte Backups ohne das Feld erhalten den Default `false`.

#### Kandidatentransport und Lookup-Anzeige

`GET api/statement-drafts/{draftId}/entries/{entryId}` ruft zusätzlich `IStatementDraftService.GetEntryContactCandidatesAsync` auf. Diese read-only Methode lädt Draft, Entry, owner-gefilterte Kontakte, Alias-Muster, Bankkontakt und Self-Kontakt, berechnet erneut `ContactMatcher.ResolveAssignment` und liefert nur bei den beiden Mehrdeutigkeitsarten Kandidaten. Die Kandidaten werden um Kontakttyp, owner-gefilterten Kategorienamen, Beschreibung und interne Trefferinformationen (`MatchedByName`, `MatchedByAlias`, `MatchedPatterns`) angereichert und alphabetisch sortiert als `ContactCandidateDto` ausgegeben. Der Controller setzt sie in der init-only Property `ContactCandidates` des `StatementDraftEntryDetailDto`; ohne Mehrdeutigkeit ist das Array leer. Es wird keine Persistenz der Kandidaten und keine Mutation vorgenommen — Änderungen an Kontakt-Stammdaten oder Alias-Mustern wirken daher beim nächsten Laden sofort.

`StatementDraftEntryCardViewModel.QueryLookupAsync` überschreibt das generische Lookup-Verhalten nur für den Lookup-Typ `Contact` bei leerem/whitespace-only Query und vorhandenen `ContactCandidates`. Dann werden ausschließlich die eintragsspezifischen Kandidaten als `LookupItem` zurückgegeben — bewusst vollständig und nicht auf die generische Paging-Größe begrenzt; das scrollbare Overlay übernimmt lange Listen. Die Detailzeile entsteht in `BuildContactCandidateDetail` aus lokalisiertem Kontakttyp, den Ressourcen `Lookup_ContactCandidate_MatchName`/`Lookup_ContactCandidate_MatchAlias`, Kategorie und Beschreibung. Getippte Queries und Entries ohne Kandidaten delegieren unverändert an `BaseViewModel.QueryLookupAsync`; die Kontakt-Neuanlage aus dem Lookup bleibt verfügbar.

#### Postenart-Ermittlung

`ClassifyInternalAsync` lädt neben dem erkannten Konto (`draft.DetectedAccountId`) dessen `AccountPostingRule`-Einträge (sortiert nach `OrderIndex`). Für jede Entwurfszeile mit `IsPostingTypeManual == false` ruft `ApplyAutomaticPostingType` die zentrale Domänenlogik `PostingTypeEvaluator.Evaluate(rules, entry.Subject, entry.BookingDescription, entry.Amount)` auf: Die Regeln werden in `OrderIndex`-Reihenfolge (Tiebreak `Id`) geprüft; das konfigurierte Textfeld und das `Pattern` werden identisch normalisiert (`NormalizeForRuleMatch`: Umlaut-Ersetzung, `ToLowerInvariant`, Whitespace-Entfernung) und per Teilstring-Abgleich verglichen — der erste Treffer liefert die `PostingType` der Regel. Ohne Treffer greift `EvaluateByAmountSign` (`Amount < 0` → `Outflow`, sonst `Inflow`). Die zuvor private `NormalizeUmlauts`-Implementierung wurde in `PostingTypeEvaluator` verlagert; die bestehenden Klassifikationsaufrufe delegieren dorthin.

Manuell gesetzte Postenarten sind durch `StatementDraftEntry.IsPostingTypeManual` geschützt: `SaveEntryAllAsync` setzt bei übergebenem `postingType` im `StatementDraftSaveEntryAllRequest` den Wert mit `entry.SetPostingType(value, manual: true)` und weist `Unspecified` als ungültig ab. `UpdateEntryCoreAsync` und `ApplyBatchEntryUpdatesAsync` bewerten Entries ohne manuelles Flag nach Kernfeldänderungen erneut (`ReevaluatePostingTypeAsync`), sodass automatisch ermittelte Werte aktuell bleiben.

Beteiligte Komponenten:
- `PostingTypeEvaluator` (`Evaluate`, `EvaluateByAmountSign`, `Resolve`, `NormalizeForRuleMatch`, `NormalizeUmlauts`)
- `StatementDraftService.ClassifyInternalAsync` / `ApplyAutomaticPostingType` / `ReevaluatePostingTypeAsync` / `LoadPostingRulesAsync`
- `StatementDraftService.SaveEntryAllAsync` / `UpdateEntryCoreAsync` / `ApplyBatchEntryUpdatesAsync`
- `StatementDraftEntry.SetPostingType` / `IsPostingTypeManual`
- `StatementDraftEntryCardViewModel` — `CardField` „Postenart" (`lookupType: "Enum:BankPostingType"`, `lookupFilter: "Exclude=Unspecified"`)
- `BaseViewModel.QueryEnumLookup` — generischer `Exclude=<Member>`-Filter für Enum-Lookups
- `GenericCardPage.razor` — Enum-Options-Prefetch pro `LookupType` + `LookupFilter`

### 3. Validierung und Buchung

Der Entwurf wird geprüft und in Buchungen geschrieben. Beim Buchen überträgt `CreateBankAndContactPostingAsync` die Postenart der Entwurfszeile auf den erzeugten `PostingKind.Bank`-Posting (`posting.SetPostingType(PostingTypeEvaluator.Resolve(e.PostingType, amount))` — ein `Unspecified`-Wert fällt auf die Vorzeichenlogik zurück); `BookSplitDraftGroupAsync` handhabt Split-Buchungen analog. Der `PostingKind.Contact`-Gegenposten bleibt `Unspecified`.

#### Buchungswache und Transaktionsklammer

`StatementDraftService.BookAsync` erfasst vor jeder Ausführung einen `UnitOfWorkSnapshot` des aktuellen Kontexts und beansprucht über `TryAcquireBookingGuardAsync` eine persistente Buchungssperre je `(OwnerUserId, DraftId)`. Die Sperre trägt ein zufälliges `LockToken` und eine zweiminütige Ablaufzeit; ein abgelaufener Eintrag wird bei relationalen Providern nur durch ein guardiertes `ExecuteUpdateAsync` übernommen, und `ReleaseBookingGuardAsync` entfernt ihn wiederum nur mit demselben Token. Dadurch kann ein parallel laufender oder ein nicht sauber beendeter Buchungslauf nicht versehentlich durch einen fremden Aufruf freigegeben werden.

Bei relationalen Providern startet nach erfolgreicher Sperre eine Datenbanktransaktion; erst darin läuft `BookCoreAsync`. Die eigentliche Buchung erzeugt die Postings, aktualisiert über `UpsertAggregatesAsync` ihre Aggregate und passt den Saldo des Buchungskontos am selben getrackten `Account` an. Der äußere `CommitAsync` ist die letzte erfolgreiche Operation der Transaktionsklammer. Schlägt die fachliche Buchung fehl oder tritt vor dem Commit eine Ausnahme auf, führt `RollbackBookingTransactionAsync` das Datenbank-Rollback aus und stellt anschließend den EF-Tracker über `UnitOfWorkSnapshot.RestoreAfterRollback` wieder auf den Vorgängerzustand, damit ein wiederverwendeter Kontext keine verworfenen Änderungen weiterträgt. SQLite-Schreibkonflikte beim Sperrerwerb, Transaktionsstart oder in der Ausführung werden als wiederholbares `BOOKING_IN_PROGRESS` ausgegeben; bereits erfolgreich verarbeitete Ziele bleiben mit `BOOKING_ALREADY_PROCESSED` nicht wiederholbar. Der datenbankgestützte Portfolio-Analyse-Report-Cache wird bei sicherheitsrelevanter Buchung bereits innerhalb der Transaktion invalidiert; ein Fehler dort rollt die Buchung daher mit zurück. Security-spezifische Return-Analyse-Caches werden dagegen bewusst erst nach erfolgreichem Commit invalidiert, weil dieser Speicher nicht Teil der Datenbanktransaktion ist.

#### Ersetzung vorläufiger Buchungen

Ist der gebuchte Entwurf selbst nicht als vorläufig markiert, ruft `BookCoreAsync` vor dem Erzeugen der neuen Buchungen `ReversePreliminaryPostingsAsync` für dessen Konto auf. Die Methode sammelt zunächst alle noch nicht stornierten vorläufigen Bankpostings des Kontos und anschließend alle noch nicht stornierten Postings derselben Buchungsgruppen. Für jeden Originalposten entsteht ein nachvollziehbarer Marker mit denselben fachlichen Referenzen, Betrag `0`, leerer Menge und `REVERSAL:`-Betreff. Das Original speichert seinen früheren Betrag in `OriginalAmount`, wird auf Betrag `0` gesetzt und mit dem Marker bidirektional verknüpft.

Bei relationalen Providern beansprucht `ClaimPreliminaryPostingForReplacementAsync` jeden Originalposten zusätzlich durch ein guardiertes `ExecuteUpdateAsync` mit der Bedingung `ReversedByPostingId == null`. Nur ein gleichzeitiger Ersetzungslauf kann denselben Posten gewinnen; ein verlorenes Rennen oder eine SQLite-Lock-Contention wirft `PreliminaryPostingClaimLostException`, die außen nach vollständigem Rollback als wiederholbares `BOOKING_IN_PROGRESS` klassifiziert wird. Der ursprüngliche Betrag wird genau einmal als negatives Delta über `IPostingAggregateService.ApplyAmountDeltaAsync` aus den Aggregaten entfernt; für Bankpostings wird dasselbe negative Delta über `AccountBalanceDeltaApplier.ApplyAsync` auf den Kontosaldo angewendet. Der Helfer nettet mehrere Deltas je Konto und führt pro Konto nur eine `AdjustBalance`-Mutation aus, ohne selbst `SaveChanges` aufzurufen. Betroffene Wertpapier-Ids werden außerdem gesammelt, damit ihre Return-Analyse-Caches nach dem erfolgreichen Commit auch dann invalidiert werden, wenn der echte Auszug dasselbe Wertpapier nicht erneut enthält.

Beteiligte Komponenten:
- `StatementDraftService.ValidateAsync`
- `StatementDraftService.BookAsync` / `TryAcquireBookingGuardAsync` / `RollbackBookingTransactionAsync` — Buchungswache, Transaktionsklammer und Tracker-Wiederherstellung
- `StatementDraftService.BookCoreAsync` / `CommitAsync`
- `StatementDraftService.ReversePreliminaryPostingsAsync` / `ClaimPreliminaryPostingForReplacementAsync` — atomare Ersetzung vorläufiger Postings
- `AccountBalanceDeltaApplier` — Netting und genau-einmalige Saldenmutation je Konto innerhalb der bestehenden Transaktion
- `StatementDraftService.CreateBankAndContactPostingAsync` / `BookSplitDraftGroupAsync` — `SetPostingType`-Übertrag auf den Bankposten
- `PostingsQueryService` / `PostingsController` — `PostingType`-Projektion in `PostingServiceDto`

### 4. Export der Entwurfszeilen

Die Detailseite eines Entwurfs (`/card/statement-drafts/{id}`) bietet im Ribbon die Gruppe `Ribbon_Group_Export` mit den Aktionen `ExportCsv` und `ExportXlsx`. Die Aktionen lösen über `RaiseUiActionRequested` ein UI-Ereignis aus; `CardPage.razor` baut daraus die Download-URL `/api/statement-drafts/{draftId}/export?format=csv|xlsx` und hängt aktive Filter der eingebetteten Eintragsliste (`Search`, `RangeFrom`, `RangeTo`) als Parameter `q`, `from` und `to` an. Der Download wird per JS-Anchor-Klick gestartet; schlägt die JS-Interop fehl, dient `NavigateTo(url, forceLoad: true)` als Fallback.

Der Endpunkt `StatementDraftsController.ExportAsync` prüft das Format (`ExportRequestHelper.TryParseFormat`; leer = CSV), liest das Zeilenlimit aus `Exports:MaxRows` (`ExportRequestHelper.GetMaxRows`, Standard `DefaultMaxRows = 50_000`) und prüft Besitz und Anzeigename über `IStatementDraftService.GetDraftHeaderAsync`. Als Dateiname dient `StatementDraft_{Name}_{yyyyMMddHHmm}.{ext}`, wobei `Name` aus `Description` mit Fallback `OriginalFileName` gebildet und über `ExportRequestHelper.SanitizeFileName` bereinigt wird. CSV wird gestreamt (`StreamCallbackResult` + `IStatementDraftExportService.StreamCsvAsync`), für XLSX wird die Datei vollständig erzeugt (`IStatementDraftExportService.GenerateAsync` via `ExportFileHelper.WriteXlsx`, Arbeitsblatt `Entries`).

`StatementDraftExportService` filtert `StatementDraftEntries` auf die `DraftId`, optional auf einen Datumsbereich (`BookingDate >= From`, `< To + 1 Tag`) und einen Suchbegriff (`EF.Functions.Like` auf `Subject`, `RecipientName`, `BookingDescription`). Die Sortierung erfolgt nach `EntryNumber`, dann `Id`. `ContactId`, `SavingsPlanId` und `SecurityId` werden auf die Entitäten des Eigentümers aufgelöst und als Namen exportiert. Die CSV-Datei verwendet `;` als Trenner und UTF-8 mit BOM; Datumswerte werden als `yyyy-MM-dd`, Beträge mit `InvariantCulture` geschrieben.

Beteiligte Komponenten:
- `StatementDraftCardViewModel.GetRibbonRegisterDefinition` — Ribbon-Gruppe `Ribbon_Group_Export` mit den Aktionen `ExportCsv`/`ExportXlsx`
- `CardPage.razor` (`case "ExportCsv"`/`case "ExportXlsx"`) — URL-Aufbau inkl. Listenfilter und Download-Auslösung
- `StatementDraftsController.ExportAsync` — Endpunkt `GET api/statement-drafts/{draftId}/export`
- `IStatementDraftExportService` / `StatementDraftExportService` — `QueryAsync`, `CountAsync`, `StreamCsvAsync`, `GenerateAsync`
- `ExportRequestHelper` — `TryParseFormat`, `GetMaxRows`, `SanitizeFileName`
- `ExportFileHelper` — `WriteCsvAsync`, `WriteXlsx`, `CsvEscape`, Namensauflösung (`ResolveContactNamesAsync`, `ResolveSavingsPlanNamesAsync`, `ResolveSecurityNamesAsync`)

## Diagramm

```mermaid
flowchart TD
    A[Datei-Upload] --> B[Draft erzeugen]
    B --> C[Klassifizieren]
    C --> D{Validierung ok?}
    D -- Ja --> E[Buchen]
    D -- Nein --> F[Manuell korrigieren]
    F --> C
```

## Fehlerbehandlung

- Ungültige Datei- oder Zuordnungsdaten führen zu Validierungsfehlern.
- Nicht autorisierte Draft-Zugriffe werden abgewiesen.
- Laufende Hintergrundjobs (Klassifikation/Bulk-Booking) besitzen Status- und Cancel-Endpunkte.
- Beim Export werden ungültige Formate (`Invalid format`) und eine Überschreitung des Zeilenlimits (`Export limit exceeded`) mit HTTP 400 beantwortet; fehlende oder fremde Entwürfe liefern HTTP 404.

## Kandidatenauswahl und erneute Kontotypprüfung

Die Ribbon-Aktion `AssignStatement` im `StatementDraftEntryCardViewModel` lädt über `StatementDrafts_GetAssignmentCandidatesAsync` den dedizierten Kandidatenabruf statt einer begrenzten offenen Liste mit lokalem Kontofilter. `StatementDraftService.GetAssignmentCandidatesAsync` prüft den Besitzer des Eltern-Entwurfs und liefert offene eigene Auszüge ohne Konto oder mit eigenem `CreditCard`-Konto, ohne Selbstbezug, ohne bereits als Split verknüpfte Entwürfe und ohne stilles Limit. Der Dialog verwendet die vorhandenen Dateinamen zur Auswahl.

`SetEntrySplitDraftAsync` prüft Selbstbezug und Kontotyp vor der Mutation erneut — den Kontotyp des gewählten Entwurfs und den aller Entwürfe derselben Upload-Gruppe; bestehende Kontakt-, Upload-Gruppen- und In-use-Prüfungen bleiben wirksam. `SetAccountAsync` erlaubt bei bereits verknüpften Kindern weiterhin nur Kreditkartenkonten. `ValidateCoreAsync` prüft die Kontotypregel kontaktunabhängig auch für verarbeitete verschachtelte Split-Verweise und Upload-Gruppen. `BookCoreAsync` nutzt diese Validierung als Buchungsschranke; `forceWarnings` übergeht keine Fehler. Historisch ungültige Verweise müssen entfernt oder durch zulässige Auszüge ersetzt werden. Vertrag und Fehlerdetails stehen in [API](api.md) und [Business Rules](business-rules.md).
