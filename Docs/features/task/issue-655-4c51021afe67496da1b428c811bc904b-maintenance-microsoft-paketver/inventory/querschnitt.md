# Querschnittsliste

## Aktive Paketverweise

| Paket | Aktive Verwendung | Aktion |
|---|---|---|
| `msTools.Updater` | `FinanceManager.Web.csproj`, `FinanceManager.Tests.csproj`, `FinanceManager.Tests.Integration.csproj` | synchron auf `1.0.0-rc.1` anheben |
| `msTools.Web.Blazor` | keine `.csproj`-Referenz, keine NuGet-Quelle | nicht wieder einbinden; CSP-Begründung dokumentieren |

## Vendored Dateien und Quellen

- `external/msTools.Updater/`: neue `.nupkg` bereitstellen, alte nach erfolgreicher Migration entfernen.
- `external/msTools.Web.Blazor/msTools.Web.Blazor.1.0.0.nupkg`: verwaiste historische Datei, nicht Teil der aktiven Auflösung.
- `NuGet.config`: nur `external/msTools.Updater` registriert; keine Änderung nötig.

## Dokumentationsstellen mit aktiver Versionsaussage

- `Docs/help/systemverwaltung-und-setup/ablauf-technisch.md`
- `Docs/help/systemverwaltung-und-setup/bereitstellung.md`
- `Docs/help/systemverwaltung-und-setup/installation.md`
- `Docs/help/updates/ablauf-technisch.md`
- `Docs/help/updates/installation.md`
- `Docs/maintenance/dependency-upgrade-process.md`
- `CHANGELOG.md`
- `Docs/RELEASE_NOTES.md`

Historische Feature-/Projektakten bleiben unverändert, weil sie den damaligen Ist-Zustand belegen.
