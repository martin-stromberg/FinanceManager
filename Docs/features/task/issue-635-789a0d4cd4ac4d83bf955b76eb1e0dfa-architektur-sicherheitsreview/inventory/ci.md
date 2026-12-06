# Bestandsaufnahme: CI, Automatisierung und Release-Prozess

Stand der Faktenaufnahme: 2026-12-06, Commit `527aaaf781d61a88420700bb7c82b80b93d5a912`.

## Vorhandene Workflows

Im Verzeichnis `.github/workflows` liegen folgende Workflows:

- `pr-staging-ci.yml`
- `staging-ci.yml`
- `security-scan.yml`
- `release.yml`
- `staging-to-main-promotion.yml`
- `sync-staging-with-main.yml`
- `verify-pr-source.yml`
- `weekly-nuget-review.yml`
- `monthly-architecture-security-review.yml`
- `yearly-compliance-review.yml`

## Build- und Test-Gates

- PRs gegen `staging` lösen `PR CI for Staging` aus (`.github/workflows/pr-staging-ci.yml:3-5`).
- Pushes auf `staging` lösen `Pre-Release` aus (`.github/workflows/staging-ci.yml:6-8`).
- Beide verwenden Windows-Runner für statische Checks sowie Build/Tests und installieren .NET `10.0.x` (`.github/workflows/pr-staging-ci.yml:69-78`, `113-122`; `.github/workflows/staging-ci.yml:63-72`, `103-112`).
- Die statische Prüfung umfasst Restore, Format-Check, Security-Scan und Static Analysis (`.github/workflows/pr-staging-ci.yml:80-100`; `.github/workflows/staging-ci.yml:74-93`).
- Die Testausführung umfasst:
  - reguläre Unit-/Komponententests mit Coverage und Ausschluss des Traits `Category=OsInterface` (`.github/workflows/pr-staging-ci.yml:150-161`),
  - Integrationstests mit Coverage (`.github/workflows/pr-staging-ci.yml:164-165`),
  - Playwright-E2E-Tests (`.github/workflows/pr-staging-ci.yml:168-181`).
- Coverage wird aggregiert und ein Threshold erzwungen (`.github/workflows/pr-staging-ci.yml:184-209`; `.github/workflows/staging-ci.yml:159-183`).
- Testresultate und Playwright-Traces werden als Artefakte hochgeladen (`.github/workflows/pr-staging-ci.yml:213-242`; `.github/workflows/staging-ci.yml:187-216`).

## Security-Scan in CI

- Die Composite Action `.github/actions/security-scan/action.yml` führt `dotnet list <solution> package --vulnerable --include-transitive` aus.
- Sie schreibt `vulnerable-packages-scan.log` und schlägt mit Exit-Code 1 fehl, wenn die Ausgabe `has the following vulnerable packages` oder `Severity` enthält (`.github/actions/security-scan/action.yml`).
- Dieselbe Action ist Gate 2 in PR-/Staging-CI und wird vom eigenständigen wöchentlichen Security-Scan verwendet (`.github/workflows/pr-staging-ci.yml:93-98`, `.github/workflows/security-scan.yml:37-41`).
- `security-scan.yml` läuft montags um 04:00 UTC (`cron: 0 4 * * 1`) und manuell (`.github/workflows/security-scan.yml:8-13`).

## Dependabot

`dependabot.yml` konfiguriert wöchentliche Updates für NuGet, npm und GitHub Actions mit Zielbranch `staging` (`.github/dependabot.yml`).

- Microsoft-/System-Pakete werden für minor/patch gruppiert; Security-Updates dieser Familie werden ebenfalls gebündelt.
- Testpakete (`xunit*`, `bunit`, `AngleSharp`, `Moq`, `FluentAssertions`) werden für minor/patch gruppiert.
- Übrige Third-party-Pakete werden gruppiert; `msTools.*` ist ausgeschlossen.
- npm-Pakete und GitHub Actions werden jeweils gruppiert; `conventional-changelog-conventionalcommits` Major-Updates werden ignoriert.

## Geplante Review-Issues

- `weekly-nuget-review.yml` erstellt montags um 05:00 UTC ein NuGet-Review-Issue, falls kein offenes existiert (`.github/workflows/weekly-nuget-review.yml:7-11`, `30-41`).
- `monthly-architecture-security-review.yml` erstellt am ersten Tag des Monats um 05:00 UTC ein Architektur-/Sicherheitsreview-Issue (`.github/workflows/monthly-architecture-security-review.yml:7-11`, `30-41`). Issue #635 entstammt dieser Automatisierung.
- `yearly-compliance-review.yml` erstellt jährlich am 1. Januar um 05:00 UTC ein Compliance-/Copyright-Review-Issue (`.github/workflows/yearly-compliance-review.yml:7-11`, `30-41`).

## Release- und Branch-Prozess

- `staging-to-main-promotion.yml` erstellt nach Push auf `staging` bei Bedarf automatisch einen Promotion-PR von `staging` nach `main` (`.github/workflows/staging-to-main-promotion.yml:15-16`, `43-63`).
- `sync-staging-with-main.yml` erstellt nach Push auf `main` bei Bedarf einen Backmerge-PR von `main` nach `staging` (`.github/workflows/sync-staging-with-main.yml:13-14`, `41-55`).
- `verify-pr-source.yml` erlaubt PRs gegen `main` nur aus `staging` (`.github/workflows/verify-pr-source.yml:4-13`).
- `release.yml` läuft auf Push nach `main`, installiert Node 26 und .NET 10.x, führt Release-Gates für reguläre und Integrationstests aus, baut/packt das Release und erstellt bzw. aktualisiert GitHub-Releases (`.github/workflows/release.yml:3-5`, `23-47`, `84-148`).
- Die Staging-CI ermittelt per `semantic-release --dry-run` die nächste Version/RC und erstellt Vorab-Releases (`.github/workflows/staging-ci.yml:220-362`).
- `release.config.js` und `package.json` enthalten die semantic-release-Konfiguration bzw. das benötigte Node-Tooling.
