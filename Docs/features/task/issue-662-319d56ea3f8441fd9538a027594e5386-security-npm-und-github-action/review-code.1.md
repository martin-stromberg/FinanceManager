# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### `.github/actions/security-scan/action.yml` (Security scan)

- **Fehlerbehandlung / fail-closed** — Der NuGet-Scan in Zeilen 40-48 wertet nur die Textausgabe aus und prüft den Exit-Code von `dotnet list package --vulnerable` nicht. Schlägt der Befehl selbst fehl (z. B. ungültiger `solution-path`, fehlerhafte Wiederherstellung, NuGet-/Audit-Abruf bricht ab), enthält die Ausgabe typischerweise keines der gesuchten Muster; der Schritt schreibt dann fälschlich `No vulnerable packages found.` und endet mit Exit-Code 0. Lokal reproduziert mit einem nicht existierenden Solution-Pfad: `dotnet list ...` endet mit 1, der vorhandene PowerShell-Auswertungsablauf endet dennoch mit 0.

  Empfehlung: Unmittelbar nach dem `dotnet list`-Aufruf `$LASTEXITCODE` sichern und jeden Nicht-Null-Exit als Scan-/Konfigurationsfehler behandeln (Log/Artefakt schreiben, `::error::` ausgeben, `exit 1`). Erst danach die Vulnerability-Textauswertung durchführen; idealerweise zusätzlich einen Regressionstest bzw. Fixture-Test für diesen Pfad ergänzen.

### `scripts/audit-npm-security.mjs` (`evaluateAuditReport`)

- **Korrektheit bei zyklischen `via`-Graphen** — Die Berechnung in den Zeilen 295-298 markiert einen Zyklus bereits dann als `conservativeCycle` und damit gate-relevant, wenn überhaupt kein erreichbarer `high`/`critical`-Befund existiert: Bei `reachesGateAdvisory === false` ist `allReachableGateAdvisoriesExcepted` ebenfalls `false`, sodass `conservativeCycle` für reine moderate/low-Zyklen wahr wird. Das widerspricht dem festen Schwellwert `high`. Der aktuelle Audit-Graph enthält real den Zyklus `semantic-release` ↔ `@semantic-release/github`; sobald die `tar`-High-Befunde behoben sind, bleibt der Wochenscan deshalb trotz vollständig moderatem Restbefund rot. Verifiziert mit dem aktuellen Audit-JSON, in dem alle Advisory-Severities testweise auf `moderate` gesetzt wurden: `evaluateAuditReport` liefert weiterhin `status: fail` für `@semantic-release/github` und `semantic-release`.

  Empfehlung: Ein Zyklus darf ohne erreichbare `high`/`critical`-Ursache nicht gate-relevant werden. Da die SCC-Zerlegung die Rekursion bereits endlich und vollständig auswertet, sollte die Relevanz aus nicht ausgenommenen direkten `high`/`critical`-Advisories bzw. relevanten externen Abhängigkeiten abgeleitet werden; falls ein konservativer Zusatz behalten wird, darf er nur bei tatsächlich erreichbaren, nicht vollständig ausgenommenen `high`/`critical`-Befunden greifen. Den Test `dependency cycle remains conservative without a fully excepted high cause` (`scripts/audit-npm-security.test.mjs`, Zeilen 213-225) entsprechend vom eingefrorenen moderate-only-Fail auf das fachlich korrekte Verhalten umstellen und einen High-Cycle-Negativfall ergänzen.

### `scripts/audit-npm-security.mjs` (`parseExceptionDate` / `normalizeException`)

- **Fehlende bzw. unvollständige Datumsvalidierung** — `normalizeException` (Zeilen 76-89) prüft nicht, dass `createdAt` in der Vergangenheit oder Gegenwart liegt. Dadurch sind Zukunftsdaten zulässig und die 90-Tage-Höchstfrist kann beliebig weit in die Zukunft verlegt werden (z. B. `createdAt: 2999-01-01`, `expiresAt: 2999-03-31` wird akzeptiert). Zusätzlich validiert der UTC-Datetime-Zweig in `parseExceptionDate` (Zeilen 36-44) nicht per Roundtrip den Kalendertag: Nicht existierende Daten wie `2026-11-31T00:00:00Z` werden von JavaScript auf den 1. Dezember normalisiert und können dadurch als gültig durchgehen, obwohl die Eingabe kein gültiges ISO-Kalenderdatum ist.

  Empfehlung: `createdAt > now` als Konfigurationsfehler ablehnen und für UTC-Datetime-Werte dieselbe strengere Roundtrip-/Kalendervalidierung wie für reine Datumswerte ergänzen (oder eine strikte ISO-Datetime-Bibliotheksvalidierung verwenden). Beide Fälle in `scripts/audit-npm-security.test.mjs` als negative Schemafälle abdecken.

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
