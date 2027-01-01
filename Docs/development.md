# Entwicklung

Diese Dokumentation ergänzt die [README](../README.md) um Details für Entwickler und Betreiber.

## Inhalt

- [Lokale Ausführung](#lokale-ausf%C3%BChrung)
- [Demodaten lokal testen](#demodaten-lokal-testen)
- [Konfiguration](#konfiguration)
- [Authentifizierung und Sitzungserhaltung](#authentifizierung-und-sitzungserhaltung)
- [Relevante Endpunkte](#relevante-endpunkte)
- [Datenbankmigrationen und Legacy-Recovery](#datenbankmigrationen-und-legacy-recovery)
- [Tests](#tests)
- [Git-Hooks und Codequalität](#git-hooks-und-codequalit%C3%A4t)

## Lokale Ausführung

### Voraussetzungen

- [.NET SDK 11.0](https://dotnet.microsoft.com) oder neuer innerhalb der .NET-11-Linie (mindestens `11.0.100`)

Die SDK-Auswahl ist über [`global.json`](../global.json) festgelegt: `11.0.100` ist die Untergrenze, `rollForward: latestFeature` erlaubt neuere Patches und Feature-Bänder innerhalb der .NET-11-Linie, und `allowPrerelease: false` schließt Vorabversionen aus. Ein installiertes SDK einer anderen Hauptversion wird dadurch im Repository nicht unbeabsichtigt ausgewählt. Die CI verwendet mit `11.0.x` dieselbe Updatepolitik; ohne ein installiertes .NET-11-SDK können `dotnet`-Befehle im Repository nicht ausgeführt werden.

Für release-nahe Aufgaben zusätzlich:

- [Node.js 26.x](https://nodejs.org/)

### Starten

```bash
dotnet restore
dotnet build FinanceManager.sln
dotnet run --project FinanceManager.Web
```

Entwicklungsprofile aus `FinanceManager.Web/Properties/launchSettings.json`:

- `http://localhost:5208`
- `https://localhost:7013`

Beim Start der Webanwendung werden in `Program.cs` und `ProgramExtensions.cs` unter anderem:

- Services und Logging registriert,
- EF-Core-Migrationen ausgeführt (`ApplyMigrationsAndSeed()`),
- gespeicherte Update-Einstellungen angewendet,
- Middleware, Authentifizierung und Routing konfiguriert.

## Datenbankmigrationen und Legacy-Recovery

Schemaänderungen werden ausschließlich als EF-Core-Migrationen per `dotnet ef migrations add <Name>` erzeugt. Der frühere Laufzeit-`SchemaPatcher` enthält keine schemaändernden SQL-Anweisungen mehr; er führt nur noch die dokumentierten Post-Migration-Tasks für den Backup-Dateiumzug und das Einreihen von Aggregate-Rebuilds aus.

Beim Anwendungsstart prüft `ApplyMigrationsAndSeed` SQLite-Datenbanken zusätzlich auf historische `EnsureCreated`-Bestände ohne verwertbare `__EFMigrationsHistory`. Solche Dateien werden nicht mehr einfach als Startfehler behandelt: Die vorhandene Datei wird unter einem `*.legacy-<zeitstempel>.db`-Namen erhalten, eine neue Datenbank wird vollständig per EF-Migrationen erzeugt und gemeinsame Tabellen/Spalten werden übernommen. Die detaillierte Upgrade-Matrix liegt im [historischen Projektartefakt](https://github.com/martin-stromberg/FinanceManager/blob/53dc9ab293a05850d6d91ad165e54b3280c59045/Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/upgrade-matrix.md).

## Demodaten lokal testen

Der Demodaten-Bestand lässt sich lokal ohne externe Dienste erzeugen:

1. `dotnet publish FinanceManager.Web -c Release` aus dem Repository-Root ausführen.
2. Die App aus dem Publish-Verzeichnis (`FinanceManager.Web/bin/Release/net11.0/publish/`) starten. Die benötigten Umgebungsvariablen stehen vollständig in [`scripts/screenshots/generate-screenshots.js`](../scripts/screenshots/generate-screenshots.js): freier Port für `ASPNETCORE_URLS` und `Api__BaseAddress`, frische SQLite-Datei über `ConnectionStrings__Default`, `BackgroundTasks__Enabled=true` sowie deaktivierte externe Worker (`Workers__SecurityPriceWorker__Enabled=false`, `Updates__HostedServicesEnabled=false`).
3. Auf `/register` den ersten Benutzer mit aktivierter Checkbox `Demodaten anlegen` registrieren; die Registrierung meldet den Browser nicht an, anschließend über `/login` einloggen.
4. Der Hintergrundtask `CreateDemoData` legt danach Stammdaten, Konten, Wertpapiere, Budgets und gebuchte Kontoauszüge für 24 Monate an (~1 Minute). Danach zeigen Startseite, Listen und Berichte den Demo-Datenbestand.

Für die automatisierte Screenshot-Erzeugung siehe [Docs/screenshot-generation.md](screenshot-generation.md).

## Konfiguration

Die wichtigsten Standardwerte stammen aus `FinanceManager.Web/appsettings.json`, `appsettings.Development.json` und `appsettings.Production.json`.

| Schlüssel | Standardwert | Bedeutung |
|---|---|---|
| `ConnectionStrings:Default` | Fallback auf `Data Source=financemanager.db` | Standarddatenbank für die Infrastruktur |
| `Jwt:Issuer` | `financemanager` | JWT-Issuer |
| `Jwt:Audience` | `financemanager` | JWT-Audience |
| `Jwt:LifetimeMinutes` | `30` | Gültigkeitsdauer der JWT-/Auth-Sitzung |
| `Jwt:MinimumRenewalWindowMinutes` | `5` | Positive Untergrenze des Erneuerungsfensters; effektiv gilt das Maximum aus Untergrenze und halber Tokenlaufzeit |
| `DataProtection:KeysPath` | leer | Optionaler persistenter Speicherort für Data-Protection-Keys |
| `Api:BaseAddress` | leer | Explizite Basisadresse des serverseitigen internen API-Clients (Betreiber-Override, siehe Hinweis zur internen Adressierung unten) sowie Fallback für `security.txt`-`Canonical` |
| `BackgroundTasks:Enabled` | `true` | Aktiviert den Background-Task-Runner |
| `Workers:SecurityPriceWorker:Enabled` | `true` | Aktiviert den Kurs-Worker |
| `Updates:Enabled` | `false` | Aktiviert die Update-Funktionen |
| `Updates:SourceType` | `Github` | Update-Quelle (`Github` oder `LocalFolder`) |
| `Updates:RepositoryOwner` | `martin-stromberg` | Eigentümer des Release-Repositories |
| `Updates:RepositoryName` | `FinanceManager` | Name des Release-Repositories |
| `Updates:ManifestAssetName` | `update.json` | Manifest-Datei für Updates |
| `Updates:WorkingDirectory` | `updates` | Arbeitsverzeichnis des Update-Systems |
| `Updates:HealthTimeoutSeconds` | `120` | Timeout für Health-basierte Update-Prüfungen |
| `Backups:Security:MaxUploadBytes` | `104857600` | Maximale Backup-Uploadgröße |
| `FileLogging:Enabled` | `false` in `appsettings.json`, `true` in `appsettings.Production.json` | Schaltet Dateilogging ein/aus |
| `Identity:Lockout:MaxFailedAccessAttempts` | `3` | Maximale Fehlversuche bis zum Lockout |
| `Identity:Password:RequiredLength` | `8` | Minimale Passwortlänge |
| `Auth:AllowSelfRegistration` | `false` | Öffnet die Selbstregistrierung für weitere Benutzer; Standard: nur der erste Benutzer registriert sich selbst |
| `MassImport:MaxRequestBytes` | `150000000` | Request-Body-Limit des Massenimport-Endpunkts (deckt die Base64-Inflation von `MaxTotalContentBytes` ab) |
| `MassImport:MaxFiles` | `50` | Maximale Dateianzahl pro Massenimport-Batch |
| `MassImport:MaxBytesPerFile` | `10485760` | Maximale Rohbytes pro Datei im Massenimport (10 MB) |
| `MassImport:MaxTotalContentBytes` | `104857600` | Maximale Summe aller Dateiinhalte pro Batch (100 MB) |
| `Attachments:MaxSizeBytes` | `10485760` | Upload-Größenlimit für Anhänge, Symbol- und Kursimport-Uploads (10 MB) |
| `RateLimiting:AuthSensitive:PermitLimit` | `20` | Zulässige Aufrufe je Zeitfenster für die `auth-sensitive`-Endpunkte (Registrierung, `users/exists`) |
| `RateLimiting:AuthSensitive:WindowSeconds` | `10` | Fenstergröße des Rate-Limits in Sekunden |
| `ReverseProxy:KnownProxies` | leer | Semikolongetrennte IPs vertrauenswürdiger Reverse-Proxies, deren Forwarded-Headers berücksichtigt werden |
| `ReverseProxy:KnownNetworks` | leer | Semikolongetrennte CIDR-Netze vertrauenswürdiger Proxies |
| `AllowedHosts` | `*` | Host-Header-Filterung; `*` lässt LAN-Zugriff per IP/Hostname zu — deployment-spezifisch einschränkbar |

### Wichtige Hinweise zur Produktionskonfiguration

- In produktionsnahen Umgebungen validiert `JwtOptionsValidator` die JWT-Konfiguration bereits beim Start.
- `Jwt:Key` darf dort nicht leer sein, kein Platzhalterwert sein und muss mindestens **32 UTF-8-Bytes** enthalten.
- Wenn `security.txt` keinen expliziten `Canonical`-Wert hat, erwartet der Fallback `Api:BaseAddress` eine gültige absolute URI.
- Für geschützte persistierte Secrets, z. B. AlphaVantage-Zugangsdaten, sollte `DataProtection:KeysPath` auf einen persistenten Speicher zeigen.
- Läuft die Anwendung hinter einem Reverse-Proxy, müssen dessen Adressen über `ReverseProxy:KnownProxies`/`ReverseProxy:KnownNetworks` eingetragen werden — sonst werden Forwarded-Headers ignoriert und Client-IP sowie Schema fallen auf die direkte Verbindung zurück. Direkter HTTP-Zugriff im LAN funktioniert ohne diese Konfiguration.
- **Interne Adressierung des serverseitigen API-Clients:** Ist `Api:BaseAddress` nicht konfiguriert und lauscht die Anwendung ausschließlich auf plain HTTP (typische Self-Host-Topologie hinter einem TLS-terminierenden Reverse-Proxy), zielen interne API-Aufrufe serverweit und request-unabhängig auf den eigenen HTTP-Listener (Loopback-Auflösung in `InternalApiBaseAddressResolver`). Die Listener-Erkennung nutzt zuerst explizite `Kestrel:Endpoints`-URLs — die Produktionskonfiguration definiert ihren Listener auf diesem Weg — und erst ohne solche Endpunkte die generische `urls`-Konfiguration über `IServerAddressesFeature`; das spiegelt Kestrels Vorrangregel für explizite Endpunkte. Das verhindert öffentliche Hairpin-Aufrufe über den Proxy, deren origin-übergreifende HTTP→HTTPS-Redirects den `Authorization`-Header verwerfen würden (verhaltensbedingt durch .NET-`HttpClient`-Redirect-Behandlung) — jeder interne Aufruf käme sonst ohne Bearer-Token an und scheiterte mit 401. Ein explizit konfiguriertes `Api:BaseAddress` hat weiterhin Vorrang. In HTTPS-only- oder gemischten HTTP+HTTPS-Topologien bleibt das bisherige request-abgeleitete Verhalten erhalten (der Resolver liefert dann `null`), weil `UseHttpsRedirection` dort den Loopback-Self-Call ebenfalls auf HTTPS umleiten könnte. Gemischte HTTP+HTTPS-Listener **hinter** einem TLS-terminierenden Proxy sind keine automatisch abgedeckte Topologie. **Empfohlen ist, den internen HTTPS-Listener bzw. konfigurierten HTTPS-Port zu entfernen und plain-HTTP-only hinter dem Proxy zu betreiben** — dann greift die Loopback-Ableitung wieder sicher. Ein plain-HTTP-Wert in `Api:BaseAddress` ist in der gemischten Topologie dagegen **keine** funktionierende Lösung, weil `UseHttpsRedirection` in Production aktiv ist, einen HTTPS-Port kennt und auch den explizit adressierten plain-HTTP-Self-Call auf HTTPS redirecten würde — .NET würde den `Authorization`-Header erneut strippen. Wo gemischte Listener bewusst betrieben werden (Betreiberfall/Architekturentscheidung, keine produktseitig garantierte Abhilfe), müsste eine deployment-spezifische explizite Konfiguration eine HTTPS-Adresse ohne weiteren Redirect und mit für die Server-Zertifikatsvalidierung vertrauenswürdigem/passendem Zertifikat verwenden — typischerweise der öffentliche HTTPS-Endpunkt, sofern Hairpin/DNS/Zertifikat funktionieren; zusätzlich muss die Forwarded-Headers-Vertrauenskonfiguration (`ReverseProxy:KnownProxies`/`KnownNetworks`) korrekt sein, damit öffentlicher HTTPS-Verkehr nicht selbst falsch redirectet wird.
- `DetailedErrors` und die `E2E:*`-Testschalter werden nur noch unter `Development` ausgewertet und sind in produktiven Konfigurationen wirkungslos.

Typische Environment-Variablen sind beispielsweise:

- `ConnectionStrings__Default`
- `Jwt__Key`
- `Jwt__Issuer`
- `Jwt__Audience`
- `Jwt__LifetimeMinutes`
- `DataProtection__KeysPath`
- `Api__BaseAddress`
- `Auth__AllowSelfRegistration`
- `ReverseProxy__KnownProxies` / `ReverseProxy__KnownNetworks`

## Authentifizierung und Sitzungserhaltung

Die Anwendung verwendet JWT-basierte Authentifizierung mit Cookie-Transport:

- Login: `POST /api/auth/login`
- Registrierung: `POST /api/auth/register`
- Logout: `POST /api/auth/logout`
- Keepalive: `GET /api/auth/keepalive`

Wichtige Punkte aus dem aktuellen Code:

- Das Auth-Cookie heißt **`FinanceManager.Auth`**.
- Die konfigurierte Standardlaufzeit beträgt **30 Minuten** (`Jwt:LifetimeMinutes`).
- Beide Refreshpfade verwenden dasselbe Fenster: `max(Jwt:MinimumRenewalWindowMinutes, Jwt:LifetimeMinutes / 2.0)`, standardmäßig 15 Minuten bei einer Untergrenze von 5 Minuten.
- `JwtRefreshMiddleware` erneuert Tokens automatisch, sobald sie in ihr Renewal-Fenster kommen; erneuerte Tokens werden ausschließlich über das HttpOnly-Cookie und serverseitig an den Circuit weitergegeben (`CircuitAuthTokenStore`) — es werden keine Token in Response-Headern oder im gerenderten HTML ausgeliefert.
- `JwtRefreshService` validiert vor einem Refresh den Benutzerzustand, den `security_stamp` und die aktuelle Admin-Rolle erneut gegen die Datenbank.
- `MainLayout.razor` und `wwwroot/js/financeManager.js` triggern Keepalive-Aufrufe bei Navigation sowie bei Benutzerinteraktionen wie `pointerdown`, `keydown`, `focusin`, `input` und Quick-Edit-`blur`.
- Ein fehlgeschlagener Keepalive-Aufruf führt nicht selbst direkt zu einer Umleitung; die Umleitung auf geschützten Routen erfolgt über die reguläre Authentifizierungsprüfung.
- `POST /api/auth/register` akzeptiert standardmäßig nur den ersten Benutzer (`Auth:AllowSelfRegistration`); Registrierung und `GET /api/users/exists` unterliegen der Rate-Limit-Policy `auth-sensitive`.
- Zustandsändernde Requests, die über das Auth-Cookie authentifiziert sind, benötigen ein Antiforgery-Token (`RequestVerificationToken`-Header); Bearer-authentifizierte Aufrufe sind davon ausgenommen.

Damit ist die in den Feature-Unterlagen beschriebene Sitzungserhaltung für aktive Benutzer explizit im aktuellen Codepfad abgebildet.

## Relevante Endpunkte

Eine Auswahl konkreter, im Repository vorhandener Einstiegspunkte:

- `GET /health`
- `GET /api/health`
- `POST /api/auth/login`
- `POST /api/auth/register`
- `POST /api/auth/logout`
- `GET /api/auth/keepalive`
- `POST /api/statement-drafts/upload`
- `POST /api/statement-drafts/mass-import`
- `POST /api/statement-drafts/preliminary`
- `GET /api/portfolio/analysis-report`
- `GET /api/portfolio/kpi-configuration`
- `POST /api/portfolio/kpi-configuration`
- `GET /api/setup/update/status`
- `GET /api/setup/update/settings`
- `PUT /api/setup/update/settings`
- `GET /security.txt`
- `GET /.well-known/security.txt`
- `GET /.well-known/security.md`
- `GET /.well-known/security.html`

Die Controller liegen unter `FinanceManager.Web/Controllers/`.

## Standardsymbole (globaler Datenpool)

Der `StandardSymbolCatalog` (`FinanceManager.Shared`) ist ein eingebetteter, **benutzerübergreifender** Katalog statischer Symbol-Assets unter `FinanceManager.Web/wwwroot/icons/symbols/`. Jeder Eintrag besitzt eine fest kodierte `Guid`, die direkt als `SymbolAttachmentId` an Entitäten (z. B. Konten) gespeichert werden kann. `GET api/attachments/{id}/download` löst Katalog-GUIDs vor dem Attachment-Service auf die statische Datei auf — es entstehen keine Anhangs-Datensätze oder Dateikopien, und sämtliche Renderpfade funktionieren unverändert. Der Katalog ist damit der einzige definierte globale Datenpool der Anwendung (siehe AGENTS.md, „Benutzerbezug der Datensätze" — explizit gefordert und hier dokumentiert).

**Autorisierungsabgrenzung:** Die festen Katalog-GUIDs sind der einzige anonyme Sonderfall des Download-Endpunkts. Benutzerbezogene Attachments erfordern grundsätzlich einen authentifizierten Kontext und Ownership — siehe den folgenden Abschnitt.

## Autorisierung der Hilfe- und Attachment-Endpunkte

Die Autorisierung der Hilfe- und Attachment-Endpunkte ist explizit festgelegt (Issue #660). Drei verbindliche Sicherheitsentscheidungen gelten:

1. **`api/help` ist bewusst öffentlich.** Der `HelpController` trägt `[AllowAnonymous]` auf Klassenebene. Die öffentliche Abrufbarkeit ist eine bewusste Entscheidung, weil ausschließlich statische, integritätsgeprüfte (`help-assets.sha256`) und sanitisierte Hilfeinhalte ausgeliefert werden. Die bestehende Pfadnormalisierung, Manifest-/Integritätsprüfung und Sanitizing-Logik bleibt unverändert; fehlende oder manipulierte Inhalte werden weiterhin mit `404`/`400`/`500` behandelt.
2. **Es gibt keinen anonymen Token-Download mehr.** Der Endpunkt `POST api/attachments/{id}/download-token` sowie der anonyme Token-Validierungszweig in `GET api/attachments/{id}/download` sind vollständig entfernt. Bereits ausgestellte Download-Tokens verlieren mit der Auslieferung pauschal ihre Wirkung; es gibt weder eine Konfigurations- noch eine Übergangsoption. Ein veralteter `token`-Query-Wert wird nicht mehr ausgewertet.
3. **Katalog-GUIDs bleiben öffentlich.** `GET api/attachments/{id}/download` behält `[AllowAnonymous]` ausschließlich für die sechs festen `StandardSymbolCatalog`-GUIDs, deren Auflösung vor jeder Benutzerprüfung erfolgt. Es werden nur statische, nicht benutzerbezogene `wwwroot`-Assets ausgeliefert; eine Pfadfreigabe außerhalb des Katalogs findet nicht statt.

**Exakte Antwortcodes:**

| Fall | Antwort |
|------|---------|
| Hilfeinhalt vorhanden und vertrauenswürdig (anonym oder authentifiziert) | `200` |
| Katalog-GUID mit vorhandener Datei (anonym oder authentifiziert) | `200` |
| Katalog-GUID mit fehlender Datei | `404` |
| Owner lädt eigenes Attachment (authentifiziert) | `200` |
| Anonymer Zugriff auf Nicht-Katalog-GUID — unabhängig von der Existenz, auch mit Alt-`token` | `401` |
| Authentifizierter Fremdzugriff, fehlendes oder gelöschtes Attachment | `404` |
| `POST api/attachments/{id}/download-token` (anonym oder authentifiziert) | `404` (Route existiert nicht mehr) |

**Begründung der Verweigerungscodes:** `401` signalisiert anonymen Clients eindeutig die fehlende Authentifizierung, ohne zwischen existierenden und nicht existierenden Attachments zu unterscheiden. Nach erfolgreicher Authentifizierung verhindert ein einheitliches `404` ein Benutzer- oder Objekt-Oracle für Fremdzugriffe.

**Kontext aus dem Security-Review (Befund B-6 / Empfehlung S-6):** Der anonyme tokenbasierte Attachment-Download wurde als Schwachstelle eingestuft, weil Tokens weder widerrufbar noch an eine Sitzung gebunden waren und bei Passwortänderung, Security-Stamp-Wechsel oder Benutzerdeaktivierung weiterwirkten. Die empfohlene Behebung ist die vollständige Entfernung des Token-Pfads zugunsten des authentifizierten, Owner-gefilterten Downloads — genau diese Umsetzung ist hier dokumentiert. Der separate, authentifizierte MCP-Download-Ticket-Mechanismus (`McpDownloadTicketService`) ist davon ausdrücklich nicht betroffen.

**Akzeptierte Restrisiken:** Hilfeinhalte werden bewusst öffentlich exposiert; das Risiko bleibt gering, weil nur statische, integritätsgeprüfte und sanitisierte Inhalte ausgeliefert werden. Die sechs festen Katalog-GUIDs sind öffentlich bekannt; akzeptiert, weil ausschließlich statische, nicht benutzerbezogene Assets ohne Pfadfreigabe ausgeliefert werden. Beide Entscheidungen sind fest verdrahtet und nicht über `appsettings` oder Benutzereinstellungen konfigurierbar.

## Tests

Die Session-Ablauftests laufen mit echtem Formularlogin und unveränderter Uhr standardmäßig mit **3 Minuten** Tokenlaufzeit. Nur ihr isolierter Webhost setzt `Jwt:MinimumRenewalWindowMinutes=1`; dadurch beträgt das effektive Fenster 1,5 Minuten. Der unveränderte Browser-Throttle von 60 Sekunden lässt innerhalb dieses Fensters eine Erneuerung zu. Navigation, Idle und beide Quick-Edit-Fälle überschreiten weiterhin das ursprüngliche `exp` samt zehn Sekunden ClockSkew. Die vier Pflichtfälle benötigen zusammen ungefähr 14 Minuten statt über 40 Minuten; weitere Tests und Hoststarts kommen hinzu.

`E2E_SESSION_LIFETIME_MINUTES=30` wählt weiterhin den regulären 30-Minuten-Referenzlauf. Ab zehn Minuten Laufzeit verwendet die Fixture die produktive Untergrenze von fünf Minuten; bei drei bis neun Minuten beträgt sie eine Minute. Laufzeiten unter drei Minuten werden abgelehnt. Ohne explizite Konfiguration bleiben sämtliche produktiven JWT-Standardwerte unverändert.

Die Testprojekte in der Solution sind:

- `FinanceManager.Tests`
- `FinanceManager.Tests.Integration`
- `FinanceManager.Tests.E2E`

Frameworks laut Projektdateien:

- **xUnit v3**
- **FluentAssertions**
- **bUnit**
- **Microsoft.AspNetCore.Mvc.Testing**
- **Microsoft.Playwright**

Alle Tests der Solution starten:

```bash
dotnet test FinanceManager.sln
```

### Opt-in-Livetests gegen externe APIs

Die Suite ist absichtlich vollständig netzwerkunabhängig. Zusätzlich existieren opt-in
Smoke-Tests, die den realen Vertrag externer APIs prüfen (derzeit die Frankfurter-API für
Wechselkurse, `FinanceManager.Tests.Integration/ExternalApis/FrankfurterApiSmokeTests`).
Sie überspringen sich selbst, solange die Umgebungsvariable `FM_LIVE_EXTERNAL_API_TESTS`
nicht auf `1` gesetzt ist, und laufen in CI daher nie. Manueller Lauf (PowerShell):

```powershell
$env:FM_LIVE_EXTERNAL_API_TESTS = '1'
dotnet test FinanceManager.Tests.Integration -- --filter-class FinanceManager.Tests.Integration.ExternalApis.FrankfurterApiSmokeTests
```

Hintergrund: Gemockte Unit-Tests assertieren die URL-Konstruktion nur gegen eigene
Annahmen und können externe API-Drift nicht erkennen — die Livetests sind die manuell
auslösbare Sonde für genau diesen Fehlerfall (z. B. die Umstellung der Frankfurter-API
auf das Pfadpräfix `/v1`).

Die aktuellen Testdateien enthalten unter anderem Abdeckung für:

- Login, Registrierung, Logout
- JWT-Validierung und Refresh-Verhalten
- Keepalive bei aktiver Navigation und Interaktion
- Quick-Edit-Verhalten in Kontoauszugsentwürfen
- Summen, Filterung und Fehlerzustände der Bankübersicht

## Git-Hooks und Codequalität

Das Repository verwendet Git-Hooks aus dem Verzeichnis **`.githooks/`**. Aktivierung nach dem Klonen:

```cmd
.githooks\install-hooks.cmd
```

bzw. unter Linux/macOS:

```bash
./.githooks/install-hooks.sh
```

Die Skripte setzen `core.hooksPath` auf `.githooks`. Der **pre-commit**-Hook blockiert Commits auf `main`/`staging` und prüft Übersetzungskonsistenz, XML-Dokumentation, hartkodierte UI-Texte in Razor-Komponenten, unreferenzierte Komponenten, Stub-Implementierungen (`NotImplementedException`) und die Enum-Testabdeckung. Der **pre-push**-Hook führt die Stub-, Komponenten- und Enum-Prüfungen strikt für das gesamte Repository aus.
