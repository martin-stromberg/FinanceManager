# Bestandsaufnahme: Tests und Testinfrastruktur

## Zusammenfassung

- `PostingReversalService` ist breit gegen fachliche Storno-Verknüpfungen, Gruppenverhalten, Owner-Prüfungen, nebenläufige Stornos und Rollback des Storno-Datenbankzustands abgesichert. Die Unit-Suite verwendet überwiegend EF Core InMemory und einen gemockten `IPostingAggregateService`; nur die gezielten Rollback-/Concurrency-Teilklassen verwenden dateibasiertes SQLite.
- In allen gefundenen Storno-Tests wird `IPostingAggregateService` gemockt oder nicht konkret ausgeführt. Kein vorhandener Storno-Test assertiert persistierte Aggregatbeträge nach einem Storno.
- `Account.CurrentBalance` wird in den Storno-Unit-, Integrations- und E2E-Tests nicht assertiert. Der einzige gefundene direkte Salden-Rollback-Assert steht in `StatementDraftBookingTests.BookAsync_ShouldRollbackAllChanges_WhenReassignThrowsDuringCommit` (`FinanceManager.Tests/Statements/StatementDraftBookingTests.cs:1419`) und betrifft die Kontoauszugbuchung, nicht `PostingReversalService`.
- Die Preliminary-Ersetzung ist auf Posting-Ebene abgesichert: vorläufige Postings werden als storniert markiert und auf `Amount == 0m` gesetzt; reale Nachfolgepostings sind nicht vorläufig und nicht storniert. Dieselben Tests assertieren weder den Kontosaldo noch die Summen der zugehörigen Posting-Aggregate.
- `SavingsPlanService.ReportActualBalanceAsync` ist fachlich für Differenzbuchung, Vorzeichen, Planverlinkung und Owner-Fehlfall getestet. Die vorhandenen Tests instanziieren den Service ohne `IPostingAggregateService` und assertieren keine Aggregatfortschreibung oder Atomarität zwischen Posting- und Aggregatspeicherung.
- Die Aggregatmaschinerie selbst ist gegen Schlüsselzusammenführung, Wiederverwendung über Speichervorgänge und getrennte Booking-/Valuta-Perioden getestet. Diese Tests decken keine Storno-, Preliminary- oder Saldo-Korrekturen ab.
- MCP-End-to-end und Browser-E2E belegen jeweils den realen Storno-Aufrufpfad bis zur persistierten Gruppenumkehr. Beide prüfen keine Kontosalden und keine Aggregate; der Browserpfad prüft zusätzlich Dialogverhalten, Navigation und Draft-Verlinkung.

## Testklassen und vorhandene Abdeckung

### `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs`

| Testmethode | Zeile | Geprüftes Ist-Verhalten |
|---|---:|---|
| `ReversePostingAsync_ShouldCreateReversalPosting_WhenCalledByOwner` | 76 | Owner kann stornieren; es entsteht ein neues Reversal-Posting und das Original ist als storniert markiert. |
| `ReversePostingAsync_ShouldReverseEntireGroup_WhenPostingBelongsToGroup` | 108 | Bei gruppiertem Ausgangsposting wird die gesamte Gruppe storniert. |
| `ReversePostingAsync_ShouldThrow_WhenPostingAlreadyReversed` | 140 | Bereits storniertes Posting wird abgelehnt. |
| `ReversePostingAsync_UserIsNotOwner_ThrowsTargetNotVerifiableException` | 162 | Fremder Owner führt zu `TargetNotVerifiableException`. |
| `ReversePostingAsync_PostingMissing_ThrowsTargetNotVerifiableException` | 182 | Fehlendes Zielposting führt zu `TargetNotVerifiableException`. |
| `ReversePostingAsync_ShouldThrow_WhenPostingIsReversal` | 195 | Ein Reversal-Posting kann nicht erneut storniert werden. |
| `ReversePostingAsync_ShouldThrow_WhenGroupIsPartiallyReversed` | 218 | Teilweise stornierte Gruppe wird als inkonsistenter Zustand abgelehnt. |
| `ReversePostingAsync_ShouldThrow_WhenPostingNotFound` | 248 | Nicht gefundenes Posting wird beim Ausführen abgelehnt. |
| `CanReverseAsync_ShouldReturnValid_WhenOwnerAndReversible` | 263 | Positive Vorprüfung für ein stornierbares Owner-Posting. |
| `GetRelatedPostingsAsync_ShouldReturnGroupMembers_ExcludingQueriedPosting` | 285 | Gruppenmitglieder werden ohne das abgefragte Posting zurückgegeben. |
| `CanReverseAsync_ShouldReturnInvalid_WhenPostingNotFound` | 315 | Fehlendes Posting ist in der Vorprüfung ungültig. |
| `CanReverseAsync_ShouldReturnInvalid_WhenUserIsNotOwner` | 334 | Fremdbesitz ist in der Vorprüfung ungültig. |
| `CanReverseAsync_ShouldReturnInvalid_WhenAlreadyReversed` | 357 | Bereits stornierter Zustand ist in der Vorprüfung ungültig. |
| `CanReverseAsync_ShouldReturnInvalid_WhenPostingIsReversal` | 383 | Reversal-Posting ist in der Vorprüfung ungültig. |
| `CanReverseAsync_ShouldReturnInvalid_WhenGroupIsPartiallyReversed` | 408 | Teilweise stornierte Gruppe ist in der Vorprüfung ungültig. |
| `ReversePostingAsync_ShouldCreateReversalWithNegatedAmount` | 441 | Das Reversal-Posting erhält den negierten Betrag des Originals. |
| `ReversePostingAsync_ShouldMarkOriginalPostingAsReversed` | 467 | Das Original erhält Storno-Verknüpfung/-Markierung. |
| `ReversePostingAsync_ShouldSetReversalForPostingId_OnReversalPosting` | 492 | Das Reversal-Posting verweist über `ReversalForPostingId` auf das Original. |
| `ReversePostingAsync_ShouldCreateStatementDraft` | 517 | Die Stornierung erzeugt einen Reversal-StatementDraft. |
| `ReversePostingAsync_StatementDraftEntry_ShouldMirrorOriginalPosting` | 542 | Der Draft-Eintrag spiegelt das Originalposting. |
| `ReversePostingAsync_ShouldReturnReversedPostingIds_InResult` | 570 | Das Ergebnis enthält die IDs der stornierten Postings. |
| `CanReverseAsync_PostingWithoutResolvableOwner_ReturnsInvalidInsteadOfThrowing` | 595 | Nicht auflösbarer Owner führt in der Vorprüfung zu Invalid statt Ausnahme. |
| `ReversePostingAsync_ShouldAssignSharedGroupId_ToAllReversalPostings` | 629 | Alle Reversal-Postings erhalten eine gemeinsame neue Gruppen-ID. |
| `ReversePostingAsync_ShouldBookReversalIntoSameAccount` | 662 | Das Bank-Reversal-Posting bleibt demselben Konto zugeordnet. |
| `ReversePostingAsync_ShouldReverseExactlyOnePosting_WhenPostingHasNoGroup` | 687 | Ungroupiertes Posting erzeugt genau eine Gegenbuchung. |
| `GetRelatedPostingsAsync_ShouldReturnEmpty_WhenPostingHasGroupIdEmpty` | 725 | Ohne Gruppe gibt es keine Related Postings. |
| `ReversePostingAsync_StatementDraftEntry_ShouldAssignContact_FromContactPosting` | 753 | Der erzeugte Draft übernimmt die Kontakt zuordnung aus einem Contact-Posting. |
| `PostingReversal_DerivedContact_IsAutomatic` | 794 | Der abgeleitete Kontakt des Storno-Drafts ist automatisch klassifiziert. |
| `ReversePostingAsync_StatementDraftEntry_ShouldAssignSavingsPlan_FromSavingsPlanPosting` | 829 | Der Draft übernimmt die SavingsPlan-Zuordnung. |
| `ReversePostingAsync_StatementDraftEntry_ShouldAssignSecurity_WithFeesAndTaxes` | 870 | Der Draft bildet Security-, Fee- und Tax-Postings ab. |
| `ReversePostingAsync_ShouldInvalidatePortfolioCache_WhenReversalIncludesSecurityPosting` | 924 | Bei Security-Beteiligung wird der Portfolio-Analyse-Cache invalidiert. |
| `ReversePostingAsync_ShouldNotInvalidatePortfolioCache_WhenReversalHasNoSecurityPosting` | 963 | Ohne Security-Posting erfolgt keine Portfolio-Cache-Invalidierung. |
| `ReversePostingAsync_ShouldNotThrow_WhenPortfolioCacheServiceIsNull` | 988 | Fehlender optionaler Portfolio-Cache-Service verhindert die Stornierung nicht. |
| `ReversePostingAsync_SecurityReversal_InvalidatesReturnCacheOnceForSecurityAndOwner` | 1028 | Bei Security-Storno wird der Return-Analysis-Cache genau einmal für Security und Owner invalidiert. |
| `ReversePostingAsync_ReversalWithoutSecurity_DoesNotInvalidateReturnCache` | 1077 | Ohne Security erfolgt keine Return-Cache-Invalidierung. |
| `ReversePostingAsync_CommittedReversalSurvivesCacheInvalidationFailure` | 1104 | Verhalten bei Return-Cache-Fehler im Zusammenhang mit bereits committeter Stornierung. |

### `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests_*.cs`

| Datei / Testmethode | Zeile | Geprüftes Ist-Verhalten |
|---|---:|---|
| `PostingReversalServiceTests_Concurrency.cs` / `ReversePostingAsync_ConcurrentReversalsOfSamePosting_AllowsOnlyOneReversalGroup` | 29 | Zwei überlappende relationale Storno-Transaktionen auf dasselbe Posting erzeugen nur eine Reversal-Gruppe; genau ein Aufruf ist erfolgreich und genau einer wird als Concurrency-Fehler abgelehnt. |
| `PostingReversalServiceTests_ErrorClassification.cs` / `CanReverseAsync_WhenPostingNotFound_ReportsNotFoundKind` | 67 | Fehlendes Posting wird mit spezifischem Invalid-Kind klassifiziert. |
| `PostingReversalServiceTests_ErrorClassification.cs` / `CanReverseAsync_WhenAlreadyReversed_ReportsAlreadyReversedKind` | 86 | Bereits stornierter Zustand wird mit spezifischem Invalid-Kind klassifiziert. |
| `PostingReversalServiceTests_ErrorClassification.cs` / `CanReverseAsync_WhenUserIsNotOwner_ReportsNotAuthorizedKind` | 111 | Fremdbesitz wird mit spezifischem Invalid-Kind klassifiziert. |
| `PostingReversalServiceTests_ErrorClassification.cs` / `ReversePostingAsync_WhenAlreadyReversed_ThrowsPostingAlreadyReversedException` | 135 | Die Ausführung wirft die spezialisierte Already-Reversed-Ausnahme. |
| `PostingReversalServiceTests_OwnerConsistency.cs` / `CanReverseAsync_GroupMembersOwnedByDifferentUsers_ReturnsInvalid` | 71 | Gruppenmitglieder verschiedener Owner machen die Vorprüfung ungültig. |
| `PostingReversalServiceTests_OwnerConsistency.cs` / `ReversePostingAsync_GroupMembersOwnedByDifferentUsers_DoesNotReverseAnyMember` | 99 | Bei Owner-Inkonsistenz wird kein Gruppenmitglied storniert. |
| `PostingReversalServiceTests_OwnerConsistency.cs` / `CanReverseAsync_RequestedPostingReferencesDifferentOwners_ReturnsInvalid` | 130 | Ein Posting mit Referenzen verschiedener Owner ist nicht stornierbar. |
| `PostingReversalServiceTests_OwnerConsistency.cs` / `CanReverseAsync_UnresolvableReferenceInGroup_ReturnsInvalidWithOwnerNotResolvableKind` | 161 | Nicht auflösbare Referenz in der Gruppe wird failsafe als Owner-Problem klassifiziert. |
| `PostingReversalServiceTests_OwnerConsistency.cs` / `ReversePostingAsync_SharedGroupIdWithDeletedForeignEntities_DoesNotReverseAnyMember` | 191 | Gelöschte Fremdentities in einer gemeinsamen Gruppe verhindern jede Teilstornierung. |
| `PostingReversalServiceTests_OwnerConsistency.cs` / `CanReverseAsync_OwnGroupWithDeletedContactReference_FailsClosed` | 224 | Eigene Gruppe mit gelöschter Kontakt-Referenz wird failsafe abgelehnt. |
| `PostingReversalServiceTests_OwnerlessPostings.cs` / `ReversePostingAsync_SecurityPostingWithoutAccountInBankGroup_DoesNotFailWithCannotDetermineOwner` | 111 | Security-Posting ohne `AccountId` kann über die Bankgruppe als Owner-Kontext storniert werden. |
| `PostingReversalServiceTests_OwnerlessPostings.cs` / `CanReverseAsync_SecurityPostingWithoutAccountInBankGroup_ReturnsValid` | 153 | Dieselbe Konstellation ist in der Vorprüfung gültig. |
| `PostingReversalServiceTests_OwnerlessPostings.cs` / `ReversePostingAsync_ContactPostingWithoutAccountInBankGroup_ReversesGroup` | 181 | Contact-Posting ohne `AccountId` in einer Bankgruppe kann gruppenweise storniert werden. |
| `PostingReversalServiceTests_OwnerlessPostings.cs` / `ReversePostingAsync_SavingsPlanPostingWithoutAccountInBankGroup_ReversesGroup` | 214 | SavingsPlan-Posting ohne `AccountId` in einer Bankgruppe kann gruppenweise storniert werden. |
| `PostingReversalServiceTests_OwnerlessPostings.cs` / `ReversePostingAsync_UnresolvableDirectEntity_FailsClosedDespiteResolvableBankOwner` | 249 | Trotz auflösbarem Bank-Owner verhindert eine nicht auflösbare direkte Entity die Stornierung. |
| `PostingReversalServiceTests_OwnerlessPostings.cs` / `CanReverseAsync_UngroupedSavingsPlanActualReportWithoutBankPosting_ReturnsInvalid` | 283 | Eine ungruppierte SavingsPlan-Istmeldung ohne Bankposting ist nicht stornierbar. |
| `PostingReversalServiceTests_OwnerlessPostings.cs` / `ReversePostingAsync_UngroupedSavingsPlanActualReportWithoutBankPosting_DoesNotCreatePartialReversal` | 311 | Bei dieser nicht stornierbaren SavingsPlan-Istmeldung entsteht keine Teilstornierung. |
| `PostingReversalServiceTests_OwnerlessPostings.cs` / `ReversePostingAsync_StatementDraftMirrorsGroupBankPosting_WhenSecurityPostingWasRequested` | 341 | Bei angefragtem Security-Posting spiegelt der erzeugte Draft das Bankposting der Gruppe. |
| `PostingReversalServiceTests_OwnerlessPostings.cs` / `ReversePostingAsync_DirectSecurityPostingInvalidatesPortfolioCache` | 382 | Direktes Security-Posting löst Portfolio-Cache-Invalidierung aus. |
| `PostingReversalServiceTests_RollbackReset.cs` / `ReversePostingAsync_AbortedWithCancelledToken_SubsequentSavePersistsNoPartialReversal` | 35 | Ein durch abgebrochenen Caller-Token mitten in der Transaktion fehlschlagender Storno persistiert auch nach einem späteren nicht abgebrochenen `SaveChangesAsync` keine Reversal-Postings, keine Storno-Markierung und keinen Reversal-Draft. |
| `PostingReversalServiceTests_RollbackReset.cs` / `ReversePostingAsync_CacheInvalidationFailsAtTransactionalBoundary_PersistsNoSuccessfulReversalWithFailureState` | 123 | Ein Fehler der Portfolio-Cache-Invalidierung an der Transaktionsgrenze rollt die vollständige Stornierung zurück; Datenbank und ChangeTracker enthalten keine erfolgreiche Stornierung mit gleichzeitigem Fehlerstatus. |

### `FinanceManager.Tests/Statements/StatementDraftBookingTests.cs`

| Testmethode | Zeile | Geprüftes Ist-Verhalten |
|---|---:|---|
| `Booking_SingleEntry_ShouldNotCommitWholeDraft_And_RemoveOnlyThatEntry` | 163 | Einzelbuchung entfernt nur den gebuchten Entry und committet nicht den ganzen Draft. |
| `Booking_SelfContact_ShouldRequireConfirmation_AndCreateBankAndContactPostings` | 318 | Self-Contact-Buchung erzeugt Bank- und Contact-Posting; zusätzlich werden je acht Bank- und Contact-Aggregatzeilen für Booking/Valuta über Month/Quarter/HalfYear/Year erwartet. |
| `Booking_SelfContactWithSavingsPlan_ShouldCreateBankContactAndSavingsPostings` | 383 | Buchung mit SavingsPlan erzeugt Bank-, Contact- und SavingsPlan-Posting; das SavingsPlan-Posting erhält `-100m`; je acht Aggregatzeilen der drei Kinds werden gezählt. |
| `Booking_SplitDrafts_ParentCreatesZeroAndChildPostings_AndBothCommitted` | 445 | Splitbuchung erzeugt Parent-Nullposting und Child-Postings und committet beide Drafts. |
| `Booking_CreatesSecurityTradeFeeTaxPostings_WithSixDecimalQuantity_AndSumsToEntryAmount_ForBuy` | 822 | Security-Kauf erzeugt Haupt-, Fee- und Tax-Postings mit erwarteten Vorzeichen und sechsstellige Quantity; Beträge summieren sich auf den Entry-Betrag. |
| `Booking_CreatesSecurityPostings_ForSell_WithExpectedSigns_AndSumsToEntryAmount` | 869 | Security-Verkauf erzeugt Postings mit erwarteten Vorzeichen und Summenregel. |
| `Booking_CreatesSecurityPostings_ForDividend_QuantityOptional_AndSumsToEntryAmount` | 915 | Dividendepostings folgen der Summenregel; Quantity ist optional. |
| `Booking_Dividend_WithTaxOnly_Net1188_ShouldCreateMain1356_AndTax168` | 962 | Dividenden-/Steuerbeträge werden im positiven Fall erwartet aufgeteilt. |
| `Booking_Dividend_Storno_NegativeValues_ShouldCreateMainMinus184_TaxPlus022` | 1005 | Negative Dividenden-/Steuerwerte einer Storno-Buchung erzeugen die erwarteten negativen/positiven Postingbeträge. |
| `Booking_Dividend_PositiveValues_ShouldCreateMainPlus184_TaxMinus022` | 1049 | Positive Dividenden-/Steuerwerte erzeugen die erwarteten Haupt- und Steuerbeträge. |
| `BookAsync_SecurityPosting_InvalidatesPortfolioAnalysisReportCache` | 1092 | Security-Buchung invalidiert den Portfolio-Analyse-Cache. |
| `BookAsync_NormalPostingOnNonSecurityAccount_DoesNotInvalidatePortfolioAnalysisReportCache` | 1134 | Normale Buchung ohne Security invalidiert diesen Cache nicht. |
| `Booking_ShouldRejectAsAlreadyProcessed_WhenDraftWasAlreadyBooked` | 1331 | Bereits gebuchter Draft wird als bereits verarbeitet abgelehnt. |
| `Booking_ShouldRejectWithInProgress_WhenDraftGuardIsAlreadyActive` | 1362 | Aktive Buchungs-Sperre führt zu `BOOKING_IN_PROGRESS`. |
| `BookAsync_ShouldRollbackAllChanges_WhenReassignThrowsDuringCommit` | 1388 | Simulierter Attachment-Reassign-Fehler während der Buchungstransaktion rollt Draftstatus, Kontosaldo, Postings, Aggregate und Guard vollständig zurück; explizit werden `CurrentBalance == 0m`, keine Postings, keine Aggregate und keine Guards in einem frischen SQLite-Kontext assertiert. |
| `BookAsync_ShouldReturnInProgress_ForSecondConcurrentAttemptOnSameDraft` | 1431 | Zweiter gleichzeitiger Buchungsversuch auf denselben Draft wird durch den Guard als In-Progress abgelehnt. |
| `BookAsync_ShouldReturnAlreadyProcessed_WhenSpecificEntryWasPreviouslyBooked` | 1531 | Bereits gebuchter Einzel-Entry wird als bereits verarbeitet erkannt. |
| `CreatePreliminaryDraftAsync_Should_CreatePreliminaryDraft_ForAccount` | 1567 | Der vorläufige Draft wird mit Konto und `IsPreliminary` erzeugt. |
| `BookAsync_PreliminaryDraft_ShouldCreatePreliminaryPostings` | 1585 | Beim Buchen eines vorläufigen Drafts erhalten alle erzeugten Postings `IsPreliminary == true`. |
| `BookAsync_RealDraft_ShouldReversePreliminaryPostings` | 1616 | Beim Buchen eines realen Drafts desselben Kontos werden vorherige vorläufige Postings als storniert markiert, auf `Amount == 0m` gesetzt und erhalten `OriginalAmount`; reale Postings sind nicht vorläufig und nicht storniert. |
| `BookAsync_SecondPreliminaryDraft_ShouldNotReversePreliminaryPostings` | 1673 | Eine zweite vorläufige Buchung storniert bestehende vorläufige Postings nicht; erste Beträge bleiben ungleich null. |
| `BookAsync_FinalBookingReplacingPreliminarySecurity_InvalidatesReplacedSecurityReturnCache` | 1970 | Beim Ersetzen einer vorläufigen Security-Position wird deren Return-Cache auch dann invalidiert, wenn die finale Buchung selbst diese Security nicht enthält. |
| `BookAsync_FinalBookingReplacingPreliminarySecurity_DeduplicatesWhenFinalBookingContainsSameSecurity` | 2008 | Ersetzung und Neubuchung derselben Security führen nur zu einer deduplizierten Cache-Invalidierung. |
| `BookAsync_RebookingAlreadyBookedEntry_LeavesPreliminarySecurityPostingsUntouched` | 2042 | Ein erneuter Buchungsversuch eines bereits gebuchten Entrys verändert aktive vorläufige Security-Postings nicht und invalidiert keinen Cache. |
| `BookAsync_CommittedBookingSurvivesCacheInvalidationFailure` | 2103 | Wirft die Return-Cache-Invalidierung nach erfolgreichem Buchungscommit, bleiben die gebuchten Postings persistent und die ursprüngliche Cache-Ausnahme erreicht den Aufrufer. |

Weitere vorhandene Tests in derselben Datei decken Validierungsfehler, Split-Intermediaries, Security-Validierung, wiederkehrende SavingsPlans und PostingType-Mapping ab; sie sind für die hier untersuchte Salden-/Aggregatatomarität nur indirekt relevant.

### `FinanceManager.Tests/Savings/SavingsPlanServiceActualReportTests.cs`

| Testmethode | Zeile | Geprüftes Ist-Verhalten |
|---|---:|---|
| `ReportActualBalanceAsync_CreatesMarkedDifferencePostingWithoutAccount` | 36 | Die Istmeldung erzeugt ein als `ActualReport` markiertes SavingsPlan-Posting mit der Differenz `75.30m`, ohne `AccountId` und mit `SavingsPlanId` des Plans. |
| `ReportActualBalanceAsync_AccumulatedMatchesReportedBalance` | 59 | Nach der Istmeldung entspricht der über `GetAsync` gelesene akkumulierte Planbetrag dem gemeldeten Saldo. |
| `ReportActualBalanceAsync_BelowAccumulated_CreatesNegativePosting` | 78 | Eine Abwärtskorrektur erzeugt eine negative Differenz (`-40m`). |
| `ReportActualBalanceAsync_LinkedPlan_ThrowsInvalidOperationException` | 95 | Bei verlinktem Konto wird die Istmeldung abgelehnt und es wird kein Posting erzeugt. |
| `ReportActualBalanceAsync_UnknownPlan_ThrowsArgumentException` | 113 | Unbekannter oder fremder Plan wird mit `ArgumentException` abgelehnt. |

### `FinanceManager.Tests/Aggregates/PostingAggregatesTests.cs`

| Testmethode | Zeile | Geprüftes Ist-Verhalten |
|---|---:|---|
| `UpsertAggregates_ShouldNotCreateDuplicates_ForSameKey_InSingleContextSession` | 53 | Zwei Upserts desselben Konto-/Monatsschlüssels in einer DbContext-Session erzeugen nur eine Booking- und eine Valuta-Aggregatzeile; beide summieren `150m`. |
| `UpsertAggregates_ShouldHonorUniqueIndex_AcrossSaves` | 93 | Dasselbe Verhalten gilt über zwei getrennte `SaveChangesAsync`-Vorgänge hinweg; Booking- und Valuta-Monatsaggregat summieren jeweils `150m`. |
| `Rebuild_ShouldCreateBookingAndValutaAggregates_AndSeparateValutaPeriods` | 135 | `RebuildForUserAsync` erzeugt Booking-Aggregate nach Buchungsdatum und getrennte Valuta-Aggregate nach Valutadatum; Januar-Booking summiert `300m`, Valuta Januar/Februar `100m`/`200m`. |

### `FinanceManager.Tests.Integration/McpPostingReverseEndToEndTests.cs`

| Testmethode | Zeile | Geprüftes Ist-Verhalten |
|---|---:|---|
| `FmPostingReverse_ToolsCall_SecurityPostingWithoutAccount_CompletesApprovalAndReversesGroup` | 82 | Echter `/mcp`-JSON-RPC-Aufruf `fm_posting_reverse` mit PAT und PerAction-Approval: Enqueue, persistente Pending-Request, Approval über API, Ausführung durch Hosted Queue Dispatcher, `fm_task_status` mit `Executed` und `applied=true`; danach sind alle vier Originalpostings storniert, vier positive Reversal-Postings existieren in einer gemeinsamen Gruppe, das Bank-Reversal ist demselben Konto zugeordnet und ein `REVERSAL_`-StatementDraft existiert. |

### `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs`

| Testmethode | Zeile | Geprüftes Ist-Verhalten |
|---|---:|---|
| `ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates` | 48 | Realer Browserpfad: Owner öffnet die Karte eines Security-Postings ohne `AccountId`, klickt `Reverse`, der zentrale Bestätigungsdialog ist modal und erklärt den Reversal-Draft verständlich; vor Bestätigung ist nichts storniert, danach navigiert die UI auf das Reversal-Posting mit `statementDraft=`-Parameter, ohne Fehlermeldung, und die Gruppe ist vollständig storniert. |
| `ReverseSecurityPosting_StatementDraftLink_NavigatesToCreatedDraft` | 113 | Der `OpenStatementDraft`-Button auf der Reversal-Karte navigiert app-relativ zur Karte des serverseitig erzeugten `REVERSAL_`-Drafts und zeigt dort den Buchungstext des ursprünglichen Bankpostings. |
| `ReverseSecurityPosting_DirectAccessWithoutQueryParam_LinkIsHidden` | 180 | Direkter Zugriff auf das Reversal-Posting ohne Query-Parameter blendet den StatementDraft-Link vollständig aus und zeigt keinen Fehler. |
| `ReverseNonReversiblePosting_ShowsImmediateLocalizedFeedbackWithoutDialog` | 233 | Eine ungruppierte SavingsPlan-Istmeldung ohne Bankposting zeigt nach Klick sofort verständliche lokalisierte Feedback-Texte, öffnet keinen Bestätigungsdialog, navigiert nicht und persistiert keine Teilstornierung. |
| `ReverseAlreadyReversedPosting_ShowsLocalizedFeedbackWithoutDialog` | 297 | Ein bereits storniertes Posting liefert sofort lokalisiertes Feedback ohne Bestätigungsdialog und ohne weitere Datenbankmutation. |
| `ReverseSecurityPosting_ConfirmationCancel_KeepsGroupUnchanged` | 341 | Abbrechen des Bestätigungsdialogs verändert die Gruppe nicht und erzeugt keine Gegenpostings. |
| `ReverseSecurityPosting_ConfirmationsDisabled_ExecutesWithoutDialog` | 364 | Bei deaktivierter Benutzeroption `ShowConfirmations` wird ohne Dialog ausgeführt und die Gruppe vollständig storniert. |

## Testsetup und Hilfsmethoden

| Hilfsmethode/Klasse | Datei/Zeilen | Bereitgestellte Daten oder Verhalten |
|---|---|---|
| `PostingReversalServiceTests.CreateContext` | `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs:27-34` | Frische EF-Core-InMemory-Datenbank je Test; `TransactionIgnoredWarning` wird unterdrückt. |
| `PostingReversalServiceTests.CreateService` | `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs:36-44` | Erzeugt `PostingReversalService` mit `Mock.Of<IPostingAggregateService>()`, `NullLogger` und optionalen Cache-Mocks. Dadurch werden Aggregat-Aufrufe nicht mit echter Persistenz geprüft. |
| `PostingReversalServiceTests.CreateAccount` / `CreatePosting` | `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs:46-68` | Erzeugt einfaches Girokonto und gruppiertes Bankposting mit Standardbetrag `100m` und Buchungsdatum 15.01.2025. |
| `TimeoutOnFirstReversalInsertInterceptor` | `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests_RollbackReset.cs:300 ff.` | Bricht den ersten Reversal-INSERT mit bereits gekündigtem Caller-Token ab und simuliert damit den MCP-Execution-Timeout innerhalb der Transaktion. |
| `GatedFirstPostingWriteInterceptor` / `SecondValidationDataLoadedInterceptor` | `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests_Concurrency.cs:437-535` | Steuern zwei überlappende SQLite-Storno-Transaktionen so, dass die zweite Validierung auf veraltetem unverändertem Zustand beruht, bevor die erste committet. |
| `StatementDraftBookingTests.Create` | `FinanceManager.Tests/Statements/StatementDraftBookingTests.cs:113-130` | SQLite In-Memory über offene `SqliteConnection("DataSource=:memory:")`, `EnsureCreated`, Owner-User plus Self-Contact; produktiver `PostingAggregateService` und `StubAccountService` im `StatementDraftService`. |
| `StatementDraftBookingTests.AddAccountAsync` | `FinanceManager.Tests/Statements/StatementDraftBookingTests.cs:134-143` | Legt Bank-Contact und Account des Owners an; Startsaldo bleibt der Entitätsstandard. |
| `StatementDraftBookingTests.CreateDraftAsync` | `FinanceManager.Tests/Statements/StatementDraftBookingTests.cs:145-155` | Legt einen `StatementDraft` mit optionalem `DetectedAccountId` direkt in der Datenbank an. |
| `ControlledAttachmentService` | `FinanceManager.Tests/Statements/StatementDraftBookingTests.cs:um 95` | Test-Double, dessen `ReassignAsync` kontrolliert eine Ausnahme werfen kann; Grundlage des Buchungs-Rollbacktests. |
| `CreateSutWithReturnAnalysis` | `FinanceManager.Tests/Statements/StatementDraftBookingTests.cs:1780 ff.` | Erzeugt `StatementDraftService` mit einem injizierbaren Return-Analysis-Mock. |
| `AddPreliminarySecurityGroupAsync` | `FinanceManager.Tests/Statements/StatementDraftBookingTests.cs:1947-1967` | Legt direkt eine vorläufige Bank/Security-Gruppe mit `-500m`, Security-Subtype Buy und Quantity `5m` an; keine Aggregat- oder Saldeninitialisierung. |
| `SavingsPlanServiceActualReportTests.Create` | `FinanceManager.Tests/Savings/SavingsPlanServiceActualReportTests.cs:16-24` | SQLite In-Memory über offene Verbindung und `EnsureCreated`; wichtig: `new SavingsPlanService(db)` ohne `IPostingAggregateService`. |
| `SavingsPlanServiceActualReportTests.AddPlan` | `FinanceManager.Tests/Savings/SavingsPlanServiceActualReportTests.cs:27-32` | Legt einen offenen SavingsPlan ohne verlinkte Konten an. |
| `PostingAggregatesTests.CreateSqliteContext` | `FinanceManager.Tests/Aggregates/PostingAggregatesTests.cs:25-35` | SQLite In-Memory und `EnsureCreated`. |
| `PostingAggregatesTests.CreateService` | `FinanceManager.Tests/Aggregates/PostingAggregatesTests.cs:37-49` | Produktiver `PostingAggregateService` in einem `StatementDraftService` mit `StubAccountService`; Reflection ruft die private `UpsertAggregatesAsync`-Hilfsmethode. |
| `McpPostingReverseEndToEndTests.SeedSecurityReversalGroupAsync` | `FinanceManager.Tests.Integration/McpPostingReverseEndToEndTests.cs:45-79` | Produktionähnliche Security-Buchungsgruppe: Bankposting `-1050m` mit Konto plus Security-Buy `-1000m`, Fee `-30m`, Tax `-20m` ohne `AccountId` in einer gemeinsamen Gruppe. Es wird kein Kontosaldo initialisiert oder assertiert. |
| `McpIntegrationTestBase` | `FinanceManager.Tests.Integration/Infrastructure/McpIntegrationTestBase.cs:17-91` | Gemeinsames MCP-Integrationssetup: aktiviert MCP, stellt PATs über die Admin-API aus und führt echte `tools/call`-JSON-RPC-Requests gegen `/mcp` aus. |
| `SecurityReversalSeedHelper.SeedSecurityReversalGroupAsync` | `FinanceManager.Tests.E2E/Helpers/SecurityReversalSeedHelper.cs:70-115` | Seedet für Browser-E2E direkt in SQLite die gleiche produktionähnliche Vierergruppe wie im MCP-Test; kein initialer `AdjustBalance`-Aufruf. |
| `PostingReversalPlaywrightTests` Hilfsmethoden | `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs:402-700` | Login/Seeding, Kartennavigation, stabile Blazor-Renderzustände, Dialogbestätigung/-abbruch, vollständige bzw. unveränderte Gruppenprüfung in der Datenbank, Screenshots und Benutzeroptionen. |

## Transaktions- und Provider-Eigenschaften

| Testbereich | Provider / Datenbank | Transaktionsaussagekraft |
|---|---|---|
| `PostingReversalServiceTests.cs` sowie `_ErrorClassification`, `_OwnerConsistency`, `_OwnerlessPostings` | EF Core InMemory mit jeweils neuer Datenbank (`UseInMemoryDatabase(Guid.NewGuid().ToString())`) | InMemory ignoriert echte relationale Transaktionen; die Warnung wird aktiv unterdrückt. Diese Tests prüfen Objektzustände und Service-Verzweigungen, aber kein echtes Datenbank-Rollback. |
| `PostingReversalServiceTests_RollbackReset.cs` | Dateibasiertes SQLite im Temp-Verzeichnis mit `Pooling=False` und WAL | Echte relationale Transaktionen und Rollbacks werden über mehrere DbContexts hinweg geprüft. Der Test kann persistierte Teilzustände nach Fehlern zuverlässig ausschließen. |
| `PostingReversalServiceTests_Concurrency.cs` | Dateibasiertes SQLite im Temp-Verzeichnis mit `Pooling=False` und WAL plus Command-Interceptoren | Echte konkurrierende relationale Transaktionen werden deterministisch orchestriert; der Test prüft Serialisierung/Concurrency des Stornoübergangs. |
| `StatementDraftBookingTests.cs` | SQLite In-Memory über eine offene `SqliteConnection` und `EnsureCreated` | Relationale SQLite-Transaktionen sind grundsätzlich aktiv; der Rollbacktest prüft mit einem zweiten DbContext auf derselben Verbindung echte Persistenz. |
| `SavingsPlanServiceActualReportTests.cs` | SQLite In-Memory über eine offene `SqliteConnection` und `EnsureCreated` | Relationale Transaktionen wären prüfbar; die vorhandenen Tests erzeugen jedoch keine Fehler zwischen den beiden produktiven Speichervorgängen und injizieren keinen Aggregatservice. |
| `PostingAggregatesTests.cs` | SQLite In-Memory und `EnsureCreated` | Persistente Aggregatzeilen und unique-artige Wiederverwendung über Saves sind relational prüfbar; es wird kein Transaktionsabbruch getestet. |
| Integrationstests mit `TestWebApplicationFactory` | benanntes SQLite-InMemory-Shared-Cache über `Data Source=file:<name>?mode=memory&cache=shared;Default Timeout=30`, Anchor-Connection und `Database.Migrate()` (`FinanceManager.Tests.Integration/Infrastructure/TestWebApplicationFactory.cs:180-235`) | Der Testserver nutzt reales SQLite und damit echte relationale Transaktionen über HTTP/MCP/Hosted Services hinweg. Die benannte Shared-Cache-Datenbank ist je Factory isoliert. |
| E2E mit `PlaywrightWebAppFixture` | reale `FinanceManager.Web`-Instanz gegen eine frische dateibasierte SQLite-Datenbank im Temp-Verzeichnis (`FinanceManager.Tests.E2E/Infrastructure/PlaywrightWebAppFixture.cs:112-137`) | Vollständig realer Produktionshost mit relationaler SQLite-Persistenz; Transaktionsverhalten ist grundsätzlich produktionsnah, die vorhandenen E2E-Storno-Tests injizieren aber keine Fehler innerhalb der Transaktion. |

## Offensichtlich nicht abgedeckte Konsistenzaspekte

- Kein vorhandener `PostingReversalService`-Test assertiert `Account.CurrentBalance` vor oder nach erfolgreichem Storno. Die Seed-Hilfen der Storno-Tests initialisieren den Kontosaldo nicht entsprechend der vorhandenen Bankpostings.
- Kein vorhandener `PostingReversalService`-Test verwendet den produktiven `PostingAggregateService` zur Verifikation persistierter Aggregatbeträge nach Storno; Standard ist `Mock.Of<IPostingAggregateService>()`.
- Der relationale Rollbacktest `ReversePostingAsync_CacheInvalidationFailsAtTransactionalBoundary_PersistsNoSuccessfulReversalWithFailureState` prüft Postings, Storno-Markierungen, Draft und ChangeTracker, nicht jedoch Kontosaldo oder Aggregate.
- Die Preliminary-Ersetzungs-Tests prüfen `IsReversed`, `Amount == 0m`, `OriginalAmount` und die Flags der realen Nachfolgepostings. Sie prüfen nicht, ob die ursprünglich addierten vorläufigen Aggregatbeiträge wieder entfernt wurden und nicht, ob der Kontosaldo nach Ersetzung der tatsächlichen realen Summe entspricht.
- `AddPreliminarySecurityGroupAsync` legt vorläufige Security-Daten direkt an, ohne zugehörige Aggregate oder Kontosalden zu initialisieren; dadurch ist die Ausgangskonsistenz der Geldseite in diesen Tests nicht hergestellt.
- Die SavingsPlan-Istmeldungstests erzeugen `SavingsPlanService` ohne Aggregatservice. Dadurch kann weder die normale Aggregatfortschreibung noch ein Fehler zwischen erstem Posting-`SaveChangesAsync` und zweitem Aggregat-`SaveChangesAsync` beobachtet werden.
- Für `SavingsPlanService.ReportActualBalanceAsync` existiert kein Test mit Fehlerinjektion in `IPostingAggregateService.UpsertForPostingAsync` oder im zweiten Speichervorgang.
- Die Aggregat-Upsert-Tests prüfen additive Neubuchungen und Rebuild, aber keine negativen Korrekturbeiträge, keine Nullbetrags-Reversalmarker und keine Preliminary-Ersetzung.
- Der MCP-End-to-end-Test prüft den vollständigen Genehmigungs- und Gruppenstorno-Pfad, jedoch weder `fm_accounts_overview`/`CurrentBalance` noch Aggregatwerte nach der Ausführung.
- Die Browser-E2E-Storno-Tests prüfen Navigation, Dialogverhalten, Fehlertexte und persistierte Posting-Gruppen, aber nicht den in UI-Übersicht oder Kontodetail angezeigten Kontosaldo.
- Es wurde kein Test gefunden, der eine massenhafte Rückabwicklung vieler Buchungen an einem einzelnen Datum (insbesondere den fachlich genannten Fall von 82 Buchungen am 29.05.2026) gegen Rohsumme, Kontosaldo und Aggregate abgleicht.
