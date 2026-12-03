← [Zurück zur Übersicht](index.md)

# Konten und Buchungen — Business Rules

## Stornierung nur bei gültigem Zustand

**Beschreibung:** Eine Buchung darf nur storniert werden, wenn sie fachlich reversibel ist.

**Bedingungen:**
- Die Buchung existiert.
- Die Buchung gehört zum Benutzerkontext.
- Es bestehen keine fachlichen Sperrgründe.

**Verhalten:**
- Wenn alle Bedingungen erfüllt sind: Gegenbuchung wird erzeugt und verknüpft.
- Sonst: Es wird ein Validierungsfehler zurückgegeben.

**Umsetzung:** `PostingReversalService.CanReverseAsync` und `PostingReversalService.ReversePostingAsync`.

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
