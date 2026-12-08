# Build-, Test- und Paketabhängigkeiten

## 1. Toolchain

- .NET SDK: **10.0.100** (`global.json`, `rollForward: latestFeature`, keine Prerelease).
- Test-Runner: **Microsoft.Testing.Platform** (xunit.v3 4.x; klassisches VSTest/`dotnet test`-Protokoll wird nicht verwendet) — in `global.json` unter `test.runner` konfiguriert.
- Node.js: **26** für die CI-Screenshot-/Scriptnutzung.
- Solution: `FinanceManager.sln`; Build mit `dotnet build FinanceManager.sln`.

## 2. Lokale Testkommandos

Pro Testprojekt wegen Microsoft.Testing.Platform mit MTP-Argumenten nach `--`:

```bash
dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj -- \
  --filter-not-trait "Category=OsInterface" --report-xunit-trx
dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj -- \
  --report-xunit-trx
dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj -- \
  --report-xunit-trx
```

Der Guard-Test `CspInlineArtifactGuardTests` liegt in `FinanceManager.Tests` und läuft im normalen Unit-Testlauf mit.

## 3. CI (`.github/workflows/pr-staging-ci.yml`)

Ablauf relevant für #672:

1. `dotnet restore`, `dotnet format --verify-no-changes` (severity error),
2. Build mit `TreatWarningsAsErrors` (Ausnahmeliste u. a. xUnit-/NU1510-/BL0005-Regeln),
3. Unit-Tests (`FinanceManager.Tests`) mit Coverage — **blocking**,
4. Integrationstests — blocking,
5. E2E-Tests (`FinanceManager.Tests.E2E`) — **`continue-on-error: true`**, nicht merge-blockend,
6. Reportgenerator für Coverage.

Konsequenz: Die Browsermatrix aus [e2e-und-browsermatrix.md](e2e-und-browsermatrix.md) ist ein wichtiges, aber in der CI aktuell nicht hart durchgesetztes Signal.

## 4. CSP-/style-relevante Paketabhängigkeiten

| Paket | Version | Relevanz |
|---|---|---|
| `msTools.Web.Blazor` | 1.0.0 (lokale Quelle `external/msTools.Web.Blazor`, nur `.nupkg`) | LoadingBar mit Inline-`style` + `<style>`-Element — siehe [loadingbar.md](loadingbar.md) |
| `Microsoft.Playwright` | (E2E-Projekt) | Browsermatrix Chromium/Firefox/WebKit |

Sonstige Web-Pakete: keine weiteren UI-Komponentenpakete mit eigenem gerendertem Markup identifiziert; Framework-interne Inline-Styles von Blazor Server selbst wurden nicht beobachtet (Blazor nutzt eigene Initialisierung ohne `style`-Attribute im Initialdokument; die Verbindungs-UI `components-reconnect-modal` ist per CSS in `app.css` gestylt).

## 5. NuGet-Konfiguration

`NuGet.config` registriert neben nuget.org die lokale Quelle `external/msTools.Web.Blazor`. Eine Paketaktualisierung der LoadingBar erfordert ein neues `.nupkg` in diesem Verzeichnis oder eine alternative Quelle.
