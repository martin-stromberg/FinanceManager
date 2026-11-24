# Tests — Schritt 2 (MT940)

Testinfrastruktur, Schritt-1-Testmuster und der für diese Inventur geführte Ausgangslauf.

## 1. Umgebung / Befehle

| Merkmal | Wert |
|---------|------|
| Branch | `task/issue-563-b48994a1984a498cac0092d32f377e59-unterstuetzung-der-exporte-der-schritt-2-mt940` |
| HEAD | `4d55ef72` (Merge `0c43cf5e`, Feature-Commit `130c44ff`) |
| `dotnet --version` | 11.0.100 |
| `global.json` | nur `{ "test": { "runner": "Microsoft.Testing.Platform" } }` |
| Testprojekt-Frameworks | `net10.0` |
| Test-Runner | **Microsoft.Testing.Platform** — `dotnet test`-Aufrufe **ohne** `--logger`; Runner-Argumente hinter `--` (z. B. `-- --report-trx --filter …`). `--filter "FullyQualifiedName~X"` wird von `dotnet test` an MTP weitergereicht (funktioniert, s. §3). |

Suite-Befehle (analog CI, siehe Projekt-Inventur `tests.md` §2):

- Unit: `dotnet test FinanceManager.Tests [--filter "FullyQualifiedName~Statement"]`
- Integration: `dotnet test FinanceManager.Tests.Integration`
- E2E: `dotnet test FinanceManager.Tests.E2E` — Playwright/Chromium erforderlich; `PlaywrightWebAppFixture` startet echten `FinanceManager.Web`-Prozess mit temporärer SQLite-DB; in CI `continue-on-error: true`. Schritt-1-E2E-Tests liefen über dasselbe `PlaywrightCollection`-Fixture wie `HomeMassImportPlaywrightTests`.

## 2. Schritt-1-Testmuster (für MT940 zu spiegeln)

| Datei | Zweck / Muster |
|-------|----------------|
| `FinanceManager.Tests/Statements/Sparkasse_Csv_StatementFileTests_Load.cs` | `Load`-Erkennung: Positivfälle je Variante, Negativfälle (ING-CSV, Backup-JSON, PDF-Binär, generischer CSV, unquotierter Header), Encoding (CP1252-Umlaute, UTF-8-BOM, UTF-16-LE-BOM) und `StatementFileFactory`-Auflösung **in Produktivreihenfolge** (`CreateProductionOrderFactory` :243–256 — neue Typen hier ebenfalls appended). Für MT940: `Sparkasse_MT940_StatementFileTests_Load` mit Positivdatei, Negativfällen (Sparkasse-CSV, ING-CSV, Backup, beliebiger Text ohne Tags, PDF-Bytes) + Factory-Auflösung in beide Richtungen. |
| `FinanceManager.Tests/Statements/Sparkasse_CSV_StatementFileParserTests_FieldMapping.cs` | Feldmapping-Assertions je Movement. Für MT940: `:61:`-Zerlegung, `C`/`D`-Vorzeichen, `:86:`-Unterfelder inkl. Umbruch, IBAN-Ableitung aus `:25:`. |
| `FinanceManager.Tests/Statements/Sparkasse_CSV_StatementFileParserTests_Filtering.cs` | Skip-Semantik (nur „Umsatz gebucht", malformed → `null`). Für MT940: `N…`-Codes ohne Umsatzcharakter, Saldenzeilen, Beschädigtes → `null`, optionale `:86:`-Felder fehlen → Satz trotzdem. |
| `FinanceManager.Tests/Statements/Sparkasse_CSV_StatementFileParserTests_Grouping.cs` | Mehr-Result-Gruppierung je `Auftragskonto` + `EntryNumber`-Reihenfolge. Für MT940: Mehrblock-Datei → **ein** Result mit allen Umsätzen in Dateireihenfolge. |
| `FinanceManager.Tests/Statements/StatementDraftServiceTests_SparkasseCsv.cs` | End-to-End `CreateDraftAsync` mit In-Memory-SQLite (`SqliteConnection("DataSource=:memory:")`), manuell registriertem `IStatementFile`+`IStatementFileParser` über `ServiceCollection` (:54–63), `NullLogger`, Stubs (`StubAccountService`); Draft-Erzeugung, IBAN-Kontoerkennung, `AlreadyBooked`-Markierung gegen bestehende `StatementEntries`. Für MT940: gleicher Aufbau; zusätzlich IBAN-Ableitung→Auto-Zuordnung (`DE60400501500454091869`) und kein-Konto-Fall. |
| `FinanceManager.Tests/Statements/MassImportOrchestratorTests.cs`:283–338 | `ProcessAsync_ShouldReportAccountStatement_WithBankSparkasse_*`: gemockte `IStatementFileFactory` liefert den echten geladenen Typ; Assertion `ServiceKey=="sparkasse"`, `ServiceDisplayName=="Sparkasse"` — direkt für `Sparkasse_MT940_StatementFile` spiegelbar. |
| `FinanceManager.Tests/Statements/StatementParserAdapterTests.cs` | Konvention „`null` bei Fremdformat" + private Inline-`IStatementFile`-Fakes (`FakeLineStatementFile` :25–32) — für Parser-Tests ohne Dateityp-Laden nutzbar; MT940-Negativfälle (Text ohne SWIFT-Tags, ING-CSV) gehören hier bzw. in die Parser-Testklasse. |
| `FinanceManager.Tests.E2E/Tests/Import/SparkasseCsvImportPlaywrightTests.cs` | E2E-Muster: echter Upload über `#Import input[type=file]` der Startseite, `.import-success`, href-Assertion **`card/statement-drafts/` ohne führenden Slash** (:93), Draft-Inspektion via `BrowserApiHelper.GetJsonAsync` (`/api/statement-drafts/{id}?headerOnly=false`), Buchung via `/book?forceWarnings=…` mit 428-Retry (:253–264), Duplikat-Test via `PostMultipartAsync` auf `/api/statement-drafts/upload`, Fremdformat → `.mass-import-dialog`. Für MT940 analog (`SparkasseMt940ImportPlaywrightTests`): Upload der Belegstruktur, 3 Entries über drei Monate, Auto-Kontozuordnung via abgeleiteter IBAN, Re-Import → `AlreadyBooked`, Fremd-Textdatei → Review-Dialog. |

Konventionen: Testinhalte **inline** im Testcode (keine Fixture-Dateien); `[Fact]`/`[Theory]` (xUnit),
FluentAssertions in E2E, xUnit-`Assert` in Unit; XML-Doc-Kommentar je Testklasse/Methode.

## 3. Geführter Ausgangslauf (diese Inventur)

Befehl: `dotnet test FinanceManager.Tests --filter "FullyQualifiedName~Statement"` (Repo-Root, 2026-11-24)

| Ergebnis | Wert |
|----------|------|
| Gesamt | **296** |
| Erfolgreich | 296 |
| Fehlgeschlagen | **0** |
| Übersprungen | 0 |
| Dauer | ~36 s |
| Statuszeile | „Testlaufzusammenfassung: Bestanden!" |

Der Filter deckt alle `*Statement*`-Tests ab — darunter die kompletten Schritt-1-CSV-Suiten
(`Sparkasse_Csv_StatementFileTests_Load`, `Sparkasse_CSV_StatementFileParserTests_*`,
`StatementDraftServiceTests_SparkasseCsv`) sowie `StatementParserAdapterTests`,
`MassImportOrchestratorTests`, `StatementDraft*Tests`. Ausgangszustand für Schritt 2: **grün**.

## 4. Projekt-Baseline (aus Projekt-Inventur, nicht neu vermessen)

Stand `776ab2db` (vor Schritt 1), `Docs/projects/…/inventory/tests.md` §4:

| Suite | Ergebnis |
|-------|----------|
| `FinanceManager.Tests` | 2511 / 0 / 0, Exit 0 (~50 s) |
| `FinanceManager.Tests.Integration` | 179 / 0 / 0, Exit 0 (~7 m 18 s) |
| `FinanceManager.Tests.E2E` | 176 ausgeführt: 167 bestanden / **9 fehlgeschlagen** (Playwright-Timeouts/Locator; kein Import-Parser-Fehler) |

Schritt 1 fügte 34 `[Fact]`-/`[Theory]`-Methoden in den fünf neuen Unit-Testklassen (plus
`InlineData`-Ausprägungen) sowie einen `MassImportOrchestratorTests`-Fall und 4 E2E-Tests hinzu —
Zwischenstand ~2553 Unit-Tests (der geführte `~Statement`-Filterlauf oben deckt 296 davon ab).
Die **9 bekannten E2E-Baseline-Fehler** (Details Projekt-Inventur `tests.md` §4.3) sind
für Schritt 2 weiterhin Referenz — insbesondere `HomeMassImportPlaywrightTests.UploadIngCsvNewFormat_…`
mit der href-Assertion `/card/statement-drafts/` (führender Slash) als dokumentiertem Baseline-Fehler;
neue MT940-E2E-Tests müssen die Schreibweise **ohne** führenden Slash (`card/statement-drafts/…`) nutzen
(`SparkasseCsvImportPlaywrightTests.cs`:93 ist das korrekte Vorbild).

## 5. E2E-Ausführungsmodus

- `[Collection(PlaywrightCollection.CollectionName)]` + `PlaywrightWebAppFixture` (DI-ctor-Injection);
  `await _fixture.CreateSessionAsync()` liefert `session.Page`.
- Auth/Seed: `AuthGateway(page, _fixture.BaseUrl).LoginAsync`, `TestUserSeeder(_fixture.DatabasePath).EnsureUserAsync`/`EnsureSelfContactAsync`, `AccountsApiSeedHelper(page).CreateAccountAsync(name, iban)`.
- Datei-Upload im UI-Weg: Temp-Datei in `%TEMP%`, `SetInputFilesAsync` auf `#Import input[type=file]`;
  API-Weg: `BrowserApiHelper.PostMultipartAsync<StatementDraftUploadResult>(page, "/api/statement-drafts/upload", fileName, contentType, bytes)` — für `.TXT` z. B. `text/plain`.
- Bekannte Falle: E2E-Browser muss installiert sein (Playwright Chromium); Parallelstart während eines
  laufenden E2E-Laufs scheiterte am DLL-Lock (`MSB3027`, dokumentiert in Projekt-Inventur).
