# Plan-Check: Login seit 1.37.0-rc.6 defekt — Blazor-Circuit ohne Bearer-Token (Issue #680)

**Status: Plan lückenhaft**

Geprüft: `requirement.md`, `inventory.md`, alle Detaildokumente unter `inventory/` sowie `plan.md`. Zusätzlich wurde der tatsächliche `RegisterPersistentService`/`PersistentServicesRegistry`-Mechanismus gegen den ASP.NET-Core-`release/10.0`-Quellstand verifiziert (`PersistentServicesRegistry.cs`, `ComponentStatePersistenceManager.cs`, `PersistentComponentState.cs`, `ProtectedPrerenderComponentApplicationStore.cs`, `CircuitFactory.cs`/`CircuitHost.cs`). Stichproben im Repository: `JwtCookieAuthTokenProvider`, `HttpClientExtensions`, `HomeKpiGrid`, `AuthGateway`, `PlaywrightWebAppFixture`, `SessionExpiryWebAppFixture`.

## Kurzurteil

Der Plan ist in mehreren zentralen Punkten stark: Er verfolgt ausdrücklich Root-Cause-first, verhindert vorschnelle Auth-Umbauten, hält die Sicherheitsgrenzen (`UseCookies=false`, keine Tokens in Logs/Browser) weitgehend sauber ein, sieht echte UI-Logins, PathBase-Prüfung, Versionsbisection und eine reale End-to-End-Abnahme vor. Er ist aber **noch nicht umsetzungsreif**, weil vier prüfrelevante Lücken bestehen:

1. Die offene fachliche Entscheidung „vollständiger Reload zwingend vs. Enhanced Navigation unterstützen" wird ohne Nachweis einer Bestätigung und ohne ausreichende Framework-/Architekturbegründung als bereits entschieden behandelt.
2. Der tatsächliche .NET-Mechanismus `RegisterPersistentService` ist nicht korrekt verifiziert; mindestens eine Schlussfolgerung der E1–E8-Matrix ist technisch falsch, und die geplante HTML-Prüfung des Handoffs ist so nicht zuverlässig möglich.
3. Die ausdrücklich geforderte Reverse-Proxy-Vergleichsdiagnose fehlt als eigenständige Variante vor dem Fix.
4. Die interne-401-Erkennung ist konzeptionell richtig, aber ohne konkreten, nicht-sensitiven Korrelationsmechanismus nicht eindeutig testbar.

## Bewertung nach Prüfdimensionen

| Prüfdimension | Bewertung |
|---|---|
| Vollständigkeit gegen die Anforderung | Teilweise. Bisection, Browser-Reload-Klassifikation, Diagnosepunkte, PathBase und Abnahme sind grundsätzlich enthalten; Reverse-Proxy-Vergleich und belastbare `RegisterPersistentService`-Verifikation fehlen. |
| Root-Cause-first-Ansatz | Grundsätzlich stark. Kein Produktivfix vor Reproduktion und Kategoriezuordnung (`plan.md:38-107`). Die fehlerhafte Instanzlogik und die fehlende Proxy-Variante schwächen den Beweiswert aber deutlich. |
| Konkrete Nachweisbarkeit der Ursache | Teilweise. Die E1–E8-Matrix ist eine gute Struktur, muss aber an die tatsächliche Framework-Semantik angepasst werden; sonst drohen falsch positive oder falsch negative Ursachenbeweise. |
| Testbarkeit der Akzeptanzszenarien | Teilweise. Echter UI-Login und sichtbarer Backend-KPI sind gute Ansätze; Persisted-State-HTML-Prüfung und interne 401-Attribution sind noch nicht eindeutig implementierbar. |
| E2E-Abdeckung inkl. echter UI-Anmeldung | Grundsätzlich vorhanden (`plan.md:63-78`, `plan.md:200-216`). Der KPI-Nachweis ist fachlich plausibel, weil `HomeKpiGrid.LoadKpisAsync` über den scoped internen `IApiClient` läuft. Die 401-Überwachung benötigt eine präzisere Korrelation. |
| Prerender/PersistentState/forceLoad/Enhanced Navigation | forceLoad ist als Untersuchungsgegenstand enthalten. Die Persistent-State-Semantik wird jedoch nicht korrekt modelliert; die Enhanced-Navigation-Entscheidung ist unzureichend begründet. |
| Querschnittsabdeckung | Gut. `plan.md:154-165` und `plan.md:263-297` decken die relevanten Registrierungen, Auth-Flüsse, Testhelfer und Dokumentationsorte breit ab. |
| Sicherheitsgrenzen | Gut. `UseCookies=false`, keine Token in Logs/Browser/HTML und keine Validierungsänderungen sind klar begrenzt (`plan.md:17-22`, `plan.md:44-61`). |
| Scope-Ausschluss Reverse Proxy | Als Fix-Scope sauber abgegrenzt (`plan.md:24-28`), aber diagnostisch unzureichend umgesetzt. Der Ausschluss darf die geforderte Ursachenprüfung nicht entfernen. |
| Reale End-to-End-Abnahme | Gut. Lokale Browserabnahme, PathBase-Abnahme und produktionsnahe Linux-/Caddy-Abnahme sind explizit vorgesehen (`plan.md:237-248`). |

## Blockierende Befunde und konkrete Korrekturen

### 1. Die Reload-Entscheidung ist vorschnell als „bestätigt" deklariert

Die Anforderung führt die Frage ausdrücklich als offenen fachlichen Punkt: „Soll Enhanced Navigation nach dem Login unterstützt werden oder ist ein vollständiger Seitenreload zwingender Bestandteil des Login-Handoffs?" (`requirement.md:73-76`). Der Plan erklärt dagegen ohne Quelle, Entscheidungsdatum, Entscheider oder technische Begründung: „Entscheidung (bestätigt)" und legt den vollständigen Reload als einziges Zielverhalten fest (`plan.md:7-15`). Enhanced Navigation wird zudem als Nicht-Ziel ausgeschlossen (`plan.md:30-36`).

Das ist nicht nur eine fehlende Dokumentationszeile: Diese Entscheidung definiert das Testorakel und die Fix-Matrix. Aktuell würde ein Lauf, in dem `forceLoad` keine Dokumentennavigation erzeugt, automatisch als Kategorie-A-Fehler interpretiert, obwohl noch nicht verbindlich geklärt ist, ob das Produkt diesen Pfad überhaupt ausschließlich unterstützen will.

**Korrektur:**

- Entweder die tatsächliche fachliche Bestätigung mit Quelle/Entscheider/Datum ergänzen oder die Formulierung „bestätigt" entfernen und die Entscheidung als zu bestätigende Scope-Entscheidung markieren.
- Die Entscheidung technisch begründen: Im aktuellen Modell entsteht der Tokenübergang nur über eine neue Prerender-/Circuit-Grenze. Enhanced Navigation innerhalb desselben interaktiven Circuits erzeugt normalerweise keinen neuen Circuit-Scope und kann daher den unauthentifizierten Login-Circuit nicht allein durch denselben Handoff reparieren.
- Zusätzlich den .NET-10-Stand zu persistenten Zustandsaktualisierungen bei Enhanced Navigation prüfen und dokumentieren, warum er für diesen konkreten Login-Scope-Wechsel relevant oder irrelevant ist.
- Erst danach das E2E-Testorakel endgültig festlegen: harter Reload als Pflicht oder alternativ ein explizit unterstützter Same-Circuit-Handoff.

### 2. `RegisterPersistentService` wird nicht korrekt verifiziert; E7 enthält eine falsche Schlussfolgerung

Der Plan verlangt zwar allgemein, den Registrierungsweg zu prüfen (`plan.md:118`, `plan.md:158-160`, `plan.md:306-315`), legt aber keine verbindliche Framework-Verifikation gegen die eingesetzte .NET-10-Laufzeit fest. Stattdessen arbeitet die E1–E8-Matrix mit einer ungenauen Instanzannahme.

Der verifizierte `release/10.0`-Mechanismus ist:

- `PersistentServicesRegistry.RegisterForPersistence` löst jeden registrierten Service im jeweils aktuellen DI-Scope über den registrierten konkreten Typ auf und captured diese Instanz in Persistierungs- und Wiederherstellungs-Callbacks.
- `PersistentComponentState.RegisterOnRestoring` führt den Restore-Callback bei passender Restore-Context-Konstellation unmittelbar bei der Registrierung aus.
- `PersistInstanceState` serialisiert nur nicht-null Werte. Ist `PersistedTokenKey` beim Persistieren `null`, existiert schlicht kein Eintrag; der Setter wird später nicht mit `null` aufgerufen.
- Der serverseitige Prerender-Store ist `ProtectedPrerenderComponentApplicationStore`; der Inhalt ist data-protection-geschützt. Der Handoff-Key ist im HTML daher nicht als lesbarer Schlüssel/Wert-Eintrag strukturell identifizierbar.
- Prerender-HTTP-Scope und interaktiver Circuit sind notwendigerweise unterschiedliche DI-Scopes. Es ist daher **erwartetes Verhalten**, dass Getter und Setter auf unterschiedlichen Provider-Instanzen laufen.

Genau diese erwartete Instanzverschiedenheit wertet E7 aber als Beweis für „Scope-/DI-Instanzmismatch": „Getter/Setter laufen, aber auf unterschiedlichen Provider-Diagnose-Instanzen" (`plan.md:92`). Das ist technisch falsch und kann zu einem Fehlfix in Richtung unnötiger DI-Umstellung führen.

**Korrektur:**

- Vor der eigentlichen Fehlerdiagnose einen kurzen Framework-Verifikationsschritt einplanen: entweder minimaler isolierter Blazor-Host mit Dummy-Scoped-Service oder reproduzierbarer Instrumentierungs-Probe gegen die exakt eingesetzte Runtime. Zu verifizieren sind Auflösungszeitpunkt, Scope-Identität, RenderMode-Filterung, null-Verhalten, Initial/LastSnapshot/ValueUpdate-Semantik und geschützte HTML-Repräsentation.
- E7 korrigieren: Nicht „Getter-Instanz != Setter-Instanz" ist der Fehler. Relevant ist nur:
  - Prerender-Scope: dieselbe Provider-Instanz, die das Cookie gelesen hat, muss auch die Instanz sein, deren Getter beim Persistieren läuft.
  - Circuit-Scope: dieselbe Provider-Instanz, deren Setter den Handoff wiederherstellt, muss auch die Instanz sein, die der interne `HttpClient`/`AuthenticatedHttpClientHandler` verwendet.
- Die erwarteten Instanzgrenzen explizit dokumentieren, damit unterschiedliche IDs über die Prerender-/Circuit-Grenze nicht als Defekt gewertet werden.
- Die HTML-Assertion ersetzen oder einschränken: Allenfalls das Vorhandensein eines geschützten Persistent-State-Blocks kann browserseitig geprüft werden. Der Nachweis, dass konkret `PersistedTokenKey` erzeugt, serialisiert und wiederhergestellt wurde, muss über die nicht-sensitive serverseitige Diagnoseinstrumentierung erfolgen — nicht durch Lesen des Keys aus HTML.

### 3. Die geforderte Reverse-Proxy-Vergleichsdiagnose fehlt vor dem Fix

Die Anforderung verlangt explizit den Vergleich „mit/ohne Reverse Proxy sowie mit/ohne `PathBase=/finance`" (`requirement.md:57-64`) und nennt Cookie-/Reload-Details hinter dem Proxy als einzugrenzende Hypothese (`requirement.md:32-38`). Der Plan enthält zwar Root-, PathBase- und CSP-Varianten sowie eine Versionsbisection (`plan.md:97-107`), aber **keine Reverse-Proxy-Variante**. Die Linux-/Caddy-Abnahme kommt erst nach der Implementierung (`plan.md:237-248`) und kann daher die Root-Cause-Phase nicht mehr steuern.

Der Scope-Ausschluss in `plan.md:24-28` ist für die **Behebung** des Forwarded-Headers-Nebenbefunds nachvollziehbar. Er darf aber nicht bedeuten, dass die geforderte Diagnose gar nicht stattfindet. Gerade wenn Root- und PathBase-E2E lokal grün sind, bleibt ohne Proxy-Harness die produktionskritische Konstellation ungeprüft; die Bisection kann dann nicht zwischen „App-Regression" und „deploymentabhängiger Modifier" unterscheiden.

**Korrektur:**

- Vor dem Fix eine vierte Topology ergänzen: direktes Root-Hosting, direktes `PathBase=/finance`, Proxy mit TLS-Terminierung + `X-Forwarded-Proto`/`X-Forwarded-For` + `PathBase=/finance` sowie optional Proxy ohne korrekt verarbeitete Forwarded-Header als Negativkontrolle.
- Dafür ist kein vollständiger Produktionsproxy erforderlich; ein minimaler Caddy-/nginx-/YARP-/Test-Forwarder im E2E-Harness genügt, sofern Scheme-, Host-, PathBase- und Cookie-Weitergabe realistisch sind.
- In E2 explizit aufzeichnen: effektives `Request.Scheme`, `Request.IsHttps`, Host, PathBase, Cookie vorhanden ja/nein, Secure-Attribut der Login-Antwort ja/nein. Keine Cookie-Werte protokollieren.
- Das Ergebnis als Pflichtteil der Ursachenentscheidung dokumentieren, bevor eine Produktivänderung beginnt.

### 4. Interne 401-Erkennung ist noch nicht eindeutig testbar

Der Plan verlangt zutreffend, interne `/api/*`-401 serverseitig zu erkennen (`plan.md:73-76`), sagt aber nur, browserdirekte Aufrufe würden „durch die interne Client-Diagnose bzw. Korrelationsmerkmale" unterschieden. Das ist noch keine implementierbare Spezifikation. Die vorhandene Infrastruktur zeigt das Problem: `SessionExpiryWebAppFixture.ReadObservations` wertet aktuell nur `HTTP {method} {path} responded {status}` aus (`SessionExpiryWebAppFixture.cs:55-62`); `RequestLoggingMiddleware` protokolliert Methode, Pfad, Status, Dauer und TraceId, aber nicht, ob der Request vom serverseitigen internen Client oder direkt vom Browser kam (`RequestLoggingMiddleware.cs:56-65`).

Da browserdirekte API-Aufrufe mit Cookie und serverseitige interne Aufrufe mit Bearer bzw. im Fehlerfall ganz ohne Auth-Header gegen dieselben Endpunkte gehen, reicht „Status 401 am Endpunkt" nicht aus.

**Korrektur:**

- Vor Implementierung ein eindeutiges, nicht-sensitives Korrelationsdesign festlegen. Zulässige Optionen:
  - ein nicht-sensitiver interner Diagnose-Header oder interner Korrelationswert, der vom `AuthenticatedHttpClientHandler` erzeugt und serverseitig nur als boolean/UUID-Korrelation ausgewertet wird; oder
  - Ausnutzung der bestehenden E2E-Topologie: Browser läuft gegen HTTPS-Port, der interne Client gegen den HTTP-Port (`PlaywrightWebAppFixture.cs:356-361`), wenn Scheme/LocalPort im Request-Log ergänzt werden; oder
  - Traceparent-/Activity-Korrelation zwischen ausgehendem internen Request und eingehendem API-Request, sofern sie in der Fixture zuverlässig aktiviert ist.
- Zusätzlich einen eindeutigen Testmarker/Zeitraum definieren: Log-Offset oder Sequenzmarker vor dem Login und Auswertung nur danach. Die konkrete Mechanik sollte nicht der Implementierung überlassen bleiben.
- Assertions benennen: interne 401 der vier Dashboard-Endpunkte sind Fehler; browserdirekte Cookie-Requests und erwartete unauthentifizierte Login-/öffentliche Requests werden nicht als interne Fehler gewertet.

## Nicht blockierende, aber zu präzisierende Punkte

1. **Persisted-State-HTML-Nachweis:** Falls der geschützte Blob in der Testumgebung entschlüsselt werden soll, müsste die Fixture die Data-Protection-Keys kontrollieren. Das ist möglich, aber aufwendiger und fragiler als serverseitige boolesche Diagnoseereignisse. Der Plan sollte eine Variante verbindlich wählen.
2. **Navigationsklassifikation:** „Anzahl und Ziel von document-Navigationen" (`plan.md:68-72`) sollte konkretisiert werden: `framenavigated`/Document-Request, Reload-Event, Vergleich der Dokumentidentität bzw. `performance.getEntriesByType('navigation')` und Erkennung von Enhanced-Nav-Fetches. Sonst droht eine implementierungsabhängige, flaky Klassifikation.
3. **Versionsbisection:** Der Plan berücksichtigt bereits, dass die neue Harness nicht unverändert auf alte Tags passt (`plan.md:104`). Er sollte zusätzlich festlegen, welches minimale gemeinsames Diagnoseergebnis je Tag vergleichbar sein muss, damit die Bisection nicht nur „grün/rot irgendwie" misst.
4. **Diagnose-Instanz-ID:** Eine zufällige Provider-ID ist sinnvoll, muss aber scopebezogen interpretiert werden. Dieselbe ID über mehrere Requests wäre bei einem scoped Service gerade verdächtig; unterschiedliche IDs über Prerender/Circuit sind dagegen normal.
5. **KPI-Nachweis:** Der Ansatz ist stark, weil ein individueller `HomeKpiDto.Title` tatsächlich im UI gerendert wird und `HomeKpiGrid.LoadKpisAsync` über den internen `IApiClient` läuft. Der Plan sollte den LocalStorage-KPI-Cache explizit kontrollieren oder deaktivieren, damit ein zwischengespeicherter Stand die Sichtbarkeit nicht verzögert oder zusätzliche Ambiguität erzeugt.

## Was bereits gut abgedeckt ist

- Root-Cause-first mit Verbot eines symptomatischen Produktivfixes (`plan.md:38-40`, `plan.md:107`).
- Sicherheitsgrenzen: keine Cookie-Isolation-Aufweichung, keine Tokens oder Handoff-Keys in Logs, keine JWT-Validierungsänderung (`plan.md:17-22`, `plan.md:44-61`).
- Echte UI-Anmeldung statt des strukturell überdeckenden `LoginAsync`-Pfads (`plan.md:63-78`).
- Beide Fehlerbilder „kein Reload" und „Reload, aber Handoff scheitert" sind zumindest konzeptionell als unterscheidbare Testergebnisse vorgesehen (`plan.md:15`, `plan.md:213-216`).
- PathBase-Test und reale produktionsnahe Abnahme sind vorhanden (`plan.md:99-105`, `plan.md:237-248`).
- Querschnittsliste und Rollback-/Alternativstrategie sind überdurchschnittlich vollständig (`plan.md:154-165`, `plan.md:263-315`).

## Gesamturteil

Der Plan ist ein solider, sicherheitsbewusster Diagnoseplan, aber noch kein vollständig belastbarer Umsetzungsplan. Die vier blockierenden Punkte müssen korrigiert werden, insbesondere die unbelegte Reload-Festlegung, die falsche Instanzinterpretation des tatsächlichen `RegisterPersistentService`-Mechanismus, die fehlende Proxy-Diagnosevariante und die nicht eindeutig spezifizierte interne-401-Attribution. Erst danach ist sichergestellt, dass der geplante Beweis die tatsächliche Ursache eindeutig identifiziert und der E2E-Test das geforderte Verhalten wirklich misst.

Plan lückenhaft
