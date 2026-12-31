← [Zurück zur Übersicht](index.md)

# MCP-Server — API

## Übersicht

Es existieren zwei Schnittstellengruppen: der öffentliche MCP-Endpunkt `/mcp` (JSON-RPC 2.0 über Streamable HTTP, `McpEndpointExtensions`) sowie die Verwaltungs-APIs `McpAccessesController`, `AiActionRequestsController` und `McpAuditController` (JWT-geschützt wie die übrige REST-API). Ein `UserId`-Parameter existiert an keiner Stelle — der Besitzer wird aus dem Token beziehungsweise der Anmeldung aufgelöst.

## MCP-Endpunkt `/mcp`

### `POST /mcp`

**Beschreibung:** Nimmt einzelne oder gebündelte JSON-RPC-2.0-Nachrichten entgegen. Unterstützte Methoden:

- `initialize` — liefert Protokollversion und Server-Informationen inklusive `catalogVersion` und legt eine Transportsitzung an (`Mcp-Session-Id`-Antwort-Header).
- `ping` — Lebenszeichen.
- `tools/list` — Werkzeugkatalog (siehe unten).
- `tools/call` — Werkzeugausführung; erfolgreiche Aufrufe liefern `content` plus `structuredContent`, fachliche Werkzeugfehler `isError: true`.
- Notifications (z. B. `notifications/initialized`) werden ohne Antwort still angenommen.

**Authentifizierung:** `Authorization: Bearer fm_mcp_<hint>_<secret>` über das Scheme `McpPat`. Cookies und JWT werden nicht akzeptiert.

**Begrenzungen:** Request-Body maximal 1 MiB; Rate-Limit am Endpunkt sowie je Werkzeugklasse (Konfiguration `Mcp:RateLimiting`).

**Fehler (JSON-RPC-Codes):**

|| Code | Bedeutung |
||---|-----------|
|| `-32700` | Parse error (ungültiges JSON) |
|| `-32600` | Invalid request (u. a. Body zu groß, leere Batch) |
|| `-32601` | Method not found |
|| `-32602` | Invalid params (fehlender Werkzeugname u. a.) |
|| `-32603` | Internal error |
|| `-32000` | MCP-Protokollfehler mit `data.code` (Scope-/Deckel-Verweigerung, deaktivierter Schreibzugriff u. a.) |

### `GET /mcp` (Server-Sent Events)

**Beschreibung:** Mit `Accept: text/event-stream` und gültiger `Mcp-Session-Id` öffnet der Aufruf einen Ereignisstrom, der Statusänderungen der eigenen Anforderungen liefert (`request-status`-Events mit `requestId`, `status`, `toolName`, `actionKey`, `correlationId`, `failureReason`, `utc`) plus periodischem Heartbeat. Nur Anforderungen des authentifizierten Zugangs werden gesendet.

**Fehler:** `405` ohne SSE-Accept-Header; `404` bei unbekannter/abgelaufener Sitzung; `429` bei überschrittener Abonnentenzahl je Zugang.

### `DELETE /mcp`

**Beschreibung:** Beendet die Transportsitzung (`Mcp-Session-Id`).

### `GET /mcp/download/{token}`

**Beschreibung:** Liefert die ZIP-Datei einer Datensicherung hinter einem kurzlebigen Download-Ticket aus, das `fm_admin_backups` (`download`) ausstellt. Das signierte/verschlüsselte Ticket (DataProtection, Nutzlast `v1|owner|backup|access|expires`) ist selbst die Berechtigung — der Aufruf benötigt bewusst **kein** PAT, damit ein Agent die URL an einen beliebigen HTTP-Client weiterreichen kann. Ein gültiges Ticket gewährt exakt die eine Datei, für die es ausgestellt wurde; Standard-Lebensdauer 10 Minuten. Der Endpunkt liegt unter dem `/mcp`-Kill-Switch und dem Rate-Limit.

**Fehler:** `404` bei ungültigem/manipuliertem Ticket oder fehlender Datei; `410` bei abgelaufenem Ticket (einheitlich, ohne Detail). Jeder Einlöseversuch wird als Sicherheitsereignis protokolliert (`BackupDownloaded`/`BackupDownloadDenied`).

### `tools/list`-Antwortschema

Je Werkzeug werden ausgegeben: `name` (`fm_*`), `description`, `inputSchema` (JSON Schema), `deprecated`, `replacedBy`, `sinceVersion`. Die Liste spiegelt den serverseitigen Katalog; die tatsächliche Ausführbarkeit eines Werkzeugs hängt zusätzlich von Scopes, Sicherheitsklasse und den globalen Schaltern ab.

### Meta-Werkzeug `fm_capabilities_describe`

Liefert das effektive Profil des eigenen Zugangs: Stufe, Scopes samt Filtern, Genehmigungsmodus, Status und Ablauf sowie die Katalogversion. Freitexte (Name, Beschreibung) werden als `untrusted_data` markiert ausgegeben.

### Meta-Werkzeug `fm_task_status`

Liefert die eigenen Hintergrundtasks des Besitzers und die `AiActionRequest`-Zustände des aufrufenden Zugangs (optional Detail über `requestId`, Filter über `status`); fremde Tasks/Requests sind nicht sichtbar — eine fremde `requestId` verhält sich wie eine nicht vorhandene. Bei `Failed`-Requests liegt das klassifizierte Fehlerobjekt in `untrusted_data.error`: `{ "code": "Err_*", "message": "…" }` bei definierten Fehlern (`McpToolException`, `DomainValidationException`), `{ "type": "<ExceptionName>" }` bei Fremd-Exceptions bzw. `{ "type": "ExecutionTimeout", "timeoutSeconds": n }` beim Ausführungs-Timeout — niemals Stacktraces oder interne Meldungen. Nur ausdrücklich als vorübergehend markierte Werkzeugfehler tragen zusätzlich `"retryable": true`; nicht wiederholbare definierte Fehler enthalten kein `retryable`-Feld (und nicht etwa `false`). `failureReason` trägt den klassifizierten `Err_*`-Grund (u. a. `Err_RightsRevoked`, `Err_Internal`).

### Werkzeug-Überblick nach Sicherheitsklasse

| Klasse | Beispiele |
|--------|-----------|
| `Lesend` | `fm_accounts_overview`, `fm_postings_query`, `fm_statement_drafts_read`, `fm_statement_draft_validate`, `fm_statement_imports_review`, `fm_budget_overview`, `fm_reporting_aggregate`, `fm_savings_plan_analysis`, `fm_securities_analysis`, `fm_contacts_lookup`, `fm_configuration_read`, `fm_attachments_read`, `fm_postings_aggregate`, `fm_account_balance_history`, `fm_posting_reversal_check`, `fm_task_status`, `fm_capabilities_describe`, `fm_admin_status` |
| `Vorschlagend` | `fm_statement_draft_analyze`, `fm_statement_draft_prepare_booking`, `fm_contacts_suggest`, `fm_budget_rules_suggest` |
| `Schreibvorbereitend` | `fm_statement_draft_complete`, `fm_statement_draft_edit`, `fm_statement_draft_import`, `fm_contacts_manage`, `fm_accounts_manage`, `fm_budgets_manage`, `fm_savings_plans_manage`, `fm_securities_manage`, `fm_attachments_manage`, `fm_categories_manage`, `fm_reports_configuration_manage`, `fm_admin_updates`, `fm_admin_backups`, `fm_admin_notifications`, `fm_admin_settings` |
| `Genehmigungspflichtig` | `fm_statement_draft_book`, `fm_statement_draft_discard`, `fm_posting_reverse` |

Verbindliche Referenz ist stets die Laufzeit-Ausgabe von `tools/list` (Katalogversion `katalog-v<n>`); veraltete Werkzeuge sind dort über `deprecated`/`replacedBy` gekennzeichnet.

### Werkzeugverträge (Detailergänzungen)

Vertragliche Besonderheiten einzelner Werkzeuge, die über den Überblick hinaus relevant sind:

| Werkzeug | Vertragsdetail |
|----------|----------------|
| `fm_statement_draft_analyze` | Die Kontaktprognose nutzt denselben zentralen `ContactMatcher` wie die Klassifikationspipeline: `RecipientName` im `Recipient`-Modus und `Subject` im `PaymentSubject`-Modus (ohne Umlautumschreibung des Suchtexts, pipeline-paritär). Manuell geschützte Kontakte (`IsContactManual`) bleiben maßgeblich. Bei Mehrdeutigkeit enthält `suggestions` je Kandidat einen Kontaktvorschlag mit `confidence: "low"`, `ambiguous: true` und `matchBasis: "ambiguousRecipient"` beziehungsweise `"ambiguousPaymentIntermediarySubject"`; es gibt dann keinen hochkonfidenten Einzelvorschlag und keinen `new_contact`-/Known-Contact-Vorschlag. Eindeutige Entscheidungen liefern weiterhin hochkonfidente Vorschläge mit den Basen `nameOrAlias`, `paymentIntermediarySubject`, `paymentIntermediaryFallback`, `foreignBankToSelf` oder `emptyRecipientBankFallback`. |
| `fm_contacts_suggest` | Im resolution mode (`referenceText`) nutzt die Kontaktauflösung denselben zentralen Matcher im `Recipient`-Modus. Genau ein Kandidat erzeugt wie bisher einen `resolve_contact`-Vorschlag mit `confidence: "high"` und optional einen `add_alias`-Vorschlag; mehrere distinkte Kandidaten erzeugen je einen `resolve_contact`-Vorschlag mit `confidence: "low"` und `ambiguous: true`. Im Mehrdeutigkeitsfall werden weder `add_alias` noch ein Known-Contact-/`new_contact`-Vorschlag ausgegeben. |
| `fm_statement_draft_complete` | Das Füllen einer Kontaktlücke über `entries[].contactId` läuft über denselben atomaren `save-all`-Pfad wie die Oberfläche. Eine gefüllte Kontakt-Id gilt damit als manuell geschützte Zuordnung (`IsContactManual = true`) und bleibt bei späterer Reklassifikation erhalten; ein unverändert mitgesendeter effektiver Kontakt behält seine bisherige Provenienz. Ein bereits belegter abweichender Kontakt ist keine Lücke, wird nicht geändert und erscheint als `skipped` mit `reason: "alreadySet"`. |
| `fm_savings_plan_analysis` | `analysis` trägt neben den Zielfeldern die Rhythmus-Felder `scheduleDeficit`, `expectedToDate`, `receivedToDate`, `observedMonthlyRate` und `disbursements` (alle `decimal?`). `scheduleDeficit` ist der Rückstand gegenüber dem erkannten Einzahlungsrhythmus und zählt **nur den laufenden Finanzierungszyklus**: Dieser beginnt mit der letzten fälligen Entnahme (negative Buchung mit \|Betrag\| ≈ `targetAmount` ±20 %, sonst die betragsgrößte Entnahme), ohne verwertbare Entnahme mit dem letzten erreichten `targetDate`, sonst mit der ersten Einzahlung — Einzahlungen vor der letzten Auszahlung finanzierten den abgeschlossenen Zyklus und können nie „fehlen". `expectedToDate` = `observedMonthlyRate` (Betrag der **dominanten Betragsklasse** der positiven Zyklus-Buchungen — die häufigste wiederkehrende Einzahlung, Cluster-Toleranz max(0,50 EUR, 5 %), Gleichstand zugunsten des größeren Betrags — normiert über die beobachtete Einzahlungskadenz aus den Buchungen (Median der Monatsabstände der Belegmonate der dominanten Klasse; `observedMonthlyRate` folgt damit der beobachteten Einzahlungskadenz, nicht dem Ausgaben-Fälligkeitsintervall — `interval` greift nur als Fallback bei nicht ableitbarer Kadenz)) × voll abgelaufene Einzahlungsperioden dieser Kadenz seit Zyklusbeginn (laufender Monat nicht fällig), abzüglich `receivedToDate` (Summe der Buchungen der dominanten Klasse seit Zyklusbeginn); ein positiver Wert bedeutet ausgefallene Einzahlung(en) im laufenden Zyklus. Mikro-Postings wie Zinsgutschriften (unter ~50 % des dominanten Klassenbetrags) fließen nie in `observedMonthlyRate`/`expectedToDate`/`receivedToDate` ein, und eine häufigste Mikro-Klasse verliert die Dominanz gegen eine vergleichbar häufige (mind. halbe Belegzahl) größere Klasse — Zinsrauschen kann die echte Rate nicht verdrängen. Negative Buchungen sind Vorleistungen/Entnahmen und erscheinen ausschließlich in `disbursements` (Gesamtsumme über die ganze Historie, vorzeichenbehaftet, also negativ) — sie fließen nie ins Deficit; Storno-Paare (reversierte Buchung plus Storno) bleiben auf beiden Seiten außen vor. Revolvierende Pläne, deren Entnahmen im Zyklus die Einzahlungen etwa ausgleichen (z. B. Kreditkartenabrechnung), melden `scheduleDeficit: null` — zyklisch ausgeglichen, nicht rückständig. Die Rhythmus-Felder sind außerdem `null`, wenn der Plan keine Buchungen hat, keine dominante Betragsklasse erkennbar ist (jeder Einzahlungsbetrag kommt höchstens einmal vor) oder kein regelmäßiges Muster erkennbar ist (bei Plänen ohne `interval`: Einzahlungen der dominanten Klasse in mindestens zwei Monaten auf mindestens der Hälfte der abgelaufenen Monate). `accumulatedAmount` ist davon unberührt und darf legitimerweise negativ sein (Vorleistung) oder bei revolvierenden Plänen `0` betragen. Jeder ausgegebene Plan trägt `linkedAccountIds` — die Ids der verknüpften Konten (leer bei unverknüpften Plänen). |
| `fm_reporting_aggregate` | Optionales Argument `year` (Ganzzahl): serverseitiger Kalenderjahr-Filter auf das `periodStart` der gelieferten Punkte. Das Result trägt das Feld `coverage` `{ pointCount, periodCount, firstPeriod, lastPeriod, yearFilter }`, das die abgedeckte Zeitspanne explizit macht — ohne `year` kann das Ergebnis viele Jahre umspannen. `interval`-Semantik: `Ytd` liefert Jahresschnitte (year-to-date-Fenster) über **alle** Kalenderjahre — ein Bucket je Jahr, nicht „das aktuelle Jahr"; `Year` liefert ein Bucket je Kalenderjahr; `AllHistory` einen einzigen Gesamtwert. Praxisbeispiel „aktuelles Jahr": `interval: "Ytd"` mit `year: 2026` oder `interval: "Year"` mit clientseitigem `periodStart`-Filter. `compareProjection` projiziert wiederkehrende Vorjahresposten aller ausgewählten Buchungsarten in den Betrachtungszeitraum (bei `AllHistory` wirkungslos); `comparedProjection` meldet die tatsächliche Aktivierung, und jeder Punkt trägt dann optional `projectionAmount` sowie die erwarteten Ereignisse als `expectedItems` `{ kind, entityId, untrusted_data.entityName, expectedDate, priorYearDate, amount }`. |
| `fm_statement_drafts_read` | Der Einzel-Entwurf (`draftId`-Pfad) trägt `sourceAttachment` `{ id, sizeBytes, contentType, untrusted_data.fileName }` bzw. `null` plus `sourceDocumentReadable: bool` — die Original-Auszugsdatei ist über `fm_attachments_read` mit der Attachment-`id` lesbar. Der Listenpfad führt nur `hasSourceAttachment: bool`. |
| `fm_statement_draft_edit` | Die Operation `assignAccount` (`draftId` + `accountId`) setzt/überschreibt die Entwurfs-Kontozuordnung (`DetectedAccountId`, UI-Äquivalent `POST {draftId}/account/{accountId}`) und löst die Pipeline-Klassifizierung erneut aus. Result `{ draftId, operation, applied, changedFields, draft }`; bei No-Op `applied: false` mit `reason: "unchanged"`. Scope `(Kontoauszugsentwürfe, Änderung)`. |
| `fm_statement_draft_book` | Die genehmigungspflichtige Buchung erzeugt Buchungen und die zugehörigen Saldo- und Aggregatfortschreibungen als eine Alles-oder-nichts-Ausführung. Eine gleichzeitig laufende Buchung desselben Entwurfs oder ein vorübergehender Datenbank-Schreibkonflikt wird nicht als Validierungsfehler ausgegeben, sondern als `Err_ConcurrencyConflict` mit wiederholbarer Semantik; bei einer Warteschlangen-Ausführung enthält `fm_task_status` dafür `untrusted_data.error.retryable: true`. Bereits verarbeitete Buchungen, angekündigte Zeilen und direkt gebuchte Split-Kind-Entwürfe bleiben fachliche nicht wiederholbare Ablehnungen. |
| `fm_accounts_manage` | Das `accountType`-Enum umfasst `Giro`, `Savings` und `CreditCard`. `CreditCard` kennzeichnet ein Kreditkarten-Abrechnungskonto: dessen Auszugsentwürfe können nur indirekt als Split einer Eltern-Auszugszeile (abbuchende Giro-Abrechnung) gebucht werden, niemals eigenständig. `accountType` ist bei `update` änderbar; wechselt der Typ von oder zu einem regelgebundenen Typ (zentrale Menge `RuleBoundAccountTypes`, aktuell nur `CreditCard`), ist zusätzlich `confirmAccountTypeChange: true` nötig — sonst `Err_Mcp_InvalidArguments` — und der Record-Scope des Zieltyps muss schreibbar sein. |
| `fm_savings_plans_manage` | Neben `create`/`update`/`archive` verwaltet das Werkzeug die Konto-Verknüpfungen und die Istmeldung: `addAccountLink`/`removeAccountLink` (`savingsPlanId` + `accountId`, beide owner-scoped aufgelöst — ein fremder Datensatz verhält sich wie ein fehlender; Duplikate werden mit `Err_Mcp_InvalidState` abgewiesen). Das Ergebnis enthält jeweils die aktuelle `linkedAccountIds`-Liste des Plans. Ein verknüpfter Plan folgt mit `accumulatedAmount` der Summe der Kontosalden und mit der Rhythmus-Analyse dem Konto-Inflow. `reportActualBalance` (`savingsPlanId` + `reportedBalance`) bucht eine Istmeldung als Differenz-Korrekturposting ohne Kontobewegung — nur für Pläne ohne Links (`Err_Mcp_InvalidState` sonst). Die Korrekturbuchung und die Aggregatfortschreibung werden gemeinsam fortgeschrieben; ein vorübergehender Schreibkonflikt wird nach vollständigem Rollback als `Err_ConcurrencyConflict` gemeldet und ist wiederholbar. Zusätzlicher Scope `(Konten, Lesen)` für die Auflösung der Kontoreferenz. |
| `fm_postings_query` | Im `savingsPlanId`-Kontext tragen die Postings `informal` (Funding-Buchung eines konto-verknüpften Plans — zählt nicht in `accumulated`/`expectedToDate`, bleibt als Herkunftsnachweis sichtbar) und `savingsPlanSubType` (`"ActualReport"` = Istmeldung-Korrektur). Die Antwort trägt die Vollständigkeitsmetadaten `totalCount` und `hasMore` (#739): `totalCount` ist die effektive Treffermenge unter dem identischen SQL-Filter wie die gelieferte Seite, `hasMore` ist genau dann `true`, wenn `skip` + Anzahl der gelieferten Postings kleiner als `totalCount` ist — ein Client kann ohne stille Lücke bis zur Gesamtmenge blättern. Record-Level-Filter wirken als einheitliches Anker-Urteil über den abgefragten Kontext (Kontotyp des Kontos, Kontakt-/Sparplan-/Wertpapierkategorie) **vor** dem Paging: Ein ausgefilterter Kontext liefert die leere Seite mit `totalCount: 0` — nicht die Existenz oder die Trefferzahl gefilterter Datensätze. |
| `fm_posting_reversal_check` | Prüft denselben Servicezustand wie die spätere Stornierung. Kontolose Wertpapier-, Kontakt- oder Sparplanposten können `canReverse: true` liefern, wenn ihre Buchungsgruppe eine Bankbuchung mit Konto enthält und die auflösbaren Besitzer eindeutig dem Besitzer des verwendeten Zugangs entsprechen. Nicht vorhandene und fremde Posten sowie die fail-closed-Besitzfälle `OwnerNotResolvable`/`InconsistentOwners` (Besitz der Gruppe nicht vollständig verifizierbar) werden einheitlich als `found: false` ausgegeben; die Antwort enthält `errors` als menschenlesbare Texte, aber keine `errorKinds`. |
| `fm_postings_aggregate` | Serverseitige Abstimmungsaggregation der rohen Bankpostings eines Kontos (#739) — je Kalenderperiode `periodStart`/`count`/`sumAmount`/`preliminaryCount`/`preliminarySum`, ohne Übertragung von Posting-Objekten oder Buchungstexten. `accountId`, `from` und `to` sind verbindlich; `from`/`to` sind inklusive Kalendertage. `interval` unterstützt `day`/`month`/`year` (Default `month`); jede Kalenderperiode des Zeitraums erscheint, leere mit `count: 0`/`sumAmount: 0`. `dateKind` wählt `booking` (Default) oder `valuta` für Zeitraumfilter und Periodenzuordnung; eine nicht initialisierte Valuta (`0001-01-01`, der systemweite Sentinel historischer oder aus alten Backups restaurierter Postings) fällt dabei auf das Buchungsdatum zurück — dieselbe Semantik wie die bestehende Reportauswertung. `reversalMode`: `excludeReversalPairs` (Default) eliminiert vollständige, strikt bidirektional verlinkte Storno-Paare auf beiden Seiten — auch über Perioden- und Fenstergrenzen hinweg, weil die Auflösung über alle Postings des Kontos läuft; `includeAll` liefert ungefiltert; `netted` ist die Rohsumme ohne Paarprüfung (numerisch identisch zu `includeAll`, weil Stornopostings in diesem System bereits den negierten Betrag tragen — der Unterschied ist vertragliche Absicht). Unvollständige Verlinkungen werden nie geraten: Sie bleiben wirksam und setzen `incompleteReversalsDetected: true`. Ein strukturell vollständiges Paar wird allein aufgrund seiner Verknüpfungsstruktur eliminiert; sind seine Beträge nicht exakt negiert, ist es widersprüchlich, bleibt im Default dennoch eliminiert und setzt denselben Warnhinweis in allen Modi. Vorläufige Buchungen sind in den Summen enthalten und zusätzlich über die Preliminary-Felder ausgewiesen. Datumsfelder werden als reine Kalendertage (`yyyy-MM-dd`) serialisiert. Die Aggregation rechnet stets über den wirksamen Rohpostings — niemals über vorberechnete `PostingAggregate`- oder `Account.CurrentBalance`-Daten — und ist damit unabhängig von der Report-Schicht; der Report-Scope `(Reports, Lesen)` ist nicht erforderlich, nötig ist nur `(Buchungen, Lesen)`. Record-Level-Filter wirken als einheitliches Anker-Urteil über den Kontotyp: Ein fremdes, unbekanntes oder ausgefiltertes Konto liefert die leckfreie Null-Response gleicher Form (genullte Perioden, `incompleteReversalsDetected: false`) — ohne Existenzsignal. |
| `fm_account_balance_history` | Saldenverlauf für den Bankauszug-Vergleich (#739) — gleiche Parameter und Storno-/Vorläufigkeits-Semantik wie `fm_postings_aggregate` einschließlich des Valuta-Sentinel-Fallbacks auf das Buchungsdatum; je Periode zusätzlich `endBalance` als reine Posting-Summe seit Datenbeginn. Es gibt bewusst **kein** Eröffnungssaldo-Feld: Anfangsbestände existieren ausschließlich als Buchungen; Perioden ohne Bewegung tragen den unveränderten Endsaldo. Buchungen nach „heute" (Benutzerzeitzone, in der Antwort als `asOfDate` ausgewiesen) gehen weder in Endsalden noch in Bewegungswerte ein — innerhalb des abgefragten Zeitraums werden sie über `futurePostingsExcluded`/`futurePostingsCount`/`futurePostingsSum` separat ausgewiesen, damit der Saldo mit einem Banksaldo vergleichbar bleibt. Die Paareliminierung überschreitet diese Heute-Grenze nicht: Ein zukünftiges Gegenstück eliminiert kein bereits wirksames Original; vollständig auf einer Seite der Grenze liegende Paare folgen dagegen der normalen Stornosemantik des gewählten Modus. Scopes: `(Buchungen, Lesen)` **plus** `(Konten, Lesen)` — ohne den Konten-Scope wird der Aufruf mit `Err_Mcp_ScopeDenied` abgelehnt; `(Reports, Lesen)` ist nicht erforderlich. Record-Level-Filter beider Datentypen wirken: Das Konto muss sowohl unter den Buchungen- als auch unter den Konten-Leseregeln sichtbar sein; gefilterte, fremde oder unbekannte Konten liefern wie bei der Buchungsaggregation die leckfreie Null-Response gleicher Form. |
| `fm_posting_reverse` | Das genehmigungspflichtige Werkzeug validiert kontolose Postings über denselben gemeinsamen Storno-Service sowohl beim Einreihen als auch erneut bei der Ausführung. Die Validierungsklassifikation verwendet die maschinenlesbaren `ErrorKinds` des Services: `NotFound`/`NotAuthorized`/`OwnerNotResolvable`/`InconsistentOwners` → `Err_TargetGone`, `AlreadyReversed` → `Err_AlreadyReversed`; nur fachliche Ablehnungen eines verifizierbar eigenen Postens (z. B. `NoBankDraftSource`) → `Err_ValidationFailed`. Wird die Ausführung erst durch ein gleichzeitiges Storno oder ein geändertes Besitzverhältnis verhindert, werden gestufte Audit-Daten verworfen; `PostingAlreadyReversedException` wird ebenfalls als `Err_AlreadyReversed` und `PostingReversalTargetNotVerifiableException` (Existenz oder Besitz bei der Ausführung nicht verifizierbar) als `Err_TargetGone` gemeldet. Das nach Genehmigung in `fm_task_status` als `untrusted_data.resultRef` sichtbare Ausführungsresultat enthält bei Erfolg `reversedPostingIds`, `createdReversalIds` und `statementDraftId`. Ein vorübergehender Datenbank-Schreibkonflikt bei der Ausführung wird nach vollständigem Rollback und verworfenem Audit-Datensatz als `Err_ConcurrencyConflict` mit `untrusted_data.error.retryable: true` gemeldet; die Anforderung kann danach erneut ausgeführt beziehungsweise neu eingereicht werden. |
| `fm_securities_analysis` | Jedes Wertpapier-Objekt trägt das always-on Top-Level-Feld `latestPrice` `{ close, date }` bzw. `null` — im Listenpfad (`securityId` nicht gesetzt) wie im Einzelpfad, unabhängig von `includePrices`/`priceTake`. `close` ist der zuletzt **gespeicherte** Schlusskurs in der `currencyCode`-Währung (kein Live-/Realtime-Kurs, kein externer Abruf); `date` ist identisch zu `prices[].date` serialisiert (`DateTime` via `System.Text.Json`, ISO-8601 mit Zeitanteil `00:00:00`). `latestPrice` wird auch bei `hasPriceError: true` ausgegeben — der letzte gespeicherte Kurs existiert ggf. trotz Fehlerflag, `hasPriceError` bleibt eigenständiges Signal; `null` bedeutet „kein Kurs gespeichert" (auch bei gesetztem Fehlerflag ohne gespeicherten Kurs). Eine fehlende, fremde oder per Record-Scope-Filter ausgeblendete `securityId` verhält sich wie „nicht vorhanden" (leere `securities`-Liste). Die Kursaktualität beurteilt der Aufrufer anhand von `date` — es gibt keine serverseitige Staleness-Bewertung. **Preisfehler-Transparenz:** `hasPriceError` markiert einen protokollierten fehlgeschlagenen Provider-Kursabruf und wird erst mit einem erfolgreichen Abruf zurückgesetzt — ein leeres `prices`-Array ist dagegen kein Fehler (Ursachen: kein `alphaVantageCode` hinterlegt, Provider lieferte keine Daten oder kein gespeicherter Kurs im angefragten Zeitraum). Zum Fehlerflag liefert jedes Objekt `priceErrorSinceUtc` (Top-Level, Zeitpunkt des letzten bekannten Providerfehlers bzw. `null`) und den Provider-Fehlertext unter `untrusted_data.priceErrorMessage` (Provider-Freitext = Drittinhalte, daher nicht Top-Level; `null` bei fehlerfreiem Papier). Ein **negatives `openQuantity`** bedeutet, dass verkaufte mehr als gekaufte Stücke gebucht wurden — ein Buchungs-/Dateninkonsistenz-Hinweis (fehlende/doppelte Posten, nicht abgebildete Kapitalmaßnahmen), **kein** unterstütztes Short-Exposure. **`includeStatistics`** (optional): Die Antwort trägt zusätzlich `statistics` — ein Aggregat über dieselbe Menge wie die Liste (`securityId`, `onlyActive`, Record-Scope wirken; `skip`/`take` wirken **nicht**): `securityCount`, `positionCount` (Positionen mit `openQuantity != 0`), `positionsWithoutPrice` `{ count, securityIds }` (Positionen ohne gespeicherten Kurs — nicht in Marktwerten enthalten), `byCurrency` `[{ currencyCode, positionCount, positionsWithoutPrice, marketValue }]` und `byCategory` `[{ categoryId, positionCount, positionsWithoutPrice, marketValue, currencyCode, untrusted_data.name }]` mit `marketValue = Σ openQuantity × letzter gespeicherter Schlusskurs`; `byCategory.marketValue`/`currencyCode` sind `null`, wenn die bewertbaren Positionen der Kategorie mehrere Währungen mischen. `totalMarketValue`/`totalCurrencyCode` erscheinen nur bei einheitlicher Währung aller bewertbaren Positionen — es gibt keinen irreführenden Mehrwährungs-Gesamtwert; `oldestPriceDate`/`newestPriceDate` geben die verwendete Stichtagsspanne an (`null` ohne Kurse). Ohne `includeStatistics` ist `statistics` `null`. Der Record-Scope-Filter läuft vor dem Paging auf der vollen Menge — Liste und Statistik beziehen sich stets auf dieselbe sichtbare Menge. **`includeEurValue`** (optional, Standard `false`): Jedes Wertpapier-Objekt trägt zusätzlich `valueEur` und `fxRate`. `valueEur = openQuantity × latestPrice.close / ratePerEur` — der Wechselkurs (`fxRate.rate` = Fremdwährungseinheiten je 1 EUR) gilt zum **`latestPrice`-Datum** (Wert zum Kursdatum, kein Live-Marktwert); ohne Kurs, ohne `openQuantity` oder ohne auflösbaren Kurs ist `valueEur` `null` (Feld bleibt vorhanden). `fxRate { rate, date, source }` dokumentiert den verwendeten Kurs (`source` z. B. `"Frankfurter"` = EZB-Referenzkurse via api.frankfurter.dev; `date` ist der Stichtag des Kurses — regulär ≤ Kursdatum, im Fallback-Fall der zeitlich nächste gespeicherte); `null` bei EUR-Positionen (Umrechnung 1:1, kein Kurs nötig) und bei fehlender Umrechnung. Die Felder stehen Top-Level — Wechselkurse sind System-Referenzdaten, keine `untrusted_data`. Zusammen mit `includeStatistics` tragen `byCurrency`-Zeilen `marketValueEur` (umgerechnete Summe, `null` sobald eine bewertbare Position der Zeile keinen Kurs hat) und die Statistik `totalMarketValueEur` (`null` bei unvollständiger Umrechnung); ohne `includeEurValue` existieren diese Felder nicht. Kurse werden serverseitig aus dem globalen `CurrencyExchangeRates`-Cache bedient und fehlende einmalig vom Frankfurter-Provider nachgeladen (kein Request je Position). |

### Administrative Werkzeuge (`fm_admin_*`)

Die administrativen Werkzeuge T34–T38 sind zusätzlich zum Scope-Tupel `(Administration, …)` auf die Administratorrolle des Zugangsbesitzers beschränkt: Der Besitzer wird bei jedem Aufruf gegen den Identity-Rollenspeicher geprüft (`UserManager.IsInRoleAsync`, Rolle `Admin`) — ein Zugang eines Besitzers ohne diese Rollenmitgliedschaft erhält `Err_Mcp_AdminRequired`, bei interaktiven Aufrufen wie bei genehmigten Warteschlangen-Ausführungen (eine zwischenzeitlich entzogene Rolle stoppt beide Phasen). Der `Administration`-Scope kann außerdem nur Zugängen von Admin-Besitzern vergeben werden; gültige Rechte sind ausschließlich `Lesen`/`Änderung`/`Erstellung` (kein `Löschung`).

| Werkzeug | Operationen | Wirkung |
|----------|-------------|---------|
| `fm_admin_status` | – (nur lesend) | Installationsstatus: Version, Update-Stand, letztes Backup, Benachrichtigungszähler, MCP-Schalter |
| `fm_admin_updates` | `status`, `check` | Update-Status bzw. manuelle Update-Prüfung (inkl. Paket-Download) |
| `fm_admin_updates` | `install`, `schedule` | Update-Installation (`confirmDowntime` erforderlich, startet die Anwendung neu) bzw. geplante Installationszeit — beide **genehmigungspflichtig** (`AiActionRequest`), Scope `(Administration, Änderung)` |
| `fm_admin_backups` | `list` | Gespeicherte Sicherungen des Besitzers (Paging) |
| `fm_admin_backups` | `create` | Neue Datensicherung anstoßen — **genehmigungspflichtig**, Scope `(Administration, Erstellung)`; der Datensatz trägt Quelle `KI` |
| `fm_admin_backups` | `download` | Kurzlebige Download-URL für eine Sicherung (`id` als Argument) — `(Administration, Lesen)`, **kein Approval**; die ZIP-Datei liefert `GET /mcp/download/{token}` (Ticket an Besitzer+Backup gebunden, ~10 Minuten gültig, keine eigenen Credentials nötig) |
| `fm_admin_backups` | `delete` | Eine Sicherung endgültig löschen — **genehmigungspflichtig**, Scope `(Administration, Änderung)` |
| `fm_admin_backups` | `upload` | Serverseitige ZIP-Datei als Sicherung registrieren (`path` wird auf dem Server-Dateisystem gelesen) — **genehmigungspflichtig**, Scope `(Administration, Erstellung)` |
| `fm_admin_backups` | `apply` | Sicherung in die Live-Datenbank zurückspielen — final/destruktiv, **genehmigungspflichtig**, Scope `(Administration, Änderung)`; `confirmationText` muss exakt dem Dateinamen der Sicherung entsprechen. Die Wiederherstellung läuft als Hintergrundtask (`BackupRestore`), Fortschritt über `fm_task_status` |
| `fm_admin_notifications` | `list`, `dismiss` | Eigene aktive Benachrichtigungen; `dismiss` quittiert eine eigene/globale Benachrichtigung direkt (unkritische Wirkung), Scope `(Administration, Änderung)` |
| `fm_admin_settings` | `get` | Admin-Einstellungen der Einrichtung lesen (`mcp`, `updates`, `wellKnown`) |
| `fm_admin_settings` | `set` | Begrenzte Felder ändern (`mcp.enabled`, `mcp.writeAccessEnabled`, `updates.enabled`, `updates.includePrereleases`, `wellKnown.changePasswordUrl`) — **genehmigungspflichtig**, Scope `(Administration, Änderung)` |

## Verwaltungs-API `/api/mcp-accesses`

Alle Operationen sind strikt auf den eigenen Benutzer begrenzt (JWT); Klartext-Token erscheinen ausschließlich in den Anlage- und Rotationsantworten.

| Methode | Pfad | Beschreibung |
|---------|------|--------------|
| `GET` | `/api/mcp-accesses/status` | Feature-Status (`Enabled`) zum Ein-/Ausblenden der Oberfläche |
| `GET` | `/api/mcp-accesses` | Eigene Zugänge (`q`, `skip`, `take` ≤ 200) |
| `GET` | `/api/mcp-accesses/{id}` | Zugangsdetail (`404` bei Fremdbezug) |
| `POST` | `/api/mcp-accesses` | Zugang anlegen; Antwort enthält das Klartext-Token genau einmal (`201`) |
| `PUT` | `/api/mcp-accesses/{id}` | Stammdaten, Stufe, Genehmigungsmodus, Ablaufdatum, IP-Bindung |
| `PUT` | `/api/mcp-accesses/{id}/scopes` | Scope-Profil ersetzen (nur Stufe `Individuell`) |
| `PUT` | `/api/mcp-accesses/{id}/filters/{scopeId}` | Filterdimensionen einer Scope-Zeile setzen |
| `PUT` | `/api/mcp-accesses/{id}/approval-grants` | Vorab-Freigabe-Tupel des Expertenmodus `Granular` ersetzen; entfernte Grants ziehen ihre offenen Anforderungen zurück |
| `POST` | `/api/mcp-accesses/{id}/activate` | Zugang aktivieren (sofort wirksam) |
| `POST` | `/api/mcp-accesses/{id}/deactivate` | Zugang deaktivieren (sofort wirksam) |
| `POST` | `/api/mcp-accesses/{id}/rotate-token` | Token rotieren; neuer Klartext einmalig in der Antwort |
| `DELETE` | `/api/mcp-accesses/{id}` | Zugang widerrufen (optionaler Grund im Body) |
| `GET` | `/api/mcp-accesses/levels` | Stufendefinitionen inklusive Standard-Scope-Profile |
| `GET` | `/api/mcp-accesses/options` | UI-Optionen: Scope-Matrix, Filterdimensionen, Kategorielisten, TLS-Flag |

## Genehmigungs-API `/api/mcp-approvals`

| Methode | Pfad | Beschreibung |
|---------|------|--------------|
| `GET` | `/api/mcp-approvals` | Eigene Anforderungen, neueste zuerst (Filter `status`, `accessId`, `toolName`; Paging) |
| `GET` | `/api/mcp-approvals/count` | Anzahl offener Anforderungen (Badge des Navigationseintrags) |
| `GET` | `/api/mcp-approvals/{id}` | Detail inklusive eingefrorenem Parametersatz, Auswirkungsvorschau und Begründungstext |
| `POST` | `/api/mcp-approvals/{id}/approve` | Genehmigen (`Pending → Approved`, optionaler Kommentar) |
| `POST` | `/api/mcp-approvals/{id}/reject` | Ablehnen (`Pending → Rejected`, optionaler Grund) |
| `POST` | `/api/mcp-approvals/{id}/cancel` | Eigene noch offene Anforderung zurückziehen |
| `POST` | `/api/mcp-approvals/batch` | Stapelentscheidung über 1–50 Anforderungen, Ergebnis je Element |
| `GET` | `/api/mcp-approvals/monitoring/{accessId}` | Agenten-Monitoring eines eigenen Zugangs (Warteschlangentiefe, 24-Stunden-Ergebniszähler) |

## Audit-API `/api/mcp-audit`

Reine Lese-API des eigenen Protokolls; ein Änderungspfad existiert nicht.

| Methode | Pfad | Beschreibung |
|---------|------|--------------|
| `GET` | `/api/mcp-audit` | Eigene Einträge (Filter `from`, `to`, `category`, `mcpAccessId`, `correlationId`, `toolName`, `result`; Paging) |
| `GET` | `/api/mcp-audit/{id}` | Eintragsdetail inklusive Nutzlast und Feld-Deltas |
| `GET` | `/api/mcp-audit/verify` | Integritätsprüfung der eigenen Hash-Kette |
| `GET` | `/api/mcp-audit/export` | Export `format=csv\|json` (max. 5.000 Zeilen; der Export selbst wird protokolliert) |
| `GET` | `/api/mcp-audit/usage/{accessId}` | Nutzungsübersicht eines eigenen Zugangs (Zähler, Top-Werkzeuge, letzte Aufrufe) |
| `GET` | `/api/mcp-audit/security-overview` | Installationsweite Sicherheitsübersicht, nur Metadaten — Rolle `Admin`, sonst `403` |
| `GET` | `/api/mcp-audit/settings` | Globale Schalter lesen — Rolle `Admin` |
| `PUT` | `/api/mcp-audit/settings` | Globale Schalter `Enabled`/`WriteAccessEnabled` setzen — Rolle `Admin` |

## Fehler

Typische Fehler: `401` bei ungültigem, deaktiviertem oder abgelaufenem Token; `404` bei fremden oder fehlenden Ressourcen (bewusst keine `403`-Unterscheidung im Benutzerkontext); `429` bei Überschreitung des Rate-Limits; `503` bei global deaktiviertem MCP-Endpunkt; `400` bei Validierungsfehlern (`Err_Mcp_InvalidArguments`, `Err_Invalid_format`).

Werkzeug-Fehlercodes mit besonderer Semantik:

| Code | Bedeutung |
|------|-----------|
| `Err_Mcp_AuditFailed` | Der Aufruf-Protokolleintrag eines schreibenden Werkzeugs konnte nicht persistiert werden. Achtung: Der fachliche Effekt kann bereits angewendet sein — der Call-Audit läuft nach der Wirkung; der Fehler bedeutet „nicht auditiert", nicht zwingend „nicht angewendet". Eine Wiederholung des Aufrufs ohne Prüfung kann deshalb doppelte Wirkung erzeugen. |
| `Err_StatementDraft_CardRequiresParent` | `fm_statement_draft_book` (Buchung wie Commit) auf einem `CreditCard`-gebundenen Entwurf ohne Eltern-Split-Verknüpfung — Kreditkarten-Abrechnungen sind nur indirekt über die Split-Zuordnung einer Eltern-Auszugszeile buchbar. |
| `Err_ConcurrencyConflict` | Vorübergehender Konflikt mit einer gleichzeitig laufenden Buchung oder Datenbankänderung. Der betroffene Schreibvorgang wurde vollständig zurückgerollt; derselbe fachliche Auftrag darf nach kurzer Wartezeit erneut eingereicht beziehungsweise ausgeführt werden. Bei genehmigten Warteschlangen-Ausführungen trägt das Fehlerobjekt in `fm_task_status` ausdrücklich `retryable: true`. |
| `Err_ValidationFailed` | Domänenvertrag verletzt; die Meldung nennt den fachlichen Grund (u. a. verbotene Konto-Zuordnung eines nicht-`CreditCard`-Kontos auf einen Split-Kind-Entwurf über `assignAccount`). |

> **Wire-Detail:** Ein direkter fachlicher Werkzeugfehler bleibt ein MCP-Ergebnis mit `isError: true`; dort stehen der stabile Code und die Meldung, aber derzeit kein zusätzliches strukturiertes `retryable`-Feld. Das additive Flag `retryable: true` wird aktuell im Ausführungsergebnis der Genehmigungswarteschlange ausgegeben und ist über `fm_task_status` unter `untrusted_data.error` lesbar.
