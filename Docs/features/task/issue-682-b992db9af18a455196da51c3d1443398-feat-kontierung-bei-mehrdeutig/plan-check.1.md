# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan lückenhaft

Der Plan ist fachlich sehr weitgehend vollständig: Scope-Klärung ist vollständig gefüllt, alle neun offenen Anforderungsfragen sind mit Begründung entschieden, die Scope-Ausschlüsse tragen Status und Begründung, ein vollständiger Happy Path existiert (Akzeptanzszenario 1), Warte-/Wiederaufnahmeverhalten ist benannt, und die Umsetzungsreihenfolge ist als ausführbare Schrittfolge mit Voraussetzungen beschrieben. `inventory/querschnitt.md` existiert nicht, der Plan sagt das explizit — keine Querschnittslücke. Zwei konkrete Testlücken (MCP-Protokollabnahme, Priorisierung/Spezifität einzelner Nachweise) verhindern den Status „vollständig".

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Eindeutiger Treffer wird wie bisher automatisch zugeordnet und kontiert (inkl. Self-/Bank-/Kostenneutralitäts- und Zahlungsdienstleister-Sonderlogik) | Zentraler `ContactMatcher.ResolveAssignment` + Pipeline-Umbau `TryAutoAssignContact` (Schritte 2, 4) | `ResolveAssignment_BankAndSelfRules_Preserved`, `ResolveAssignment_PaymentIntermediarySubjectVariants`, Bestandstests `StatementDraftClassificationTests` bleiben grün | Abgedeckt |
| Mehrdeutigkeit: kein automatisch zugewiesener Kontakt, Eintrag bleibt unkontiert | `AmbiguousRecipient`/`AmbiguousPaymentIntermediarySubject` ohne Kontaktbelegung; Entfernung alter automatischer Zuordnungen | `Entry_MultipleContactNameMatches_NotAssigned` (Otto.de/Westlotto), `Entry_NameAndAliasOfDifferentContacts_NotAssigned`, `Entry_PaymentIntermediary_AmbiguousSubject_NotAssigned`, `Reclassify_AutomaticFirstMatch_RemovedWhenLaterAmbiguous` | Abgedeckt |
| Kandidaten werden serverseitig an die Detailkarte geliefert und bei leerem Lookup angezeigt | `GetEntryContactCandidatesAsync` + init-only `ContactCandidates` im Detail-DTO + Override `QueryLookupAsync` (Schritte 5, 6) | `StatementDrafts_GetEntry_IncludesContactCandidates`, `QueryLookupAsync_EmptyQuery_ReturnsEntryCandidates`, E2E Happy Path (Pflicht) | Abgedeckt |
| Derselbe Kontakt über Name und Alias zählt einmal (Deduplikation) | Dedupe nach `ContactId` im Matcher | `FindCandidates_SameContactViaNameAndAlias_CountsOnce`, `Entry_SameContactNameAndAlias_IsAssigned` | Abgedeckt |
| Kollidierende Alias-Patterns unterschiedlicher Kontakte erzeugen Mehrdeutigkeit | Gemeinsames Sammeln von Namens- und Aliastreffern, beide Alias-Pässe | `FindCandidates_ConflictingAliasPatterns_ReturnsAllOwners` | Abgedeckt |
| Manuelle Auswahl jederzeit möglich und für weitere Verarbeitung maßgeblich (Reklassifikationsschutz) | `IsContactManual`-Persistenz, Skip-Logik in `TryAutoAssignContact`, Provenienz in `SetEntryContactAsync`/`SaveEntryAllAsync` | `Reclassify_ManualContact_IsPreservedAndAccounted` (Unit), E2E nur als **„Empfohlen"** statt Pflicht | Teilweise — siehe Lücken |
| Fallback ohne Kandidaten: generische Kontaktliste und Freitextsuche unverändert | Delegation an `base.QueryLookupAsync` | `QueryLookupAsync_TypedQuery_UsesGenericContactSearch`, `QueryLookupAsync_NoCandidates_FallsBackToGenericContacts`, zwei Pflicht-E2E-Tests | Abgedeckt |
| Empty-Recipient-Bank-Fallback wird nicht fälschlich als Mehrdeutigkeit behandelt | Bank-Fallback als separate Kontoregel ohne Kandidaten (Programmablauf Schritt 8) | `ResolveAssignment_BankAndSelfRules_Preserved` | Abgedeckt |
| Implizite First-Match-Entscheidungen entfallen ersatzlos | Totcode-/Stufenprioritätsentscheidungen in den Designentscheidungen; `AssignContact` entfällt | Matcher-Matrix-Tests | Abgedeckt |
| Keine Korrektur/Stornierung gebuchter Postings (Scope-Ausschluss) | Ausschluss #5, bereits committete Entwürfe unangetastet | implizit durch bestehende Buchungstests | Abgedeckt |
| Known-Contact-Auto-Create darf Mehrdeutigkeit nicht erneut automatisieren | Unterdrückung bei erkannter Mehrdeutigkeit | `Entry_AmbiguousMatch_DoesNotAutoCreateKnownContact` | Abgedeckt |
| MCP-Vorschläge bleiben pipeline-paritär und read-only | Umstellung beider MCP-Tools auf `ContactMatcher`, `ambiguous=true`/`confidence=low` | `DraftAnalyze_AmbiguousContactMatch_...`, `ContactsSuggest_ResolutionMode_AmbiguousMatch_...` — jedoch nur Handler-Unit-Tests, **keine echte Protokollabnahme** | Teilweise — siehe Lücken |
| Backup-Vollständigkeit des neuen Persistenzfelds (AGENT.md-Regel) | `IsContactManual` als trailing Default im Backup-DTO, Export/Import, keine neue Sektion | `BackupRestore_ContactManualFlag_RoundTrip`, `BackupImport_OldPayloadWithoutContactManual_DefaultsFalse` | Abgedeckt |
| Enum-Coverage für neuen Enum (Projektregel) | `ContactAssignmentMatchKind_HasExpectedMembers` in `EnumCoverageTests` | Test eingeplant | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

- [ ] **MCP: Reale Protokollabnahme fehlt.** Der Plan ändert zwei MCP-Tools (`fm_statement_draft_analyze`, resolution mode von `fm_contacts_suggest`), sieht aber ausschließlich Handler-Unit-Tests in `FinanceManager.Tests/Mcp/McpSuggestionToolsTests.cs` vor. Für externe Werkzeug-/Protokollschnittstellen ist die Abnahme über echte Protokollaufrufe (`tools/call`) gegen Seed-Daten einzuplanen; die Infrastruktur existiert bereits (`FinanceManager.Tests.Integration/McpIntegrationTestBase.cs`, `McpEndpointTests.cs` mit `tools/call`). Konkret fehlt: ein Integrationstest über `tools/call` für den Mehrdeutigkeitsfall (mehrere niedrigkonfidente Kandidaten mit `ambiguous=true`, kein hochkonfidenter Einzelvorschlag) sowie für den eindeutigen Happy Path gegen geseedete Kontakte inklusive Domain-Randwerten (z. B. Kontaktname als Teilstring eines anderen, Wildcard-Kollision).
- [ ] **E2E „Manuelle Auswahl überlebt Reklassifikation" ist nur „Empfohlen" deklariert.** Die Maßgeblichkeit der manuellen Auswahl ist ein Kern-Akzeptanzkriterium der Anforderung und ein realer, über die UI erreichbarer Benutzerfluss (Ribbon-/API-Reklassifikation nach manueller Auswahl). Ein Unit-Test reicht als Nachweis eines Benutzerflusses nicht aus; der Test ist auf Pflicht zu heben oder der Verzicht ist zu begründen.
- [ ] **Kein Unit-Test für den geänderten save-all-Hauptpfad bei Kontaktwechsel.** Geplant ist nur `SaveEntryAll_UnchangedContact_PreservesManualFlag` (unveränderte Id). Der fachlich zentrale Fall — der Anwender löst die Mehrdeutigkeit über die Detailkarte per save-all mit **geänderter** Kontakt-Id auf und die Provenienz wird manuell — hat keinen eigenen Service-Test (`SaveEntryAll_ChangedContact_MarksManual` o. ä.). Der E2E-Happy-Path deckt ihn zwar indirekt ab, aber die Provenienz-Verzweigung (geändert/unverändert/geleert) ist dreigeteilt und nur ein Zweig ist unit-getestet; auch der Leerungs-Zweig (`IsContactManual=false` beim Leeren über save-all) fehlt.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Happy Path: mehrdeutiger Entry → Detailkarte → Lookup-Fokus → Kandidaten sehen → auswählen → speichern | Pflicht-E2E in `StatementDraftContactAmbiguityPlaywrightTests.cs` | Abgedeckt |
| Getippte Suche bleibt bei vorhandenen Kandidaten unverändert | Pflicht-E2E | Abgedeckt |
| Fallback ohne Kandidaten: generische alphabetische Kontaktliste | Pflicht-E2E | Abgedeckt |
| Geometrische Assertion des Lookup-Dropdowns (BoundingBox) | Pflicht-E2E | Abgedeckt |
| Manuelle Auswahl überlebt Reklassifikation (maßgebliche Benutzerzusage) | Nur als „Empfohlen" deklariert | Lücke (Priorisierung) |
| MCP-Analyse/-Auflösung als externe Protokollschnittstelle | Kein E2E-/Protokolltest über `tools/call` geplant | Lücke |
| Kontaktneuanlage aus dem Lookup bei vorhandenen Kandidaten | Bestehender E2E `CreateContact_FromStatementEntryPage_ShouldAssignContactDirectly` als Anpassungskandidat benannt | Abgedeckt (als Bestandsanpassung) |

## Fehlende oder unvollständige Planbestandteile

- [ ] **MCP-Protokollabnahme als Umsetzungsschritt fehlt.** Schritt 7 (MCP-Umstellung) und Schritt 8 (E2E/Regression) nennen keine `tools/call`-basierten Integrationstests; die Umsetzungsreihenfolge enthält damit keinen ausführbaren Schritt für die reale Schnittstellenabnahme der geänderten MCP-Tools.
- [ ] **Indirekt betroffene Bestandstests nicht vollständig benannt.** Die Bestandsaufnahme nennt `StatementDraftSecurityClassificationTests` als relevanten Kontext (Kontaktbelegung steuert, ob Security-Matching läuft — bei Mehrdeutigkeit künftig ohne Kontakt) sowie die Status-Darstellungs-E2E-Tests unter `FinanceManager.Tests.E2E/Tests/StatementDrafts/*`. Beide fehlen in der Tabelle „Betroffene bestehende Tests". Schritt 8 (CI-äquivalenter Gesamtlauf) federt das zwar ab, die explizite Benennung mit Erwartung (grün/anzupassen) fehlt jedoch.

## Hinweise

- Die Scope-Ausschlüsse und offenen Fragen tragen den Status „entschieden" statt der in der Prüfspektrum genannten Werte „offen"/"bestätigt". Da jeder Ausschluss Status **und** Begründung trägt und die Entscheidungen als verbindlich deklariert sind, wird dies nicht als Lücke gewertet; bei strenger Template-Lesart wäre der Status auf „bestätigt" umzubenennen.
- `GetEntryContactCandidatesAsync` ist als read-only deklariert; ein expliziter Negativtest, dass der Kandidaten-Endpunkt keine Entry-/Kontaktdaten mutiert (analog zur MCP-Persistenzinvariante), wäre eine sinnvolle Ergänzung, ist aber angesichts der Service-Tests nicht als harte Lücke gewertet.
- Der SDK-Blocker (.NET 10 fehlt lokal) ist im Plan sauber als Voraussetzung und Risiko adressiert — einschließlich der Vorgabe, fehlende lokale Verifikation nicht als grün auszugeben. Das ist vorbildlich und bedarf keiner Nachplanung.
- Die Behandlung vorgemerkter (`Announced`) Entries und die Duplikaterkennung bleiben unverändert; der Plan benennt das in Programmablauf „Automatische Klassifikation" Schritt 2 — konsistent mit der Bestandsaufnahme.
