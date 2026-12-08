# Bestandsaufnahme: Tests

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt (mit Zeitzone): 2026-12-08, Läufe ca. 04:50–05:05 +01:00 (Mitteleuropäische Zeit)
- Branch und Commit-ID: `task/issue-658-ea71307f49c24bef8015ad1da28194ac-security-rate-limiting-auf-den`, Commit `527aaaf781d61a88420700bb7c82b80b93d5a912` (2026-12-06 07:38:28 +0100)
- Uncommittete Änderungen im getesteten Stand: ausschließlich das untracked Feature-Verzeichnis `Docs/features/task/issue-658-…/` (requirement.md und während der Läufe entstandene Inventory-Artefakte); **keine** Änderungen an Produktivcode oder Tests
- Testumgebung und Runtime-/SDK-Versionen: Windows, .NET SDK 11.0.100, Zielframework `net10.0`, Debug-Konfiguration, SQLite-In-Memory-Testdatenbanken (Integrationstests)
- Ermittelte Testsuiten und Quellen der Testbefehle: `.github/workflows/pr-staging-ci.yml` bzw. `staging-ci.yml` definieren drei Suiten — `FinanceManager.Tests` (Unit, in CI mit `--filter-not-trait "Category=OsInterface"`), `FinanceManager.Tests.Integration` und `FinanceManager.Tests.E2E` (Playwright). Lokal wurde ohne Coverage-/Report-Flags und ohne den OsInterface-Filter getestet.

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| Unit | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --nologo` (ohne Filter) | Repositorywurzel | 0 | 3156 | 0 | 0 | [unit-tests.log](test-results/unit-tests.log) |
| Integration | `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --nologo` | Repositorywurzel | 0 | 203 | 0 | 0 | [integration-tests.log](test-results/integration-tests.log) |

Hinweis: Der Unit-Lauf weicht vom CI-Befehl ab, weil der Filter `--filter-not-trait "Category=OsInterface"` nicht gesetzt wurde — lokal wurden also **mehr** Tests ausgeführt als im CI-Regularlauf, alle erfolgreich. Dauer Unit: ~49 s, Integration: ~6 min 13 s.

### Nachgewiesene bestehende Testfehler

Es wurden **keine** Testfehler nachgewiesen: Beide ausgeführten Suiten sind vollständig grün (3156/3156 bzw. 203/203, jeweils 0 übersprungen). Für die nicht ausgeführte E2E-Suite kann keine Aussage getroffen werden (siehe nächster Abschnitt).

### Testlücken und Ausführungsprobleme

- **`FinanceManager.Tests.E2E` (Playwright) wurde im Rahmen dieser Bestandsaufnahme nicht ausgeführt.** Grund: Die Suite startet pro Testlauf echte Browser gegen eine vollständig gehostete App-Instanz und hat eine Laufzeit im zweistelligen Minutenbereich bis deutlich darüber; sie ist im CI als eigener Job separat ausgewiesen. Playwright-Browser sind lokal installiert (`%USERPROFILE%\AppData\Local\ms-playwright` mit chromium/firefox/webkit), ein Lauf wäre also grundsätzlich möglich — er wurde aus Zeitgründen nicht angestoßen. Der Ausgangszustand dieser Suite ist damit **unbekannt**; Fehler dort dürfen später nicht als „preexisting" behandelt werden, ohne sie nachzuweisen. Ausführung gemäß CI: `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj` (in CI mit `--no-build -c Debug`).
- Keine Build-, Setup- oder Infrastrukturfehler bei den ausgeführten Läufen; beide Logs enthalten lediglich Compiler-/Analyzer-Warnungen (u. a. NU1510, xUnit2012/2009/2031), keine Fehler.

## Testklassen

### `AuthRateLimitingTests` (`FinanceManager.Tests.Integration/AuthRateLimitingTests.cs`)
Integrationstests für die bestehende `auth-sensitive`-Policy. Hilfsmethode `CreateLimitedFactory()` setzt `RateLimiting:AuthSensitive:PermitLimit = 2` und `WindowSeconds = 300` über `factory.ConfigurationOverrides`.
- `UsersExists_RateLimited_Returns429` — 4 GET-Requests an `/api/users/exists`; erwartet mindestens ein `200` und zuletzt `429`.
- `Register_RateLimited_Returns429` — 4 POST-Requests an `/api/auth/register` mit jeweils eindeutigen Benutzernamen; erwartet zuletzt `429`.

Es existiert **kein** Test für Rate-Limiting auf `POST /api/auth/login` und kein Test, der den 429-Antwortbody (z. B. `ApiErrorDto`) prüft — die aktuellen Tests assertieren nur den Statuscode.

### `UserAuthServiceTests` (`FinanceManager.Tests/Auth/UserAuthServiceTests.cs`)
Unit-Tests des Login-/Registrierungsverhaltens auf Service-Ebene (keine HTTP-Ebene, kein Rate-Limiting):
- `LoginAsync_FirstAndSecondInvalid_NoLock` — erste zwei Fehlversuche ohne Lockout
- `LoginAsync_ThirdInvalid_LeadsToIdentityLockout` — Identity-Lockout ab drittem Fehlversuch
- `LoginAsync_Success_ResetsIdentityLockout` — erfolgreicher Login setzt Lockout-Zähler zurück
- `LoginAsync_ShouldReturnToken_OnValidCredentials` — Token-Ausstellung bei gültigen Zugangsdaten
- `LoginAsync_ShouldRejectInactiveUser_WithoutPasswordSignInOrToken` — inaktiver Benutzer wird ohne Passwortprüfung abgelehnt
- `LoginAsync_ShouldSucceed_AfterIdentityLockExpired_AndValidCredentials` — Login nach Ablauf des Lockouts
- `LoginAsync_ShouldNotOverwritePreferredLanguage_WhenAlreadyNull` / `_WhenExplicitLanguageIsSet` — Sprachpräferenz-Verhalten
- `RegisterAsync_*` — Erstbenutzer-Admin, Duplikate, Demo-Daten, Self-Registration, Concurrency
- `ChangePasswordAsync_*` — Passwortwechsel-Fehlercodes

### Weitere berührte Testklassen
- `UpdateControllerIntegrationTests` (`FinanceManager.Tests.Integration/UpdateControllerIntegrationTests.cs`, Zeile 589) — nutzt `POST /api/auth/login` zur Authentifizierung in einem nicht-auth-spezifischen Test; wäre bei einem engen Login-Limit ein Flake-Kandidat, weshalb die Factory-Defaults hoch sein müssen.
- `CookieCsrfProtectionTests`, `SecurityHeadersTests`, `HelpSecurityMiddlewareTests`, `McpEndpointTests` u. a. — indirekt berührt über die Middleware-Pipeline, nicht über das Login-Kontingent.
- `AuthenticationFlowPlaywrightTests` (`FinanceManager.Tests.E2E/Tests/Auth/AuthenticationFlowPlaywrightTests.cs`) — browserbasierter Login-/Registrierungsfluss über die UI (nicht in dieser Bestandsaufnahme ausgeführt).
- `RegistrationGatePlaywrightTests`, `SessionExpiryPlaywrightTests`, `ChangePasswordWellKnownPlaywrightTests` — weitere Auth-E2E-Tests.

## Hilfsmethoden

### `TestWebApplicationFactory` (`FinanceManager.Tests.Integration/TestWebApplicationFactory.cs`)
- `ConfigurationOverrides` (Dictionary) — zusätzliche Konfigurationswerte, vor dem ersten `CreateClient()` setzbar.
- Eingebaute Test-Overrides (Zeilen 122–138): u. a. `RateLimiting:AuthSensitive:PermitLimit = 100000` und `WindowSeconds = 10`, damit serielle Testläufe nicht zufällig in 429 enden (Kommentar verweist explizit auf 429-Flake-Vermeidung). Für eine künftige `AuthLogin`-Policy existiert noch **kein** entsprechender hoher Default.
- Seedet Bootstrap-Admin (`BootstrapAdminUsername`/`BootstrapAdminPassword`), deaktivierte Hintergrunddienste, isolierte SQLite-In-Memory-DB pro Factory, isoliertes Webroot.
- `FixedUtcNow` — optionaler fixer `TimeProvider`.
- `InitializationGate` — statisches Semaphore zur Serialisierung der DB-Erstellung über parallele Factory-Instanzen.

### `PlaywrightWebAppFixture` (`FinanceManager.Tests.E2E/Infrastructure/PlaywrightWebAppFixture.cs`)
- Startet `FinanceManager.Web` als eigenen Prozess; setzt u. a. `RateLimiting__AuthSensitive__PermitLimit = 100000` (Zeile 335) als Environment-Override. Für `AuthLogin` existiert noch kein Override.

### `AuthGateway` (`FinanceManager.Tests.E2E/Helpers/AuthGateway.cs`)
- `RegisterAsync(username, password)` — Registrierung über UI-Felder + direkten API-POST aus dem Browser-Kontext.
- `LoginAsync(username, password)` — füllt `#login-user`/`#login-pass` und postet `LoginRequest` an `/api/auth/login` aus dem Browser-Kontext (`BrowserApiHelper.PostJsonAsync`), wartet auf Home-Navigation.
- `LoginThroughUiAsync` — Login über die echte UI (für Tests, die den Login-Fluss selbst prüfen).

### `TestJwtTokens` (`FinanceManager.Tests.Integration/TestJwtTokens.cs`)
- Hilfsfunktionen zum Erzeugen gültiger Test-JWTs ohne Login-Request (entkoppelt die meisten Integrationstests vom Login-Endpunkt).
