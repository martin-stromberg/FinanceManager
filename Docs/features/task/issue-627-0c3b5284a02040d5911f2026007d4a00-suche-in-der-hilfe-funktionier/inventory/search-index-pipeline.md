# Detail: Suchindex-Pipeline, Manifest und API

## Sprachen

- `FinanceManager.Web/Services/Help/HelpLanguages.props`: `HelpSupportedLanguages=de,en`, `HelpDefaultLanguage=de` — wird in `FinanceManager.Web.csproj` (Z. 3) **und** im Generator-Tool importiert.
- `HelpLanguages.cs`: `Supported`/`TryNormalize` (Z. 26-30); `GeneratedDefaultLanguage`/`SupportedLanguageCodes` werden per MSBuild-Target `GenerateHelpLanguagesSource` als `HelpLanguages.g.cs` erzeugt (`FinanceManager.Web.csproj:101-114`, gleiches Target im Tool-csproj).

## Build-Generierung (`FinanceManager.Web/FinanceManager.Web.csproj`)

- `GenerateHelpSearchIndexes` (Z. 116-119, `BeforeTargets="ResolveProjectStaticWebAssets;ComputeFilesToPublish;GenerateHelpAssetManifest"`): führt `dotnet run --project tools/FinanceManager.HelpSearchIndexGenerator` aus mit Args `Docs/help` (Quelle), `$(TargetDir)wwwroot\help` (Ausgabe = **bin**-wwwroot, nicht Quell-wwwroot), `de,en`, `$(MSBuildProjectDirectory)\wwwroot\help` (Quell-Assets für Manifest).
- `IncludeGeneratedHelpAssetsInPublish` (Z. 124-133): nimmt `$(TargetDir)wwwroot\help\**\*.json` + `help-assets.sha256` in den Publish auf.
- Quell-`wwwroot`: `FinanceManager.Web/wwwroot/help/` enthält nur `css/help-page.css`, `js/help-search.js`, `de/.gitkeep`, `en/.gitkeep`; `<Content>`-Items (Z. 26-27) kopieren css/js/html ins Output.
- `.gitignore` Z. 301-305: `wwwroot/help/**/*.html`, `**/search-index.json`, `help-assets.sha256` — alle Build-Artefakte, nicht eingecheckt.

## Generator-Tool (`tools/FinanceManager.HelpSearchIndexGenerator/`)

- Referenziert die Web-Help-Quellen per `<Compile Include>`-Links (Katalog, Resolver, Builder, DTOs, Languages) — Logik geteilt, keine Duplikate.
- `HelpSearchIndexGeneratorRunner.Run` (Runner.cs:26-80): Args `docsPath outputRoot languages [sourceHelpRoot]`; Exit-Codes 0/1/2; Mutex pro Ausgabepfad. Pro Sprache `HelpSearchIndexBuilder.WriteToFile` → `{outputRoot}/{lang}/search-index.json`; 0 Dokumente → Fehler (fail fast).
- `WriteManifest` (Z. 82-121): erzeugt `help-assets.sha256` (`schlüssel|sha256`-Zeilen) über:
  - Quell-`wwwroot/help/**` nur `.css`/`.js`/`.html` → Schlüssel `wwwroot/help/…`,
  - Ausgabe-`wwwroot/help/**/*.json` → `wwwroot/help/…`,
  - `Docs/help/**/*.md` → relativ zum **Web-Projektstamm** (`../Docs/help/…` — daher der `../`-Fallback im Validator).
- `HelpSearchIndexBuilder` (`Services/Help/HelpSearchIndexBuilder.cs`): iteriert `HelpContentCatalog.Topics`, pro Topic Primary-Markdown (`FindMarkdownFile` mit `*.en.md`-Fallback), Titel = Katalogtitel, Excerpt = Katalog-Description oder erste Markdown-Zeile (max 240), Keywords aus Id/Title/Description/Markdown-H1/Dokumenttiteln (max 20, >1 Zeichen, dedupliziert). `Build(docsPath, lang, includeMarkdown?)` akzeptiert optionalen Integritäts-Filter (Runtime-Nutzung durch `HelpHub`).

## API-Auslieferung (`FinanceManager.Web/Controllers/HelpController.cs`)

- `GET api/help/search-index/{language}.json` → `GetSearchIndex` (Z. 154-193): Sprach-Normalisierung → `ResolveWebRootFile` (Z. 284-293: WebRootPath, Fallback `AppContext.BaseDirectory/wwwroot`) → `File.Exists` → `IsTrustedHelpFile` → `ParseSearchIndex` (Z. 195-255: `documents`-Array Pflicht; pro Eintrag `id` muss Katalog-Topic sein, `title`≤200, `excerpt`≤1000, `keywords`≤20 je ≤80; `IsSafeText` lehnt Control-Chars/`<`/`>` ab; ungültige Einträge werden **verworfen**, nicht abgelehnt) → `Ok(HelpSearchIndexDto)`. `JsonException` → 400, sonst 500.
- Weitere Endpunkte: `GetHelpPage` (Legacy `*.html`, Z. 46-80), `GetMarkdown` (`api/help/markdown/{language}/{**helpPath}`, Z. 89-147) — beide mit Integritätsprüfung + Sanitizing (`HelpContentRenderer`).

## Integritätsprüfung (`Services/Help/HelpAssetIntegrityValidator.cs`, Singleton, `ProgramExtensions.cs:213`)

- Manifest `help/help-assets.sha256` unter WebRootPath (Fallback `BaseDirectory/wwwroot`); Lazy geladen, `OrdinalIgnoreCase`.
- `IsTrustedHelpFile(fullPath)` (Z. 28-37): Datei muss existieren; Schlüssel via `GetManifestKey` (Z. 97-120) — relativ zu `BaseDirectory/wwwroot` → `wwwroot/…`, sonst relativ zu `WebRootPath` → `wwwroot/…`, sonst relativ zu ContentRoot → `../Docs/help/…`; `../`-Präfix-Toleranz in beide Richtungen (Z. 44-49); SHA-256-Vergleich; Warnings bei „not listed"/„hash mismatch" → `false` (fail closed).
- Statische-Asset-Middleware + API greifen auf denselben Validator zu → Hash-Mismatch oder fehlender Eintrag = 404. Logging-Marker für Diagnose: „Blocked untrusted static help asset", „Help file is not listed in the asset manifest", „Help file hash mismatch".

## Markdown-Quellen (`Docs/help/`)

- 13 Topic-Verzeichnisse passend zu `HelpContentCatalog.Topics` (Katalog zählt 13 — deckt sich mit E2E-Erwartung `featureCards == 13`).
- Keine `*.de.md`/`*.en.md`-Varianten — alle Sprachen fallen auf `*.md` zurück (`ToLocalizedFileName`/`TryResolveDocument`, `HelpContentCatalog.cs:155-160`).
- `TechnicalOnlyDocumentNames` (api.md, datenmodell.md, index.md, …) bleiben aus der Nutzer-Navigation ausgeschlossen; nicht katalogisierte Dokumente erscheinen weder in `featureList` noch im Suchindex (Topic-Filter in `HelpHub` Z. 105-111 und `TryReadSearchDocument` via `TryGetTopic`).
