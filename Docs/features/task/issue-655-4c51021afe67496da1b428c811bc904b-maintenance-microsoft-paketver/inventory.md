# Bestandsaufnahme

## Ausgangszustand

- Aktueller Branch: `task/issue-655-4c51021afe67496da1b428c811bc904b-maintenance-microsoft-paketver`.
- Offener PR: #692 gegen `staging`; die Checks des bisherigen Stands waren erfolgreich.
- Alle Projekte targeten bereits `net11.0`.
- `msTools.Updater` war in `FinanceManager.Web`, `FinanceManager.Tests` und `FinanceManager.Tests.Integration` einheitlich als `0.11.0-rc.8` referenziert.
- Die Paketdatei lag vendored unter `external/msTools.Updater/msTools.Updater.0.11.0-rc.8.nupkg`; `NuGet.config` registriert nur diese lokale msTools-Quelle.
- Der Projektprozess für vendored Dependency-Upgrades steht in `Docs/maintenance/dependency-upgrade-process.md`.

## Upstream-Befund

- `martin-stromberg/msTools.Updater` hatte die erfolgreiche Pre-Release `v1.0.0-rc.1` mit Asset `msTools.Updater.1.0.0-rc.1.nupkg` erzeugt.
- Das neue Updater-Paket targetet `net11.0`; SHA-256 des Assets laut GitHub-Release und lokalem Download: `e32c1ae447d30520cc5e8eb4686008ee75defddf2dfc7ac3b55649152897ab0f`.
- `martin-stromberg/msTools.Web.Blazor` hatte die erfolgreiche Pre-Release `v2.0.0-rc.11` erzeugt. Der Upstream-PR #17 beschreibt ausdrücklich nur Targetframework-, Paket-, CI- und Versionsänderungen; Komponentenänderungen fanden nicht statt.
- Das Web-Blazor-Releasepaket targetet ebenfalls `net11.0`; der Release-Digest der ZIP wurde verifiziert (`d108682b3e1402e6a57633721dce654323bfd098f942f6cfcf9c1be44e14e2da`).

## Nutzungsbefund im Projekt

- `msTools.Web.Blazor` ist in keiner `.csproj`-Datei mehr referenziert.
- `NuGet.config` enthält keine Web-Blazor-Quelle mehr.
- Die LoadingBar ist seit Issue #672 lokal und CSP-kompatibel implementiert; `Docs/maintenance/mstools-web-blazor-integration.md` dokumentiert diese bewusste Entscheidung.
- Die noch eingecheckte Datei `external/msTools.Web.Blazor/msTools.Web.Blazor.1.0.0.nupkg` ist ohne Paketreferenz und ohne registrierte Paketquelle funktionslos; sie stellt keine Verwendung dar.

## Querschnitt

Die repoweite Suche erfasste `.csproj`, `NuGet.config`, `external/`, GitHub-Workflow-/Build-Kontext und Dokumentation. Aktive Paketverweise auf `msTools.Updater` existieren genau in den drei oben genannten Projekten; aktive Verweise auf `msTools.Web.Blazor` existieren nicht.

Details: `inventory/querschnitt.md`.
