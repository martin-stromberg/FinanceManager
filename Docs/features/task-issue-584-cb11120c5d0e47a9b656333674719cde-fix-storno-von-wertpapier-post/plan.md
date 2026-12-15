# Umsetzungsplan: fix: Storno von Wertpapier-Postings schlägt fehl (Cannot determine owner for posting)

## Übersicht

Der `PostingReversalService` wird so korrigiert, dass Postings ohne `AccountId` — insbesondere produktiv regelmäßig entstehende Security-, Contact- und SavingsPlan-Postings — storniert werden können, sofern ihre Buchungsgruppe ein Bank-Posting als Grundlage für den Reversal-StatementDraft enthält. Die Besitzerermittlung wird mehrstufig über die vorhandenen fachlichen Referenzen und erst danach über das Bank-Posting der `GroupId` aufgelöst; Validierungsfehler werden als `ReversalValidationDto` statt als Serverfehler zurückgegeben. Zusätzlich wird die dokumentierte HTTP-Statusabbildung wirksam: fehlende Berechtigung beim Stornieren liefert `403`, fachlich nicht stornierbare Fälle sauber `400` bzw. ein negatives Validierungsergebnis.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Ein einzelnes angefragtes `Posting` zusammen mit allen Postings derselben fachlichen Buchungsgruppe (`GroupId`). Das Storno bleibt all-or-nothing: entweder werden alle Gruppenmitglieder markiert und alle Gegenbuchungen angelegt oder keine. Ein Posting mit `GroupId == Guid.Empty` bildet eine einelementige Gruppe. |
| Auslösende Ereignisse | `POST /api/postings/{id}/reverse` direkt, über die Ribbon-Aktion `Reverse` der Posting-Karte oder über das MCP-Tool `fm_posting_reverse`; Vorabprüfung über `GET /api/postings/{id}/validate-reversal` bzw. die MCP-Enqueue-Validierung. |
| Erwartete Wirkung | Bei berechtigtem Besitzer wird die gesamte Buchungsgruppe transaktional umgekehrt, HTTP `200` zurückgegeben und der Reversal-StatementDraft auf Basis des Bank-Postings der Gruppe erzeugt. `validate-reversal` liefert auch für Postings ohne `AccountId` HTTP `200` mit einem regulären `ReversalValidationDto`. Fehlende Berechtigung beim Stornieren liefert HTTP `403`; nicht stornierbare Fälle liefern nachvollziehbare Validierungsfehler bzw. HTTP `400`/`409` gemäß bestehender Abbildung. |
| Umgang mit fehlenden Objekten | **Fehlendes Posting:** verwerfen/ablehnen — Validierung `IsValid=false`, Reverse weiterhin `400`. **Fehlende oder nicht auflösbare Zielentität einer direkten Referenz** (`Account`, `Security`, `Contact`, `SavingsPlan`): nicht erzeugen oder aktivieren; die nächste vorhandene Referenz wird geprüft. **Vorhandene Zielentität:** deren vorhandenes `OwnerUserId` wird wiederverwendet. **Fehlendes Bank-Posting in der `GroupId` bzw. `GroupId == Guid.Empty` ohne direktes Konto:** als letzter Owner-Fallback und als Draft-Grundlage nicht verfügbar; der Fall wird sauber als nicht stornierbar abgelehnt (Scope-Ausschluss 1, bestätigt). **Kein Owner ermittelbar:** kein Exception-Pfad, sondern Validierungsfehler und Ablehnung ohne Datenänderung. |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Buchungsgruppen ohne Bank-Posting mit `AccountId` sowie ungroupierte Postings ohne direktes Konto — insbesondere die ungroupierte SavingsPlan-Istmeldung (`SavingsPlanPostingSubType.ActualReport`) — werden in diesem Issue **nicht erfolgreich storniert**, sondern nur sauber und nachvollziehbar abgelehnt. | Die Anforderung erlaubt für die ungroupierte SavingsPlan-Istmeldung ausdrücklich „möglich **oder** sauber und nachvollziehbar abgelehnt". Ein Reversal-StatementDraft benötigt derzeit zwingend ein Konto, und `ReversalResultDto.StatementDraftId` ist nicht nullable. Erfolgreiches Stornieren ohne Bank-Posting wäre daher eine zusätzliche Fach- und Vertragsentscheidung, die über den Fehlerbereich hinausgeht. | bestätigt (2026-12-14 durch Anwender) |
| 2 | Keine Änderung des DTO-Vertrags: `ReversalResultDto.StatementDraftId` bleibt nicht nullable; es wird kein Ersatz-Sentinel wie `Guid.Empty` eingeführt. | Ein leerer oder nullbarer Draft-Verweis wäre eine API-/MCP-Vertragsänderung mit Folgen für Clients. Sie ist nur erforderlich, wenn Ausschluss 1 vom Anwender anders entschieden wird. | bestätigt (2026-12-14 durch Anwender) |
| 3 | Die parallele Storno-Implementierung für vorläufige Buchungen (`ReversePreliminaryPostingsAsync` in `StatementDraftService.Preliminary.cs`) bleibt unverändert. | Sie implementiert bewusst ein eigenes Verfahren (ZeroAmount + Marker) und ist nicht die im Fehlerbericht beschriebene Aufrufkette über `PostingReversalService`. | bestätigt (2026-12-14 durch Anwender) |
| 4 | Keine Datenmigration, kein Backfill und keine Reparatur historischer Postings/Drafts. | Der Fehler ist ein Laufzeitfehler in der Verarbeitung; das Datenmodell bleibt unverändert. Durch die bestehende Transaktion werden keine bekannten Teilstände erzeugt, die eine Reparatur erfordern. | bestätigt (2026-12-14 durch Anwender) |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Owner-Auflösung | Die Auflösung bleibt als Service-Layer-Logik im `PostingReversalService` und folgt einer mehrstufigen Kette über `AccountId`, `SecurityId`, `ContactId`, `SavingsPlanId` und zuletzt das Bank-Posting der `GroupId`. | Der Service besitzt bereits den `AppDbContext` und ist der einzige fehlerhafte Konsument. Ein neues Domain-Service-Interface oder eine Verlagerung in die Entität `Posting` wäre nicht erforderlich; `Posting` hat bewusst kein eigenes `OwnerUserId`. |
| Nicht auflösbare Owner | `CanReverseAsync` meldet eine nicht auflösbare Owner-Bestimmung als Validierungsfehler im `ReversalValidationDto`; die interne Hilfsmethode gibt `Guid?` zurück statt eine Ausnahme zu werfen. | Der Validierungsendpunkt ist für fachliche Prüfungen vorgesehen und muss für Nicht-Account-Postings ein reguläres DTO liefern. Exceptions bleiben technischen Fehlern bzw. dem Reverse-Ausführungspfad vorbehalten. |
| Berechtigungsstatus `403` | `ReversePostingAsync` wirft bei erkanntem Besitzkonflikt die bereits im Interface dokumentierte `UnauthorizedAccessException`, bevor Validierungsfehler pauschal als `InvalidOperationException` verpackt werden. | Der vorhandene `catch (UnauthorizedAccessException)` im `PostingsController` wird dadurch erstmals wirksam und bildet den Fall ohne Stringmatching oder API-Vertragsänderung korrekt auf `403` ab. |
| Draft-Grundlage | Der Reversal-StatementDraft wird nicht mehr zwingend aus dem angefragten Posting erzeugt, sondern aus dem Bank-Posting mit `AccountId` innerhalb derselben Buchungsgruppe. | Der Draft spiegelt die Kontobewegung zur Abstimmung. Security-, Contact- und SavingsPlan-Postings besitzen produktiv kein Konto; das Bank-Posting der Gruppe ist die einzige fachlich passende Kontobewegung. |
| Buchungsgruppe ohne Bank-Posting | Die Validierung lehnt solche Gruppen vor Transaktionsbeginn ab; `CreateReversalStatementDraftAsync` behält eine defensive Schutzprüfung für Datenänderungen während der Transaktion. | Damit entsteht kein Rollback mitten im Storno und kein inkonsistenter Teilstorno. Diese Entscheidung ist durch den bestätigten Scope-Ausschluss 1 final. |
| MCP-Fehlerklassifikation | `fm_posting_reverse` erhält keine eigene Owner-Logik; der Handler klassifiziert nur die nun tatsächlich mögliche `UnauthorizedAccessException` aus einer Racing-Änderung als `Err_TargetGone` und verwirft zuvor gestufte Audit-Daten. | Die eigentliche Korrektur liegt im gemeinsamen Servicepfad. Die MCP-Erweiterung ist nur die erforderliche Anpassung an den dokumentierten Exception-Vertrag, damit die Genehmigungsausführung keine unklassifizierte Ausnahme ausgibt. |

## Programmabläufe

### Mehrstufige Owner-Auflösung

1. `TryGetPostingOwnerUserIdAsync` prüft zunächst `Posting.AccountId`. Existiert das referenzierte `Account`, wird `Account.OwnerUserId` zurückgegeben.
2. Ist kein Owner gefunden, werden nacheinander `SecurityId` → `Security.OwnerUserId`, `ContactId` → `Contact.OwnerUserId` und `SavingsPlanId` → `SavingsPlan.OwnerUserId` geprüft. Fehlende Zielentitäten werden übersprungen; vorhandene archivierte/inaktive Entitäten liefern weiterhin ihren Besitzer, weil die Buchung historisch diesem Benutzer gehört.
3. Ist weiterhin kein Owner gefunden und `GroupId != Guid.Empty`, wird in derselben Gruppe ein `PostingKind.Bank` mit `AccountId` gesucht. Über dessen `Account.OwnerUserId` erfolgt der letzte Fallback.
4. Kann keine Stufe einen Owner liefern, gibt die Hilfsmethode `null` zurück. Die aufrufende Validierung entscheidet über die fachliche Ablehnung.

Beteiligte Klassen/Komponenten: `PostingReversalService`, `Posting`, `Account`, `Security`, `Contact`, `SavingsPlan`, `AppDbContext`

### Validierung über `GET /api/postings/{id}/validate-reversal`

1. `PostingsController.ValidateReversal` ruft unverändert `IPostingReversalService.CanReverseAsync` mit der serverseitig ermittelten `_current.UserId` auf.
2. `CanReverseAsync` lädt das Posting. Bei fehlendem Posting wird `ReversalValidationDto(false, …)` mit einer `not found`-Fehlermeldung zurückgegeben.
3. Die mehrstufige Owner-Auflösung wird ausgeführt. Liefert sie `null`, wird ein verständlicher Validierungsfehler zurückgegeben; es wird keine `InvalidOperationException` mehr geworfen.
4. Weicht der ermittelte Owner von der Benutzer-ID ab, wird `IsValid=false` mit einer Meldung zurückgegeben, die weiterhin den MCP-kompatiblen Textbestandteil `not authorized` enthält.
5. Die bestehenden fachlichen Prüfungen bleiben erhalten: bereits storniert, selbst ein Storno und teilstornierte Gruppe führen zu `IsValid=false`.
6. Die Gruppenmitglieder werden über `GetRelatedPostingsAsync` ergänzt. Anschließend wird geprüft, ob in der vollständigen Gruppe ein `PostingKind.Bank` mit `AccountId` als Reversal-Draft-Grundlage existiert. Fehlt es, wird `IsValid=false` mit einer verständlichen Begründung zurückgegeben.
7. Nur wenn alle Prüfungen erfolgreich sind, wird `ReversalValidationDto(true, [])` zurückgegeben. Der Endpunkt liefert damit für alle fachlichen Fälle HTTP `200` mit DTO statt `500`.

Beteiligte Klassen/Komponenten: `PostingsController`, `PostingReversalService`, `ReversalValidationDto`

### Storno über API, UI oder MCP

1. Die UI-Aktion `Reverse` in `PostingsCardViewModel` bzw. ein externer Client ruft `POST /api/postings/{id}/reverse`; der MCP-Pfad ruft nach Genehmigung denselben `IPostingReversalService`.
2. `ReversePostingAsync` ermittelt vor der fachlichen Ausführung den Owner über dieselbe mehrstufige Logik. Ein erkannter Besitzkonflikt führt zu `UnauthorizedAccessException`.
3. Anschließend wird die bestehende Validierung ausgeführt. Nicht berechtigte oder nicht stornierbare fachliche Zustände führen weiterhin zu `InvalidOperationException` mit den Validierungsmeldungen; Berechtigung bleibt davon ausgenommen, damit sie nicht als `400` endet.
4. In einer Transaktion (`IsolationLevel.ReadCommitted`) werden das angefragte Posting und alle Gruppenmitglieder erneut geladen und die bestehenden All-or-nothing-Prüfungen wiederholt.
5. Für jedes Gruppenmitglied erzeugt `CreateReversalPosting` eine Gegenbuchung mit negiertem `Amount`, negierter `Quantity`, denselben fachlichen Referenzen und neu gemeinsamer `GroupId`. `accountId: null` bleibt bei Nicht-Bank-Postings bewusst erhalten.
6. `CreateReversalStatementDraftAsync` wählt das Bank-Posting mit `AccountId` aus der Originalgruppe als Draft-Grundlage. Der Draft spiegelt Betrag, Datum, Betreff, Empfänger und Beschreibung dieses Bank-Postings; Contact-, SavingsPlan- und Security-Zuordnungen inklusive Fee/Tax-Summen werden weiterhin aus allen Originalpostings abgeleitet.
7. Alle Originalpostings werden mit `SetReversedBy` markiert, alle Reversal-Postings mit `SetReversalFor` verbunden, Aggregate über `IPostingAggregateService.UpsertForPostingAsync` aktualisiert und die Transaktion committet.
8. Bei Security-Postings wird der Portfolio-Analyse-Cache nach erfolgreichem Commit invalidiert. Das Ergebnis enthält die IDs der stornierten Originalpostings, der erzeugten Gegenbuchungen und des Reversal-StatementDrafts.
9. Der Controller bildet das Ergebnis als `200` ab; `UnauthorizedAccessException` als `403`; „already reversed“ als `409`; übrige fachliche `InvalidOperationException` als `400`. Die UI zeigt bei Fehlern den bestehenden `SetError`-Text und navigiert bei Erfolg zum ersten Reversal-Posting.

Beteiligte Klassen/Komponenten: `PostingsController`, `PostingReversalService`, `PostingsCardViewModel`, `FmPostingReverseHandler`, `Posting`, `StatementDraft`, `IPostingAggregateService`, `IPortfolioAnalysisReportCacheService`

### MCP-Genehmigungsablauf `fm_posting_reverse`

1. Bei der Erstellung der MCP-Anfrage ruft `FmPostingReverseHandler.ValidateRequestAsync` `CanReverseAsync` auf. Kontolose, aber stornierbare Postings bestehen diese Vorprüfung jetzt statt mit einer unklassifizierten Exception zu scheitern.
2. Der Auftrag befindet sich anschließend im Zustand „pending“ der persistenten Approval-Queue. Der Übergang erfolgt durch die Benutzerentscheidung in der Approval-UI; die Ausführung wird über den bestehenden Queue-/Dispatcher-Mechanismus wieder aufgenommen. Der Client erfährt Zwischen- und Endzustand über `fm_task_status`.
3. Bei `ApprovedExecution` prüft `InvokeAsync` erneut `CanReverseAsync`, um geänderte Zustände seit der Genehmigung abzufangen.
4. Erst danach wird `ReversePostingAsync` ausgeführt. Tritt trotz Vorprüfung eine `UnauthorizedAccessException` auf (z. B. geänderte oder inkonsistente Besitzdaten), wird die gestufte Audit-Änderung verworfen und der Fehler als `Err_TargetGone` klassifiziert.

Beteiligte Klassen/Komponenten: `FmPostingReverseHandler`, `IPostingReversalService`, `IMcpAuditWriter`, Approval-Queue, `fm_task_status`

## Neue Klassen

Keine.

## Änderungen an bestehenden Klassen

### `PostingReversalService` (Klasse)

- **Neue Methoden:** `TryGetPostingOwnerUserIdAsync` — private mehrstufige Owner-Auflösung; Parameter `Posting`, `CancellationToken`; Rückgabewert `Task<Guid?>`. Ersetzt die bisherige ausschließlich kontenbasierte private Logik.
- **Neue Methoden:** `ResolveReversalStatementDraftSource` — private Ermittlung des Bank-Postings mit `AccountId` innerhalb der vollständigen Originalgruppe; Rückgabewert `Posting?`.
- **Geänderte Methoden:** `GetPostingOwnerUserIdAsync` — entfällt als werfende Methode bzw. wird durch `TryGetPostingOwnerUserIdAsync` ersetzt. Fehlende Referenzen erzeugen keine Exception mehr.
- **Geänderte Methoden:** `CanReverseAsync` — wandelt fehlende Owner-Auflösung in einen Validierungsfehler um und prüft zusätzlich das Vorhandensein einer Reversal-Draft-Grundlage in der Gruppe.
- **Geänderte Methoden:** `ReversePostingAsync` — wirft bei erkanntem Besitzkonflikt `UnauthorizedAccessException`; übergibt bzw. nutzt für die Draft-Erzeugung nicht mehr blind das angefragte Posting, sondern die ermittelte Bank-Posting-Grundlage.
- **Geänderte Methoden:** `CreateReversalStatementDraftAsync` — verwendet das Bank-Posting der Gruppe für `SetDetectedAccount`, Betrag, Datum, Betreff, Empfänger und Beschreibung. Die Ableitung von Contact, SavingsPlan und Security inklusive Fee/Tax bleibt gruppenbasiert unverändert. Die defensive Exception bleibt als invariante Schutzprüfung erhalten, sollte aber durch die Vorabvalidierung im Normalfall nicht mehr erreicht werden.
- **Neue Eigenschaften:** keine.
- **Neue Events / Event-Handler:** keine.

### `IPostingReversalService` (Interface)

- **Geänderte Methoden:** keine Signaturänderung.
- **Dokumentation:** Die XML-Dokumentation von `CanReverseAsync` wird präzisiert, dass fachlich nicht auflösbare Owner oder fehlende Draft-Grundlagen als `ReversalValidationDto(false, …)` und nicht als Ausnahme gemeldet werden. `ReversePostingAsync` bleibt dokumentiert mit `UnauthorizedAccessException` bei Nicht-Besitz; diese Dokumentation wird durch den Fix erstmals eingehalten.

### `FmPostingReverseHandler` (Klasse)

- **Geänderte Methoden:** `InvokeAsync` — ergänzt die Behandlung von `UnauthorizedAccessException` aus `ReversePostingAsync`: gestufte Audit-Daten werden verworfen, der Fehler wird als `Err_TargetGone` klassifiziert.
- **Unverändert:** Keine eigene Owner-Auflösung, keine Schemaänderung des MCP-Tools, keine Änderung der Genehmigungspflicht oder der Scope-Zuordnung `(Postings, Delete)`.

### `PostingsController` (Klasse)

- **Geänderte Methoden:** voraussichtlich keine fachliche Codeänderung erforderlich. Die vorhandenen `catch`-Zweige für `UnauthorizedAccessException` → `403`, bereits stornierte Buchungen → `409` und übrige fachliche Fehler → `400` werden durch die korrigierte Service-Exception wirksam. `ValidateReversal` bleibt ohne pauschalen `catch`, weil `CanReverseAsync` fachliche Fälle nicht mehr als Ausnahme meldet; unerwartete technische Fehler sollen weiterhin als Serverfehler sichtbar bleiben.
- **Dokumentation:** Falls die Implementierung Abweichungen im Kommentar feststellt, wird die XML-Dokumentation der beiden Endpunkte nur redaktionell an das tatsächliche Verhalten angeglichen.

## Datenbankmigrationen

Keine.

## Validierungsregeln

| Feld / Objekt | Regel | Fehlerfall |
|---------------|-------|------------|
| `postingId` (Route/Tool-Argument) | Muss syntaktisch eine GUID sein; diese Prüfung bleibt bei Routing bzw. MCP-Argumentvalidierung. | Ungültige Syntax wird bereits vor dem Service abgelehnt; keine neue semantische Einschränkung an der Schnittstelle. |
| `Posting` | Muss existieren. | `CanReverseAsync`: `IsValid=false` mit `not found`; `ReversePostingAsync`: fachliche `InvalidOperationException` → HTTP `400`. |
| Owner-Auflösung | Mindestens eine Owner-Quelle muss über `Account`, `Security`, `Contact`, `SavingsPlan` oder das Bank-Posting der Gruppe gefunden werden. | `CanReverseAsync` liefert `IsValid=false` statt Exception; Reverse wird mit HTTP `400` abgelehnt, ohne Datenänderung. |
| Berechtigung | Ermittelter `OwnerUserId` muss der serverseitig ermittelten Benutzer-ID entsprechen. | `validate-reversal`: `IsValid=false` mit `not authorized`; `reverse`: `UnauthorizedAccessException` → HTTP `403`. |
| Storno-Zustand | Bereits stornierte Postings, Reversal-Postings und teilstornierte Gruppen bleiben unzulässig. | Bestehende Meldungen und Statusabbildung bleiben erhalten (`409` bei bereits storniertem Ziel, sonst `400`). |
| Reversal-Draft-Grundlage | In der Originalgruppe muss ein `PostingKind.Bank` mit `AccountId` existieren. | `CanReverseAsync`: `IsValid=false` mit verständlicher Begründung; `reverse`: HTTP `400`; keine Transaktion mit Teilstorno. |
| Gruppenzugehörigkeit | `GroupId == Guid.Empty` bedeutet eine einelementige Gruppe und nicht „alle ungroupierten Postings“. | Bestehende Schutzlogik bleibt unverändert; keine neue Einschränkung. |

## Konfigurationsänderungen

Keine.

## Seiteneffekte und Risiken

- **Bestehende Tests mit falschem Produktionsshape:** Mehrere `PostingReversalServiceTests` erzeugen Security-/Contact-/SavingsPlan-Postings mit `AccountId`, obwohl der Produktivcode diese Postings ohne `AccountId` anlegt. Diese Tests müssen auf produktionsnahe Shapes umgestellt werden; dadurch können bisher maskierte Folgefehler sichtbar werden.
- **Alte Fehlererwartungen:** `CanReverseAsync_ShouldThrow_WhenPostingHasNoAccount` zementiert das zu behebende Fehlverhalten und muss ersetzt werden. `ReversePosting_ShouldReturn400_WhenUserIsNotOwner` zementiert das falsche Statusmapping und muss auf `403` umgestellt werden.
- **MCP-Stringklassifikation:** `FmPostingReverseHandler.ThrowClassified` klassifiziert Fehler über Textbestandteile (`not found`, `not authorized`, `already` + `revers`). Diese Bestandteile müssen in den jeweiligen Validierungsmeldungen erhalten bleiben.
- **Mehrfachreferenzen:** Ein Posting kann theoretisch mehrere Referenzen tragen. Bei fachlich konsistenten Daten gehören alle referenzierten Entitäten demselben Benutzer; die geplante Reihenfolge ist daher nur für fehlende Zielentitäten relevant. Abweichende, inkonsistente Daten können zu einer Ablehnung führen — das ist sicherheitsseitig erwünscht, wird aber nicht durch eine Datenmigration bereinigt.
- **Transaktionstests:** Die Unit-Tests verwenden EF Core InMemory und ignoriert Transaktionen. Dadurch ist der echte Rollback-/Commit-Pfad dort nur eingeschränkt bewiesen; API-Integrationstests müssen den vollständigen HTTP-/Persistenzpfad abdecken.
- **Buchungsgruppen ohne Bank-Posting:** Sie werden nicht mehr mitten in der Transaktion mit Exception abbrechen, sondern vorher sauber abgelehnt. Diese Festlegung ist durch den bestätigten Scope-Ausschluss 1 verbindlich.
- **Portfolio-Cache:** Die Cache-Invalidierung erfolgt weiterhin für den ausführenden Benutzer. Da nur der Owner erfolgreich stornieren kann, entspricht das dem Besitzer; bei inkonsistenten Daten bleibt die Ablehnung die Schutzgrenze.
- **Drittanbieter-/Projektabhängigkeiten:** Keine neuen Pakete, keine Versionsänderungen, keine Lizenzrisiken.
- **Backup-Vollständigkeit:** Es werden keine persistierten Felder oder Entitäten hinzugefügt; Backup-DTOs und Importpfade bleiben unverändert.

## Umsetzungsreihenfolge

1. **Produktionsnahe Testdaten-Helfer und reproduzierenden Regressionstest erstellen; Rot-Nachweis erbringen**
   - Voraussetzungen: Vorhandene xUnit-Infrastruktur, EF-Core-InMemory-`AppDbContext`, `Posting`-Konstruktor, bestehende `PostingReversalServiceTests`; keine neuen Pakete.
   - Beschreibung: In `PostingReversalServiceTests` Hilfsmethoden für `Security`, `Contact`, `SavingsPlan` sowie eine Bank-/Security-Gruppe ergänzen. Den Regressionstest `ReversePostingAsync_SecurityPostingWithoutAccountInBankGroup_DoesNotFailWithCannotDetermineOwner` schreiben und vor jeder Produktivcodeänderung ausführen. Er muss mit dem aktuellen Fehler (`Cannot determine owner …` bzw. nach einem Teilfix an der Draft-Stelle) fehlschlagen.

2. **Mehrstufige Owner-Auflösung implementieren**
   - Voraussetzungen: Schritt 1 ist rot nachgewiesen; `AppDbContext` enthält bereits `Accounts`, `Securities`, `Contacts`, `SavingsPlans`, `Postings`.
   - Beschreibung: `TryGetPostingOwnerUserIdAsync` gemäß Ablauf implementieren und die bisherige werfende Owner-Logik ersetzen. `CanReverseAsync` liefert bei fehlender Auflösung ein Validierungs-DTO. Den alten Test `CanReverseAsync_ShouldThrow_WhenPostingHasNoAccount` durch einen negativen DTO-Test ersetzen.

3. **Validierung der Draft-Grundlage vor Transaktionsbeginn implementieren**
   - Voraussetzungen: Schritt 2; vorhandene Gruppenauflösung `GetRelatedPostingsAsync`; keine Datenbankmigration.
   - Beschreibung: `ResolveReversalStatementDraftSource` einführen und in `CanReverseAsync` prüfen. Gruppen ohne Bank-Posting mit `AccountId` werden mit verständlichem Validierungsfehler abgelehnt.

4. **Reversal-StatementDraft auf das Bank-Posting der Gruppe umstellen**
   - Voraussetzungen: Schritt 3; bestehende Draft-API (`StatementDraft`, `SetDetectedAccount`, `AddEntry`) unverändert vorhanden.
   - Beschreibung: `CreateReversalStatementDraftAsync` auf die Bank-Posting-Grundlage umstellen und `ReversePostingAsync` entsprechend anpassen. Der Regressionstest aus Schritt 1 muss nun grün werden; vorherige Teilzustände dürfen nicht als abgeschlossen gelten.

5. **Berechtigungsausnahme und HTTP-Statusmapping wirksam machen**
   - Voraussetzungen: Schritt 2; vorhandener `catch (UnauthorizedAccessException)` in `PostingsController.ReversePosting`.
   - Beschreibung: `ReversePostingAsync` wirft bei Besitzkonflikt `UnauthorizedAccessException`. XML-Dokumentation bei `IPostingReversalService` präzisieren. Den bestehenden Integrationstest auf `403` umstellen.

6. **MCP-Ausführung an den dokumentierten Exception-Vertrag anpassen**
   - Voraussetzungen: Schritt 5; vorhandene MCP-Testinfrastruktur und `McpWriteAudit.DiscardStaged`.
   - Beschreibung: `FmPostingReverseHandler.InvokeAsync` behandelt `UnauthorizedAccessException` klassifiziert und verwirft gestufte Audit-Daten. Keine Schema- oder Toolvertragsänderung.

7. **Bestehende Unit-Tests auf produktionsnahe Posting-Shapes umstellen und fehlende Servicefälle ergänzen**
   - Voraussetzungen: Schritte 1–4; Test-Hilfsmethoden aus Schritt 1.
   - Beschreibung: Contact-, SavingsPlan- und Security-Postings in den betroffenen `PostingReversalServiceTests` mit `accountId: null` anlegen. Tests für Owner-Fallback über das Bank-Posting, Contact-/SavingsPlan-Storno, ungroupierte SavingsPlan-Ablehnung und Portfolio-Cache beim direkten Security-Storno ergänzen bzw. bestehende Tests schärfen.

8. **HTTP-Integrationstests für API und `validate-reversal` ergänzen/anpassen**
   - Voraussetzungen: Schritte 2–5; `TestWebApplicationFactory`; bestehender Statement-Import-Hilfsfluss in `ApiClientPostingsReversalTests`; API-Endpunkte für Securities und StatementDraft-Security-Zuordnung.
   - Beschreibung: Hilfsfluss `BookSecurityPostingViaStatementAsync` ergänzen, der über den echten Import eine Bank-/Security-Gruppe erzeugt. Tests für erfolgreiches Security-Storno, erfolgreiches `validate-reversal` ohne `500` und `403` bei Fremdbenutzer implementieren bzw. anpassen.

9. **MCP-Handler-Tests ergänzen**
   - Voraussetzungen: Schritte 5–6; vorhandene `McpFinalToolsAndDelegatesTests`-Hilfen für `McpToolCallContext` und Audit-Mocks.
   - Beschreibung: Einen Handler-Test mit realem `PostingReversalService` und produktionsnaher Security-Gruppe sowie einen Race-/Fehlerklassifikationstest für `UnauthorizedAccessException` ergänzen.

10. **Reale MCP-End-to-End-Abnahme über Protokollaufrufe erstellen**
    - Voraussetzungen: Schritte 2–6 und 9; vorhandene Protokoll-Testinfrastruktur `McpIntegrationTestBase` (`FinanceManager.Tests.Integration`) mit echtem `tools/call`-JSON-RPC-Roundtrip gegen den `/mcp`-Endpunkt, PAT-Ausstellung über `POST /api/mcp-accesses` mit `McpApprovalMode.PerAction`, Genehmigungsendpunkt `POST /api/ai-action-requests/{id}/approve` und Meta-Tool `fm_task_status`; keine neuen Pakete.
    - Beschreibung: Neue Integrationstestklasse `McpPostingReverseEndToEndTests` anlegen. Produktionsnahe Domain-Daten seeden (Security-Posting mit `accountId: null` und vorzeichenbehaftetem Betrag, gruppiertes Bank-Posting mit `AccountId`, Fee-/Tax-Postings ohne `AccountId` in gemeinsamer `GroupId`, owner-tragende `Security`). Über echte Protokollaufrufe den vollständigen Ablauf abnehmen: `tools/call fm_posting_reverse` → Enqueue-Vorprüfung besteht und Auftrag ist persistent `pending`; Genehmigung über den Approval-Endpunkt; Wiederaufnahme und Ausführung über den Queue-/Dispatcher-Mechanismus; Statusverfolgung über `tools/call fm_task_status` bis zum Endzustand; finale persistente Gruppenumkehr direkt am `AppDbContext` verifizieren.

11. **E2E-Nachweis des UI-Stornos erstellen**
    - Voraussetzungen: Schritte 2–5; Playwright-Infrastruktur (`PlaywrightWebAppFixture`, `TestUserSeeder`, `BrowserApiHelper`, SQLite-`AppDbContext`-Seeding); keine neuen npm-/NuGet-Pakete.
    - Beschreibung: Neue Playwright-Testklasse für Posting-Reversal anlegen. Eine Security-/Bank-Gruppe produktionsnah seeden, über die Karten-UI `Reverse` auslösen und Browser-Navigation sowie persistierte Storno-Wirkung prüfen. Zusätzlich den sichtbaren Fehlerfall einer ungroupierten SavingsPlan-Istmeldung prüfen (Scope-Ausschluss 1 ist bestätigt).

12. **Gesamte relevante Testsuites ausführen und Ergebnisse dokumentieren**
    - Voraussetzungen: Schritte 1–11; Baseline aus `inventory/tests.md` ist bekannt.
    - Beschreibung: Mindestens `FinanceManager.Tests` und `FinanceManager.Tests.Integration` vollständig ausführen; anschließend die E2E-Suite bzw. mindestens die neue E2E-Klasse plus die projektübliche Gesamtprüfung nach Prozessvorgabe. Die fünf bereits bekannten, fachlich unrelated E2E-Baseline-Fehler sind beim Vergleich zu berücksichtigen.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `ReversePostingAsync_SecurityPostingWithoutAccountInBankGroup_DoesNotFailWithCannotDetermineOwner` | `PostingReversalServiceTests` | **Reproduzierender Regressionstest gemäß `/fix-with-test` und vor dem Fix zunächst rot:** Security-Posting mit `accountId: null`, vorhandener `Security` desselben Owners und Bank-Posting in derselben `GroupId`; Aufruf erfolgt direkt auf dem Security-Posting. Erwartet erfolgreiche Gruppenumkehr, negative Gegenbuchungen und Reversal-Draft auf dem Konto des Bank-Postings. |
| `CreateSecurity`, `CreateContact`, `CreateSavingsPlan` | `PostingReversalServiceTests` | Stellen owner-tragende Zielentitäten für produktionsnahe Posting-Shapes bereit. |
| `CreateSecurityGroupWithoutAccountOnSecurityPostings` | `PostingReversalServiceTests` | Erzeugt Bank-Posting mit Konto plus Security-/Fee-/Tax-Postings ohne `AccountId` in gemeinsamer `GroupId`. |
| `CanReverseAsync_SecurityPostingWithoutAccountInBankGroup_ReturnsValid` | `PostingReversalServiceTests` | `validate`-Pfad liefert für den produktionsnahen Security-Shape `IsValid=true` statt Exception. |
| `ReversePostingAsync_ContactPostingWithoutAccountInBankGroup_ReversesGroup` | `PostingReversalServiceTests` | Owner-Auflösung über `Contact.OwnerUserId` und erfolgreiche Gruppenumkehr beim direkten Contact-Storno. |
| `ReversePostingAsync_SavingsPlanPostingWithoutAccountInBankGroup_ReversesGroup` | `PostingReversalServiceTests` | Owner-Auflösung über `SavingsPlan.OwnerUserId` und erfolgreiche Gruppenumkehr beim direkten SavingsPlan-Storno. |
| `ReversePostingAsync_OwnerFallsBackToGroupBankPosting_WhenDirectEntityIsMissing` | `PostingReversalServiceTests` | Fehlende direkte Zielentität führt nicht automatisch zur Ablehnung, wenn das Bank-Posting derselben `GroupId` den Owner eindeutig liefert. |
| `CanReverseAsync_PostingWithoutResolvableOwner_ReturnsInvalidInsteadOfThrowing` | `PostingReversalServiceTests` | Ersetzt den alten L17-Fehlererwartungstest: keine Exception, sondern `IsValid=false` mit verständlicher Owner-Fehlermeldung. |
| `CanReverseAsync_UngroupedSavingsPlanActualReportWithoutBankPosting_ReturnsInvalid` | `PostingReversalServiceTests` | Ungroupierte Istmeldung mit `SavingsPlanId` ist zwar owner-auflösbar, aber nach Scope-Annahme wegen fehlender Draft-Grundlage nicht stornierbar. |
| `ReversePostingAsync_UngroupedSavingsPlanActualReportWithoutBankPosting_DoesNotCreatePartialReversal` | `PostingReversalServiceTests` | Reverse lehnt sauber ab; Original bleibt unverändert, kein Reversal-Posting und kein Draft entstehen. |
| `ReversePostingAsync_UserIsNotOwner_ThrowsUnauthorizedAccessException` | `PostingReversalServiceTests` | Besitzkonflikt wird als dokumentierte `UnauthorizedAccessException` statt pauschaler `InvalidOperationException` ausgelöst. |
| `ReversePostingAsync_StatementDraftMirrorsGroupBankPosting_WhenSecurityPostingWasRequested` | `PostingReversalServiceTests` | Draft nutzt Konto, Betrag, Betreff und Datum des Bank-Postings, nicht die Werte des angefragten kontolosen Security-Postings; Security-Zuordnung und Fee/Tax bleiben gruppenbasiert erhalten. |
| `ReversePostingAsync_DirectSecurityPostingInvalidatesPortfolioCache` | `PostingReversalServiceTests` | Bei direktem Storno eines kontolosen Security-Postings wird der Portfolio-Cache nach Erfolg invalidiert. |
| `Reverse_ApprovedExecution_SecurityPostingWithoutAccount_Reverses` | `McpFinalToolsAndDelegatesTests` oder neue MCP-Testklasse | MCP-Handler mit realem `PostingReversalService`: genehmigte Ausführung eines produktionsnahen Security-Stornos liefert `applied=true` und erzeugt die Gegenbuchungen. |
| `Reverse_UnauthorizedDuringExecution_DiscardsStagedAuditAndThrowsTargetGone` | `McpFinalToolsAndDelegatesTests` | Die neu mögliche `UnauthorizedAccessException` wird klassifiziert und gestufte Audit-Daten werden verworfen. |
| `BookSecurityPostingViaStatementAsync` | `ApiClientPostingsReversalTests` | Integrationstest-Hilfsfluss über echten Statement-Upload, Security-Zuordnung und Buchung; liefert Bank-/Security-Gruppe im Produktionsshape. |
| `ReversePosting_SecurityPostingWithoutAccountInBankGroup_Returns200` | `ApiClientPostingsReversalTests` | Voller HTTP-Pfad: `POST /api/postings/{securityPostingId}/reverse` liefert `200`; beide Gruppenmitglieder sind storniert und Gegenbuchungen vorhanden. |
| `ValidateReversal_SecurityPostingWithoutAccountInBankGroup_Returns200WithDto` | `ApiClientPostingsReversalTests` | `GET /validate-reversal` liefert für kontoloses Security-Posting HTTP `200` mit `ReversalValidationDto` statt `500`. |
| `ValidateReversal_SecurityPostingWithoutAccountForForeignUser_ReturnsInvalidDto` | `ApiClientPostingsReversalTests` | Validierung eines fremden kontolosen Postings bleibt ein reguläres DTO mit `IsValid=false`, ohne Owner-Exception oder Serverfehler. |
| `SeedSecurityReversalGroupAsync` | `McpPostingReverseEndToEndTests` | Produktionsnaher Seed-Helfer am `AppDbContext` der Test-WebApplicationFactory: owner-tragende `Security`, Bank-Posting mit `AccountId` sowie Security-/Fee-/Tax-Postings mit `accountId: null` in gemeinsamer `GroupId`; Beträge vorzeichenbehaftet und Fee/Tax-Anteile wie im produktiven Buchungs-Shape. |
| `FmPostingReverse_ToolsCall_SecurityPostingWithoutAccount_CompletesApprovalAndReversesGroup` | `McpPostingReverseEndToEndTests` | **Verbindliche reale MCP-End-to-End-Abnahme über echte Protokollaufrufe:** PAT mit `McpApprovalMode.PerAction` ausstellen; `tools/call fm_posting_reverse` gegen `/mcp` liefert eine Task-Referenz statt Fehler (Enqueue-Vorprüfung besteht); der Auftrag ist persistent im Zustand `pending`; Genehmigung über `POST /api/ai-action-requests/{id}/approve`; Wiederaufnahme über den Queue-/Dispatcher-Mechanismus; `tools/call fm_task_status` meldet nach Ausführung den erfolgreichen Endzustand mit `applied=true`; abschließend direkte Persistenzprüfung am `AppDbContext`: alle Gruppenmitglieder storniert, negative Gegenbuchungen mit gemeinsamer neuer `GroupId`, Reversal-StatementDraft auf dem Konto des Bank-Postings. |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `CanReverseAsync_ShouldThrow_WhenPostingHasNoAccount` (`PostingReversalServiceTests`) | Erwartet das zu behebende Fehlverhalten; wird durch `CanReverseAsync_PostingWithoutResolvableOwner_ReturnsInvalidInsteadOfThrowing` ersetzt. |
| `ReversePostingAsync_ShouldThrow_WhenUserIsNotOwner` (`PostingReversalServiceTests`) | Muss künftig `UnauthorizedAccessException` statt nur `InvalidOperationException` assertieren. |
| `ReversePostingAsync_StatementDraftEntry_ShouldAssignContact_FromContactPosting` | Contact-Posting wird produktionsnah mit `accountId: null` angelegt. |
| `PostingReversal_DerivedContact_IsAutomatic` | Contact-Posting wird produktionsnah mit `accountId: null` angelegt. |
| `ReversePostingAsync_StatementDraftEntry_ShouldAssignSavingsPlan_FromSavingsPlanPosting` | SavingsPlan-Posting wird produktionsnah mit `accountId: null` angelegt. |
| `ReversePostingAsync_StatementDraftEntry_ShouldAssignSecurity_WithFeesAndTaxes` | Security-/Fee-/Tax-Postings werden produktionsnah mit `accountId: null` angelegt; zusätzlich wird direkt auf dem Security-Posting statt nur auf dem Bank-Posting geprüft. |
| `ReversePostingAsync_ShouldInvalidatePortfolioCache_WhenReversalIncludesSecurityPosting` | Security-Posting wird produktionsnah ohne `AccountId` angelegt; idealerweise erfolgt der Aufruf direkt auf diesem Posting. |
| `ReversePostingAsync_ShouldNotThrow_WhenPortfolioCacheServiceIsNull` | Gleiche produktionsnahe Shape-Anpassung. |
| `ReversePosting_ShouldReturn400_WhenUserIsNotOwner` (`ApiClientPostingsReversalTests`) | Wird zu `ReversePosting_ShouldReturn403_WhenUserIsNotOwner` umbenannt und assertiert HTTP `403`; der Kommentar zur bekannten Diskrepanz entfällt. |

### E2E-Tests (primärer Funktionsnachweis)

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | Happy Path: Angemeldeter Besitzer öffnet die Karte eines kontolosen Security-Postings, klickt die Ribbon-Aktion `Reverse`, wird zum Storno-Posting geführt; anschließend sind Originalgruppe und Gegenbuchungen persistiert. | `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs` / `ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates` | Storno eines Security-Postings mit Bank-Posting in derselben `GroupId` ist vom Nutzer ausgelöst erfolgreich. | Nur dieser Test beweist den vollständigen Browserpfad: Blazor-Karte lädt das kontolose Posting, Ribbon löst die echte Aktion aus, API verarbeitet sie und die UI navigiert auf die Wirkung. Unit-/Integrationstests decken Browser-Interaktion und Navigationsergebnis nicht ab. |
| Pflicht | Fehlerfall: Besitzer öffnet eine ungroupierte SavingsPlan-Istmeldung ohne Bank-Posting und klickt `Reverse`; die UI bleibt auf der Karte, zeigt eine verständliche Fehlermeldung und es entsteht keine Gegenbuchung. | `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs` / `ReverseUngroupedSavingsPlanActualReport_ShowsValidationErrorWithoutPartialReversal` | Fehlende Draft-Grundlage wird für den Anwender nachvollziehbar abgelehnt statt technisch zu scheitern oder wirkungslos zu bleiben. | Die Blockade ist über die sichtbare Benutzeraktion auslösbar; der Test beweist, dass die UI den API-Fehler verständlich anzeigt und nicht fälschlich navigiert. |

Geometrische Assertions sind nicht erforderlich, weil weder Dialog, Overlay noch Panel geändert oder neu eingeführt wird.

Der externe MCP-Benutzerfluss `fm_posting_reverse` (Enqueue-Vorprüfung, persistenter `pending`-Zustand, Genehmigung/Wiederaufnahme, Statusverfolgung über `fm_task_status`, finale Gruppenumkehr) ist kein Browserfluss; sein End-to-End-Nachweis ist der verbindlich eingeplante reale Protokolltest `FmPostingReverse_ToolsCall_SecurityPostingWithoutAccount_CompletesApprovalAndReversesGroup` über echte `tools/call`-JSON-RPC-Aufrufe gegen den `/mcp`-Endpunkt der Test-WebApplicationFactory mit produktionsnah geseedeten Domain-Daten (siehe Abschnitt „Neue Tests“ und Umsetzungsschritt 10). Ein zusätzlicher Playwright-Test wäre für diesen werkzeugbasierten Fluss ohne Browserinteraktion nicht aussagekräftiger.

Welche bestehenden E2E-Tests müssen angepasst werden?

Keine.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path API: Security-Posting ohne `AccountId` wird vollständig storniert | externer `POST /api/postings/{securityPostingId}/reverse` eines authentifizierten Besitzers | Security-, Fee-/Tax-Postings ohne `AccountId` und ein Bank-Posting mit `AccountId` existieren in derselben `GroupId`; alle Entitäten gehören dem Aufrufer; nichts ist storniert | API ruft Service; Owner wird über `Security` bzw. nötigenfalls Bank-Fallback ermittelt; Validierung und Transaktion laufen; Gegenbuchungen und Reversal-Draft werden erzeugt | HTTP `200` mit allen Original- und Reversal-IDs; jedes Original ist storniert; Reversal-Postings besitzen negative Beträge und eine gemeinsame neue `GroupId`; Draft basiert auf dem Bank-Konto | Regressionstest, Service-Unit-Tests und `ReversePosting_SecurityPostingWithoutAccountInBankGroup_Returns200` |
| 2 | Happy Path UI: Anwender storniert dasselbe Security-Posting über die Karte | Klick auf Ribbon-Aktion `Reverse` auf `card/postings/{id}` | Wie Szenario 1; Benutzer ist im Browser angemeldet; die Karte kann das Security-Posting anzeigen | UI ruft `Postings_ReverseAsync`; bei Erfolg navigiert die Karte zum ersten erzeugten Reversal-Posting | Browser landet auf der Storno-Posting-Karte; keine Fehlermeldung; persistierte Gruppe ist vollständig umgekehrt | E2E-Test `ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates` |
| 3 | `validate-reversal` für kontoloses Security-Posting | externer `GET /api/postings/{securityPostingId}/validate-reversal` des Besitzers | Wie Szenario 1 | Endpunkt ruft `CanReverseAsync`; Owner und Draft-Grundlage werden gefunden | HTTP `200` mit `IsValid=true` und leerer Fehlerliste; kein `500` | `ValidateReversal_SecurityPostingWithoutAccountInBankGroup_Returns200WithDto` |
| 4 | Fremdbenutzer darf nicht stornieren | authentifizierter `POST /api/postings/{id}/reverse` durch Benutzer B | Posting/Buchungsgruppe gehört Benutzer A; Benutzer B ist authentifiziert, aber nicht Owner | Owner wird korrekt als A ermittelt; Service wirft `UnauthorizedAccessException`; Controller mappt auf `403` | HTTP `403`; keine Gegenbuchung, keine Markierung und kein Draft entstehen | angepasster Integrationstest `ReversePosting_ShouldReturn403_WhenUserIsNotOwner` plus Service-Test |
| 5 | `validate-reversal` für fremdes kontoloses Posting | authentifizierter `GET /validate-reversal` durch Benutzer B | Wie Szenario 4 | Owner A wird aufgelöst und mit B verglichen | HTTP `200` mit `IsValid=false` und `not authorized`-Fehlermeldung; kein `500` und keine Owner-Fehlinformation | `ValidateReversal_SecurityPostingWithoutAccountForForeignUser_ReturnsInvalidDto` |
| 6 | Owner-Fallback über Buchungsgruppe | `POST /reverse` oder Service-Aufruf des Besitzers | Angefragtes Posting besitzt eine direkte Referenz-ID, deren Zielentität nicht mehr existiert; es hat keine `AccountId`; ein Bank-Posting derselben `GroupId` mit vorhandenem Owner-Konto existiert | Direkte Referenzen werden erfolglos geprüft; letzter Fallback findet das Bank-Posting; Storno läuft anschließend wie Szenario 1 | Erfolgreiche Gruppenumkehr statt `Cannot determine owner` | `ReversePostingAsync_OwnerFallsBackToGroupBankPosting_WhenDirectEntityIsMissing` |
| 7 | Kein Owner ermittelbar | `GET /validate-reversal` oder `POST /reverse` | Posting existiert, aber alle referenzierten Zielentitäten fehlen und es gibt kein Bank-Posting in der `GroupId` | Owner-Auflösung endet mit `null`; Validierung meldet den fachlichen Fehler | `validate-reversal`: HTTP `200` mit `IsValid=false`; `reverse`: HTTP `400`; kein Serverfehler und keine Datenänderung | `CanReverseAsync_PostingWithoutResolvableOwner_ReturnsInvalidInsteadOfThrowing` plus API-Statusprüfung |
| 8 | Ungroupierte SavingsPlan-Istmeldung ohne Bank-Posting | `GET /validate-reversal`, `POST /reverse` oder UI-Klick `Reverse` des Besitzers | `SavingsPlanPostingSubType.ActualReport` mit `SavingsPlanId`, `accountId: null` und `GroupId == Guid.Empty`; Sparplan gehört dem Aufrufer; kein Bank-Posting existiert | Owner wird über den Sparplan gefunden; Prüfung der Draft-Grundlage schlägt fehl; Validierung lehnt vor Transaktionsbeginn ab | Nachvollziehbare Ablehnung; `validate-reversal` liefert DTO, Reverse `400` bzw. UI-Fehlermeldung; Original bleibt unverändert und kein Teilstorno entsteht | Unit-Tests zum SavingsPlan-Fall; E2E-Fehlertest `ReverseUngroupedSavingsPlanActualReport_ShowsValidationErrorWithoutPartialReversal` |
| 9 | Contact-/SavingsPlan-Posting in Bankgruppe | `POST /reverse` des Besitzers direkt auf dem kontolosen Contact- oder SavingsPlan-Posting | Bank-Posting mit Konto und Contact-/SavingsPlan-Posting ohne Konto teilen eine `GroupId`; Zielentitäten gehören dem Aufrufer | Owner wird über Contact bzw. SavingsPlan ermittelt; Gruppe wird vollständig storniert; Draft-Grundlage ist das Bank-Posting | HTTP `200`; Gruppe und Draft-Zuordnungen sind korrekt | Service-Tests für Contact und SavingsPlan |
| 10 | MCP-Genehmigungsablauf | `tools/call fm_posting_reverse` für ein kontoloses Security-Posting | Wie Szenario 1; produktionsnah geseedete Security-/Bank-Gruppe inklusive Fee-/Tax-Postings ohne `AccountId` und vorzeichenbehafteter Beträge; MCP-Zugriff ist mit `McpApprovalMode.PerAction` genehmigungspflichtig eingerichtet | `tools/call fm_posting_reverse` gegen `/mcp`: Enqueue-Vorprüfung besteht; Wartezustand ist persistent `pending` in der Approval-Queue; Genehmigung über `POST /api/ai-action-requests/{id}/approve`; Queue-/Dispatcher-Ausführung nimmt den Auftrag wieder auf, prüft erneut und führt denselben Servicepfad aus; Client verfolgt den Übergang über `tools/call fm_task_status` | Nach Genehmigung meldet `fm_task_status` die erfolgreiche Ausführung (`applied=true`); die Buchungsgruppe ist persistent vollständig storniert. Bei Abbruch vor der Genehmigung bleibt alles unverändert. | **Verbindlich:** realer Protokolltest `FmPostingReverse_ToolsCall_SecurityPostingWithoutAccount_CompletesApprovalAndReversesGroup` in `McpPostingReverseEndToEndTests`; ergänzend Handler-Test mit realem Service |

## Offene Punkte

Keine. Der Anwender hat am 2026-12-14 bestätigt, dass Buchungsgruppen ohne Bank-Posting und ungroupierte kontolose Postings in diesem Issue nur sauber abgelehnt werden; ein erfolgreiches Storno ohne Reversal-StatementDraft ist ausdrücklich nicht Teil dieses Fehlerfixes.
