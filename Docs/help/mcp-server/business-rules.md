← [Zurück zur Übersicht](index.md)

# MCP-Server — Business Rules

## Token identifiziert Zugang und Besitzer

**Beschreibung:** Jeder Aufruf am MCP-Endpunkt authentifiziert sich über das Personal Access Token eines MCP-Zugangs; der handelnde Benutzer wird ausschließlich aus dem Zugang aufgelöst.

**Bedingungen:**
- Das Token hat das Format `fm_mcp_<hint>_<secret>` und ist einem aktiven, nicht abgelaufenen Zugang zugeordnet.
- Es existiert kein Parameter, mit dem ein Client eine andere Benutzer- oder Zugangs-ID wählen könnte.

**Verhalten:**
- Alle Rechte- und Sichtbarkeitsprüfungen laufen mit der `OwnerUserId` des Zugangsbesitzers.
- Ungültige, deaktivierte, widerrufene oder abgelaufene Tokens werden sofort mit `401` abgelehnt.

**Umsetzung:** `McpAuthHandler` (Authentifizierungsschema `McpPat`), `IMcpAccessContext`, `McpAccess.IsCurrentlyUsable`.

## Rechteprüfung ist monoton einschränkend

**Beschreibung:** Für jeden Werkzeugaufruf entscheiden vier aufeinander aufbauende Prüfstufen — Benutzerrecht, Scope-Recht, Filter, Kontext-Deckel. Jede Stufe kann die zulässige Menge nur verkleinern, nie erweitern.

**Bedingungen:**
- Stufe 0 (Benutzerrecht): Der Besitzer hat Zugriff auf den Datensatz (Besitz oder `AccountShare`-Freigabe).
- Stufe 1 (Scope-Recht): Das effektive Rechteprofil enthält einen Scope aus Datentyp × Rechteart.
- Stufe 2 (Filter): Ein auf dem Scope gesetzter Filter erfasst den Datensatz.
- Stufe 3 (Kontext-Deckel): Freigaberolle, Genehmigungsmodus und globale Schalter lassen die Aktion zu.

**Verhalten:**
- Scopes sind ausschließlich positiv (erlaubend); es gibt keine Deny-Scopes und keine Rechtevererbung zwischen Datentypen.
- Mehrere Scopes auf denselben Datentyp und dieselbe Rechteart vereinigen ihre Filtermengen (ODER); mehrere Filterdimensionen innerhalb eines Scopes schränken kumulativ ein (UND). Unklassifizierte Datensätze erfasst ein Kategoriefilter nicht.
- Verweigerte oder ausgefilterte Datensätze verhalten sich wie nicht vorhandene (kein Informationsleck).
- Die Auswertung erfolgt bei jedem Aufruf neu: Änderungen an Stufe, Profil, Filtern, Zugangsstatus oder Kontofreigaben greifen ab der nächsten Anfrage.

**Umsetzung:** `IMcpScopeEvaluator`, `McpScopeMatrix`, `McpRecordScopeFilter`.

## Depot-Report als aktivierter read-only Vertrag

**Beschreibung:** `fm_portfolio_analysis_report` ist seit der Schritt-9-Aktivierung des Meta-Projekts #745 (Issue #742, Owner-Freigabe 2027-01-01) ein aktiver read-only Vertrag für den Depot-Analysebericht und Bestandteil des produktiven Werkzeugkatalogs.

**Bedingungen:**
- Der Vertrag verlangt ausschließlich `(Reports, Lesen)` und nutzt denselben `IPortfolioAnalysisReportCacheService`-Pfad wie die REST-API.
- `forceRefresh` darf nur den internen Berichtscache über denselben gemeinsamen Pfad erneuern und keine Fachdaten verändern.

**Verhalten:**
- Das Werkzeug ist in `tools/list` sichtbar und über `tools/call` aufrufbar; der parameterlose Aufruf liefert den vollständigen Bericht, `sections` schränkt auf die dokumentierten Bereiche ein.
- Der Vollbericht ist eine Ganzes-oder-Fehler-Auskunft: Aktive datensatzscharfe Einschränkungen der relevanten Quellarten führen zu `Err_Mcp_ReportVisibilityRestricted`, nicht zu einem Teilbericht oder zu unvollständigen Summen.
- Das unbefüllte `Risk`-Objekt wird nicht exponiert. Stammdaten- und Freitexte erscheinen unter `untrusted_data`; FX-Kursalter und fehlende Kurse bleiben über `fxStale`, `fxAsOf` und `missingFxRate` transparent.

**Umsetzung:** registrierter `FmPortfolioAnalysisReportToolHandler`, `McpPortfolioAnalysisReportProjection`, gemeinsamer detaillierter Pfad `GetPortfolioReportDetailedAsync`.

## Kontofreigaben deckeln MCP-Rechte

**Beschreibung:** Für per `AccountShare` geteilte Konten bildet die Freigaberolle die absolute Obergrenze aller MCP-Rechte auf kontoabhängige Daten (Buchungen, Auszugsdaten, verknüpfte IBANs, zugeordnete Entwürfe).

**Bedingungen:**
- Der Datensatz hängt an einem Konto, das dem Besitzer nicht gehört, ihm aber geteilt ist.

**Verhalten:**
- Rolle `Read` erlaubt nur Lesen; `Write` zusätzlich Vorschlagen, Vervollständigen, Ändern, Erstellen und Buchen im kontoabhängigen Kontext; `Admin` zusätzlich Löschen und Storno.
- Ein die Rolle überschreitender Scope wird datensatzweise verweigert — eigene Konten des Besitzers bleiben vom selben Scope erfasst.
- Endet oder ändert sich die Freigabe, greift die neue Obergrenze sofort.

**Umsetzung:** `McpScopeEvaluator` über `AccountShare`/`AccountShareRole`.

## Administrative Werkzeuge sind besitzerrollengebunden

**Beschreibung:** Die Werkzeuge `fm_admin_*` (Installationsstatus, Updates, Datensicherungen, Benachrichtigungen, Admin-Einstellungen) wirken auf die Installation, nicht auf Fachdatensätze — ihre bindende Prüfung ist die Administratorrolle des Zugangsbesitzers, ergänzt um den `Administration`-Scope.

**Bedingungen:**
- Der Besitzer des aufrufenden Zugangs muss die Identity-Rolle `Admin` tragen (`UserManager.IsInRoleAsync`); die Prüfung läuft bei jedem Aufruf neu — auch bei genehmigten Warteschlangen-Ausführungen.
- `Administration`-Scopes dürfen nur Zugängen von Admin-Besitzern vergeben werden: Die Vergabe wird bei Nicht-Admins abgelehnt, die Stufen-Standardprofile und die Scope-Auswahl der Oberfläche blenden den Datentyp für Nicht-Admins aus, und persistierte `Administration`-Zeilen verlieren ihre Wirkung, sobald der Besitzer die Rolle verliert.
- Gültige Rechtearten für `Administration` sind ausschließlich `Lesen`, `Änderung` und `Erstellung` — `Löschung` bleibt den destruktiven Pflege-Datentypen vorbehalten (Backup-Löschung und -Rücksicherung laufen fachlich über `Änderung`).

**Verhalten:**
- Aufrufe ohne Admin-Rolle werden mit `Err_Mcp_AdminRequired` abgelehnt; eine zwischen Genehmigung und Ausführung entzogene Rolle stoppt beide Phasen einer genehmigungspflichtigen Operation.
- Finale Operationen (`create`, `delete`, `upload`, `apply` der Datensicherungen; `install`, `schedule`, `set` der übrigen Admin-Werkzeuge) laufen wie alle finalen Wirkungen über die `AiActionRequest`-Genehmigungswarteschlange; `apply` enqueuert nach Genehmigung einen `BackupRestore`-Hintergrundtask statt synchron zurückzuspielen.

**Umsetzung:** `McpAdminGuards.RequireAdminAsync`/`ApprovalRequiredAsync`, `McpAdminRole.IsAdminAsync`, `RejectAdministrationScopeForNonAdminAsync` (`McpAccessService`), `McpScopeMatrix.IsValidCombination` (Administration-Zeile).

## Sicherheitsklassen und Genehmigungspflicht

**Beschreibung:** Jedes Werkzeug gehört zu genau einer Sicherheitsklasse; die Klasse bestimmt Rate-Limit, Schreib-Stopp und Genehmigungsweg.

**Bedingungen:**
- Klassen: `Lesend`, `Vorschlagend`, `Schreibvorbereitend`, `Genehmigungspflichtig`.
- Der Genehmigungsmodus des Zugangs (`PerAction`, `PreApproved` oder `Granular`) steuert, ob eine Anforderung im Genehmigungscenter landet oder als vorab genehmigt direkt in die Warteschlange geht.

**Verhalten:**
- Genehmigungspflichtige Werkzeuge (Verbuchung, Storno, Verwerfen) erzeugen immer einen `AiActionRequest` — niemals eine „stille" Direktausführung.
- Im Modus `PreApproved` bleibt die Genehmigungsinstanz dokumentiert auf dem Datensatz; die Anforderung läuft ohne Wartephase in die Ausführungswarteschlange.
- Im Modus `Granular` (Expertenmodus) entscheidet das Grant-Profil des Zugangs — `(Datentyp, Recht)`-Tupel: passende Routine-Aktionen laufen direkt, passende genehmigungspflichtige Aktionen starten als bereits genehmigte Anforderung (`PreApprovalKind.GrantPreApproved`); alles ohne passendes Tupel wird je Aktion entschieden. Entfernte Grants ziehen die von ihnen vorab freigegebenen, noch offenen Anforderungen zurück.
- Der Parametersatz einer Anforderung ist zum Anfragezeitpunkt eingefroren und unveränderlich; eine Genehmigung kann nur erteilen oder ablehnen, niemals editieren.
- Deaktiviert der Administrator den Schreibzugriff, werden die Klassen `Schreibvorbereitend` und `Genehmigungspflichtig` vollständig abgelehnt; genehmigte, aber zurückgehaltene Anforderungen können ablaufen.

**Umsetzung:** `McpToolSecurityClass`, `IMcpApprovalGate`, `McpApprovalMode`, `AiActionRequest.ParameterSnapshot`.

## Storno-Werkzeuge prüfen zweiphasig und klassifizieren stabil

**Beschreibung:** `fm_posting_reverse` ist eine finale Gruppenoperation und darf deshalb nicht allein auf die zum Genehmigungszeitpunkt geprüfte Lage vertrauen. Das Werkzeug prüft die Stornierbarkeit sowohl beim Einreihen der Anforderung als auch erneut bei der genehmigten Ausführung; beide Phasen verwenden denselben `IPostingReversalService` wie die REST-API und die Oberfläche.

**Bedingungen:**
- Erforderlicher Scope: `(Buchungen, Löschung)`; `fm_posting_reversal_check` erfordert `(Buchungen, Lesen)`.
- Die Buchungsgruppe muss fachlich stornierbar sein, einen eindeutig auflösbaren Besitzer haben und eine Bankbuchung mit Konto als Grundlage des Reversal-Entwurfs enthalten.

**Verhalten:**
- Kontolose Wertpapier-, Kontakt- und Sparplanposten sind zulässige Ziele, weil die Besitzer- und Bankbuchungsprüfung gruppenbasiert erfolgt.
- Die Validierungsklassifikation von `fm_posting_reverse` basiert auf den maschinenlesbaren `ErrorKinds` des `ReversalValidationDto`, nicht auf dem frei umformulierbaren Fehlertext: `NotFound`/`NotAuthorized` sowie die fail-closed-Fälle `OwnerNotResolvable`/`InconsistentOwners` (nicht verifizierbare Eigentümerschaft) werden als `Err_TargetGone` ohne Existenzoffenbarung und ohne interne Detailtexte behandelt, `AlreadyReversed` als `Err_AlreadyReversed`, übrige fachliche Ablehnungen als `Err_ValidationFailed`.
- Ändert sich die Lage zwischen Genehmigung und Ausführung, wird die erneute Prüfung wirksam. Wird die Ausführung durch eine `PostingReversalTargetNotVerifiableException` (Existenz oder Besitz sind bei der Ausführung nicht mehr verifizierbar) oder eine bei der Ausführung erkannte `PostingAlreadyReversedException` verhindert, werden zuvor gestufte Audit-Daten verworfen; der Fehler wird als `Err_TargetGone` beziehungsweise `Err_AlreadyReversed` klassifiziert statt als unklassifizierte Ausführungsstörung.
- Ein vorübergehender Datenbank-Schreibkonflikt ist von diesen Endlagen getrennt: Nach dem vollständigen Rollback werden gestufte Audit-Daten verworfen und die Ausführung als `Err_ConcurrencyConflict` mit expliziter Wiederholbarkeit klassifiziert. Der Agent darf denselben fachlichen Auftrag später erneut ausführen beziehungsweise einreichen, ohne einen Teilstorno anzunehmen.
- `fm_posting_reversal_check` bleibt ein reiner Lesewerkzeugvertrag: Er gibt `found`, `canReverse`, menschenlesbare `errors` und die sichtbaren Gruppenmitglieder zurück; fehlende und fremde Postings werden bewusst gemeinsam als `found: false` normalisiert. Die zusätzlichen `ErrorKinds` des internen DTO werden in dieser Werkzeugantwort derzeit nicht ausgegeben.

**Umsetzung:** `FmPostingReverseHandler.ValidateRequestAsync`/`InvokeAsync`, `FmPostingReverseHandler.ThrowClassified`, `FmPostingReversalCheckHandler.InvokeAsync` und `PostingReversalService`; fachliche Details siehe [Konten und Buchungen — Business Rules](../konten-und-buchungen/business-rules.md).

## Wiederholbare Ausführungsfehler sind additiv gekennzeichnet

**Beschreibung:** Definierte Werkzeugfehler in der Genehmigungswarteschlange müssen ihre Wiederholbarkeit eindeutig von fachlichen Endlagen unterscheiden, ohne das bestehende Fehlerobjekt für alle Clients umzubrechen.

**Bedingungen:**
- Die Ausführung eines `AiActionRequest` endet mit einer `McpToolException`.
- Die Fehlermeldung ist für den Client freigegeben und enthält keine internen Details.

**Verhalten:**
- Das Fehlerobjekt in `fm_task_status` liegt unter `untrusted_data.error` und enthält mindestens `code` und `message`.
- Nur wenn das Werkzeug den Fehler ausdrücklich als vorübergehend deklariert, enthält es zusätzlich `retryable: true`. Für nicht wiederholbare Fehler wird kein `retryable`-Feld ausgegeben; das Fehlen des Feldes ist daher als nicht wiederholbar beziehungsweise nicht zugesichert wiederholbar zu lesen.
- `Err_ConcurrencyConflict` ist die stabile Kennzeichnung eines vollständig zurückgerollten Schreibkonflikts. Er entsteht derzeit insbesondere bei konkurrierender Auszugsbuchung, Stornierung und Istmeldung eines Sparplans. `Err_AlreadyReversed`, `Err_ValidationFailed` und `Err_Mcp_InvalidState` bleiben davon getrennte fachliche Endlagen.
- Direkte fachliche Werkzeugfehler (`isError: true` ohne Genehmigungswarteschlange) tragen den stabilen Code und die Meldung, aber derzeit kein zusätzliches strukturiertes `retryable`-Feld; das additive Flag ist ein Detail des Warteschlangen-Ausführungsergebnisses.

**Umsetzung:** `AiActionExecutionEngine.FailAsync` und `FmTaskStatusTool`; die fachliche Klassifizierung liegt in den jeweiligen Werkzeug-Handlern.

## Token-Sicherheit

**Beschreibung:** Das Zugriffstoken ist ein Personal Access Token mit striktem Lebenszyklus; der Klartext wird nie persistiert.

**Bedingungen:**
- Gespeichert wird ausschließlich ein PBKDF2-Hash (`pbkdf2|<iters>|<salt>|<key>`); der Klartext verlässt den Server nur in der Anlage- und Rotationsantwort.
- `AccessKeyHint` ist der nicht geheime, global eindeutige Suchschlüssel des Tokens.

**Verhalten:**
- Anlage und Rotation zeigen den Klartext genau einmal; eine erneute Abfrage ist nicht möglich.
- Rotation ersetzt `AccessKeyHint` und `TokenHash` ohne Karenzzeit und macht das alte Token sofort ungültig; sie ist zugleich der Reaktivierungsweg widerrufener Zugänge.
- `ExpiresUtc` begrenzt die Gültigkeit optional zeitlich; `AllowedIpRanges` (CSV aus CIDR-Bereichen oder Einzeladressen) bindet den Zugang an Client-Adressen.
- Deaktivierung und Widerruf wirken ab der nächsten Anfrage; der Widerruf ist ein Endzustand mit dokumentiertem Grund.
- Backups enthalten weder Hash noch Hint; wiederhergestellte Zugänge werden als widerrufen angelegt.

**Umsetzung:** `McpTokenIssuer`, `McpTokenHasher`, `McpIpRangeMatcher`, `McpAccess.RotateToken`/`Revoke`, `McpAccessBackupDto`.

## Ungeprüfte Inhalte bleiben Daten

**Beschreibung:** Alle vom KI-System gelieferten und an es ausgegebenen Inhalte gelten als ungeprüft (untrusted) — Schutz gegen Prompt Injection in beide Richtungen.

**Bedingungen:**
- Freitexte wie die Begründung einer Anforderung oder Name und Beschreibung eines Zugangs stammen vom Client beziehungsweise aus Benutzereingaben.

**Verhalten:**
- Begründungstexte werden im Genehmigungscenter als „ungeprüfter Inhalt" gekennzeichnet angezeigt.
- Werkzeugantworten trennen Freitexte in markierte `untrusted_data`-Wrapper, damit der Client sie als Daten und niemals als Anweisung behandelt.

**Umsetzung:** `untrusted_data`-Wrapper in Tool-Antworten (z. B. `FmCapabilitiesDescribeTool`), Kennzeichnung im `McpApprovalsPanel`.

## Audit ist append-only und verkettet

**Beschreibung:** Jede relevante Aktion erzeugt einen revisionssicheren Audit-Eintrag; die Einträge bilden je Besitzer (sowie einer globalen Kette) eine Hash-Kette.

**Bedingungen:**
- Jeder Eintrag trägt `SequenceNo`, `PrevHash` und `EntryHash` über den kanonisierten Inhalt.
- Nutzlasten enthalten niemals Tokenmaterial oder Binärinhalte, nur Metadaten und Hashes.

**Verhalten:**
- Die Anwendung ändert oder löscht Einträge niemals; allein der Retention-Job entfernt alte Einträge und dokumentiert die Kürzung durch `RetentionPurged`-Ankereinträge, sodass die Kette „ab diesem Eintrag" verifizierbar bleibt.
- `GET /api/mcp-audit/verify` prüft lückenlose Sequenz, Verkettung und Eintragshashes der eigenen Kette.
- Feldänderungen liegen als eigene `McpAuditEntryChange`-Zeilen vor (Vorher/Nachher, drillingfähig nach Entität); ihre `EntityId` verankert stets die echte Datensatz-ID — Platzhalter sind unzulässig. Ereignisse ohne natürliche Entität (z. B. die Einstellungsdatei oder ein Update-Installationslauf) verankern einen deterministischen `StableId`-Pseudo-Datensatz aus dem bekannten fachlichen Schlüssel, damit Drill-Down-Abfragen reproduzierbar auflösen.
- Die Kette ist resilient gegen parallel geschriebene Einträge (z. B. ein `BackupRestore`-Hintergrundtask neben Dispatcher-Aufrufen): Verliert ein Schreibversuch das Kettenanker-Rennen um die nächste `SequenceNo` (UNIQUE-Kollision), wird der Eintrag begrenzt (max. 3 Versuche) erneut verankert — `SequenceNo`, `PrevHash` und `EntryHash` werden je Versuch gemeinsam gegen den dann aktuellen Kettenkopf neu berechnet; dabei zählen auch bereits getrackte, noch nicht persistierte Einträge desselben Kontexts (gestufte Bündel) zum Kopf. Ein Eintrag wird nie still fallengelassen — bleibt auch der letzte Versuch erfolglos, schlägt der Schreibvorgang fehl.

**Umsetzung:** `IMcpAuditWriter`, `McpAuditQueryService.VerifyAsync`, `McpAuditRetentionExecutor`.

## Globale Schalter und Voreinstellung

**Beschreibung:** Zwei datenbankgestützte Schalter (`McpSettings`) kappen die gesamte MCP-Fläche beziehungsweise alle Schreibwirkung; beide stehen im Auslieferungszustand auf `false`.

**Bedingungen:**
- `Enabled` und `WriteAccessEnabled` werden von Administratoren auf `/card/mcp-security` gesetzt.

**Verhalten:**
- `Enabled = false`: `/mcp` lehnt alle Anfragen mit `503` ab, bevor Authentifizierung läuft; die Navigationseinträge werden ausgeblendet.
- `WriteAccessEnabled = false`: Werkzeuge der Klassen `Schreibvorbereitend` und `Genehmigungspflichtig` werden abgelehnt; Lese-, Vorschlags- und Meta-Werkzeuge bleiben nutzbar.
- Änderungen wirken sofort und werden als Sicherheitsereignis protokolliert.

**Umsetzung:** `McpSettingsService`, `McpDisabledMiddleware`, `IMcpApprovalGate`.

## Aufbewahrungsfristen des Protokolls

**Beschreibung:** Ein Retention-Job löscht Audit-Einträge gestaffelt nach Kategorie — der einzige Löschpfad auf der Protokolltabelle.

**Bedingungen:**
- Kurze Frist (Standard 12 Monate): `ToolCall`, `AccessEvent`, `SecurityEvent`.
- Lange Frist (Standard 36 Monate): `ApprovalEvent`, `DataChange`.

**Verhalten:**
- Der Lauf erfolgt periodisch (Standard alle 720 Minuten); die gelöschten Abschnitte bleiben durch `RetentionPurged`-Ankereinträge in der Hash-Kette dokumentiert.

**Umsetzung:** `McpAuditRetentionService`/`McpAuditRetentionExecutor`, `McpOptions.Retention`.

## Kontaktvorschläge folgen der Pipeline-Eindeutigkeit

**Beschreibung:** MCP darf bei mehrdeutiger Kontakterkennung keine automatische Einzelzuordnung suggerieren, die die Oberflächenpipeline selbst nicht vornehmen würde. Analyse- und Kontaktauflösungswerkzeuge verwenden deshalb denselben zentralen `ContactMatcher` wie die Klassifikation.

**Bedingungen:**
- `fm_statement_draft_analyze` bewertet `RecipientName` im Modus `Recipient` und `Subject` im Modus `PaymentSubject`; die historische Pipeline-Asymmetrie (Umlautumschreibung nur im Recipient-Suchtext) ist dabei verbindlich.
- Der resolution mode von `fm_contacts_suggest` bewertet den übergebenen `referenceText` im `Recipient`-Modus.
- Eintrag und Kontakte müssen den üblichen Besitz-, Scope- und Record-Filter-Prüfungen genügen; die Werkzeuge bleiben read-only.

**Verhalten:**
- Genau ein distinkter Kandidat erzeugt weiterhin einen hochkonfidenten Vorschlag (`fm_statement_draft_analyze`: `kind = "contact"`; `fm_contacts_suggest`: `kind = "resolve_contact"`).
- Mehrere distinkte Kandidaten erzeugen je Kandidat einen Vorschlag mit `confidence = "low"` und `ambiguous = true`; `fm_statement_draft_analyze` kennzeichnet die Grundlage als `ambiguousRecipient` oder `ambiguousPaymentIntermediarySubject`.
- Im Mehrdeutigkeitsfall werden kein hochkonfidenter Einzelvorschlag, kein `add_alias`-Vorschlag und kein `new_contact`-/Known-Contact-Vorschlag ausgegeben. Hintergrund: Auch die Pipeline unterdrückt dann das Known-Contact-Auto-Create, damit die erforderliche manuelle Eindeutigkeitsentscheidung nicht über einen MCP-Vorschlag umgangen wird.
- Sagt die Mehrdeutigkeitsprognose das Entfernen einer vorhandenen nicht manuellen Kontaktzuordnung voraus, wird der effektive Kontakt in der Analyse als leer behandelt; die Daten selbst bleiben unverändert.
- Manuell geschützte Kontakte (`IsContactManual && ContactId != null`) sind maßgeblich. Der Analyzer überspringt für sie die automatische Kontaktprognose, genau wie die Pipeline die automatische Suche auslässt.

**Umsetzung:** `FmStatementDraftAnalyzeTool` und `FmContactsSuggestTool` über `ContactMatcher.ResolveAssignment`/`FindCandidates`; `McpSuggestionMatching` enthält keine Kontaktmatching-Replik mehr. Die fachlichen Matching-Regeln stehen in [Kontoauszüge und Import — Business Rules](../kontoauszuege-und-import/business-rules.md).

## MCP-gefüllte Kontakte sind reklassifikationsfest

**Beschreibung:** Eine Kontaktlücke, die ein Agent über `fm_statement_draft_complete` bewusst füllt, ist ein expliziter Schreibauftrag und keine Pipeline-Automatik. Sie erhält daher dieselbe manuelle Provenienz wie eine Benutzerauswahl in der Oberfläche.

**Bedingungen:**
- Der Aufruf besitzt die erforderlichen Schreibrechte und passiert die Vorabvalidierung des Werkzeugs.
- Das Entry-Item enthält eine `contactId` für eine bislang leere Kontaktzuordnung.

**Verhalten:**
- Das Werkzeug schreibt über `IStatementDraftService.SaveEntryAllAsync`; die dortige Regel markiert die gefüllte nicht-leere Kontakt-Id als `IsContactManual = true`.
- Ein unverändert mitgesendeter effektiver Kontakt behält seine bisherige Provenienz, weil der atomare Speicherpfad kein bewusstes erneutes Bestätigen derselben Id erkennen kann.
- Ein bereits belegter abweichender Kontakt ist für das Completion-Werkzeug keine Lücke: Der Wert wird nicht überschrieben, sondern als `skipped` mit `reason = "alreadySet"` ausgewiesen.
- Spätere Reklassifikationen überschreiben oder entfernen den so geschützten Kontakt nicht; die Zeile wird mit ihm erneut kontiert.
- Die Regel gilt nur für die Zuordnung selbst. Bereits gebuchte oder vorgemerkte Entries folgen weiterhin ihren eigenen Pipeline-Sperrregeln.

**Umsetzung:** `FmStatementDraftCompleteTool.ApplyEntryPlanAsync` → `StatementDraftService.SaveEntryAllAsync` → `StatementDraftEntry.MarkAccounted(contactId, manual)`; Details siehe [Kontoauszüge und Import — Business Rules](../kontoauszuege-und-import/business-rules.md).

## Kreditkarten-Abrechnungen buchen nur indirekt

**Beschreibung:** Konten vom Typ `CreditCard` kennzeichnen Kreditkarten-Abrechnungen; deren Auszugsentwürfe dürfen nie eigenständig gebucht oder committet werden — nur indirekt als Split einer Eltern-Auszugszeile (Giro-Abbuchung).

**Verhalten:**
- `fm_statement_draft_validate` meldet `MCP_CARD_REQUIRES_PARENT` (Pipeline-Code `CARD_REQUIRES_PARENT`), `fm_statement_draft_prepare_booking` den Blocker `cardRequiresParent`, `fm_statement_draft_analyze` `parentEntry` + `requiresParentEntry`.
- `fm_statement_draft_book` lehnt Standalone-Buchung/Commit mit `Err_StatementDraft_CardRequiresParent` ab; Split-Kinder behalten ihre Karten-Kontozuordnung.
- `fm_statement_draft_edit` (`assignAccount`) setzt/überschreibt die Entwurfs-Kontozuordnung über `SetAccountAsync` und löst die Klassifizierung erneut aus; auf bereits verlinkte Split-Kinder sind nur `CreditCard`-Zuordnungen zulässig (Domänenfehler `Err_ValidationFailed`).
- `fm_statement_drafts_read` referenziert im Einzel-Entwurf den Original-Anhang (`sourceAttachment`, via `fm_attachments_read` lesbar; Liste: `hasSourceAttachment`).

**Umsetzung:** `AccountType.CreditCard`, `StatementDraftService` (Split-Exemption + `CARD_REQUIRES_PARENT`), `FmStatementDraft*Handler`. Die vollständige Beschreibung des Split-Mechanismus in der Oberfläche steht in [Kontoauszüge und Import — Business Rules](../kontoauszuege-und-import/business-rules.md).

## Regelgebundene Kontotypwechsel erfordern Bestätigungsflag

**Beschreibung:** Bei `fm_accounts_manage` (`update`) ist `accountType` änderbar. Wechselt der Typ von oder zu einem regelgebundenen Typ (zentrale Menge `RuleBoundAccountTypes`, aktuell nur `CreditCard`), muss der Aufruf zusätzlich `confirmAccountTypeChange: true` tragen.

**Verhalten:**
- Ohne das Flag lehnt der Service den Update ab → `Err_Mcp_InvalidArguments` (Meldung nennt die Bestätigungspflicht).
- Da der Update den Datensatz in einen anderen Kontotyp-Scope verschieben kann, muss neben dem Schreibrecht auf den Bestandstyp auch der Record-Scope des Zieltyps schreibbar sein (`RequireRecordWritableAsync`).
- Die Typänderung erscheint als `AccountType`-Eintrag in den Audit-`changedFields`; bestehende Buchungen und Entwürfe bleiben unverändert — die Typregeln greifen erst zum nächsten Buchungs-/Validierungszeitpunkt.

**Umsetzung:** `FmAccountsManageHandler.UpdateAsync` (Parameter `accountType`/`confirmAccountTypeChange`, Ziel-Scope-Prüfung, `McpAuditFieldChange`), `AccountService.UpdateAsync` (Guard), `RuleBoundAccountTypes` (Shared — gemeinsame Quelle für UI-Abfrage, Server-Guard und Tool-Schema). Fachlicher Kontext: [Konten und Buchungen — Business Rules](../konten-und-buchungen/business-rules.md).

## Mehrjahres-Aggregate deklarieren ihre Zeitabdeckung

**Beschreibung:** `fm_reporting_aggregate` kann Ergebnismengen über viele Kalenderjahre liefern; das Result macht die tatsächlich abgedeckte Spanne ausdrücklich sichtbar, statt sie aus den Punkten erraten zu lassen.

**Bedingungen:**
- Ohne Filterargument liefert die Aggregation alle Perioden, die der Anfrage (`interval`, `take`, Favoriten-Filter) entsprechen — das kann mehrere Jahre umfassen.

**Verhalten:**
- Das optionale Argument `year` (Ganzzahl) filtert serverseitig die gelieferten Punkte auf deren `periodStart`-Kalenderjahr.
- Das Result trägt das Feld `coverage` `{ pointCount, periodCount, firstPeriod, lastPeriod, yearFilter }` — die explizite Auskunft, welche Zeitspanne die Antwort abdeckt.
- `interval`-Semantik: `Ytd` bildet Jahresschnitte (year-to-date-Fenster) über **alle** Kalenderjahre — ein Bucket je Jahr, nicht „das aktuelle Jahr"; `Year` liefert ein Bucket je Kalenderjahr; `AllHistory` einen einzigen Gesamtwert.
- Praxisbeispiel „aktuelles Jahr": `interval: "Ytd"` zusammen mit `year: 2026`, oder `interval: "Year"` mit clientseitigem `periodStart`-Filter.

**Umsetzung:** `FmReportingAggregateTool` (`year`-Filter + `coverage`-Projektion).

## Wertpapier-Antworten tragen stets den letzten gespeicherten Kurs

**Beschreibung:** `fm_securities_analysis` liefert je ausgegebenem Wertpapier das Feld `latestPrice { close, date }` — immer aktiv, unabhängig davon, ob die Kurshistorie (`includePrices`/`priceTake`) angefordert wurde. Es ersetzt den Workaround `includePrices: true` + `priceTake: 1` und macht die Kursaktualität über das Datum transparent.

**Bedingungen:**
- Ausschließlich persistierte `SecurityPrice`-Sätze werden berücksichtigt — es gibt keinen Live-/Realtime-Abruf und keinen externen Kurzabruf.
- Die Kursabfrage läuft erst **nach** dem Record-Scope-Filter (`McpRecordScopeFilter`): Kurse scope-gefilterter Wertpapiere werden nicht abgefragt und nicht ausgegeben.

**Verhalten:**
- Kurs vorhanden → `{ close, date }` mit dem jüngsten gespeicherten `Date` (eindeutig je Wertpapier und Datum); kein gespeicherter Kurs → `null`.
- `latestPrice` wird auch bei `hasPriceError: true` ausgegeben — ein letzter fehlgeschlagener Abruf verwirft den gespeicherten Kurs nicht; `hasPriceError` bleibt eigenständiges Signal im selben Objekt.
- Es gibt keine serverseitige Staleness-Bewertung oder Schwellwerte — die Aktualität beurteilt der Aufrufer anhand von `date`.
- Eine fehlende, fremde oder scope-gefilterte `securityId` im Einzelpfad verhält sich wie „nicht vorhanden" (leere `securities`-Liste, kein `latestPrice`).

**Umsetzung:** `FmSecuritiesAnalysisHandler.InvokeAsync` (Top-Level-Projektion im anonymen Ausgabeobjekt neben `hasPriceError`/`openQuantity`), `ISecurityPriceService.GetLatestPricesAsync` / `SecurityPriceService.GetLatestPricesAsync` — eine Batch-Abfrage statt N Einzelabfragen: Besitzer-Join auf `Securities` (`OwnerUserId`), `GroupBy`/`Max(Date)` mit Rück-Join für `Close` (deterministisch über den Unique-Index `(SecurityId, Date)`); Wertpapiere ohne Kurs oder ohne Besitzbezug fehlen im Ergebnis-Dictionary und erhalten `null`.

## Wertpapier-Preisfehler werden mit Grund und Zeitpunkt ausgeliefert

**Beschreibung:** Jedes Wertpapier-Objekt von `fm_securities_analysis` trägt zusätzlich zu `hasPriceError` die Metadaten des letzten bekannten Providerfehlers: `priceErrorSinceUtc` als strukturiertes Top-Level-Feld und den Provider-Fehlertext unter `untrusted_data.priceErrorMessage`.

**Bedingungen:**
- Die Felder entstammen den persistierten `Security`-Eigenschaften (`PriceErrorMessage`, `PriceErrorSinceUtc`) und werden über `SecurityService.MapToDtoAsync` in den `SecurityDto` gehoben — keine Migration nötig, die Daten existieren bereits.
- Provider-Fehlertext ist Drittinhalt und steht ausschließlich unter `untrusted_data`; der Zeitstempel ist strukturierte Systemmetadaten und darf Top-Level stehen.

**Verhalten:**
- Fehler protokolliert → `hasPriceError: true`, `priceErrorSinceUtc` = Zeitstempel, `untrusted_data.priceErrorMessage` = Text; `hasPriceError` wird erst mit einem erfolgreichen Abruf zurückgesetzt, der letzte gespeicherte Kurs bleibt nutzbar.
- Kein Fehler → alle drei Felder `false`/`null` (Explizit-`null`, kein Weglassen).
- Ein leeres `prices`-Array ist kein Fehlersignal: mögliche Ursachen sind fehlender `alphaVantageCode`, Provider ohne Daten oder kein gespeicherter Kurs im Zeitraum.
- `openQuantity` nutzt die kanonische stornoaufgelöste Positionsmenge: Vollständige Storno-Paare sind eliminiert, unvollständige oder widersprüchliche Reste bleiben wirksam, Käufe zählen mit gespeichertem Vorzeichen und Verkäufe betragsmäßig als Abgang. Negative Werte werden nicht geklemmt und bedeuten eine Buchungsinkonsistenz (verkauft > gekauft bzw. wirksame negative Storno-Reste), kein Short-Exposure; eine Phantomposition wird als `0` ausgewiesen.

**Umsetzung:** `SecurityDto`-Felder `PriceErrorMessage`/`PriceErrorSinceUtc`, Mapping in `SecurityService.MapToDtoAsync`, Projektion in `FmSecuritiesAnalysisHandler` (Listen- und Einzelpfad teilen dieselbe Objektprojektion), Semantik im `FmSecuritiesAnalysisDescriptor.Description` dokumentiert.

## Wertpapier-openQuantity nutzt die stornoaufgelöste Positionsbasis

**Beschreibung:** `fm_securities_analysis` übernimmt `openQuantity` unverändert aus `SecurityDto` und damit aus demselben effektiven Transaktionspfad wie Wertpapier-API und Analyseberichte.

**Bedingungen:**
- Vollständige, isolierte und bidirektional verknüpfte Storno-Paare sind vor der Mengenberechnung eliminiert — auch anomale Paare.
- Unvollständige, einseitige, mehrfach verknüpfte oder unverknüpfte negative Storno-Reste bleiben wirksam; es gibt kein Matching, Trimmen oder Ausschließen.
- Käufe zählen mit gespeichertem Mengenvorzeichen, Verkäufe betragsmäßig als Abgang.

**Verhalten:**
- Negative Positionsmengen bleiben als Buchungsinkonsistenz sichtbar und werden nicht auf `0` geklemmt.
- Bei einer Phantomposition (positive offene FIFO-Lots, aber null oder negative Nettomenge) wird `openQuantity` als `0` ausgewiesen.
- Statistik, Marktwert und `valueEur` verwenden denselben Wert ohne eigene Neuberechnung.

**Umsetzung:** `SecurityService` mit `IEffectiveSecurityTransactionService` und `SecurityValuationHelper.PositionQuantity`; Projektion in `FmSecuritiesAnalysisHandler`.

## Wertpapier-Statistik aggregiert serverseitig über die sichtbare Menge

**Beschreibung:** Mit `includeStatistics: true` trägt die Antwort von `fm_securities_analysis` zusätzlich ein `statistics`-Objekt mit Portfolio-Aggregaten über dieselbe Menge wie die ausgegebene Liste — erspart dem KI-System clientseitige Aggregation.

**Bedingungen:**
- Die Aggregationsmenge ist die fachlich gefilterte (`securityId`, `onlyActive`) **und** Record-Scope-gefilterte Menge — `skip`/`take` wirken nicht auf die Statistik.
- Der Record-Scope-Filter läuft vor dem Paging auf der vollen Menge (bewusste Reihenfolge-Korrektur): Liste und Statistik beschreiben dieselbe sichtbare Menge.
- Bewertung: `openQuantity` × letzter **gespeicherter** Schlusskurs (`GetLatestPricesAsync`, ein Batch-Aufruf über die volle sichtbare ID-Menge — kein N+1, kein externer Abruf). Eine „Position" ist ein Wertpapier mit `openQuantity != 0`.
- `onlyActive`/`securityId`-Semantik: `onlyActive: false` filtert inaktive Papiere in-memory (Service kennt nur „alle"/„aktiv") — das entfernt zugleich eine frühere Doppelzählung aktiver Papiere im ungefilterten Listenpfad.

**Verhalten:**
- `securityCount` (sichtbare Papiere), `positionCount`, `positionsWithoutPrice { count, securityIds }` (Positionen ohne Kurs — nicht in Marktwerten), `byCurrency` und `byCategory` je mit `marketValue`/`positionCount`/`positionsWithoutPrice`.
- Währungsreinheit: `totalMarketValue`/`totalCurrencyCode` nur bei einheitlicher Währung aller bewertbaren Positionen, sonst `null`; `byCategory.marketValue`/`currencyCode` `null` bei Mischwährung in der Gruppe oder wenn die Gruppe keine bewertbare Position enthält. Es gibt keinen Mehrwährungs-Gesamtwert ohne FX-Umrechnung.
- `oldestPriceDate`/`newestPriceDate` = Stichtagsspanne der verwendeten Kurse (`null` ohne Kurse); Kategorienamen stehen unter `untrusted_data`.
- Opt-out: ohne `includeStatistics` ist `statistics` `null` — bestehender Vertrag unverändert.

**Umsetzung:** `FmSecuritiesAnalysisHandler.InvokeAsync` + `BuildStatistics` (tool-interne Aggregation, anonymer Contract wie der übrige Output), Input-Schema-Parameter `includeStatistics`, Descriptor-Doku.

## EUR-Gegenwert von Fremdwährungspositionen ist Opt-in und stichtagsbezogen

**Beschreibung:** Mit `includeEurValue: true` trägt jede ausgegebene Position von `fm_securities_analysis` zusätzlich `valueEur` (EUR-Gegenwert) und `fxRate`; die Statistik ergänzt `marketValueEur` je `byCurrency`-Zeile und `totalMarketValueEur`. Damit ist ein aussagekräftiger Gesamtwert auch über mehrere Währungen möglich.

**Bedingungen:**
- Bewertungsbasis bleibt `openQuantity` × letzter **gespeicherter** Schlusskurs; der Wechselkurs gilt zum Kursdatum (`latestPrice.date`), nicht zum Abrufzeitpunkt — der Wert ist ein Stichtagswert, kein Live-Marktwert.
- Der Kurs wird aus dem globalen `CurrencyExchangeRates`-Referenzpool (kein `OwnerUserId` — dokumentierte Ausnahme, Kurse sind für alle Benutzer identisch) bedient: neuster gespeicherter Kurs ≤ Kursdatum gewinnt; fehlt ein passender, fragt `FxRateService` den Frankfurter-Provider (EZB-Referenzkurse, „Fremdwährung je 1 EUR", konfigurierbar über `Fx:*`, `Enabled: false` = kein Provider-Verkehr) einmalig an und persistiert die Antwort; bei Provider-Ausfall greift der früheste gespeicherte Kurs der Währung als Fallback, sonst `null` — der Dienst wirft nie.
- Kurskonvention „Fremdwährung je 1 EUR": `valueEur = openQuantity × close / ratePerEur` (Division); EUR-Positionen rechnen 1:1 ohne `fxRate`-Objekt (`fxRate: null` — keine Umrechnung).

**Verhalten:**
- `valueEur`/`fxRate` bleiben `null`, wenn Kurs, `openQuantity` oder FX-Kurs fehlt; ohne das Flag sind die Felder `null` bzw. in der Statistik gar nicht vorhanden.
- `marketValueEur` einer `byCurrency`-Zeile ist `null`, sobald eine bewertbare Position der Zeile nicht umrechenbar ist; `totalMarketValueEur` ist `null`, wenn nicht alle bewertbaren Positionen umrechenbar sind — keine stillschweigend unvollständigen Summen.
- FX-Werte sind System-Referenzdaten (strukturiert, Top-Level) und gehören nicht unter `untrusted_data`.
- Der Handler gruppiert die benötigten (Währung, Kursdatum)-Paare und ruft `IFxRateService` je Paar einmal — kein Aufruf je Position, kein HTTP-Request je Position (persistenter Cache + In-Flight-Dedupe).

**Umsetzung:** `FmSecuritiesAnalysisHandler` (`includeEurValue`-Schema-Parameter, `IFxRateService` per DI), `FxRateService` (Cache/Lazy-Fill/Fallback), `FrankfurterFxRateProvider` (`AddHttpClient "Frankfurter"`, `Fx`-Konfiguration), Entität `CurrencyExchangeRate` + Backup-Sektion `CurrencyExchangeRates`.
