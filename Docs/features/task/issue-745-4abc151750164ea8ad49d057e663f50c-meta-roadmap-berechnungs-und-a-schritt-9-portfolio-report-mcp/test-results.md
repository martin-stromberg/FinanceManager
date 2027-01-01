# Testergebnisse — Schritt 9 (Aktivierung MCP-Portfoliobericht, Issue #742)

Datum: 2027-01-01
Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-9-portfolio-report-mcp`
Arbeitsstand: finaler Feature-Stand oberhalb des Planungscommits `ac9345fe`

## Ergebnis

**Status:** Keine Fehler

**Die für Schritt 9 verbindlichen Unit-, Integrations-, Vertrags-, Format-, Build- und Security-Nachweise sind grün.** Die vollständige Unit-/Komponenten-/Guard-Suite ist **4361/4361 grün**, die vollständige Integrationssuite **314/314 grün** (Schritt 8: 309 — plus die fünf zusätzlichen Aktivierungs-Publication-Tests, 1 → 6). Die sechs Publication-Tests belegen auf der echten produktiven `/mcp`-Strecke die Aktivierung: `tools/list`-Sichtbarkeit, parameterloser Vollbericht, `sections`/`forceRefresh`-Vertragssemantik, numerische Gleichheit mit dem REST-Ergebnis desselben Datenstands, `Err_Mcp_InvalidArguments`, `Err_Mcp_ScopeDenied` und `Err_Mcp_ReportVisibilityRestricted`.

Ein E2E-/Browser- oder IIS-Nachweis ist in diesem Schritt nicht erforderlich: Es gibt keine UI-Änderung. Die reale Protokollabnahme ist über die produktive JSON-RPC-Drahtstrecke (WebApplicationFactory mit produktivem Dispatcher, PAT-Authentifizierung, Scope-Evaluierung) in den Integrationstests gegeben — das ist die verbindliche End-to-end-Abnahme dieses MCP-Vertrags gemäß `plan.md` („Reale End-to-End-Abnahme"); die Abnahme gegen die produktive Linux-Installation bleibt ausdrücklich dem Projektabschluss vorbehalten (Owner-Einordnung, Pre-Release).

## Automatisierte Suites

| Suite / Lauf | Ergebnis | Artefakte | Einordnung |
|---|---:|---|---|
| Unit-/Komponenten-/Guardtests vollständig | **4361/4361 grün**, 0 fehlgeschlagen, 0 übersprungen, Exit 0, 4m04s | `inventory/test-results/final/final-unit.trx`, `unit-final.exit`, `unit-final.txt` | Endgültig grün |
| Integrationstests vollständig | **314/314 grün**, 0 fehlgeschlagen, 0 übersprungen, Exit 0, 9m44s | `inventory/test-results/final/final-integration.trx`, `integration-final.exit`, `integration-final-tail.txt` | Endgültig grün; 309 (Schritt 8) + 5 netto neue Publication-Tests |
| Publication-Integrationstests `McpPortfolioAnalysisReportPublicationTests` (6 Fälle) | **6/6 Passed** im vollständigen Integrationslauf | `inventory/test-results/final/final-integration.trx` (maschinell ausgewertet: alle sechs `outcome="Passed"`) | Reale produktive `/mcp`-Abnahme der Akzeptanzszenarien S1–S7 |
| Direkte Handler-/Projektionstests + Cachetests | **28/28 grün** (fokussierter Vorlauf, `FmPortfolioAnalysisReportToolTests` + `PortfolioAnalysisReportCacheServiceTests`) und im Vollsuite-Endlauf enthalten | `inventory/test-results/unit-final.txt` | Fortbestand Schritt 8 (S8) |
| Node-/Workflow-/Playwright-Guards | **54/54 grün**, Exit 0 | `inventory/test-results/npm-guard-tests.txt`, `npm-guard-tests.exit` | Unverändert grün (nach `npm ci` im Worktree) |

## CI-Profil lokal repliziert

| Prüfung | Ergebnis | Artefakt |
|---|---|---|
| Restore `dotnet restore FinanceManager.sln` | Exit 0; nur bekannte NU1510-Hinweise | `inventory/test-results/restore-final.txt`, `restore-final.exit` |
| Static analysis / warnings-as-errors mit der `pr-staging-ci.yml`-Ausnahmeliste (`xUnit2000;2009;2012;2013;2029;2031;1031`, `NU1510`, `BL0005;BL0012;BL0014;BL0016`), vollständiger nicht-inkrementeller Build | **Exit 0, 0 Fehler**; 158 ausschließlich freigegebene Bestandswarnungen (exakt die Schritt-8-Bestandszahl) | `inventory/test-results/build-warnings-as-errors-tail.txt`, `build-warnings-as-errors.exit` |
| `dotnet format FinanceManager.sln --verify-no-changes --no-restore --severity error` | **Exit 0**; nur harmlose Arbeitsbereich-Warnung | `inventory/test-results/format-final.txt`, `format-final.exit` |
| NuGet-Sicherheitsscan `dotnet list FinanceManager.sln package --vulnerable --include-transitive --format json --output-version 1` | **Exit 0, 9 Projekte, 0 Vulnerability-Einträge, stderr leer** | `inventory/test-results/nuget-vulnerability-scan.json`, `nuget-vulnerability-scan-summary.txt` |
| `git diff --check` | **Exit 0**; keine Whitespace-/Konfliktmarkerfehler | `inventory/test-results/git-diff-check.log`, `git-diff-check.exit` |

## Coverage

Die Cobertura-Dateien der vollständigen Läufe liegen als `FinanceManager.Tests/TestResults/coverage.cobertura.xml` (Unit) und `FinanceManager.Tests.Integration/TestResults/coverage.cobertura.xml` (Integration) im Build-Ausgabebereich; wegen ihrer Größe werden sie nicht in das Feature-Verzeichnis kopiert. Die kuratierte Zusammenfassung ist versioniert:

- Artefakt: `inventory/test-results/coverage-summary.txt`
- Unit-Lauf allein: **86,3 %** Line-Coverage, **61,9 %** Branch-Coverage
- **Gemergte CI-Coverage (ReportGenerator über beide Cobertura-Dateien, exakte CI-Kommandozeile): 89,3 % Line-Coverage, 66,4 % Branch-Coverage** — CI-Schwelle 70 % Line-Coverage: **bestanden**
- Anders als in Schritt 8 wurde der Integrationslauf diesmal mit Coverage-Instrumentierung ausgeführt; die exakt gemergte CI-Coverage ist damit nachgewiesen, keine dokumentierte Abweichung mehr nötig.
- Relevante Kerndateien: `McpPortfolioAnalysisReportProjection` 100 % Line-Coverage, `PortfolioAnalysisReportCacheService` ca. 96–100 %, `FmPortfolioAnalysisReportTool`-Handler ca. 91–100 % (Details in `coverage-summary.txt`).

## Neue/erweiterte Testabdeckung im fachlichen Fokus

| Bereich | Abdeckung |
|---|---|
| Aktivierungsabnahme produktive `/mcp`-Strecke | 6 Integrationstests: `IsListedAndCallable_AfterActivation` (S1), `SectionsAndForceRefresh_FollowTheContract` (S2/S3), `MatchesRestResult_Numerically` (S4), `WithoutReportsScope_FailsWithScopeDenied` (S5), `WithOnlyFilteredSourceScope_FailsVisibilityRestricted` (S6), `WithInvalidArguments_FailsClassified` (S7) |
| Fortbestand Schritt 8 | 19 direkte Handler-/Projektionsfälle + 9 Cachefälle unverändert grün (S8); Descriptor-Test präzisiert auf `katalog-v1` |
| Kalenderstabilität | Testdaten fix in der Vergangenheit (Kauf 2025-06-16, Kurs 2025-12-20); kein kalenderabhängiges Datum in den neuen Integrationstestdaten |

## Nicht erforderliche Nachweisarten

| Nachweis | Begründung |
|---|---|
| E2E-/Browser-Suite | Kein UI-Anteil; keine neue sichtbare Benutzerinteraktion. Die Endbenutzer-Wirkstrecke dieses Vertrags ist das MCP-Protokoll, dessen reale Abnahme über die produktive `/mcp`-Strecke in den Integrationstests erfolgt. |
| IIS-/Linux-Produktivabnahme | Ausdrücklich dem Projektabschluss vorbehalten (Scope-Ausschluss, Owner-Einordnung Pre-Release); keine Veränderung des Hosting-/Startup-Verhaltens außer den zwei DI-Registrierungszeilen, deren Wirksamkeit die Integrationstests auf dem produktiven Hostpfad belegen. |
| Migrationstest | Keine EF-Migration, keine Schemaänderung. |
| Screenshots / mobile Sichtprüfung | Keine visuelle Änderung. |
| Backup-/Restore-Fokustest | Kein neues persistiertes Benutzerdatenfeld. |

## Umgebungssnapshot

Maschinell erfasst in `inventory/test-results/environment-snapshot.txt`:

- Windows: `Microsoft Windows 11 Pro 10.0.26300`
- .NET SDK: `11.0.101` (einzige installierte SDK-Zeile)
- Node.js: `v24.15.0`
- npm: `11.10.0`
- Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-9-portfolio-report-mcp`
- Ausgangspunkt vor dem Abschlusscommit: Planungscommit `ac9345fe`
- Verbindliche externe Umgebungsbeschreibung: `Y:\Development\Entwicklungsumgebung\FinanceManager.md`, **Stand r2**; der Inhalt wird nicht in das Repository kopiert.

Hinweis: Die lokalen Node-Guards liefen auf Node 24 erfolgreich. CI verwendet Node 26; die Guard-Suite ist eine reine Node-Prüfung und hatte hier keine versionsbedingte Abweichung (wie Schritt 8).

## unbewiesen

- Laufzeitverhalten bei sehr großen Depots/externer Providerlatenz während `forceRefresh`: nicht lastgetestet; keine neue Finanzmathematik eingeführt (unverändert seit Schritt 8).
- Produktive Linux-Installation: bewusst dem Projektabschluss vorbehalten.

## kaputt

- Keine bekannten kaputten Produktivpfade oder offenen Testfehler.

## unbekannt

- Keine. Die in Schritt 8 offene `SinceVersion`-Frage ist beantwortet: Pre-Release-Katalogkonvention `katalog-v1` (kein Override, wie T39/T40), testseitig verankert und in der Fachdokumentation (`scope-und-toolkatalog.md`) begründet.
