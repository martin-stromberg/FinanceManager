# Übersetzte Anforderung

> Quelle: GitHub-Issue #680 in `martin-stromberg/FinanceManager` — „Login seit 1.37.0-rc.6 defekt: Blazor-Circuit erhält kein Bearer-Token, interne API-Aufrufe liefern 401".

## Ziel und Problemkontext

Nach dem direkten Update von **1.37.0-rc.3** auf **1.37.0-rc.6** ist die Anmeldung über die UI faktisch nutzlos: `POST /api/auth/login` meldet serverseitig `Login success` und setzt das `FinanceManager.Auth`-Cookie korrekt (HttpOnly, SameSite=Lax, passendes Expiry — im Browser verifiziert), aber alle nachfolgenden internen API-Aufrufe der Blazor-Server-Seite (`/api/notifications`, `/api/user/settings/profile`, `/api/home-kpis`, `/api/background-tasks/active`, …) scheitern mit `401`.

Entscheidende Beobachtung aus dem Produktionslog: Es gibt **keine** Token-Validierungsfehlermeldung — `JwtBearerHandler` bekommt bei diesen Aufrufen offenbar **gar kein Bearer-Token** präsentiert (`Bearer was not authenticated` → `Bearer was challenged`). Das Problem liegt also nicht in der Token-Validierung, sondern in der Token-**Bereitstellung** für den Blazor-Circuit.

„Seit rc.6" bedeutet zunächst „zuerst in rc.6 beobachtet", nicht zwingend „in rc.6 eingeführt" — rc.4 und rc.5 sind noch nicht geprüft. Ein erster Codevergleich zeigt **keine** relevante Änderung in `JwtCookieAuthTokenProvider`, `CircuitAuthTokenStore` oder dem Login-Redirect zwischen rc.3 und rc.6; die Ursache des Regressionszeitpunkts ist offen.

Ziel: Nach einer echten UI-Anmeldung muss der Blazor-Circuit zuverlässig ein verwertbares Bearer-Token besitzen, sodass das Dashboard alle benötigten Daten ohne interne 401 lädt.

## Fachlicher Scope

### Auslöser und betroffene Benutzerflüsse

- **Auslöser:** Anmeldung eines beliebigen Benutzers über die UI (`Login.razor`).
- **Betroffener Fluss:** Gesamter Post-Login-Betrieb der Blazor-Server-Anwendung — Dashboard (KPIs, Notifications, Profil, Hintergrundaufgaben) und alle weiteren Seiten, die über den serverseitigen internen `Api`-HttpClient Daten laden.
- **Beobachtetes Symptom:** Login-Formular erscheint erneut bzw. Seiten zeigen keine Daten, obwohl der Login serverseitig erfolgreich war.
- **Nicht automatisch betroffen:** browserdirekte API-Aufrufe mit Cookie — die JWT-Bearer-Konfiguration kann bei solchen Requests zusätzlich das Auth-Cookie auswerten. Die Aussage „jeder API-Aufruf scheitert" ist daher auf den serverseitigen internen `Api`-HttpClient zu beschränken.

### Gesicherter technischer Mechanismus (Ist-Zustand, keine Lösung)

- Interne API-Aufrufe laufen über einen eigenen `HttpClient` (`"Api"`) mit `UseCookies = false` (`FinanceManager.Web/Extensions/HttpClientExtensions.cs`, ca. Z. 77–85) — bewusst, um kein benutzerübergreifendes Cookie-Leak über den shared `CookieContainer` zu erzeugen. Authentifizierung erfolgt daher ausschließlich über Bearer-Token aus `IAuthTokenProvider.GetAccessTokenAsync()` via `AuthenticatedHttpClientHandler`.
- `JwtCookieAuthTokenProvider` ist scoped (effektiv pro Blazor-Circuit). In `GetAccessTokenAsync()` (`FinanceManager.Web/Infrastructure/Auth/JwtCookieAuthTokenProvider.cs`, ca. Z. 98–158): Mit verfügbarem `HttpContext` kann das Cookie direkt gelesen werden; im laufenden Circuit existiert normalerweise **kein** `HttpContext` — dann zählt nur der im Circuit zwischengespeicherte Token.
- `AuthController.LoginAsync` ruft `PrimeTokenCache` auf der Instanz des eigenen API-Request-Scopes auf (`FinanceManager.Web/Controllers/AuthController.cs`, ca. Z. 80) — nicht automatisch dieselbe Instanz, die ein späterer/aktiver Circuit verwendet. `PrimeCache` publiziert den Token zusätzlich benutzerbezogen im singleton `CircuitAuthTokenStore`; ein frischer Circuit findet diesen Eintrag aber nur, wenn er die UserId bereits kennt — bei `_cachedToken == null` liefert auch `TryGetSubject(null)` nichts (Henne-Ei-Problem).
- Der vorgesehene Ausweg ist der `PersistedTokenKey`-Mechanismus (`[PersistentState]`, ca. Z. 33–61): Beim Prerendering soll ein opaquer, single-use Handoff-Key in den persistenten Komponentenstatus geschrieben und beim Aufbau des interaktiven Circuits wieder aufgelöst werden. Das beobachtete Verhalten bedeutet: **Dieser Handoff erreicht den verwendeten Circuit offenbar nicht oder nicht rechtzeitig** — warum, ist noch nicht bewiesen.
- `Login.razor` ruft nach erfolgreichem Login `Nav.NavigateTo(..., forceLoad: true)` auf (ca. Z. 90). Der in Response-Headern beobachtete `blazor-enhanced-nav: allow`-Header belegt **nicht**, dass die konkrete Login-Navigation per Enhanced Navigation erfolgte; die Hypothese „Enhanced Navigation verhindert den nötigen vollständigen Reload" ist derzeit nicht ausreichend belegt.

### Einzugrenzende Ursachenhypothesen (zu verifizieren, keine bestätigte Root Cause)

1. **Prerender-Handoff wird nicht korrekt serialisiert/deserialisiert** — persistente Service-Instanz wird im relevanten Renderpfad nicht rechtzeitig erzeugt, State nicht in die Seite geschrieben oder beim Circuit-Start nicht wiederhergestellt.
2. **Nach dem Login findet entgegen `forceLoad: true` kein echter vollständiger Reload statt** — der alte, unauthentifizierte Circuit bleibt aktiv oder es entsteht kein neuer Prerender-Handoff.
3. **Der Handoff läuft, aber der interaktive Circuit verwendet eine andere Service-Instanz/einen anderen Scope als der persistierte Zustand** — `_cachedToken` bleibt trotz erfolgreicher Serialisierung leer.
4. **Reverse-Proxy-/PathBase-/Cookie-Details verändern den Reload- oder Authentifizierungspfad** — Cookie ist im Browser sichtbar, aber noch nicht dokumentiert, ob es beim entscheidenden Seitenreload tatsächlich mitgesendet und serverseitig gelesen wird.
5. **Die Regression war bereits latent vorhanden** und wird durch Timing-/Lifecycle-Änderungen in rc.4–rc.6 (CSP-/Script-/Reconnect-Umbauten, Navigations-/Laufzeitverhalten) erst sichtbar.

### Bekannte Testlücke (Teil des Scopes)

In `AuthGateway.cs` des E2E-Projekts existieren zwei Login-Wege:

- `LoginAsync` ruft `/api/auth/login` direkt auf und navigiert explizit per `page.GotoAsync("/")` — erzeugt sicher einen neuen Dokumentenrequest/Prerender-Pfad und kann den Handoff-Fehler strukturell überdecken.
- `LoginThroughUiAsync` benutzt das echte UI, verifiziert aber nur URL-Wechsel/NetworkIdle — nicht, dass Dashboard-Daten tatsächlich über den serverseitigen `Api`-Client geladen wurden und keine internen 401 auftreten.

Es fehlt eine inhaltliche Backend-Assertion nach dem echten UI-Login.

## Akzeptanzszenarien

1. **Ursache nachgewiesen:** Die tatsächliche Ursache des fehlenden Circuit-Tokens ist eindeutig nachgewiesen und im Fix erläutert — nicht nur symptomatisch behoben.
2. **Produktionskonfiguration funktioniert:** Nach einer echten UI-Anmeldung in der Produktionskonfiguration (Linux, Reverse Proxy, `PathBase=/finance`) laden Notifications, Profil, KPIs und Hintergrundaufgaben ohne interne 401.
3. **E2E-Absicherung:** Ein E2E-Test nutzt den echten UI-Login und wartet anschließend auf mindestens einen echten, aus dem Backend geladenen Dashboard-Wert bzw. überwacht zusätzlich, dass interne `Api`-Aufrufe nicht mit 401 scheitern.
4. **Test erkennt beide Fehlerbilder:** Der Test erkennt sowohl „kein vollständiger Reload" als auch „Reload erfolgt, aber Handoff/Wiederherstellung scheitert" — je nachdem, welcher Pfad als unterstütztes Verhalten definiert wird.
5. **Verhaltensentscheidung dokumentiert:** Es ist dokumentiert, ob Enhanced Navigation nach Login unterstützt werden soll oder ob ein vollständiger Reload zwingender Bestandteil des Login-Handoffs ist.

## Benötigte Diagnose (Vorgehen im Issue vorgegeben)

- rc.4/rc.5 gegenprüfen oder per Commit-/Deployment-Bisection die einführende Änderung eingrenzen.
- Im Browser eindeutig aufzeichnen, ob der Login-Abschluss einen vollständigen Dokumentenreload oder eine Enhanced/Client-Navigation auslöst.
- Serverseitig diagnostisch nachvollziehen (ohne Tokens zu protokollieren): wird `PersistedTokenKey` beim Prerendering gesetzt? Wird der Setter beim interaktiven Circuit aufgerufen? Ist `_cachedToken` danach vorhanden? Existiert nach dem Login ein `CircuitAuthTokenStore`-Eintrag für die UserId? Wird das Auth-Cookie beim Dashboard-Prerender-Request serverseitig gesehen?
- Prüfen, ob der Registrierungsweg `RegisterPersistentService<JwtCookieAuthTokenProvider>(InteractiveServer)` in Kombination mit der scoped Registrierung und Auflösung über `IAuthTokenProvider` den erwarteten Service tatsächlich persistiert/wiederherstellt.
- Verhalten mit/ohne Reverse Proxy sowie mit/ohne `PathBase=/finance` vergleichen.
- Prüfen, ob `returnUrl`-Leerwert/Validierung und `NavigateTo("", forceLoad: true)` im produktiven Browser wirklich die erwartete Ziel-URL mit Reload erzeugen.

## Nicht-Ziele und Abgrenzungen

- **Reverse-Proxy-/Forwarded-Headers-Regression ist separat zu entscheiden:** `ReverseProxy:KnownProxies`/`KnownNetworks` sind in `appsettings.json` leer (ca. Z. 157–164); seit rc.6 deaktiviert der Code die Forwarded-Header-Verarbeitung in diesem Fall explizit (`FinanceManager.Web/Extensions/MiddlewarePipelineExtensions.cs`, ca. Z. 102–150), während rc.3 leere Trust-Listen faktisch unbeschränkt interpretierte. Folgen: externe Clients erscheinen nur als `::1`; `IpBlockMiddleware` und IP-basierte Rate-Limits arbeiten nicht clientbezogen; das Login-Rate-Limit partitioniert alle externen Benutzer gemeinsam über `::1` (legitime Benutzer können sich gegenseitig das Kontingent verbrauchen); `X-Forwarded-Proto` wird nicht übernommen (`Request.IsHttps` hinter TLS-terminierendem Proxy ggf. falsch, Auswirkung auf Secure-Cookie-Entscheidungen). Dies ist **vermutlich nicht** die direkte Ursache des fehlenden Bearer-Tokens, soll aber wegen Sicherheits-/Verfügbarkeitsfolgen **zeitnah separat** behandelt werden. Zu entscheiden (nicht zwingend in diesem Issue): sichere Deployment-Defaults vs. zwingende Konfiguration mit Validation/Startup-Warnung vs. Dokumentation — blindes Loopback-Trusting ist selbst ein Zielkonflikt (Header-Spoofing bei direkt erreichbarer Anwendung).
- **Keine Token-Validierungsänderungen:** Das Problem liegt nicht in der JWT-Validierung; Änderungen an Signatur-/Validierungsparametern sind nicht Ziel dieses Issues.
- **Keine Aufweichung der Cookie-Isolation:** `UseCookies = false` am internen `Api`-HttpClient ist eine bewusste Sicherheitsentscheidung (kein benutzerübergreifendes Cookie-Leak); eine „Lösung", die dieses Verhalten verwässert, ist kein akzeptabler Fix ohne explizite fachliche Neubewertung.
- **Keine Behandlung bereits bestätigter Hypothesen:** Keine der fünf Ursachenhypothesen darf ohne Verifikation als Root Cause behandelt und „gefixt" werden.

## Offene fachliche Punkte

1. **Soll Enhanced Navigation nach dem Login unterstützt werden** oder ist ein vollständiger Seitenreload zwingender Bestandteil des Login-Handoffs? Diese Entscheidung bestimmt, welches Verhalten der E2E-Test als korrekt definiert.
2. **Ist der `PersistedTokenKey`-Handoff der dauerhaft gewollte Mechanismus** — oder soll die Tokenversorgung des Circuits grundsätzlich anders erfolgen? (Abgrenzung: Eine grundsätzliche Neukonzeption wäre ein eigenes Vorhaben; dieses Issue zielt auf Wiederherstellung des funktionierenden Logins.)
3. **Reverse-Proxy-/Forwarded-Headers:** In diesem Issue nur dokumentiert — die Entscheidung über Ausprägung und Zeitplan der separaten Behandlung steht noch aus.

## Umgebung / Rahmenbedingungen

- Deployment: Linux, `linux-x64`, hinter Caddy-Reverse-Proxy (`PathBase=/finance`).
- Vorher funktionierend beobachtet: **1.37.0-rc.3**; zuerst fehlerhaft beobachtet: **1.37.0-rc.6**; rc.4/rc.5 ungeprüft.
