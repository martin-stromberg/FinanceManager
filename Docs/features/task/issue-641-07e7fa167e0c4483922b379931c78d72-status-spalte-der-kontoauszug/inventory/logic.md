## `StatementDraftEntriesListViewModel`
Datei: `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntriesListViewModel.cs` (1093 Zeilen, intern, sealed; erbt von `BaseListViewModel<StatementDraftEntryItem>`)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `GetPostingTypeText(StatementDraftEntryItem)` | `public` | Delegiert an `BuildPostingTypeText` (Zeile 48–51). |
| `IsRowEditable(object)` | `public override` | Zeilen mit `AlreadyBooked` oder `IsAnnounced` sind nicht editierbar (Zeile 73–78). |
| `BuildRecords()` | `protected override` | Erzeugt `Columns` (Zeile 581–591) und `Records` (Zeile 593–621). Lokales `L` aus `ServiceProvider` (Zeile 580). Desktop-Zellen Zeile 605–616; Status-Zelle Zeile 615 `i.Status.ToString()`; `isMuted` Zeile 603. |
| `BuildMobileRows(...)` | `private` | Baut mobile Zeilen; Statuszeile nur bei `item.Status == Open` (Zeile 682–688). |
| `BuildSecurityText(...)` | `private static` | Wertpapiertext mit Transaktionsart (Zeile 716–730). |
| `BuildPostingTypeText(BankPostingType, IStringLocalizer<Pages>)` | `internal static` | `EnumDisplayTexts.GetText(..., emptyWhenUnspecified: true)` (Zeile 739–740). Vorbild für die Status-Spalte. |
| `BuildStatusText(StatementDraftEntryStatus, IStringLocalizer<Pages>)` | `private static` | `EnumDisplayTexts.GetText(status, localizer)` (Zeile 742–743). Bisher nur in `BuildMobileRows` (Zeile 686) aufgerufen. |
| `ResolveLabel(...)` | `private static` | Liefert lokalisiertes Label oder Fallback (Zeile 745–751). |
| `ApplyValidationMessages(DraftValidationResultDto?)` | `public` | Übersetzt Validierungsmeldungen je Eintrag (Zeile 753 ff.). |

Abonnierte Events: keine gefunden.
Publizierte Events: keine gefunden.

Querverweise:
- `BuildPostingTypeText` wird von `GetPostingTypeText` (Zeile 50) und `BuildRecords` (Zeile 614) aufgerufen.
- `BuildStatusText` wird ausschließlich von `BuildMobileRows` (Zeile 686) aufgerufen.

### Hilfsklasse `EnumDisplayTexts`
Datei: `FinanceManager.Web/ViewModels/Common/EnumDisplayTexts.cs` (`public static class`)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `GetText<TEnum>(TEnum, IStringLocalizer?, bool emptyWhenUnspecified = false)` | `public static` | Schlüssel `EnumType_{Enumname}_{Member}`. Fallback auf den Member-Namen, wenn Ressource fehlt (`ResourceNotFound`), leer ist oder den Schlüssel selbst zurückgibt (Zeile 23–40). |

Aufrufer im Web-Projekt: `StatementDraftEntriesListViewModel` (Postenart, Wertpapiertransaktion, Status), `BasePostingsListViewModel`, `StatementDraftEntryCardViewModel`.

### Verwandte Stelle: `StatementDraftEntryCardViewModel`
Datei: `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntryCardViewModel.cs`, Zeile 84–85
Baut den Status-Text der Eintragskarte direkt über `localizer[$"EnumType_StatementDraftEntryStatus_{entry.Status}"].Value` ohne `EnumDisplayTexts`. Fallback ist `entry.Status.ToString()` nur, wenn kein Localizer verfügbar ist, nicht bei fehlender Ressource.
