# Umsetzungsplan: Login seit 1.37.0-rc.6 defekt — Blazor-Circuit ohne Bearer-Token (Issue #680)

> Plan auf Basis von [requirement.md](requirement.md), [inventory.md](inventory.md), den Detailinventuren in `inventory/` und den Korrekturen aus [plan-check.md](plan-check.md). Ziel ist ein kleiner, nachweisbarer Bugfix des bestehenden Prerender-/Circuit-Handoffs — keine Auth-Neukonzeption. Dieser Planungsschritt ändert keinen Produktivcode.

## 1. Verbindliche Scope-Klärung

### 1.1 Zielverhalten nach dem Login: Wiederherstellung des bestehenden Ist-Zielpfads

Der unterstützte Post-Login-Pfad für diesen Bugfix ist der **bereits im Code angelegte vollständige Dokumentenreload mit anschließendem Prerendering und `PersistedTokenKey`-Handoff in einen neuen interaktiven Circuit**. Das ist keine neue, vom Anwender nachträglich bestätigte Produktentscheidung und wird auch nicht so formuliert. Die Grundlage ist der vorhandene Implementierungsvertrag:

- `Login.razor` ruft nach erfolgreichem Login bereits `Nav.NavigateTo(..., forceLoad: true)` auf.
- `JwtCookieAuthTokenProvider.PersistedTokenKey` ist bereits als `[PersistentState]`-Handoff zwischen Prerender und interaktivem Circuit implementiert.
- Die technische Dokumentation und die bestehenden Circuit-Tests beschreiben denselben Mechanismus.

Dieser Bugfix stellt daher den aktuell vorgesehenen Ist-Zielpfad wieder her. Enhanced Navigation nach dem Login bleibt unverändert **nicht unterstützt**; sie wäre eine separate Weiterentwicklung mit eigenem fachlichem und technischem Design.

Technische Begründung:

1. Der Login-Circuit entsteht vor der Anmeldung und ist zunächst unauthentifiziert. Die browserseitige `fetch`-Anmeldung setzt das HttpOnly-Cookie zwar im Browser, macht es aber nicht nachträglich im bereits laufenden serverseitigen Circuit verfügbar.
2. Im laufenden Circuit existiert normalerweise kein `HttpContext`; `JwtCookieAuthTokenProvider` kann das neu gesetzte Cookie dort nicht erneut aus dem Request lesen. Scoped Services und der bereits verkettete interne `HttpClient` bleiben zudem an den bestehenden Circuit-DI-Scope gebunden.
3. Enhanced Navigation ist gerade darauf ausgelegt, ein vollständiges Dokumentenladen zu vermeiden. Selbst wenn Framework-seitig persistente Komponentenzustände bei Navigationen aktualisiert werden können, ersetzt das nicht den hier benötigten Wechsel von einem unauthentifizierten Circuit-/DI-Scope zu einem frischen, aus einem authentifizierten Prerender-Request entstandenen Circuit-/DI-Scope. Bereits injizierte scoped Provider- und Handler-Instanzen werden dadurch nicht rückwirkend repariert.
4. Ein echter Dokumentenreload erzeugt dagegen einen neuen HTTP-Request mit Auth-Cookie, einen neuen Prerender-Scope, die Serialisierung des Handoffs und anschließend einen frischen Circuit-Scope. Genau diese Grenze ist der existierende Handoff.

Konsequenzen für Test und Fix:

- Der Regressionstest muss einen echten vollständigen Reload nach dem UI-Login als Teil des bestehenden Zielpfads prüfen.
- Zeigt die Diagnose, dass trotz `forceLoad: true` keine echte Dokumentennavigation erfolgt, ist diese Reload-Garantie der Fehler und wird minimal repariert.
- Es wird **kein** Token-Synchronisationsmodell für den alten, unauthentifizierten Login-Circuit gebaut.
- Der Test muss dennoch beide Fehlerbilder unterscheiden: „kein vollständiger Reload" und „Reload erfolgt, aber Prerender-Handoff/Wiederherstellung scheitert".
- Ob Enhanced Navigation nach Login künftig zusätzlich unterstützt werden soll, bleibt eine separate Produkt-/Architekturfrage und ist nicht Voraussetzung dieses Bugfixes.

### 1.2 Auth- und Sicherheitsleitplanken

- `UseCookies = false` am internen `Api`-HttpClient bleibt unverändert. Es wird keine Cookie-Weitergabe über einen gemeinsamen `CookieContainer` eingeführt.
- Das JWT wird weiterhin nicht in HTML, Response-Headern, Logs oder browserseitig lesbarem Speicher abgelegt. Der Handoff bleibt ein opaker, serverseitiger Single-use-Key.
- Keine Änderung der JWT-Signatur-, Validierungs- oder Security-Stamp-Logik; das Produktionslog zeigt fehlende Bearer-Header, nicht fehlerhafte Tokenvalidierung.
- Keine grundsätzliche Neukonzeption des Auth-Modells. Repariert wird der dokumentierte, bereits vorgesehene Handoff so klein wie möglich.
- Diagnoseheader, Korrelations-IDs und Instanz-IDs sind nicht sensitiv, werden nicht zur Authentifizierung oder Autorisierung verwendet und dürfen niemals Tokens, Handoff-Keys, Cookie-Werte oder Benutzer-IDs enthalten.

### 1.3 Reverse-Proxy-/Forwarded-Headers-Nebenbefund

Die in der Inventur dokumentierte Forwarded-Headers-/Reverse-Proxy-Regression (`ReverseProxy:KnownProxies`/`KnownNetworks`, `Request.IsHttps`, clientbezogene Rate-Limits/IP-Blockierung) wird in diesem Bugfix **nicht eigenständig behandelt**. Das Issue ordnet sie als separat zu behandelnden Nebenbefund ein.

Dieser Scope-Ausschluss betrifft nur die eigenständige Behebung, nicht die Diagnose. Eine produktionsnähere Proxy-Diagnose ist vor dem Fix verbindlich (siehe Abschnitt 2.5), weil sonst nicht zwischen App-Regression und deploymentabhängigem Modifier unterschieden werden kann.

Eingeengte Ausnahme ohne neue Rückfrage: Nur wenn die Diagnose eindeutig nachweist, dass genau diese Verarbeitung die direkte Root Cause des fehlenden Circuit-Tokens ist (z. B. das Auth-Cookie fehlt nachweisbar beim entscheidenden Post-Login-Dokumentenrequest), wird ausschließlich die für die Login-Wiederherstellung notwendige minimale Korrektur in diesem Issue vorgenommen. Die übergreifenden Fragen sichere Deployment-Defaults, Startup-Validierung, IP-Ratelimits und Dokumentation bleiben auch dann ein separates Folgeissue.

### 1.4 Nicht-Ziele

- Keine Unterstützung von Enhanced Navigation als Post-Login-Handoff in diesem Bugfix.
- Keine Aufweichung der Cookie-Isolation des internen API-Clients.
- Keine Token-Validierungsänderungen.
- Keine flächige UI-/Ribbon-/Layout-Umstellung.
- Keine Behebung unabhängiger Forwarded-Headers-/Rate-Limit-/IP-Block-Probleme außerhalb der oben genannten Root-Cause-Ausnahme.
- Keine Produktivcodeänderungen im aktuellen Planungsschritt.

## 2. Root-Cause-first-Vorgehen

Es wird **kein Produktivfix** begonnen, bevor der Fehlerpfad reproduzierbar beobachtet und einer konkreten Ursachenkategorie zugeordnet ist. Die Diagnose wird so angelegt, dass sie anschließend als Regressionsschutz erhalten bleiben kann.

### 2.1 Framework-Verifikation von `RegisterPersistentService` vor der eigentlichen Fehlerdiagnose

Bevor E1–E8 interpretiert werden, wird der tatsächliche `RegisterPersistentService`/`PersistentServicesRegistry`-Mechanismus gegen die eingesetzte .NET-10-Runtime verifiziert. Grundlage ist der ASP.NET-Core-`release/10.0`-Stand aus dem Plan-Check; zusätzlich wird eine kleine, reproduzierbare Probe gegen die exakt verwendete SDK-/Runtime-Version ausgeführt. Geeignet ist ein minimaler isolierter Blazor-Host mit einem scoped Dummy-Service oder eine stark begrenzte Instrumentierungsprobe in der E2E-Umgebung.

Zu verifizieren und im Diagnoseprotokoll festzuhalten sind:

- Auflösungszeitpunkt des registrierten konkreten Services im jeweils aktiven DI-Scope;
- RenderMode-Filterung durch `RegisterPersistentService<JwtCookieAuthTokenProvider>(InteractiveServer)`;
- Persistierungszeitpunkt und Restore-Zeitpunkt (`Initial`, `LastSnapshot`, `ValueUpdate` bzw. tatsächlich verwendete Restore-Context-Konstellation);
- `null`-Semantik: `PersistInstanceState` serialisiert nur nicht-null Werte. Ist `PersistedTokenKey` beim Persistieren `null`, existiert kein Eintrag, und der Setter wird später nicht mit `null` aufgerufen;
- geschützte HTML-Repräsentation durch den serverseitigen `ProtectedPrerenderComponentApplicationStore`;
- Verhalten bei Enhanced Navigation nur soweit nötig, um die oben begründete Scope-Grenze zu bestätigen; es wird keine Enhanced-Nav-Unterstützung implementiert.

**Korrigierte Instanzlogik:** Unterschiedliche Provider-Instanzen in Prerender und Circuit sind wegen unterschiedlicher DI-Scopes erwartet und kein Fehler. Die relevante Konsistenz ist scope-intern:

1. **Prerender-Scope:** Dieselbe Provider-Instanz, die das Cookie gelesen und den Cache gefüllt hat, muss auch die Instanz sein, deren `PersistedTokenKey`-Getter beim Persistieren ausgeführt wird.
2. **Circuit-Scope:** Dieselbe Provider-Instanz, deren `PersistedTokenKey`-Setter den wiederhergestellten State verarbeitet, muss auch die Instanz sein, die über den scoped `IAuthTokenProvider`-Alias vom internen `HttpClient`/`AuthenticatedHttpClientHandler` verwendet wird.
3. **Restore-Ort:** Der serialisierte Service-State-Wert muss im richtigen Circuit-Scope restauriert werden — nicht in einem Request-Scope, nicht in einem anderen Circuit und nicht in einer zusätzlichen Factory-Scope-Kopie.

Die Diagnose-Instanz-ID ist daher immer zusammen mit einer Scope-Rolle (`prerender`, `circuit`, `api-request`, `unknown`) und einer Scope-/Circuit-Korrelation zu interpretieren. Unterschiedliche IDs über die Prerender-/Circuit-Grenze sind normal. Gleiche IDs über mehrere unabhängige Browser-Requests oder Circuits wären bei einem scoped Service dagegen verdächtig.

### 2.2 Nicht-sensitive Diagnoseereignisse statt HTML-Sichtung konkreter Keys

Der serverseitige Persistent State ist data-protection-geschützt/opaque. Der Handoff-Nachweis erfolgt deshalb **nicht** durch direkte HTML-Sichtung konkreter Keys oder Werte. Browserseitige Merkmale sind nur komplementär.

Geplant ist eine kleine strukturierte Debug-Instrumentierung mit stabilen Event-Namen/Scopes, die in der E2E-Fixture ausgewertet werden kann. Sie protokolliert niemals Tokens, Handoff-Keys, Cookie-Werte, Authorization-Header oder Benutzer-IDs.

Beispielhafte Ereignisse und erlaubte Felder:

| Ereignis | Nicht-sensitive Felder |
|---|---|
| `AuthHandoff.PrerenderRequest` | Pfadklasse (ohne Query), PathBase vorhanden/aktiv, effektives Scheme, Host-Klasse/Loopback ja/nein, Auth-Cookie vorhanden ja/nein, Bearer-Principal authentifiziert ja/nein, `Response.HasStarted`, Trace-/Test-Korrelation |
| `AuthHandoff.TokenAccess` | gewählter Pfad (`http-cookie`, `cache`, `registry-adopt`, `none`), Cache vorhanden ja/nein, abgelaufen ja/nein, Cookie vorhanden ja/nein, Scope-Rolle, Provider-Diagnose-ID |
| `AuthHandoff.PersistedStatePersist` | Getter aufgerufen ja/nein, Cache vorhanden ja/nein, Handoff-Wert nicht-null ja/nein, Scope-Rolle, Provider-Diagnose-ID, Persistierungskontext |
| `AuthHandoff.PersistedStateRestore` | Setter aufgerufen ja/nein, Wert vorhanden ja/nein, Auflösung erfolgreich ja/nein, unbekannter/abgelaufener/bereits konsumierter Schlüssel als Kategorie, Tokenvalidierung erfolgreich ja/nein, Cache danach gefüllt ja/nein, Scope-Rolle, Provider-Diagnose-ID |
| `AuthHandoff.CircuitStore` | Store/Take/Registry-Operationen jeweils als Erfolgsboolean und Kategorie; keine Keys und keine Tokens |
| `AuthHandoff.InternalApiRequest` | interner Marker vorhanden ja/nein, Korrelations-ID, Zielpfadklasse, Token vorhanden ja/nein beim ausgehenden Request, Antwortstatus, Provider-Diagnose-ID/Circuit-Korrelation |

Browser-/Netzwerkmerkmale ergänzen diese serverseitigen Ereignisse nur:

- erfolgte ein echter Dokumentenreload;
- enthielt der Browser-Request das Cookie (nur vorhanden ja/nein, niemals Wert);
- existiert im geladenen Dokument ein geschützter Persistent-State-Block bzw. das erwartete Persisted-State-Merkmal (ohne Schlüssel-/Wertinterpretation);
- treten Enhanced-Nav-Fetches oder Dokumentenrequests auf.

### 2.3 Reproduktions- und Beweis-Harness vor dem Fix

Vor dem Produktivfix wird der vorhandene E2E-Pfad so erweitert, dass er den Fehler nicht mehr überdeckt:

1. **Echter UI-Login:** ausschließlich `LoginThroughUiAsync` bzw. dessen Submit-Pfad verwenden, nicht `LoginAsync` mit anschließendem explizitem `GotoAsync("/")`.
2. **Eindeutige Navigationsklassifikation:** Vor dem Submit Listener registrieren und nach dem Login auswerten:
   - `page.FrameNavigated`/Document-Requests samt Zielpfadklasse;
   - ein neuer Dokumentenrequest bzw. ein Reload-Ereignis des Hauptframes;
   - `performance.getEntriesByType('navigation')` bzw. vergleichbare Dokumentidentität vor/nach dem Submit;
   - Enhanced-Nav-/Fetch-Requests als Gegenprobe;
   - keine alleinige Verwendung von `NetworkIdle` als Orakel.
3. **Cookie-Weitergabe:** Beim Post-Login-Dokumentenrequest browserseitig und serverseitig nur das Vorhandensein des `FinanceManager.Auth`-Cookies festhalten, niemals dessen Wert.
4. **Persisted-State-Nachweis:** Browserseitig höchstens Existenz/Struktur des geschützten Persistent-State-Blocks prüfen. Der fachliche Nachweis „Getter wurde mit nicht-leerem Cache im richtigen Prerender-Scope ausgeführt" und „Setter wurde im richtigen Circuit-Scope erfolgreich restauriert" erfolgt über die serverseitigen Diagnoseereignisse aus Abschnitt 2.2.
5. **Backend-Wirkung im UI:** Vor dem UI-Login für denselben Benutzer einen eindeutigen, deterministischen Home-KPI-Datensatz anlegen (z. B. Titel `E2E Backend KPI <guid>` über direkte API-/DB-Seed-Hilfe). Nach dem echten UI-Login muss dieser KPI auf dem Dashboard sichtbar werden. Er kann nur erscheinen, wenn der serverseitige interne `Api`-Client `GET /api/home-kpis` erfolgreich mit Bearer-Token aufgerufen hat.
6. **KPI-Cache kontrollieren:** Vor Teststart den browserseitigen LocalStorage bzw. den konkreten KPI-Cache-Schlüssel der isolierten Browser-Session leeren oder die Cache-Logik im E2E kontrolliert deaktivieren, damit kein alter zwischengespeicherter KPI die Sichtbarkeit verzögert oder verfälscht.
7. **Interne-401-Überwachung:** Serverseitige Diagnoseereignisse werden ab einem eindeutigen Testmarker ausgewertet (siehe Abschnitt 2.4).
8. **Endzustand:** URL ist nicht `/login`; der Login wird nicht erneut angezeigt; keine neue Login-Redirect-Schleife entsteht.

Dieser Harness ist zugleich der spätere Akzeptanztest. Er muss vor dem Fix nach Möglichkeit **rot** sein; falls er im aktuellen lokalen Standardsetup unerwartet grün ist, ist das ebenfalls ein diagnostisches Ergebnis und führt zur Variantenmatrix statt zu einem blinden Fix.

### 2.4 Konkrete interne-401-Korrelation

„401 an `/api/*`" allein ist nicht eindeutig, weil browserdirekte Cookie-Requests und serverseitige interne Bearer-Requests dieselben Endpunkte erreichen können. Die Korrelation wird daher vor Implementierung wie folgt festgelegt:

**Primärer Mechanismus:** Der interne serverseitige `Api`-Client setzt an genau einer Stelle — im `AuthenticatedHttpClientHandler` unmittelbar vor `base.SendAsync` — einen nicht-sensitiven diagnostischen Request-Header, z. B.:

- `X-FinanceManager-Internal-Api: 1` als konstantes Klassifikationsmerkmal;
- `X-FinanceManager-Internal-Correlation: <zufällige-guid-pro-request>` als nicht-sensitive Korrelation.

Der Header enthält weder Token noch Benutzer-, Circuit- oder Handoff-Geheimnisse. Er wird ausschließlich für Diagnose/Test-Attribution verwendet und niemals für Authentifizierung, Autorisierung, Rate-Limit-Umgehung oder Vertrauensentscheidungen. In Produktion darf er bestehen bleiben, ohne Sicherheitsbedeutung zu erlangen; alternativ kann das konstante Merkmal nur in E2E aktiviert werden, wenn der Implementierungsbefund das favorisiert.

Serverseitig wertet die Request-/Diagnose-Telemetry denselben eingehenden Request aus und protokolliert nur:

- interner Marker vorhanden ja/nein;
- Korrelations-GUID, falls vorhanden;
- Methode, normalisierten Pfad ohne Query, Status, Scheme/LocalPort als Komplement, TraceId/Testkorrelation.

**Komplementäre Merkmale, aber nicht alleinige Orakel:** In der bestehenden `PlaywrightWebAppFixture` läuft der Browser gegen HTTPS, während der interne Client über `Api__BaseAddress` den HTTP-Port nutzt. Scheme/LocalPort und ein diagnostischer User-Agent dürfen zusätzlich protokolliert werden, bleiben aber nur Heuristiken. Sie ersetzen den expliziten Marker nicht, weil Produktions- und Proxy-Topologien diese Port-/Scheme-Trennung nicht garantieren.

**Test-Barriere:**

1. Unit-Test: `AuthenticatedHttpClientHandler` setzt den diagnostischen Marker am ausgehenden internen Request, ohne Authorization- oder Tokeninhalte in andere Header zu kopieren.
2. Unit-/Integrationstest der Request-Telemetry: Requests mit Marker werden als `internal-api` klassifiziert; browserdirekte Requests ohne Marker werden es nicht.
3. E2E: Vor dem UI-Login wird ein Log-Offset oder ein eindeutiger Test-Sequenzmarker geschrieben. Nur Ereignisse danach zählen.
4. E2E-Assertion: Interne `401` für `/api/notifications`, `/api/user/settings/profile`, `/api/home-kpis` und `/api/background-tasks/active` sind Fehler, wenn sie den internen Marker tragen.
5. Browserdirekte Cookie-Requests über `BrowserApiHelper`, Login-/öffentliche Requests und erwartete unauthentifizierte Antworten ohne internen Marker werden nicht als interne Fehler gewertet.
6. Ein externer Request könnte den nicht-sensitiven Header theoretisch nachbauen; das ist für die kontrollierte Testumgebung irrelevant und sicherheitsneutral, weil der Header keine Rechte verleiht. Die Assertions dürfen ihn deshalb nicht mit Authentizität verwechseln.

### 2.5 Produktionsnahe Proxy-Variante vor dem Fix

Vor dem Produktivfix wird eine vierte, produktionsnähere Topology in den Diagnosepfad aufgenommen. Ziel ist nicht die Behebung des Forwarded-Headers-Nebenbefunds, sondern die verbindliche Ursachenprüfung der geforderten Vergleichsmatrix.

Varianten:

1. **Direktes Root-Hosting:** bestehende `PlaywrightWebAppFixture` ohne PathBase.
2. **Direktes PathBase-Hosting:** bestehende/erweiterte `PathBaseWebAppFixture` mit `PathBase=/finance`.
3. **Proxy + Root:** Browser → reverse-proxy-ähnlicher Test-Forwarder → App; Forwarder setzt `X-Forwarded-Proto` und `X-Forwarded-For`, App läuft ohne `PathBase`.
4. **Proxy + PathBase `/finance`:** Browser → Forwarder unter `/finance` → App mit `PathBase=/finance`; Forwarder setzt `X-Forwarded-Proto` und `X-Forwarded-For` realistisch.
5. **Optional Negativkontrolle:** Proxy sendet Forwarded-Header, die App ist bewusst so konfiguriert, dass sie sie nicht übernimmt. Diese Variante dient nur der Attribution des Nebenbefunds und ist kein zusätzlicher Fix-Auftrag.

Implementierbarkeit des Proxy-Harness:

- Bevorzugt wird ein minimaler YARP-basierter Forwarder im E2E-Testprojekt, weil er HTTP-Weiterleitung und WebSockets realistisch abbilden kann. Er ist Testinfrastruktur, kein Produktivcode.
- Falls ein externes Werkzeug bereits projektkonform vorhanden ist (z. B. eine vorhandene Caddy-/nginx-Fixture), kann dieses stattdessen verwendet werden. Entscheidend ist nicht das Werkzeug, sondern die reale Trennung von Browser/Proxy/App, Weitergabe von Scheme/Host/Pfad/Cookies und funktionierender Blazor-WebSocket-/Circuit-Kommunikation.
- Der Forwarder muss `X-Forwarded-Proto` und `X-Forwarded-For` setzen, den Host wie im Produktionsfall weiterreichen oder bewusst umschreiben und bei der `/finance`-Variante den öffentlichen Prefix gegen den internen PathBase-Pfad korrekt abbilden.
- Der Browser spricht mit dem Forwarder; der serverseitige interne `Api`-Client wird nach wie vor serverseitig beobachtet und durch den diagnostischen Marker identifiziert. Ob er intern direkt oder proxyartig zielt, wird je Variante dokumentiert.

Für jede Variante wird vor dem Fix aufgezeichnet:

- effektives `Request.Scheme` und `Request.IsHttps` beim Login und beim Post-Login-Dokumentenrequest;
- Host-Klasse bzw. Loopback/Extern-Klassifikation ohne sensitive Detailausgabe;
- `Request.PathBase` und normalisierter Pfad;
- Auth-Cookie beim Post-Login-Prerender-Request vorhanden ja/nein;
- Secure-Attribut der Login-Antwort gesetzt ja/nein;
- Reload-Klassifikation, serverseitige Handoff-Ereignisse, interne 401 gemäß Marker.

Das Ergebnis dieser Matrix ist Pflichtbestandteil der Ursachenentscheidung. Insbesondere muss dokumentiert werden, ob der Fehler topologieunabhängig auftritt, nur unter PathBase auftritt oder nur in der Proxy-Konstellation sichtbar wird.

### 2.6 Experimente und eindeutige Ursachenzuordnung

Die Experimente werden in dieser Reihenfolge ausgewertet, weil sie dem realen Handoff folgen:

| Experiment | Nachweis | Ursachenkategorie bei positivem Befund |
|---|---|---|
| E1: Post-Login-Navigation klassifizieren | kein echter `document`-Reload nach erfolgreichem Login | A — Reload/Navigation defekt |
| E2: Cookie beim Post-Login-Dokumentenrequest | Browser sendet oder Server sieht `FinanceManager.Auth` nicht; dabei Topologie/Scheme/PathBase berücksichtigen | B — Cookie-/Ziel-URL-/PathBase-/Proxy-Problem |
| E3: Cookie-Pfad im Provider | Cookie serverseitig vorhanden, aber `_cachedToken` bleibt im Prerender leer; besonders `Response.HasStarted == true` und Validierungs-/Refresh-Kategorie prüfen | C — Cookie wird nicht in den Provider-Cache übernommen |
| E4: Scope-interne Persistierung im Prerender | Prerender-Cache gefüllt, aber Getter wird nicht auf derselben Prerender-Instanz aufgerufen oder erzeugt keinen nicht-null Service-State | D — Persistierung/Renderer-Registrierung/Scope-Erfassung defekt |
| E5: Wiederherstellung im Circuit | Persistierung nachgewiesen, aber Setter wird im Circuit nicht aufgerufen oder der serialized Service-State erreicht den Circuit-Scope nicht | E — Wiederherstellung/Circuit-Start defekt |
| E6: Setter-Ergebnis | Setter läuft, aber Key ist unbekannt, bereits konsumiert, abgelaufen oder Tokenvalidierung schlägt fehl | F — Handoff-Lifecycle/Single-use/TTL/Validierung defekt |
| E7: Scope-interne Instanzkonsistenz | Im Prerender ist Cookie-/Cache-Instanz nicht die Persistierungsinstanz, oder im Circuit ist Restore-Instanz nicht die vom internen `HttpClient`/Handler verwendete Instanz | G — Scope-/DI-Verkettung innerhalb eines Scopes defekt |
| E8: ausgehender interner API-Request | Circuit-Provider hat Cache, aber `AuthenticatedHttpClientHandler` sendet ohne Bearer oder verschluckt eine Ausnahme | H — Handler-/Alias-Auflösung defekt |

Besonders konkret zu prüfen ist in E3 die latent verdächtige Bedingung `ctx != null && !ctx.Response.HasStarted` in `JwtCookieAuthTokenProvider.GetAccessTokenAsync`: Sie kann den Cookie-Pfad deaktivieren, wenn das Prerendering bzw. Framework-Timing die Antwort bereits gestartet hat. Genau solche Timing-/Lifecycle-Änderungen sind zwischen rc.3 und rc.6 plausibel. Der Test muss diese Bedingung explizit aufzeichnen, statt nur „Cookie vorhanden" gegen „kein Cache" zu vermuten.

**Wichtig:** E7 wertet unterschiedliche Instanzen über die Prerender-/Circuit-Grenze nicht mehr als Fehler. Diese Grenze impliziert zwingend unterschiedliche DI-Scopes. Fehlerhaft ist nur eine Inkonsistenz innerhalb desselben relevanten Scopes oder ein Restore im falschen Circuit-Scope.

### 2.7 Varianten- und Bisectionsmatrix

Die gleiche Harness-Version wird, soweit lokal ausführbar, in diesen Varianten laufen:

1. **Standard-E2E direkt/root** gemäß Abschnitt 2.5.
2. **Direktes PathBase-E2E `/finance`** gemäß Abschnitt 2.5; hierzu müssen `AuthGateway` und die Seed-/Assertion-Helfer prefixbewusst werden.
3. **Proxy root und Proxy `/finance`** gemäß Abschnitt 2.5.
4. **Produktionsnahe CSP:** falls erforderlich `CspProductionWebAppFixture`, um Script-/CSP-Einflüsse der rc.5/rc.6-Umbauten zu isolieren.
5. **Versionsbisection:** Dieselbe reproduzierende UI-Login-Probe gegen `v1.37.0-rc.3`, `v1.37.0-rc.4`, `v1.37.0-rc.5` und `v1.37.0-rc.6` in temporären Git-Worktrees. Erste Prüfstation ist rc.4, weil dort das ProgramExtensions-Refactoring landete. Falls die Harness-Änderungen nicht unverändert auf alte Tags passen, wird nur die minimale kompatible Testprobe kopiert.
6. **Vergleichbares Minimalergebnis je Tag:** Damit die Bisection nicht „grün/rot irgendwie" misst, muss jede Version mindestens liefern: echter UI-Login ausgeführt, Reload ja/nein, Cookie beim Post-Login-Request ja/nein, interner KPI sichtbar ja/nein, interne 401 nach Marker ja/nein. Fehlt ein Diagnoseereignis in einer alten Version, wird das explizit als „nicht messbar" statt als Erfolg/Fehler dokumentiert.
7. **Semantischer Diff:** parallel vollständiger Vergleich von rc.3-`ProgramExtensions.cs` gegen die Summe der neuen Module, mit Fokus auf Registrierungs-/Auflösungsreihenfolge von Razor Components, `CircuitAuthTokenStore`, `AddMemoryCache`, `JwtCookieAuthTokenProvider`, Authentication/Identity und internem `HttpClient`. Die Stichprobenidentität aus der Inventur gilt nicht als ausreichender Beweis.

Erst wenn mindestens eine Variante reproduzierbar fehlschlägt und die E1–E8-Beobachtungen eine Kategorie eindeutig belegen, wird der Produktivfix gewählt.

## 3. Fix-Entscheidungsmatrix

Der kleinste sichere Fix richtet sich nach der bewiesenen Kategorie. Es wird genau eine primäre Ursache behoben; keine vorsorgliche Kombination mehrerer Auth-Umbauten.

| Bewiesene Kategorie | Minimaler Fix | Verbotene/vermiedene Überkorrektur |
|---|---|---|
| A — kein vollständiger Reload | Post-Login-Ziel und Reload-Auslösung minimal korrigieren, z. B. leeres Ziel/PathBase-/returnUrl-Auflösung so konkretisieren, dass produktiv garantiert eine Dokumentennavigation erfolgt. Root-, PathBase- und Proxy-Variante testen. | Keine Token-Synchronisation in den alten Login-Circuit; keine Enhanced-Nav-Unterstützung als neues Zielverhalten |
| B — Cookie fehlt beim Reload | Zuerst Ziel-URL, PathBase, Cookie-Path/SameSite/Secure, Proxy-/Forwarded-Header-Einfluss und Browser-Weitergabe belegen; nur die nachgewiesene Attribut-/Navigationsursache korrigieren. Forwarded-Headers nur bei eindeutigem Root-Cause-Nachweis gemäß Scope-Ausnahme. | Keine generelle Forwarded-Headers-Umstellung „auf Verdacht"; keine Cookie-Isolation des internen Clients aufweichen |
| C — Cookie vorhanden, Cache leer | Cookie-Lesen/Validieren von der Fähigkeit, Refresh-Cookies zu schreiben, entkoppeln. Wenn `Response.HasStarted` der Blocker ist: Cookie auch bei bereits gestarteter Response lesen und cachen; ein erneuertes Cookie nur noch setzen, wenn die Response noch nicht gestartet ist. Alternativ den nachgewiesenen Scope-/Timing-Blocker minimal korrigieren. | Keine Registry-Umgehung ohne User-Bezug; keine Tokenverlängerung im Hintergrund |
| D — Persistierung/Scope-Erfassung fehlt | `RegisterPersistentService`/RenderMode-/Auflösungsweg anhand des verifizierten Framework-Verhaltens korrigieren, sodass derselbe authentifizierte Prerender-Scope den Handoff-Zustand zuverlässig serialisiert. | Keine Ablage des JWT im HTML; keine neue parallele Tokenablage im Browser |
| E — Wiederherstellung im Circuit fehlt | Circuit-/Persistent-State-Wiederherstellung minimal reparieren; falls frameworkseitig nachgewiesen, denselben opaken Single-use-Store über einen kleinen expliziten Component-State-Handoff im bestehenden Prerender-/Circuit-Modell nutzen. | Keine langlaufenden Mehrfach-Handoff-Tokens; keine Auth-Neukonzeption |
| F — Key/Token-Lifecycle schlägt fehl | Nachgewiesene Race/Single-use-/TTL-/Invalidierungslücke klein schließen. Beispiel nur bei entsprechendem Beweis: ein ungültiger oder bereits konsumierter Restore darf einen bereits gültig gefüllten Circuit-Cache nicht nachträglich vernichten. | Keine großzügige TTL-Verlängerung als symptomatischer Fix; kein Mehrfach-Token ohne Nachweis |
| G — Scope-interne Instanz-/DI-Verkettung defekt | DI-/Scope-Verkettung so korrigieren, dass Persistierung im Prerender-Scope bzw. Wiederherstellung und interner `HttpClient` im Circuit-Scope jeweils dieselbe Provider-Instanz verwenden. | Keine singleton-basierte Tokenhaltung pro Circuit/User außerhalb des bestehenden `CircuitAuthTokenStore`-Modells |
| H — Handler löst falschen Provider auf oder verschluckt relevante Ausnahme | Handler-/Alias-Auflösung korrigieren; Tokenfehler zumindest diagnostisch sichtbar machen, ohne Requests und Tokens zu exponieren. | Keine dauerhafte Auslieferung sensitiver Fehlerdetails |

Die Reparatur muss in der Commit-/PR-Erklärung die bewiesene Kategorie, die ausgeschlossenen Alternativen und den konkreten Beobachtungsnachweis benennen.

## 4. Implementierungsschritte

### Schritt 1 — Framework-Verifikation, Diagnose und Regressionstest zuerst

1. .NET-10-Framework-Verifikation gemäß Abschnitt 2.1 durchführen und Ergebnis kurz im Feature-Verzeichnis dokumentieren.
2. Nicht-sensitive Auth-Handoff-Diagnose gemäß Abschnitt 2.2 ergänzen (Debug-Level, keine Geheimnisse).
3. Internen diagnostischen API-Marker und serverseitige Klassifikation gemäß Abschnitt 2.4 implementieren.
4. `PlaywrightWebAppFixture` so erweitern, dass relevante Logkategorien aktiviert und Logabschnitte seit einem Testzeitpunkt/Sequenzmarker ausgewertet werden können.
5. `AuthGateway` bzw. neue Helfer prefixbewusst machen, ohne bestehende Root-Tests zu brechen.
6. Testdaten-Helfer für einen eindeutigen Home-KPI ergänzen und KPI-Cache im Test kontrollieren.
7. Neuen E2E-Test in `FinanceManager.Tests.E2E/Tests/Auth/AuthenticationFlowPlaywrightTests.cs` oder einer eigenen Datei ergänzen, z. B. `LoginThroughUi_CompletesReload_AndDashboardLoadsBackendData`.
8. Navigationsklassifikation, serverseitige Handoff-Assertions, sichtbare KPI-Assertion und interne-401-Überwachung implementieren.
9. Test gegen aktuellen Stand ausführen und Ergebnis samt E1–E8-Logbefund dokumentieren.

### Schritt 2 — Proxy-/Topologievarianten und Ursachenbeweis

1. Reverse-proxy-ähnlichen E2E-Forwarder gemäß Abschnitt 2.5 aufbauen.
2. Test in direkter Root- und direkter PathBase-Variante ausführen.
3. Test in Proxy-Root- und Proxy-`/finance`-Variante ausführen; Forwarded-Header/Scheme/PathBase/Cookie-Präsenz protokollieren.
4. Bei Abweichung vom Produktionsbefund CSP-/SDK-/Lifecycle-Varianten prüfen.
5. Bei weiterhin fehlender lokaler Reproduktion die Tag-Bisection rc.3–rc.6 in temporären Worktrees ausführen.
6. Den vollständigen semantischen DI-/Pipeline-Diff rc.3 gegen aktuell dokumentieren, wenn die Bisection auf rc.4 oder das Refactoring zeigt.
7. Genau eine Ursachenkategorie aus der E1–E8-Matrix als bewiesen festhalten. Die Dokumentation muss enthalten: Beobachtung, warum sie die Kategorie beweist, welche Alternativen durch welche Beobachtung ausgeschlossen wurden und welche Topologie(n) betroffen sind.

### Schritt 3 — Minimalen Produktivfix

1. Nur die zur bewiesenen Kategorie passende Produktivänderung aus der Fix-Matrix umsetzen.
2. `UseCookies = false`, Single-use-Handoff und HTTPOnly-Cookie-Modell unverändert lassen.
3. Keine root-absoluten internen Links oder Fetch-Pfade einführen; die bestehende `base href`/PathBase-Konvention und `RazorRootAbsolutePathTests` beachten.
4. UI-Texte nur dann anfassen, wenn wirklich eine sichtbare Textänderung entsteht; dann resx de/en. Erwartet wird keine UI-Textänderung.
5. Falls Diagnosecode nicht dauerhaft benötigt wird, nach erfolgreicher Ursachenfixierung auf die kleinstmögliche, weiterhin nützliche Debug-Instrumentierung reduzieren; die Regressionstests dürfen aber nicht wieder blind werden. Der interne Diagnosemarker darf nur entfernt werden, wenn eine gleichwertig eindeutige interne-401-Attribution bestehen bleibt.

### Schritt 4 — Querschnittsprüfung

Vor Abschluss aktiv prüfen, nicht nur die geänderte Klasse:

- alle Registrierungen und Aliasse von `JwtCookieAuthTokenProvider`/`IAuthTokenProvider` in `HttpClientExtensions.cs` und `CoreServicesExtensions.cs`;
- den einzigen persistenten Service-Registrierungspfad `RegisterPersistentService<JwtCookieAuthTokenProvider>(InteractiveServer)` sowie etwaige künftige `RegisterPersistentService`-Verwendungen (`grep`/Quellensuche ohne neue Parallelmechanismen);
- `AuthenticatedHttpClientHandler`, scoped `HttpClient`, `IApiClient` und `FinanceManager.Shared/ApiClient.cs` als gemeinsame interne API-Kette;
- `AuthController`, `JwtRefreshMiddleware`, `AuthenticationRedirectMiddleware`, `App.razor`, `AuthRedirect.razor`, `Login.razor`, `Register.razor`, `auth.js` als Auth-/Navigationsfluss;
- alle `forceLoad: true`-Verwendungen, soweit sie Login/Logout/Auth-Redirect betreffen; keine unverbundenen Listen-/Detailseiten umbauen;
- alle komponentenweiten `IApiClient`-Nutzer nur stichprobenartig zur Bestätigung, dass sie dieselbe scoped Pipeline nutzen — es werden keine seitenindividuellen Tokenfixes eingebaut;
- E2E-Helfer `AuthGateway`, `BrowserApiHelper`, `PathBaseWebAppFixture`, `CspProductionWebAppFixture` und TestUser/Seed-Helfer;
- neuen Proxy-Harness und dessen Trennung von Browser-/Proxy-/App-Requests;
- technische Dokumentation `Docs/help/systemverwaltung-und-setup/ablauf-technisch.md`, falls die reparierte Verhaltensbeschreibung präzisiert werden muss.

### Schritt 5 — Dokumentation und Nachweis

1. Ursache und Fix im Issue-/PR-Text erklären.
2. Dokumentieren, dass der vollständige Reload/Prerender-Handoff der bereits bestehende Ist-Zielpfad ist und Enhanced Navigation weiterhin separat zu betrachten wäre — ohne eine neue Anwenderentscheidung zu behaupten.
3. Falls sich der dokumentierte Sollablauf ändert oder präzisiert wird, `Docs/help/systemverwaltung-und-setup/ablauf-technisch.md` minimal aktualisieren.
4. Release Notes nur dann ergänzen, wenn das Projekt für diesen Bugfix eine benutzersichtbare Reparatur erwartet; bei kleinem internen Fix den Vorgaben des Release-Prozesses folgen.
5. Keine neue Enum-Member, Datenbankfelder oder Backup-DTOs erwartet; falls überraschend doch ein persistiertes Feld entsteht, gelten die AGENT.md-Backupregeln zwingend.

## 5. Testplan

### 5.1 Unit-/Komponententests

Bestehende Suiten bleiben grün, insbesondere:

- `FinanceManager.Tests/Infrastructure/Auth/JwtCookieAuthTokenProviderTests_Circuit.cs`
- `FinanceManager.Tests/Infrastructure/Auth/JwtCookieAuthTokenProviderTests.cs`
- `JwtRenewalTimingTests`, `JwtRefreshServiceTests`
- `AuthenticationRedirectMiddlewareTests`
- `ApiClientAuthenticationRequiredExceptionTests`
- `RazorRootAbsolutePathTests` bei jeder Razor-/Navigationsänderung

Neue bzw. erweiterte Unit-Tests, mindestens:

- Framework-/DI-Probe oder gezielter Test zur scope-internen Instanzkonsistenz gemäß Abschnitt 2.1, soweit sinnvoll automatisierbar;
- interner diagnostischer API-Marker wird gesetzt und enthält keine sensitiven Daten;
- Request-Telemetry klassifiziert interne Marker korrekt und browserdirekte Requests nicht als interne Aufrufe;
- bei Kategorie C: Cookie kann bei vorhandenem `HttpContext` auch dann gelesen/gecached werden, wenn `Response.HasStarted == true`; ein Refresh-Cookie wird in dieser Situation nicht mehr geschrieben;
- bei Kategorie F: ungültige/konsumierte Restore-Keys zerstören keinen bereits gültigen Circuit-Cache;
- bei Kategorie A: returnUrl-/PathBase-Auflösung erzeugt das erwartete interne Ziel ohne root-absoluten Ausbruch;
- bei Kategorie G/H: Provider-Alias und Handler verwenden innerhalb desselben Circuit-Scopes dieselbe scoped Provider-Instanz; Tokenfehler werden diagnostisch sichtbar, ohne sensitive Daten zu enthalten.

### 5.2 Integrationstests

- Bestehende `FinanceManager.Tests.Integration/ApiClient/ApiClientAuthTests.cs` und Home-KPI-API-Tests müssen unverändert grün bleiben.
- Falls der Fix die Pipeline oder Cookieattribute berührt, gezielte Integrationstests für Login-Response-Cookie, Bearer-/Cookie-Fallback und auth-geschützte API-Endpunkte ergänzen bzw. erweitern.
- Integrationstests ersetzen nicht den echten Prerender-/Circuit-E2E-Test, weil sie den Blazor-Handoff strukturell nicht abbilden.

### 5.3 E2E-Tests

Verbindliche Szenarien:

1. **Direktes Root-Hosting:** echter UI-Login → echter Dokumentenreload → serverseitig nachgewiesener persistenter Handoff → eindeutiger Backend-KPI sichtbar → keine internen 401 der überwachten Endpunkte mit internem Marker → kein erneutes Login.
2. **Direktes PathBase `/finance`:** gleiches Szenario unter `PathBaseWebAppFixture`; insbesondere Login-Ziel, `_blazor`-Circuit, API-Basis und sichtbarer KPI bleiben innerhalb des Prefix.
3. **Proxy root:** gleiches Kernscenario hinter dem reverse-proxy-ähnlichen Forwarder; Forwarded-Proto/For werden gesetzt und ihre Verarbeitung dokumentiert.
4. **Proxy `/finance`:** gleiches Kernscenario hinter dem Forwarder mit öffentlichem Prefix `/finance` und App-`PathBase=/finance`.

Zusätzlich nach Bedarf der Diagnose:

- produktionsnahe CSP-Variante;
- optionale Forwarded-Headers-Negativkontrolle;
- returnUrl-Variante auf eine geschützte Seite, um den bestehenden Returnflow nicht zu brechen;
- bestehender Mobile-Login-Flow bleibt grün.

Der zentrale E2E-Test erkennt beide Fehlerbilder explizit:

- schlägt die Dokumentenreload-Assertion, liegt Kategorie A vor;
- ist der Reload nachgewiesen, aber serverseitige Persistenz-/Setter-/KPI-/401-Assertion schlägt, liegt ein Handoff-/Wiederherstellungsfehler vor.

### 5.4 Ausführungskommandos

Projektweite Microsoft.Testing-Platform-Syntax beachten:

```bash
dotnet build FinanceManager.sln
dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj -- --filter-not-trait "Category=OsInterface"
dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj
dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj -- --report-xunit-trx --report-xunit-trx-filename test-results-e2e-tests.trx
```

Für einzelne xUnit-v3-E2E-Tests MTP-kompatible Filter verwenden, z. B.:

```bash
dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj -- --filter-method "*LoginThroughUi_CompletesReload_AndDashboardLoadsBackendData*"
```

Bei PR-Checks Fail-fast überwachen (`gh pr checks <nr> --watch --fail-fast`) und bei Fehlern sofort die fehlgeschlagene Job-Logdatei diagnostizieren.

## 6. Reale End-to-End-Abnahme

Die Abnahme besteht nicht nur aus automatisierten Tests.

1. **Lokale reale Browserabnahme:** Anwendung normal starten, mit echtem Benutzer über das UI anmelden, vollständigen Reload beobachten, Dashboard mit dem vorher angelegten eindeutigen KPI sichtbar prüfen, anschließend mindestens eine weitere geschützte Seite öffnen.
2. **PathBase-Abnahme:** dieselbe Sequenz unter `/finance` ausführen und prüfen, dass Login, Circuit-Negotiation, Dashboard und Navigation im Prefix bleiben.
3. **Proxy-Abnahme:** denselben Fluss über den lokalen reverse-proxy-ähnlichen Forwarder unter Root und `/finance` prüfen; dabei Scheme/PathBase/Cookie-Präsenz und interne 401-Attribution kontrollieren.
4. **Produktions-/Staging-Abnahme:** In der Linux-/Caddy-Konfiguration nach Deployment oder auf einer produktionsnahen Staging-Umgebung echten UI-Login durchführen. Erfolgskriterien:
   - Dashboard zeigt echte Daten statt erneutem Login;
   - im Serverlog treten für die internen Dashboard-Endpunkte keine neuen internen `Bearer was not authenticated`/`Bearer was challenged`-401-Folgen auf;
   - keine Login-Redirect-Schleife;
   - Rate-Limit-Verhalten wird nicht verändert.
5. **Sichtprüfung:** Die bei E2E/Abnahme entstehenden Screenshots oder Browser-Traces werden auf tatsächlich sichtbaren KPI und nicht nur auf URL-Wechsel kontrolliert.

## 7. Risiken und Gegenmaßnahmen

| Risiko | Auswirkung | Gegenmaßnahme |
|---|---|---|
| Diagnose loggt versehentlich sensitive Daten | Token-/Session-Leak | nur boolesche Zustände, Kategorien und nicht-sensitive IDs; expliziter Review-Grep auf Token/Key/Cookie-Logging |
| Diagnostischer interner Header wird als Sicherheitsmerkmal missverstanden | falsches Vertrauen/Implementierungsfehler | explizit dokumentieren und testen: keine AuthN/AuthZ-/Rate-Limit-Bedeutung, nur Telemetrie |
| Lokale E2E-Umgebung reproduziert Produktionsfehler nicht | falscher oder überflüssiger Fix | Topologiematrix inkl. Proxy, Tag-Bisection, produktionsnahe CSP/PathBase, keine Produktivänderung vor Beleg |
| Proxy-Harness bildet WebSockets/Circuit nicht realistisch ab | falscher Proxy-Befund | YARP oder gleichwertigen echten Forwarder verwenden; Circuit-Aufbau als Bereitschaftskriterium prüfen |
| Logging verändert Timing | Heisenbug/verschwindender Fehler | Debug-Instrumentierung minimal halten; negatives Kontrollergebnis ohne zusätzliche Timingeingriffe dokumentieren |
| Test durch NetworkIdle flaky | instabile CI | auf konkrete DOM-/Backend-/Logbedingungen warten statt pauschal langer Timeouts |
| KPI-LocalStorage-Cache verdeckt echten Backend-Nachweis | falsch grüner Test | isolierte Browser-Session, Cache vor Test leeren/kontrolliert deaktivieren, eindeutigen KPI-Titel verwenden |
| PathBase-Helfer brechen bestehende Tests | Nebenregressionen | Root-, Prefix- und Proxy-Tests gemeinsam ausführen; keine root-absoluten Pfade einführen |
| Reparatur am Scope/Lifetime erzeugt benutzerübergreifende Tokennutzung | schwerer Sicherheitsfehler | keine Singleton-Circuit-Caches; Owner-/Subject-Bezug und `UseCookies=false` unverändert; Sicherheitsreview des Diffs |
| Frameworkverhalten patchversionabhängig | Fix nur lokal wirksam | SDK-/Runtime-Version des reproduzierenden Systems dokumentieren; Framework-Verifikation vorab; produktionsnahe Abnahme verpflichtend |
| 60-s-Handoff-TTL in langsamen Umgebungen | sporadischer Fehler | TTL nur nach evidenzbasiertem Lifecycle-Befund anpassen, nicht präventiv |
| Falsche Instanzinterpretation über Prerender/Circuit | unnötiger DI-Umbau | scope-interne Konsistenz als einziges Orakel; erwartete Scope-Grenzen im Testprotokoll dokumentieren |

## 8. Querschnittsliste der relevanten Verwendungsstellen

### Interner API-/Bearer-Pfad

- `FinanceManager.Web/Extensions/HttpClientExtensions.cs` — `AuthenticatedHttpClientHandler`, `JwtCookieAuthTokenProvider`, `IAuthTokenProvider`-Alias, `"Api"`-Client mit `UseCookies = false`, scoped `HttpClient`, scoped `IApiClient`.
- `FinanceManager.Web/Infrastructure/Auth/AuthenticatedHttpClientHandler.cs` — einzige Stelle, die Bearer an interne Requests hängt; geplante einzige Stelle für den internen Diagnosemarker.
- `FinanceManager.Web/Infrastructure/Auth/JwtCookieAuthTokenProvider.cs` — Cookiepfad, Circuit-Cache, Registry-Adoption, `PersistedTokenKey`.
- `FinanceManager.Web/Infrastructure/Auth/IAuthTokenProvider.cs` und `NoOpAuthTokenProvider.cs` — Schnittstellen-/Ersatzimplementierung.
- `FinanceManager.Web/Infrastructure/Auth/CircuitAuthTokenStore.cs` — Single-use-Handoff und benutzerbezogene Latest-Token-Registry.
- `FinanceManager.Shared/ApiClient.cs` — 401-Event/Ausnahmeübersetzung.
- Nahezu alle Blazor-Seiten/Shared-Komponenten injizieren `IApiClient`; sie nutzen bewusst dieselbe Pipeline und erhalten keine Einzelfixes.

### Prerender-/Circuit-Handoff und Authentifizierung

- `FinanceManager.Web/Extensions/CoreServicesExtensions.cs` — `RegisterPersistentService<JwtCookieAuthTokenProvider>(InteractiveServer)`, `CircuitAuthTokenStore`, `AddMemoryCache`.
- `FinanceManager.Web/Components/App.razor` — explizite Bearer-Authentifizierung im Prerender, dynamisches `base href`, Script-/Circuit-Bootstrapping.
- `FinanceManager.Web/Extensions/MiddlewarePipelineExtensions.cs` — UsePathBase, ForwardedHeaders, Auth-/Antiforgery-/JwtRefresh-/Redirect-Reihenfolge, Razor-Endpoint-Mapping.
- `FinanceManager.Web/Infrastructure/Auth/JwtRefreshMiddleware.cs` — PrimeCache/Registry bei authentifizierten HTTP-Requests und Keepalive-Rotation.
- `FinanceManager.Web/Infrastructure/Auth/AuthenticationRedirectMiddleware.cs` und `Components/AuthRedirect.razor` — sichtbare Symptomauslösung bei 401.

### Login-/Navigationspfad

- `FinanceManager.Web/Controllers/AuthController.cs` — Login/Register/Logout und Cookie-Setzung.
- `FinanceManager.Web/Components/Pages/Login.razor` — echter UI-Submit und bestehender Post-Login-`forceLoad`.
- `FinanceManager.Web/Components/Pages/Register.razor` — analoger Post-Register-Pfad.
- `FinanceManager.Web/wwwroot/auth.js` — browserseitiger Login/Logout/Authentikationsprobe.
- `AuthReturnUrl` und relevante forceLoad-Verwendungen in Auth-/Navigationskomponenten.

### Tests und Infrastruktur

- `FinanceManager.Tests.E2E/Helpers/AuthGateway.cs` — UI-Login vs. überdeckender Direct-Login.
- `FinanceManager.Tests.E2E/Infrastructure/PlaywrightWebAppFixture.cs`, `PathBaseWebAppFixture.cs`, `CspProductionWebAppFixture.cs` — vorhandene Variantenmatrix.
- Neuer reverse-proxy-ähnlicher Forwarder bzw. neue Fixture im E2E-Projekt — produktionsnahe Topology vor dem Fix.
- `FinanceManager.Tests.E2E/Tests/Auth/AuthenticationFlowPlaywrightTests.cs` und `Tests/Navigation/PathBaseSmokePlaywrightTests.cs` — bestehende Schutztests.
- `FinanceManager.Tests/Infrastructure/Auth/*` und `FinanceManager.Tests.Integration/ApiClient/*` — Unit-/Integrationsschutz.

## 9. Rollback- und Alternativstrategie

### Rollback

- Der Fix wird bewusst klein und auf eine Ursachenkategorie begrenzt gehalten; das primäre Rollback ist daher ein einfaches Revert des Bugfix-Commits.
- Diagnose-/Testinfrastruktur ist vom Produktivfix getrennt committbar bzw. getrennt revertbar. Falls produktive Debug-Instrumentierung unerwünschte Nebenwirkungen zeigt, kann sie entfernt werden, ohne den Auth-Fix selbst zurückzunehmen — sofern der Regressionstest danach nicht blind wird.
- `UseCookies=false` wird auch im Rollback nicht „probehalber" geändert; ein Rollback darf die bekannte Cookie-Isolation nicht schwächen.

### Alternative bei nachgewiesener Framework-/Persistent-State-Unzulänglichkeit

Wenn der Beweis ergibt, dass `RegisterPersistentService<T>` im verwendeten Framework-Patchlevel den servicebasierten State zuverlässig verliert oder im falschen Scope wiederherstellt, ist die begrenzte Alternative:

1. denselben opaken Single-use-Key weiterhin ausschließlich in `CircuitAuthTokenStore` halten;
2. die Schlüsselübergabe minimal über den etablierten `PersistentComponentState` einer geeigneten Prerender-/Root-Komponente vornehmen;
3. beim Circuit-Start denselben Auflösungs-/Validierungscode des bestehenden Providers verwenden;
4. danach den servicebasierten doppelten Handoff entfernen, damit keine zwei konkurrierenden Wiederherstellungspfade bestehen.

Diese Alternative ist keine Neukonzeption des Auth-Modells, sondern ein Austausch des Transportdetails für denselben serverseitigen Handoff. Sie wird nur gewählt, wenn E4/E5/E7 sie eindeutig belegt.

## 10. Offene Punkte und Entscheidungsstatus

**Für die Umsetzung dieses Bugfixes gibt es keine blockierende offene Scope-Entscheidung.** Der vollständige Reload/Prerender-Handoff wird nicht als neue vom Anwender bestätigte Produktentscheidung behandelt, sondern als bereits vorhandener Ist-Zielpfad des Codes, der wiederhergestellt werden soll.

Die tatsächliche Root Cause ist noch nicht bewiesen; das ist bewusst Gegenstand der ersten Implementierungsphase und kein offener Scope- oder Anwenderentscheidungspunkt. Die Ausnahmebedingung ist verbindlich geregelt: Falls Forwarded-Headers nachweislich direkte Root Cause des fehlenden Circuit-Tokens sind, wird nur die minimal notwendige Login-Ursache behoben; die eigenständige Reverse-Proxy-Härtung bleibt separat.

Langfristig offen, aber ausdrücklich außerhalb dieses Bugfixes:

1. ob Enhanced Navigation nach dem Login jemals zusätzlich als Produktverhalten unterstützt werden soll;
2. ob der `PersistedTokenKey`-Mechanismus dauerhaft die gewünschte Architektur bleibt oder in einem separaten Vorhaben neu konzipiert wird;
3. Ausprägung und Zeitplan der separaten Reverse-Proxy-/Forwarded-Headers-Härtung.

Diese drei Punkte sind keine unbestätigten Scope-Ausschlüsse im Sinne dieses Bugfixes, sondern bewusst getrennte Weiterentwicklungs-/Betriebsfragen. Sie dürfen den Nachweis und die Wiederherstellung des bestehenden Login-Handoffs nicht blockieren.
