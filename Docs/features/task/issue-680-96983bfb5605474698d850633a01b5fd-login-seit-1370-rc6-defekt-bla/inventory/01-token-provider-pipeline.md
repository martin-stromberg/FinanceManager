# Detail 01: Tokenprovider, DI-Registrierung und Persisted-State-Mechanismus

## DI-Registrierung und Lebensdauern

| Service | Lebensdauer | Registrierungsstelle | Zeile |
|---|---|---|---|
| `JwtCookieAuthTokenProvider` | **scoped** (effektiv pro Blazor-Circuit bzw. pro HTTP-Request) | `FinanceManager.Web/Extensions/HttpClientExtensions.cs` | 61 |
| `IAuthTokenProvider` → Alias auf dieselbe scoped Instanz (`sp.GetRequiredService<JwtCookieAuthTokenProvider>()`) | scoped | `FinanceManager.Web/Extensions/HttpClientExtensions.cs` | 62 |
| `AuthenticatedHttpClientHandler` | transient | `FinanceManager.Web/Extensions/HttpClientExtensions.cs` | 60 |
| `CircuitAuthTokenStore` | **singleton** (prozessweit, nutzt shared `IMemoryCache`) | `FinanceManager.Web/Extensions/CoreServicesExtensions.cs` | 92 |
| `IMemoryCache` | singleton, **Standard-`AddMemoryCache()` ohne SizeLimit** | `FinanceManager.Web/Extensions/CoreServicesExtensions.cs` | 104 |
| Named `"Api"`-`HttpClient` (`IHttpClientFactory`) | transient/Factory, `UseCookies = false` | `FinanceManager.Web/Extensions/HttpClientExtensions.cs` | 65–86 |
| Scoped `HttpClient` (der tatsächlich injizierte) | scoped — manuell konstruiert: `AuthenticatedHttpClientHandler` mit `InnerHandler` aus `IHttpMessageHandlerFactory.CreateHandler("Api")` | `FinanceManager.Web/Extensions/HttpClientExtensions.cs` | 87–93 |
| `IApiClient` (`ApiClient`) | scoped, wrappt den scoped `HttpClient` | `FinanceManager.Web/Extensions/HttpClientExtensions.cs` | 94 |
| `IHttpContextAccessor` | singleton | `FinanceManager.Web/Extensions/CoreServicesExtensions.cs` | 76 |

### Beobachtungen zur Registrierung

- Der injizierte scoped `HttpClient` ist **nicht** der Factory-verwaltete `"Api"`-Client selbst, sondern ein manuell zusammengebauter Client (`HttpClientExtensions.cs` Z. 87–93): `using var configured = ...CreateClient("Api")` wird nur für die `BaseAddress` benutzt und sofort disposed. Der Handler-Baum ist `AuthenticatedHttpClientHandler` → `IHttpMessageHandlerFactory.CreateHandler("Api")` (der Factory-Handler inkl. `HttpClientHandler` mit `UseCookies = false`). Die BaseAddress wird aus dem aktuellen Request (`Scheme://Host + PathBase`) abgeleitet (Z. 67–75) — bei fehlendem `HttpContext` Fallback `https://localhost:5001/`.
- Da der Handler transient und der Client scoped ist, hängt der Tokenprovider-Bezug am Circuit-Scope: alle Komponenten eines Circuits teilen Provider-Instanz und `_cachedToken`.
- `UseCookies = false` ist dokumentierte Sicherheitsentscheidung (Z. 79–85): kein benutzerübergreifendes Cookie-Leak über den shared `CookieContainer`. Laut requirement.md nicht verhandelbar.

## `JwtCookieAuthTokenProvider` im Detail

`FinanceManager.Web/Infrastructure/Auth/JwtCookieAuthTokenProvider.cs` (310 Zeilen):

- **Cache-Felder:** `_cachedToken`/`_cachedExpiry` instanzbezogen (Z. 23–24), Lock `_sync` (Z. 22).
- **`GetAccessTokenAsync` (Z. 98–158), drei Pfade:**
  1. `HttpContext` vorhanden und Response nicht gestartet (Z. 108–125): Cookie `FinanceManager.Auth` direkt lesen; fehlt das Cookie → `InvalidateCache()` + `null`. Achtung: **löscht den Cache auch dann, wenn nur ein Zwischenrequest ohne Cookie vorliegt**.
  2. Kein `HttpContext` (laufender Circuit), Cache noch gültig (Z. 129–144): Cache liefern; im Renewal-Fenster wird versucht, ein neueres Token aus der Registry (`CircuitAuthTokenStore.TryGetCurrent`) zu übernehmen.
  3. Cache leer/abgelaufen (Z. 148–157): Registry-Adoption **nur wenn die UserId bereits bekannt ist** — `TryGetSubject(_cachedToken)` mit `_cachedToken == null` liefert `null` → kein Lookup → `null`. **Henne-Ei-Problem** (vgl. requirement.md Z. 28): Ein frischer Circuit ohne Handoff kann die Registry nie finden, obwohl `AuthController.LoginAsync` den Token dort publiziert hat.
- **`PrimeCache` (Z. 228–242):** setzt `_cachedToken` der jeweiligen Instanz **und** publiziert per `SetCurrent(userId, …)` in der prozessweiten Registry. Wird aufgerufen aus `AuthController.PrimeTokenCache` (Request-Scope-Instanz!), `JwtRefreshMiddleware` (Z. 68/127) und indirekt über den Handoff-Setter.
- **`[PersistentState] PersistedTokenKey` (Z. 33–61):**
  - *Getter:* nur wenn `_cachedToken` gesetzt → erzeugt neuen opaken Single-use-Key via `_tokenStore.StoreForHandoff` (Z. 36). **Wenn der Prerender den Cache nie gefüllt hat, wird schlicht nichts persistiert** — kein Fehler, kein Log.
  - *Setter:* löst den Key via `TryTakeHandoff` auf, validiert das Token erneut (`ValidateToken`, Z. 48), cached es und publiziert es zusätzlich als `SetCurrent` für die UserId (Z. 55). Bei ungültigem/abgelaufenem Key oder Token: `InvalidateCache()` — ebenfalls still.

## `CircuitAuthTokenStore`

`FinanceManager.Web/Infrastructure/Auth/CircuitAuthTokenStore.cs` (117 Zeilen):

- Handoff: `StoreForHandoff` (Z. 40–51) — zufälliger Guid-Key, `IMemoryCache`-Eintrag mit `Size = 1` und **60 s absoluter TTL** (Z. 15). `TryTakeHandoff` (Z. 60–77) ist single-use durch `_handoffLock` + Remove (Z. 65–73).
- Registry: `SetCurrent`/`TryGetCurrent` (Z. 86–114) keyed by UserId, Ablauf = Token-Expiry.
- **Dokumentationsabweichung:** Der Kommentar (Z. 43) behauptet, der shared `IMemoryCache` sei „configured with a SizeLimit" — tatsächlich wird `AddMemoryCache()` ohne Optionen aufgerufen (`CoreServicesExtensions.cs` Z. 104). Funktional harmlos (Size-Angaben ohne Limit sind erlaubt), aber die Begründung für `Size = 1` entfällt; ein mehrfach verwendeter shared Cache ohne Limit kann im Übrigen durch andere Einträge kein Evicting der Handoff-Keys erzwingen — umgekehrt kann aber auch nichts die Keys vorzeitig verdrängen. Kein Fehler, nur Kommentarrotz.

## `RegisterPersistentService` / wo der Provider im Prerender/Circuit instanziiert wird

- Registrierung: `FinanceManager.Web/Extensions/CoreServicesExtensions.cs` Z. 70–72:
  ```csharp
  builder.Services.AddRazorComponents()
      .AddInteractiveServerComponents()
      .RegisterPersistentService<JwtCookieAuthTokenProvider>(Microsoft.AspNetCore.Components.Web.RenderMode.InteractiveServer);
  ```
- `RegisterPersistentService<T>` (ASP.NET Core, `.NET 8+`) registriert den Service so, dass beim Prerendering die `[PersistentState]`-Properties in den persistenten Komponentenstatus (`<persisted-component-state>` im HTML) serialisiert und beim Start des interaktiven Circuits deserialisiert werden. Voraussetzungen dafür:
  1. Der Service muss **während des Prerenders tatsächlich aufgelöst werden** (sonst existiert keine Instanz, deren State persistiert werden könnte). Auflösung erfolgt hier transitiv: Komponenten fordern `IApiClient`/`HttpClient`/`IAuthTokenProvider` — praktisch jede datenladende Seite; `App.razor` selbst nicht direkt.
  2. Der Prerender-Request muss authentifiziert sein, damit der Cookie-Pfad den Cache füllt — `App.razor` Z. 149–164 authentifiziert das Bearer-Schema explizit, weil Bearer nicht Default-Scheme ist und `HttpContext.User` sonst anonym bliebe. Das betrifft zwar primär `HttpContext.User`/Antiforgery, nicht direkt den Provider-Cookiepfad (der liest das Cookie unabhängig vom Principal), ist aber Teil des Gesamtprerender-Verhaltens.
  3. Die Serialisierung läuft am Ende des Prerender-Requests über den persistierenden Render-Mode; ob die scoped Instanz des Prerender-Requests dieselbe ist wie die beim Renderer registrierte, entscheidet die Blazor-Infrastruktur — nicht im Repo-Code sichtbar und daher **eine der offenen Diagnosestellen** (Hypothesen 1 und 3 in requirement.md).
- Es gibt im Repo **keine Diagnose-Instrumentierung** (keine Logs im Getter/Setter, kein Counter) — die in requirement.md geforderte Diagnose („wird `PersistedTokenKey` gesetzt? wird der Setter aufgerufen?") ist mit dem aktuellen Code nicht beobachtbar.

## `AuthenticatedHttpClientHandler` — das stille 401-Ventil

`FinanceManager.Web/Infrastructure/Auth/AuthenticatedHttpClientHandler.cs`:

- Z. 45: `GetAccessTokenAsync(CancellationToken.None)` — bewusst entkoppelt vom Request-CancellationToken.
- Z. 47–50: **jede** Exception beim Tokenabruf wird verschluckt; Z. 52–55: nur bei nicht-leerem Token wird der Header gesetzt. Folge: Bei Handoff-Versagen gehen Requests kommentarlos ohne `Authorization` raus → Server: `Bearer was not authenticated` → `Bearer was challenged` → 401 — exakt das Produktionslog-Bild. Es existiert keinerlei Logging an dieser Stelle.
- Z. 61–69: Client-Abbrüche werden in synthetische 499-Antworten übersetzt (Debugger-Schonung).

## 401-Weiterverarbeitung im `ApiClient`

`FinanceManager.Shared/ApiClient.cs`:

- Z. 146: bei `HttpStatusCode.Unauthorized` → `AuthenticationRequired`-Event (Z. 138) und/oder `ApiAuthenticationRequiredException` (Z. 55, beim Throw-Pfad).
- Circuit-Pfad: `AuthRedirect.razor` Z. 19/27–30 abonniert das Event → `RedirectToLoginAsync` → `NavigateTo(..., forceLoad: true)` (Z. 126) → Benutzer sieht erneut das Login-Formular (Symptom 1).
- Prerender-Pfad: `AuthenticationRedirectMiddleware` übersetzt die Exception in 302 `/login?returnUrl=…` (Symptom 2 beim ersten Laden).
