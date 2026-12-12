# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

Der aktuelle Plan deckt die Anforderung vollständig ab. Die fachlich offenen Entscheidungen aus `requirement.md` sind verbindlich getroffen, die Scope-Klärung ist vollständig, alle Scope-Ausschlüsse tragen eine Begründung und den Status `bestätigt`, und der Happy Path ist vom auslösenden Import bzw. der Klassifikation bis zur sichtbaren manuellen Auflösung beschrieben. Die in `plan-check.1.md` bis `plan-check.4.md` beanstandeten Punkte sind geschlossen: MCP-Moduswahl und MCP-Negativvertrag sind festgelegt, der MCP-Schreibpfad ist in der Provenienztabelle enthalten und protokolltestpflichtig, die Catch-all-/Leertext-Abweichung ist regelkonform als Scope-Ausschluss dokumentiert, und der E2E-Reklassifikationsnachweis benennt Weg, Wartebedingung und sichtbaren Endzustand.

Die Stichprobenprüfung gegen die Codebase bestätigt die zentralen Planannahmen: die Ist-Normalisierungsasymmetrie zwischen Recipient und Payment-Subject (`StatementDraftService.Classification.cs:403` vs. `:408`), die bisherige First-Match-/Wildcard-Logik (`:436-498`), der `IsAnnounced`-Skip (`:250-254`), der Empty-Query-Hook (`GenericCardPage.razor:505-519`) und die Produktiv-Mutationspfade über `MarkAccounted`, `AssignContactWithoutAccounting` und `ClearContact`. `inventory/querschnitt.md` existiert nicht; die Querschnittsaussage des Plans ist daher ausreichend.

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Genau ein distinkter Kontakt-Treffer wird wie bisher automatisch zugeordnet und kontiert | Zentrales `ContactMatcher.ResolveAssignment`; die Pipeline mutiert erst anhand der reinen Entscheidung (`plan.md`, Programmabläufe) | Umfangreiche `ContactMatcherTests`, bestehende `StatementDraftClassificationTests`, eindeutiger MCP-Happy-Path | Abgedeckt |
| Sonderlogik für Self-/Fremdbank-Kontakte, Kostenneutralität und Empty-Recipient-Bank-Fallback bleibt bei automatischen eindeutigen Treffern erhalten | Als eigene Entscheidungsarten `ForeignBankToSelf`, `EmptyRecipientBankFallback` und Self-Regel modelliert | `ResolveAssignment_BankAndSelfRules_Preserved`, `ResolveAssignment_NoBankContactOnAccount_NoFallbackAndNoForeignBankRedirect` | Abgedeckt |
| Zahlungsdienstleister-Zweiphasenlogik bleibt bei eindeutigen Treffern erhalten; Mehrdeutigkeit führt zu keiner Zuordnung | Explizite Recipient-/Subject-Entscheidungen inklusive Intermediary-Fallback und Sonderregel bei intermediary Subject-Treffer | `ResolveAssignment_PaymentIntermediarySubjectVariants`, `Entry_PaymentIntermediary_AmbiguousSubject_NotAssigned` | Abgedeckt |
| Mehrere distinkte Kontakt-Treffer erzeugen keine automatische Kontaktzuordnung und keine Kontierung | `AmbiguousRecipient`/`AmbiguousPaymentIntermediarySubject`; keine Zuordnung, nicht manuelle Altzuordnung wird bei Reklassifikation entfernt | Otto.de/Westlotto-Test, Namen-/Alias-Konkurrenz, Alias-Kollision, Reklassifikationstests | Abgedeckt |
| Derselbe Kontakt über Name und Alias zählt nur einmal | Deduplikation nach `ContactId` im zentralen Matcher | `FindCandidates_SameContactViaNameAndAlias_CountsOnce`, `Entry_SameContactNameAndAlias_IsAssigned` | Abgedeckt |
| Implizite First-Match-Entscheidungen entfallen ersatzlos | Alle Namen- und Alias-Treffer werden gemeinsam gesammelt, dedupliziert und deterministisch sortiert; altes `AssignContact` entfällt | Matcher-Tests für zwei Namenstreffer, kollidierende Aliase, Sortierung und beide Alias-Pässe | Abgedeckt |
| Kandidaten werden serverseitig an die Detailkarte geliefert | On-the-fly über `GetEntryContactCandidatesAsync` und init-only `ContactCandidates` im vorhandenen Detail-DTO | Service-Tests und `StatementDrafts_GetEntry_IncludesContactCandidates` | Abgedeckt |
| Leeres Kontakt-Lookup zeigt Kandidaten statt generischer Kontaktliste | Override `QueryLookupAsync` im `StatementDraftEntryCardViewModel` für Empty-Query mit Kandidaten | `QueryLookupAsync_EmptyQuery_ReturnsEntryCandidates` plus Pflicht-E2E-Happy-Path | Abgedeckt |
| Getippte Freitextsuche bleibt unverändert | Delegation an `base.QueryLookupAsync` bei nicht-leerem Query | `QueryLookupAsync_TypedQuery_UsesGenericContactSearch` plus Pflicht-E2E | Abgedeckt |
| Ohne erkannte Kandidaten bleibt die generische Kontaktliste der Empty-Query-Fallback | Ebenfalls Delegation an die Basissuche bei leerer Kandidatenliste oder fehlendem Detail | `QueryLookupAsync_NoCandidates_FallsBackToGenericContacts` plus Pflicht-E2E | Abgedeckt |
| Manuelle Auswahl bleibt jederzeit möglich und ist für die weitere Verarbeitung maßgeblich | Persistierte Provenienz `IsContactManual`, verbindliche Festlegung aller Produktiv-Mutationspfade, Schutzpfad bei Reklassifikation | Service-Tests für save-all, Einzelendpunkt, create-and-assign, Merge, BatchUpdate und Reversal; Pflicht-E2E für Reklassifikation und create-and-assign | Abgedeckt |
| Eine manuelle Auswahl über den atomaren save-all-Pfad wird korrekt erkannt, soweit serverseitig unterscheidbar | Geänderte Kontakt-Id wird manuell; unveränderte Id behält die bisherige Provenienz; die verbleibende Einschränkung ist als Scope-Ausschluss 7 begründet und bestätigt | Vier save-all-Provenienztests inklusive unveränderter manueller/automatischer Id, geänderter Id und Leeren | Abgedeckt |
| Erneut klassifizierte offene Entwürfe nutzen das neue Verhalten; bereits gebuchte/committete Postings bleiben unverändert | Explizite Design- und Scope-Entscheidung; Pipeline gilt weiterhin nur für nicht committete Entwürfe | Reklassifikationstests für Mehrdeutigkeit, „kein Treffer“, manuelle Kontakte und vorgemerkte Entries; committed/gebuchte Postings sind unverändertes Bestandsverhalten | Abgedeckt |
| Vorgemerkte Entries werden nicht durch die neue Mehrdeutigkeitslogik mutiert | Der bestehende Skip bleibt ausdrücklich unverändert; keine Kontaktmutation an vorgemerkten Entries | `Reclassify_AnnouncedEntry_PreservesContactAndAnnouncedStatus` plus Pflicht-E2E | Abgedeckt |
| Known-Contact-Auto-Create darf eine erkannte Mehrdeutigkeit nicht erneut automatisieren | Entscheidungsrückgabe an `ClassifyInternalAsync`; Auto-Create wird bei Mehrdeutigkeit unterdrückt | `Entry_AmbiguousMatch_DoesNotAutoCreateKnownContact` | Abgedeckt |
| MCP-Vorschläge bleiben read-only und pipeline-paritär | Beide MCP-Tools nutzen den zentralen Matcher; Recipient-/Subject-Modi sind verbindlich festgelegt; keine Persistenzpfade | Handler-Unit-Tests und echte `tools/call`-Integrationstests inklusive Persistenzinvariante | Abgedeckt |
| MCP erzeugt bei Mehrdeutigkeit keinen hochkonfidenten Einzelvorschlag und keinen Known-Contact-Umgehungsvorschlag | Mehrere `confidence="low"`-Kandidaten mit `ambiguous=true`; verbindlicher Negativvertrag ohne `new_contact` | `DraftAnalyze_AmbiguousContactMatch_EmitsNoNewContactSuggestion` und `ToolsCall_StatementDraftAnalyze_AmbiguousMatch_EmitsLowConfidenceCandidates` | Abgedeckt |
| Die MCP-Verhaltensänderung bei umlauthaltigen Payment-Subjects ist bewusst und nachgewiesen | Pipeline-paritärer `PaymentSubject`-Modus; Risiko und externe Sichtbarkeit sind dokumentiert | `ToolsCall_StatementDraftAnalyze_UmlautSubject_UsesPipelineParity` | Abgedeckt |
| `fm_contacts_suggest` bleibt im resolution mode für recipientartige Referenztexte verhaltenswahrend | Verbindliche Nutzung des `Recipient`-Modus | `ContactsSuggest_ResolutionMode_UmlautReference_ResolvesLikeBefore` und `tools/call`-Mehrdeutigkeitstest | Abgedeckt |
| MCP-Schreibpfad `fm_statement_draft_complete` erhält eine festgelegte Provenienz | Gap-fill über save-all gilt als explizite, manuelle Zuordnung; Entscheidung und Risiko sind dokumentiert | `ToolsCall_StatementDraftComplete_FillsContact_MarksManualAndSurvivesReclassification` | Abgedeckt |
| Owner-Filterung und Sichtbarkeit bleiben gewahrt | Pipeline und Kandidaten-Service laden strikt owner-gefiltert; MCP behält Record-Scope-Filterung | `GetEntryContactCandidatesAsync_ReturnsOnlyOwnerCandidates`; bestehende MCP-Scope-Tests bleiben Regression | Abgedeckt |
| Neue Persistenz `IsContactManual` ist backup-vollständig und altbackup-kompatibel | EF-Migration per `dotnet ef migrations add`, trailing Default im Backup-DTO, Export und beide Importpfade | `BackupRestore_ContactManualFlag_RoundTrip`, `BackupImport_OldPayloadWithoutContactManual_DefaultsFalse` | Abgedeckt |
| Neue Enum-Mitglieder werden projektregelkonform abgesichert | Neue Enums `ContactAssignmentMatchKind` und `ContactMatchNormalizationMode` sind benannt | Zwei Coverage-Tests in `EnumCoverageTests` | Abgedeckt |
| Keine automatische Korrektur/Stornierung gebuchter Postings und keine Stammdatenbereinigung | Als Scope-Ausschlüsse 5 bzw. durch fehlende Stammdatenänderungen festgelegt | Keine neue Funktion; bestehende Buchungs-/Importregressionen werden in Schritt 10 ausgeführt | Abgedeckt |
| Keine zusätzliche Mehrdeutigkeitsanzeige in Liste, Ribbon oder Log im MVP | Scope-Ausschluss 2 mit Begründung und Status; keine Ribbon-/Ressourcenänderung geplant | Nicht erforderlich, da ausdrücklich ausgeschlossen; bestehende Statusdarstellung wird regressionsgeprüft | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

Keine.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Happy Path: automatische Klassifikation erzeugt Mehrdeutigkeit → Entry bleibt offen → Detailkarte öffnen → leeres Kontakt-Lookup fokussieren → genau die Kandidaten sehen → auswählen → speichern | Pflicht-Test in `StatementDraftContactAmbiguityPlaywrightTests.cs` | Abgedeckt |
| Bei vorhandenen Kandidaten Text eintippen und die normale Freitextsuche erhalten | Pflicht-Test in `StatementDraftContactAmbiguityPlaywrightTests.cs` | Abgedeckt |
| Entry ohne Mehrdeutigkeit zeigt beim Fokussieren weiterhin die generische alphabetische Kontaktliste | Pflicht-Test in `StatementDraftContactAmbiguityPlaywrightTests.cs` | Abgedeckt |
| Lookup-Dropdown bleibt geometrisch innerhalb der Dropdown-/Card-Grenzen und des Viewports | Pflicht-Test mit BoundingBox-Assertions | Abgedeckt |
| Manuelle Auswahl überlebt eine erneute Klassifikation | Pflicht-E2E über die synchrone Ribbon-Aktion `Ribbon_Reclassify` der Entwurfs-Detailseite, mit 200-Response, erneutem Rendering und sichtbarem Kontakt-/Status-Endzustand | Abgedeckt |
| Vorgemerkter Entry mit manuell zugeordnetem Kontakt behält Kontakt und vorgemerkten Status | Pflicht-E2E unter Wiederverwendung der Preliminary-Seed-Muster | Abgedeckt |
| Kontakt-Neuanlage aus dem Entry-Lookup (create-and-assign) erzeugt eine maßgebliche manuelle Zuordnung inklusive save-all und Reklassifikation | Pflicht-E2E bzw. Erweiterung von `ListNavigationPlaywrightTests.CreateContact_FromStatementEntryPage_ShouldAssignContactDirectly` | Abgedeckt |
| MCP-Analyse und MCP-Kontaktauflösung über die reale Protokollschnittstelle | Mehrere echte `tools/call`-Integrationstests für Mehrdeutigkeit, eindeutigen Happy Path, Domain-Randwerte, Umlaut-Parität und Complete-Schreibpfad | Abgedeckt |
| Fremde Kontakte/Entries dürfen keine Kandidaten liefern | Owner-Filtertest auf Service-Ebene | Nicht erforderlich mit Begründung — die Regel wird serverseitig erzwungen und ist nicht als separater sichtbarer UI-Flow auslösbar; Service-/Logiktest ist geplant |
| Eindeutige automatische Zuordnung im unveränderten Import-/Buchungs-Happy-Path | Keine neue eigene E2E-Suite; bestehende Import-, Posting-Rule- und Status-E2E-Suiten sind ausdrücklich als betroffene Regressionstests benannt | Nicht erforderlich mit Begründung — unverändertes Bestandsverhalten wird durch benannte bestehende E2E-Suiten regressionsabgedeckt |

## Fehlende oder unvollständige Planbestandteile

Keine.

## Hinweise

- Die autonomen MVP-Entscheidungen sind ausführlich begründet. Insbesondere die Nicht-Persistenz der Kandidaten, die gemeinsame Namen-/Alias-Mehrdeutigkeit, die Behandlung mehrdeutiger Payment-Subjects, der Altdaten-Default `IsContactManual=false` und die Einschränkung bei unveränderter save-all-Kontakt-Id sind als bestätigte Scope-Entscheidungen nachvollziehbar dokumentiert.
- Die bewusste Catch-all-/Leertext-Abweichung ist inzwischen regelkonform als Scope-Ausschluss 9 geführt, im Risikoabschnitt erklärt und durch `FindCandidates_BlankInputOrPattern_ReturnsNoMatch` festgeschrieben.
- Der lokale .NET-10-SDK-Blocker ist korrekt als Ausführungsvoraussetzung und Verifikationsrisiko beschrieben. Er ist keine fachliche Planlücke, darf aber bei der Umsetzung nicht als erfolgreiche lokale Verifikation ausgegeben werden, solange kein kompatibles SDK verfügbar ist.
- Die AGENT.md-Pflichten sind adressiert: Backup-/Altbackup-Behandlung des neuen persistierten Feldes, EF-Migration nur per `dotnet ef migrations add`, Enum-Coverage, owner-seitige Filterung, keine neuen Ribbon-/Ressourcenpflichten und keine neuen root-absoluten internen Links.
