# PR #728 – staging-Abgleich und Konfliktauflösung

**Status: Konflikte behoben; Draft und offene E2E-Abnahme bleiben bestehen.**

Stand: 20.12.2026. Auf ausdrücklichen Auftrag des Inhabers („behebe die konflikte in #728“) wurde staging `099e36dda35b5b27126dc6096726bb0a8e072f5c` regulär in den bestehenden E3-05-Branch übernommen. Kein History-Rewrite, kein Force-Push, kein Merge nach staging.

## Konflikt und Auflösung

- Der einzige Konflikt lag in AGENTS.md. Die in staging bereits integrierten E3-01/02/03/04/06 wurden vollständig erhalten und um E3-05 ergänzt.
- Die E3-Tabelle beschreibt kumulativ genau 16 alte Pfade: zehn bereits integrierte und sechs in diesem PR vorbereitete Umzüge. Zwölf fachliche Integration-Roottests bleiben in der Baseline; gemeinsame Integrationshilfen und ihre Concurrency-Tests stehen unter Infrastructure/. Gründe und Prüfanlässe der übrigen Unit-, Hilfen-/Daten- und E2E-Bestände bleiben erhalten.
- Alle anderen Repositoryregeln sind unverändert. Die sechs Test-/Hilfsdateien sind exakt bytegleich zu den alten PR-Zielen bei ef69968e und ihren Quellpfaden am aktuellen staging-Ausgangsstand. Namespaces, Typen, Assertions, Attribute, Testdaten, Projektverweise und Ausgabepfade wurden nicht geändert.

| Alter Pfad | Zielpfad |
|---|---|
| `FinanceManager.Tests.Integration/CspTestHelpers.cs` | `FinanceManager.Tests.Integration/Infrastructure/CspTestHelpers.cs` |
| `FinanceManager.Tests.Integration/McpIntegrationTestBase.cs` | `FinanceManager.Tests.Integration/Infrastructure/McpIntegrationTestBase.cs` |
| `FinanceManager.Tests.Integration/RemoteIpTestStartupFilter.cs` | `FinanceManager.Tests.Integration/Infrastructure/RemoteIpTestStartupFilter.cs` |
| `FinanceManager.Tests.Integration/TestJwtTokens.cs` | `FinanceManager.Tests.Integration/Infrastructure/TestJwtTokens.cs` |
| `FinanceManager.Tests.Integration/TestWebApplicationFactory.cs` | `FinanceManager.Tests.Integration/Infrastructure/TestWebApplicationFactory.cs` |
| `FinanceManager.Tests.Integration/TestWebApplicationFactoryConcurrencyTests.cs` | `FinanceManager.Tests.Integration/Infrastructure/TestWebApplicationFactoryConcurrencyTests.cs` |

## Erneute Verifikation

- `dotnet build FinanceManager.sln -v minimal`: Ausgangsstand und konfliktbereinigter Stand jeweils Exitcode 0, 0 Fehler; jeweils 158 Bestandswarnungen.
- Erfolgreiche Discovery aller drei Testprojekte mit `dotnet test --project <Projekt>/<Projekt>.csproj --no-build --no-restore --list-tests`.
- Vollständiger Vergleich der sortierten Namensmultimengen mit der [bereits freigegebenen Normalisierung genau vier zufälliger GUID-Werte](https://github.com/martin-stromberg/FinanceManager/issues/712#issuecomment-7880268379) in PostingReferenceInvariantTests.Constructor_Succeeds_WhenExactlyOneReferenceSet; keine Änderung der Testdaten.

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

- Die vollständige Integrationssuite umfasst die beiden umgezogenen Factory-Concurrency-Fälle und alle Help-/CSP-/MCP-/API-Client-Konsumenten. Die vollständige Unit-Suite schließt die bestehenden Quellpfadguards ein; der vorhandene Category!=OsInterface-Filter bleibt unverändert.
- Die sechs E2E-Konfigurationsguard-Fälle sind ein zusätzlicher gezielter Fixture-Nachweis; sie sind keine erfolgreiche vollständige Browser-Suite. Ein erneuter lokaler Browser-Gesamtlauf war nicht Teil dieser dokumentarischen Konfliktauflösung.
- Vollständige aktuelle Logs, Discoverylisten und TRX-Dateien liegen lokal unter dem ignorierten artifacts/issue-712/pr-728-resolution/. Keine neue Repository-Automatisierung; #707 bleibt unverändert.

## Weiterhin offene E2E-Abnahme

- Der frühere vollständige E3-05-Browserlauf ergab 320 bestandene / 1 fehlgeschlagenen / 0 übersprungene Fälle. BudgetReportBackNavigationPlaywrightTests.BudgetReport_ViaBudgetList_ShowsBackAndReturnsToList scheiterte auch beim gezielten Lauf auf dem unveränderten Ausgangsstand: 1 Back-Aktion erwartet, 0 gefunden.
- Dieser Nachweis und die offene Inhaberentscheidung bleiben im [historischen Paketbericht](test-layout-e3-05-results.md) erhalten. Kein Fehler wurde durch Filter oder abgeschwächte Assertions ausgeblendet und kein fachlicher Fix in die Konfliktauflösung aufgenommen.
- #728 bleibt Draft; das Akzeptanzkriterium einer erfolgreichen betroffenen E2E-Suite ist weiterhin offen. Die neue PR-CI führt ihre konfigurierten Prüfungen separat aus.
