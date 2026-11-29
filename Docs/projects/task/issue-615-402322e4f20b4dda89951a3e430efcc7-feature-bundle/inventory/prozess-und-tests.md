# Detail-Bestandsaufnahme: Projekt-/Prozess-Stand, Build-/Test-Kommandos

Zurück zu [inventory.md](../inventory.md). Bereich 4+5 der Bestandsaufnahme.

## 1. Branch- und Merge-Stand

- Branch: `task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle`, Basis `staging` (ff auf `1ccdf60d`).
- HEAD (`git log`):
  - `36e6989a` Merge `dependabot/nuget/FinanceManager.Application/staging/multi-29fbbf47c7` → **PR #624** (`Microsoft.Extensions.Hosting.Abstractions` 10.0.15 → 11.0.0, Bump-Commit `e3157433`)
  - `aeefe2fb` Merge `dependabot/nuget/FinanceManager.Infrastructure/staging/third-party-eb33ef7397` → **PR #623** (third-party-Gruppe, 2 Updates, `2036831c`)
  - `9f91cf34` Merge `dependabot/nuget/FinanceManager.Tests/staging/test-ff31331a7c` → **PR #622** (test-Gruppe, 1 Update, `6ac0e1af`)
  - `1ccdf60d` feat: Kategorie-Link Wertpapierdetailansicht (#621)
  - `d409dff4`, `f4aca255` e2e-Stabilisierungen
  - `c9d60053` feat: Zurücksetzen-Aktion auf Kartendetailansichten (#618, liefert `Reset`-Muster + `CardResetRibbonConsistencyTests`)
- Dependabot-Integration ist damit **bereits erledigt** — verbleibend nur Entwicklungsschritte + PR.
- Bereits in staging enthalten (nicht Teil der Umsetzung): #593, #597, #599/#601, #614, #590 (Redesign).

## 2. Toolchain

- `global.json`: .NET SDK `11.0.100`; `"test": { "runner": "Microsoft.Testing.Platform" }` → `dotnet test` nutzt Microsoft.Testing.Platform.
- `TargetFramework net10.0`, EF Core `10.0.15`.
- Lösung: `FinanceManager.sln` (`.slnx` parallel vorhanden).
- Node/npm für E2E (Playwright `1.64.1`).

## 3. Build-/Test-Kommandos

- Build: `dotnet build FinanceManager.sln -c Debug`
- Unit-Tests: `dotnet test FinanceManager.Tests` (Microsoft.Testing.Platform)
- E2E: `dotnet test FinanceManager.Tests.E2E` — `PlaywrightWebAppFixture` baut/startet das echte `FinanceManager.Web` (erwartet Binary unter `bin/{Debug|Release}/net10.0`) auf freiem Port mit Throwaway-SQLite; `AuthGateway.LoginAsync`/`TestUserSeeder` für Login/Seed.
- Statische Checks lokal: `dotnet format FinanceManager.sln --verify-no-changes --no-restore --severity error` (CI-Gegenstück).
- E2E-Vorlage für Listen: `FinanceManager.Tests.E2E/ListFilterPlaywrightTests.cs`.

## 4. Pre-Commit-Hook `.githooks/pre-commit`

Blockierend (Fail → kein Commit):

- Translation-Check (resx de/en-Konsistenz)
- csproj-XMLDoc-Check
- razor-l10n-check (keine hartkodierten UI-Texte)
- no-replacement-char (keine `-`-Zeichen — Texte in Docs/Dateien ggf. ohne Umlaute schreiben)
- SecretScan
- MarkdownLinkCheck (relative Links in `*.md` müssen auflösbar sein — betrifft dieses Verzeichnis)

Warnungen (nicht blockierend): razor-usage, no-notimplemented, enum-coverage.

Außerdem: Direkte Commits auf `main`/`staging` werden blockiert.

## 5. CI `.github/workflows/pr-staging-ci.yml`

- Trigger: PR gegen `staging` (opened/synchronize/reopened); `concurrency`-Gruppe pro PR mit `cancel-in-progress`.
- Job `detect-backmerge`: erkennt reine Back-Merges von `main` und überspringt CI.
- Job `static-checks` (windows-latest, 15min): `dotnet restore` → `dotnet format --verify-no-changes --severity error` → Security-Scan (vulnerable-packages) → `dotnet build -c Debug --no-restore` mit `TreatWarningsAsErrors=true` (Whitelist-Ausnahmen u. a. `xUnit20xx`, `NU1510`, `BL0005`).
- Job `build & test`: Checkout, .NET 10, Node `npm ci`, `npx playwright@1.64.1 install --with-deps`, `dotnet restore`, Build, dann reguläre Tests + E2E.
- PR-Konvention: gemeinsamer PR gegen `staging` mit `Closes #594`, `Closes #595`, `Closes #596`, `Closes #598`, `Closes #625`, `Closes #628` (Closing erst wirksam bei Promotion staging→main — gewünscht lt. Workflow).
- Check-Überwachung fail-fast (`gh pr checks --watch --fail-fast` bzw. Polling mit `fail`-Abbruch + `gh run view --job <id> --log-failed`).

## 6. Guard-Tests und Konventionen (für dieses Bundle relevant)

- `EnumCoverageTests` (FinanceManager.Tests): assertiert vollständige Enum-Memberlisten — dieses Bundle fügt keine Enums hinzu → nicht betroffen.
- `RazorRootAbsolutePathTests`: verbietet root-absolute interne Links/Assets (`href="/…"`, `src="/…"`, `NavigateTo("/…")`, `fetch("/…")`, `url(/…)`, `window.location`) — #628-Markup muss relative Pfade behalten (Hilfeseiten sind bereits konform).
- `CardResetRibbonConsistencyTests`: Vorlage für konsistente Ribbon-Assertions (MemberData über VMs).
- `AGENT.md`-Ribbon-Konvention: Navigation `Sort:0` → `Ribbon_Group_Manage` → größere Aktionen → `Ribbon_Group_Linked`/`LinkedInfo`; Ansicht-Gruppe folgt Bestandsmuster `Sort:30`; primäre Aktion `MobileShortcut = true`; Labels aus resx; Icons aus `icons/sprite.svg`.
- `@rendermode InteractiveServer` auf Blazor-Seiten explizit angeben — Ausnahme beachten: die Hilfeseiten haben heute bewusst keinen Render-Mode (statische Surface); für #628 in der Planung festlegen.
- Interne Links relativ (PathBase/`<base href>`-Regel; serverseitig erzeugte URLs mit explizitem `Request.PathBase` wie `AuthenticationRedirectMiddleware` sind Ausnahme, `@page`-Routen ebenso).

## 7. Artefakt- und Tracking-Stand

- Projektverzeichnis: `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/` (untracked, noch nicht committed).
- Vorhanden: `requirement.md` (121 Zeilen, alle verbindlichen Entscheidungen dokumentiert), `todo.md` (Phasenliste; „Bestandsaufnahme" als offener Punkt markiert).
- Neu hinzugekommen: `inventory.md` + `inventory/` (ribbon-architektur.md, symbol-upload.md, hilfe-layout.md, prozess-und-tests.md).
- Nächste Artefakte laut `todo.md`: `project-plan.md`, `project-plan-check.md`, Planungscommit, `steps.md`/`status.html`.
