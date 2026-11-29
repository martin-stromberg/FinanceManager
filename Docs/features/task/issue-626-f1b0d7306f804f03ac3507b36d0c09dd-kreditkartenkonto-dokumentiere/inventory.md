# Bestandsaufnahme: Kreditkartenkonto dokumentieren (Issue #626)

Bestandsaufnahme des im Code bereits implementierten Kontotyps `AccountType.CreditCard` und des Split-Mechanismus der Kontoauszugsverarbeitung (`SplitDraftId`-Verknüpfung von `StatementDraftEntry`-Zeilen) — als fachliche Quelle für die Dokumentationsergänzung in `Docs/help/` und `README.md` gemäß `requirement.md`. Reine Dokumentationsaufgabe, keine Codeänderung.

## Zusammenfassung

- **`AccountType.CreditCard` ist vollständig implementiert** (`FinanceManager.Shared/Dtos/Accounts/AccountType.cs`, Wert `2`): Konto-Typ inkl. lokalisierter Anzeigenamen (`EnumType_AccountType_CreditCard` in `Pages.de.resx`/`Pages.en.resx`), Auswahl nur bei Neuanlage (`BankAccountCardViewModel.cs:197`, `editable: (a.Id == Guid.Empty)`), Ausschluss von der Sparplan-Verknüpfung (`SavingsPlanCardViewModel.cs:234` + serverseitiger `SavingsPlanAccountLinkService`-Guard).
- **Die Kernregel ist durchgängig im Code verankert:** Karten-Entwürfe werden nie eigenständig gebucht — `CommitAsync` wirft bei `CreditCard`-Zielkonto (`StatementDraftService.cs:1436`), `ValidateCoreAsync` meldet `CARD_REQUIRES_PARENT` (Zeile 1873), `BookCoreAsync` verweigert die Direktbuchung von Split-Kind-Entwürfen (Zeile 2380), und `BookSplitDraftGroupAsync` (Zeile 2753) bucht die gesamte `UploadGroupId`-Gruppe auf das **Eltern-Konto** (Giro), nie auf das Kartenkonto.
- **Der Split-Mechanismus ist vollständig vorhanden:** `StatementDraftEntry.SplitDraftId` (Domäne `StatementDraft.cs:395`, einmalige Zuweisung via `AssignSplitDraft`/`ClearSplitDraft`), Rahmenbedingungen in `SetEntrySplitDraftAsync` (Intermediär-Kontakt Pflicht, `CreditCard`-Konto-Ausnahme, keine Doppelverlinkung, unterschiedliche `UploadGroupId`), Validierungscodes `SPLIT_CYCLE_DETECTED`, `SPLIT_DRAFT_HAS_ACCOUNT`, `SPLIT_AMOUNT_MISMATCH`, `INTERMEDIARY_NO_SPLIT`; UI über Ribbon-Aktionen (`Ribbon_AssignStatement`/`Ribbon_UnassignStatement`/`OpenAssignedStatement`) und `AssignStatementOverlay`; MCP-Spiegelung in allen `FmStatementDraft*`-Tools inkl. `Err_StatementDraft_CardRequiresParent`.
- **Dokumentationsstand ist asymmetrisch:** `Docs/help/mcp-server/` beschreibt die Regeln bereits vollständig und code-konform; `Docs/help/konten-und-buchungen/` nennt `AccountType`-Werte nirgends, `Docs/help/kontoauszuege-und-import/` fehlt `SplitDraftId` im Datenmodell sowie jegliche Split-/Kreditkarten-Regel; `README.md` enthält keinen Hinweis. `Docs/help/sparplaene/` dokumentiert die Savings-only-Verknüpfung bereits.

Test-Ausgangszustand: Unit-Tests **2728/2728**, Integrations-Tests **183/183**, E2E-Tests **225/225** — alle bestanden, keine Fehlschläge (Nachweis und Details: [inventory/tests.md](inventory/tests.md)).

## Details

- [Datenmodell](inventory/models.md) — `Account.Type`, `StatementDraft`/`StatementDraftEntry` (`SplitDraftId`, `UploadGroupId`), `Contact.IsPaymentIntermediary`, Split-relevante DTOs
- [Logik](inventory/logic.md) — `StatementDraftService`-Methoden und Fehlercodes, Ribbon-/Overlay-Fluss, `SavingsPlanCardViewModel`, MCP-Spiegelung
- [Enums](inventory/enums.md) — `AccountType` (`Giro`, `Savings`, `CreditCard`) samt Verwendungsstellen
- [Interfaces](inventory/interfaces.md) — `IStatementDraftService`, `IApiClient`, REST-Endpunkte, MCP-Tool-Oberflächen
- [Dokumentation](inventory/dokumentation.md) — IST-Stand der zu ändernden Hilfe-Dateien und `README.md` inkl. Dokumentationslücken
- [Tests](inventory/tests.md) — Test-Ausgangszustand (Läufe, Nachweise) und bestehende Split-/CreditCard-Testabdeckung
