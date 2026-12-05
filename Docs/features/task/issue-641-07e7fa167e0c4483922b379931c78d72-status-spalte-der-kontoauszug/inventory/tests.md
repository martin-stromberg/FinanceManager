## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt (mit Zeitzone): Erster Lauf ab 2026-12-05T11:20:31+01:00; Lauf-Zeitstempel je Suite in `test-results/*-start.txt`.
- Branch und Commit-ID: `task/issue-641-07e7fa167e0c4483922b379931c78d72-status-spalte-der-kontoauszug`, Commit `aebc9bcf550f5283b8c5741c59b33cc1d3d5101d`.
- Uncommittete Änderungen im getesteten Stand: Keine am Produktivcode oder an Tests. Untracked ist nur der Dokumentationsordner `Docs/features/task/issue-641-07e7fa167e0c4483922b379931c78d72-status-spalte-der-kontoauszug/` (Git-Status zu Beginn; Pfadschreibweise `Docs` bzw. `docs` ist auf dem Dateisystem nicht case-sensitiv). Git-Status vor dem Lauf: `test-results/unit-run1-git-status.txt`.
- Testumgebung und Runtime-/SDK-Versionen: .NET SDK 11.0.100 (`dotnet --list-sdks`, Pfad `C:\Program Files\dotnet`), `global.json` mit Test-Runner `Microsoft.Testing.Platform`, Zielframework `net10.0`, Konfiguration `Debug`, Betriebssystem Windows 11 Pro. Der Lauf verwendet die Option `--no-restore` nach einer vorherigen Wiederherstellung.
- Ermittelte Testsuiten und Quellen der Testbefehle: `.github/workflows/staging-ci.yml` und `.github/workflows/pr-staging-ci.yml` (Zeilen 142–156 bzw. 161–181). Die Suiten sind `FinanceManager.Tests` (ohne `Category=OsInterface`), `FinanceManager.Tests.Integration` und `FinanceManager.Tests.E2E`. Der Release-Workflow (`release.yml`, Zeilen 94–95) führt dieselben Suiten aus, E2E dort nicht.

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| unit-run1 (Fehlstart, Argumentfehler) | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj -c Debug --logger "trx;LogFileName=unit-run1.trx" --results-directory <inventory/test-results> -- --filter-not-trait "Category=OsInterface"` | Projektwurzel | 5 | 0 (unbekannt, kein Testlauf) | 0 | 0 | [Konsole](test-results/unit-run1-console.txt) |
| unit-run2 | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-restore -c Debug --results-directory <inventory/test-results> -- --filter-not-trait "Category=OsInterface" --report-xunit-trx --report-xunit-trx-filename unit-run2.trx` | Projektwurzel | 0 | 3126 | 0 | 0 | [Konsole](test-results/unit-run2-console.txt), [TRX](test-results/unit-run2.trx) |
| integration-run1 | `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-restore -c Debug --results-directory <inventory/test-results> -- --report-xunit-trx --report-xunit-trx-filename integration-run1.trx` | Projektwurzel | 0 | 203 | 0 | 0 | [Konsole](test-results/integration-run1-console.txt), [TRX](test-results/integration-run1.trx) |
| e2e-run1 | `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-restore -c Debug --results-directory <inventory/test-results> -- --report-xunit-trx --report-xunit-trx-filename e2e-run1.trx` | Projektwurzel | unbekannt (kein Exit-Code im Protokoll) | unbekannt | unbekannt | unbekannt | [Konsole, unvollständig](test-results/e2e-run1-console.txt) |

Hinweise zu den Läufen:
- `unit-run1` ist ein Fehlstart: Die Option `--logger` (VSTest-Syntax) wird vom Microsoft.Testing.Platform-Runner nicht unterstützt. Der Lauf hat keine Tests ausgeführt. Der Lauf wurde mit den CI-Argumenten (`--report-xunit-trx`) als `unit-run2` wiederholt. Der Fehlstart bleibt als Nachweis erhalten.
- `unit-run2`: Alle 3126 Tests der Suite `FinanceManager.Tests` bestanden (Dauer 42,5 s). Die Ausführung `Category=OsInterface` ist per Filter ausgeschlossen, wie in CI. Die Anzahl der ausgeschlossenen Tests ist nicht ermittelt.
- `integration-run1`: Alle 203 Tests bestanden (Dauer 5 min 45 s).
- `e2e-run1`: Der Lauf wurde gestartet (ab 11:27:49+01:00). Nach über acht Minuten ohne weitere Ausgabe nach dem Build-Hinweis (letzter Eintrag 11:28) ist er ohne Exit-Code geblieben. Ein Ergebnis liegt nicht vor. Die Ursache (z. B. Playwright-Browser oder Hosting der E2E-Umgebung) ist nicht ermittelt. Der Lauf ist daher als unvollständig zu werten; die Aussage über E2E-Tests ist offen.

### Nachgewiesene bestehende Testfehler

Keine. In den abgeschlossenen Läufen `unit-run2` und `integration-run1` ist kein Testfall fehlgeschlagen. Für die E2E-Suite gibt es keinen abgeschlossenen Lauf und daher keinen Nachweis.

### Testlücken und Ausführungsprobleme

- **E2E-Suite:** Kein abgeschlossener Lauf (siehe oben). Der Lauf ist nicht als Erfolg oder Fehlschlag zu werten.
- **Fehlstart `unit-run1`:** Argumentfehler des Testrunners (Exit-Code 5), kein Testfehler. Der Fehler liegt im Befehl und nicht im Produktivcode.
- **Ausgeschlossene Tests:** Tests mit `Category=OsInterface` sind im Unit-Lauf per Filter ausgeschlossen und daher nicht ausgeführt. Ihre Anzahl und ihr Ergebnis sind unbekannt.
- **Restore:** Die Läufe nach `unit-run1` verwenden `--no-restore`. Die Paketwiederherstellung erfolgte beim ersten Lauf implizit; ein frisches Restore ist nicht geprüft.
- **Abdeckung der Statusspalte:** Für die Desktop-Status-Spalte gibt es keinen bestehenden Test. Die vorhandenen Tests prüfen nur die Postenart-Spalte und die mobile Statuszeile (siehe unten).
- **Fluent-Assertions-Hinweis:** Die Testläufe geben einen Lizenzhinweis aus. Dieser beeinflusst die Ergebnisse nicht.

## Testklassen

### `StatementDraftEntriesListViewModelTests` (`FinanceManager.Tests/ViewModels/StatementDraftEntriesListViewModelTests.cs`)
- `BuildPostingTypeText_Unspecified_ReturnsEmpty` — `BankPostingType.Unspecified` ergibt leeren Text.
- `BuildPostingTypeText_UsesLocalizedResource` — Definierte Postenarten liefern den lokalisierten Ressourcentext (`EnumType_BankPostingType_*`).
- `BuildPostingTypeText_FallsBackToEnumName` — Ohne Ressource wird der Enum-Name zurückgegeben.
- `EntryItem_NavigateUrl_PointsToEntryCard` — `GetNavigateUrl()` zeigt auf die Eintragskarte.

Die Klasse verwendet den lokalen Test-Localizer `MapLocalizer<T>` (Schlüssel-Wert-Map, unbekannte Schlüssel melden `ResourceNotFound`). Der Zugriff auf `BuildPostingTypeText` erfolgt direkt, da die Methode `internal static` ist. `BuildStatusText` ist dagegen `private static` und nicht direkt testbar.

### `StatementDraftsViewModelTests` (`FinanceManager.Tests/ViewModels/StatementDraftsViewModelTests.cs`)
Relevante Tests für die Eintragstabelle:
- `EntriesList_BuildsMobileRows_ForStatementDraftInformation` (Zeile 431) — Prüft u. a. für `AlreadyBooked` gedämpfte Zellen und dass der Text `AlreadyBooked` nicht in den mobilen Texten vorkommt. Für den `Open`-Eintrag wird `Contains("Open")` in den mobilen Texten geprüft.
- `EntriesList_MobileRows_PutDateAndAmountIntoTwoColumnBlock` (Zeile 490) — Prüft die Zweispalten-Darstellung von Datum und Betrag in der mobilen Ansicht.
- `Initialize_Loads_First_Page`, `LoadMore_Accumulates_And_Stops_When_Less_Than_PageSize`, `DeleteAll_Clears_And_Resets`, `Upload_Returns_FirstDraftId`, `Classify_Starts_And_Completes_Reloads`, `Booking_Starts_Status_Updates_And_Completes` — Listen-, Upload- und Statusfluss des Entwurfs-ViewModels (keine Statusspalte).

Hinweis zur Wirkung des Test-Localizers: `TestStringLocalizer<T>` gibt für unbekannte Schlüssel den Schlüssel selbst zurück. `EnumDisplayTexts.GetText` erkennt dies und fällt auf den Enum-Namen zurück. Die Assertion `Contains("Open")` prüft daher den Enum-Namen und keinen lokalisierten Text.

### Weitere Tests mit Bezug zu `StatementDraftEntryStatus` (nur Verwendung, keine Darstellungsprüfung)
- `FinanceManager.Tests/ViewModels/StatementDraftCardViewModelTests.cs` — Sperr- und Bearbeitungslogik für `AlreadyBooked` (Zeilen 395–451).
- `FinanceManager.Tests/ViewModels/StatementDraftEntryCardViewModelTests.cs` — Eintragskarte (Status als Konstruktorparameter, Zeile 55).
- `FinanceManager.Tests/Common/EnumCoverageTests.cs` — Vollständigkeitstest für Enum-Mitglieder (gemäß `AGENT.md`). Der Enum `StatementDraftEntryStatus` ist dort nach Suche nicht aufgeführt. Die Anforderung ändert keine Enum-Mitglieder.
- `FinanceManager.Tests.E2E/Tests/StatementDrafts/StatementDraftQuickEditValueTakeoverE2ETests.cs` — E2E-Tests mit Status `AlreadyBooked` (Zeilen 245, 612–676). Nicht ausgeführt, siehe Testlücken.

## Hilfsmethoden

### `StatementDraftsViewModelTests` (Hilfsmethoden in derselben Klasse)
- `Entry(...)` (Zeile 64) — Erzeugt `StatementDraftEntryDto` mit Status, Kontakt, Empfänger, Wertpapier u. a.
- `DraftDetail(...)` (Zeile 96) — Erzeugt `StatementDraftDetailDto` mit Kontakt-, Sparplan- und Wertpapiernamen sowie Bank- und Eigenkontakt.
- `LoadEntryRecordsAsync(...)` (Zeile 125) — Lädt das ViewModel und liefert die `ListRecord`-Liste.
- `MobileRows(...)`, `MobileTexts(...)` (Zeilen 149–161) — Liefern mobile Zeilen bzw. nicht leere Texte der mobilen Zellen.
- `RecordForEntry(...)` (Zeile 163) — Sucht den Datensatz per Eintrags-ID.

### `TestStringLocalizer<T>` (`FinanceManager.Tests/ViewModels/StatementDraftsViewModelTests.cs`, Zeile 512)
- Gibt den Schlüssel als Wert zurück; einzige feste Übersetzung ist `List_Th_Contact` → `Kontakt`.

### `MapLocalizer<T>` (privat in `StatementDraftEntriesListViewModelTests`)
- Schlüssel-Wert-Map; unbekannte Schlüssel liefern `ResourceNotFound`.
