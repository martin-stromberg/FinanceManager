# Umsetzungsplan: Kontierung bei mehrdeutiger Kontakterkennung

## Übersicht

Die automatische Kontakt-Kontierung von Kontoauszugs-Entwurfseinträgen wird von einer impliziten First-Match-Entscheidung auf eine zentrale, kandidatenbasierte Eindeutigkeitsprüfung umgestellt. Pipeline, Detailkarten-API und MCP-Vorschläge nutzen denselben reinen Matcher mit exakt der bisherigen Matching-/Normalisierungssemantik; bei mehreren distinkten Kontaktkandidaten bleibt der Eintrag unkontiert und die Detailkarte zeigt die Kandidaten im leeren Kontakt-Lookup. Zusätzlich wird die manuelle Kontaktauswahl durch ein persistiertes Provenienz-Flag vor späteren Reklassifikationen geschützt; die Provenienz wird über alle Produktiv-Mutationspfade von `StatementDraftEntry.ContactId` verbindlich festgelegt.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Ein einzelner `StatementDraftEntry` im Rahmen der automatischen Klassifikation bzw. Reklassifikation seines nicht committeten Entwurfs. |
| Auslösende Ereignisse | Import/erstmalige Klassifikation, Einzel- oder Entwurfs-Reklassifikation, Hintergrundaktion „Alle klassifizieren“; für die Kandidatenanzeige das Fokussieren des Kontakt-Lookups auf der Entry-Detailkarte; read-only zusätzlich MCP-Analyse- und Kontaktauflösungsaufrufe. |
| Erwartete Wirkung | Genau ein distinkter Kontakt-Treffer wird automatisch zugeordnet. Mehrere distinkte Treffer führen zu keiner automatischen Kontaktübernahme und keinem `Accounted`-Status; die Kandidaten erscheinen bei leerem Lookup in der Detailkarte. Eine manuelle Auswahl kontiert den Eintrag und bleibt bei künftigen Reklassifikationen erhalten. |
| Umgang mit fehlenden Objekten | Keine Kandidaten: bestehende generische Kontaktliste als Empty-Query-Fallback. **Self-Kontakt: existiert invariant immer** — er wird bei Benutzeranlage/-anmeldung erzwungen (`UserAdminService.cs:136-139`, `UserAuthService.cs:221-224`) und kann weder gelöscht noch umtypisiert werden (`ContactService`); die Pipeline darf ihn daher weiterhin zwingend erwarten (`First(...)`), es gibt nichts zu ändern. Kein Bankkontakt am erkannten Konto (`Account.BankContactId` ist optional): Empty-Recipient-Bank-Fallback und Fremdbank-Umlenkung entfallen wie bisher — unverändertes Bestandsverhalten. Kein geladenes `_entryDetail` (z. B. Neuanlage): generisches Lookup. Fehlende Provenienz in Altdaten: vorhandene Kontakte gelten migrationstechnisch als automatisch (`IsContactManual=false`). |

### Scope-Ausschlüsse

Die folgenden Entscheidungen sind für die autonome MVP-Umsetzung verbindlich getroffen. Da diese SCM-Aufgabe autonom ohne synchronen Anwenderdialog läuft, sind die Ausschlüsse mit Status `bestätigt` und dem Vermerk „autonome MVP-Entscheidung“ geführt — die Begründungen stehen jeweils in der Tabelle, die Bestätigung erfolgt durch die im Plan dokumentierte, begründete Entscheidung selbst.

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Keine Persistenz/Historie der Mehrdeutigkeit oder Kandidaten. Kandidaten werden beim Laden der Detailkarte gegen die aktuellen Kontakt-Stammdaten neu berechnet. | Die Kandidaten sind ein aktueller Auflösungsassistent, kein Audit-Objekt. Persistenz würde Kinddaten/JSON, weitere Migrationen und Backup-Komplexität erfordern und nach Stammdatenänderungen ohnehin veralten. | bestätigt (autonome MVP-Entscheidung) |
| 2 | Keine zusätzliche Mehrdeutigkeitsanzeige in Liste, Ribbon oder Log. | Der geforderte MVP-Wirkungsort ist die Detailkarte; der offene/nicht kontierte Status ist dort und in vorhandenen Statusanzeigen bereits sichtbar. | bestätigt (autonome MVP-Entscheidung) |
| 3 | `BookingDescription` wird nicht in die direkte Kontakt-/Alias-Suche aufgenommen. | Die bisherige direkte Kontaktlogik nutzt `RecipientName` und bei Zahlungsdienstleistern `Subject`; eine Ausweitung wäre eine neue fachliche Match-Regel mit unklarer Trefferquote. | bestätigt (autonome MVP-Entscheidung) |
| 4 | Keine Mindestlänge oder Generik-Regeln für Kontaktnamen/Aliasmuster. Lediglich leere bzw. whitespace-only Namen und Muster werden ignoriert. | Ein willkürlicher Schwellenwert kann legitime kurze Namen ausschließen. Das MVP entscheidet im Zweifel zugunsten manueller Prüfung statt falscher Automatik. | bestätigt (autonome MVP-Entscheidung) |
| 5 | Bereits committete/gebuchte Postings werden nicht korrigiert oder storniert. | Expliziter Scope des Issues; die Storno-Problematik bleibt bei #584. | bestätigt (autonome MVP-Entscheidung) |
| 6 | Vor Rollout manuell gesetzte Kontakte können nicht von automatisch gesetzten unterschieden werden und erhalten durch die Migration den Default `IsContactManual=false`. | Es existiert keine Provenienz in Altdaten. Der Default verhindert, dass sämtliche bisherigen Automatikzuordnungen unveränderbar eingefroren werden; der Schutz gilt zuverlässig für manuelle Auswahlen nach dem Rollout. | bestätigt (autonome MVP-Entscheidung) |
| 7 | Ein bewusstes Bestätigen **derselben** Kontakt-Id über den atomaren save-all-Pfad wird nicht als manuelle Auswahl erkannt: Bei unveränderter Kontakt-Id behält der Eintrag seine bisherige Provenienz. | Der Server kann bei save-all nicht unterscheiden, ob der Benutzer denselben Kontakt bewusst erneut ausgewählt oder nur andere Felder bearbeitet hat. Die Alternative „jede nicht-leere save-all-Kontakt-Id gilt als manuell“ würde bei jeder beliebigen Feldbearbeitung automatische Zuordnungen einfrieren und damit den Reklassifikationsnutzen weitgehend zerstören. Praxiswirkung ist gering: Der Schutz ist vor allem für die Mehrdeutigkeitsauflösung relevant, bei der der Kontakt zwangsläufig **wechselt**. Wer eine korrekte Automatikzuordnung ausnahmsweise explizit bestätigen will, kann den Einzelendpunkt (`SetEntryContactAsync`, dort gilt jede explizite Setzung als manuell) oder kurz einen anderen Kontakt wählen, speichern und den gewünschten erneut wählen. | bestätigt (autonome MVP-Entscheidung) |
| 8 | Die Asymmetrie der Ist-Normalisierung (Recipient-Suchtext wird umlaut-normalisiert, Payment-Subject-Suchtext nicht) wird nicht harmonisiert. | Verhaltenswahrende Umstellung: Jede Harmonisierung würde die Eindeutigkeitsentscheidungen für Subject-Matching ändern und wäre eine eigene fachliche Match-Regeländerung mit unklaren Folgen für bestehende Alias-Stammdaten. | bestätigt (autonome MVP-Entscheidung) |
| 9 | **Bewusste Verhaltensabweichung bei leerem Suchtext:** Ein leerer/whitespace-only Suchtext erzeugt keine Namen-/Alias-Kandidaten — ein Catch-all-Alias (`*`/`?`) matcht den leeren Recipient künftig nicht mehr, obwohl die Ist-Pipeline dies technisch tut. | Die generische Catch-all-Automatik auf leerem Empfänger würde Entries ohne jede Beleglage einem zufälligen Wildcard-Kontakt zuordnen — genau die Scheinautomatik, die das Issue beseitigen will. In der Praxis ist die Abweichung nahezu wirkungslos, weil bei vorhandenem Bankkontakt der Empty-Recipient-Bank-Fallback ohnehin Vorrang hat; nur Stammdaten mit Vollwildcard-Alias auf Einträgen ohne Empfänger **und** ohne Bankkontakt am Konto wären betroffen — ein pathologischer, fachlich sinnloser Fall. Die Abweichung ist bewusst strenger, transparent dokumentiert (Designentscheidung „Leerer Suchtext“, Risikoabschnitt) und per Matcher-Test `FindCandidates_BlankInputOrPattern_ReturnsNoMatch` festgeschrieben. | bestätigt (autonome MVP-Entscheidung) |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|------------------|------------|
| Kontaktmatching | Zentrale reine Domain-Service-Implementierung `ContactMatcher` mit Value Objects für Eingabe, Kandidaten und Entscheidung | Einziger divergenzfreier Weg für Pipeline, Server-API und MCP. Domain ist für alle beteiligten Projekte erreichbar und die Prüfung ist zustandslos, ähnlich dem vorhandenen `PostingTypeEvaluator`. |
| Normalisierungsverantwortung | Die Suchtext-Normalisierung liegt **im** `ContactMatcher` über zwei öffentliche Modi (`Recipient`, `PaymentSubject`), die alle drei Aufrufer (Pipeline, Kandidaten-API, MCP) zwingend verwenden | Nur so ist die exakte Ist-Semantik inklusive der Asymmetrie an einer einzigen Stelle garantiert; lägen Umlaut-Regeln beim Aufrufer, könnten Pipeline und MCP auseinanderlaufen. |
| Exakte Matching-Semantik (verhaltenswahrend) | **Suchtext Recipient-Modus:** `NormalizeUmlauts(raw.ToLowerInvariant().TrimEnd())`. **Suchtext Subject-Modus:** `raw.ToLowerInvariant().TrimEnd()` — **ohne** Umlautumschreibung (Ist-Asymmetrie, `StatementDraftService.Classification.cs:403` vs. `:408`). **Kontaktname:** in beiden Modi `NormalizeUmlauts(c.Name)`, Contains-Vergleich `OrdinalIgnoreCase` gegen den Suchtext. **Alias-Pattern:** nur `ToLowerInvariant()` (nie umlaut-normalisiert), `Regex.Escape` mit `*`→`.*` und `?`→`.`, vollverankert (`^…$`), `RegexOptions.IgnoreCase`; zwei Pässe — zuerst gegen den normalisierten Suchtext, dann gegen dessen whitespace-freie Variante (`\s+` entfernt). | Exakt das wirksame Ist-Verhalten von `AssignContact` (`StatementDraftService.Classification.cs:436-498`). Die verankerte Vollstring-Semantik von Alias-Patterns, der whitespace-freie Zweitpass und die Nicht-Normalisierung der Patterns sind bestehendes Verhalten und werden nicht „verbessert“. |
| Leerer Suchtext | Leerer/whitespace-only Suchtext erzeugt **keine** Namen-/Alias-Kandidaten; der Empty-Recipient-Bank-Fallback ist eine separate Kontoregel | Bewusste, regelkonform ausgeschlossene Verhaltensabweichung — siehe Scope-Ausschluss 9. Minimalabweichung vom Ist: Ein Catch-all-Alias `*`/`?` matcht heute technisch auch den leeren Recipient, wird dann aber ohnehin vom Bank-Fallback überlagert (Mutation hat dort Vorrang). Ohne Bankkontakt am Konto gäbe es eine Abweichung nur für Stammdaten mit Vollwildcard-Alias auf leerem Recipient — ein pathologischer, fachlich sinnloser Fall; die Regel „kein leerer Automatiktreffer“ ist die kleinere, klarere Semantik. Als Risiko dokumentiert und per Matcher-Test festgeschrieben. |
| MCP-Normalisierungsmodi | **`fm_contacts_suggest` (resolution mode) verwendet verbindlich den Modus `Recipient`** — das entspricht exakt seinem Ist-Verhalten, das den Referenztext umlaut-normalisiert (`McpSuggestionMatching.NormalizeSearchText`, `FmContactsSuggestTool.cs:167`). **`fm_statement_draft_analyze` verwendet verbindlich Pipeline-Parität:** Modus `Recipient` für `RecipientName`, Modus `PaymentSubject` (ohne Umlautumschreibung) für `Subject`. Letzteres ist eine extern sichtbare Verhaltensänderung des Analyzers, der das Subject bisher fälschlich umlaut-normalisierte (`FmStatementDraftAnalyzeTool.cs:270`) und damit von der Pipeline abwich; die Änderung wird im Risikoabschnitt dokumentiert und durch einen Protokolltest mit umlauthaltigem Subject festgeschrieben. | Pipeline-Parität ist das erklärte Ziel des Issues — der Analyzer soll die tatsächliche Pipeline vorhersagen. Die bisherige MCP-Subject-Normalisierung war eine unbeabsichtigte Divergenz zur Pipeline; sie beizubehalten würde MCP-Vorschläge erzeugen, die die Pipeline nicht umsetzt. Für `fm_contacts_suggest` ist der Recipient-Modus dagegen verhaltenswahrend, weil dort nur recipientartige Referenztexte aufgelöst werden. |
| Matching-Stufen | Namen- und Alias-Treffer werden gemeinsam gesammelt und nach Kontakt dedupliziert; keine Namens-vor-Alias-Priorität | Die bisherige Stufenpriorität ist eine implizite First-Match-Entscheidung und würde Mehrdeutigkeit zwischen zwei ebenfalls zutreffenden Belegen verdecken. Derselbe Kontakt über Name und Alias zählt weiterhin nur einmal. |
| Exact-Match-Totcode | Die tote Exact-Match-Stufe (`Classification.cs:443-446`, sofort überschrieben durch die Contains-Zuweisung in `:447-450`) wird nicht reaktiviert; das wirksame Contains-/Wildcard-Verhalten wird nur sammelnd statt abbrechend ausgeführt | Minimalinvasive Verhaltensänderung: Es wird keine neue Spezifitätsregel erfunden. Im Zweifel entsteht eher eine manuelle Prüfung als eine falsche Buchung. |
| Zahlungsdienstleister | Mehrere Recipient-Kandidaten: keine Subject-Auswertung und keine Zuordnung. Eindeutiger Intermediary im Recipient: Subject wird geprüft; eindeutiger Subject-Kandidat wird übernommen, kein Subject-Kandidat behält den Intermediary ohne Kontierung (Fallback), mehrere Subject-Kandidaten erzeugen **keine** Zuordnung (auch nicht den Intermediary) | Strengste eindeutigkeitsbasierte Fortsetzung der bestehenden Zweiphasenlogik. Bei mehrdeutigem Subject ist belegt, dass ein konkreter Endempfänger existiert — den Intermediary zuzuordnen wäre eine fachlich unbegründete Scheinzuordnung, während der Fallback bei fehlendem Subject-Treffer unverändert keine Mehrdeutigkeit enthält. |
| Sonderlogik in Zahlungsdienstleister-Zweitphase | Bei einem eindeutigen Subject-Treffer bleibt das bisherige Verhalten erhalten: Die Fremdbank-/Self-Umlenkung der ersten Phase wird nicht nachträglich erneut angewendet; ein erneut als Intermediary erkannter Subject-Treffer wird nur zugeordnet, nicht kontiert (`AssignContactWithoutAccounting`-Semantik des Ist-`AssignContact`) | Das ist das heutige effektive Pipeline- und MCP-Verhalten. Eine Korrektur dieser Sonderfälle wäre eine separate fachliche Änderung und wird nicht mit der Mehrdeutigkeitserkennung vermischt. |
| Kandidatentransport | On-the-fly-Berechnung in `IStatementDraftService` und rückwärtskompatible init-only-Erweiterung `ContactCandidates` am `StatementDraftEntryDetailDto` | Kein separater Endpunkt und kein Client-Roundtrip; der Detail-DTO ist bereits der etablierte Transport für entryspezifische Zusatzinformationen (`BankContactId`, Splitdaten). |
| Kandidateninhalt | Nur `ContactId` und `Name` werden transportiert; Match-Metadaten bleiben intern | Die Anforderung verlangt Id/Anzeigename mindestens. Match-Art oder Muster sind für die Auswahl nicht erforderlich und würden den API-Vertrag und die Lookup-Darstellung unnötig erweitern. |
| Kandidatensortierung | Alphabetisch nach Anzeigename (`OrdinalIgnoreCase`), danach Id als stabiler Tiebreaker | Deterministisch, kulturunabhängig und für Anwender im Lookup erwartbar. Eine Spezifitätsreihenfolge ist über Contains- und Wildcard-Treffer hinweg nicht eindeutig definierbar. |
| Historische/offene Daten | Das neue Verhalten gilt für alle künftigen Klassifikationen und ebenso für erneut klassifizierte offene Entwürfe; bereits committete/gebuchte Postings bleiben unangetastet | Das Issue nennt die erneute Klassifikation offener Entwürfe ausdrücklich als Auslöser. Ohne ihre Umstellung blieben alte First-Match-Fehlzuordnungen im relevanten Arbeitsbestand unsichtbar erhalten. |
| Provenienzmodell (`IsContactManual`) | Persistiertes `bool`-Flag nach dem Vorbild `IsPostingTypeManual`. Domain-Regel in `MarkAccounted(contactId, manual)` und `AssignContactWithoutAccounting(contactId, manual)` mit Parameterdefault `manual = false`: **explizites `manual: true` setzt das Flag immer**; bei **geänderter** Kontakt-Id wird das Flag auf den übergebenen Wert gesetzt; bei **unveränderter** Kontakt-Id und `manual: false` bleibt die bisherige Provenienz unangetastet. `ClearContact` setzt das Flag zurück. Die Provenienzentscheidung liegt damit verbindlich beim Aufrufer, der Kontext kennt — die Entität verhindert nur unbeabsichtigtes Überschreiben bei unverändertem Wert. | „Manuelle Auswahl ist maßgeblich“ ist nur mit Provenienz zuverlässig umsetzbar. Die Unverändert-Regel löst das save-all-Problem (unverändert mitgespeicherter Kontakt darf weder automatische Provenienz hochstufen noch manuelle herabstufen) ohne clientseitiges Dirty-Signal. Aufrufer, die eine bestehende Provenienz über eine Id-Änderung retten müssen (Kontakt-Merge), lesen das Flag vor der Mutation und übergeben es explizit. |
| Kostenneutralität im manuellen Schutzpfad | Der manuell gewählte Kontakt bleibt immer unverändert maßgeblich; der Schutzpfad wendet keine Fremdbank-/Self-Umlenkung an. Nach der erneuten Kontierung wird `IsCostNeutral` genau dann wieder auf `true` gesetzt, wenn der manuell gewählte Kontakt der Self-Kontakt des Besitzers ist; in allen anderen Fällen bleibt es `false`. | `ResetOpen` löscht das Flag zwingend. Die bisherige fachliche Kostenneutralitätsregel betrifft Self-Kontakte bzw. die automatische Fremdbank-Umlenkung auf Self. Da die manuelle Kontaktwahl nicht überschrieben werden darf, ist die Self-Identität die einzige zulässige Wiederherstellung; ein manuell gewählter Bankkontakt ist eine bewusste Abweichung von der Automatik und wird nicht kostenneutral behandelt. |
| Provenienz je Mutationspfad | Verbindliche Festlegung aller Produktiv-Mutationspfade von `ContactId` — siehe Tabelle im Abschnitt „Programmabläufe“ | Ohne vollständige Inventarisierung ist das Flag nicht eindeutig implementierbar (Lücke der Vorprüfung). |
| Vorgemerkte (`IsAnnounced`) Entries | Der bestehende Skip bleibt unverändert: Die Pipeline führt für vorgemerkte Entries **keinerlei** Kontaktmutation aus — weder Auto-Zuordnung, noch Mehrdeutigkeits-Entfernung, noch Re-Kontierung. Konsequenz: Ein manuell (oder automatisch) gesetzter Kontakt bleibt trivialerweise erhalten; der Status geht durch `ResetOpen` auf `Announced` zurück — was fachlich korrekt ist, weil vorgemerkte Umsätze nicht kontiert werden. Sobald der Umsatz endgültig (`IsAnnounced=false`) vorliegt, greifen die normalen Schutz-/Mehrdeutigkeitsregeln. | Es gibt keinen Widerspruch: Der manuelle Schutz muss für vorgemerkte Entries gar nicht greifen, weil die Pipeline deren Kontakt nie anfasst. Eine Mehrdeutigkeits-Entfernung bei vorgemerkten Entries wäre reine Sonderlogik ohne Buchungswirkung — vorgemerkte Entries werden nicht gebucht, und die endgültige Klassifikation behandelt sie korrekt. |
| Reklassifikation automatisierter Kontakte | Bei Mehrdeutigkeit wird eine nicht manuelle bestehende Kontaktzuordnung entfernt. Bei „kein Treffer“ bleibt eine bestehende nicht manuelle Zuordnung wie bisher erhalten (`ResetOpen` löscht den Kontakt nicht), der Status folgt dem bisherigen Reset-Verhalten (`Open`/`Announced`) und es wird wegen des gesetzten Kontakts kein Known-Contact-Auto-Create ausgelöst | Entfernen bei Mehrdeutigkeit ist erforderlich, damit alte First-Match-Ergebnisse nicht als Scheinzuordnung weiterbestehen. Das Beibehalten bei „kein Treffer“ ist die kleinere Änderung, weil die bestehende Beziehung auch nach einer Stammdatenumbenennung fachlich noch zutreffen kann. |
| Known-Contact-Auto-Create | Bei erkannter Mehrdeutigkeit wird die automatische Known-Contact-Erzeugung/Erneutzuordnung unterdrückt | Sonst könnte der Katalog genau die geforderte manuelle Mehrdeutigkeitsentscheidung erneut automatisieren. |
| MCP-Ausgabe bei Mehrdeutigkeit | Kein hochkonfidenter Einzelvorschlag. `fm_statement_draft_analyze` und resolution mode von `fm_contacts_suggest` geben je Kandidaten einen `resolve_contact`/Kontakt-Vorschlag mit `confidence="low"` und `ambiguous=true` aus | MCP ist vorschlagend und darf Kandidaten zeigen, aber die Ausgabe muss zur Pipeline passen und keine automatische Einzelzuordnung suggerieren. |
| UI-Muster | Wiederverwendung des vorhandenen generischen Lookup-Mechanismus: Override von `QueryLookupAsync` im `StatementDraftEntryCardViewModel`; kein neues Such-Control | `GenericCardPage.OnLookupFocusAsync` ruft bereits eine Empty-Query ab. Das ist exakt der in der Bestandsaufnahme identifizierte Erweiterungspunkt und vermeidet UI-Sonderwege. |

## Programmabläufe

### Zentrale Kandidatenermittlung und Zuordnungsentscheidung

1. `ContactMatcher.FindCandidates(sources, rawText, mode)` normalisiert den Rohtext je nach `mode`: `Recipient` → `NormalizeUmlauts(text.ToLowerInvariant().TrimEnd())`; `PaymentSubject` → `text.ToLowerInvariant().TrimEnd()` (bewusst ohne Umlautumschreibung, Ist-Asymmetrie).
2. Bei leerem/whitespace-only normalisiertem Suchtext werden keine Kandidaten ermittelt (kein Namens-, kein Aliasmatch).
3. Alle Kontakte, deren umlaut-normalisierter, nicht leerer Name (`NormalizeUmlauts(c.Name)`) im Suchtext enthalten ist (`OrdinalIgnoreCase`-Contains), werden als Namenstreffer gesammelt.
4. Zusätzlich werden alle Alias-Wildcard-Muster geprüft — Pattern nur `ToLowerInvariant()`, verankerte Regex `^…$` mit `*`→`.*`, `?`→`.`, `IgnoreCase`: zuerst gegen den normalisierten Suchtext, danach gegen die whitespace-freie Variante. Leere Muster werden ignoriert.
5. Namen- und Aliastreffer werden nach `ContactId` dedupliziert. Treffer desselben Kontakts über beide Wege erzeugen nur einen Kandidaten; interne Match-Metadaten werden zusammengeführt.
6. Die Kandidaten werden alphabetisch nach Name und stabil nach Id sortiert.
7. `ContactMatcher.ResolveAssignment` wendet Zweiphasen- und Sonderregeln an und liefert eine reine `ContactAssignmentDecision`: optional `ContactId`, `MatchKind`, `AssignWithoutAccounting`, `IsCostNeutral` sowie die für Mehrdeutigkeit relevanten `AmbiguityCandidates`. Bei `AmbiguousRecipient` sind das die Recipient-Kandidaten, bei `AmbiguousPaymentIntermediarySubject` die Subject-Kandidaten; der eindeutig erkannte Intermediary wird in letzterem Fall nicht zusätzlich als Kandidat gemischt.
8. Sonderregeln im Einzelnen (alle exakt wie Ist): leerer/whitespace-only `RecipientName` plus vorhandene `bankContactId` → `EmptyRecipientBankFallback` mit Kontierung auf den Bankkontakt; eindeutiger Recipient-Treffer vom Typ `Bank`, der nicht der Bankkontakt des Kontos ist, bei vorhandener `bankContactId` → `ForeignBankToSelf` (kostenneutral, kontiert auf Self); eindeutiger Recipient-Treffer gleich Self → kontiert mit `IsCostNeutral`; eindeutiger Intermediary im Recipient ohne Subject-Treffer → `PaymentIntermediaryFallback` (Zuordnung ohne Kontierung); eindeutiger Intermediary plus eindeutigem Subject-Treffer → `PaymentIntermediarySubject` (Kontierung, außer der Subject-Treffer ist selbst Intermediary — dann Zuordnung ohne Kontierung; keine erneute Fremdbank-/Self-Umlenkung und keine Kostenneutralität in dieser Phase).
9. Der Matcher mutiert nichts; er kennt weder `DbContext` noch Entities.

Beteiligte Klassen/Komponenten: `ContactMatcher`, `ContactMatchSource`, `ContactMatchCandidate`, `ContactAssignmentDecision`, `ContactAssignmentMatchKind`, `ContactMatchNormalizationMode`

### Automatische Klassifikation eines Entwurfseintrags

1. `ClassifyInternalAsync` lädt wie bisher Kontakte und Alias-Patterns strikt owner-gefiltert; der Self-Kontakt wird wie bisher zwingend erwartet (`First(...)` — invariant vorhanden).
2. Für jeden Entry wird zunächst das bisherige `ResetOpen()` ausgeführt; Duplikate (`MarkAlreadyBooked`) behalten ihre bestehende Sonderbehandlung.
3. **Vorgemerkte Entries (`IsAnnounced`) werden wie bisher vor jeder Kontaktverarbeitung übersprungen** (`continue` vor `TryAutoAssignContact`, `Classification.cs:250-254`): keine Auto-Zuordnung, keine Mehrdeutigkeits-Entfernung, keine Re-Kontierung. Gesetzte Kontakte bleiben unverändert erhalten.
4. Für nicht vorgemerkte Entries prüft `TryAutoAssignContact` zuerst `entry.IsContactManual && entry.ContactId.HasValue`. In diesem Fall wird die automatische Kontaktsuche übersprungen; der manuell gewählte Kontakt bleibt unverändert maßgeblich, ohne Fremdbank-/Self-Umlenkung. Der Entry wird mit dem vorhandenen Kontakt erneut als `Accounted` markiert (`MarkAccounted(entry.ContactId.Value, manual: true)`), ohne die Provenienz zu verlieren. Anschließend stellt die Pipeline die Kostenneutralität nach dem vorangegangenen `ResetOpen` ausschließlich dann wieder her, wenn der manuell gewählte Kontakt der Self-Kontakt des Besitzers ist; bei jedem anderen Kontakt bleibt `IsCostNeutral=false`.
5. Andernfalls werden die geladenen Kontakte inklusive Aliaslisten in `ContactMatchSource` abgebildet und `ContactMatcher.ResolveAssignment` mit `RecipientName` (Modus `Recipient`), `Subject` (Modus `PaymentSubject`), `bankContactId` und `selfContact.Id` ausgeführt.
6. Bei `AmbiguousRecipient` oder `AmbiguousPaymentIntermediarySubject` wird eine vorhandene nicht manuelle Kontaktzuordnung entfernt (`ClearContact`); der Entry bleibt `Open`. Die Entscheidung wird an den Aufrufer zurückgegeben, damit `TryAutoCreateKnownContactAsync` nicht ausgelöst wird.
7. Bei keinem Treffer (`None`) bleibt das bisherige Verhalten: Eine bereits vorhandene nicht manuelle Zuordnung bleibt erhalten (kein Kontakt-Reset), der Status bleibt dem `ResetOpen` folgend `Open`; weil `ContactId` gesetzt ist, wird kein Known-Contact-Auto-Create ausgelöst. Bei ursprünglich leerem Kontakt kann wie bisher der Known-Contact-Katalog auslösen.
8. Bei eindeutiger Entscheidung mutiert die Pipeline entsprechend der reinen Entscheidung: `AssignContactWithoutAccounting(contactId, manual: false)` für Intermediary-Fälle ohne Kontierung, sonst `MarkAccounted(contactId, manual: false)`; `IsCostNeutral` wird nur bei direktem Self-Treffer oder Fremdbank-Umleitung gesetzt.
9. `TryAutoCreateKnownContactAsync` ergänzt weiterhin Kontakt und Aliase und ruft danach dieselbe zentrale Zuordnungslogik erneut auf. Eine zuvor erkannte Mehrdeutigkeit verhindert diesen Pfad vollständig; entsteht durch den neuen Katalogkontakt selbst eine Mehrdeutigkeit, wird nicht zugeordnet.
10. Die alte private Methode `AssignContact` entfällt; ihre Mutationen werden nicht mehr implizit im Matcher, sondern ausschließlich im Pipeline-Aufrufer ausgeführt.

Beteiligte Klassen/Komponenten: `StatementDraftService.Classification`, `ContactMatcher`, `StatementDraftEntry`, `KnownContactCatalog`

Warte- und Wiederaufnahmeverhalten: Die synchrone Einzel-/Entwurfsklassifikation bleibt unverändert requestgebunden. Die Massenaktion nutzt weiterhin den vorhandenen `ClassificationTaskExecutor` mit Taskstatus über `GET api/statement-drafts/classify/status`; es entstehen keine neuen Wartezustände, resume tokens oder abweichenden Wiederaufnahmepfade. Nach Abschluss sind mehrdeutige Entries einfach offene Entries und können jederzeit über die Detailkarte manuell aufgelöst werden.

### Provenienz aller Produktiv-Mutationspfade von `StatementDraftEntry.ContactId`

Verbindliche Festlegung je Aufrufer (vollständige Inventarisierung der Produktivpfade; Testpfade folgen denselben Domain-Methoden):

| Pfad / Aufrufer | Mutation heute | Provenienz-Entscheidung | Umsetzung |
|-----------------|----------------|--------------------------|-----------|
| `StatementDraftService.SetEntryContactAsync` (`StatementDraftService.cs:1576-1582`) | `MarkAccounted` / `ClearContact` | **Manuell** — dedizierter, expliziter Kontakt-Endpunkt; jede nicht-leere Setzung gilt als manuell (auch bei gleicher Id), Leeren löscht Provenienz | `MarkAccounted(id, manual: true)` bzw. `ClearContact()` |
| `StatementDraftService.SaveEntryAllAsync` (`StatementDraftService.cs:209-215`) | `MarkAccounted` / `ClearContact` | **Manuell bei geänderter Id**, Provenienz erhalten bei unveränderter Id, Leeren löscht | Service vergleicht vor der Mutation: `manual: entry.ContactId != request.ContactId`; bei unveränderter Id greift zusätzlich die Unverändert-Regel der Entität |
| MCP-Schreibpfad `fm_statement_draft_complete` (`FmStatementDraftCompleteTool.cs:571-586`, `ApplyEntryPlanAsync`) — füllt fehlende Entry-Felder (gap-fill), darunter `ContactId`, über `SaveEntryAllAsync` mit dem effektiven Wert | delegiert an `SaveEntryAllAsync` | **Manuell bei gefüllter/geänderter Id — fachlich gewünscht und ohne Zusatzcode gegeben:** Ein MCP-gap-fill ist eine explizite, vom aufrufenden Agenten belegte Zuordnungsentscheidung (der Agent wendet einen Vorschlag bewusst an); sie soll reklassifikationsfest sein wie eine manuelle Auswahl. Da der bisherige Kontakt bei einem gap-fill zwangsläufig von leer/abweichend auf die neue Id **wechselt**, greift die `SaveEntryAllAsync`-Regel „geänderte Id ⇒ manuell“ automatisch. Unverändert mitgesendete effektive Ids (kein Fill) behalten die bisherige Provenienz durch die Unverändert-Regel. | Kein Codeänderungsbedarf im Tool; die Provenienz entsteht durch die `SaveEntryAllAsync`-Regel. Nachweis über eigenen Integrationstest `ToolsCall_StatementDraftComplete_FillsContact_MarksManualAndSurvivesReclassification` (echtes `tools/call`: Kontaktlücke füllen → Reklassifikation → Kontakt und Kontierung bleiben erhalten). Risiko-Vermerk: Dadurch wird **jede** MCP-gefüllte Kontaktzuordnung reklassifikationsfest — das ist die bewusste Entscheidung, weil ein gap-fill kein Pipeline-Automatismus, sondern ein expliziter Auftrag ist. |
| `ParentAssignmentService.AssignContactToStatementDraftEntryAsync` (`ParentAssignmentService.cs:98-148`) — Kontakt-Neuanlage direkt aus dem Entry-Lookup (create-and-assign) | `AssignContactWithoutAccounting` | **Manuell** — nutzergetriggerte explizite Zuordnung. Der idempotente No-op bei bereits gleicher Id (`:126-136`) bleibt mutationsfrei und ändert die Provenienz nicht. Der Status wird wie bisher nicht kontiert; kontiert wird erst durch den anschließenden save-all-Fluss bzw. eine Reklassifikation mit manuellem Schutz | `AssignContactWithoutAccounting(createdId, manual: true)` |
| `ContactService.MergeAsync` (`ContactService.cs:362`) — Um­hängen aller Draft-Entries vom Quell- zum Zielkontakt | `AssignContactWithoutAccounting(target.Id)` | **Provenienz erhalten** — der Merge ändert nur die Ziel-Id, nicht die fachliche Art der ursprünglichen Zuordnung; ein manuell zugeordneter Eintrag bleibt nach dem Merge manuell | Flag vor Mutation lesen und explizit übergeben: `var manual = e.IsContactManual; e.AssignContactWithoutAccounting(target.Id, manual)` |
| `PostingReversalService` (`PostingReversalService.cs:281-285`) — Storno-Entwurf leitet Kontakt aus gebuchten Kontakt-Postings ab | `AssignContactWithoutAccounting` | **Automatisch** — systemgenerierte Vorbelegung ohne Benutzerentscheid; bleibt reklassifizierbar | Default `manual: false`, kein Codeänderungsbedarf |
| `StatementDraftService.BatchUpdate` (`StatementDraftService.BatchUpdate.cs:449-461`) — Massen-Statussetzung | `MarkAccounted(ent.ContactId.Value)` mit unveränderter Id | **Provenienz erhalten** — der Kontakt selbst wird nicht verändert; die Unverändert-Regel der Entität greift automatisch | Keine Änderung nötig; durch Entitätsregel abgesichert, Regressionstest |
| Split-Parent-Ausgleich `ReevaluateParentEntryStatusAsync` (`Classification.cs:128-139`) | `MarkAccounted`/`AssignContactWithoutAccounting` jeweils mit unveränderter Id | **Provenienz erhalten** — keine Kontaktänderung | Keine Änderung nötig; durch Entitätsregel abgesichert |
| Klassifikations-Pipeline (`TryAutoAssignContact`, inkl. `TryAutoCreateKnownContactAsync`) | alle automatischen Zuordnungen | **Automatisch** (`manual: false`); manuelle Schutzlogik wie im Ablauf beschrieben | Explizites `manual: false` an allen automatischen Mutationsstellen |
| `AutoInitializationService` (`:250,:270,:334,:354`) — Demo-/Initialisierungsdaten | `MarkAccounted` | **Automatisch** — seed/demo-generierte Daten ohne Benutzerentscheid | Default reicht; keine Änderung nötig |
| `SetupImportService` (`:890`) — Backup-Restore von Draft-Entries | `AssignContactWithoutAccounting(mappedC)` nach Konstruktion mit `dto.Status` | **Backup-Wert maßgeblich** — der importierte Wert `dto.IsContactManual` wird explizit übergeben (Default `false` bei Altbackups) | `entry.AssignContactWithoutAccounting(mappedC, manual: dto.IsContactManual)`; `AssignBackupDto` setzt das Feld zusätzlich direkt für den aggregatseitigen Importpfad |
| `StatementDraftService` Reset-Pfad (`:3064`) — Eintrag zurücksetzen | `ResetOpen` + `ClearContact` | **Provenienz gelöscht** — bewusstes Zurücksetzen durch den Benutzer | `ClearContact` setzt Flag zurück; keine Änderung nötig |

Weitere Mutationspfade von `ContactId` existieren produktiv nicht: Alle Schreibzugriffe laufen über die drei Domain-Methoden `MarkAccounted`, `AssignContactWithoutAccounting` und `ClearContact` bzw. über `AssignBackupDto` (direkter Feldkopiervorgang, wird um das Flag erweitert).

### Kandidatentransport an die Detailkarte

1. `GET api/statement-drafts/{draftId}/entries/{entryId}` lädt wie bisher Draft, Entry, Nachbarschafts-, Split- und Bankkontaktinformationen.
2. Zusätzlich ruft der Controller die neue read-only Service-Methode `GetEntryContactCandidatesAsync(draftId, entryId, ownerUserId, ct)` auf.
3. Die Service-Implementierung lädt den owner-gefilterten Draft/Entry, alle Kontakte des Owners und deren Aliase sowie Account-Bankkontakt und Self-Kontakt (invariant vorhanden).
4. Dieselbe zentrale `ContactMatcher.ResolveAssignment`-Entscheidung wie in der Pipeline wird ohne Mutation berechnet — identische Eingaben, identische Normalisierungsmodi, damit UI, Pipeline und MCP nicht auseinanderlaufen.
5. Nur bei `AmbiguousRecipient` oder `AmbiguousPaymentIntermediarySubject` werden die `AmbiguityCandidates` als `ContactCandidateDto` (`ContactId`, `Name`) zurückgegeben; sonst ist die Liste leer.
6. Der Controller setzt die Liste in der init-only Property `ContactCandidates` des `StatementDraftEntryDetailDto`. Das Feld ist bei keiner Mehrdeutigkeit ein leeres Array, nicht `null`.
7. Es werden keine Kontakt-, Alias- oder Entry-Daten verändert.
8. `IApiClient` und `ApiClient.StatementDrafts.cs` erhalten keine neue Methode und keine Signaturänderung: Das vorhandene `StatementDrafts_GetEntryAsync` deserialisiert das erweiterte DTO. Die Compile- und Integrationstests prüfen die Serialisierungskompatibilität.

Beteiligte Klassen/Komponenten: `StatementDraftsController`, `IStatementDraftService`, `StatementDraftService`, `ContactMatcher`, `StatementDraftEntryDetailDto`, `ContactCandidateDto`, `IApiClient`

### Empty-Query-Verhalten des Kontakt-Lookups

1. Der Anwender öffnet die Detailkarte eines Entries. `LoadAsync` cached das erweiterte Detail-DTO weiterhin in `_entryDetail`.
2. `GenericCardPage.OnLookupFocusAsync` ruft unverändert `Provider.QueryLookupAsync(field, string.Empty, 0, 10)` auf.
3. Das überschriebene `StatementDraftEntryCardViewModel.QueryLookupAsync` prüft: Lookup-Typ `Contact`, leerer/whitespace-only Query und `_entryDetail.ContactCandidates.Count > 0`. Die Kandidaten werden auch dann angeboten, wenn bereits ein Kontakt gesetzt ist, weil sie die relevanten Alternativen zur Korrektur einer Mehrdeutigkeit darstellen.
4. In diesem Fall werden ausschließlich die übergebenen Kandidaten unter Beachtung von `skip`/`take` als `LookupItem` zurückgegeben.
5. Fehlen Kandidaten oder wurde getippt, delegiert die Methode an `base.QueryLookupAsync`; die bisherige Freitextsuche und alphabetische generische Kontaktliste bleiben unverändert.
6. Die Auswahl eines Lookup-Eintrags nutzt den bestehenden Auswahl- und Speicherfluss; es entsteht keine neue UI-Aktion, kein Ribbon-Eintrag und keine neue sichtbare Ressource. Die Kontakt-Neuanlage aus dem Lookup (create-and-assign über `ParentAssignmentService`) bleibt unverändert verfügbar und gilt als manuelle Zuordnung.

Beteiligte Klassen/Komponenten: `GenericCardPage`, `StatementDraftEntryCardViewModel`, `BaseViewModel`, `CardField`, `LookupItem`, `ParentAssignmentService`

### Manuelle Kontaktauflösung und Schutz vor Reklassifikation

1. Die Auswahl im Lookup wird wie bisher über den atomaren `save-all`-Pfad oder den Einzelendpunkt gespeichert.
2. `SetEntryContactAsync` markiert eine nicht-leere Auswahl immer als manuell (`IsContactManual=true`) und kontiert den Entry. Leeren setzt Kontakt und Provenienz zurück.
3. `SaveEntryAllAsync` vergleicht den übermittelten Kontakt mit dem bisherigen Wert: Eine geänderte nicht-leere Kontakt-Id wird als manuell markiert; eine unveränderte Id behält ihre bisherige Provenienz, weil der atomare Speicherpfad nicht erkennen kann, ob der Benutzer denselben Wert bewusst bestätigt oder nur andere Felder bearbeitet hat (Scope-Ausschluss 7). Ein Wechsel auf leer löscht Kontakt und Provenienz.
4. Eine Kontakt-Neuanlage direkt aus dem Lookup (create-and-assign) markiert die Zuordnung serverseitig sofort als manuell; das nachfolgende save-all mit unveränderter Id erhält diese Provenienz durch die Unverändert-Regel.
5. Bei späterer Reklassifikation werden manuell markierte Kontakte nicht durch Namen-/Alias-Matching ersetzt und der Entry wird wieder als `Accounted` geführt. Die automatische Fremdbank-/Self-Umlenkung wird dabei nicht erneut angewendet; `IsCostNeutral` wird nur wiederhergestellt, wenn der manuell gewählte Kontakt der Self-Kontakt des Besitzers ist. Vorgemerkte Entries bleiben von jeder Kontaktmutation unberührt.
6. Automatische Zuordnungen bleiben weiterhin reklassifizierbar und werden bei neuer Mehrdeutigkeit entfernt; bei „kein Treffer“ bleiben sie mit zurückgesetztem Status bestehen.

Beteiligte Klassen/Komponenten: `StatementDraftService`, `ParentAssignmentService`, `StatementDraftEntry`, `StatementDraftSetContactRequest`, `StatementDraftSaveEntryAllRequest`

### MCP-Analyse eines Entwurfs

1. `FmStatementDraftAnalyzeHandler` lädt weiterhin read-only Kontakte, Aliase, Konto- und Entrydaten und wendet Record-Scope-Filterung an.
2. Statt `McpSuggestionMatching.MatchContactId` bildet der Handler die sichtbaren Kontakte als `ContactMatchSource` ab und ruft `ContactMatcher.ResolveAssignment` mit **verbindlich denselben Normalisierungsmodi wie die Pipeline** auf: `Recipient` für `RecipientName`, `PaymentSubject` (ohne Umlautumschreibung) für `Subject`. **Extern sichtbare Verhaltensänderung:** Der bisherige Analyzer normalisierte auch das Payment-Subject umlautbasiert (`FmStatementDraftAnalyzeTool.cs:270` über `McpSuggestionMatching.NormalizeSearchText`) und wich damit von der Pipeline ab; künftig sagt der Analyzer das tatsächliche Pipeline-Verhalten voraus. Für umlauthaltige Subjects kann der Analyzer daher andere (weniger „großzügige“) Subject-Vorschläge ausgeben als bisher — das ist gewollt und wird per Protokolltest mit umlauthaltigem Subject (`ToolsCall_StatementDraftAnalyze_UmlautSubject_UsesPipelineParity`) festgeschrieben.
3. Eindeutige Entscheidungen erzeugen wie bisher einen Kontaktvorschlag mit hoher Konfidenz und passendem `matchBasis` (`nameOrAlias`, `paymentIntermediarySubject`, `paymentIntermediaryFallback`, `foreignBankToSelf`, `emptyRecipientBankFallback`).
4. Mehrdeutige Entscheidungen erzeugen keinen Einzelvorschlag mit hoher Konfidenz. Stattdessen wird je Kandidat ein Kontaktvorschlag mit `confidence="low"`, `ambiguous=true` und einem Grund ausgegeben, der ausdrücklich sagt, dass die Pipeline nicht automatisch zuordnen würde. **Verbindlicher Negativvertrag:** Im Mehrdeutigkeitsfall wird zusätzlich **kein** `new_contact`-/Known-Contact-Neuanlagevorschlag ausgegeben — Pipeline-Parität, weil die Pipeline das Known-Contact-Auto-Create bei Mehrdeutigkeit unterdrückt; ein solcher Vorschlag würde die geforderte manuelle Eindeutigkeitsentscheidung über den MCP-Weg wieder automatisierbar machen. Nachweis: `DraftAnalyze_AmbiguousContactMatch_EmitsNoNewContactSuggestion` (Unit) und Assertion im Protokolltest `ToolsCall_StatementDraftAnalyze_AmbiguousMatch_EmitsLowConfidenceCandidates`.
5. `effectiveContactId` bleibt bei Mehrdeutigkeit leer; dadurch bleiben `missingAssignments` und nachgelagerte Security-/Sparplan-Heuristiken zur tatsächlichen Pipeline konsistent.
6. Es werden weiterhin keine Persistenzpfade (`ClassifyAsync`, `SetEntryContactAsync`, Buchung) aufgerufen.

Beteiligte Klassen/Komponenten: `FmStatementDraftAnalyzeHandler`, `ContactMatcher`, `McpRecordScopeFilter`

### MCP-Kontaktauflösung

1. `FmContactsSuggestTool` nutzt im resolution mode `ContactMatcher.FindCandidates` statt der replizierten First-Match-Methode — verbindlich im **Modus `Recipient`**, weil der resolution mode recipientartige Referenztexte auflöst und sein Ist-Verhalten den Referenztext umlaut-normalisiert (`FmContactsSuggestTool.cs:167` über `McpSuggestionMatching.NormalizeSearchText`); der Recipient-Modus ist damit exakt verhaltenswahrend. Nachweis: `ContactsSuggest_ResolutionMode_UmlautReference_ResolvesLikeBefore` (festgeschriebene Moduswahl für Umlaute/ß).
2. Bei genau einem Kandidaten bleibt der bisherige hochkonfidente `resolve_contact`-Vorschlag inklusive optionalem `add_alias`-Vorschlag erhalten; `MatchedByAlias` entscheidet, ob der Alias-Hinweis entfällt.
3. Bei mehreren Kandidaten wird je Kandidat ein `resolve_contact`-Vorschlag mit `confidence="low"` und `ambiguous=true` ausgegeben; es gibt dann weder einen `add_alias`-Vorschlag noch einen Known-Contact-Neuanlagevorschlag.
4. Ohne Kandidaten bleibt der bisherige Known-Contact-Fallback unverändert.

Beteiligte Klassen/Komponenten: `FmContactsSuggestTool`, `ContactMatcher`, `IKnownContactCatalog`

### Backup und Restore der Kontakt-Provenienz

1. `StatementDraftEntryBackupDto` erhält den trailing Default-Parameter `IsContactManual = false`.
2. `ToBackupDto()` exportiert den aktuellen Wert.
3. `AssignBackupDto()` setzt das Feld direkt (feldkopierender Vorgang wie die übrigen Felder) — maßgeblich für den aggregatseitigen Importpfad (`StatementDraft.AssignBackupDto` mit Entries).
4. Der v3-Importpfad in `SetupImportService` (konstruiert Entries direkt, ohne `AssignBackupDto`) übergibt beim Kontakt-Mapping `manual: dto.IsContactManual` explizit an `AssignContactWithoutAccounting`.
5. Alte Backups ohne dieses JSON-Feld deserialisieren über den Default als automatisch/nicht manuell.
6. Da keine neue Backup-Sektion entsteht, bleiben `RequiredDataProperties` und die Sektionsstruktur unverändert.

Beteiligte Klassen/Komponenten: `StatementDraftEntry`, `BackupService`, `SetupImportService`

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `FinanceManager.Domain.Contacts.ContactMatcher` | statischer Domain-Service | Zentrale reine Kontakt-Kandidatenermittlung und eindeutigkeitsbasierte Zuordnungsentscheidung für Pipeline, API und MCP inklusive der beiden Normalisierungsmodi. |
| `FinanceManager.Domain.Contacts.ContactMatchSource` | Datenmodellklasse / Value Object | Owner-agnostische, bereits gefilterte Eingabe eines Kontakts mit `ContactId`, `Name`, `Type`, `IsPaymentIntermediary` und zugehörigen Alias-Patterns. |
| `FinanceManager.Domain.Contacts.ContactMatchCandidate` | Datenmodellklasse / Value Object | Deduplizierter Kontaktkandidat mit internen Match-Metadaten (`MatchedByName`, `MatchedByAlias`, gematchte Muster). |
| `FinanceManager.Domain.Contacts.ContactAssignmentDecision` | Datenmodellklasse / Value Object | Ergebnis der Zweiphasen-/Sonderlogik: `Kind`, optionale Kontakt-Id, Kontierungsart, Kostenneutralität und Mehrdeutigkeitskandidaten. |
| `FinanceManager.Domain.Contacts.ContactAssignmentMatchKind` | Enum | Maschinenlesbare Entscheidungsart: `None`, `NameOrAlias`, `PaymentIntermediarySubject`, `PaymentIntermediaryFallback`, `ForeignBankToSelf`, `EmptyRecipientBankFallback`, `AmbiguousRecipient`, `AmbiguousPaymentIntermediarySubject`. |
| `FinanceManager.Domain.Contacts.ContactMatchNormalizationMode` | Enum | `Recipient` (lower + trimEnd + Umlautumschreibung) und `PaymentSubject` (lower + trimEnd, ohne Umlaute) — verhaltenswahrende Ist-Asymmetrie, zentral im Matcher. |
| `FinanceManager.Shared.Dtos.Contacts.ContactCandidateDto` | DTO | Rückwärtskompakter API-Transport eines Kandidaten mit `ContactId` und `Name`. |

## Änderungen an bestehenden Klassen

### `StatementDraftEntry` (Datenmodellklasse)

- **Neue Eigenschaften:** `IsContactManual` (`bool`, private setter) — unterscheidet explizite Benutzerzuordnung von automatischer Kontaktzuordnung.
- **Geänderte Methoden:** `MarkAccounted(Guid contactId, bool manual = false)` — Provenienzregel: `manual: true` setzt das Flag immer; bei geänderter Kontakt-Id wird der übergebene Wert übernommen; bei unveränderter Id und `manual: false` bleibt die bisherige Provenienz unverändert.
- **Geänderte Methoden:** `AssignContactWithoutAccounting(Guid contactId, bool manual = false)` — dieselbe Provenienzregel für Zuordnungen ohne Kontierungsstatusänderung.
- **Geänderte Methoden:** `ClearContact` — setzt zusätzlich `IsContactManual=false` zurück.
- **Unveränderte Methoden:** `ResetOpen` berührt weder Kontakt noch Provenienz (Ist, bleibt so).
- **Geänderte Methoden:** `ToBackupDto` / `AssignBackupDto` — Export bzw. direkte Übernahme von `IsContactManual`.
- **Geänderte Typen:** `StatementDraftEntryBackupDto` erhält trailing `IsContactManual = false` für Altbackup-Kompatibilität.

### `StatementDraftService.Classification` (teilweise Service-Klasse)

- **Geänderte Methoden:** `TryAutoAssignContact` — nutzt `ContactMatcher.ResolveAssignment`, überspringt manuelle Kontakte (Re-Kontierung mit `manual: true`; `IsCostNeutral` nur beim manuell gewählten Self-Kontakt wieder `true`, keine Fremdbank-/Self-Umlenkung), mutiert sonst nur noch anhand der reinen Entscheidung, alle automatischen Zuordnungen mit `manual: false`, und liefert die Entscheidung an den Aufrufer zurück.
- **Unverändertes Verhalten:** Der `IsAnnounced`-Skip vor `TryAutoAssignContact` bleibt bestehen; vorgemerkte Entries erfahren keine Kontaktmutation.
- **Entfernte/ersetzte Methoden:** `AssignContact` — die First-Match- und Mutationslogik entfällt; reine Suche liegt in `ContactMatcher`, Mutation bleibt in der Pipeline.
- **Geänderte Methoden:** `ClassifyInternalAsync` — wertet die zurückgegebene Entscheidung aus und unterdrückt Known-Contact-Auto-Create bei Mehrdeutigkeit.
- **Geänderte Methoden:** `TryAutoCreateKnownContactAsync` — ruft nach dem Ergänzen neuer Kontakte/Aliase dieselbe zentrale Entscheidung erneut auf.

### `StatementDraftService` (Service)

- **Neue Methoden:** Implementierung von `GetEntryContactCandidatesAsync` — lädt Draft/Entry, Kontakte, Aliase, Bankkontakt und Self-Kontakt owner-gefiltert, ruft `ContactMatcher.ResolveAssignment` ohne Mutation auf und gibt nur bei Mehrdeutigkeit Kandidaten zurück.
- **Geänderte Methoden:** `SetEntryContactAsync` — nicht-leere Kontaktsetzung ruft `MarkAccounted(id, manual: true)`; Leeren löscht Provenienz über `ClearContact`.
- **Geänderte Methoden:** `SaveEntryAllAsync` — vergleicht die Kontakt-Id vor der Mutation und ruft `MarkAccounted(id, manual: changed)`; Leeren löscht Provenienz.

### `ParentAssignmentService` (Service)

- **Geänderte Methoden:** `AssignContactToStatementDraftEntryAsync` — die create-and-assign-Zuordnung ruft `AssignContactWithoutAccounting(createdId, manual: true)`; der No-op-Pfad bei bereits gleicher Id bleibt mutationsfrei.

### `ContactService` (Service)

- **Geänderte Methoden:** `MergeAsync` — liest bei Draft-Entries vor dem Umhängen `IsContactManual` und übergibt es explizit an `AssignContactWithoutAccounting(target.Id, manual)`, damit die Provenienz den Merge überlebt.

### `SetupImportService` (Service)

- **Geänderte Methoden:** v3-Draft-Entry-Import — übergibt `manual: dto.IsContactManual` beim Kontakt-Mapping an `AssignContactWithoutAccounting`.

### `IStatementDraftService` (Interface)

- **Neue Methoden:** `GetEntryContactCandidatesAsync(Guid draftId, Guid entryId, Guid ownerUserId, CancellationToken ct)` — read-only Ermittlung der aktuellen Mehrdeutigkeitskandidaten eines owner-gefilterten Entries als `IReadOnlyList<ContactCandidateDto>`.

### `StatementDraftEntryDetailDto` (DTO)

- **Neue Eigenschaften:** `ContactCandidates` (`IReadOnlyList<ContactCandidateDto>`, init-only, Default leer) — rückwärtskompatible Erweiterung ohne Änderung der bestehenden positionalen Konstruktorparameter.

### `StatementDraftsController` (Controller)

- **Geänderte Methoden:** `GetEntryAsync` — ruft `GetEntryContactCandidatesAsync` auf und setzt `ContactCandidates` im Response-DTO. Keine neue Route und keine Änderung bestehender Parameter.

### `StatementDraftEntryCardViewModel` (ViewModel)

- **Neue Methoden:** Override `QueryLookupAsync` — liefert beim Kontakt-Lookup mit leerem Query vorhandene `_entryDetail.ContactCandidates`; sonst Delegation an die Basisklasse.

### `McpSuggestionMatching` (interne Hilfsklasse)

- **Entfernte/ersetzte Methoden:** `MatchContactId` und die kontaktspezifischen Replikate `NormalizeSearchText`/`AliasPatternMatches` werden nicht mehr verwendet bzw. entfallen, sobald beide MCP-Tools auf `ContactMatcher` umgestellt sind.
- **Unveränderte Methoden:** `NormalizeUmlauts`, `NormalizeForSecurityMatch` und `RemoveWhitespace` bleiben für Security-/Sparplan-Repliken bestehen; Kommentare werden von „faithful replica der Kontaktlogik“ auf den verbleibenden Zweck präzisiert.

### `FmStatementDraftAnalyzeHandler` (MCP-Tool)

- **Geänderte Methoden:** `InvokeAsync` — ersetzt die First-Match-Nachbildung durch `ContactMatcher.ResolveAssignment` und gibt bei Mehrdeutigkeit niedrigkonfidente, als `ambiguous` markierte Kandidatenvorschläge statt einer automatischen Einzelzuordnung aus.

### `FmContactsSuggestTool` (MCP-Tool)

- **Geänderte Methoden:** `BuildResolutionSuggestionsAsync` — nutzt `ContactMatcher.FindCandidates`; bei Mehrdeutigkeit werden alle Kandidaten niedrigkonfident und als `ambiguous` markiert ausgegeben, bei Eindeutigkeit bleibt das bisherige Ergebnis erhalten.

### `EnumCoverageTests` (Testklasse)

- **Neue Tests:** Coverage für alle Mitglieder der neuen Enums `ContactAssignmentMatchKind` und `ContactMatchNormalizationMode` gemäß Projektregel.

## Datenbankmigrationen

| Migrationsname | Betroffene Tabellen/Spalten | Beschreibung der Änderung |
|----------------|----------------------------|---------------------------|
| `AddStatementDraftEntryContactManual` | `StatementDraftEntries.IsContactManual` (`bit`/`INTEGER`, nicht null, Default `false`) | Persistiert die Provenienz der Kontaktzuordnung. Erzeugung ausschließlich per `dotnet ef migrations add AddStatementDraftEntryContactManual --project FinanceManager.Infrastructure --startup-project FinanceManager.Web`; keine manuell geschriebene Migration und kein manueller Backfill. |

Kandidaten werden nicht persistiert; dafür gibt es keine Tabelle, Spalte oder Migration.

## Validierungsregeln

Externe Schnittstellen erhalten keine neue Eingabe mit verändertem Wertebereich. Die bestehende Kontakt-Id-Validierung in `SetEntryContactAsync` und `SaveEntryAllAsync` bleibt unverändert. Interne Domainregeln des Matchers:

| Feld / Objekt | Regel | Fehlerfall |
|---------------|-------|------------|
| `ContactMatchSource.ContactId` | `Guid.Empty` wird nicht als Kandidat akzeptiert. | Die betroffene Kontaktquelle wird beim Matching ignoriert. |
| `ContactMatchSource.Name` | Leere oder whitespace-only Namen erzeugen keinen Contains-Treffer. | Kein Fehler; nur kein Namensmatch. |
| Alias-Pattern | Leere oder whitespace-only Muster werden ignoriert. | Kein Fehler; nur kein Aliasmatch. |
| Suchtext | Leerer oder whitespace-only Suchtext erzeugt keine Namen-/Alias-Kandidaten (bewusste Minimalabweichung: kein Catch-all-Wildcard-Treffer auf leerem Recipient). | Kein Fehler; Empty-Recipient-Bank-Fallback wird separat geprüft. |
| `ContactCandidateDto.ContactId` / `Name` | Serverseitig nur nicht-leere Kontakt-Ids und vorhandene Anzeigenamen ausgeben. | Verletzung ist ein Serverfehler und durch Unit-/Integrationstests ausgeschlossen. |

Feldkonventionen der geänderten Ausgaben:

| Feld | Konvention |
|------|------------|
| `StatementDraftEntryDetailDto.ContactCandidates` | Immer ein Array; leer bedeutet „keine aktuelle Mehrdeutigkeit bzw. keine anzuzeigenden Kandidaten“, nicht „Endpunkt nicht implementiert“. Die Reihenfolge ist alphabetisch deterministisch. |
| `ContactCandidateDto.ContactId` | Nicht leere GUID eines owner-eigenen Kontakts; niemals `null`. |
| `ContactCandidateDto.Name` | Aktueller Anzeigename des Kontakts; niemals `null`. |
| MCP `proposedContactId` | Bei Kontaktkandidaten konkret gesetzt; es gibt keinen Mehrfachvorschlag ohne Ziel-Id. |
| MCP `ambiguous` | Nullable boolean nach dem bestehenden Vorschlagsmuster: `true` nur bei Mehrdeutigkeit; bei eindeutigen Vorschlägen `null` bzw. weggelassen, nicht `false`. |
| MCP `confidence` | `low` für Mehrdeutigkeitskandidaten, `high` nur für eine eindeutige automatische Zuordnung. |

## Konfigurationsänderungen

Keine. Es werden auch keine neuen Drittanbieter-Pakete oder Paketversionsänderungen benötigt.

## Seiteneffekte und Risiken

- **Automatische Kontaktbelegung:** Einträge mit mehreren bisher implizit „gewürfelten“ Trefferkontakten werden künftig seltener automatisch kontiert. Das ist die gewünschte fachliche Wirkung, kann aber Import-/Buchungs-Happy-Paths beeinflussen, deren Testdaten zufällig mehrdeutig sind.
- **Known-Contact-Auto-Create:** Bei Mehrdeutigkeit entsteht kein neuer Katalogkontakt und keine neue Aliaszuordnung. Das verhindert Automatikumgehung, kann aber in solchen Fällen zusätzliche manuelle Arbeit bedeuten.
- **Reklassifikation:** Alte automatische First-Match-Zuordnungen werden bei erkannter Mehrdeutigkeit entfernt — außer an vorgemerkten Entries, deren Kontakte die Pipeline nie anfasst. Manuelle Zuordnungen sind nur nach Rollout zuverlässig als solche erkennbar; Altdaten tragen den Default `false`. Direkte Buchungswirkung des Schutzpfads: Bei einem manuell gewählten Self-Kontakt wird `IsCostNeutral` nach dem Reset wieder auf `true` gesetzt; bei jedem anderen manuell gewählten Kontakt — auch einem Bankkontakt — bleibt es `false`, weil die manuelle Kontaktwahl nicht auf Self umgelenkt wird.
- **Zahlungsdienstleister:** Mehrdeutige Subjects führen künftig nicht mehr zu einem zufälligen Endkontakt und auch nicht zur Intermediary-Zuordnung, sondern zu einem offenen Entry. Der bisherige Intermediary-Fallback bleibt nur bei fehlendem Subject-Treffer erhalten.
- **MCP-Vertrag:** Bei Mehrdeutigkeit erscheinen mehrere niedrigkonfidente Kontaktvorschläge statt eines hochkonfidenten, und es erscheint kein `new_contact`-Vorschlag. Clients, die genau einen Kontaktvorschlag erwarten, müssen `ambiguous=true` berücksichtigen; die Feldwerte bleiben jedoch im bisherigen Vorschlagsformat.
- **MCP-Analyzer-Verhaltensänderung Payment-Subject:** `fm_statement_draft_analyze` wertet das Payment-Subject künftig pipeline-paritär **ohne** Umlautumschreibung des Suchtexts aus (bisher umlaut-normalisiert, `FmStatementDraftAnalyzeTool.cs:270`). Für umlauthaltige Subjects können dadurch Subject-Kontaktvorschläge entfallen oder anders ausfallen als bisher. Das ist eine bewusste, extern sichtbare Korrektur zugunsten der Pipeline-Parität (der Analyzer soll die Pipeline vorhersagen, nicht großzügiger sein) und wird durch den Protokolltest `ToolsCall_StatementDraftAnalyze_UmlautSubject_UsesPipelineParity` abgesichert.
- **MCP-Schreibpfad `fm_statement_draft_complete`:** Jede per gap-fill gesetzte Kontaktzuordnung wird durch die `SaveEntryAllAsync`-Regel „geänderte Id ⇒ manuell“ reklassifikationsfest. Das ist die bewusste Provenienzentscheidung (expliziter Agentenauftrag statt Pipeline-Automatik, siehe Provenienz-Tabelle), bedeutet aber, dass MCP-gefüllte Kontakte künftig nicht mehr durch Stammdatenverbesserungen automatisch korrigiert werden.
- **Performance:** Der Matcher sammelt alle Treffer statt beim ersten abzubrechen. Die Größenordnung bleibt linear über Kontakte und Aliasmuster; es entstehen keine zusätzlichen Datenbankabfragen in der Pipeline. Der Detail-Endpunkt führt dieselbe kleine In-memory-Prüfung zusätzlich aus.
- **Backup:** Neue Backups enthalten `IsContactManual`; alte Backups bleiben über Default-Wert lesbar. Eine fehlende Erweiterung würde Benutzerprovenienz beim Restore verlieren und ist daher explizit testpflichtig. Besonderheit: Der v3-Importpfad nutzt für Entries nicht `AssignBackupDto`, sondern die manuelle Konstruktion — beide Pfade müssen das Flag übernehmen.
- **Security-/Sparplan-Heuristiken:** Weil bei Mehrdeutigkeit kein Kontakt gesetzt ist, können sich nachgelagerte Heuristiken anders verhalten als bei einem zufälligen Ersttreffer. Das ist Teil der bewussten Pipeline-Parität und wird durch MCP ebenso vorhergesagt.
- **Leerer Recipient + Catch-all-Alias:** Die bewusste Minimalabweichung (kein Wildcard-Treffer auf leerem Suchtext) betrifft nur Stammdaten mit Vollwildcard-Alias auf Einträgen ohne Empfänger und ohne Bankkontakt — praktisch nicht vorhanden und fachlich nicht sinnvoll.
- **SDK-Blockade:** Auf dem aktuellen Entwicklungsrechner ist nur .NET SDK `11.0.101` installiert, während `global.json` `10.0.100` mit `latestFeature` verlangt. Ohne Installation eines kompatiblen .NET-10-SDKs sind Build, Migration und Tests lokal nicht ausführbar; dies darf bei der Umsetzung nicht als grüne Verifikation ausgegeben werden.
- **Querschnittsliste:** `inventory/querschnitt.md` existiert nicht; daher gibt es keine einzeln zu migrierenden Querschnittsfundstellen.

## Umsetzungsreihenfolge

1. **Verifikationsumgebung vorbereiten**
   - Voraussetzungen: Keine Repo-Voraussetzung; administrativer Zugriff bzw. ein bereits installiertes kompatibles SDK auf dem Ausführungsrechner.
   - Beschreibung: `dotnet --list-sdks` prüfen. Fehlt ein .NET-10-SDK im 10.0.1xx-Featureband, dieses installieren, ohne `global.json` oder das Repo zu verändern. Kann es nicht installiert werden, dürfen Build-, Migrations- und Testschritte nicht als ausgeführt behauptet werden; das Defizit ist im Ergebnis explizit zu dokumentieren und CI wird zur verbindlichen Verifikation.

2. **Zentrale Matching-Domain einführen**
   - Voraussetzungen: .NET-10-SDK für Compile-Nachweis; vorhandene `ContactType`- und Umlaut-Normalisierung (`PostingTypeEvaluator.NormalizeUmlauts`) im Domain-Projekt.
   - Beschreibung: `ContactMatchSource`, `ContactMatchCandidate`, `ContactAssignmentDecision`, `ContactAssignmentMatchKind`, `ContactMatchNormalizationMode` und `ContactMatcher` anlegen. Die Normalisierungssemantik exakt wie spezifiziert implementieren (Recipient- vs. Subject-Modus, umlaut-normalisierte Kontaktnamen, nicht normalisierte Alias-Patterns, verankerte Wildcards, whitespace-freier Zweitpass). Matcher-Matrix durch direkte Unit-Tests absichern — einschließlich der Normalisierungs-Nebenläufigkeiten (Umlaute/ß, Groß-/Kleinschreibung, Trim, whitespace-freier Pass, Wildcard-Semantik, getrennt für beide Modi).

3. **Kontakt-Provenienz im Datenmodell und Backup ergänzen**
   - Voraussetzungen: .NET-10-SDK und EF-Tools aus Schritt 1.
   - Beschreibung: `IsContactManual` an `StatementDraftEntry` ergänzen, Provenienzregel (manual-Parameter mit Unverändert-Klausel) in `MarkAccounted`/`AssignContactWithoutAccounting` einbauen, `ClearContact` erweitern, Backup-DTO/Export/Import (beide Importpfade: `AssignBackupDto` und v3-Konstruktionspfad in `SetupImportService`) erweitern und die EF-Migration per vorgegebenem `dotnet ef migrations add`-Kommando erzeugen. Backup-/Altbackup-Tests ergänzen; der Roundtrip-Test wird mit `replaceExisting: true` ausgeführt und deckt dadurch sowohl den v3-Konstruktionspfad als auch den anschließenden Apply-Pfad über `AssignBackupDto` ab.

4. **Provenienz an den nutzergetriggerten Mutationspfaden verankern**
   - Voraussetzungen: Schritt 3 abgeschlossen.
   - Beschreibung: `SetEntryContactAsync` (`manual: true`), `SaveEntryAllAsync` (Id-Vergleich, `manual: changed`), `ParentAssignmentService.AssignContactToStatementDraftEntryAsync` (`manual: true`) und `ContactService.MergeAsync` (Provenienz lesen und explizit weiterreichen) anpassen. Service-Tests je Pfad, inklusive Merge-Provenienzerhalt und create-and-assign-Reklassifikationsschutz.

5. **Pipeline auf zentrale Eindeutigkeitslogik umstellen**
   - Voraussetzungen: Schritte 2 und 3 abgeschlossen.
   - Beschreibung: `TryAutoAssignContact` und `ClassifyInternalAsync` umbauen, alte `AssignContact`-First-Match-Logik entfernen, manuelle Kontakte schützen (Re-Kontierung ohne Fremdbank-/Self-Umlenkung; `IsCostNeutral` nur beim manuell gewählten Self-Kontakt wiederherstellen), `IsAnnounced`-Skip unverändert lassen, Mehrdeutigkeit ohne Kontaktbelegung umsetzen (nicht manuelle Zuordnung entfernen) und Known-Contact-Auto-Create bei Mehrdeutigkeit unterdrücken. Klassifikations-Unit-Tests für alle Kernfälle ergänzen — inklusive „kein Treffer behält automatische Zuordnung mit Reset-Status“, vorgemerkter Entry und der drei Kostenneutralitätsfälle manueller Kontakte (Self `true`, Nicht-Self `false`, Bankkontakt `false` ohne Umlenkung).

6. **Kandidaten-Abfrage und Detail-API erweitern**
   - Voraussetzungen: Schritt 2 abgeschlossen.
   - Beschreibung: `ContactCandidateDto`, init-only `ContactCandidates` im Detail-DTO, `IStatementDraftService.GetEntryContactCandidatesAsync`, dessen owner-gefilterte Implementierung und die Befüllung in `StatementDraftsController.GetEntryAsync` umsetzen. Integrationstest des Detail-GET hinzufügen.

7. **Entry-Card-Lookup erweitern**
   - Voraussetzungen: Schritt 6 abgeschlossen.
   - Beschreibung: `QueryLookupAsync` im `StatementDraftEntryCardViewModel` überschreiben. Nur Empty-Query plus vorhandene Kandidaten liefern die Kandidatenliste; alle anderen Fälle delegieren an die generische Basissuche. ViewModel-Tests ergänzen. Keine neuen Ribbon-Einträge, Ressourcen oder root-relativen Pfade.

8. **MCP-Tools auf zentrale Logik umstellen**
   - Voraussetzungen: Schritt 2 abgeschlossen.
   - Beschreibung: `FmStatementDraftAnalyzeHandler` und `FmContactsSuggestTool` auf `ContactMatcher` umstellen, Kontaktreplikate aus `McpSuggestionMatching` entfernen, Ausgabe bei Mehrdeutigkeit als niedrigkonfidente Kandidaten mit `ambiguous=true` implementieren und MCP-Tests ergänzen/aktualisieren.

9. **MCP-Protokollabnahme über echte `tools/call`-Integrationstests**
   - Voraussetzungen: Schritt 8 abgeschlossen; vorhandene Infrastruktur `FinanceManager.Tests.Integration/McpIntegrationTestBase.cs` und `McpEndpointTests.cs` mit `tools/call`-Aufrufen gegen die echte MCP-Endpunkt-Pipeline.
   - Beschreibung: Integrationstests in `FinanceManager.Tests.Integration` ergänzen, die `fm_statement_draft_analyze` und den resolution mode von `fm_contacts_suggest` über echte `tools/call`-Protokollaufrufe gegen geseedete Kontakte/Entries abnehmen: (a) Mehrdeutigkeitsfall — mehrere niedrigkonfidente Kandidaten mit `ambiguous=true`, kein hochkonfidenter Einzelvorschlag **und kein `new_contact`-/Known-Contact-Vorschlag**; (b) eindeutiger Happy Path mit hochkonfidentem Vorschlag; (c) Domain-Randwerte — Kontaktname als Teilstring eines anderen Kontakts und Wildcard-Kollision zweier Kontakte; (d) Pipeline-Parität des Payment-Subject-Modus mit umlauthaltigem Subject; (e) Schreibpfad `fm_statement_draft_complete` — Kontaktlücke per `tools/call` füllen, danach Reklassifikation auslösen und prüfen, dass Kontakt und Kontierung erhalten bleiben (manuelle Provenienz durch den save-all-Id-Vergleich). Die Seed-Daten werden pro Test owner-isoliert angelegt; die Tests prüfen zusätzlich die Persistenzinvariante (keine Datenmutation durch die read-only Aufrufe).

10. **End-to-end-Nachweis und Regressionen**
    - Voraussetzungen: Schritte 1–9 abgeschlossen; .NET-10-SDK und Playwright-Testumgebung verfügbar.
    - Beschreibung: Neue Playwright-Tests für Kandidatenanzeige, getippte Suche, generischen Fallback, Reklassifikationsschutz (normaler offener Entry), vorgemerkten Entry und create-and-assign-Provenienz schreiben; die indirekt betroffenen Bestandssuiten explizit prüfen: `StatementDraftSecurityClassificationTests` und die Status-Darstellungs-E2E-Tests unter `FinanceManager.Tests.E2E/Tests/StatementDrafts/*`; anschließend relevante Unit-, Integrations- und E2E-Suiten CI-äquivalent ausführen. Bei Fehlschlag sofort diagnostizieren statt blind zu warten.

11. **Abschlussprüfung Projektregeln**
    - Voraussetzungen: Alle Implementierungsschritte abgeschlossen.
    - Beschreibung: Diff auf `OwnerUserId`-Filterung, Backup-Vollständigkeit, Enum-Coverage, root-relative Pfade, unbeabsichtigte Ribbon-/Ressourcenänderungen und positionsabhängige DTO-Konstruktionen prüfen. Testergebnisse bzw. das SDK-Defizit dokumentieren.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `FindCandidates_TwoNameMatches_ReturnsDistinctSortedCandidates` | `FinanceManager.Tests/Contacts/ContactMatcherTests.cs` | Zwei Contains-Namens-Treffer werden beide gesammelt, dedupliziert und alphabetisch sortiert. |
| `FindCandidates_SameContactViaNameAndAlias_CountsOnce` | `ContactMatcherTests` | Ein Kontakt über Name und Alias ist ein einziger Kandidat und damit nicht mehrdeutig. |
| `FindCandidates_ConflictingAliasPatterns_ReturnsAllOwners` | `ContactMatcherTests` | Wildcard-Kollisionen unterschiedlicher Kontakte in beiden Alias-Pässen werden erkannt. |
| `FindCandidates_BlankInputOrPattern_ReturnsNoMatch` | `ContactMatcherTests` | Leere Suchtexte, Namen und Alias-Muster erzeugen keine Treffer — inklusive der Festlegung, dass ein Catch-all-Alias `*` auf leerem Suchtext nicht matcht. |
| `FindCandidates_RecipientMode_NormalizesUmlauts` | `ContactMatcherTests` | Im Recipient-Modus matcht ein umlauthaltiger Suchtext einen Kontakt, dessen Name ASCII-Umschreibung enthält (und umgekehrt), weil beide Seiten umlaut-normalisiert werden; ß→ss; Groß-/Kleinschreibung irrelevant; führende/abschließende Leerzeichen per `TrimEnd`/Vergleich behandelt wie im Ist. |
| `FindCandidates_SubjectMode_DoesNotNormalizeUmlautsInSearchText` | `ContactMatcherTests` | Ist-Asymmetrie testpflichtig: Im Subject-Modus matcht ein umlauthaltiger Suchtext einen umlaut-normalisiert verglichenen Kontaktnamen **nicht** über den Namen (verhaltenswahrend); ein exakt passender Alias (Patterns werden nicht umlaut-normalisiert) matcht dagegen. |
| `FindCandidates_AliasWhitespaceSecondPass_Matches` | `ContactMatcherTests` | Der whitespace-freie Zweitpass findet Aliastreffer, die der erste Pass wegen Leerzeichen nicht findet; Patterns sind verankert (`^…$`), `*`/`?` wirken als Wildcards, Regex-Sonderzeichen im Pattern sind literal. |
| `ResolveAssignment_AmbiguousRecipient_DoesNotEvaluateSubject` | `ContactMatcherTests` | Mehrere Recipient-Kandidaten unterdrücken die Payment-Zweitphase. |
| `ResolveAssignment_PaymentIntermediarySubjectVariants` | `ContactMatcherTests` | Eindeutiges Subject, fehlendes Subject und mehrdeutiges Subject erzeugen die festgelegten drei Ergebnisse (kontiert/unkontiert je nach Intermediary-Eigenschaft des Treffers; Fallback unkontiert; mehrdeutig ohne jede Zuordnung). |
| `ResolveAssignment_BankAndSelfRules_Preserved` | `ContactMatcherTests` | Direkter Self-Treffer (kostenneutral), Fremdbank-Umlenkung (kostenneutral auf Self) und Empty-Recipient-Bank-Fallback bleiben bestehen. |
| `ResolveAssignment_NoBankContactOnAccount_NoFallbackAndNoForeignBankRedirect` | `ContactMatcherTests` | Fehlender Bankkontakt am Konto (`bankContactId=null`): Der Empty-Recipient-Fallback entfällt und ein Fremdbank-Treffer wird direkt statt umgelenkt kontiert — exakt das Ist-Verhalten. |
| `ContactAssignmentMatchKind_HasExpectedMembers` / `ContactMatchNormalizationMode_HasExpectedMembers` | `FinanceManager.Tests/Common/EnumCoverageTests.cs` | Vollständige Enum-Memberlisten gemäß Projektregel. |
| `Entry_MultipleContactNameMatches_NotAssigned` | `FinanceManager.Tests/Statements/StatementDraftClassificationTests.cs` | Otto.de/Westlotto-Muster: kein `ContactId`, Status nicht `Accounted`. |
| `Entry_NameAndAliasOfDifferentContacts_NotAssigned` | `StatementDraftClassificationTests` | Gemeinsame Namen-/Alias-Konkurrenz erzeugt Mehrdeutigkeit. |
| `Entry_SameContactNameAndAlias_IsAssigned` | `StatementDraftClassificationTests` | Deduplikation desselben Kontakts erhält die Automatik. |
| `Entry_PaymentIntermediary_AmbiguousSubject_NotAssigned` | `StatementDraftClassificationTests` | Mehrere Endkontakte im Subject führen weder zum ersten Endkontakt noch zur Intermediary-Zuordnung. |
| `Entry_AmbiguousMatch_DoesNotAutoCreateKnownContact` | `StatementDraftClassificationTests` | Known-Contact-Auto-Create wird bei Mehrdeutigkeit unterdrückt. |
| `Reclassify_AutomaticFirstMatch_RemovedWhenLaterAmbiguous` | `StatementDraftClassificationTests` | Eine alte automatische Zuordnung wird nach Hinzukommen eines zweiten Treffers entfernt. |
| `Reclassify_NoMatch_KeepsAutomaticContact_ResetsStatus_NoAutoCreate` | `StatementDraftClassificationTests` | Reklassifikationsfall „kein Treffer“: Bei umbenanntem/entferntem Treffer-Stammdatum bleibt `ContactId` unverändert erhalten, der Status folgt dem Reset (`Open` statt `Accounted`) und es wird **kein** Known-Contact-Auto-Create ausgelöst, weil der Kontakt gesetzt ist. |
| `Reclassify_ManualContact_IsPreservedAndAccounted` | `StatementDraftClassificationTests` | Nach expliziter manueller Kontaktsetzung ändert eine Reklassifikation weder Kontakt noch `Accounted`-Status; Basisschutz unabhängig vom Kontakttyp. |
| `Reclassify_ManualSelfContact_RestoresCostNeutral` | `StatementDraftClassificationTests` | Manuell gewählter Self-Kontakt des Besitzers: Kontakt und `Accounted`-Status bleiben erhalten und `IsCostNeutral` ist nach der Reklassifikation wieder `true`. |
| `Reclassify_ManualNonSelfContact_LeavesCostNeutralFalse` | `StatementDraftClassificationTests` | Manuell gewählter normaler Kontakt (Person/Organisation): Kontakt und `Accounted`-Status bleiben erhalten, `IsCostNeutral` bleibt `false`. |
| `Reclassify_ManualBankContact_IsNotRedirectedAndNotCostNeutral` | `StatementDraftClassificationTests` | Manuell gewählter Bankkontakt — konkret als Fremdbank mit vorhandenem Bankkontakt am Konto geseedet: die Kontakt-Id wird nicht auf den Self-Kontakt umgelenkt, der Entry bleibt auf dem manuell gewählten Bankkontakt kontiert und `IsCostNeutral` bleibt `false`. |
| `Reclassify_AnnouncedEntry_PreservesContactAndAnnouncedStatus` | `StatementDraftClassificationTests` | Vorgemerkter Entry mit gesetztem (manuellem) Kontakt: Reklassifikation verändert weder Kontakt noch Provenienz; der Status ist danach wieder `Announced` statt `Accounted`; keine Auto-Zuordnung, keine Mehrdeutigkeits-Entfernung. |
| `SaveEntryAll_UnchangedContact_PreservesManualFlag` | `FinanceManager.Tests/Statements/StatementDraftServiceTests.cs` | Das atomare Speichern anderer Felder verwandelt eine manuelle Zuordnung nicht in eine automatische. |
| `SaveEntryAll_UnchangedContact_PreservesAutomaticFlag` | `StatementDraftServiceTests` | Scope-Ausschluss 7 testpflichtig: Das atomare Speichern anderer Felder bei automatisch zugeordnetem Kontakt mit unveränderter Id verwandelt die Zuordnung **nicht** in eine manuelle. |
| `SaveEntryAll_ChangedContact_MarksManual` | `StatementDraftServiceTests` | Der fachlich zentrale Mehrdeutigkeits-Auflösungspfad: save-all mit **geänderter** nicht-leerer Kontakt-Id setzt `IsContactManual=true` und kontiert den Entry. |
| `SaveEntryAll_ClearedContact_ResetsManualFlag` | `StatementDraftServiceTests` | Leeren der Kontakt-Id über save-all löscht Kontakt und setzt `IsContactManual=false` zurück; der Entry ist danach wieder automatisch reklassifizierbar. |
| `SetEntryContact_SetsManualFlag_AndClearResetsIt` | `StatementDraftServiceTests` | Provenienz des Einzelendpunkts — inklusive der Festlegung, dass selbst die unveränderte Id hier als manuell gilt. |
| `CreateAndAssign_Contact_MarksManual_AndSurvivesReclassification` | `FinanceManager.Tests` (Service-Ebene über `ParentAssignmentService` plus `StatementDraftService`-Klassifikation, z. B. in `StatementDraftServiceTests` oder eigener `ParentAssignmentServiceTests`) | Create-and-assign aus dem Lookup: `TryAssignAsync` für `statement-drafts/entries:contacts` setzt `IsContactManual=true`; eine anschließende Reklassifikation behält Kontakt und kontiert. Zusätzlich: Der idempotente No-op bei bereits gleicher Id verändert die Provenienz nicht. |
| `ContactMerge_PreservesManualProvenance_OnTargetContact` | `FinanceManager.Tests/Contacts/ContactServiceTests` (bzw. vorhandene Merge-Testklasse) | Ein manuell zugeordneter Draft-Entry bleibt nach dem Merge seines Kontakts auf den Zielkontakt manuell (`IsContactManual=true` mit neuer Id) und übersteht eine Reklassifikation; ein automatisch zugeordneter bleibt automatisch. |
| `PostingReversal_DerivedContact_IsAutomatic` | vorhandene Reversal-Testklasse ergänzen | Der aus Buchungspostings abgeleitete Kontakt eines Storno-Entwurfs trägt `IsContactManual=false` und bleibt reklassifizierbar. |
| `BatchUpdate_AccountedStatusChange_PreservesContactProvenance` | `StatementDraftServiceTests` bzw. vorhandene BatchUpdate-Tests | Die Massen-Statussetzung auf `Accounted` mit unveränderter Kontakt-Id ändert die Provenienz nicht (manuell bleibt manuell, automatisch bleibt automatisch). |
| `BackupRestore_ContactManualFlag_RoundTrip` | `FinanceManager.Tests/Infrastructure/BackupRestoreCoverageTests.cs` | `IsContactManual` übersteht Export/Import mit remappter Kontakt-Id. Der Import wird mit `replaceExisting: true` ausgeführt, sodass derselbe Roundtrip sowohl den v3-Konstruktionspfad als auch den anschließenden Apply-Pfad über `AssignBackupDto` abdeckt. |
| `BackupImport_OldPayloadWithoutContactManual_DefaultsFalse` | `BackupRestoreCoverageTests` | Altbackup ohne neues Feld bleibt lesbar und importiert `false`. |
| `GetEntryContactCandidatesAsync_ReturnsOnlyOwnerCandidates` | `StatementDraftServiceTests` oder neue Service-Testklasse | Kandidaten werden owner-gefiltert geladen und bei Mehrdeutigkeit zurückgegeben. |
| `GetEntryContactCandidatesAsync_EmptyForUniqueOrNoMatch` | dieselbe | Leeres Array statt `null` bei eindeutigem/keinem Treffer. |
| `StatementDrafts_GetEntry_IncludesContactCandidates` | `FinanceManager.Tests.Integration/ApiClient/ApiClientStatementDraftsTests.cs` | Vollständiger API-Transport und Deserialisierung des Detail-DTO. |
| `QueryLookupAsync_EmptyQuery_ReturnsEntryCandidates` | `FinanceManager.Tests/ViewModels/StatementDraftEntryCardViewModelTests.cs` | Kandidaten ersetzen die generische Liste beim Fokussieren. |
| `QueryLookupAsync_TypedQuery_UsesGenericContactSearch` | `StatementDraftEntryCardViewModelTests` | Freitextsuche bleibt unverändert. |
| `QueryLookupAsync_NoCandidates_FallsBackToGenericContacts` | `StatementDraftEntryCardViewModelTests` | Empty-Query-Fallback. |
| `DraftAnalyze_AmbiguousContactMatch_EmitsLowConfidenceCandidates_WithoutPersisting` | `FinanceManager.Tests/Mcp/McpSuggestionToolsTests.cs` | Kein hochkonfidenter Einzelvorschlag, `ambiguous=true`, keine Persistenzaufrufe. |
| `ContactsSuggest_ResolutionMode_AmbiguousMatch_EmitsCandidates` | `McpSuggestionToolsTests` | Mehrere niedrigkonfidente Kandidaten statt First-Match/add-alias/Known-Contact. |
| `ToolsCall_StatementDraftAnalyze_AmbiguousMatch_EmitsLowConfidenceCandidates` | `FinanceManager.Tests.Integration/McpStatementDraftContactAmbiguityTests.cs` (neu, auf `McpIntegrationTestBase` aufbauend) | Echte `tools/call`-Protokollabnahme von `fm_statement_draft_analyze` gegen geseedete mehrdeutige Kontakte/Entries: mehrere Kandidaten mit `confidence="low"` und `ambiguous=true`, kein hochkonfidenter Einzelvorschlag, **kein `new_contact`-/Known-Contact-Vorschlag**, keine Datenmutation. |
| `ToolsCall_StatementDraftAnalyze_UniqueMatch_EmitsHighConfidenceSuggestion` | `McpStatementDraftContactAmbiguityTests` | Echte `tools/call`-Abnahme des eindeutigen Happy Path gegen geseedete Kontakte: genau ein hochkonfidenter Kontaktvorschlag mit passendem `matchBasis`. |
| `ToolsCall_StatementDraftAnalyze_SubstringNameAndWildcardCollision_Handled` | `McpStatementDraftContactAmbiguityTests` | Domain-Randwerte über das echte Protokoll: Kontaktname als Teilstring eines anderen Kontakts sowie kollidierende Wildcard-Aliasmuster zweier Kontakte erzeugen Mehrdeutigkeit statt Einzelzuordnung. |
| `ToolsCall_ContactsSuggest_ResolutionMode_AmbiguousMatch_EmitsCandidates` | `McpStatementDraftContactAmbiguityTests` | Echte `tools/call`-Abnahme des resolution mode von `fm_contacts_suggest` im Mehrdeutigkeitsfall: alle Kandidaten niedrigkonfident mit `ambiguous=true`, kein `add_alias`- und kein Known-Contact-Neuanlagevorschlag. |
| `DraftAnalyze_AmbiguousContactMatch_EmitsNoNewContactSuggestion` | `McpSuggestionToolsTests` | Verbindlicher Negativvertrag des Analyzers: Bei Mehrdeutigkeit erscheint neben den niedrigkonfidenten Kandidaten **kein** `new_contact`-/Known-Contact-Neuanlagevorschlag und kein hochkonfidenter Einzelvorschlag — die manuelle Eindeutigkeitsentscheidung kann nicht über einen MCP-Vorschlag umgangen werden. |
| `ContactsSuggest_ResolutionMode_UmlautReference_ResolvesLikeBefore` | `McpSuggestionToolsTests` | Festgeschriebene Moduswahl des resolution mode: Ein Referenztext mit Umlauten/ß löst denselben Kontakt auf wie sein ASCII-Umschreibungsäquivalent (Modus `Recipient` — verhaltenswahrend zum Ist). |
| `ToolsCall_StatementDraftAnalyze_UmlautSubject_UsesPipelineParity` | `McpStatementDraftContactAmbiguityTests` | Echte `tools/call`-Abnahme der extern sichtbaren Verhaltensänderung: Ein Payment-Subject mit Umlauten wird **nicht** umlaut-normalisiert ausgewertet (Modus `PaymentSubject`, Pipeline-Parität) — ein Kontakt, dessen Name nur die ASCII-Umschreibung trägt, erzeugt im Subject keinen Namenstreffer-Vorschlag mehr; ein exakt passender umlauthaltiger Alias matcht weiterhin. |
| `ToolsCall_StatementDraftComplete_FillsContact_MarksManualAndSurvivesReclassification` | `McpStatementDraftContactAmbiguityTests` | Provenienz-Nachweis des produktiven MCP-Schreibpfads: Kontaktlücke eines Entries per echtem `tools/call` an `fm_statement_draft_complete` füllen → Entry ist kontiert und `IsContactManual=true` (über die `SaveEntryAllAsync`-Regel „geänderte Id ⇒ manuell“) → Reklassifikation des Entwurfs auslösen → Kontakt und kontierter Status bleiben erhalten. |

Hilfsmethoden: Die vorhandenen `AddContact`, `CreateStatementDraftAsync` und `CreateLoadedEntryCardAsync` werden wiederverwendet; für die ViewModel-Tests wird nur die DTO-Erzeugung um das init-only `ContactCandidates`-Feld ergänzt.

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `StatementDraftClassificationTests` bestehende Eindeutigkeits-/Payment-/Bank-Tests | Sollen unverändert grün bleiben; falls Testdaten versehentlich mehrdeutig sind, müssen sie eindeutigere Kontaktnamen erhalten. |
| `DraftAnalyze_SuggestsContactViaAlias_WithoutPersisting` | Der eindeutige Happy Path bleibt bestehen, nutzt aber den zentralen Matcher; Assertions auf `matchBasis` werden an die zentrale Entscheidung angeglichen. |
| `ContactsSuggest_ResolutionMode_ResolvesViaAlias_AndWrapsUntrusted` | Eindeutige Aliasauflösung bleibt bestehen; interne Match-Basis kann aus Kandidatenmetadaten statt `AliasPatternMatches` stammen. |
| `StatementDraftEntryCardViewModelTests`, `CardPageBackNavigationTests` und weitere positionale `StatementDraftEntryDetailDto`-Konstruktionen | Müssen dank init-only Property unverändert kompilieren; Compile-Schutz prüfen. |
| `BackupRestoreCoverageTests` / `ApiClientBackupsWithDemoDataTests` | Snapshot-/Roundtrip-Vergleiche berücksichtigen den neuen Backup-DTO-Parameter. |
| Import- und Buchungs-Integrationstests in `ApiClientStatementDraftsTests` | Bei zufällig mehrdeutigen Seed-Kontakten müssen Testdaten eindeutig gemacht oder der Kontakt explizit gesetzt werden. |
| `FinanceManager.Tests/Statements/StatementDraftSecurityClassificationTests` | Indirekt betroffen: Die Kontaktbelegung steuert, ob das Security-Matching eines Entries überhaupt läuft. Bei Mehrdeutigkeit bleibt der Entry künftig ohne Kontakt — Erwartung ist grün, sofern die Seeds eindeutig sind; andernfalls Testdaten eindeutig machen oder die Kontaktbelegung explizit setzen. In Schritt 10 mit Erwartung „grün oder anzupassen“ explizit auszuführen. |
| Status-Darstellungs- und Interaktions-E2E-Tests unter `FinanceManager.Tests.E2E/Tests/StatementDrafts/*` (`StatementDraftEntriesStatusColumnE2ETests`, `StatementDraftExportE2ETests`, `StatementDraftQuickEditValueTakeoverE2ETests`, `PreliminaryStatementDraftE2ETests`, `QuickEditSessionExpiryPlaywrightTests`) | Indirekt betroffen: Diese Suiten klassifizieren bzw. importieren Entries und assertieren Kontierungs-/Statusdarstellung; Entries mit zufällig mehrdeutigen Seed-Kontakten bleiben künftig unkontiert. Erwartung ist grün bei eindeutigen Seeds; andernfalls Kontaktnamen eindeutig machen oder Kontakt explizit setzen. In Schritt 10 mit Erwartung „grün oder anzupassen“ auszuführen. |
| Bestehende `tools/call`-Integrationstests in `FinanceManager.Tests.Integration` (`McpEndpointTests`, `McpAccountsManageTypeChangeTests`, `McpSavingsPlanLinkTests`, `McpSecuritiesAnalysisTests`) | Erwartung ist unverändert grün, sofern sie keine Kontaktauflösung über `fm_contacts_suggest`/`fm_statement_draft_analyze` mit mehrdeutigen Seeds nutzen; dienen als Muster und Regression für die neue Protokollabnahme in Schritt 9. |
| Bestehende Merge-Tests von `ContactService` | Ergänzend: Assertions zur erhaltenen Provenienz nach Merge (siehe neue Tests); bestehende Zuordnungs-Assertions bleiben unverändert. |
| `ListNavigationPlaywrightTests.CreateContact_FromStatementEntryPage_ShouldAssignContactDirectly` | Bleibt fachlich bestehen (Zuordnung erfolgt direkt); wird um den Provenienz-/Reklassifikationsnachweis erweitert — siehe E2E-Tabelle. |

### E2E-Tests (primärer Funktionsnachweis)

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | Mehrdeutiger Entry: Detailkarte öffnen, Kontaktinput ohne Eingabe fokussieren, genau die beiden Kandidaten sehen, einen auswählen und speichern | `FinanceManager.Tests.E2E/Tests/StatementDrafts/StatementDraftContactAmbiguityPlaywrightTests.cs` | Happy Path von automatischer Klassifikation über unkontierten Zustand und Kandidatenanzeige bis zur manuellen Auflösung | Nur der Browserfluss beweist Zusammenspiel von API-DTO, generischem Lookup-Fokus, Rendering, Auswahl und Speicherung. |
| Pflicht | Bei vorhandenen Kandidaten Text eintippen und normale Freitextsuche erhalten | `StatementDraftContactAmbiguityPlaywrightTests.cs` | Getippte Suche bleibt unverändert | Der Wechsel Empty-Query → Freitext ist eine zentrale Benutzerinteraktion und kann im ViewModel-Test nicht das gerenderte Lookup-Verhalten beweisen. |
| Pflicht | Entry ohne Mehrdeutigkeit: Fokus zeigt weiterhin generische alphabetische Kontaktliste | `StatementDraftContactAmbiguityPlaywrightTests.cs` | Fallback ohne Kandidaten | Verhindert Regression des bestehenden Lookup-Verhaltens für die Mehrzahl der Entries. |
| Pflicht | Geometrische Assertion der Lookup-Dropdowns: Alle sichtbaren `.lookup-item`-Elemente liegen innerhalb der Dropdown-/Card-Grenzen und des Viewports | `StatementDraftContactAmbiguityPlaywrightTests.cs` | Kein Layout-Überlauf der Kandidatenliste | Lookup ist ein overlayartiges UI-Element; die Projektanweisung verlangt geometrische Assertions für solche sichtbaren Container. |
| Pflicht | Nach manueller Auswahl Entwurf erneut klassifizieren und prüfen, dass Kontakt und kontierter Status erhalten bleiben. **Konkreter Weg:** Auf der Entwurfs-Detailseite (Card-Page des Drafts) die Ribbon-Aktion `Ribbon_Reclassify` auslösen — sie ruft synchron `StatementDraftCardViewModel.ClassifyAsync` → `ApiClient.StatementDrafts_ClassifyAsync(DraftId)` → `POST api/statement-drafts/{draftId}/classify` auf (requestgebunden, **kein** Hintergrundtask). Bewusst nicht die asynchrone Listen-Massenaktion „Alle klassifizieren“ mit Statuspolling, damit der Test kein Polling-Timing braucht. **Wartebedingung:** synchroner 200-Response des POST plus erneutes Rendern der Entry-Liste — Playwright wartet per `WaitForSelectorAsync` auf den aktualisierten Kontakt-/Status-Inhalt der Entry-Zeile nach Abschluss des Requests. **Sichtbarer Endzustand:** Die Entry-Zeile bzw. die erneut geöffnete Detailkarte zeigt unverändert den manuell gewählten Kontaktnamen und den kontierten Status; ergänzender API-Assert auf `IsContactManual=true` bzw. Kontakt-Id des Entries. | `StatementDraftContactAmbiguityPlaywrightTests.cs` | Manuelle Auswahl bleibt maßgeblich | Die Maßgeblichkeit der manuellen Auswahl ist ein Kern-Akzeptanzkriterium der Anforderung und ein realer, über die UI erreichbarer Benutzerfluss; ein Unit-Test allein reicht als Nachweis eines Benutzerflusses nicht aus. |
| Pflicht | Vorgemerkter Entry mit manuell zugeordnetem Kontakt: Entwurf erneut klassifizieren und prüfen, dass Kontakt erhalten bleibt und der Status vorgemerkt (`Announced`) bleibt | `StatementDraftContactAmbiguityPlaywrightTests.cs` (unter Wiederverwendung der Import-/Seed-Muster aus `PreliminaryStatementDraftE2ETests`) | Manuelle Zuordnung an vorgemerkten Entries wird nicht durch Reklassifikation entfernt | Vorgemerkte Entries durchlaufen einen abweichenden Pipeline-Pfad (Skip vor der Kontaktlogik); ohne Browsernachweis bliebe ungeprüft, dass der Zustand in der UI korrekt dargestellt und die manuelle Zuordnung nicht verloren geht. |
| Pflicht | Kontakt direkt aus dem Entry-Lookup neu anlegen (create-and-assign), speichern, Entwurf erneut klassifizieren: Kontakt bleibt zugeordnet und der Entry kontiert | Erweiterung von `ListNavigationPlaywrightTests.CreateContact_FromStatementEntryPage_ShouldAssignContactDirectly` oder neuer Test in `StatementDraftContactAmbiguityPlaywrightTests.cs` | Create-and-assign erzeugt eine maßgebliche manuelle Zuordnung | Der create-and-assign-Fluss läuft über den serverseitigen `ParentAssignmentService` vor dem eigentlichen Speichern — nur der reale Browserfluss beweist, dass die serverseitige Zuordnung und das anschließende save-all mit unveränderter Id zusammen die manuelle Provenienz erhalten. |

Anzupassende bestehende E2E-Tests:

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `LinkedActionsEffectiveValuePlaywrightTests.StatementDraftEntryCard_OpenContact_UsesUnsavedContact` | Nutzt getippte Suche und sollte unverändert bleiben; bei geändertem DOM nur Selektoren/Timing anpassen, nicht das fachliche Ziel. |
| `ListNavigationPlaywrightTests.CreateContact_FromStatementEntryPage_ShouldAssignContactDirectly` | Wird um den Provenienz-/Reklassifikationsnachweis erweitert (siehe Pflicht-Tabelle); Kontaktneuanlage aus dem Lookup muss auch bei vorhandenen Kandidaten weiterhin möglich sein; ggf. eindeutige Seed-Daten verwenden. |
| Import-Happy-Paths unter `FinanceManager.Tests.E2E/Tests/Import/*` und Posting-Rule-Tests unter `Accounts/AccountPostingRulesPlaywrightTests.cs` | Können indirekt brechen, wenn ihre Seeds mehrere Contains-Treffer erzeugen; dann Kontaktnamen eindeutig machen oder Kontakt explizit setzen. |

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path Mehrdeutigkeit manuell auflösen | Import bzw. Klassifikation eines Entwurfs | Offener, nicht committeter Entwurf; zwei owner-eigene Kontakte (z. B. Otto.de und Westlotto) matchen denselben Recipient; noch kein Kontakt zugeordnet | Pipeline sammelt beide Kandidaten, vergibt keinen Kontakt und lässt den Entry offen; Anwender öffnet Detailkarte und fokussiert das leere Kontakt-Lookup; wählt einen Kandidaten und speichert | Vor Auswahl: kein automatisierter Kontakt/`Accounted`; Lookup zeigt genau die Kandidaten statt generischer Liste. Nach Auswahl: gewählter Kontakt ist kontiert. | E2E Happy Path plus Klassifikations-, API- und ViewModel-Tests |
| 2 | Eindeutiger Treffer bleibt automatisch | Import/Klassifikation | Genau ein distinkter Kontakt matcht; Self- und Bankkontakt existieren | Zentrale Entscheidung liefert eindeutigen Kontakt; Pipeline wendet bisherige Self-/Bank-/Intermediary-Sonderregeln an | Kontakt automatisch zugeordnet und Entry kontiert; Kostenneutralität wie bisher | Bestehende und neue `StatementDraftClassificationTests` |
| 3 | Payment-Intermediary mit mehrdeutigem Subject | Klassifikation | Eindeutiger Zahlungsdienstleister im Recipient; zwei unterschiedliche Kontakte matchen das Subject | Recipient-Phase erkennt Intermediary; Subject-Kandidaten sind mehrdeutig; keine Zuordnung; Detail-Lookup zeigt die Subject-Kandidaten | Entry bleibt offen und ohne automatisch übernommenen Endkontakt/Intermediary | Matcher- und Pipeline-Tests; API-Kandidatentest |
| 4 | Keine Kandidaten / normale Suche | Fokus bzw. Tippen im Kontakt-Lookup | Entry ohne Mehrdeutigkeit oder Detaildaten ohne Kandidaten | Fokus löst Empty-Query aus; ViewModel delegiert an generische Suche; Anwender tippt anschließend | Generische Kontaktliste bzw. normale Freitextsuche erscheint unverändert | E2E-Fallback- und Typed-Search-Tests |
| 5 | Manuelle Auswahl überlebt Reklassifikation | Ribbon-Aktion `Ribbon_Reclassify` auf der Entwurfs-Detailseite nach manueller Auswahl — synchroner `POST api/statement-drafts/{draftId}/classify` (requestgebunden, kein Hintergrundtask; Wartebedingung: 200-Response plus neu gerenderte Entry-Liste) | Entry wurde nach Rollout manuell einem Kontakt zugeordnet; Entwurf ist weiterhin offen | Reklassifikation setzt zunächst zurück, erkennt `IsContactManual`, überspringt Automatching, stellt `Accounted` wieder her und setzt `IsCostNeutral` nur bei manuell gewähltem Self-Kontakt erneut | Kontakt und kontierter Status bleiben erhalten; Self-Zuordnung bleibt kostenneutral, alle anderen manuellen Kontakte nicht kostenneutral und ohne Fremdbank-Umlenkung | Unit-Tests plus Pflicht-E2E-Test |
| 6 | Alte automatische Zuordnung wird bei neuer Mehrdeutigkeit geöffnet | Erneute Klassifikation nach Kontakt-Stammdatenänderung | Entry besitzt eine nicht manuelle automatische Kontaktzuordnung; danach entsteht ein zweiter passender Kontakt | Reklassifikation berechnet mehrere Kandidaten, entfernt die nicht manuelle Zuordnung und kontiert nicht | Entry ist offen; Detailkarte bietet beide aktuellen Kandidaten an | `Reclassify_AutomaticFirstMatch_RemovedWhenLaterAmbiguous` |
| 7 | Kein Treffer mehr: automatische Zuordnung bleibt unkontiert bestehen | Erneute Klassifikation nach Umbenennung des Kontaktstammdatensatzes | Entry besitzt eine automatische Kontaktzuordnung; kein Kontakt matcht mehr | Reklassifikation findet keinen Treffer, lässt die `ContactId` unverändert, setzt den Status auf `Open` zurück und löst kein Known-Contact-Auto-Create aus | Entry ist offen, behält aber seine Kontaktbeziehung; kein neuer Katalogkontakt entsteht | `Reclassify_NoMatch_KeepsAutomaticContact_ResetsStatus_NoAutoCreate` |
| 8 | Vorgemerkter Entry behält manuellen Kontakt | Reklassifikation eines Entwurfs mit vorgemerktem Umsatz | Vorgemerkter (`IsAnnounced`) Entry mit manuell zugeordnetem Kontakt | Reklassifikation setzt zurück, überspringt die Kontaktverarbeitung vollständig; Kontakt und Provenienz bleiben unangetastet | Kontakt bleibt sichtbar zugeordnet; Status bleibt/zeigt vorgemerkt, nicht kontiert | `Reclassify_AnnouncedEntry_PreservesContactAndAnnouncedStatus` plus Pflicht-E2E |
| 9 | Kontakt-Neuanlage aus dem Lookup ist maßgeblich | Anwender legt im Kontakt-Lookup der Detailkarte einen neuen Kontakt an | Mehrdeutiger oder nicht zugeordneter Entry; Lookup geöffnet | Create-and-assign ordnet den neuen Kontakt serverseitig manuell zu; Speichern kontiert; Reklassifikation erhält Kontakt und Kontierung | Neuer Kontakt ist zugeordnet und bleibt nach Reklassifikation maßgeblich | `CreateAndAssign_Contact_MarksManual_AndSurvivesReclassification` plus Pflicht-E2E |
| 10 | Kontakt-Merge erhält Provenienz | Merge zweier Kontakte in den Kontakt-Stammdaten | Entry manuell auf Quellkontakt zugeordnet | Merge hängt den Entry auf den Zielkontakt um und erhält `IsContactManual=true`; Reklassifikation danach überschreibt nichts | Zielkontakt bleibt maßgeblich zugeordnet | `ContactMerge_PreservesManualProvenance_OnTargetContact` |
| 11 | MCP-Analyse bleibt read-only und paritär | Aufruf `fm_statement_draft_analyze` | Mehrdeutiger Entry; Zugriff hat Suggest-/Read-Scopes; keine Persistenz erlaubt | Handler nutzt zentralen Matcher, erzeugt nur niedrigkonfidente Kandidatenvorschläge und ruft keine Schreibpfade | Antwort enthält keine hochkonfidente Einzelzuordnung und keinen `new_contact`-Vorschlag; `ambiguous=true`; keine Datenänderung | Handler-Unit-Tests plus echte `tools/call`-Integrationstests in `McpStatementDraftContactAmbiguityTests` |
| 12 | Altbackup wird restauriert | Backup-Import | Backup wurde vor Einführung von `IsContactManual` erstellt | Deserialisierung nutzt Default `false`; Import mappt Kontakte und Entries wie bisher | Import schlägt nicht fehl; Kontaktbeziehungen bleiben erhalten und gelten als nicht manuell | Backup-/Restore-Tests; der neue Roundtrip nutzt zusätzlich `replaceExisting: true` und deckt den Apply-Pfad über `AssignBackupDto` mit ab |

## Offene Punkte

Die im Requirement als offen markierten fachlichen Fragen sind für die autonome MVP-Umsetzung verbindlich entschieden. Es bleibt kein fachlicher Klärungsblocker vor Implementierungsstart.

| # | Zu klärender Punkt | Verbindliche MVP-Entscheidung / Empfehlung | Begründung und verworfene Alternative | Status |
|---|--------------------|---------------------------------------------|----------------------------------------|--------|
| 1 | Matching-Stufen | Name und Aliase werden gemeinsam gesammelt und pro Kontakt dedupliziert; zwei distinkte Kontakte erzeugen immer Mehrdeutigkeit. | Eine Namens-vor-Alias-Priorität wäre weiterhin eine implizite First-Match-Regel und würde fachlich gleichwertige Belege verdecken. | bestätigt (autonome MVP-Entscheidung) |
| 2 | Zahlungsdienstleister-Zweiphasenlogik | Mehrdeutiger Recipient ⇒ keine Subject-Auswertung und keine Zuordnung. Eindeutiger Intermediary + mehrdeutiges Subject ⇒ keine Zuordnung. Eindeutiger Intermediary + kein Subject-Treffer ⇒ bisheriger unkontierter Intermediary-Fallback. | Nur so ist jede automatische Zuordnung auf eine eindeutige fachliche Grundlage zurückführbar. Eine Subject-Auswertung trotz mehrdeutigem Recipient würde eine ungeprüfte Annahme über den Zahlungsweg treffen. | bestätigt (autonome MVP-Entscheidung) |
| 3 | Auswertungsgrundlage | Unverändert `RecipientName` und bei erkanntem Zahlungsdienstleister `Subject`; `BookingDescription` bleibt außen vor. | Keine neue Heuristik im MVP. Eine Ausweitung auf `BookingDescription` hätte unklare False-positive-/False-negative-Folgen. | bestätigt (autonome MVP-Entscheidung) |
| 4 | Transport/Persistenz der Kandidaten | On-the-fly über `GetEntryContactCandidatesAsync` und init-only `ContactCandidates` im vorhandenen Detail-DTO; keine Persistenz der Kandidaten. | Die Detailkarte benötigt eine aktuelle Auswahlhilfe, keine historische Momentaufnahme. Persistenz würde Migration, Backup und Invalidierungslogik vergrößern und nach Stammdatenänderungen ohnehin veralten. | bestätigt (autonome MVP-Entscheidung) |
| 5 | Historische Daten | Neue Logik gilt für künftige Klassifikationen und für erneut klassifizierte offene Entwürfe; committete/gebuchte Postings bleiben unverändert. | Das Issue nennt offene Entwürfe explizit. Eine nachträgliche Buchungskorrektur wäre ein gefährlicher Scope-wechsel und gehört nicht hierher. | bestätigt (autonome MVP-Entscheidung) |
| 6 | Manuell gesetzte Kontakte | Manuelle Auswahl ist maßgeblich und wird durch persistiertes `IsContactManual` geschützt; alte Daten erhalten mangels Provenienz `false`. | Das ist die einzige zuverlässige Unterscheidung. Alternativen wie „nie ändern“ würden Automatikfehler einfrieren, „immer ändern“ würde Benutzerentscheidungen überschreiben. | bestätigt (autonome MVP-Entscheidung) |
| 7 | Sortierung der Kandidaten | Alphabetisch nach Anzeigename, Id als Tiebreaker. | Spezifität ist über Contains-, Wildcard- und Alias-Treffer hinweg nicht eindeutig definierbar und würde erneut eine versteckte Priorität einführen. | bestätigt (autonome MVP-Entscheidung) |
| 8 | Kurze/generische Muster | Keine Mindestlänge oder Generik-Sperre; nur leere/whitespace-only Namen und Muster werden ignoriert. | Ein willkürlicher Schwellenwert kann legitime kurze Namen ausschließen. Das MVP verlagert unsichere Fälle lieber in die manuelle Auswahl. | bestätigt (autonome MVP-Entscheidung) |
| 9 | Sichtbarkeit außerhalb der Detailkarte | Keine zusätzliche Listen-, Ribbon- oder Log-Markierung; der offene/nicht kontierte Zustand plus Kandidaten im Detail-Lookup genügt. | Der verbindliche MVP-Wirkungsort ist die Detailkarte. Zusätzliche globale Zustände wären neues UI-/Statusmodell und nicht für die manuelle Auflösung erforderlich. | bestätigt (autonome MVP-Entscheidung) |

Einziger nicht fachlicher Ausführungspunkt ist die lokale SDK-Voraussetzung aus Schritt 1 (erforderliches .NET 10 SDK ist aktuell nicht installiert). Das ist eine Umgebungsvorbereitung, keine offene Anforderungsfrage.
