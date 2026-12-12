# Tasks: Kontierung bei mehrdeutiger Kontakterkennung

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Verifikationsumgebung | `dotnet --list-sdks` prüfen und bei Fehlen ein kompatibles .NET-10-SDK im 10.0.1xx-Featureband installieren; SDK-Defizit sonst explizit dokumentieren | Offen | — |
| 2 | Matching-Domain | `ContactMatchSource` als Value Object anlegen | Offen | — |
| 3 | Matching-Domain | `ContactMatchCandidate` als Value Object anlegen | Offen | — |
| 4 | Matching-Domain | `ContactAssignmentMatchKind` Enum anlegen | Offen | — |
| 5 | Matching-Domain | `ContactMatchNormalizationMode` Enum anlegen (`Recipient` mit Umlautumschreibung, `PaymentSubject` ohne) | Offen | — |
| 6 | Matching-Domain | `ContactAssignmentDecision` als Value Object anlegen | Offen | — |
| 7 | Matching-Domain | `ContactMatcher.FindCandidates` mit modusabhängiger Normalisierung (Ist-Asymmetrie Recipient vs. Subject), umlaut-normalisierten Kontaktnamen, nicht normalisierten Alias-Patterns, verankerten Wildcards, whitespace-freiem Zweitpass, Deduplikation und Sortierung implementieren | Offen | — |
| 8 | Matching-Domain | `ContactMatcher.ResolveAssignment` mit Recipient-/Subject-Zweiphasenlogik, Self-/Bank-Sonderregeln und Bank-Fallback implementieren | Offen | — |
| 9 | Datenmodell | `IsContactManual` an `StatementDraftEntry` ergänzen | Offen | — |
| 10 | Datenmodell | Provenienzregel (manual-Parameter mit Unverändert-Klausel) in `StatementDraftEntry.MarkAccounted` ergänzen | Offen | — |
| 11 | Datenmodell | Provenienzregel in `StatementDraftEntry.AssignContactWithoutAccounting` ergänzen | Offen | — |
| 12 | Datenmodell | `StatementDraftEntry.ClearContact` um Rücksetzen von `IsContactManual` erweitern | Offen | — |
| 13 | Backup | `StatementDraftEntryBackupDto` um trailing Default `IsContactManual = false` erweitern | Offen | — |
| 14 | Backup | `ToBackupDto()` und `AssignBackupDto()` für `IsContactManual` erweitern | Offen | — |
| 15 | Backup | v3-Importpfad in `SetupImportService` um explizite Übergabe `manual: dto.IsContactManual` beim Kontakt-Mapping erweitern | Offen | — |
| 16 | Persistenz | EF-Migration `AddStatementDraftEntryContactManual` per `dotnet ef migrations add AddStatementDraftEntryContactManual --project FinanceManager.Infrastructure --startup-project FinanceManager.Web` erzeugen und generierte Änderung prüfen | Offen | — |
| 17 | Provenienz | `SetEntryContactAsync` auf `MarkAccounted(id, manual: true)` umstellen | Offen | — |
| 18 | Provenienz | `SaveEntryAllAsync` um Id-Vergleich und `manual: changed` erweitern | Offen | — |
| 19 | Provenienz | `ParentAssignmentService.AssignContactToStatementDraftEntryAsync` auf `AssignContactWithoutAccounting(createdId, manual: true)` umstellen (create-and-assign) | Offen | — |
| 20 | Provenienz | `ContactService.MergeAsync` um Provenienzerhalt beim Umhängen der Draft-Entries erweitern (Flag vor Mutation lesen und explizit übergeben) | Offen | — |
| 21 | Klassifikation | `TryAutoAssignContact` auf `ContactMatcher.ResolveAssignment` umstellen (automatische Zuordnungen mit `manual: false`) | Offen | — |
| 22 | Klassifikation | Manuelle Kontakte in `TryAutoAssignContact` überspringen und mit `MarkAccounted(..., manual: true)` wieder als `Accounted` führen; keine Fremdbank-/Self-Umlenkung anwenden; `IsCostNeutral` nur beim manuell gewählten Self-Kontakt wiederherstellen; `IsAnnounced`-Skip unverändert lassen | Offen | — |
| 23 | Klassifikation | Nicht manuelle Kontakte bei Mehrdeutigkeit entfernen und unkontiert lassen; bei „kein Treffer“ bestehende Zuordnung mit Reset-Status belassen | Offen | — |
| 24 | Klassifikation | Eindeutige automatische Zuordnung inklusive `IsCostNeutral` und `AssignWithoutAccounting` aus der zentralen Entscheidung anwenden | Offen | — |
| 25 | Klassifikation | Mehrdeutigkeitsentscheidung an `ClassifyInternalAsync` zurückgeben und Known-Contact-Auto-Create bei Mehrdeutigkeit unterdrücken | Offen | — |
| 26 | Klassifikation | Alte private First-Match-/Mutationsmethode `AssignContact` entfernen | Offen | — |
| 27 | Anwendungsservice | `IStatementDraftService.GetEntryContactCandidatesAsync` deklarieren | Offen | — |
| 28 | Anwendungsservice | `StatementDraftService.GetEntryContactCandidatesAsync` owner-gefiltert und nicht mutierend implementieren | Offen | — |
| 29 | API-Vertrag | `ContactCandidateDto` mit `ContactId` und `Name` anlegen | Offen | — |
| 30 | API-Vertrag | `StatementDraftEntryDetailDto` um init-only `ContactCandidates` mit leerem Default erweitern | Offen | — |
| 31 | API | `StatementDraftsController.GetEntryAsync` um Befüllung von `ContactCandidates` erweitern | Offen | — |
| 32 | UI | `StatementDraftEntryCardViewModel.QueryLookupAsync` für Empty-Query-Kandidaten überschreiben | Offen | — |
| 33 | UI | Sicherstellen, dass getippte Suche und kandidatenlose Empty-Queries unverändert an `base.QueryLookupAsync` delegieren | Offen | — |
| 34 | MCP | `FmStatementDraftAnalyzeHandler` auf `ContactMatcher.ResolveAssignment` umstellen | Offen | — |
| 35 | MCP | Mehrdeutigkeitsausgabe in `fm_statement_draft_analyze` als niedrigkonfidente Kandidaten mit `ambiguous=true` umsetzen | Offen | — |
| 36 | MCP | `FmContactsSuggestTool.BuildResolutionSuggestionsAsync` auf `ContactMatcher.FindCandidates` umstellen | Offen | — |
| 37 | MCP | Mehrdeutigkeitsausgabe in `fm_contacts_suggest` als niedrigkonfidente Kandidaten mit `ambiguous=true` umsetzen | Offen | — |
| 38 | MCP | Nicht mehr benötigte Kontaktmatching-Replikate aus `McpSuggestionMatching` entfernen und Dokumentationskommentare anpassen | Offen | — |
| 39 | Tests | `ContactMatcherTests` für Namens-Mehrfachtreffer und Sortierung schreiben | Offen | — |
| 40 | Tests | `ContactMatcherTests` für Deduplikation Name+Alias desselben Kontakts schreiben | Offen | — |
| 41 | Tests | `ContactMatcherTests` für kollidierende Alias-Patterns und Blank-Regeln (inkl. Catch-all-Alias `*` matcht leeren Suchtext nicht) schreiben | Offen | — |
| 42 | Tests | `ContactMatcherTests` für Normalisierungssemantik schreiben: `FindCandidates_RecipientMode_NormalizesUmlauts` (Umlaute/ß, Groß-/Kleinschreibung, Trim) | Offen | — |
| 43 | Tests | `ContactMatcherTests` für Ist-Asymmetrie schreiben: `FindCandidates_SubjectMode_DoesNotNormalizeUmlautsInSearchText` | Offen | — |
| 44 | Tests | `ContactMatcherTests` für Alias-Wildcard-/Whitespace-Zweitpass-Semantik schreiben: `FindCandidates_AliasWhitespaceSecondPass_Matches` | Offen | — |
| 45 | Tests | `ContactMatcherTests` für Payment-Intermediary-Varianten schreiben | Offen | — |
| 46 | Tests | `ContactMatcherTests` für Self-/Fremdbank-/Empty-Recipient-Regeln schreiben | Offen | — |
| 47 | Tests | `ContactMatcherTests` für fehlenden Bankkontakt am Konto schreiben: `ResolveAssignment_NoBankContactOnAccount_NoFallbackAndNoForeignBankRedirect` | Offen | — |
| 48 | Tests | `EnumCoverageTests` um `ContactAssignmentMatchKind` und `ContactMatchNormalizationMode` ergänzen | Offen | — |
| 49 | Tests | `StatementDraftClassificationTests` um Otto.de/Westlotto-Mehrdeutigkeit ohne Auto-Zuordnung ergänzen | Offen | — |
| 50 | Tests | `StatementDraftClassificationTests` um Name+Alias unterschiedlicher Kontakte und Name+Alias desselben Kontakts ergänzen | Offen | — |
| 51 | Tests | `StatementDraftClassificationTests` um mehrdeutiges Payment-Subject ergänzen | Offen | — |
| 52 | Tests | `StatementDraftClassificationTests` um Unterdrückung von Known-Contact-Auto-Create bei Mehrdeutigkeit ergänzen | Offen | — |
| 53 | Tests | Reklassifikationstest für Entfernung einer alten automatischen Zuordnung bei neuer Mehrdeutigkeit schreiben | Offen | — |
| 54 | Tests | `Reclassify_NoMatch_KeepsAutomaticContact_ResetsStatus_NoAutoCreate` schreiben: kein Treffer behält `ContactId`, Status folgt Reset, kein Auto-Create | Offen | — |
| 55 | Tests | `Reclassify_ManualContact_IsPreservedAndAccounted` schreiben: manueller Kontakt und `Accounted`-Status bleiben nach Reklassifikation erhalten | Offen | — |
| 56 | Tests | `Reclassify_ManualSelfContact_RestoresCostNeutral` schreiben: manuell gewählter Self-Kontakt bleibt kontiert und `IsCostNeutral` ist wieder `true` | Offen | — |
| 57 | Tests | `Reclassify_ManualNonSelfContact_LeavesCostNeutralFalse` schreiben: manuell gewählter Nicht-Self-Kontakt bleibt kontiert und `IsCostNeutral` bleibt `false` | Offen | — |
| 58 | Tests | `Reclassify_ManualBankContact_IsNotRedirectedAndNotCostNeutral` schreiben: manuell gewählter Bankkontakt (als Fremdbank geseedet) wird nicht auf Self umgelenkt und bleibt nicht kostenneutral | Offen | — |
| 59 | Tests | `Reclassify_AnnouncedEntry_PreservesContactAndAnnouncedStatus` schreiben: vorgemerkter Entry behält Kontakt/Provenienz, Status bleibt `Announced` | Offen | — |
| 60 | Tests | `StatementDraftServiceTests` für manuelle Provenienz in `SetEntryContactAsync` (auch unveränderte Id gilt als manuell) und `SaveEntryAllAsync` ergänzen | Offen | — |
| 61 | Tests | `SaveEntryAll_ChangedContact_MarksManual` schreiben: save-all mit geänderter nicht-leerer Kontakt-Id setzt `IsContactManual=true` und kontiert | Offen | — |
| 62 | Tests | `SaveEntryAll_UnchangedContact_PreservesAutomaticFlag` schreiben: save-all mit unveränderter Id stuft automatische Zuordnung nicht hoch (Scope-Ausschluss 7) | Offen | — |
| 63 | Tests | `SaveEntryAll_ClearedContact_ResetsManualFlag` schreiben: Leeren der Kontakt-Id über save-all löscht Kontakt und Provenienz | Offen | — |
| 64 | Tests | `CreateAndAssign_Contact_MarksManual_AndSurvivesReclassification` schreiben: `ParentAssignmentService`-Zuordnung setzt `IsContactManual=true`, idempotenter No-op ändert Provenienz nicht, Reklassifikation erhält Kontakt | Offen | — |
| 65 | Tests | `ContactMerge_PreservesManualProvenance_OnTargetContact` schreiben: Merge erhält manuelle bzw. automatische Provenienz auf dem Zielkontakt | Offen | — |
| 66 | Tests | `PostingReversal_DerivedContact_IsAutomatic` schreiben: abgeleiteter Storno-Kontakt ist automatisch und reklassifizierbar | Offen | — |
| 67 | Tests | `BatchUpdate_AccountedStatusChange_PreservesContactProvenance` schreiben: Massen-Statussetzung mit unveränderter Id ändert Provenienz nicht | Offen | — |
| 68 | Tests | Backup-Roundtrip-Test für `IsContactManual` mit `replaceExisting: true` schreiben, sodass v3-Konstruktionspfad und `AssignBackupDto`-Apply-Pfad abgedeckt sind | Offen | — |
| 69 | Tests | Altbackup-Test ohne `IsContactManual` mit Default `false` schreiben | Offen | — |
| 70 | Tests | Service-Tests für owner-gefilterte Kandidatenermittlung und leere Ergebnisliste schreiben | Offen | — |
| 71 | Integrationstests | `ApiClientStatementDraftsTests` um Detail-GET mit deserialisierten `ContactCandidates` ergänzen | Offen | — |
| 72 | ViewModel-Tests | `QueryLookupAsync_EmptyQuery_ReturnsEntryCandidates` schreiben | Offen | — |
| 73 | ViewModel-Tests | `QueryLookupAsync_TypedQuery_UsesGenericContactSearch` schreiben | Offen | — |
| 74 | ViewModel-Tests | `QueryLookupAsync_NoCandidates_FallsBackToGenericContacts` schreiben | Offen | — |
| 75 | MCP-Tests | `DraftAnalyze_AmbiguousContactMatch_EmitsLowConfidenceCandidates_WithoutPersisting` schreiben | Offen | — |
| 76 | MCP-Tests | `ContactsSuggest_ResolutionMode_AmbiguousMatch_EmitsCandidates` schreiben | Offen | — |
| 77 | MCP-Tests | Bestehende eindeutige MCP-Kontakttests an zentrale Match-Entscheidung angleichen | Offen | — |
| 78 | Integrationstests | Neue Testklasse `McpStatementDraftContactAmbiguityTests` auf `McpIntegrationTestBase` anlegen: echte `tools/call`-Abnahme von `fm_statement_draft_analyze` im Mehrdeutigkeitsfall (niedrigkonfidente Kandidaten, `ambiguous=true`, keine Datenmutation) | Offen | — |
| 79 | Integrationstests | `tools/call`-Abnahme des eindeutigen Happy Path von `fm_statement_draft_analyze` gegen geseedete Kontakte ergänzen | Offen | — |
| 80 | Integrationstests | `tools/call`-Abnahme der Domain-Randwerte ergänzen: Kontaktname als Teilstring eines anderen Kontakts und Wildcard-Kollision zweier Kontakte | Offen | — |
| 81 | Integrationstests | `tools/call`-Abnahme des resolution mode von `fm_contacts_suggest` im Mehrdeutigkeitsfall ergänzen (kein `add_alias`-/Known-Contact-Vorschlag) | Offen | — |
| 82 | E2E-Tests | `StatementDraftContactAmbiguityPlaywrightTests` mit Happy Path Kandidatenanzeige → Auswahl → Speichern anlegen | Offen | — |
| 83 | E2E-Tests | E2E-Szenario für getippte Freitextsuche trotz vorhandener Kandidaten ergänzen | Offen | — |
| 84 | E2E-Tests | E2E-Szenario für generische Kontaktliste ohne Kandidaten ergänzen | Offen | — |
| 85 | E2E-Tests | Geometrische Assertions der Lookup-Dropdown-Elemente ergänzen | Offen | — |
| 86 | E2E-Tests | Pflicht-E2E-Szenario „Manuelle Auswahl überlebt Reklassifikation" ergänzen: nach manueller Auswahl auf der Entwurfs-Detailseite die Ribbon-Aktion `Ribbon_Reclassify` auslösen (synchroner `POST api/statement-drafts/{draftId}/classify`, kein Hintergrundtask), auf neu gerenderte Entry-Liste warten und Kontakt/kontierten Status prüfen | Offen | — |
| 87 | E2E-Tests | Pflicht-E2E-Szenario „Vorgemerkter Entry behält manuellen Kontakt und Announced-Status nach Reklassifikation" ergänzen (Muster aus `PreliminaryStatementDraftE2ETests` wiederverwenden) | Offen | — |
| 88 | E2E-Tests | Pflicht-E2E-Szenario „Create-and-assign aus dem Lookup erzeugt maßgebliche manuelle Zuordnung, die Reklassifikation überlebt" ergänzen bzw. `CreateContact_FromStatementEntryPage_ShouldAssignContactDirectly` erweitern | Offen | — |
| 89 | Regression | Betroffene Import-/Posting-Rule-/Lookup-E2E-Tests prüfen und bei zufällig mehrdeutigen Seeds eindeutige Daten verwenden | Offen | — |
| 90 | Regression | `StatementDraftSecurityClassificationTests` sowie die StatementDrafts-E2E-Suiten (`StatementDraftEntriesStatusColumnE2ETests`, `StatementDraftExportE2ETests`, `StatementDraftQuickEditValueTakeoverE2ETests`, `PreliminaryStatementDraftE2ETests`, `QuickEditSessionExpiryPlaywrightTests`) mit Erwartung „grün oder anzupassen“ ausführen und ggf. Seeds eindeutig machen | Offen | — |
| 91 | Verifikation | Unit-Tests CI-äquivalent für `FinanceManager.Tests` ausführen | Offen | — |
| 92 | Verifikation | Integrationstests CI-äquivalent für `FinanceManager.Tests.Integration` ausführen | Offen | — |
| 93 | Verifikation | E2E-Tests CI-äquivalent bzw. zumindest die neue betroffene Suite für `FinanceManager.Tests.E2E` ausführen | Offen | — |
| 94 | Projektregeln | Abschlussprüfung auf OwnerUserId-Filterung, Backup-Vollständigkeit, Enum-Coverage, DTO-Kompatibilität, Ribbon-/Ressourcenregeln und root-relative Pfade durchführen | Offen | — |
| 95 | MCP-Tests | `DraftAnalyze_AmbiguousContactMatch_EmitsNoNewContactSuggestion` schreiben: bei Mehrdeutigkeit erscheint kein `new_contact`-/Known-Contact-Vorschlag und kein hochkonfidenter Einzelvorschlag im Analyzer | Offen | — |
| 96 | MCP-Tests | `ContactsSuggest_ResolutionMode_UmlautReference_ResolvesLikeBefore` schreiben: resolution mode nutzt Modus `Recipient` (Umlaute/ß verhaltenswahrend) | Offen | — |
| 97 | Integrationstests | `ToolsCall_StatementDraftAnalyze_UmlautSubject_UsesPipelineParity` schreiben: echte `tools/call`-Abnahme, dass das Payment-Subject pipeline-paritär ohne Umlautumschreibung ausgewertet wird (extern sichtbare Verhaltensänderung) | Offen | — |
| 98 | Integrationstests | `ToolsCall_StatementDraftComplete_FillsContact_MarksManualAndSurvivesReclassification` schreiben: Kontaktlücke per echtem `tools/call` an `fm_statement_draft_complete` füllen → `IsContactManual=true` über die save-all-Regel → Reklassifikation erhält Kontakt und Kontierung | Offen | — |
