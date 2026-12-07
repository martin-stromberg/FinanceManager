# Test-Hilfen, Fixtures und Hilfsprojekte

Diese Bestandsaufnahme erfasst vorhandene Testutilities, die bei einer Assertions-Migration selbst betroffen sind oder als mögliche vorhandene Ablageorte in Frage kommen. Sie enthält keine Bewertung und keine Auswahl.

## Projektbezüge und Sichtbarkeit

- `FinanceManager.Tests.Integration` referenziert `FinanceManager.Tests` (`FinanceManager.Tests.Integration.csproj:28`).
- `FinanceManager.Tests.E2E` referenziert `FinanceManager.Tests.Integration` (`FinanceManager.Tests.E2E.csproj:34`) und dadurch transitiv auch das Unit-Testprojekt.
- Im Repository wurde kein `InternalsVisibleTo` gefunden. Die `internal`-Hilfen in `FinanceManager.Tests/TestHelpers` sind daher nicht automatisch für die anderen Testassemblys sichtbar.
- `FinanceManager.Tests.Integration.ApiClient/ApiClientBudgetReportUnbudgetedMirrorTests.cs` existiert als leere Datei (0 Bytes). Das Verzeichnis ist nicht als Projekt in `FinanceManager.sln` eingetragen und enthält keine `.csproj`-Datei.

## `FinanceManager.Tests/TestHelpers`

| Datei | Sichtbarkeit | Inhalt / Zweck | FluentAssertions-Bezug |
|---|---|---|---|
| `FinanceManager.Tests/TestHelpers/CapturingLogger.cs` | `internal` | Logger-Testdouble zum Aufzeichnen von Logeinträgen | keine `.Should()`-Nutzung |
| `FinanceManager.Tests/TestHelpers/CultureTestHelper.cs` | `internal static` | `WithInvariantCulture(Action)` pinnt CurrentCulture/CurrentUICulture für kulturabhängige Assertions | keine `.Should()`-Nutzung |
| `FinanceManager.Tests/TestHelpers/SecurityTxtSettingsTestData.cs` | `internal static` | Testdatenfabriken `ValidRequest`, `ValidRequestWithCanonical`, `MinimalRequest` | keine `.Should()`-Nutzung |
| `FinanceManager.Tests/TestHelpers/StubAccountService.cs` | `internal` | Stub Implementierung eines Account-Service-Contracts mit konfigurierbaren Rückgaben | keine `.Should()`-Nutzung |
| `FinanceManager.Tests/TestHelpers/TestEntityHelper.cs` | `internal static` | `SetEntityId(object, Guid)` setzt private Entity-Ids per Reflection | keine `.Should()`-Nutzung |
| `FinanceManager.Tests/TestHelpers/TestLoggerHelper.cs` | `internal static` | `CreateLogger<T>()` erzeugt Console-Logger | keine `.Should()`-Nutzung |
| `FinanceManager.Tests/TestHelpers/TestReturnAnalysisLocalizer.cs` | `internal` | Test-Lokalisierer für Return-Analyse-Texte | keine `.Should()`-Nutzung |

Weitere projektspezifische Testkonstruktionen außerhalb von `TestHelpers` sind u. a. `FinanceManager.Tests/Shared/StubHttpMessageHandler.cs`, `FinanceManager.Tests/Updates/UpdateOrchestratorAdapterTestFactory.cs` und `FinanceManager.Tests/Budget/Domain/BudgetberichtTestFixtures.cs`.

## `FinanceManager.Tests.Integration`

| Datei | Inhalt / Zweck | FluentAssertions-Bezug |
|---|---|---|
| `FinanceManager.Tests.Integration/TestWebApplicationFactory.cs` | öffentliche `WebApplicationFactory<Program>` mit isolierter SQLite-In-memory-Datenbank, Bootstrap-Admin, deaktivierten Hintergrunddiensten, isoliertem Webroot und Update-Arbeitsverzeichnis | keine eigene `.Should()`-Nutzung |
| `FinanceManager.Tests.Integration/TestJwtTokens.cs` | Hilfen für Test-JWTs | keine eigene `.Should()`-Nutzung |
| `FinanceManager.Tests.Integration/GlobalUsings.cs` | globale DTO-Usings | kein FluentAssertions-Using |

`TestWebApplicationFactory` ist `public` und wird durch die Projektreferenz auch im E2E-Projekt verwendet bzw. als Grundlage eigener E2E-Fixtures genutzt.

## `FinanceManager.Tests.E2E/Helpers`

| Datei | zentrale Methoden / Zweck | FluentAssertions-Bezug |
|---|---|---|
| `AccountsApiSeedHelper.cs` | `CreateAccountAsync`, `CreateAccountWithBalanceAsync`, `CreateBankContactAsync`, `CreateAccountWithUnknownBankContactAsync` | keine `.Should()`-Nutzung |
| `AuthGateway.cs` | UI/API-Login, Registrierung, Logout, tolerante Navigation | keine `.Should()`-Nutzung |
| `BrowserApiHelper.cs` | HTTP-Hilfen im Browserkontext (`DeleteAsync`, `PostNoContentAsync`, `SendRawAsync`) | keine `.Should()`-Nutzung |
| `HomePageGateway.cs` | Upload von Kontoauszugsdateien über die Startseite | keine `.Should()`-Nutzung |
| `InitializationVisibilityProbe.cs` | installiert einen Browser-Probe und prüft gesammelte Sichtbarkeitsfehler | Zeile 39: `errors.Should().Be("[]", "...")` |
| `ListPageGateway.cs` | Kapselung der generischen Listen-UI, inklusive `AssertNoHorizontalOverflowAsync` und `AssertNoTableHorizontalOverflowAsync` | Zeilen 164 und 212: `hasOverflow.Should().BeFalse(diagnostics)` |
| `ReportDashboardGateway.cs` | Interaktionen mit Report-Dashboard, Favoriten und Filterdialog | keine `.Should()`-Nutzung |
| `SessionExpiryProbe.cs` | beobachtet Form-Login, JWT-Ablauf und erwartete API-Aufrufe | Zeilen 24 und 52: Statusprüfungen per `.Should().Be(...)` mit Begründung |
| `SetupUpdateGateway.cs` | Interaktion mit dem Update-Setup-Tab | keine `.Should()`-Nutzung |
| `TestAuthCookieHelper.cs` | erzeugt/setzt Auth-Cookies mit kurzer Lebensdauer | keine `.Should()`-Nutzung |
| `TestUserSeeder.cs` | legt Testbenutzer, Adminrollen und Self-Contacts in der E2E-SQLite-Datei an | keine `.Should()`-Nutzung |

## `FinanceManager.Tests.E2E/Infrastructure`

| Datei | Inhalt / Zweck | FluentAssertions-Bezug |
|---|---|---|
| `PlaywrightWebAppFixture.cs` | startet die Web-App und Browser, verwaltet Ports, Artefakte, Update-Quellen und Serverlogs | keine eigene `.Should()`-Nutzung |
| `PathBaseWebAppFixture.cs` | Fixture für Tests unter PathBase/Reverse-Proxy-Präfix | keine eigene `.Should()`-Nutzung |
| `RegistrationGateWebAppFixture.cs` | Fixture für Registrierungs-Gate-Szenarien | keine eigene `.Should()`-Nutzung |
| `SessionExpiryWebAppFixture.cs` | Fixture für verkürzte Session-Lebensdauern und API-Beobachtungen | keine eigene `.Should()`-Nutzung |
| `PlaywrightBrowserSession.cs` | Browser-Session-Disposition | keine `.Should()`-Nutzung |
| `PlaywrightTestOptions.cs` | Umgebungsoptionen für Traces/Artefakte/Headless-Betrieb | keine `.Should()`-Nutzung |
| `BudgetDemoDataCollection.cs`, `PlaywrightCollection.cs` | xUnit-Collection-Definitionen | keine `.Should()`-Nutzung |
| `SessionExpiryFixtureConfigurationTests.cs` | Tests der Fixture-Konfiguration | verwendet bereits xUnit-`Assert.Equal`, keine FluentAssertions-Nutzung |

## Bestehende assertionsnahe Hilfsmethoden

- `ListPageGateway.AssertNoHorizontalOverflowAsync()` und `ListPageGateway.AssertNoTableHorizontalOverflowAsync()` sind bereits benannte, assertionsausführende Test-Hilfsmethoden. Beide sammeln Layoutdiagnosen und nutzen aktuell FluentAssertions.
- `InitializationVisibilityProbe.AssertVisibleAsync(IPage)` ist eine benannte assertionsausführende Hilfsmethode. Sie kombiniert eine FluentAssertions-Stringprüfung mit einer Playwright-`Assertions.Expect(...)`-Prüfung.
- `SessionExpiryProbe.ExpectApiAsync(...)` erzwingt erwartete HTTP-Status innerhalb einer Warteschleife und nutzt aktuell FluentAssertions.
- Es wurden keine eigenen Erweiterungsmethoden namens `Should` und keine projekteigenen allgemeinen Deep-Equality-Assertion-Hilfen gefunden.
- Einzige gefundene testspezifische Erweiterungsmethode ist die assertionsunabhängige Fluent-Testdaten-Hilfe `PostingAggregateTestExtensions.WithAdd(this PostingAggregate, decimal)` in `FinanceManager.Tests/Reports/ReportAggregationServiceMultiKindTests.cs:144-150`.
