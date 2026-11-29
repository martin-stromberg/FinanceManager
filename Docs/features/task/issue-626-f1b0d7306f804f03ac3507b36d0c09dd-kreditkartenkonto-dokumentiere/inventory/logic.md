# Logik — Bestandsaufnahme

## `StatementDraftService`
Datei: `FinanceManager.Infrastructure/Statements/StatementDraftService.cs` (partial, ~3112 Zeilen; weitere Teile in `StatementDraftService.*.cs`)

Zentrale Methoden für Kontotyp- und Split-Regeln:

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `CommitAsync` (Zeile 1428) | public | Finalisiert einen Entwurf als `StatementImport`. Wirft `InvalidOperationException` („Credit card statement drafts must be booked via a parent entry split, not committed standalone."), wenn das Zielkonto `AccountType.CreditCard` ist (Zeilen 1436–1442) |
| `SetAccountAsync` (Zeile 1531) | public | Setzt `DetectedAccountId` + Klassifizierung. Wirft `InvalidOperationException("Split draft must not have an account assigned.")`, wenn der Entwurf bereits Split-Kind ist (eine Zeile referenziert ihn via `SplitDraftId`) und das Zielkonto **nicht** `CreditCard` ist (Zeilen 1539–1547) → ein verlinkter Split-Kind-Entwurf darf nachträglich nur noch ein `CreditCard`-Konto tragen |
| `SetEntrySplitDraftAsync` (Zeile 1648) | public | Setzt/löscht `StatementDraftEntry.SplitDraftId`. Prüfkette beim Setzen (Zeilen 1659–1692): `ContactId` Pflicht („Contact required for split."); Kontakt muss `IsPaymentIntermediary` sein („Contact is not a payment intermediary."); Split-Entwurf muss existieren; `DetectedAccountId` des Split-Entwurfs muss `null` oder ein `CreditCard`-Konto sein („Split draft must not have an account assigned." — CreditCard-Ausnahme Zeilen 1672–1684); Entwurf darf noch nicht verlinkt sein („Split draft already linked.", Zeile 1685); `UploadGroupId` von Eltern- und Kind-Entwurf muss sich unterscheiden (Zeile 1688). Danach `ReevaluateParentEntryStatusAsync` (Zeile 1701) |
| `ValidateAsync` → `ValidateCoreAsync` (Zeilen 1832, 1837) | public / private | Entwurfsvalidierung mit den Split-/Karten-Fehlercodes: `CARD_REQUIRES_PARENT` (Zeile 1873, wenn `DetectedAccountId` ein `CreditCard`-Konto ist **und** keine Zeile den Entwurf via `SplitDraftId` referenziert), `SPLIT_CYCLE_DETECTED` (Zeile 1897, DFS-Zyklenerkennung über `SplitDraftId`-Kanten, `DetectCycle` Zeilen 1879–1894), `SPLIT_DRAFT_HAS_ACCOUNT` (Zeile 1940 — pro Split-Verzweigung `ValidateSplitBranchAsync`, wenn in der `UploadGroupId`-Gruppe des Kind-Entwurfs ein Entwurf ein Nicht-`CreditCard`-Konto trägt; CreditCard-Ausnahme Zeilen 1931–1938), `SPLIT_AMOUNT_MISMATCH` (Zeile 1946 — Summe der Gruppen-Zeilen ≠ `parentEntry.Amount`), `INTERMEDIARY_NO_SPLIT` (Zeilen 2051, 1961 — Zeile mit `IsPaymentIntermediary`-Kontakt ohne `SplitDraftId`, rekursiv auch innerhalb von Split-Zweigen) |
| `BookCoreAsync` (Zeile 2351) | private | Buchungskern: lehnt die direkte Buchung eines Split-Kind-Entwurfs ab (`isChild`-Prüfung Zeilen 2380–2385 — existiert eine Zeile mit `SplitDraftId == draft.Id`, schlägt `BookAsync` fehl). Pro Eltern-Zeile mit `SplitDraftId` Aufruf von `BookSplitDraftGroupAsync` (Zeile 2518) |
| `BookSplitDraftGroupAsync` (Zeile 2753) | private | Bucht die gesamte `UploadGroupId`-Gruppe des Kind-Entwurfs (Zeilen 2759–2764) rekursiv (`visited`-Set gegen Zyklen, Zeile 2852). Alle erzeugten `PostingKind.Bank`-Postings landen auf dem **Eltern-Konto** (`account`-Parameter, Zeile 2778) — nie auf dem Kartenkonto. Eltern-Zeile mit Intermediär-Kontakt erzeugt Bank-/Kontaktposten mit Betrag 0 (Zeile 2837), Kind-Postings erhalten `SetParent`-Referenzen auf die Eltern-Postings (Zeilen 2799–2806). Kind-Entwürfe werden nach dem Buchen committed |
| `GetSplitGroupSumAsync` (Zeile 2985) | public | Summe aller Zeilen der Split-Gruppe (`UploadGroupId` des Kind-Entwurfs) für die Anzeige von `SplitSum`/`Difference` |
| `ReevaluateParentEntryStatusAsync` | private | Aktualisiert den Zeilenstatus nach Split-Zuordnung/Änderung (aufgerufen Zeilen 1701, 1733, 1737) |

Abonnierte Events: keine ersichtlich.
Publizierte Events: keine ersichtlich (Benachrichtigungen laufen separat, nicht split-spezifisch).

## `BankAccountCardViewModel`
Datei: `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| Kartenfeld `Card_Caption_Account_Type` (Zeile 197) | — | `lookupType: "Enum:AccountType"`, `editable: (a.Id == Guid.Empty)` → Kontotyp nur bei Neuanlage wählbar, danach schreibgeschützt |

## `StatementDraftEntryCardViewModel`
Datei: `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntryCardViewModel.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| Kontakt-Ladung (Zeilen 343–353) | — | Lädt den zugeordneten Kontakt via `Contacts_GetAsync`; setzt `_contactIsPaymentIntermediary` (Zeile 350) |
| `SplitSum`-Anzeige (Zeilen 162–169) | — | Bei vorhandenem `SplitSum` werden Kartenfelder `Card_Caption_StatementDrafts_AssignedAmount` (zugeordneter Betrag) und `Card_Caption_StatementDrafts_Difference` (Differenz zum Eltern-Betrag) eingefügt |
| Ribbon-Definition (Zeilen 1034–1098) | — | Split-Aktionen nur wenn `_contactIsPaymentIntermediary`: bei `SplitDraftId != null` die Linked-Aktion `OpenAssignedStatement` (Zeile 1044, navigiert zu `card/statement-drafts/{SplitDraftId}`) und die Aktion `UnassignStatement` (`Ribbon_UnassignStatement`, Zeile 1051 → `UnassignStatementAsync`, sendet `SplitDraftId: null` via `StatementDrafts_SetEntrySplitDraftAsync`, Zeilen 1299–1301); sonst die Aktion `AssignStatement` (`Ribbon_AssignStatement`, Zeile 1056), die Kandidaten lädt (`StatementDrafts_ListOpenAsync`, gefiltert auf `DraftId != aktuell && DetectedAccountId == null`, Zeilen 1062–1066) und das `AssignStatementOverlay` als `UiOverlaySpec` öffnet |

## `AssignStatementOverlay`
Datei: `FinanceManager.Web\Components\Shared\AssignStatementOverlay.razor`

| Bereich | Kurzbeschreibung |
|---------|------------------|
| Kandidatenliste (Zeile 51 ff.) | Übernimmt die vom ViewModel gelieferten `Candidates` |
| Zuordnung (Zeilen 64–65) | Sendet `StatementDraftSetSplitDraftRequest(selectedId)` via `IApiClient.StatementDrafts_SetEntrySplitDraftAsync`; anschließend Erfolgs-Callback |

## `SavingsPlanCardViewModel`
Datei: `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlanCardViewModel.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| Laden verknüpfbarer Konten (Zeile 234) | — | `LinkableAccounts` enthält nur Konten mit `Type == AccountType.Savings` → `CreditCard`- und `Giro`-Konten sind in der UI nicht verknüpfbar; serverseitig wirft `SavingsPlanAccountLinkService.AddLinkAsync` für Nicht-`Savings`-Konten (`ArgumentException`) |

## `StatementDraftsController` (REST)
Datei: `FinanceManager.Web\Controllers\StatementDraftsController.cs`

| Endpunkt | Kurzbeschreibung |
|----------|------------------|
| `GetEntryAsync` (Zeile ~456) | Liefert `StatementDraftEntryDetailDto` inkl. `SplitSum` via `GetSplitGroupSumAsync`, wenn `entry.SplitDraftId != null` |
| `SetEntrySplitDraftAsync` (Zeile 658) | `PUT`-Endpunkt für die Split-Zuordnung; Antwort `StatementDraftSetEntrySplitDraftResultDto` mit aktualisierter `SplitSum`/`Difference` |
| `SaveEntryAllAsync` (Zeilen 1004–1018) | Sammel-Speicherpfad: wertet `SplitDraftId`/`ClearSplit` aus und delegiert an `IStatementDraftService.SetEntrySplitDraftAsync` |

## MCP-Tools (`FinanceManager.Web/Mcp/Tools/`) — Spiegelung der Regeln

| Tool | Kurzbeschreibung |
|------|------------------|
| `FmStatementDraftValidateTool` (Zeilen 206–234) | Findings `MCP_SPLIT_UNRESOLVED` (Zeile 214 — Zeile mit `SplitDraftId` auf unbekannten/unzulässigen Entwurf), `MCP_SPLIT_SUM_MISMATCH` (Zeile 219), `MCP_CARD_REQUIRES_PARENT` (Zeile 234, wenn `detectedAccount.Type == CreditCard` und kein Eltern-Verweis) |
| `FmStatementDraftPrepareBookingTool` (Zeilen 160–165) | Blocker `cardRequiresParent` bei `CreditCard`-Entwurf ohne Eltern-Split |
| `FmStatementDraftBookTool` (Zeilen 65, 148–157) | `Err_StatementDraft_CardRequiresParent` (`CardRequiresParentCode`) für Commit wie Buchung auf Karten-Entwürfen |
| `FmStatementDraftAnalyzeTool` (Zeilen 482–517) | `requiresParentEntry`-Flag + `parentEntryHint` bei `CreditCard`-Entwurf ohne `IsSplitDraft` |
| `FmStatementDraftCompleteTool` (Zeilen 457–468, 593–596) | Feld-Fill `SplitDraftId` mit gleicher Prüfkette wie `SetEntrySplitDraftAsync` (gleiche `UploadGroupId` und Nicht-`CreditCard`-Kontozuordnung werden abgelehnt, Zeilen 459–468); Anwendung über `IStatementDraftService.SetEntrySplitDraftAsync` |
| `FmStatementDraftEditTool` (Zeile 660) | `EntryResult` projiziert `splitDraftId` je Zeile; `assignAccount` läuft über `SetAccountAsync` mit dessen Split-Kind-Regel |
| `FmAccountsManageTool` (Zeile 105) | `accountType`-Argument erlaubt alle `AccountType`-Werte inkl. `CreditCard` |

## Bereits dokumentierte MCP-Regel (`Docs/help/mcp-server/`)

- `beschreibung.md:143` — Einschränkung: Karten-Entwürfe buchbar nur indirekt als Split einer Giro-Auszugszeile.
- `business-rules.md:156-166` — Regel „Kreditkarten-Abrechnungen buchen nur indirekt" inkl. `assignAccount`-Einschränkung.
- `api.md:85,167-168` — `fm_accounts_manage`-`accountType` inkl. `CreditCard`; Fehler `Err_StatementDraft_CardRequiresParent`, `Err_ValidationFailed` (verbotene Konto-Zuordnung auf Split-Kind).
- `datenmodell.md:37` — `AccountTypesCsv` mit allen drei Werten.
