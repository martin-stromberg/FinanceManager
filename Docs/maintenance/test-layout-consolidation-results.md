# Issue #712 – Zusammenführung von PR #725, #726 und #727

Stand: 20.12.2026. **#725 ist der gemeinsame PR gegen staging für E3-03, E3-04 und E3-06.** #726 und #727 werden nach Veröffentlichung dieses geprüften Standes als ersetzt geschlossen; ihre Branches und ursprünglichen Nachweise bleiben erhalten.

Der Repository-Inhaber beauftragte im Bearbeitungsdialog: „führe PR725, 726 und 727 zusammen zu einem. behebe konflikte“. Die ursprüngliche [Paketfreigabe](https://github.com/martin-stromberg/FinanceManager/issues/712#issuecomment-7874443268) und [GUID-Vergleichsentscheidung](https://github.com/martin-stromberg/FinanceManager/issues/712#issuecomment-7880268379) bleiben maßgeblich.

Aktuelle Prüf- und Integrationsbasis: staging `7bcc4922b4c2c8450f3600650e78af108065a288`. Enthalten sind die bereits integrierten E3-01/E3-02 sowie die unabhängig aktualisierten Abhängigkeiten AngleSharp 1.11.2, Microsoft.Playwright 1.66.1 und Markdig 1.8.0. Diese Upstream-Änderungen werden nicht als neue Änderungen dieses PRs ausgegeben.

## Übernahme und Konfliktauflösung

- Der bestehende Branch von #725 wurde regulär mit staging, danach mit den bisherigen Heads von #726 und #727 zusammengeführt. Kein History-Rewrite und kein Force-Push.
- Alle drei Zusammenführungen hatten ausschließlich einen Inhaltskonflikt in AGENTS.md. Die übrigen Dateien wurden ohne inhaltliche Konfliktauflösung übernommen.
- E3 wird kumulativ für E3-01/02/03/04/06 beschrieben: genau zehn historische Pfade sind abgezogen (vier bereits in staging, sechs in diesem PR). Der zwischenzeitlich fehlende Abzug von E3-01 ist wieder aufgenommen. Keine andere Repositoryregel wurde verändert.
- Die sechs Testdateien sind bytegleich sowohl zu den alten PR-Heads als auch zu ihren Quellpfaden am aktuellen staging-Ausgangsstand. Keine Namespace-, Using-, Assertion-, Attribut-, Daten- oder Projektverweisänderung.
- Die drei Einzelpaketberichte bleiben als ausdrücklich historische Nachweise erhalten. E3-05 / Draft #728 gehört nicht zu dieser Zusammenführung.

| Paket | Alter Pfad | Zielpfad |
|---|---|---|
| E3-03 | `FinanceManager.Tests.Integration/HelpEndpointAuthorizationIntegrationTests.cs` | `FinanceManager.Tests.Integration/Help/HelpEndpointAuthorizationIntegrationTests.cs` |
| E3-03 | `FinanceManager.Tests.Integration/HelpSecurityMiddlewareTests.cs` | `FinanceManager.Tests.Integration/Help/HelpSecurityMiddlewareTests.cs` |
| E3-04 | `FinanceManager.Tests.Integration/CspRenderTests.cs` | `FinanceManager.Tests.Integration/Csp/CspRenderTests.cs` |
| E3-04 | `FinanceManager.Tests.Integration/ReconnectModalRenderTests.cs` | `FinanceManager.Tests.Integration/Csp/ReconnectModalRenderTests.cs` |
| E3-04 | `FinanceManager.Tests.Integration/SecurityHeadersTests.cs` | `FinanceManager.Tests.Integration/Csp/SecurityHeadersTests.cs` |
| E3-06 | `FinanceManager.Tests.E2E/Infrastructure/SessionExpiryFixtureConfigurationTests.cs` | `FinanceManager.Tests.E2E/Tests/Infrastructure/SessionExpiryFixtureConfigurationTests.cs` |

## Erneute Verifikation

- `dotnet build FinanceManager.sln -v minimal`: Ausgangsstand und zusammengeführter Stand jeweils Exitcode 0, 0 Fehler (jeweils 158 Bestandswarnungen).
- Ausgangsstand und gemeinsamer Stand wurden getrennt gebaut; die zunächst im Repository-Root gesperrten DLLs wurden durch einen isolierten Baseline-Worktree umgangen. Der laufende Host wurde nicht beendet.
- `dotnet test --project <Projekt>/<Projekt>.csproj --no-build --no-restore --list-tests`: für alle drei Projekte erfolgreich. Vollständige sortierte Namensmultimengen stimmen mit der bereits freigegebenen, ausschließlich auf vier zufällige GUID-Werte begrenzten Normalisierung überein.

| Projekt | Vorher | Nachher | SHA-256 der verglichenen Namensliste |
|---|---:|---:|---|
| FinanceManager.Tests | 3585 | 3585 | `0313075344a461a886acc48da329b8331563a3e1a4aac2b58faed0964633d51f` |
| FinanceManager.Tests.Integration | 250 | 250 | `d7c9afec085848401aff422b65cb9b8eb891ef59f89efc02b806ff22704abbf3` |
| FinanceManager.Tests.E2E | 321 | 321 | `0ad31a0a6f25e9c159cc769aa9fb55ffa1ab2acabf2449c8bfe9259e68544bf8` |

| Erneut ausgeführte Suite | Bestanden | Fehler | Übersprungen |
|---|---:|---:|---:|
| FinanceManager.Tests.E2E / SessionExpiryFixtureConfigurationTests | 6 | 0 | 0 |
| FinanceManager.Tests | 3595 | 0 | 0 |
| FinanceManager.Tests.Integration | 250 | 0 | 0 |

- Die vollständige Unit-Suite schließt die bestehenden CSP-, Razor- und Schema-Quellpfadguards ein. Der vorhandene CI-Filter `Category!=OsInterface` bleibt unverändert. Die vollständige Integrationssuite schließt alle 48 Help-/CSP-Fälle der beiden Pakete ein.
- Der verschobene E2E-Konfigurationsguard wurde erneut mit allen sechs Fällen ausgeführt. Eine zusätzliche vollständige Browser-Suite wurde für diese rein dokumentarische Konfliktauflösung nicht nochmals lokal ausgeführt. Der bestehende vollständige E3-06-Nachweis mit 321/321 erfolgreichen E2E-Fällen sowie die grünen bisherigen CI-Jobs der drei Ursprungs-PRs bleiben als historische Nachweise erhalten; die gemeinsame PR-CI führt ihre konfigurierten Prüfungen erneut aus.
- Vollständige aktuelle Build-/Discoverylogs und TRX-Dateien liegen lokal unter dem ignorierten `artifacts/issue-712/consolidation/`. Keine neue Repository-Automatisierung; #707 bleibt unverändert.

## Review und verbleibender Bestand

- Gegen die aktuelle staging-Basis umfasst der PR ausschließlich sechs reine Testdatei-Umzüge, die zusammengeführte E3-Beschreibung und die zugehörigen Nachweise. Alle Quellzuordnungen und fachlichen Aussagen bleiben erhalten.
- E3 benennt den verbleibenden Unit-/Integration-/E2E-Bestand einschließlich gemeinsamer Hilfen, Datenfabriken und CSP-Baselines mit Grund und Prüfanlass. Bereits integrierte Abzüge werden beim späteren Merge nicht wieder eingeführt.
- Es wird nichts nach staging gemergt. Die gemeinsamen CI-/Reviewergebnisse bleiben gesonderte Live-Ergebnisse; der zuvor in #728 dokumentierte Budget-Navigationsfehler wird nicht innerhalb dieser Konfliktauflösung repariert.
