# Bestandsaufnahme – FluentAssertions durch xUnit ersetzen (#665)

Basisbranch: `task/issue-665-bcaa033f66fa4637ab559f9720276796-maintenance-fluentassertions-l`  
Untersuchter Commit: `527aaaf781d61a88420700bb7c82b80b93d5a912` (`Backmerge from main to staging (#647)`)  
Ziel-Artefakte: siehe `requirement.md`. Diese Bestandsaufnahme beschreibt ausschließlich den Ist-Stand und enthält keine Migrationsentscheidung.

Die Aufnahme untersucht die vollständige FluentAssertions-Nutzung in allen drei Testprojekten, die verfügbaren xUnit-Bordmittel, vorhandene Test-Hilfen sowie den Build-/Test-Ausgangszustand vor der Migration. Sie enthält keine Bewertung und keine Umsetzung.

## Zusammenfassung

- Alle drei Testprojekte referenzieren `FluentAssertions` `8.11.0` direkt und parallel `xunit.v3` `4.0.3`; Produktivcode hat keine FluentAssertions-Abhängigkeit.
- Es wurden 3.654 syntaktische `.Should()`-Aufrufe in 186 C#-Dateien gezählt; 130 Dateien enthalten lokale oder globale FluentAssertions-Usings.
- Die Nutzung konzentriert sich auf einfache Wert-, Null-, Bool-, String- und Collection-Assertions, enthält aber 26 `BeEquivalentTo`, 26 `OnlyContain` inklusive Ketten, 81 Ausnahme-Assertions, 31 Toleranzvergleiche und mehrere reihenfolge- bzw. ausnahmeempfindliche Spezialfälle.
- In der reflektierten `xunit.v3.assert.dll` `4.0.3` sind u. a. `Equal`, `Equivalent`, `Contains`, `Single`, `All`, `InRange`, `Matches` und `ThrowsAsync` sichtbar; eigene `GreaterThan`/`LessThan`-Assert-Methoden wurden nicht gefunden.
- Es existieren keine projekteigenen `Should`-Erweiterungen und keine allgemeinen Deep-Equality-Hilfen; drei assertionsausführende E2E-Hilfsmethoden verwenden selbst FluentAssertions.
- Test-Ausgangszustand: Unit- und Integrationstests sind vollständig grün (3.156/3.156 bzw. 203/203); die E2E-Baseline endete mit 271/273 bestanden und zwei bereits vor der Migration vorhandenen Fehlern (`BudgetPurposeCard_EmbeddedRulesTable_NoTableHorizontalOverflow`, `AuthenticatedUser_ChangesPassword_ViaUi`). Details sind in [inventory/tests.md](inventory/tests.md) nachgewiesen.

## Details

### Dokumentübersicht

| Bereich | Detaildokument |
|---|---|
| Paketreferenzen, xUnit-Versionen, Using-Struktur, Produktivcode-Befund | [inventory/packages-xunit.md](inventory/packages-xunit.md) |
| Mengengerüst, Verteilung nach Projekten/Bereichen/Dateien | [inventory/usage.md](inventory/usage.md) |
| Vollständiger zeilenweiser Index aller `.Should()`-Aufrufe | [inventory/should-usage-index.md](inventory/should-usage-index.md) |
| Häufigkeiten der FluentAssertions-APIs und repo-intern ermittelte xUnit-APIs | [inventory/assertion-apis.md](inventory/assertion-apis.md) |
| Semantisch heikle Sonderfälle mit konkreten Fundstellen | [inventory/special-cases.md](inventory/special-cases.md) |
| Vorhandene Test-Hilfen, Fixtures und assertionsausführende Hilfsmethoden | [inventory/helpers.md](inventory/helpers.md) |
| Projektübergreifender Querschnittsbefund | [inventory/querschnitt.md](inventory/querschnitt.md) |
| Build-/Testbaseline vor der Migration | [inventory/tests.md](inventory/tests.md) |
| Konsolen- und TRX-Rohdaten der Baseline | [inventory/test-results/](inventory/test-results/) |

### 1. Ausgangspunkt und betroffene Projektdateien

Details: [inventory/packages-xunit.md](inventory/packages-xunit.md)

- Es gibt keine zentrale Paketverwaltung (`Directory.Packages.props` nicht vorhanden). Die Paketversionen stehen direkt in den drei Testprojekten.
- Alle drei Testprojekte referenzieren `FluentAssertions` direkt in Version `8.11.0`:
  - `FinanceManager.Tests/FinanceManager.Tests.csproj:42`
  - `FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj:22`
  - `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj:14`
- Alle drei Testprojekte referenzieren außerdem direkt `xunit.v3` `4.0.3` und `xunit.runner.visualstudio` `3.1.5` (`FinanceManager.Tests.csproj:33,43`, `FinanceManager.Tests.Integration.csproj:18,23`, `FinanceManager.Tests.E2E.csproj:20-21`). Aufgelöst werden u. a. `xunit.v3.assert/4.0.3` und transitiv `xunit.analyzers/2.3.0`.
- `global.json` aktiviert repo-weit `Microsoft.Testing.Platform`. Zielframework ist `net10.0`.
- In den Produktivprojekten `FinanceManager.Application`, `FinanceManager.Domain`, `FinanceManager.Infrastructure`, `FinanceManager.Shared` und `FinanceManager.Web` existiert weder eine FluentAssertions-Paketreferenz noch eine Using-Zeile; in deren `project.assets.json` ist FluentAssertions nicht enthalten.
- Einziger produktiver Textfund ist der dokumentarische Bibliotheksverweis `FinanceManager.Web/Components/Pages/Legal.razor:55` in der Aufzählung `ThirdParty_TestPackages`; er ist keine Assertion-Nutzung, wird aber beim vollständigen Entfernen der Bibliothek sichtbar veraltet.

### 2. Using-Struktur

Details: [inventory/packages-xunit.md](inventory/packages-xunit.md)

- `FinanceManager.Tests/GlobalUsings.cs:1-20` enthält nur DTO-/ViewModel-Namespace-Usings, kein FluentAssertions. `FinanceManager.Tests.csproj:59` enthält `<Using Include="Xunit" />`. 91 Testdateien haben jeweils ein lokales `using FluentAssertions;`.
- `FinanceManager.Tests.Integration/GlobalUsings.cs:1-10` enthält nur DTO-Namespace-Usings, kein FluentAssertions und kein Xunit. Die Projektdatei hat keinen projektweiten `<Using Include="Xunit" />`-Eintrag. 38 betroffene Testdateien haben lokale `using FluentAssertions;`-Zeilen; 46 der 49 C#-Dateien enthalten explizit `using Xunit;`.
- `FinanceManager.Tests.E2E/GlobalUsings.cs:2` enthält `global using FluentAssertions;`. `FinanceManager.Tests.E2E.csproj:28` enthält `<Using Include="Xunit" />`. Die 57 E2E-Dateien mit `.Should()` besitzen daher keine lokalen FluentAssertions-Using-Zeilen und auch keine expliziten `using Xunit;`-Zeilen.
- Es wurden keine `using FluentAssertions.<Namespace>`-Varianten, keine vollqualifizierten `FluentAssertions.*`-Aufrufe und keine eigenen Erweiterungsmethoden namens `Should` gefunden.

### 3. Umfang der FluentAssertions-Nutzung

Details: [inventory/usage.md](inventory/usage.md), [inventory/should-usage-index.md](inventory/should-usage-index.md)

Zählmethode: C#-Dateien unter den drei Testprojekten ohne `bin/`, `obj/` und `TestResults/`; jedes syntaktische `.Should()` zählt als Aufruf, auch wenn eine mehrzeilige Fluent-Kette folgt.

| Projekt | C#-Dateien gesamt | Dateien mit `.Should()` | Dateien mit lokalem/globalem FA-Using | `.Should()`-Aufrufe |
|---|---:|---:|---:|---:|
| `FinanceManager.Tests` | 362 | 91 | 91 lokale Usings | 1.883 |
| `FinanceManager.Tests.Integration` | 49 | 38 | 38 lokale Usings | 1.103 |
| `FinanceManager.Tests.E2E` | 80 | 57 | 1 globales Using | 668 |
| **Summe** | **491** | **186** | **130 Using-Dateien** | **3.654** |

Konzentrationen:

- `FinanceManager.Tests`: besonders viele Aufrufe in `Securities` (14 Dateien, 607 Aufrufe), `Infrastructure` (14 Dateien, 371) und `ViewModels` (8 Dateien, 200). Größte Einzeldateien sind `Securities/ReturnAnalysisServiceTests.cs` (241), `Infrastructure/BackupRestoreCoverageTests.cs` (129), `Securities/FifoCostBasisCalculatorTests.cs` (73), `Infrastructure/Postings/PostingReversalServiceTests.cs` (67) und `Securities/GoldenCrossAnalyzerTests.cs` (67).
- `FinanceManager.Tests.Integration`: 912 der 1.103 Aufrufe liegen unter `ApiClient`. Größte Einzeldateien sind `ApiClient/ApiClientBudgetReportUnbudgetedMirrorTests.cs` (137), `ApiClient/ApiClientStatementDraftsTests.cs` (110), `ViewModels/BudgetReportViewModelIntegrationTests.cs` (95), `ApiClient/ApiClientBudgetKpiContactsSetupTests.cs` (67) und `ApiClient/ApiClientDemoDataTests.cs` (64).
- `FinanceManager.Tests.E2E`: Schwerpunkte sind `Tests/Accounts` (111), `Tests/Navigation` (109), `Tests/Import` (102) und `Tests/StatementDrafts` (79). Die größte Einzeldatei ist `Tests/Accounts/AccountCardUxPlaywrightTests.cs` (67). Fünf weitere Aufrufe liegen in assertionsausführenden Helpern.

### 4. Verwendete FluentAssertions-APIs

Details: [inventory/assertion-apis.md](inventory/assertion-apis.md)

Die häufigsten ersten Assertions nach `.Should()` sind:

| API | Vorkommen |
|---|---:|
| `Be` | 1.418 |
| `NotBeNull` | 519 |
| `BeTrue` | 271 |
| `Contain` | 241 |
| `BeFalse` | 172 |
| `BeNull` | 142 |
| `ContainSingle` | 125 |
| `HaveCount` | 105 |
| `NotContain` | 86 |
| `BeEmpty` | 82 |
| `ThrowAsync` | 51 |
| `BeOfType` | 46 |
| `BeApproximately` | 31 |
| `BeEquivalentTo` | 26 |
| `Throw` | 25 |
| `OnlyContain` als erste Assertion | 22 |

Wichtige weitere Bestandteile:

- `.And.OnlyContain` kommt zusätzlich viermal vor, sodass `OnlyContain` inklusive Ketten insgesamt 26 Vorkommen hat.
- `.Which.*`-Ketten betreffen u. a. `StatusCode` (6), `Kind` (5), `FailureSource` (4), `InnerException` (2) sowie mehrere fachliche Eigenschaften.
- `.WithMessage(...)` kommt 10-mal vor; `.WithParameterName(...)` ist in zwei synchronen ArgumentException-Assertions enthalten.
- `ThrowAsync<HttpRequestException>()` wird in `FinanceManager.Tests.Integration/ApiClient/ApiClientAuthTests.cs:434-482` dreimal mit `.Where(ex => ex.StatusCode == ...)` kombiniert.
- Benannte `because:`-Argumente kommen 36-mal vor (9 in `FinanceManager.Tests`, 27 in E2E, 0 in Integration). Zusätzlich existieren zahlreiche positionsgebundene Begründungsstrings; diese sind nicht mechanisch eindeutig zählbar, weil Stringliterale bei varargs-/Collection-Assertions auch erwartete Werte sein können.

### 5. xUnit-Bordmittel im aktuellen Stand

Details: [inventory/assertion-apis.md](inventory/assertion-apis.md)

- Die Testprojekte verwenden bereits umfangreich xUnit-`Assert` neben FluentAssertions, insbesondere `Equal` (3.068 in den drei Testprojekten gezählte vorhandene Aufrufe), `True` (809), `False` (511), `Contains` (434), `Single` (399), `NotNull` (366), `Null` (277) und `ThrowsAsync` (148). Diese Tabelle ist eine Bestandsaufnahme vorhandener Aufrufe, kein API-Katalog.
- Die lokal gebaute `xunit.v3.assert.dll` der Version `4.0.3` wurde per Reflexion ausgewertet. Sichtbar sind u. a. `Equal`, `Equivalent`, `EquivalentWithExclusions`, `Contains`, `DoesNotContain`, `Single`, `All`, `Collection`, `InRange`, `NotInRange`, `Matches`, `DoesNotMatch`, `Distinct`, `Same`, `NotSame`, `IsType`, `IsAssignableFrom`, `Throws`, `ThrowsAsync` sowie Überladungen für numerische und zeitliche Toleranzen.
- In dieser reflektierten xUnit-Methodenliste existieren keine eigenen statischen `Assert.GreaterThan`/`Assert.LessThan`-Methoden. Vergleichs-Assertions aus FluentAssertions (`BeGreaterThan*` 63, `BeLessThan*` 28) fallen damit in die Gruppe der Fälle, für die xUnit nur indirekte Formen wie `Assert.True`/`Assert.InRange` oder projektinterne Hilfen zur Verfügung stellt.
- `Assert.Equivalent(object, object, bool strict = false)` ist in xUnit vorhanden. Laut XML-Dokumentation der Version prüft es tiefe Äquivalenz über öffentliche Properties/Felder; bei `strict = false` sind zusätzliche `actual`-Member/Collection-Daten erlaubt, bei `strict = true` nicht. Ob das jeweils zur konkreten FluentAssertions-Stelle passt, wurde nicht bewertet.
- Zusätzlich existieren in E2E 193 Aufrufe der bereits vorhandenen `Microsoft.Playwright.Assertions.Expect(...)`-API in 22 Dateien. Sie sind nicht Teil der 3.654 `.Should()`-Aufrufe und keine FluentAssertions-Nutzung.

### 6. Semantisch heikle Sonderfälle

Details: [inventory/special-cases.md](inventory/special-cases.md)

| Sonderfall | Vorkommen | zentrale Beobachtung |
|---|---:|---|
| `BeEquivalentTo` | 26 | Mischung aus einfachen Collections, DTO-/Objektgraph-Vergleichen, einem strikt geordneten Vergleich, einem bereits normalisierten JSON-Stringvergleich und vier reinen Stringvergleichen in E2E-Sprachtests; bei Strings bedeutet FluentAssertions-`BeEquivalentTo` exakte Übereinstimmung außer Groß-/Kleinschreibung |
| `OnlyContain` inkl. `.And.OnlyContain` | 26 | überwiegend prädikatbasierte Vollständigkeitsaussagen über Collections; mehrere E2E-Fälle prüfen komplexe Eintragszustände |
| `BeApproximately` | 31 | überwiegend `decimal`-Finanzwerte mit engen Toleranzen, zusätzlich Layout-/Pixelwerte in E2E |
| geordnete Collection-Assertions | 16 `Equal` nach `Should`, 2 `ContainInOrder`, 3 `BeInAscendingOrder`, 2 `BeInDescendingOrder`, 1 `WithStrictOrdering` | Reihenfolge ist an diesen Stellen ausdrücklich Teil der Testaussage |
| Ausnahmen | 25 `Throw`, 51 `ThrowAsync`, 1 `NotThrow`, 4 `NotThrowAsync` | teilweise einfache Typprüfung, teilweise Ketten mit `WithMessage`, `WithParameterName`, `.Which.*` und `.Where(...)` |
| Regex | 2 `MatchRegex`, 1 `Match` | u. a. E2E-Versionsanzeige und Pfad-/Textprüfungen |
| Datum/Zeit | 5 `BeAfter`, 2 `BeBefore` | v. a. Session-/JWT- und Analyse-Zeitpunkte |
| weitere Bereichs-/Vorzeichenfälle | `BeInRange` 1, `BeNegative` 1, `BePositive` 1, `OnlyHaveUniqueItems` 1, `HaveCountGreaterThanOrEqualTo` 2 | seltene, aber semantisch spezifische Assertions |

Charakteristische komplexe Fundstellen:

- `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests.cs:443-445`: `TopPositions` wird mit `BeEquivalentTo(..., options => options.WithStrictOrdering())` gegen die ersten zehn Einträge von `AllPositions` verglichen.
- `FinanceManager.Tests/Web/SetupUpdateViewModelTests.cs:164` und `:352`: vollständige DTO-Vergleiche von `vm.Settings` gegen `settings`.
- `FinanceManager.Tests.Integration/ApiClient/ApiClientBackupsWithDemoDataTests.cs:491-498`: Backup-Snapshots werden vor der Assertion normalisiert, sortiert und nach JSON serialisiert; `BeEquivalentTo` vergleicht dort faktisch Strings.
- `FinanceManager.Tests/Infrastructure/Budget/Mapping/BudgetberichtMapperTests_RawData.cs:93` sowie mehrere Integrationstests navigieren über `ContainSingle(...).Subject` durch verschachtelte Reportstrukturen.
- `FinanceManager.Tests/Web/AlphaVantageSecretProtectorTests.cs:72-74`: synchrone Ausnahme mit `WithMessage(...)`, anschließend prüft `.Which.Message` zusätzlich das Nichtauftreten eines Secret-Fragments.
- `FinanceManager.Tests/Updates/UpdateOrchestratorAdapterLockAndScheduleTests.cs:31-128`: fünf `ThrowAsync`-Assertions lesen mehrere Eigenschaften über `exception.Which.*` aus.
- Nicht gefunden wurden `BeCloseTo`, `BeWithin`, singuläres `Satisfy`, `AssertionScope`, `FluentAssertions.Execution`, `FluentActions` und projekteigene `Should`-Erweiterungen.

### 7. Test-Hilfen und assertionsausführende Methoden

Details: [inventory/helpers.md](inventory/helpers.md)

- `FinanceManager.Tests/TestHelpers` enthält allgemeine interne Hilfen (Logger, Kultur-Pinning, Testdaten, Reflection-ID-Setzer). Diese Dateien verwenden selbst keine `.Should()`-Aufrufe.
- Wegen fehlender `InternalsVisibleTo`-Einträge sind `internal`-Hilfen aus `FinanceManager.Tests` nicht automatisch in den beiden anderen Testassemblys sichtbar.
- `FinanceManager.Tests.Integration/TestWebApplicationFactory.cs` ist `public` und wird projektübergreifend genutzt; `TestJwtTokens.cs` und globale DTO-Usings enthalten keine Assertion-Logik.
- Assertionsausführende E2E-Hilfsmethoden mit FluentAssertions:
  - `FinanceManager.Tests.E2E/Helpers/ListPageGateway.cs:164` und `:212` (`hasOverflow.Should().BeFalse(diagnostics)`),
  - `FinanceManager.Tests.E2E/Helpers/InitializationVisibilityProbe.cs:39` (`errors.Should().Be("[]", ...)`),
  - `FinanceManager.Tests.E2E/Helpers/SessionExpiryProbe.cs:24,52` (Statusprüfungen per `.Should().Be(...)`).
- Es existieren keine projekteigenen allgemeinen Deep-Equality-Assertion-Hilfen. Einzige gefundene testspezifische Erweiterungsmethode ist die assertionsunabhängige Testdaten-Hilfe `PostingAggregateTestExtensions.WithAdd` in `FinanceManager.Tests/Reports/ReportAggregationServiceMultiKindTests.cs:144-150`.
- Randbefund: `FinanceManager.Tests.Integration.ApiClient/ApiClientBudgetReportUnbudgetedMirrorTests.cs` ist eine leere, versionierte Datei in einem nicht zur Solution gehörenden Verzeichnis ohne `.csproj`; sie beeinflusst die Migration der drei Testprojekte nicht.

### 8. Build- und Testbaseline vor der Migration

Details: [inventory/tests.md](inventory/tests.md)

- Restore und die drei Testprojekt-Builds wurden auf dem unveränderten Ausgangsstand erfolgreich ausgeführt (`0` Fehler; bekannte Warnungen u. a. `NU1510` und xUnit-Analyser-Warnungen). Rohdaten liegen unter [inventory/test-results/restore-build.log](inventory/test-results/restore-build.log).
- Unit-Testbaseline: 3.156/3.156 bestanden, 0 fehlgeschlagen, 0 übersprungen; TRX: [inventory/test-results/unit/test-results-regular-tests.trx](inventory/test-results/unit/test-results-regular-tests.trx).
- Integrationsbaseline: 203/203 bestanden, 0 fehlgeschlagen, 0 übersprungen; TRX: [inventory/test-results/integration/test-results-regular-integration.trx](inventory/test-results/integration/test-results-regular-integration.trx).
- E2E-Baseline: 271/273 bestanden, 2 fehlgeschlagen, 0 übersprungen, Exitcode `2` nach 26 min 55 s. Die beiden fehlgeschlagenen Einzeltests `FinanceManager.Tests.E2E.ListTableLayoutPlaywrightTests.BudgetPurposeCard_EmbeddedRulesTable_NoTableHorizontalOverflow` und `FinanceManager.Tests.E2E.ChangePasswordWellKnownPlaywrightTests.AuthenticatedUser_ChangesPassword_ViaUi` sind bereits im unveränderten Ausgangslauf fehlgeschlagen und in [inventory/tests.md](inventory/tests.md) mit Fehlertext und Stacktrace dokumentiert; Rohdaten liegen unter [inventory/test-results/e2e/](inventory/test-results/e2e/).
- Der Unit-Testlauf zeigt zusätzlich die Xceed-/Fluent-Assertions-Lizenzwarnung direkt in der Konsolausgabe; das ist ein sichtbarer Ist-Befund der aktuellen Abhängigkeit.

### 9. Weitere faktische Auffälligkeiten

1. Der gemessene Umfang beträgt 3.654 syntaktische `.Should()`-Aufrufe in 186 Dateien. Er ist stark auf wenige API-Familien konzentriert (`Be`, Null-/Bool-/String-/Collection-Assertions); daneben existieren mehrere Randfamilien mit jeweils eigener Semantik.
2. `BeEquivalentTo` ist kein einheitlicher Fall: es kommen einfache ungeordnete Collections, komplette DTOs, geordnete Objektsequenzen und reine Stringvergleiche vor.
3. Vergleichsoperatoren sind relevant, weil die reflektierte xUnit-`4.0.3`-Oberfläche keine eigenen `GreaterThan`/`LessThan`-Assertions enthält; allein `BeGreaterThan*`/`BeLessThan*` kommen zusammen 91-mal vor.
4. Ausnahme-Assertions sind teilweise mehr als Typprüfungen: `StatusCode`, `Message`, `ParamName`, `InnerException` und fachliche Eigenschaften werden über `.Where`, `.WithMessage`, `.WithParameterName` und `.Which.*` geprüft.
5. Drei assertionsausführende E2E-Hilfsmethoden enthalten selbst FluentAssertions und liegen damit innerhalb des gemessenen Nutzungsumfangs.
6. Die unterschiedliche Using-Struktur ist für die Bereinigung relevant: Unit/Integration nutzen lokale Usings, E2E ein einziges globales Using; Integration hat zudem kein projektweites xUnit-Using und nutzt überwiegend explizite `using Xunit;`-Zeilen.
7. Die vollständige E2E-Suite ist in der lokalen Umgebung grundsätzlich ausführbar, zeigt aber bereits auf dem unveränderten Ausgangsstand mindestens einen bestehenden Layoutfehler und zeitabhängige Einzelfehler; Details und Endstand stehen in [inventory/tests.md](inventory/tests.md).
8. Der dokumentarische Verweis in `Legal.razor` ist kein Code-Use, aber ein zusätzlicher Textfund bei repo-weiter Suche nach `FluentAssertions`.
