# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan lückenhaft

Der Plan ist nach zwei Nachschärfungen sehr weit gediehen: Die sämtlichen Lücken aus `plan-check.2.md` (Provenienz-Inventarisierung aller Produktivpfade, vorgemerkte Entries, exakte Normalisierungsasymmetrie Recipient vs. Subject, Self-Kontakt-Invariante, Scope-Ausschluss zur unveränderten Kontakt-Id, fehlende Reklassifikations- und Provenienztests, create-and-assign, Kontakt-Merge) sind erkennbar und korrekt eingearbeitet. Die Stichproben-Verifikation gegen die Codebase bestätigt die zentralen Planbehauptungen: die Normalisierungsasymmetrie (`StatementDraftService.Classification.cs:403` umlautnormalisiert vs. `:408` ohne Umlaute; die Zeile `:84` mit `NormalizeUmlauts(entry.Subject)` gehört zur Sparplan-Heuristik und ist kein Gegenbeweis), die verankerte Wildcard-Semantik mit whitespace-freiem Zweitpass (`:452-476`), der `IsAnnounced`-Skip (`:250-254`), sämtliche Produktiv-Mutationspfade von `ContactId` (private setter, nur `MarkAccounted`/`AssignContactWithoutAccounting`/`ClearContact`/`AssignBackupDto` — BatchUpdate nutzt tatsächlich nur die unveränderte Id, `BatchUpdate.cs:458-459`), die Existenz des Einzelendpunkts (`StatementDraftsController.cs:587-589`) und die create-new-Schaltfläche als eigenständiges `lookup-add-btn`-Element unabhängig von den Lookup-Items (`GenericCardPage.razor:313-317`), sodass der Override der Empty-Query die Kontaktneuanlage nicht verdeckt. Bei der frischen Stressprüfung zeigt sich jedoch eine bisher nicht entschiedene Verhaltenslücke im neu eingeführten Reklassifikations-Schutzpfad mit direkter Buchungswirkung.

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Eindeutiger Kontakt-Treffer wird wie bisher automatisch zugeordnet und kontiert (inkl. Self-/Bank-Sonderlogik, Kostenneutralität, Zahlungsdienstleister) | Zentrales `ContactMatcher.ResolveAssignment` mit verhaltenswahrend spezifizierter Ist-Semantik; Pipeline mutiert anhand der reinen Entscheidung | Umfangreiche Matcher-Matrix inkl. Normalisierungsasymmetrie, `ResolveAssignment_BankAndSelfRules_Preserved`, `ResolveAssignment_NoBankContactOnAccount_NoFallbackAndNoForeignBankRedirect`, bestehende Klassifikationstests | Abgedeckt |
| Mehrere distinkte Treffer: keine automatische Zuordnung, keine Kontierung | `AmbiguousRecipient`/`AmbiguousPaymentIntermediarySubject`, `ClearContact` nicht manueller Zuordnungen, Entry bleibt offen | Otto.de/Westlotto-Test, Namen-/Alias-Konkurrenz, Reklassifikations-Entfernungstest | Abgedeckt |
| Derselbe Kontakt über Name und Alias zählt einmal | Deduplikation nach `ContactId` im Matcher | `FindCandidates_SameContactViaNameAndAlias_CountsOnce`, `Entry_SameContactNameAndAlias_IsAssigned` | Abgedeckt |
| Kandidaten werden serverseitig an die Detailkarte geliefert | `GetEntryContactCandidatesAsync` + init-only `ContactCandidates` im Detail-DTO, Controller-Befüllung, kein neuer Endpunkt | Service-Tests, `StatementDrafts_GetEntry_IncludesContactCandidates` | Abgedeckt |
| Leeres Kontakt-Lookup zeigt Kandidaten statt generischer Liste; getippte Suche und generischer Fallback unverändert | Override `QueryLookupAsync` im `StatementDraftEntryCardViewModel`, Delegation an Basis in allen anderen Fällen | Drei ViewModel-Tests plus drei Pflicht-E2E (Kandidaten, getippt, Fallback) inkl. geometrischer Assertions | Abgedeckt |
| Manuelle Auswahl jederzeit möglich und für weitere Verarbeitung maßgeblich | `IsContactManual` mit vollständiger Provenienztabelle aller Produktivpfade, Schutzpfad in `TryAutoAssignContact` | Service-Tests je Pfad (save-all 4 Varianten, Einzelendpunkt, create-and-assign, Merge, Reversal, BatchUpdate) plus Pflicht-E2E für Reklassifikationsschutz, vorgemerkten Entry und create-and-assign | Lücke — der Schutzpfad legt die Behandlung von `IsCostNeutral` bei manuellen Self-Kontakten nicht fest (Details unten) |
| Erneut klassifizierte offene Entwürfe nutzen neues Verhalten; gebuchte Postings unangetastet | Explizite Scope-Entscheidung; Pipeline-Umbau | `Reclassify_AutomaticFirstMatch_RemovedWhenLaterAmbiguous`, `Reclassify_NoMatch_KeepsAutomaticContact_ResetsStatus_NoAutoCreate` | Abgedeckt |
| Keine First-Match-Entscheidung durch Listen-/Dictionary-Reihenfolge mehr | Alle Treffer gesammelt, dedupliziert, deterministisch sortiert | Matcher-Tests inkl. Sortierung | Abgedeckt |
| Known-Contact-Auto-Create darf Mehrdeutigkeit nicht erneut automatisieren | Entscheidungsrückgabe an `ClassifyInternalAsync`, Unterdrückung bei Mehrdeutigkeit | `Entry_AmbiguousMatch_DoesNotAutoCreateKnownContact` | Abgedeckt |
| MCP bleibt read-only und pipeline-paritär; Mehrdeutigkeit erzeugt keine hochkonfidente Einzelzuordnung | Beide MCP-Tools auf zentralen Matcher, `confidence="low"`, `ambiguous=true`; `effectiveContactId` leer | Handler-Unit-Tests plus vier echte `tools/call`-Integrationstests inkl. Domain-Randwerte und Persistenzinvariante | Abgedeckt |
| Owner-Filterung/Sichtbarkeit | Owner-gefilterte Service-Implementierung | `GetEntryContactCandidatesAsync_ReturnsOnlyOwnerCandidates` | Abgedeckt |
| Backup-Vollständigkeit von `IsContactManual` inkl. Altbackup | Trailing Default-Parameter, beide Importpfade (v3-Konstruktion `:890` und `AssignBackupDto`-Apply-Pfad `:1462`) | Roundtrip- und Altbackup-Test | Abgedeckt (siehe Hinweis zum Apply-Pfad) |
| Scope-Ausschlüsse (keine Buchungskorrektur, keine Stammdatenbereinigung, keine Freitextänderung, keine Listen-/Ribbon-Markierung) | Vollständig dokumentierte Ausschlüsse 1–8 mit Begründung und Status | Bestehende Regressionstests bzw. E2E | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

- [ ] **Kostenneutralität im Reklassifikations-Schutzpfad ist weder entschieden noch getestet.** Der Schutzpfad (Plan-Abschnitt „Automatische Klassifikation", Schritt 4) markiert einen Entry mit manuellem Kontakt per `MarkAccounted(entry.ContactId.Value, manual: true)` erneut als `Accounted`. `ResetOpen()` setzt aber vorher `IsCostNeutral` zurück (`StatementDraft.cs:507-512`), und der Schutzpfad stellt es nicht wieder her. Im Ist-Zustand wurde ein manuell gesetzter Self-Kontakt bei Reklassifikation erneut per Namen gematcht und dabei `MarkCostNeutral(true)` gesetzt (`Classification.cs:416-423`) — die Kostenneutralität ging also nicht verloren, sofern der Kontaktname im Recipient vorkam. Mit dem Schutzpfad geht sie in genau diesem Fall erstmals verloren, was die Buchungsneutralisation eigener Umbuchungen betrifft. Umgekehrt wäre das blinde erneute Anwenden der Self-/Fremdbank-Sonderlogik im Schutzpfad falsch, weil die Fremdbank-Umlenkung die manuelle Kontaktwahl selbst überschreiben und damit „manuell ist maßgeblich" verletzen würde. Der Plan muss deshalb explizit festlegen, ob der Schutzpfad für manuell zugeordnete Self-Kontakte `IsCostNeutral` (wieder) setzt oder bewusst nicht — inklusive Begründung und einem Test (`Reclassify_ManualSelfContact_...`), der die Entscheidung festschreibt.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Happy Path: mehrdeutiger Entry → Detailkarte → leeres Lookup fokussieren → Kandidaten sehen → auswählen → speichern | Pflicht-Test `StatementDraftContactAmbiguityPlaywrightTests` | Abgedeckt |
| Getippte Suche bei vorhandenen Kandidaten unverändert | Pflicht-E2E | Abgedeckt |
| Generischer Empty-Query-Fallback ohne Mehrdeutigkeit | Pflicht-E2E | Abgedeckt |
| Lookup-Dropdown geometrisch innerhalb der Grenzen | Pflicht-E2E mit BoundingBox-Assertions | Abgedeckt |
| Manuelle Auswahl überlebt Reklassifikation (normaler offener Entry) | Pflicht-E2E | Abgedeckt |
| Vorgemerkter Entry: Kontakt und `Announced`-Status bleiben erhalten | Pflicht-E2E mit Seed-Mustern aus `PreliminaryStatementDraftE2ETests` | Abgedeckt |
| Create-and-assign erzeugt maßgebliche manuelle Zuordnung inkl. save-all-Zusammenspiel | Pflicht-E2E bzw. Erweiterung des bestehenden `CreateContact_FromStatementEntryPage`-Tests | Abgedeckt |
| MCP-Analyse/-Auflösung über reale Protokollschnittstelle | Vier echte `tools/call`-Integrationstests in `McpStatementDraftContactAmbiguityTests` | Abgedeckt |
| Eindeutige Auto-Zuordnung bleibt unverändert (Import-Happy-Path) | Keine neuen E2E, aber bestehende Import-/Status-E2E-Suiten explizit als betroffene Regressionstests mit Erwartung benannt und in Schritt 10 einbezogen | Nicht erforderlich mit Begründung — unverändertes Bestandsverhalten, durch benannte bestehende E2E-Suiten regressionsabgedeckt |

## Fehlende oder unvollständige Planbestandteile

- [ ] **Unspezifizierte `IsCostNeutral`-Behandlung im manuellen Schutzpfad** — siehe Testlücke oben; es handelt sich zugleich um eine fehlende Designentscheidung mit dokumentierter Buchungswirkung, nicht nur um einen fehlenden Test.

## Hinweise

- Die beiden Kernlücken aus `plan-check.1.md` und sämtliche sieben Lücken aus `plan-check.2.md` sind im aktuellen Stand nachweislich geschlossen; die obige Lücke ist ein neu sichtbarer Folgepunkt, der erst durch die jetzt konkret beschriebene Schutzpfad-Mechanik prüfbar wurde.
- Backup-Apply-Pfad: Der Roundtrip-Test `BackupRestore_ContactManualFlag_RoundTrip` sollte idealerweise den `replaceExisting: true`-Apply-Pfad (`SetupImportService.cs:1445-1463`, `entity.AssignBackupDto(adjusted)` pro Entry) mit abdecken oder die Abdeckung beider Pfade explizit festlegen; das Risiko ist gering, weil der Apply-Pfad feldkopierend arbeitet, aber AGENT.md verlangt Backup-Vollständigkeit für alle Importwege. Keine eigenständige Lücke, da beide Pfade im Plan implementierungsseitig benannt sind.
- Die Kandidatenanzeige bei bereits gesetztem Kontakt ist eine bewusste, im Plan begründete Entscheidung und angesichts der nicht persistierten Mehrdeutigkeit (Scope-Ausschluss 1) auch konsistent — sie bedeutet aber, dass das Lookup für einmal mehrdeutige Recipient-/Stammdatenkonstellationen dauerhaft die Kandidaten statt der generischen Liste zeigt, selbst nach erfolgreicher manueller Auflösung. Das ist keine Lücke, sollte aber bei der Umsetzung als erwartbares Nutzerfeedback einkalkuliert werden.
- Die MCP-Record-Scope-Filterung kann bei eingeschränkten Suggest-Scopes eine andere Kontaktmenge sehen als die Pipeline und damit im Einzelfall abweichende Eindeutigkeitsentscheidungen erzeugen; das ist vorhandenes Systemverhalten, kein neues Risiko dieses Plans.
- SDK-Blocker, Enum-Coverage, root-relative Pfade, Ribbon-/Ressourcen-Regeln und EF-Migrationsvorgehen sind regelkonform adressiert.
