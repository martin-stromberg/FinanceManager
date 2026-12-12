# Umsetzungsplan

## Scope und Entscheidung

1. `msTools.Updater` wird von `0.11.0-rc.8` auf `1.0.0-rc.1` angehoben.
2. Das neue `.nupkg` wird aus dem GitHub-Pre-Release bezogen, per SHA-256 gegen den Release-Digest verifiziert und unter `external/msTools.Updater/` vendored.
3. Alle drei aktiven `PackageReference`-Einträge werden synchron angehoben.
4. Die alte Updater-Paketdatei wird nach erfolgreichem Restore/Build/Test entfernt.
5. Aktuelle Hilfe-, Prozess-, Changelog- und Release-Notes-Texte werden auf die neue Version aktualisiert.
6. `msTools.Web.Blazor 2.0.0-rc.11` wird geprüft, aber nicht erneut als Paket eingebunden. Grund: Das Paket enthält laut Upstream-PR #17 keine Komponentenänderungen; die frühere Komponente ist wegen serverseitiger Inline-Styles nicht CSP-kompatibel. FinanceManager nutzt seit Issue #672 bewusst die lokale CSP-kompatible LoadingBar. Eine Wieder-Einbindung würde eine bereits getroffene Sicherheitsarchitektur-Entscheidung ohne neuen fachlichen Nutzen rückgängig machen.

## Akzeptanzszenarien

### Happy Path

Ausgangspunkt ist der aktualisierte PR-Branch ohne `msTools.Web.Blazor`-Paketverweis. Nach dem Update:

1. löst `dotnet restore FinanceManager.sln` `msTools.Updater` in Version `1.0.0-rc.1` aus `external/msTools.Updater` auf;
2. endet `dotnet build FinanceManager.sln --no-restore -c Debug` mit 0 Fehlern;
3. laufen die Update-bezogenen Unit- und Integrationstests erfolgreich;
4. zeigt `dotnet list package --vulnerable --include-transitive` keine bekannten verwundbaren Pakete;
5. enthält `external/msTools.Updater/` nur noch die geprüfte `1.0.0-rc.1`-Paketdatei;
6. dokumentieren Hilfe, Changelog und Release Notes die neue Version.

### Fehlende oder nicht verwendbare Objekte

- Fehlt das neue lokale `.nupkg`, muss der Restore sichtbar scheitern; die Datei wird daher vor den Versionsanhebungen abgelegt und die Prüfsumme protokolliert.
- Ist ein Upstream-Paket nicht fachlich verwendbar (`msTools.Web.Blazor` wegen unverändertem CSP-Verhalten), wird es nicht eingebunden; diese Entscheidung wird dokumentiert statt eine ungenutzte oder rückwirkende Referenz zu erzeugen.

## Testplan

- Restore der gesamten Solution mit `--no-cache`.
- Solution-Build.
- `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build -c Debug --filter "FullyQualifiedName~Update"`.
- `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-build -c Debug --filter "FullyQualifiedName~Update"`.
- `dotnet list package --vulnerable --include-transitive`.
- Grep-Kontrolle, dass keine aktiven `0.11.0-rc.8`-Paketverweise verbleiben.

## Nicht-Ziele

- Keine Rückkehr zur externen LoadingBar.
- Keine Änderung von Update-API, Setup-UI oder Self-Update-Verhalten über die Upstream-Paketaktualisierung hinaus.
- Keine Entfernung oder Neuverdrahtung der verwaisten `external/msTools.Web.Blazor`-Altdatei in dieser Änderung.

## Offene Punkte

Keine.
