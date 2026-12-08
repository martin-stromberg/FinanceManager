# Tasks: Security — Rate-Limiting auf den Login-Endpunkt (Issue #658)

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Security-Vorprüfung | `ProgramExtensions.ConfigureMiddleware` vor Produktivcodeänderungen auf `UseForwardedHeaders` vor `IpBlockMiddleware`/`UseRateLimiter`, geleerte Standard-Trust-Listen, explizite `ReverseProxy:KnownProxies`/`KnownNetworks` und `ForwardLimit = 1` verifizieren; Betriebsvoraussetzung für korrekte Proxy-Konfiguration dokumentieren | Offen | — |
| 2 | Rate-Limiting | Konstante `RateLimitPolicies.AuthLogin` mit Wert `"auth-login"` inklusive XML-Dokumentation ergänzen | Offen | — |
| 3 | Rate-Limiting | `AuthLoginRateLimiterPolicy` als `IRateLimiterPolicy<string>` in `FinanceManager.Web/Infrastructure` anlegen | Offen | — |
| 4 | Rate-Limiting | Konfigurationslesen und positive Validierung von `RateLimiting:AuthLogin:PermitLimit`/`WindowSeconds` mit Defaults 30/30 in `AuthLoginRateLimiterPolicy` implementieren | Offen | — |
| 5 | Rate-Limiting | Fixed-Window-Partitionierung pro `RemoteIpAddress` mit Fallback `"unknown"` und `QueueLimit = 0` in `AuthLoginRateLimiterPolicy.GetPartition` implementieren | Offen | — |
| 6 | Rate-Limiting | Policy-spezifisches `OnRejected` mit HTTP 429, JSON-`ApiErrorDto` (`API_Auth`/`Err_LoginRateLimited`/Legacy-`error`) und generischer nicht enumerierender Message implementieren | Offen | — |
| 7 | Rate-Limiting | `Accept-Language`-basierte serverseitige Message-Auflösung mit unterstütztem Sprachfallback und Kultur-Wiederherstellung in `AuthLoginRateLimiterPolicy` implementieren | Offen | — |
| 8 | Rate-Limiting | `AuthLoginRateLimiterPolicy` in `ProgramExtensions.RegisterAppServices` unter `RateLimitPolicies.AuthLogin` registrieren, ohne globalen `OnRejected`-Callback und ohne Änderung an `AuthSensitive`/`McpEndpoint` | Offen | — |
| 9 | API | `AuthController.LoginAsync` mit `[EnableRateLimiting(RateLimitPolicies.AuthLogin)]` versehen | Offen | — |
| 10 | API | XML-/Response-Dokumentation von `AuthController.LoginAsync` um HTTP 429 mit `ApiErrorDto` ergänzen | Offen | — |
| 11 | Konfiguration | `RateLimiting:AuthLogin` mit `PermitLimit = 30` und `WindowSeconds = 30` in `appsettings.json` aufnehmen | Offen | — |
| 12 | Ressourcen | `API_Auth_Err_LoginRateLimited` in `Controller.de.resx` und `Controller.en.resx` mit generischen, nicht enumerierenden Texten ergänzen | Offen | — |
| 13 | Ressourcen | `Error_LoginRateLimited` in `Login.de.resx` und `Login.en.resx` mit der bestätigten temporären Drosselungsmeldung ergänzen | Offen | — |
| 14 | UI | `window.fmAuthLogin` in `auth.js` bei Fehlerantworten um Auswertung/Rückgabe von `status` und `code` bei kompatiblem `error`-Vertrag erweitern | Offen | — |
| 15 | UI | `AuthJsResult` in `Login.razor` um die additiven Eigenschaften `status` und `code` erweitern | Offen | — |
| 16 | UI | `SubmitAsync` in `Login.razor` den 429-/`Err_LoginRateLimited`-Fall über `status`/`code`/`error` erkennen und auf `Error_LoginRateLimited` mappen lassen; andere Fehler unverändert lassen | Offen | — |
| 17 | Testkonfiguration | Hohe Standardwerte `RateLimiting:AuthLogin:PermitLimit = 100000` und `WindowSeconds = 30` in `TestWebApplicationFactory` ergänzen | Offen | — |
| 18 | Testkonfiguration | Hohe Environment-Defaults für `RateLimiting__AuthLogin__*` im gemeinsamen `PlaywrightWebAppFixture` ergänzen | Offen | — |
| 19 | Tests | `AuthLoginRateLimiterPolicyTests` als neue Unit-Testklasse anlegen | Offen | — |
| 20 | Tests | Unit-Tests `GetPartition_UsesRemoteIpAddress` und `GetPartition_UsesUnknown_WhenRemoteIpMissing` implementieren | Offen | — |
| 21 | Tests | Unit-Tests `Constructor_RejectsInvalidPermitLimit` und `Constructor_RejectsInvalidWindowSeconds` inklusive Default-Verhalten implementieren | Offen | — |
| 22 | Tests | Test-only `RemoteIpTestStartupFilter` in `FinanceManager.Tests.Integration` implementieren, der eine kontrollierte `RemoteIpAddress` vor der Produktivpipeline setzt | Offen | — |
| 23 | Tests | Integrationstest `Login_RateLimited_Returns429WithApiErrorBody` implementieren | Offen | — |
| 24 | Tests | Integrationstest `Login_RateLimited_CountsSuccessFailureAndInvalidModel` implementieren | Offen | — |
| 25 | Tests | Integrationstest `Login_RateLimited_DoesNotInvokeUserAuthService` implementieren | Offen | — |
| 26 | Tests | Integrationstest `Login_RateLimit_IsIndependentFromAuthSensitive` implementieren | Offen | — |
| 27 | Tests | Integrationstest `Login_RateLimit_IsPartitionedPerRemoteIp` implementieren | Offen | — |
| 28 | Tests | Integrationstest `Login_RateLimit_UsesTrustedForwardedClientIp` implementieren | Offen | — |
| 29 | Tests | Integrationstest `Login_RateLimit_IgnoresForwardedForFromUntrustedPeer` implementieren | Offen | — |
| 30 | Tests | Integrationstest `Login_RateLimited_UsesAcceptLanguageForApiErrorMessage` implementieren | Offen | — |
| 31 | Tests | Integrationstest `Login_RateLimit_ReplenishesAfterWindow` implementieren | Offen | — |
| 32 | E2E-Tests | `LoginRateLimitingWebAppFixture` mit niedrigem Login-Limit und großem Fenster nach dem Muster `RegistrationGateWebAppFixture` erstellen | Offen | — |
| 33 | E2E-Tests | `LoginRateLimitingCollection` als xUnit-Collection-Definition erstellen | Offen | — |
| 34 | E2E-Tests | `LoginRateLimitingPlaywrightTests.LoginThrottledByFirstRequest_ShowsLocalizedTemporaryMessage` implementieren | Offen | — |
| 35 | Dokumentation | `Docs/help/systemverwaltung-und-setup/api.md` um Login-Policy und 429-`ApiErrorDto`-Vertrag ergänzen | Offen | — |
| 36 | Dokumentation | `Docs/help/systemverwaltung-und-setup/installation.md` um Konfigurationsschlüssel, Defaults, Environment-Variablen und Reverse-Proxy-/Forwarded-Headers-Voraussetzungen ergänzen | Offen | — |
| 37 | Dokumentation | `Docs/help/systemverwaltung-und-setup/business-rules.md` um die fachliche Login-Rate-Limiting-Regel, Zählweise und Scope-Begrenzung ergänzen | Offen | — |
| 38 | Dokumentation | `Docs/help/systemverwaltung-und-setup/troubleshooting.md` um Hinweise zu unerwarteten 429-Antworten, NAT/shared IPs und Proxy-Fehlkonfigurationen ergänzen | Offen | — |
| 39 | Abnahme | Unit- und Integrationstests vollständig sowie den neuen E2E-Test gezielt ausführen und Ergebnisse dokumentieren | Offen | — |
