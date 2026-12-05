# Bestandsaufnahme: Status-Spalte der Kontoauszug-Eintragstabelle (Issue #641)

Analysiert wurde die Eintragstabelle eines Kontoauszug-Entwurfs (`StatementDraftEntriesListViewModel`), bezogen auf die Anforderung, dass die Desktop-Status-Spalte den lokalisierten Statustext statt des rohen Enum-Namens anzeigt (siehe [requirement.md](requirement.md)).

## Zusammenfassung

- **Desktop-Status-Zelle nutzt den Rohwert:** `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntriesListViewModel.cs`, Zeile 615: `new ListCell(ListCellKind.Text, Text: i.Status.ToString(), Muted: isMuted)`. Die Anforderung bestätigt sich.
- **Lokalisierungshelfer vorhanden:** `BuildStatusText(...)` (Zeile 742–743, `private static`) ruft `EnumDisplayTexts.GetText(status, localizer)` auf. Die Methode wird nur einmal genutzt, in `BuildMobileRows` (Zeile 686).
- **Vorbild Postenart-Spalte:** Zeile 614 nutzt `BuildPostingTypeText(i.PostingType, L)` (Zeile 739–740, `internal static`). Die Postenart-Spalte ist mit drei Tests abgedeckt.
- **Mobile Statuszeile:** `BuildMobileRows` (Zeile 682–688) zeigt die Statuszeile nur bei `item.Status == StatementDraftEntryStatus.Open`. Die Einschränkung ist im Code umgesetzt; eine Entscheidung zu den anderen Werten ist in der Anforderung offen.
- **Enum:** `StatementDraftEntryStatus` in `FinanceManager.Shared/Dtos/Statements/StatementDraftEntryStatus.cs` (Zeilen 6–16) mit den Werten `Open` (0), `Announced` (1), `Accounted` (2), `AlreadyBooked` (3). Details: [Enums](inventory/enums.md).
- **Ressourcenschlüssel vollständig:** `EnumType_StatementDraftEntryStatus_{Open, Announced, Accounted, AlreadyBooked}` ist in `Pages.resx`, `Pages.de.resx` und `Pages.en.resx` für alle vier Werte vorhanden (Zeilen 1308–1318). Deutsch: Offen, Angekündigt, Kontiert, Bereits gebucht. Englisch bzw. Standard: Open, Announced, Accounted, Already booked.
- **Querschnitt:** Die Anforderung ändert keine projektweite Konvention. Ein Querschnittsdokument entfällt.
- **Eintragskarte als Vergleich:** `StatementDraftEntryCardViewModel.cs` (Zeile 84–85) löst den Status direkt über den Localizer mit dem Schlüssel `EnumType_StatementDraftEntryStatus_{Status}` auf, nicht über `EnumDisplayTexts`.
- **Tests zur Statusspalte:** Keine. Die Tests prüfen die Postenart-Spalte (`StatementDraftEntriesListViewModelTests`) und die mobile Statuszeile für `Open` und die Muted-Darstellung bei `AlreadyBooked` (`StatementDraftsViewModelTests.EntriesList_BuildsMobileRows_ForStatementDraftInformation`). Der Test-Localizer gibt Schlüssel zurück, daher prüft `Contains("Open")` den Enum-Namen, nicht den lokalisierten Text.
- **Test-Ausgangszustand:** Unit-Suite (`FinanceManager.Tests`) 3126 bestanden, 0 fehlgeschlagen. Integrationssuite 203 bestanden, 0 fehlgeschlagen. Die E2E-Suite hat keinen abgeschlossenen Lauf; ihr Ergebnis ist unbekannt. Ein Argumentfehler im ersten Unit-Lauf ist als Fehlstart dokumentiert und wurde wiederholt. Details und Nachweise: [Tests](inventory/tests.md).
- **Verbleibende Testlücke:** Die Desktop-Status-Spalte ist durch keinen Test abgedeckt. Die bestehenden Tests verwenden einen Test-Localizer, der Schlüssel zurückgibt. Eine Prüfung des lokalisierten Textes braucht eine Map wie `MapLocalizer<T>` (vorhanden in `StatementDraftEntriesListViewModelTests`).
- **Enum-Coverage:** `FinanceManager.Tests/Common/EnumCoverageTests.cs` führt `StatementDraftEntryStatus` nicht auf. Die Anforderung ändert keine Enum-Mitglieder.

## Details

- [Datenmodell](inventory/models.md) — `StatementDraftEntryItem` mit `Status` und `PostingType`.
- [Logik](inventory/logic.md) — `StatementDraftEntriesListViewModel` (`BuildRecords`, `BuildMobileRows`, `BuildPostingTypeText`, `BuildStatusText`) und `EnumDisplayTexts`.
- [Enums](inventory/enums.md) — `StatementDraftEntryStatus`.
- Interfaces: Nicht betroffen. Es gibt keine Interface-Änderung im Umfeld der Anforderung.
- Querschnitt: Nicht zutreffend (keine projektweite Konventionsänderung).
- [Tests](inventory/tests.md) — Test-Ausgangszustand, Testläufe mit Nachweisen unter `inventory/test-results/`, bestehende Testklassen und Hilfsmethoden.

### Fundstellen (Kurzübersicht)

| Stelle | Datei | Zeile |
|--------|-------|-------|
| Desktop-Status-Zelle (`i.Status.ToString()`) | `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntriesListViewModel.cs` | 615 |
| Postenart-Zelle (Vorbild) | dieselbe Datei | 614 |
| `BuildRecords` (Kopf, `L`, Spalten, Records) | dieselbe Datei | 578–621 |
| `isMuted`-Berechnung | dieselbe Datei | 603 |
| Mobile Statuszeile (nur `Open`) | dieselbe Datei | 682–688 |
| `BuildPostingTypeText` | dieselbe Datei | 739–740 |
| `BuildStatusText` | dieselbe Datei | 742–743 |
| `EnumDisplayTexts.GetText` | `FinanceManager.Web/ViewModels/Common/EnumDisplayTexts.cs` | 23–40 |
| Enum-Definition | `FinanceManager.Shared/Dtos/Statements/StatementDraftEntryStatus.cs` | 6–16 |
| Ressourcen (de/en/Standard) | `FinanceManager.Web/Resources/Pages*.resx` | 1308–1318 |
| Eintragskarte (Vergleich) | `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntryCardViewModel.cs` | 84–85 |

### Signaturen und Aufrufe

- `private static string BuildStatusText(StatementDraftEntryStatus status, IStringLocalizer<Pages> localizer)`
- `internal static string BuildPostingTypeText(BankPostingType postingType, IStringLocalizer<Pages> localizer)`
- In `BuildRecords()` steht `var L = ServiceProvider.GetRequiredService<IStringLocalizer<Pages>>();` (Zeile 580). `L` ist eine Instanz von `IStringLocalizer<Pages>`.
- `BuildMobileRows(...)` erhält den Localizer als Parameter `localizer` und ruft `BuildStatusText(item.Status, localizer)` auf.
- Der Aufruf der Postenart erfolgt als `BuildPostingTypeText(i.PostingType, L)` innerhalb des Lambda in `Items.Select(...)`.

### Offene Punkte aus der Anforderung (Fakten, keine Entscheidung)

- Mobile Statuszeile ist aktuell auf `Open` beschränkt (Zeile 682). Der Code-Stand ist bekannt; die Entscheidung über `Announced`, `Accounted`, `AlreadyBooked` liegt beim Umsetzungsschritt.
- Die Desktop-Zelle nutzt `Muted: isMuted` wie die übrigen Zellen. Bei `AlreadyBooked` ist die mobile Statuszeile nicht vorhanden, daher gibt es dort keine gedämpfte Statuszeile.
- Ressourcen für alle vier Werte existieren (siehe oben).
- Testzugriff: `BuildStatusText` ist `private static` und damit aus Tests nicht direkt aufrufbar. Die Zellen sind über die Records-Ausgabe prüfbar, wie `StatementDraftsViewModelTests` mit `LoadEntryRecordsAsync` und `RecordForEntry` vorführt.

### Nicht abgeschlossen

- Die E2E-Suite (`FinanceManager.Tests.E2E`) ist im Ausgangszustand nicht abgeschlossen. Der Lauf lieferte nach dem Start keine Ausgabe mehr und hatte nach rund acht Minuten keinen Exit-Code. Der Prozess wurde nicht beendet. Das Protokoll liegt unter `inventory/test-results/e2e-run1-console.txt`.
