# Übersetzte Anforderung – Architektur- & Sicherheitsreview 2026-12

## Fachliche Zusammenfassung

Die FinanceManager-Codebase soll als reproduzierbare Momentaufnahme eines definierten Branches/Commits einem Architektur- und Sicherheitsreview unterzogen werden. Geprüft werden NuGet-Abhängigkeiten inklusive transitiver Pakete, Framework- und Plattformempfehlungen für .NET/ASP.NET Core/Blazor Server/EF Core, Authentifizierung und Autorisierung, Betriebsaspekte sowie stichprobenartig Wartbarkeit, Erweiterbarkeit und Testbarkeit. Ergebnis ist ein belastbarer Review-Bericht mit explizitem Bewertungsstichtag, geprüften Versionen, Quellenbelegen und einer priorisierten, umsetzbaren Empfehlungsliste als Grundlage für Folge-Issues. Größere Umbauten werden nicht umgesetzt; ob unkritische Quick Wins Teil desselben Pull Requests sein dürfen, ist noch offen.

## Fachlicher Scope

- **Verarbeitungseinheit:** Ein vollständiger Review-Durchlauf über eine eindeutig bezeichnete Codebase-Momentaufnahme des Task-Branches `task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview` bzw. des zum Bearbeitungszeitpunkt geprüften Commits. Zum Scope gehören die Produktivprojekte `FinanceManager.Application`, `FinanceManager.Domain`, `FinanceManager.Infrastructure`, `FinanceManager.Shared`, `FinanceManager.Web`, die Testprojekte, lokale/vendored Paketquellen unter `external/`, Paketquellen- und Versionskonfiguration sowie die sicherheitsrelevante Build-/CI-Automatisierung. Nicht zum Scope gehört die Durchsicht jeder einzelnen fachlichen Komponente.
- **Auslösende Ereignisse:** Das offene GitHub-Issue #635 `Architektur- & Sicherheitsreview – 2026-12` (manuell bzw. über den monatlichen Workflow erzeugt) und die aktuelle Lifecycle-Bearbeitung. Es handelt sich nicht um eine Laufzeitaktion eines Endanwenders und nicht um ein automatisch wiederkehrendes Verhalten der Anwendung.
- **Erwartete Wirkung:** Ein auffindbares Ergebnisartefakt als Dokument unter `Docs/` oder als Issue-Kommentar, das mindestens enthält:
  - Bewertungsstichtag inklusive Datum/Zeitpunkt der Recherche und geprüftem Commit/Branch,
  - Liste der geprüften direkten und relevanten transitiven Paketversionen,
  - CVE-/Schwachstellenbefunde mit Schweregrad, betroffener Version und Einordnung der tatsächlichen Nutzung im Projekt,
  - Versionskonsistenz- und Obsoleszenzfeststellungen, insbesondere zu den gemischten Microsoft-Versionslinien `10.0.x`/`11.0.x` sowie zu `Portable.BouncyCastle`, `PdfPig` und `itext`,
  - Bewertung von ASP.NET Core, Blazor Server, .NET 10, EF Core 10/SQLite, JWT/Identity, Logging/Telemetrie und Architekturmustern gegen aktuelle Microsoft- und Community-Empfehlungen,
  - priorisierte Handlungsempfehlungen mit Priorität (`kritisch`/`hoch`/`mittel`/`niedrig`), Begründung, betroffener Komponente oder Paket, grobem Umsetzungsaufwand, erwartetem Nutzen und Quelle/Beleg,
  - klare Trennung zwischen sofort sicherheitsrelevanten Maßnahmen und strategischer Modernisierung,
  - issue-taugliche Formulierungen, sodass einzelne Empfehlungen ohne Nachinterpretation in Folge-Issues überführt werden können.
  Bis zur Klärung des Ablageorts gilt als explizite Arbeitsannahme: ein Review-Dokument unter `Docs/` plus ein kurzer Issue-Kommentar mit Verweis; diese Annahme ersetzt keine Kundenentscheidung.
- **Umgang mit fehlenden Objekten:**
  - **Vorheriger Review-Bericht/Baseline:** In `Docs/` und im Issue-Verlauf suchen und wiederverwenden. Falls keine Baseline existiert, ist das im Bericht festzuhalten; Formulierungen wie „neu seit dem letzten Review“ dürfen dann nicht unbewiesen verwendet werden.
  - **Ergebnisdokument:** Falls Repo-Dokument gewählt wird, neu unter `Docs/` erzeugen; kein bestehendes Benutzerhandbuch-Thema überschreiben.
  - **Scan- und Recherche-Evidenz:** Während der Analyse erzeugen und im Bericht zitierfähig zusammenfassen. Umfangreiche Rohdaten nur dann einchecken, wenn sie für Nachvollziehbarkeit erforderlich sind; andernfalls Kommando, Stichtag und wesentliche Ergebnisse dokumentieren.
  - **Deployment-Kontext:** Fehlende Informationen zu Reverse Proxy, TLS-Terminierung und Produktiv-Updateprozess nicht ergänzen oder erfinden, sondern als Annahme bzw. Bewertungslücke mit Auswirkung auf die Risikoeinstufung dokumentieren.
  - **Folge-Issues:** Empfehlungen issue-reif formulieren, aber keine Folge-Issues automatisch anlegen, sofern nicht ausdrücklich angefordert.
- **Scope-Ausschlüsse:**
  - Keine vollständige Re-Architektur und kein vollständiger Code-Review aller Komponenten.
  - Keine Umsetzung größerer Umbauten, kein Major-Framework-Migrationsprojekt und keine produktive Verhaltensänderung im Rahmen des reinen Reviews.
  - Keine Paketupdates oder sonstigen Quick Wins, solange der offene Umfangspunkt nicht geklärt ist.
  - Keine automatische Erstellung von Folge-Issues.
  - Kein vollumfänglicher npm- oder GitHub-Actions-CVE-Scan; diese Ökosysteme werden nur insoweit betrachtet, wie sie für die vorhandene Dependency-/CI-Automatisierung oder sicherheitsrelevante Build-Kette relevant sind. Primärer Paketscope sind NuGet-Abhängigkeiten inklusive transitiver Pakete und vendored NuGet-Pakete.
  - Keine Bewertung produktiver Infrastruktur über das hinaus, was aus Repository-Konfiguration und dokumentierten Deployment-Hinweisen ableitbar ist.
  - Keine UI-, Ribbon-, Backup- oder Datenmodellerweiterung; die Projektvorgaben dazu werden nur relevant, falls nach Klärung doch Code-Quick-Wins umgesetzt werden.

## Betroffene Klassen und Komponenten

Voraussichtlich werden keine produktiven Klassen neu erstellt oder fachlich erweitert; die genannten Artefakte sind primär Prüfgegenstand. Änderungen entstehen zunächst nur am Review-Dokument. Bei freigegebenen Quick Wins können zusätzlich `*.csproj` und testspezifische Artefakte geändert werden.

- **Datenmodellklassen:** Keine neuen persistierten Felder oder Entitäten geplant. Zu prüfen sind sicherheitsrelevante Bestandsmodelle und Besitzbeziehungen, insbesondere `User` (`FinanceManager.Domain/Users`), `AppDbContext` (`FinanceManager.Infrastructure/AppDbContext.cs`) sowie stichprobenartig Entitäten mit `OwnerUserId` und deren Abfragepfade. Die Backup-Regeln aus `AGENT.md` bleiben unverändert und greifen nur, falls entgegen der Erwartung doch persistierte Felder geändert würden.
- **Logikklassen / Services:**
  - Authentifizierung/Passwort/JWT: `UserAuthService`, `JwtTokenService`, `JwtOptions`, `JwtOptionsValidator`, `JwtTokenValidationParametersFactory`, `Pbkdf2IdentityPasswordHasher`, `UserAdminService` unter `FinanceManager.Infrastructure/Auth/`.
  - Tokenfluss im Web: `JwtCookieAuthTokenProvider`, `JwtRefreshMiddleware`, `JwtRefreshService`, `CircuitAuthTokenStore`, `AuthenticatedHttpClientHandler` unter `FinanceManager.Web/Infrastructure/Auth/`.
  - Besitzerkontext: `ICurrentUserService` (`FinanceManager.Application/ICurrentUserService.cs`) und `CurrentUserService` (`FinanceManager.Web/Services/CurrentUserService.cs`) sowie stichprobenartig controller-/serviceseitige Owner-Filter.
  - Betrieb: `RequestLoggingMiddleware`, `FileLoggerOptions`, `FileLoggerProvider`, `SecurityHeadersPolicy`, `IpBlockMiddleware`, `IpBlockService`, `RateLimitPolicies` und die Service-Registrierung in `ProgramExtensions`.
  - Infrastruktur-Anmeldung: `ServiceCollectionExtensions` (`FinanceManager.Infrastructure/ServiceCollectionExtensions.cs`).
- **Interfaces:** `IUserAuthService`, `IJwtTokenService`, `IPasswordHashingService`, `ICurrentUserService`, sicherheitsrelevante Serviceinterfaces in Application/Infrastructure; keine neuen Interfaces für den Analysebericht vorgesehen.
- **Enums:** Keine neuen Enum-Mitglieder geplant. `EnumCoverageTests` ist nur relevant, falls freigegebene Quick Wins entgegen der Erwartung Enums ändern.
- **UI-Komponenten / Controller:** Keine UI-Umsetzung. Zu prüfen sind insbesondere `AuthController`, `AuthKeepaliveController`, sicherheitsrelevante Upload-/Backup-Controller sowie stichprobenartig API-Controller auf serverseitige Autorisierungs- und Owner-Prüfungen. Blazor-spezifische Tokenübergabe ist über `AuthRedirect.razor`, `App.razor` und `wwwroot/auth.js`/`financeManager.js` einzuordnen.
- **Tests:** Bestehende Testlandschaft einordnen: `FinanceManager.Tests` (Unit-/Komponententests), `FinanceManager.Tests.Integration` und `FinanceManager.Tests.E2E`. Für den reinen Bericht sind keine neuen Tests erforderlich; bei freigegebenen Quick Wins sind die jeweils betroffenen Unit-/Integrationstests und, falls E2E-Scope bestätigt wird, E2E-Regressionen zu berücksichtigen.
- **Build-, Paket- und Automatisierungsartefakte:** Alle `*.csproj`, `global.json`, `Directory.Build.props`, `NuGet.config`, `external/`, `.github/dependabot.yml`, `.github/actions/security-scan/action.yml`, `.github/workflows/security-scan.yml`, `.github/workflows/weekly-nuget-review.yml`, `.github/workflows/monthly-architecture-security-review.yml`, `pr-staging-ci.yml` und `staging-ci.yml`.
- **Dokumentationsartefakt:** Neuer Review-Bericht unter `Docs/` (bevorzugte Arbeitsannahme) oder alternativ Issue-Kommentar in #635.

## Implementierungsansatz

1. **Snapshot und Paketinventar:** Geprüften Branch/Commit und Bewertungsstichtag festhalten. `dotnet restore` sowie `dotnet list package --vulnerable --include-transitive` für `FinanceManager.sln` ausführen; ergänzend verfügbare Update-/Deprecated-Informationen der Pakete ermitteln. Direkte Referenzen aus allen `*.csproj` mit transitiven Befunden abgleichen und lokale Paketquellen aus `NuGet.config`/`external/` berücksichtigen.
2. **Versions- und Paket-Hygiene:** Versionskonsistenz der Microsoft-/System-Pakete prüfen (aktuell auffällig: `10.0.15` neben `11.0.0` u. a. bei `Microsoft.AspNetCore.Cryptography.KeyDerivation`, `Microsoft.Extensions.Caching.Memory`, `Microsoft.Extensions.Hosting.Abstractions`). `Portable.BouncyCastle`, `PdfPig`, `itext`, `itext.bouncy-castle-adapter`, Serilog-Pakete, JWT/IdentityModel-Pakete und vendored `msTools.*`-Pakete auf Aktualität, Pflegezustand, Ersatzprodukte und Breaking Changes prüfen.
3. **Vorhandene Automatisierung einordnen:** Die bereits vorhandenen Mechanismen nicht als fehlend empfehlen: `.github/dependabot.yml` enthält wöchentliche NuGet/npm/GitHub-Actions-Updates gegen `staging`; `.github/workflows/security-scan.yml` und die Composite Action `.github/actions/security-scan` führen CVE-Scans zeitgesteuert bzw. in CI aus; `monthly-architecture-security-review.yml` erzeugt wiederkehrende Review-Issues. Zu bewerten sind Lücken, Wirksamkeit, Fail-Verhalten, Gruppierung, Zielbranch und ob zusätzliche Automation (z. B. harte Gates oder Renovate) sinnvoll ist.
4. **Auth- und Autorisierungsreview:** Konfiguration und Laufzeitverhalten an den zentralen Stellen prüfen: JWT-Schlüssel/Validierung über `JwtOptionsValidator` und `JwtTokenValidationParametersFactory`, Token-Lebensdauer und Renewal über `JwtRefreshMiddleware`/`JwtRefreshService`, Cookie-/Bearer-Zusammenspiel in `ProgramExtensions`, Security-Stamp-/Rollenprüfung, Lockout und Passwort-Policy, PBKDF2-Parameter in `Pbkdf2IdentityPasswordHasher`, Registrierungs-Gate in `UserAuthService` sowie serverseitige Besitzprüfung über `OwnerUserId`-Pfad und `ICurrentUserService`. Besonders zu prüfen: keine verbindliche UserId aus Clientparametern, korrekte Invalidierung bei Passwort-/Rollenänderung, sichere Cookie-Optionen, CSRF-/Antiforgery-Reihenfolge und Refresh-Strategie.
5. **Framework-/Plattformvergleich:** Aktuelle Microsoft-Dokumentation, Release Notes, Breaking-Changes-Listen und Sicherheitsmeldungen für .NET 10, ASP.NET Core, Blazor Server, EF Core 10 und SQLite zum Bewertungsstichtag recherchieren. Die vorhandene Schichtung Application/Domain/Infrastructure/Web/Shared sowie konkrete Erweiterungspunkte (`ProgramExtensions`, `ServiceCollectionExtensions`, Hintergrundtasks, API-Controller) mit aktuellen Empfehlungen vergleichen. Keine Musterempfehlung ohne Bezug zu einem beobachteten Projektartefakt formulieren.
6. **Betrieb und Telemetrie:** Tatsächliche Logging-Konfiguration und Nutzung prüfen (u. a. `ProgramExtensions.ConfigureLogging`, `RequestLoggingMiddleware`, `FileLogging`, Serilog-Paketreferenzen, strukturierte Logeinträge). Offene Lücken zu OpenTelemetry/Metriken/Tracing nur als strategische Empfehlung formulieren und Aufwand/Nutzen getrennt bewerten.
7. **Qualitäts- und Testbarkeitsstichprobe:** Architekturabhängigkeiten, Service-Lebenszeiten, Hintergrundtask-Orchestrierung, testbare Seams und vorhandene Testpyramide stichprobenartig prüfen. Die Bewertung der E2E-Infrastruktur nur einbeziehen, wenn der offene Punkt geklärt ist; andernfalls explizit als ausgenommen kennzeichnen.
8. **Berichtserstellung:** Befunde nach „sofort sicherheitsrelevant“ und „strategische Modernisierung“ gruppieren. Jede Empfehlung erhält Priorität, Begründung, betroffene Komponente/Paketversion, groben Aufwand, Nutzen und Quelle/Beleg (CVE-ID, GitHub Advisory, Microsoft-Learn-Link, Release Notes oder Projekt-/Community-Quelle). Nicht belegte Vermutungen werden als solche gekennzeichnet oder entfallen.
9. **Quick-Wins-Behandlung:** Bis zur Klärung ausschließlich berichten. Falls Quick Wins freigegeben werden, sind sie klein und separat nachvollziehbar umzusetzen, mit `dotnet restore`, Build und betroffenen Tests; größere oder breaking-change-behaftete Updates bleiben Folge-Issues.

## Konfiguration

Für den reinen Analysebericht ist keine neue Laufzeit- oder Benutzerkonfiguration vorgesehen. Die Prüfung liest und bewertet bestehende Konfigurationsbereiche, insbesondere `Jwt`, `Identity`, `Auth`, `ReverseProxy`, `Kestrel`, `RateLimiting`, `DataProtection`, `FileLogging`, `Backups:Security`, `Attachments`, `MassImport` und `Mcp` in `FinanceManager.Web/appsettings*.json` sowie Umgebungs-/Deployment-spezifische Hinweise aus CI-CD- und Betriebsdokumentation. Eine dauerhafte Automatisierungskonfiguration ist nicht automatisch Teil der Umsetzung, weil Dependabot und Security-Scans bereits vorhanden sind; etwaige Änderungen daran sind nur dann zulässig, wenn der offene Automatisierungspunkt entsprechend entschieden wird.

## Offene Fragen

1. Soll das Ergebnis ausschließlich ein Analysebericht sein, oder dürfen unkritische Quick Wins (z. B. Paketupdates ohne Breaking Changes) direkt im selben Pull Request umgesetzt werden?
2. Gibt es ein verbindliches Aufwandsbudget oder einen maximalen Zeitrahmen für Review und Recherche?
3. Soll die vorhandene Automatisierung nur bewertet oder sollen Verbesserungen an Dependabot/Renovate/CI-Gates direkt umgesetzt werden?
4. Wie ist der Produktivbetrieb konkret aufgebaut (Reverse Proxy, TLS-Terminierung, Exposure im LAN/Internet, Update-Prozess, Windows-Service oder andere Hosting-Form)? Diese Angaben beeinflussen insbesondere Transport-Sicherheit, Forwarded Headers, Cookie-Sicherheit und Update-Risiken.
5. Soll die Testbarkeitsbewertung nur Unit-/Integrationstests oder auch die Playwright-/E2E-Infrastruktur umfassen?
6. Existiert ein früherer Architektur-/Sicherheitsreview oder eine andere Baseline, ab der „neue“ Risiken und Empfehlungen abgegrenzt werden sollen?
7. Soll das Ergebnis verbindlich als Dokument unter `Docs/` abgelegt werden, als Issue-Kommentar oder beides? Falls Dokument: gewünschter Ablageort/Dateiname und gewünschte Sprache/Struktur für künftige wiederkehrende Reviews.
