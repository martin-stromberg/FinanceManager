# Detail 03: Versionsvergleich v1.37.0-rc.3 .. v1.37.0-rc.6

> Alle Tags existieren lokal (`v1.37.0-rc.1` .. `v1.37.0-rc.6`). Methodik: `git diff`/`git log`/`git grep` zwischen den Tags. **Kein Befund hier ist eine bestätigte Ursache** — nur Eingrenzung und Kandidatenbewertung.

## Commits rc.3..rc.6 (chronologisch, gruppiert)

| Gruppe | Commits | PR/Issue |
|---|---|---|
| Maintenance-Bundle (Architektur-/Sicherheitsreview) | `b604cae0` … `3a4b73db` — u. a. `29e9af14` „ProgramExtensions in Erweiterungsmodule entzerren", `2209c059` „.NET SDK auf 10er-Linie pinnen", `c5a2a0e9` „Legacy- und ungenutzte Paketreferenzen bereinigen", `b2470b55` Dependabot-Updates, `237d96dd` EF-Recovery-Pfad, `4279c86d` Benutzereinstellungen beim SQLite-Rebuild | PR #677 / Issue #675 |
| Login-Rate-Limiting | `3d914668`, `e08cfbe4`, `7f47de8f` (Merge), `d9db6f42`, `9bd4a1f8` | PR #678 / Issue #658 |
| CSP `style-src`-Härtung | `851add0e` … `533b7a60` — u. a. `220630cd` „CSP-Style-Migrationsgrundlagen und Browser-Gate", `d7861146` „Inline-Styles migrieren und LoadingBar lokalisieren", `9006767e` „style-src vollständig härten und **Reconnect-UI** absichern", `9ebf6403`/`92472a62`/`33738a87` Test-/CI-Fixes | PR #679 / Issue #672 |

Bisection-Hinweis: Das Maintenance-Bundle landete zuerst (in **rc.4** enthalten — `git ls-tree` zeigt `FinanceManager.Web/Extensions/` mit 10 Modulen ab rc.4; rc.3 hat nur `NavigationManagerExtensions.cs`). Rate-Limiting und CSP-Härtung folgten in rc.5/rc.6. Damit steht **rc.4 als erste Prüfstation** fest, wenn bisected wird.

## Diff-Befunde der auth-/navigations-/CSP-relevanten Dateien

### Unverändert (rc.3 == rc.6)

- `FinanceManager.Web/Infrastructure/Auth/JwtCookieAuthTokenProvider.cs`
- `FinanceManager.Web/Infrastructure/Auth/CircuitAuthTokenStore.cs`
- `FinanceManager.Web/Infrastructure/Auth/JwtRefreshMiddleware.cs`
- `FinanceManager.Web/Components/AuthRedirect.razor`
- `FinanceManager.Web/Components/Routes.razor`
- `FinanceManager.Web/Infrastructure/SecurityHeadersPolicy.cs`, `CspNonce.cs` (kein Diff)
- `FinanceManager.Web/Program.cs` (inhaltlich gleich; Rufer der Module)

→ bestätigt die Requirement-Feststellung: kein direkter Eingriff in Tokenprovider oder Login-Redirect.

### Neu/umstrukturiert: ProgramExtensions → Erweiterungsmodule (rc.4, `29e9af14`, PR #677)

- `FinanceManager.Web/Extensions/MiddlewarePipelineExtensions.cs` (+375 Zeilen, neu)
- `FinanceManager.Web/Extensions/CoreServicesExtensions.cs` (+142, neu)
- `FinanceManager.Web/Extensions/HttpClientExtensions.cs` (+170, neu)
- plus weitere Module (`BackgroundTaskExtensions.cs`, `IdentityAuthExtensions.cs`, `LoggingExtensions.cs`, `McpServiceExtensions.cs`, `RateLimitingExtensions.cs`, `StartupTaskExtensions.cs`, `LoadingBarExtensions.cs`)

**Stichprobenvergleich der Semantik rc.3 (`ProgramExtensions.cs`) vs. rc.6 (Module):**

| Aspekt | rc.3 | rc.6 | Befund |
|---|---|---|---|
| `RegisterPersistentService<JwtCookieAuthTokenProvider>(InteractiveServer)` | `ProgramExtensions.cs` Z. 101–102 | `CoreServicesExtensions.cs` Z. 70–72 | identisch |
| Pipeline-Reihenfolge (PathBase → ForwardedHeaders → Logging/IpBlock/RateLimit → HttpsRedir → ExcHandler → CSP/StaticFiles → AuthN/AuthZ/Antiforgery → Localization → JwtRefresh → AuthRedirect → Endpoints) | Z. 639–855 | `MiddlewarePipelineExtensions.cs` Z. 64–348 | Reihenfolge identisch (Aufrufsequenz per Extrakt verglichen) |
| `UseCookies = false` am Api-Client | Z. ~247 | `HttpClientExtensions.cs` Z. 77–86 | identisch |
| Forwarded-Headers bei leeren Trust-Listen | `ProgramExtensions.cs` Z. 660–694: `XForwardedFor|XForwardedProto` aktiv, leere Listen = **unbeschränktes Vertrauen** | `MiddlewarePipelineExtensions.cs` Z. 144–149: bei leeren Listen `ForwardedHeaders.None` — **Verarbeitung deaktiviert** | **Verhaltensänderung** (siehe Nebenbefund unten) |

**Nicht per Stichprobe ausgeschlossen:** Die Umstellung verteilt 690+ Zeilen Registrierungscode neu. Subtile Abweichungen — z. B. die Reihenfolge von `AddMemoryCache()` relativ zu anderen Registrierungen, Scope-/Lifetime-Nebeneffekte durch andere Modul-Aufrufreihenfolge in `RegisterAppServices`, oder ein verändertes Verhalten durch die Parallel-Änderungen (Dependabot: `Microsoft.IdentityModel.Tokens` 8.23.0 → 8.25.0) — sind mit dem hier geleisteten Stichprobendiff nicht widerlegt. Für die Diagnose empfiehlt sich ein vollständiger semantischer Vergleich von rc.3-`ProgramExtensions.cs` gegen die Summe der neuen Module (Kandidat für Hypothese 5/1).

### CSP-/Script-/Reconnect-Umbau (rc.5–rc.6, PR #679)

- `App.razor` Diff rc.3→rc.6: **+16 Zeilen** — zusätzliche CSS-Dateien, `js/fm-css-vars.js` (Z. 11), und neu `<ReconnectModal />` + `js/fm-reconnect-modal.js` (Z. 100–101) im Body vor `blazor.web.js`.
- `Components/Shared/ReconnectModal.razor` (+68, neu) — Circuit-Reconnect-UI.
- `Components/Shared/LoadingBar.razor` (+26), `Layout/MainLayout.razor` (±3), zahlreiche `.razor`-Seiten mit Inline-Style-Migration auf `data-fm-*`-Attribute + zentrale `FmCssVarsInterop`-CSSOM-Brücke (`CoreServicesExtensions.cs` Z. 119, Issue #672).
- Relevanz für den Bug: indirekt — CSP/`script-src` entscheidet, ob `blazor.web.js` und die Bootstrapping-Skripte hinter der Produktions-CSP überhaupt laden; das Reconnect-Modal verändert das Circuit-Lifecycle-Verhalten bei Verbindungsaufbau/-verlust. Beides berührt Hypothese 5 (Timing-/Lifecycle-Sichtbarwerden einer latenten Regression). **Kein direkter Eingriff in den Persisted-State-Mechanismus erkennbar.**

### Login-Rate-Limiting (rc.5–rc.6, PR #678)

- `AuthController.cs` +4 Zeilen: `[EnableRateLimiting(RateLimitPolicies.AuthLogin)]` + 429-Doku (Z. 54–55).
- `appsettings.json` +6: `RateLimiting:AuthLogin` PermitLimit 30 / 30 s.
- `Login.razor`/`auth.js`: 429-Fehlerbehandlung (kein Eingriff in den Erfolgspfad; `Nav.NavigateTo(..., forceLoad: true)` unverändert).
- Relevanz: Der erfolgreiche Login-Pfad ist unverändert; indirekt relevant über den Forwarded-Headers-Nebenbefund (Partitionierung über `::1` → legitime Benutzer können sich gegenseitig das Kontingent verbrauchen → 429 beim Login. Das ist aber ein **anderes** Fehlerbild als das berichtete: Der Login selbst war ja erfolgreich).

### Paket-/SDK-Änderungen

- `Microsoft.IdentityModel.Tokens` 8.23.0 → 8.25.0 (Validierung liegt außerhalb des Problems, wird aber im Handoff-Setter benutzt).
- `Microsoft.Extensions.Http` Referenz entfernt (war in rc.3 vorhanden) — Teil der Paketbereinigung; funktional unerheblich, da `IHttpClientFactory` über ASP.NET Core geteilt wird. **Nicht verifiziert**: ob die Entfernung Nebenwirkungen auf die Handler-Verkettung hat — unwahrscheinlich.
- `global.json`: neu SDK-Pin `10.0.100` mit `rollForward: latestFeature` (rc.3 hatte keine SDK-Sektion). TFM `net10.0` bereits in rc.3 — die Runtime-Anforderung ändert sich nicht, aber die konkret verwendete SDK-/Runtime-Patchversion im Build/Deployment kann sich geändert haben; Blazor-Server-Internals (Persistent State, Enhanced Nav) sind frameworkseitig und patchversionabhängig.
- `msTools.Web.Blazor` (rc.3 vorhanden) entfällt in rc.6-Liste — indirekter Hinweis auf LoadingBar-Umbau (`builder.Services.AddLoadingBar` ist weiterhin registriert, Z. 120); nicht auth-relevant.

## Forwarded-Headers-/Reverse-Proxy-Nebenbefund (Kontext, nicht Hauptscope)

- `appsettings.json` `ReverseProxy:KnownProxies`/`KnownNetworks` leer (~Z. 157–164).
- rc.3: leere Trust-Listen bei aktiviertem `XForwardedFor|XForwardedProto` = `ForwardedHeadersMiddleware` vertraut **jedem** Hop (unbeschränkt) → `X-Forwarded-Proto`/`For` des Caddy-Proxies wurden übernommen; `Request.IsHttps` und Client-IP stimmten.
- rc.6: explizite Deaktivierung bei leeren Listen (`MiddlewarePipelineExtensions.cs` Z. 144–149).
- Folgen in der Produktionskonfiguration (Linux, Caddy, `PathBase=/finance`):
  - externe Clients erscheinen als `::1` → `IpBlockMiddleware` und IP-Ratelimits arbeiten nicht clientbezogen; Login-Rate-Limit partitioniert alle externen Benutzer gemeinsam;
  - `X-Forwarded-Proto` nicht übernommen → `Request.IsHttps == false` → `Secure = Request.IsHttps` in `AuthController` Z. 78/139/165, `JwtCookieAuthTokenProvider` Z. 255/266, `JwtRefreshMiddleware` Z. 117/132 setzt Cookies **ohne** Secure-Flag (funktional nicht blockierend, sicherheitsrelevant).
  - **Hypothesenberührung (nicht belegt):** Wenn der Browser bzw. Caddy SameSite=Lax-Cookie-Weitergabe oder Mixed-Content-/Scheme-Details beim Reload beeinflusst, könnte das Cookie beim Dashboard-Prerender-Request fehlen — dann bricht der Handoff schon am Prerender weg (Hypothese 4 in requirement.md). Das ist prüfbar, indem serverseitig protokolliert wird, ob das Auth-Cookie beim Prerender-Request gesehen wird — im aktuellen Code nicht instrumentiert.
  - Entgegen requirement.md ist dieser Befund **kein** direkter Kandidat für „Bearer fehlt im Circuit" über den Handoff-Mechanismus selbst, weil rc.3→rc.6 das Cookie-Verhalten nur über `Secure`/`IsHttps` indirekt berührt; als Verstärker/Modifier bleibt er aber im Diagnoseplan.

## Zusammenfassung der plausiblen Regressionskandidaten (keine Ursachenbehauptung)

1. **rc.4-Refactoring der Service-Registrierung/Pipeline** (PR #677): flächige Neuverteilung des DI-/Pipeline-Codes; Stichproben zeigen identische Reihenfolgen, ein vollständiger semantischer Diff steht aus. Erste Bisect-Station.
2. **CSP-/Script-/Reconnect-Umbau** (PR #679): berührt Circuit-Start-/Reconnect-Lifecycle und Script-Ausführung; könnte einen latenten Handoff-Fehler sichtbar machen (Hypothese 5) oder die Reload-/Bootstrapping-Reihenfolge verändern (Hypothese 2).
3. **Framework-Patchlevel** durch SDK-Pinning `10.0.100` + `Microsoft.IdentityModel.Tokens` 8.25.0: Persistent-State-/Enhanced-Nav-Verhalten ist frameworkseitig; Patchlevel-Vergleich der Produktions-Builds rc.3 vs. rc.6 gehört in die Diagnose.
4. **Forwarded-Headers-Verhaltensänderung** (Nebenbefund): kein direkter Handoff-Kandidat, aber Modifier für Cookie-/Scheme-Verhalten hinter Caddy — Hypothese 4.
5. **Latent schon immer vorhanden:** Der Henne-Ei-Pfad (Detail 01) und die drei notwendigen Handoff-Bedingungen sind seit Einführung des Mechanismus fragil; rc.4–rc.6 könnten lediglich das Timing verändert haben, unter dem z. B. der Prerender-Cache gefüllt wird.
