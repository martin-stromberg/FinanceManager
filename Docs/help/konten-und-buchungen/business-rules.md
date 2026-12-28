← [Zurück zur Übersicht](index.md)

# Konten und Buchungen — Business Rules

## UI-Storno prüft beim Klick und bestätigt nur stornierbare Buchungen

**Beschreibung:** Die Ribbon-Aktion „Stornieren“ bleibt in allen fachlichen Dauerzuständen aktiv und sichtbar. Die Stornierbarkeit wird nicht beim Laden der Karte vorweggenommen und nicht über eine dauerhaft deaktivierte Aktion erklärt, sondern erst im Klick-Handler serverseitig geprüft. Nur eine erfolgreich als stornierbar validierte Buchung erreicht die zentrale Sicherheitsabfrage.

**Bedingungen:**
- Eine Buchung ist geladen. Solange noch keine Buchung geladen ist oder bereits eine Validierung beziehungsweise Stornierung läuft, ist die Aktion nur vorübergehend deaktiviert.
- Die Stornierbarkeit wird über den bestehenden Validierungsendpunkt geprüft; fachliche Dauerzustände wie „bereits storniert“, „selbst eine Gegenbuchung“ oder „keine Bankbuchung als Abwicklungsgrundlage“ deaktivieren die Aktion nicht vorab.
- Ob die Sicherheitsabfrage angezeigt wird, steuert die persönliche Einstellung „Bestätigungsdialoge anzeigen“ über den zentralen Bestätigungsdienst.

**Verhalten:**
- Nicht stornierbar oder technisch nicht eindeutig validierbar: Die Karte zeigt sofort eine verständliche, lokalisierte Rückmeldung; es erscheint kein Bestätigungsdialog, es erfolgt kein Storno-Aufruf und es gibt keine Zustandsänderung.
- Stornierbar und Bestätigungsdialoge aktiviert: Der Dialog „Stornierung bestätigen“ erklärt die Unwiderruflichkeit und den offenen Kontoauszug, in dem die Originalbuchung verworfen oder neu zugeordnet und erneut gebucht werden kann. Erst „Bestätigen“ führt die Stornierung aus; jeder Abbruchpfad lässt den Bestand unverändert.
- Stornierbar und Bestätigungsdialoge deaktiviert: Die Stornierung wird ohne Zwischenabfrage ausgeführt.
- Nach erfolgreicher Ausführung öffnet die Karte der ersten Gegenbuchung. Der dortige Kontoauszug-Link ist bewusst transient: Er steht nur in der durch die Storno-Navigation erzeugten gültigen Kartenadresse beziehungsweise beim erneuten Laden derselben Adresse zur Verfügung und wird ohne gültigen Bezug vollständig ausgeblendet.

**Umsetzung:** `PostingsCardViewModel.ReverseAsync` (Reentrancy-Sperre und Orchestrierung), `ValidateReversalForUiAsync`/`MapReversalValidationErrorKey` (klickzeitbasierte Validierung und lokalisierte Rückmeldung), `IConfirmationService.ConfirmAsync` (zentrale Abfrage), `ExecuteConfirmedReverseAsync` (eigentlicher Reverse-Aufruf und Navigation mit `statementDraft`) sowie `CardPage` (validiert den transienten Query-Parameter und steuert `OpenStatementDraft`).

## Stornierung wirkt auf die gesamte Buchungsgruppe

**Beschreibung:** Eine Stornierung bezieht sich zwar auf den angefragten Posten, kehrt aber immer die vollständige fachliche Buchungsgruppe um. Ein Posten mit leerer `GroupId` (`Guid.Empty`) bildet dabei eine einelementige Gruppe; leere Gruppen-IDs werden nicht zu einer Sammelgruppe zusammengefasst.

**Bedingungen:**
- Die angefragte Buchung existiert, ist noch nicht storniert und ist selbst keine Gegenbuchung.
- Kein Mitglied derselben Buchungsgruppe ist bereits storniert (All-or-nothing-Regel).

**Verhalten:**
- Für jedes Original der Gruppe erzeugt die Stornierung genau eine Gegenbuchung mit negiertem `Amount`, negierter `Quantity`, denselben fachlichen Referenzen und dem Präfix `REVERSAL:` im Betreff.
- Alle Gegenbuchungen erhalten eine gemeinsame neue `GroupId`; die Originale werden über `SetReversedBy` mit ihrer Gegenbuchung verknüpft.
- Entweder werden alle Originalposten markiert und alle Gegenbuchungen einschließlich Abstimmungsentwurf und Aggregaten gespeichert oder — bei einem Fehler — keine Änderung.

**Umsetzung:** `PostingReversalService.ReversePostingAsync`, `GetRelatedPostingsAsync` und `CreateReversalPosting`.

## Besitzer der Stornierung wird gruppenweit und konsistent geprüft

**Beschreibung:** Ein `Posting` trägt selbst kein `OwnerUserId`. Für die Stornierung wird der Besitzer daher aus den owner-tragenden Zielentitäten der gesamten Buchungsgruppe aufgelöst — nicht nur aus der Kontoreferenz des angefragten Postens. Dadurch sind auch produktionsübliche Wertpapier-, Kontakt- und Sparplanposten ohne `AccountId` direkt stornierbar.

**Bedingungen:**
- Die vollständige Gruppe wird vor der Validierung geladen. Ausgewertet werden die `OwnerUserId` aller referenzierten `Account`-, `Security`-, `Contact`- und `SavingsPlan`-Entitäten aller Gruppenmitglieder.
- Die Auflösung ist fail-closed: Jede nicht-leere Referenz jedes Gruppenmitglieds muss auf eine existierende Zielentität auflösbar sein. Verweist eine Referenz auf eine nicht mehr vorhandene Entität, ist die Gruppe nicht vollständig prüfbar und wird mit `OwnerNotResolvable` abgelehnt — nicht mehr auflösbare Referenzen werden niemals still übersprungen. Archivierte oder inaktive, aber vorhandene Entitäten liefern weiterhin ihren historischen Besitzer.
- Genau ein auflösbarer Besitzer ist erforderlich. Keine oder nicht vollständig auflösbare Referenzen sind `OwnerNotResolvable`, mehrere unterschiedliche auflösbare Besitzer sind `InconsistentOwners`, ein abweichender Besitzer ist `NotAuthorized`.

**Verhalten:**
- Ein Wertpapier-, Kontakt- oder Sparplanposten ohne `AccountId` kann storniert werden, wenn alle Referenzen der Gruppe auflösbar sind und denselben eindeutigen Besitzer liefern — die Bankbuchung der Gruppe trägt dabei wie jedes andere Gruppenmitglied ihre Besitzerquelle bei.
- Gruppen mit widersprüchlichen auflösbaren Besitzern oder mit nicht mehr auflösbaren Referenzen werden fail-closed abgelehnt; kein Teilbesitzer kann eine solche Gruppe stornieren, und es entsteht keinerlei Datenänderung. Das schließt insbesondere aus, dass über importierte, benutzerübergreifend gleiche `GroupId`s fremde Postings mitstorniert werden.
- Beim Backup-/Setup-Import werden `GroupId`-Werte wie alle Entitäts-Ids pro Importlauf neu vergeben, damit identische Backups verschiedener Benutzer (oder erneute Importe desselben Benutzers) keine importübergreifenden Buchungsgruppen bilden.

**Umsetzung:** `PostingReversalService.ResolveGroupOwnersAsync` in `CanReverseAsync` und als Vorprüfung in `ReversePostingAsync`; `SetupImportService` (GroupId-Remapping der importierten Postings).

## Reversal-Abstimmung benötigt eine Bankbuchung mit Konto

**Beschreibung:** Der Reversal-`StatementDraft` bildet die Kontobewegung zur Abstimmung ab. Er kann deshalb nur aus einer Bankbuchung mit `AccountId` der Originalgruppe erzeugt werden.

**Bedingungen:**
- Ist der angefragte Posten selbst ein Bankposting mit `AccountId`, wird er bevorzugt verwendet.
- Andernfalls wird das erste `PostingKind.Bank` mit `AccountId` innerhalb derselben Originalgruppe verwendet.

**Verhalten:**
- Der Entwurf übernimmt Konto, Betrag, Buchungsdatum, Valutadatum, Betreff, Empfänger und Beschreibung dieser Bankbuchung.
- Titel und Beschreibung des Entwurfs sind anwenderlesbare Storno-Texte aus dem Buchungsdatum sowie — wenn vorhanden — dem fachlichen Text der Originalbuchung (Betreff, sonst Empfänger). Die frühere technische Kennung der Buchung wird dafür nicht mehr angezeigt.
- Kontakt-, Sparplan- und Wertpapierzuordnungen werden weiterhin aus allen Originalposten der Gruppe abgeleitet; bei Wertpapieren werden die absoluten Gebühren- und Steuersummen der `Fee`-/`Tax`-Posten übernommen. Eine aus einem Kontaktposten abgeleitete Kontaktzuordnung markiert die Entwurfszeile automatisch als kontiert, ohne sie als manuell geschützte Zuordnung zu kennzeichnen.
- Enthält die Gruppe keine Bankbuchung mit Konto — typischerweise eine ungroupierte Sparplan-Istmeldung — ist die Stornierung nicht zulässig (`NoBankDraftSource`) und es entsteht kein Teilstorno.

**Umsetzung:** `PostingReversalService.ResolveReversalStatementDraftSource` und `CreateReversalStatementDraftAsync`.

## Validierungsfehler des Stornos sind maschinell klassifiziert

**Beschreibung:** `ReversalValidationDto` enthält neben den menschenlesbaren Meldungen die additive Eigenschaft `ErrorKinds`. Sie ist indexgleich zu `Errors` und macht die Fehlerart stabil auswertbar, ohne Textvergleiche.

**Bedingungen:**
- Die Werte stammen aus `ReversalValidationErrorKind`: `NotFound`, `OwnerNotResolvable`, `InconsistentOwners`, `NotAuthorized`, `AlreadyReversed`, `IsReversal`, `PartiallyReversedGroup` und `NoBankDraftSource`.
- Ältere Nutzlasten ohne `ErrorKinds` deserialisieren mit einer leeren Liste; eine leere Liste bedeutet „nicht klassifiziert“, nicht einen bestimmten Fehlerfall.

**Verhalten:**
- `CanReverseAsync` meldet fachliche Fehler als `IsValid = false` im DTO und nicht als Ausnahme.
- Bei der Ausführung wird `AlreadyReversed` in die typsichere `PostingAlreadyReversedException` übersetzt; andere Validierungsfehler bleiben `InvalidOperationException`.
- Bei der Ausführung führt ein erkannter, eindeutig fremder Besitzer bereits vor der Validierung zu `PostingReversalTargetNotVerifiableException`. Fehlende, fremde und nicht vollständig verifizierbare Posten teilen bewusst eine ununterscheidbare Fehlerrepräsentation (Existenznormalisierung): REST bildet sie einheitlich auf HTTP `404` ab — nicht auf `403` oder `400` —, damit die Existenz fremder Buchungen nicht erprobt werden kann.

**Umsetzung:** `ReversalValidationDto.ErrorKinds`, `PostingReversalService.CanReverseAsync` und `ReversePostingAsync`.

## Gleichzeitige Stornos werden atomar entschieden

**Beschreibung:** Die Vorvalidierung allein ist nicht transaktional. Damit zwei gleichzeitig gestartete Stornos nicht beide erfolgreich sind, wird jeder Originalposten bei relationalen Datenbanken atomar beansprucht.

**Bedingungen:**
- Die Ausführung läuft in einer Transaktion mit `IsolationLevel.ReadCommitted`.
- Die in derselben EF-Core-Instanz erneut gelesenen Entitäten sind wegen der Identity Map keine frische Nebeneinanderprüfung; ihre Prüfungen sind defensive Assertions. Die eigentliche Concurrency-Entscheidung ist ausschließlich das guardierte Update.

**Verhalten:**
- Für jedes Original wird in deterministischer ID-Reihenfolge `ExecuteUpdateAsync` mit der Bedingung `ReversedByPostingId == null` ausgeführt. Nur die Transaktion, die genau eine noch nicht stornierte Zeile aktualisiert, darf fortfahren.
- Liefert das Update keine Zeile, wirft `ClaimOriginalPostingForReversalAsync` eine `PostingAlreadyReversedException`; die gesamte Transaktion wird zurückgerollt.
- Vor dem Commit werden die Aggregate der Gegenbuchungen aktualisiert; bei betroffenen Wertpapierposten wird der Portfolio-Analyse-Cache des Ausführers ebenfalls **vor** dem Commit als Teil derselben Transaktion invalidiert — ein Cache-Fehler rollt damit die gesamte Stornierung zurück, statt ein dauerhaftes Storno mit Fehlerstatus zu hinterlassen.
- Die Beträge der Bank-Gegenbuchungen werden in derselben Transaktion auf die betroffenen Kontosalden angewendet. Dadurch können Buchungsbestand, Kontosaldo und aggregierte Auswertungssummen nicht voneinander abweichen: Entweder werden alle Teile gemeinsam dauerhaft oder die Transaktion verwirft alle Teile vollständig.
- Ein Schreibkonflikt mit einer gleichzeitigen Datenbankänderung ist keine fachliche Endlage. Nach dem vollständigen Rollback wird er als wiederholbarer Konflikt (`Err_ConcurrencyConflict`, REST-ProblemDetails mit `retryable = true`) gemeldet; der Aufrufer darf die Stornierung später erneut versuchen. Ein bereits storniertes Ziel bleibt dagegen nicht wiederholbar (`Err_AlreadyReversed`, `retryable = false`).

**Umsetzung:** `PostingReversalService.ClaimOriginalPostingForReversalAsync` sowie die Transaktionsklammer in `ReversePostingAsync`.

## Kontozugriff ist eigentümergebunden

**Beschreibung:** Konten- und Buchungszugriffe sind auf den jeweiligen Benutzer beschränkt.

**Bedingungen:**
- Authentifizierter Benutzerkontext muss vorhanden sein.

**Verhalten:**
- Wenn Eigentümer passt: Daten werden geliefert oder geändert.
- Sonst: Zugriff wird abgelehnt.

**Umsetzung:** `AccountsController` und `PostingsController` mit benutzerbezogenen Serviceabfragen.

## Sammelkonten verwalten mehrere IBANs

**Beschreibung:** Ein Sammelkonto kann mehrere verknüpfte IBANs für Unterkonten, Sparbriefe oder Sparpläne führen.

**Bedingungen:**
- Das Konto gehört dem angemeldeten Benutzer.
- Die verknüpfte IBAN ist für dieses Konto noch nicht vorhanden.

**Verhalten:**
- Wenn die IBAN neu ist: Sie wird dem Sammelkonto zugeordnet.
- Wenn die IBAN bereits existiert: Die Änderung wird abgelehnt.

**Umsetzung:** `AccountsController.GetLinkedIbansAsync`, `AccountsController.AddLinkedIbanAsync`, `AccountsController.RemoveLinkedIbanAsync` und `AccountService`.

## Kontierungsregeln bestimmen die Postenart

**Beschreibung:** Ein Bankkonto kann Kontierungsregeln (`AccountPostingRule`) besitzen, die Bankpostings automatisch eine Postenart (`BankPostingType`: `Inflow`, `Outflow`, `Interest`, `Tax`) zuweisen. Eine Regel ist genau „ein Textfeld enthält einen Suchtext" — es stehen die Felder `Subject` (Verwendungszweck) und `BookingDescription` (Buchungsbeschreibung) zur Auswahl.

**Bedingungen:**
- Das Konto gehört dem angemeldeten Benutzer (Besitzerprüfung über `Account.OwnerUserId`).
- `Pattern` ist Pflicht, wird getrimmt und ist auf 200 Zeichen begrenzt.
- `PostingType` muss ein definierter Wert ungleich `Unspecified` sein.
- `OrderIndex` bestimmt die Auswertungsreihenfolge; ohne Angabe wird eine neue Regel ans Ende gehängt (`max + 1`).

**Verhalten:**
- Die Regeln werden in `OrderIndex`-Reihenfolge (Tiebreak `Id`) ausgewertet; die **erste** zutreffende Regel gewinnt.
- Der Vergleich ist ein normalisierter Teilstring-Abgleich: Umlaute werden ersetzt (ä → ae, ß → ss), Klein-/Großschreibung und Leerzeichen werden ignoriert — auf Feldwert und Suchtext gleichermaßen.
- Trifft keine Regel zu, greift der Vorzeichen-Fallback: `Amount < 0` → `Outflow`, sonst `Inflow` (Betrag 0 = `Inflow`).
- Nicht-Bankpostings (Kontakt-, Sparplan- und Wertpapier-Gegenpostings) erhalten keine Postenart (`Unspecified`).

**Umsetzung:** `PostingTypeEvaluator.Evaluate` (zentrale, statische Bewertungslogik inkl. `NormalizeForRuleMatch`/`NormalizeUmlauts`), Regel-CRUD in `AccountService.GetPostingRulesAsync`/`UpsertPostingRuleAsync`/`RemovePostingRuleAsync` hinter `AccountsController`-Endpunkten `GET/POST/DELETE {id}/posting-rules`.

## Postenarten-Neubewertung läuft als Hintergrundtask

**Beschreibung:** Die Ribbon-Aktion „Postenarten neu bewerten" am Bankkonto bewertet alle gebuchten Bankpostings des Kontos mit dem aktuellen Regel-/Vorzeichenstand neu.

**Bedingungen:**
- Das Konto existiert und gehört dem angemeldeten Benutzer (sonst `Err_NotFound`, im Task Abbruch mit `PTR_AccountNotFound`).
- Es darf nicht bereits ein gleicher Task für das Konto laufen (`allowDuplicate: false`).

**Verhalten:**
- `POST /api/accounts/{id}/posting-types/reclassify` queued `BackgroundTaskType.ReevaluatePostingTypes` mit Payload `{"accountId":"…"}` → `202 Accepted` mit `BackgroundTaskInfo`.
- Der Executor verarbeitet alle `PostingKind.Bank`-Postings des Kontos seitenweise (500er-Batches), setzt `posting.SetPostingType(PostingTypeEvaluator.Evaluate(...))` und meldet Fortschritt via `ReportProgress`; Abbruch über `CancellationToken`.
- Stornierte, Reversal- und vorläufige (`IsPreliminary`) Bankpostings werden ohne Sonderbehandlung mitbewertet; Gegenpostings anderer `PostingKind`s bleiben unberührt.
- Läuft der Task parallel zu neuen Buchungen, gewinnt die zuletzt geschriebene Postenart (idempotent, jederzeit wiederholbar).

**Umsetzung:** `AccountsController.EnqueuePostingTypeReevaluationAsync` (injizierter `IBackgroundTaskManager`), `PostingTypeReevaluationTaskExecutor` (`IBackgroundTaskExecutor`, `IServiceScopeFactory`-Scope, `ParseAccountId`-Payload-Parsing, PageSize 500); sichtbar über `BackgroundTaskStatusPanel` mit `BankAccountCardViewModel.VisibleBackgroundTaskTypes = { ReevaluatePostingTypes }`.

## Buchungen benötigen mindestens eine Zielreferenz

**Beschreibung:** Eine Buchung (`Posting`) trägt selbst kein `OwnerUserId` — der Besitzerbezug ergibt sich indirekt über die referenzierten Aggregate (`Account`, `Contact`, `SavingsPlan`, `Security`, alle mit `OwnerUserId`). Damit kein verwaistes Posting ohne erreichbaren Besitzerpfad entstehen kann, muss mindestens eine der vier Zielreferenzen gesetzt sein.

**Bedingungen:**
- Bei der Erzeugung eines `Posting` über den Konstruktor.
- Bei jedem `INSERT`/`UPDATE` auf der `Postings`-Tabelle.

**Verhalten:**
- `new Posting(...)` mit vier `null`-Referenzen: `ArgumentException` (Fail-fast, alle Überladungen delegieren auf den Hauptkonstruktor).
- `INSERT`/`UPDATE` mit vier `NULL`-Referenzspalten: Ablehnung durch den Check-Constraint `CK_Postings_HasReference` — fängt auch den Guard-umgehenden `AssignBackupDto`-Pfad beim `SaveChanges` ab.
- Beim Backup-Restore werden Postings übersprungen, deren remappte Referenzen allesamt `null` sind (`LogWarning`), statt einen Waisendatensatz anzulegen.
- Mehrere gesetzte Referenzen sind zulässig — die Invariante lautet „mindestens eine", nicht „genau eine".

**Umsetzung:** `Posting`-Hauptkonstruktor (Guard), `AppDbContext` (`HasCheckConstraint("CK_Postings_HasReference", ...)`, EF-Migration `AddPostingReferenceCheckConstraint`), `SetupImportService.ImportVersion3` (Skip-Regel im Posting-Import).

## Kreditkartenkonten sind nicht mit Sparplänen verknüpfbar

**Beschreibung:** Für die Verknüpfung eines Kontos mit einem Sparplan sind ausschließlich Konten vom Typ `Savings` (Sparkonto) zulässig; Kreditkartenkonten (`CreditCard`) und Girokonten (`Giro`) sind ausgeschlossen.

**Bedingungen:**
- Das Konto gehört dem angemeldeten Benutzer.
- Der Kontotyp ist `Savings`; jeder andere Kontotyp wird abgelehnt.

**Verhalten:**
- Die Kontoauswahl für die Verknüpfung (`LinkableAccounts`) bietet nur `Savings`-Konten an — `CreditCard`- und `Giro`-Konten erscheinen nicht.
- Serverseitig lehnt `SavingsPlanAccountLinkService.AddLinkAsync` Nicht-`Savings`-Konten mit `ArgumentException` ab.

**Umsetzung:** `SavingsPlanCardViewModel` (Filter `Type == AccountType.Savings` in `LinkableAccounts`), `SavingsPlanAccountLinkService.AddLinkAsync` (serverseitiger Guard); Details siehe [Sparpläne — Business Rules](../sparplaene/business-rules.md).

## Kontotypwechsel von/zu regelgebundenen Typen erfordert Bestätigung

**Beschreibung:** Der `AccountType` eines Bestandskontos ist änderbar. Ein Wechsel, bei dem Quell- oder Zieltyp regelgebunden ist, verlangt eine explizite Bestätigung — die Regelgebundenheit definiert zentral `RuleBoundAccountTypes` (aktuell nur `CreditCard`, dessen Auszugsentwürfe ausschließlich als Split eines Giro-Elterneintrags buchbar sind).

**Bedingungen:**
- Das Konto existiert und gehört dem angemeldeten Benutzer.
- Der neue Typ unterscheidet sich vom gespeicherten **und** `RuleBoundAccountTypes.IsRuleBound(alt) || IsRuleBound(neu)` trifft zu.

**Verhalten:**
- UI: `BankAccountCardViewModel.SavePendingAsync` zeigt vor dem Update-Call `IConfirmationService.ConfirmAsync` (`ConfirmationSeverity.Warning`, richtungsabhängige Nachricht mit den konkreten Typnamen via `ConfirmationRequest.MessageArgs`). Abbruch → kein API-Call; Bestätigen → `AccountUpdateRequest.ConfirmRuleBoundTypeChange = true`. Bei deaktivierten Bestätigungsdialogen liefert `ConfirmAsync` sofort `true` (das Flag wird trotzdem gesendet).
- Server: `AccountService.UpdateAsync` wirft `InvalidOperationException(RuleBoundAccountTypes.TypeChangeRequiresConfirmationErrorCode)`, wenn Regelbeteiligung ohne Flag vorliegt → `AccountsController` → HTTP 400 `Err_AccountTypeChangeRequiresConfirmation`. Mit Flag ruft der Service `Account.SetType(type)` atomar im selben Update.
- MCP (`fm_accounts_manage`): `accountType` ist bei `update` setzbar; `confirmAccountTypeChange` spiegelt das Flag. Zusätzlich muss der Record-Scope des Zieltyps schreibbar sein (`RequireRecordWritableAsync`); Ablehnung → `Err_Mcp_InvalidArguments`.
- Fachlich unverändert bleiben bestehende Buchungen, Auszugsentwürfe und Split-Verknüpfungen — die Typregeln greifen erst zum nächsten Buchungs-/Validierungszeitpunkt auf Basis des dann aktuellen Typs (offene Entwürfe auf einem Konto, das `CreditCard` wird, scheitern danach an der Eltern-Split-Pflicht).

**Umsetzung:** `RuleBoundAccountTypes` (Shared; `All`, `IsRuleBound`, `TypeChangeRequiresConfirmationErrorCode`), `BankAccountCardViewModel.SavePendingAsync` (UI-Abfrage), `AccountService.UpdateAsync` (Guard) + `AccountsController.UpdateAsync` (400-Mapping), `FmAccountsManageHandler.UpdateAsync` (MCP-Durchreichung + Ziel-Scope-Prüfung).

## Standardsymbole kommen aus einem globalen Katalog

**Beschreibung:** Statt eines hochgeladenen Symbols kann einem Konto ein Standardbild aus dem eingebetteten `StandardSymbolCatalog` zugeordnet werden — ein benutzerübergreifender, fester Katalog statischer Assets unter `wwwroot/icons/symbols/` (aktuell sechs Motive). Dieser Katalog ist der einzige definierte globale, benutzerübergreifende Datenpool der Anwendung (in `StandardSymbolCatalog` und `Docs/development.md` dokumentiert).

**Bedingungen:**
- Symbolwahl nur an gespeicherten Konten (`IsSymbolUploadAllowed()` ⇒ `Id != Guid.Empty`; die Symbol-Infobox wird bei Neuanlage nicht gerendert).

**Verhalten:**
- Die Auswahl speichert die fest kodierte Katalog-GUID direkt als `Account.SymbolAttachmentId` — es entsteht kein `Attachment`-Datensatz und keine Dateikopie.
- `AttachmentsController.DownloadAsync` löst Katalog-GUIDs vor jeder Authentifizierung über `StandardSymbolCatalog.TryGetEntry` auf die statische Datei unter `WebRootPath` auf (Content-Type aus der Dateiendung) — jeder bestehende Renderpfad `api/attachments/{id}/download` funktioniert unverändert.
- Katalog-Symbole erscheinen nicht in der Anhangsliste/`AttachmentsPanel` und erfordern kein Aufräumen beim Löschen des Kontos.

**Umsetzung:** `StandardSymbolCatalog`/`StandardSymbolEntry` (Shared), `StandardSymbolPickerPanel.razor` (Auswahl-Overlay), `AttachmentsController.DownloadAsync` (Katalog-Short-Circuit), `FinanceManager.Web.csproj` (`CopyToOutputDirectory` für `wwwroot/icons/symbols/*.svg`).

## Kennzahlen der Bankkonto-Karte

**Beschreibung:** Die titellose Kennzahl-Box (`TitleResourceKey` leer) zeigt den aktuellen Saldo, die Veränderung des Buchungssaldos zum Vormonat und die Betragssummen von laufendem und Vormonat — alle Betragswerte stammen aus dem Split-Aggregat (`AggregateSplitSeriesDto`), nicht aus einer Saldenhistorie.

**Bedingungen:**
- Die Buchungssummen sind Netto-Monatsbeträge (`Income + Expense`) aus `Postings`, gruppiert nach `BookingDate`-UTC-Monat.

**Verhalten:**
- Hauptwert = `Account.CurrentBalance` (bei negativem Saldo negativ eingefärbt), Label „Aktueller Saldo".
- Infotext = `„Buchungssaldo {Differenz} gg. Vormonat"` mit `Differenz = Netto(laufender Monat) − Netto(Vormonat)`; Prozentanteil `Differenz ÷ |Netto(Vormonat)| × 100`, gerundet auf eine Nachkommastelle — nur wenn der Vormonatsbetrag ≠ 0 ist.
- `PreviousMonth*` = `null` (kein Vormonatsdatensatz) oder der Split-Endpunkt liefert gar keine Daten → Infotext „Keine Vergleichsdaten"; fehlende Monatswerte rendern als „–".
- Der aktuelle Saldo ist ausschließlich Hauptwert dieser Box — er erscheint nicht als Feld des Stammdatenpanels.

**Umsetzung:** `BankAccountCardViewModel.BuildInfoBoxes` (Kennzahl-Box), `PostingTimeSeriesService.GetMonthlySplitAsync` (Monats-/YTD-Summen).

## Jahres-Diagramm und Summen-Kacheln der Bankkonto-Karte

**Beschreibung:** Das Diagramm „Ergebnisse" (`ChartDataKind.SingleSeriesFromSplit`) zeigt pro Monat einen vorzeichengefärbten Netto-Balken für alle zwölf Monate eines Kalenderjahres; die zwei Summen-Kacheln darunter tragen die Jahressummen der Einnahmen und Ausgaben des gezeigten Jahres samt Vorjahresvergleich.

**Bedingungen:**
- Datenquelle bleibt `GET api/accounts/{id}/aggregates/split` mit `take = 36` — die Response muss Fenster- und Vorjahresmonate enthalten.
- Referenzdatum = `UtcNowProvider()` (produktiv `DateTime.UtcNow`).

**Verhalten:**
- Referenzjahr = Kalenderjahr des Referenzdatums; liegt das Datum im Januar, ist das Referenzjahr das Vorjahr (kein Fenster mit elf Null-Monaten).
- Es werden immer zwölf Zeitpunkte erzeugt: `Amount = Income + Expense` des Monats, `0` bei fehlendem oder zukünftigem Monat (Gap-Filling clientseitig — der Server liefert nur bebuchte Monate).
- `Totals.Value` = Summe der zwölf Fenster-Monate je Seite (Einnahmen/Ausgaben) — nicht die `YearToDate*`-Felder des DTO, da das Fenster im Januar das Vorjahr adressiert; der Jahres-Platzhalter der Titel zeigt das Referenzjahr.
- `Totals.InfoText` = prozentuale Veränderung gegen die zwölf Monate vor dem Fenster (`Chart_Total_Info_VsPriorYear`), seitenbezogen; entfällt (`null`), wenn keine Vorjahrespunkte vorliegen oder die jeweilige Vorjahressumme `0` ist (kein Prozentwert auf Basis 0).
- Auf schmalen Containern dünnen `@container`-Regeln Balkenzellen und Labels aus (< 30 rem jede zweite Position, < 18 rem jede dritte — jeweils inklusive des letzten Monats) statt horizontal zu scrollen; ohne `ThinBarsOnNarrow` bleibt der `.bars-scroll`-Fallback aktiv.

**Umsetzung:** `AggregateBarChartViewModel.LoadSingleSeriesFromSplitAsync` (Fenster + Totals), `AggregateBarChart.razor` (Panel-Header, Summen-Karten, `thin-bars`), `app.AggregateBarChart.css` (`@container`-Stufen), `BankAccountCardViewModel.ChartViewModel` (Konfiguration: `SingleSeriesFromSplit`, `RenderAsPanel`, `TitleIcon`, `ThinBarsOnNarrow`, `TotalIconSymbols`, Farben).
