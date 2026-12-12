# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### `.github/actions/security-scan/action.yml` (Security scan)

- **Fehlerbehandlung / fail-closed** — Die NuGet-Auswertung in Zeile 49 ist weiterhin sprach- und formatabhängige Textschablonen-Erkennung (`has the following vulnerable packages`, `Severity`). `dotnet list package --vulnerable` lokalisiert diese Ausgabe. In der im Repository bereits archivierten deutschen Baseline-Ausgabe heißt es beispielsweise `Für das Projekt ... liegen die folgenden anfälligen Pakete vor.` und die Spalte heißt `Schweregrad`; keines der beiden englischen Muster trifft zu. Auf einem nicht-englisch lokalisierten Runner würde der Schritt daher auch bei vorhandenen NuGet-Befunden nach Zeile 54 als `No vulnerable packages found.` mit Exit-Code 0 enden. Die in Iteration 1 ergänzte Exit-Code-Prüfung ist zwar in der richtigen Reihenfolge vorhanden, schließt diese Fail-open-Lücke aber nicht, weil der Befundfall selbst Exit-Code 0 hat.

  Empfehlung: Die menschenlesbare Konsolenausgabe nicht mehr sicherheitsentscheidend parsen. Unter .NET 10 `dotnet list ... --format json --output-version 1` verwenden, das JSON schemafest einlesen und das Fail ausschließlich aus den strukturierten Vulnerability-Arrays ableiten; unvollständiges/unparsebares JSON als Scanfehler behandeln. Die bestehende Nicht-Null-Exit-Prüfung unmittelbar nach dem Kommando beibehalten und einen Guard-/Fixture-Test für eine lokalisierte bzw. strukturiert befundene Ausgabe ergänzen.

### `scripts/audit-npm-security.mjs` (`parseExceptionDate`)

- **Validierung gegen den Schnittstellenvertrag** — Der UTC-Datetime-Zweig in den Zeilen 36-48 erzwingt über `fraction.length <= 3 ? ... : -1` faktisch höchstens Millisekunden. Die Dokumentation lässt jedoch allgemein ISO-8601-UTC-Datetime-Werte zu; ein gültiger Wert wie `2026-12-11T00:00:00.1234Z` wird deshalb mit `must be a valid ISO date` abgelehnt, obwohl die zusätzliche vierte Nachkommastelle zulässige ISO-/RFC-3339-Sekundenfraktion ist. Die Validierung ist damit strenger als der dokumentierte Vertrag der Ausnahme-Datei.

  Empfehlung: Entweder Sekundenfraktionen mit beliebiger Ziffernzahl vertraglich korrekt akzeptieren und Datum/Uhrzeit komponentenweise validieren (bei Bedarf die Vergleichsprecision explizit definieren), oder die Einschränkung auf maximal drei Fraktionsziffern ausdrücklich im Schema und in `Docs/maintenance/security-scan-gate.md` dokumentieren und die Fehlermeldung davon unterscheiden. In beiden Fällen einen positiven bzw. dokumentierten negativen Test für einen UTC-Datetime-Wert mit mehr als drei Fraktionsziffern ergänzen.

## Korrektur-Nachprüfung der ersten Iteration

- Der NuGet-Exit-Code wird jetzt unmittelbar nach dem `dotnet list`-Aufruf gesichert und vor der Textauswertung geprüft; diese konkrete Iteration-1-Korrektur ist vorhanden, siehe aber den verbleibenden Fail-open-Befund zur textbasierten Befundenerkennung.
- Die SCC-Auswertung markiert moderate/low-Zyklen nicht mehr als gate-relevant und behält unmitigierte high-Zyklen weiterhin als Fail bei; die beiden korrigierten Testfälle decken das ab.
- `createdAt` in der Zukunft und nicht existierende UTC-Kalendertage werden jetzt abgelehnt; verbleibend ist nur die oben beschriebene Vertragsabweichung bei hoher Fraktionspräzision.
- Die geprüften SHA-Pins entsprechen den kommentierten exakten Tags (`checkout v7.0.1`, `setup-dotnet v6.1.0`, `setup-node v7.2.0`, `upload-artifact v7.0.2`); `npm ci --dry-run --ignore-scripts` war erfolgreich, und die Root-`playwright`-Version `1.65.1` stimmt mit `Microsoft.Playwright` `1.65.1` überein.

## Geprüfte Dateien

Liste aller geprüften Dateien:
- `.github/actions/build-and-package/action.yml`
- `.github/actions/security-scan/action.yml`
- `.github/security/npm-audit-exceptions.json`
- `.github/workflows/pr-staging-ci.yml`
- `.github/workflows/release.yml`
- `.github/workflows/security-scan.yml`
- `.github/workflows/staging-ci.yml`
- `.github/workflows/staging-to-main-promotion.yml`
- `.github/workflows/sync-staging-with-main.yml`
- `Docs/maintenance/security-scan-gate.md`
- `FinanceManager.Application/FinanceManager.Application.csproj`
- `FinanceManager.Domain/FinanceManager.Domain.csproj`
- `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj`
- `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj`
- `FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj`
- `FinanceManager.Tests/FinanceManager.Tests.csproj`
- `FinanceManager.Web/FinanceManager.Web.csproj`
- `package-lock.json`
- `package.json`
- `scripts/audit-npm-security.mjs`
- `scripts/audit-npm-security.test.mjs`
- `scripts/workflow-security.test.mjs`
