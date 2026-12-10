# Schritt 1 – .NET SDK pinnen (#663)

## Umsetzung

- `global.json` enthält jetzt `sdk.version` `10.0.100`, `rollForward` `latestFeature` und `allowPrerelease` `false`; die vorhandene Microsoft.Testing-Platform-Konfiguration bleibt erhalten.
- README und `Docs/development.md` dokumentieren Untergrenze, Rollforward-Politik, CI-Abstimmung (`10.0.x`) und Verhalten bei neueren installierten SDKs.

## Verifikation

- `dotnet --version` im Repository: `10.0.404` (zuvor `11.0.100`).
- `dotnet restore FinanceManager.sln`: erfolgreich.
- `dotnet build FinanceManager.sln --no-restore`: erfolgreich, 0 Fehler, 96 vorhandene Warnungen.

## Entscheidung

Die pragmatische Pinning-Tiefe wurde gewählt: .NET 10 bleibt verbindlich, Patches/Feature-Bänder innerhalb der Linie sind zulässig. Die CI-Angabe `10.0.x` ist damit konsistent und bleibt bewusst redundant zur dokumentierten `global.json`.
