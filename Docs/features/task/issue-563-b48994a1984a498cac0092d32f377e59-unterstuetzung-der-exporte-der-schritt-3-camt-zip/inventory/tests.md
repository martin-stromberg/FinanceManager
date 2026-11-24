# Tests — Bestandsaufnahme Schritt 3 (camt-ZIP)

## 1. Baseline-Lauf (ausgeführt)

- Befehl: `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --filter "FullyQualifiedName~Statement"`
- Ergebnis: **385 Tests — 385 bestanden / 0 fehlgeschlagen / 0 übersprungen** (~39 s, Exit-Code 0)
- Stand: Branch `task/issue-563-…-schritt-3-camt-zip`, Commit `c32f728dd6f6dbbe76b7cbf3a9c5dc3103153877`; `git status` sauber bis auf untracked Feature-Doku.
- Hinweis: Runner ist Microsoft.Testing.Platform (`global.json` enthält nur `"test": {"runner": "Microsoft.Testing.Platform"}`); der `--filter`-Parameter wird wie gezeigt direkt an `dotnet test` übergeben — **kein `--logger`** (Filter als csproj-Argument funktioniert hier; MTP-Argumente kämen hinter `--`).
- Umgebung: `dotnet` SDK 11.0.x, Zielframework `net10.0`.

Gesamt-Baseline des Projekts (vor Schritt 1, aus Projekt-inventory/tests.md §4): Unit 2511/0/0, Integration 179/0/0, E2E 167/176 mit 9 Playwright-Fehlschlägen (Timeouts/Assertions, best-effort in CI).

## 2. Test-Infrastruktur / Konventionen

| Aspekt | Befund |
|--------|--------|
| Framework | xUnit (`[Fact]`/`[Theory]`/`[InlineData]`), FluentAssertions in E2E/teilweise Unit, Moq für Orchestrator-Tests |
| Setup | In-Memory-SQLite (`new SqliteConnection("DataSource=:memory:")`), `AppDbContext`, `ServiceCollection` mit manueller `IStatementFile`/`IStatementFileParser`-Registrierung in **Produktionsreihenfolge**, `NullLogger<T>` |
| Inhalte | **Inline** — mehrzeilige String-Literale; für ZIP-Tests in `System.IO.Compression`-Streams im Test erzeugt (Requirement: „Inline-XML in im Test erzeugten ZIP-Containern") |
| Zugriff auf Internals | `InternalsVisibleTo` vorhanden (Format-Helper wie `SparkasseMt940Format` `internal static` werden direkt getestet, z. B. `SparkasseMt940FormatTests_Iban.cs`) |
| Factory-Test-Muster | `CreateProductionOrderFactory` (`Sparkasse_MT940_StatementFileTests_Load.cs:280–294`): `ServiceCollection` + alle `IStatementFile` in Produktionsreihenfolge + `StatementFileFactory` |

## 3. Muster aus Schritt 1 + 2 (anzulegende Testklassen analog)

| Ebene | Schritt-2-Muster | Inhalt |
|-------|------------------|--------|
| `*_StatementFileTests_Load` | `Sparkasse_MT940_StatementFileTests_Load.cs` | Signatur-Erkennung positiv/negativ, Fremdformate (CSV, ING, JSON, PDF-Bytes, Klartext), BOM/Encoding, `FactoryLoad_ShouldResolve*` in beide Richtungen |
| `*_StatementFileParserTests_FieldMapping` | `Sparkasse_MT940_StatementFileParserTests_FieldMapping.cs` | vollständige Feld-Mapping-Belege, Vorzeichen, Datums-Edge-Cases, Currency, Period-Header, Parser-Robustheit |
| `*_StatementFileParserTests_Filtering` | `Sparkasse_MT940_StatementFileParserTests_Filtering.cs` | Status-Filter (nur gebucht), überspringbare vs. datei-rejektierende Inhalte |
| `*_StatementFileParserTests_Grouping` | `Sparkasse_MT940_StatementFileParserTests_Grouping.cs` | Block-Zusammenführung, ein Result je Datei (MT940) bzw. Gruppierung je Konto (CSV) |
| `StatementDraftServiceTests_*` | `StatementDraftServiceTests_SparkasseMt940.cs:39–66` | `CreateDraftAsync` e2e in-memory: Draft-Anzahl, `DetectedAccountId` via IBAN, Duplikat-Markierung (`AlreadyBooked`) bei Re-Import |
| `MassImportOrchestratorTests` | `MassImportOrchestratorTests.cs:283–408` | `ProcessAsync` → `AccountStatement` + `("sparkasse","Sparkasse")` via gemockter `IStatementFileFactory` |
| `EnumCoverageTests` | `Common/EnumCoverageTests.cs:243–249` | `ImportFormat_Values` um `Camt` ergänzen (Pflicht, `AGENT.md`) |
| E2E (Playwright) | `FinanceManager.Tests.E2E/Tests/Import/SparkasseMt940ImportPlaywrightTests.cs` | Upload via `page.Locator("#Import input[type=file]").SetInputFilesAsync(tempFile)` auf der Startseite, `.import-success`/`mass-import-dialog`-Assertions, `BrowserApiHelper.PostMultipartAsync` für API-Uploads, `BookDraftAsync` mit 428-Retry, Re-Import-Duplikattest |

## 4. camt-spezifische Test-Lücken (Requirement-Abdeckung)

Neu zu belegen (Muster an Schritt 1/2 anlehnen):

- `Load`-Ebene: PK-Signatur + camt-Namespace positiv (v2 **und** v8); negativ: Backup-ZIP (`backup.ndjson`-Eintrag), Fremd-ZIP, leeres ZIP, kaputtes Archiv, ZIP mit Fremd-XML, Nicht-ZIP-Dateien aller Bestandsformate. Factory-Auflösung in beide Richtungen.
- Parser-Ebene: beide Namespaces inkl. `Sts`-/`BICFI`-/`Pty`-Varianten, Multi-Report-Merge je Konto, IBAN-Gruppierung, `BOOK`-Filter, `CRDT`/`DBIT`-Vorzeichen, fehlende optionale Elemente (`Refs`, `RltdPties`, `ValDt`, `AddtlNtryInf`), `null` bei keinem gebuchten `Ntry`, Schutzlimit-Verletzungen (Eintragszahl, Größe, Ratio), Größen-Metadaten-Mismatch.
- Service-Ebene: ein Draft je Archiv (3 Umsätze), `DetectedAccountId` über `DE60400501500454091869`, Re-Upload → `AlreadyBooked` (Subject-Determinismus).
- Massenimport: „Sparkasse"-Anzeige.
- Enum: `ImportFormat_Values` + `Camt`.
- E2E analog: ZIP-Datei im Test via `ZipArchive` erzeugen (Inhalt inline XML) → `SetInputFilesAsync`; Akzeptanz: 3 Einträge, `SONST.GUTSCHRIFT`/`SONSTIGE GUTSCHRIFT`, `Stromberg, Martin`, `139,00 EUR`, Duplikate beim Re-Upload; Fremd-ZIP → Review-Dialog.

## 5. Playwright-/E2E-Setup-Hinweise

- `PlaywrightWebAppFixture` startet echten `FinanceManager.Web`-Prozess mit temp. SQLite; Browser = Chromium; Suite ist in CI `continue-on-error` (best-effort). 9 preexisting Fehlschläge aus der Projekt-Baseline sind Timeout-/Locator-Natur (siehe Projekt-inventory/tests.md §4.3) — keine Parser-/Import-Regressionen.
- Upload-Helfer: `BrowserApiHelper.PostMultipartAsync<T>(page, "/api/statement-drafts/upload", fileName, contentType, bytes)` — `contentType` frei wählbar (z. B. `application/zip`); UI-Pfad via `SetInputFilesAsync` mit echter Temp-Datei.
</content>
