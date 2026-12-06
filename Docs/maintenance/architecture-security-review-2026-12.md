# Architektur- & Sicherheitsreview 2026-12

## 1. Snapshot, Scope und Methode

| Merkmal | Wert |
|---|---|
| Bewertungsstichtag | 2026-12-06 |
| Geprüfter Branch | `task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview` |
| Geprüfter Commit | `527aaaf781d61a88420700bb7c82b80b93d5a912` (Commit-Zeit 2026-12-06 07:38:28 +0100, „Backmerge from main to staging (#647)") |
| Auslöser | GitHub-Issue #635 „Architektur- & Sicherheitsreview – 2026-12" (aus `monthly-architecture-security-review.yml` erzeugt) |
| Ergebnisumfang | Reiner Analysebericht; keine Produktcode-, Konfigurations- oder Workflow-Änderung |

**Methode:** Risikobasierter, zeitlich begrenzter Einzeldurchlauf ohne vollständige Code-Review-Tiefe. Grundlage ist die am selben Stichtag erstellte Bestandsaufnahme unter `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/` (Detailinventare `dependencies.md`, `auth.md`, `models.md`, `logic.md`, `interfaces.md`, `architektur.md`, `security-basics.md`, `betrieb.md`, `ci.md`, `tests.md` sowie Scan-Rohlogs unter `inventory/test-results/`). Diese Fakten wurden durch gezielte eigene Code-Nachprüfungen (JWT-Validierungsparameter, PBKDF2-Konstanten, Forwarded-Headers-Konfiguration, Serilog-Nutzung, Rate-Limiting am Login-Endpunkt, PdfPig-/itext-Verwendung, Lizenzlage) ergänzt. Vertieft wurde nur dort, wo die Bestandsaufnahme ein erkennbares Sicherheits- oder Wartbarkeitsrisiko nahelegte. Jeder Befund ist als **repo-belegt** (mit Dateipfad/Zeile oder Scan-Log), **deploymentabhängig** oder **nicht abschließend bewertbar** gekennzeichnet.

**Baseline:** In `Docs/` (inkl. `Docs/maintenance/`) und im Feature-Verzeichnis wurde kein früherer Architektur-/Sicherheitsreview-Bericht gefunden. Es liegt **keine Baseline** vor; dieser Bericht ist der erste seiner Art und kann künftig selbst als Baseline dienen. Aussagen der Form „neu seit dem letzten Review" werden daher nicht verwendet.

**Externe Recherche:** Paket-Update- und Verwundbarkeitsaussagen stützen sich auf die Scans vom 2026-12-06 (`nuget-vulnerable.log`, `nuget-outdated.log`, `nuget-deprecated.log`). Framework- und Best-Practice-Einordnungen (z. B. .NET-Supportlebenszyklen, OWASP-Empfehlungen) beruhen auf Hersteller-/Community-Dokumentation nach bestem Wissen zum Recherchezeitpunkt; die konkret zitierten Quellen sind in Abschnitt 9 genannt. Wo keine belastbare Quelle vorlag, ist das ausdrücklich vermerkt.

## 2. Geprüfte Paketversionen (Pflichtverzeichnis)

Quelle der Versionsfeststellung: direkte `PackageReference`-Einträge in den `*.csproj` des geprüften Commits, konsolidiert in `inventory/dependencies.md`; transitive Einordnung über `dotnet list package --vulnerable --include-transitive` (`inventory/test-results/nuget-vulnerable.log`). „vendored" = als `.nupkg` im Repository eingecheckt und über lokale Quellen in `NuGet.config` eingebunden.

### 2.1 Direkte Paketreferenzen der Produktivprojekte

| Paket | Geprüfte Version | Art | Projekte |
|---|---|---|---|
| `DocumentFormat.OpenXml` | 3.5.1 | direkt | Infrastructure |
| `itext` | 9.8.1.1 | direkt | Infrastructure |
| `itext.bouncy-castle-adapter` | 9.8.1.1 | direkt | Infrastructure, Tests, Web |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 10.0.15 | direkt | Web, Tests |
| `Microsoft.AspNetCore.Cryptography.KeyDerivation` | 11.0.0 | direkt | Application, Domain, Infrastructure, Tests, Web |
| `Microsoft.AspNetCore.Identity` | 2.3.14 | direkt | Infrastructure |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | 10.0.15 | direkt | Application, Domain, Infrastructure, Tests, Web |
| `Microsoft.AspNetCore.Mvc.Core` | 2.3.14 | direkt | Tests |
| `Microsoft.AspNetCore.Mvc.Testing` | 10.0.15 | direkt | Tests.Integration, Tests.E2E |
| `Microsoft.AspNetCore.WebUtilities` | 10.0.15 | direkt | Infrastructure, Tests* |
| `Microsoft.EntityFrameworkCore` | 10.0.15 | direkt | Application, Domain, Infrastructure, Tests, Web |
| `Microsoft.EntityFrameworkCore.Design` | 10.0.15 | direkt | Infrastructure, Web |
| `Microsoft.EntityFrameworkCore.InMemory` | 10.0.15 | direkt | Tests |
| `Microsoft.EntityFrameworkCore.Relational` | 10.0.15 | direkt | Web |
| `Microsoft.EntityFrameworkCore.Sqlite` | 10.0.15 | direkt | Infrastructure, Tests, Web |
| `Microsoft.Extensions.Caching.Memory` | 11.0.0 | direkt | Application, Domain, Infrastructure, Tests, Web |
| `Microsoft.Extensions.Hosting.Abstractions` | 11.0.0 | direkt | Application, Infrastructure, Tests, Web |
| `Microsoft.Extensions.Http` | 10.0.15 | direkt | Infrastructure, Tests, Web |
| `Microsoft.Extensions.Identity.Core` | 10.0.15 | direkt | Application, Domain, Infrastructure, Tests, Web |
| `Microsoft.IdentityModel.Tokens` | 8.23.0 | direkt | Infrastructure, Tests, Web |
| `PdfPig` | 0.1.16 | direkt | Infrastructure, Tests, Tests.Integration, Web |
| `Portable.BouncyCastle` | 1.9.0 | direkt | Infrastructure |
| `Serilog.AspNetCore` | 10.0.0 | direkt | Web |
| `Serilog.Enrichers.Environment` | 3.0.1 | direkt | Web |
| `Serilog.Enrichers.Process` | 3.0.0 | direkt | Web |
| `Serilog.Enrichers.Thread` | 4.0.0 | direkt | Web |
| `Serilog.Settings.Configuration` | 10.0.1 | direkt | Web |
| `Serilog.Sinks.Console` | 6.1.1 | direkt | Web, Tests |
| `System.IdentityModel.Tokens.Jwt` | 8.23.0 | direkt | Infrastructure, Tests, Web |
| `System.Security.Cryptography.Xml` | 10.0.15 | direkt | Infrastructure, Tests* |
| `AngleSharp` | 1.11.0 | direkt | Web, Tests |
| `Markdig` | 1.6.0 | direkt | Web |
| `msTools.Updater` | 0.11.0-rc.8 | **vendored** (`external/msTools.Updater/msTools.Updater.0.11.0-rc.8.nupkg`) | Web, Tests, Tests.Integration |
| `msTools.Web.Blazor` | 1.0.0 | **vendored** (`external/msTools.Web.Blazor/msTools.Web.Blazor.1.0.0.nupkg`) | Web, Tests |

### 2.2 Test-/Tooling-Pakete (nicht produktiv relevant)

`Microsoft.NET.Test.Sdk` 18.12.0, `Microsoft.Testing.Extensions.CodeCoverage` 18.12.0, `Microsoft.Playwright` 1.65.1, `xunit.v3` 4.0.3, `xunit.runner.visualstudio` 3.1.5, `bunit` 2.15.2, `Moq` 4.21.0, `FluentAssertions` 8.11.0. Das Hilfsprojekt `tools/FinanceManager.HelpSearchIndexGenerator` hat keine Paketreferenzen, nur eine `FrameworkReference` auf `Microsoft.AspNetCore.App`.

### 2.3 Relevante transitive Pakete

Der Transitive-Scan (`--include-transitive`) vom 2026-12-06 meldete für alle neun Projekte **keine anfälligen Pakete** (`inventory/test-results/nuget-vulnerable.log`). Eine vollständige transitive Versionsliste wurde nicht separat erzeugt; für die Bewertung relevante transitive Feststellungen:

- Die `10.0.15`-/`11.0.0`-Mischung zieht transitive `Microsoft.Extensions.*`-/`Microsoft.AspNetCore.*`-Abhängigkeiten beider Linien nach sich (siehe Befund A-2).
- `itext` zieht transitiv `itext.commons` und über den Adapter BouncyCastle-Krypto (`BouncyCastle.Cryptography`) nach; zusätzlich ist `Portable.BouncyCastle` direkt referenziert (Befund A-5).
- Serilog-Pakete ziehen `Serilog`-Kern und Sinks transitiv, werden aber im Produktivcode nicht verwendet (Befund A-6).

### 2.4 Scan-Ergebnisse im Überblick (Stichtag 2026-12-06)

| Scan | Ergebnis | Nachweis |
|---|---|---|
| `dotnet list package --vulnerable --include-transitive` | Keine anfälligen Pakete in allen 9 Projekten | `inventory/test-results/nuget-vulnerable.log` |
| `dotnet list package --outdated` | Microsoft-`10.0.15`-Pakete → 11.0.0 verfügbar; IdentityModel `8.23.0` → `8.25.0`; Serilog → `11.0.1`/`6.1.2`; xunit/Playwright Kleinupdates; `msTools.Updater` in keiner Quelle gefunden | `inventory/test-results/nuget-outdated.log` |
| `dotnet list package --deprecated` | Keine als veraltet markierten Pakete | `inventory/test-results/nuget-deprecated.log` |

**Grenzen des CVE-Scans:** `dotnet list package --vulnerable` nutzt die NuGet-Audit-Daten der konfigurierten Quellen (hier nuget.org plus zwei lokale Ordnerquellen). Die lokalen, vendored `msTools.*`-Pakete sind in keiner Advisories-Datenbank erfasst und damit faktisch ungeprüft. „Keine anfälligen Pakete" ist daher eine Aussage über bekannte, gemeldete CVEs in nuget.org — keine allgemeine Sicherheitsgarantie und keine Aussage über vendored Binaries, npm-Pakete oder GitHub Actions.

## 3. Befunde: Abhängigkeiten, Plattform und Lizenzen

### A-1 Keine bekannten CVEs in den referenzierten Versionen — aber Scan-Grenzen beachten (repo-belegt)

Der Scan meldet keine verwundbaren Pakete. Positiv hervorzuheben ist, dass die Microsoft-Hauptlinie mit `10.0.15` einen aktuellen Servicing-Stand der .NET-10-LTS-Linie abbildet. .NET 10 ist die im November 2025 veröffentlichte LTS-Version mit Support bis voraussichtlich November 2028 (Quelle: Microsoft .NET Support Lifecycle, s. Abschnitt 9); die Plattformwahl selbst ist damit zum Stichtag aktuell und tragfähig. Die Scan-Aussage hat jedoch die oben genannten Grenzen (vendored Pakete, npm, Actions ausgenommen).

### A-2 Gemischte Versionslinien `10.0.15` / `11.0.0` (repo-belegt)

Drei Pakete liegen auf `11.0.0`, während die übrige Microsoft-Familie auf `10.0.15` steht: `Microsoft.AspNetCore.Cryptography.KeyDerivation` (`FinanceManager.Infrastructure.csproj:28` u. a.), `Microsoft.Extensions.Caching.Memory` (`FinanceManager.Infrastructure.csproj:35` u. a.), `Microsoft.Extensions.Hosting.Abstractions` (`FinanceManager.Infrastructure.csproj:29` u. a.). Die Mischung ist lauffähig (net10.0-kompatibel), erzeugt aber inkonsistente transitive Auflösung und erschwert die Servicing-Betrachtung: Sicherheitsupdates der .NET-10-Linie erscheinen als `10.0.x`, während die `11.0.0`-Pakete einer anderen Release-Linie folgen. Zusätzlich meldet der Restore `NU1510` für `Microsoft.Extensions.Http` und `Microsoft.Extensions.Identity.Core` in `FinanceManager.Web` — diese Referenzen sind im Web-Projekt redundant, weil sie über die Framework-Referenz ohnehin bereitstehen (`nuget-restore.log`).

### A-3 `Microsoft.AspNetCore.Identity` / `Microsoft.AspNetCore.Mvc.Core` 2.3.14 (repo-belegt)

`Microsoft.AspNetCore.Identity` 2.3.14 (`FinanceManager.Infrastructure.csproj:24`) ist die eigenständige NuGet-Linie, in der `SignInManager`/`UserManager` auch für Klassenbibliotheken ohne ASP.NET-Core-Framework-Referenz verfügbar sind; die 2.3.x-Linie wird von Microsoft weiterhin mit Servicing-Releases versorgt (2.3.14 ist laut Outdated-Scan die neueste Version, nuget.org-Listing s. Abschnitt 9). Der Ansatz ist damit funktional legitim, aber architektonisch fragwürdig: Für eine rein auf `net10.0` zielende Solution ist die empfohlene Alternative eine `FrameworkReference` auf `Microsoft.AspNetCore.App` in `FinanceManager.Infrastructure` (Microsoft-Migrationsdokumentation, s. Abschnitt 9), womit die 2.x-Paketlinie entfiele. `Microsoft.AspNetCore.Mvc.Core` 2.3.14 ist nur im Testprojekt referenziert (`FinanceManager.Tests.csproj:38`) — dort ist die Notwendigkeit ebenfalls zu hinterfragen. Kein akutes Sicherheitsproblem, aber eine Obsoleszenz- und Konsistenzschuld.

### A-4 itext: AGPL-Lizenzkonflikt bei marginaler Nutzung (repo-belegt, Lizenzbewertung mit Quelle)

Das Repository steht unter MIT-Lizenz (`LICENSE`). `itext` 9.8.1.1 und `itext.bouncy-castle-adapter` 9.8.1.1 sind AGPLv3/kommerziell duallizenziert (Lizenzangabe auf nuget.org bzw. itextpdf.com, s. Abschnitt 9). Die tatsächliche Nutzung im Produktivcode ist marginal: Bei der Quellcodesuche fand sich ausschließlich die using-Direktive `using iText.StyledXmlParser.Jsoup.Nodes;` in `FinanceManager.Infrastructure/Setup/SetupImportService.cs:16` (bestätigt in `inventory/security-basics.md` und eigener Nachprüfung). Die Verbreitung einer MIT-lizenzierten Anwendung, die eine AGPL-Bibliothek gebündelt ausliefert, ist lizenzrechtlich konfliktbehaftet (Copyleft der AGPL greift bei Verbreitung des Gesamtwerks), sofern keine kommerzielle iText-Lizenz besteht. Die Kombination „hohes Lizenzrisiko bei nahezu null Nutzwert" macht dies zu einem der wichtigsten Befunde des Reviews.

### A-5 `Portable.BouncyCastle` ohne nachgewiesene Nutzung (repo-belegt)

`Portable.BouncyCastle` 1.9.0 ist in `FinanceManager.Infrastructure.csproj:32` referenziert; eine Quellcodesuche nach `Org.BouncyCastle`/`BouncyCastle` fand keine direkte Verwendung im Produktivcode (`inventory/dependencies.md`, `inventory/security-basics.md`). Vermutlich ist die Referenz ein Relikt aus der Zeit vor `itext.bouncy-castle-adapter`. Ungenutzte Krypto-Abhängigkeiten vergrößern die Angriffs- und Lieferkettenfläche ohne Nutzen.

### A-6 Serilog-Pakete referenziert, aber nicht verwendet (repo-belegt)

`FinanceManager.Web` referenziert sechs Serilog-Pakete (`FinanceManager.Web.csproj:76-81`). Die eigene Nachprüfung ergab: keine einzige `using Serilog`-Direktive und kein Serilog-Aufruf im Produktivcode von `FinanceManager.Web`/`Infrastructure`/`Application`; `ConfigureLogging` nutzt ausschließlich `Microsoft.Extensions.Logging` mit Konsole und dem eigenen `FileLoggerProvider` (`FinanceManager.Web/ProgramExtensions.cs:64-80`). Die Referenzen sind toter Ballast mit eigener Update-/Lieferkettenpflicht.

### A-7 Vendored `msTools.*`-Pakete: Lieferketten- und Aktualitätsrisiko (repo-belegt)

Zwei `.nupkg`-Dateien sind im Repository eingecheckt und über lokale Quellen eingebunden: `msTools.Web.Blazor.1.0.0.nupkg` und `msTools.Updater.0.11.0-rc.8.nupkg` (`NuGet.config:1-10`, `external/`). Feststellungen:

- `msTools.Updater` ist ein **Release Candidate** (`0.11.0-rc.8`) und steuert die Update-Funktion der Anwendung — eine besonders vertrauenswürdige Komponente, da Auto-Updater definitionsgemäß Code-Austausch zur Laufzeit durchführen.
- Der Outdated-Scan findet `msTools.Updater` in keiner Paketquelle (`nuget-outdated.log`) — es gibt keinen automatisierten Aktualisierungspfad; Dependabot schließt `msTools.*` zusätzlich ausdrücklich aus (`.github/dependabot.yml`).
- CVE-Scans erfassen vendored Pakete nicht; deren Inhalt ist für den Scan eine Blackbox.

Immerhin dokumentiert `Docs/maintenance/mstools-web-blazor-integration.md` die Integration zumindest für eines der Pakete, und produktiv ist `Updates.Enabled=false` (`appsettings.Production.json:36-48`), was die updaterbedingte Exposition reduziert.

### A-8 IdentityModel- und Serilog-Updates verfügbar (repo-belegt)

`Microsoft.IdentityModel.Tokens`/`System.IdentityModel.Tokens.Jwt` `8.23.0` → `8.25.0` und Serilog-Updates (`nuget-outdated.log`) liegen vor. Ohne CVE-Befund ist das reine Versionshygiene. Die JWT-Bibliothek ist sicherheitskritisch im engeren Sinne; zeitnahes Mitgehen der Patch-/Minor-Versionen ist hier besonders sinnvoll.

### A-9 npm/Release-Tooling nicht gescannt (repo-belegt)

`package.json` enthält semantic-release-Tooling als devDependencies (`package.json:1-19`). Der NuGet-zentrierte CVE-Scan erfasst diese nicht; ein vollumfänglicher npm-Scan war explizit nicht Scope dieses Reviews. Da das Tooling nur in der Release-CI läuft, ist die Exposition gering, aber nicht null (Supply Chain über CI-Secrets).

### A-10 FluentAssertions-8-Lizenzmodell (repo-belegt, Testscope)

Der E2E-Lauf gibt einen Lizenz-Hinweis aus: Fluent Assertions steht seit v8 unter der Xceed-Lizenz — kostenfrei nur für nicht-kommerzielle Nutzung (`inventory/test-results/e2e.log`, Xceed-Lizenzinformationen s. Abschnitt 9). Für ein MIT-lizenziertes, nicht-kommerzielles Open-Source-Projekt ist das voraussichtlich unproblematisch, sollte aber einmal geprüft und festgehalten werden (nur Testcode betroffen).

## 4. Befunde: Authentifizierung und Autorisierung

### Positive Feststellungen (repo-belegt)

Die Auth-Architektur ist überwiegend auf einem soliden Stand:

- **JWT-Validierung korrekt und vollständig:** `JwtTokenValidationParametersFactory.Create()` setzt `ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`, `ValidateIssuerSigningKey` allesamt auf `true` mit konkretem Issuer/Audience und `ClockSkew` von nur 10 Sekunden (`FinanceManager.Infrastructure/Auth/JwtTokenValidationParametersFactory.cs:35-45`). HMAC-SHA256 mit mindestens 32 Bytes Schlüsselmaterial, erzwungen durch `JwtOptionsValidator` in produktionsähnlichen Umgebungen inklusive Platzhalter-Erkennung (`JwtOptionsValidator.cs:31-77`).
- **Serverseitige Token-Invalidierung funktioniert:** Bei jeder Bearer-Validierung werden Benutzer und SecurityStamp gegen die Datenbank geprüft (`ProgramExtensions.cs:341-367`); bei Passwort-Reset, Rollenänderung und Deaktivierung rotiert der SecurityStamp (`UserAdminService.cs:214-277`, `300-312`, `405-411`). Tokens sind damit faktisch widerrufbar — über dem Stand typischer JWT-Implementierungen.
- **Kein Token im Browser-Speicher:** Auth-Cookie `HttpOnly`, `SameSite=Lax`; Tokenübergabe an Blazor-Circuits über kurzlebige Einmalcodes (`CircuitAuthTokenStore`); kein LocalStorage für Auth (`inventory/auth.md`).
- **Login-Härtung mehrschichtig:** Identity-Lockout (3 Fehlversuche/5 Minuten), generische Fehlermeldungen, IP-Zählung unbekannter Benutzernamen, IP-Blockierung (`UserAuthService.cs:253-291`).
- **Registrierungs-Gate:** Self-Registration standardmäßig deaktiviert (`appsettings.json:74-75`), Erstbenutzer-Logik serverseitig abgesichert (`UserAuthService.cs:110-125`).
- **MCP-PAT-Implementierung sauber:** Geheimnisse werden nur als PBKDF2-Hash gespeichert, Hint/Secret getrennt, serverseitige Status-/Ablauf-/Revocation-/IP-Prüfung bei jeder Anfrage, globale Kill-Switches (`McpAuthHandler.cs:56-99`, `McpSettings.cs`).
- **Owner-Modell durchgehend:** Fachdaten tragen `OwnerUserId` mit Pflichtfeldern und Indizes; Services beziehen die UserId aus dem Auth-Kontext (`ICurrentUserService`), nicht aus Clientparametern (`inventory/architektur.md`, `inventory/auth.md`). Die Stichprobe ergab keine Gegenbeispiele.
- **Forwarded-Headers sicherheitskorrekt konfiguriert:** Entgegen erster Lesart der Inventory ist die Implementierung gehärtet: `KnownProxies`/`KnownIPNetworks` werden ausdrücklich geleert und nur aus der Konfiguration befüllt; ohne Konfiguration werden Forwarded Headers **nicht** honoriert — ein sicherer Default gegen IP-Spoofing (`ProgramExtensions.cs:648-689`).

### B-1 PBKDF2-Iterationszahl unter aktueller OWASP-Empfehlung (repo-belegt, Quelle OWASP)

`Pbkdf2IdentityPasswordHasher` nutzt PBKDF2-HMACSHA256 mit **100.000 Iterationen** (`Pbkdf2IdentityPasswordHasher.cs:33-58`). Die OWASP Password Storage Cheat Sheet empfiehlt für PBKDF2-HMAC-SHA256 **600.000 Iterationen** (Stand der Empfehlung: GPU-basiertes Knacken mit aktueller Hardware; Quelle s. Abschnitt 9). Positiv: Die Iterationszahl ist im Hash-Format `pbkdf2|<iterations>|<salt>|<key>` gespeichert und die Verifikation liest sie pro Hash — eine Erhöhung ist damit ohne Migrationsschritt möglich (alte Hashes bleiben verifizierbar, neue Logins/Passwortänderungen schreiben stärkere Hashes). Das Risiko ist begrenzt auf das Offline-Knacken nach einem Datenbankverlust, aber die Behebung ist sehr günstig. Dieselbe Feststellung gilt abgeschwächt für MCP-Token-Hashes (`McpTokenHasher`, ebenfalls Standard 100.000) — dort handelt es sich jedoch um zufällige High-Entropy-Secrets, für die Brute-Force praktisch irrelevant ist; Anhebung trotzdem trivial.

### B-2 Transportsicherheit produktiv nicht repo-belegt sichergestellt (deploymentabhängig)

Produktiv bindet Kestrel an `http://*:5003` ohne TLS (`appsettings.Production.json:10-15`). Das Cookie-`Secure`-Flag wird aus `Request.IsHttps` abgeleitet (`AuthController.cs:70-82`) — bei Direktzugriff über HTTP wird das Auth-Cookie ohne `Secure`-Flag gesetzt und bei jedem folgenden HTTP-Request unverschlüsselt übertragen. HSTS ist zwar aktiv, hilft aber ohne TLS-Terminierung nicht. Ob im tatsächlichen Betrieb ein Reverse Proxy mit TLS-Terminierung vorgeschaltet ist, ist im Repository nicht belegt (**Bewertungslücke**). Bei betriebenem Reverse Proxy mit korrekten Forwarded-Headers (`ReverseProxy:KnownProxies`) ist die Konfiguration konsistent; bei direkter HTTP-Exposition liegt ein **kritisches** Risiko vor (Session-Diebstahl, Credential-Sniffing im LAN/WLAN). Ebenso ist `AllowedHosts: "*"` (`appsettings.Production.json:49-53`) bei direkter Exposition unzureichend (DNS-Rebinding-/Host-Header-Angriffe), hinter einem Proxy dagegen verbreitete Praxis.

### B-3 CSP erlaubt `'unsafe-inline'` für Scripts und Styles (repo-belegt)

`SecurityHeadersPolicy` setzt eine ansonsten gut aufgestellte CSP (`default-src 'self'`, `object-src 'none'`, `frame-ancestors 'self'`), erlaubt aber bei `script-src` und `style-src` `'unsafe-inline'` (`FinanceManager.Web/Services/SecurityHeadersPolicy.cs:8-14`). Damit entfällt der wirksamste CSP-Schutz gegen XSS-Ausführung. Der Kommentar begründet dies mit Blazor-Import-Map/Komponentenmarkup — ein bekanntes, reales Problem in Blazor-Server-Anwendungen; die Auflösung (Nonces/Hashes) ist mit Blazor Server zum Stichtag schwierig bis nicht vollständig erreichbar. Kein Notfall, aber eine bewusst eingegangene Schwächung, die dokumentiert und periodisch gegen Blazor-Entwicklungen neu bewertet werden sollte.

### B-4 CSRF-Schutz als reiner Header-Presence-Check (repo-belegt)

`CookieCsrfProtectionMiddleware` verlangt bei unsicheren Methoden ohne Bearer-Header lediglich das Vorhandensein des Headers `RequestVerificationToken` — ohne benutzergebundene Tokenvalidierung (`CookieCsrfProtectionMiddleware.cs:33-37`). Ein reiner Presence-Check verhindert klassische CSRF über einfache Formulare/Cross-Origin-Fetches ohne Custom Header zwar wirksam (Simple-Request-Restriktion), ist aber schwächer als das ASP.NET-Core-Antiforgery-Modell. In Kombination mit `SameSite=Lax` ist die reale Restexposition gering; eine Verstärkung ist vertretbar aufwendig.

### B-5 Login-Endpunkt ohne Rate-Limiting-Policy (repo-belegt)

Die Fixed-Window-Policy `auth-sensitive` (20 Requests/10 s) ist an Registrierung und Benutzerpasswort-Endpunkten aktiviert, nicht aber am Login-Endpunkt (`AuthController.cs:51` ohne Attribut vs. `AuthController.cs:97-99` mit `[EnableRateLimiting]`). Der Login ist durch Lockout (kontobezogen) und IP-Blockierung (bei unbekannten Benutzern/Lockouts) geschützt; Password-Spraying über viele bekannte Konten mit wenigen Versuchen je Konto und ohne Lockout-Auslösung wird jedoch nicht durch ein IP-Rate-Limit gebremst. Verteidigung in der Tiefe wäre hier günstig nachrüstbar.

### B-6 Sonderendpunkte (repo-belegt, Einordnung)

- `AttachmentsController.DownloadAsync` (`[AllowAnonymous]`): Anonyme Downloads erfordern ein downloadspezifisches, per Data Protection geschütztes Token mit Attachment-ID, Owner-ID und Ablauf (`AttachmentsController.cs:248-260`, `277-331`); der StandardSymbolCatalog ist dokumentiert global. Design ist stimmig; empfohlen wird eine dokumentierte Obergrenze/Prüfung der Token-Lebensdauer (nicht abschließend bewertet).
- `HelpController` trägt kein `[Authorize]` auf Controllerebene (`HelpController.cs:14`); da keine Fallback-Policy mit `RequireAuthenticatedUser` für alle Endpunkte konfiguriert ist, ist der Hilfeinhalt mutmaßlich anonym abrufbar. Hilfeinhalte sind statische Dokumentation mit Integritäts-/Sanitizing-Prüfungen — die Exposition ist gering, aber die **Entscheidung** „Hilfe öffentlich ja/nein" ist nicht dokumentiert und sollte bewusst getroffen werden.
- `HealthController`/`SecurityTxtController` anonym: fachlich korrekt und üblich.

## 5. Befunde: Betrieb und Security-Basics

### Positive Feststellungen (repo-belegt)

- **Upload-/Backup-Härtung ist vorbildlich:** Magic-Byte-basierte MIME-Erkennung statt Client-Angabe, SVG-Aktivinhalts-Prüfung, ZIP-Validierung mit Größen-/Eintrags-/Kompressionsratenlimits, Dateinamen-Whitelist, Pfadbereinigung über `Path.GetFileName`, benutzerbezogener Restore (`AttachmentContentPolicy.cs`, `BackupService.cs:99-105`, `372-501`, `SparkasseCamtFormat.cs:21-51`).
- **Keine produktiven Geheimnisse im Repository:** patternbasierter Scan fand nur Test-/Demopasswörter in Testcode (`inventory/security-basics.md`); `appsettings.Production.json` enthält keinen JWT-Key, der Platzhalter in Development wird vom Validator abgelehnt.
- **IP-Block-Middleware früh in der Pipeline**, Rate-Limiting vor Auth (`ProgramExtensions.cs:690-693`).

### C-1 Logging-Landschaft doppelt vorhanden, keine zentrale Telemetrie (repo-belegt)

Logging läuft über `Microsoft.Extensions.Logging` + eigenen `FileLoggerProvider` (rollierend, 10 × 10 MiB, `appsettings.Production.json:54-63`); die referenzierten Serilog-Pakete sind ungenutzt (A-6). Es gibt keine Metriken/Traces (OpenTelemetry). Für eine Heim-/Kleininstallation ist das angemessen; für den Betrieb mit mehreren Instanzen oder Supportfällen ist strukturierte, korrelierte Diagnose ein echter Mehrwert — rein strategisch.

### C-2 Update-Mechanismus (repo-belegt, teilweise deploymentabhängig)

`Updates.Enabled=false` produktiv, aber `HostedServicesEnabled=true` (`appsettings.Production.json:36-48`); der Updater stammt aus einem vendored RC-Paket (A-7). Der tatsächliche Update-Prozess im Produktivbetrieb ist nicht dokumentiert (Bewertungslücke). Falls der Auto-Updater je aktiviert wird, sind Integritätsprüfung (Signatur/Hash der Release-Assets) und Herkunftspinning sicherzustellen — zum Stichtag nicht bewertbar, da deaktiviert.

### C-3 `security.txt`/Well-known-Endpunkte vorhanden — positiv

Bewusst anonym erreichbar und konfigurierbar (`SecurityTxtSettings`); entspricht den Empfehlungen für Betreiber.

## 6. Befunde: Architektur, Wartbarkeit, Testbarkeit

### Positive Feststellungen (repo-belegt)

- Saubere Schichtrichtung `Shared` → `Domain` → `Application` → `Infrastructure`/`Web` ohne Zyklen (`inventory/architektur.md`).
- Breite Testpyramide: 3156/3156 reguläre Tests und 203/203 Integrationstests bestanden am Stichtag, darunter zahlreiche sicherheitsnahe Tests (JWT, PBKDF2, CSRF, Security-Header, Rate-Limiting, Backup/Restore) (`inventory/tests.md`).
- Guard-Tests für projektspezifische Regressionen (z. B. `RazorRootAbsolutePathTests`).

### D-1 EF-Migrationen plus `SchemaPatcher`: doppelte Schema-Wahrheit (repo-belegt)

Beim Start laufen `db.Database.Migrate()` **und** anschließend `SchemaPatcher.RunPostMigrationPatches` mit `ALTER TABLE`-Anweisungen für `AspNetUsers` u. a. (`ProgramExtensions.cs:849-860`, `SchemaPatcher.cs:14-35`, `182-191`). Das Migrationsverzeichnis umfasst 183 Dateien. Das Nebeneinander erzeugt wiederholte, erwartbar scheiternde `ALTER TABLE`-Versuche (im Integrationslog nachweisbar, `inventory/tests.md`) und erschwert die Schema-Nachvollziehbarkeit. Kein Sicherheits-, aber ein zunehmendes Wartbarkeitsrisiko.

### D-2 E2E-Suite: instabil/zu langsam zum Stichtag (repo-belegt, eingeschränkt)

Der E2E-Lauf war nach über 20 Minuten nicht abgeschlossen; ein Test schlug mit `TimeoutException` fehl (`AccountsOverviewStatisticsPlaywrightTests.cs:424`, `inventory/test-results/e2e.log`). Das ist eine zum Aufnahmezeitpunkt beobachtete Instabilität/Ausführungslücke — keine endgültige Testgesamtaussage. Für die CI bedeutet das: Das E2E-Gate ist potenziell flaky bzw. teuer; Stabilität und Laufzeit der Suite sind ein Wartbarkeitsthema.

### D-3 Zentrale Erweiterungspunkte sehr groß (repo-belegt)

`ProgramExtensions.cs` bündelt nahezu die gesamte Start-/DI-/Middleware-Orchestrierung (über 900 Zeilen, u. a. Auth-, MCP-, Pipeline- und Migrationlogik). Funktional korrekt, aber ein Änderungs-Hotspot mit erhöhtem Regressionrisiko — relevant, weil dort auch sicherheitsrelevante Pipeline-Reihenfolgen gepflegt werden.

## 7. Befunde: CI und Automatisierung

### Positive Feststellungen (repo-belegt)

Die Automatisierung ist **bereits vorhanden und darf nicht als fehlend empfohlen werden**:

- Dependabot wöchentlich für NuGet/npm/GitHub-Actions gegen `staging` mit sinnvoller Gruppierung (`.github/dependabot.yml`).
- CVE-Scan als Composite Action in PR-CI, Staging-CI und eigenständigem Wochenworkflow, mit **harten Fail-Gate** bei Treffern (`.github/actions/security-scan/action.yml`, `security-scan.yml`).
- Wiederkehrende Review-Issues (wöchentlich NuGet, monatlich Architektur/Security, jährlich Compliance) als Governance.
- Staging-/Promotion-Prozess mit Branch-Schutzregeln (`verify-pr-source.yml`).

### E-1 Scan deckt npm nicht mit CVE-Gate ab (repo-belegt)

Das Security-Gate scannt nur NuGet. npm-Pakete (semantic-release-Kette) und GitHub-Actions-Versionen erhalten zwar Dependabot-Updates, aber kein Advisory-Gate. Exposition gering (nur Release-CI), die Lücke ist aber real.

### E-2 Dependabot schließt `msTools.*` aus — begründet, aber blinder Fleck (repo-belegt)

Da vendored Pakete ohnehin nicht über nuget.org aktualisierbar sind (A-7), existiert für die sicherheitsrelevanteste Lieferkettenkomponente (Auto-Updater!) keinerlei Automatisierung — weder Update noch Prüfung.

### E-3 `global.json` pinnt kein SDK (repo-belegt)

Die CI nutzt `10.0.x`; lokal kann ein anderes Haupt-SDK greifen (im Inventurlauf: 11.0.100, `inventory/tests.md`). Build-Reproduzierbarkeit und Scan-Vergleichbarkeit leiden leicht — betrifft auch die Vergleichbarkeit künftiger Reviews.

## 8. Priorisierte Empfehlungen

**Aufwandsskala:** XS < 1 h, S < 1 Tag, M wenige Tage, L > 1 Woche. Alle Empfehlungen sind issue-reif formuliert und können einzeln in Folge-Issues überführt werden.

### 8.1 Sofort sicherheitsrelevante Maßnahmen

| # | Priorität | Empfehlung | Komponente/Paket | Aufwand | Nutzen | Quelle/Beleg |
|---|---|---|---|---|---|---|
| S-1 | **hoch** (deploymentabhängig) | **Transportsicherheit produktiv klären und absichern:** Dokumentieren, ob ein TLS-terminierender Reverse Proxy vor Kestrel liegt. Falls ja: `ReverseProxy:KnownProxies` verbindlich setzen und Betriebsdoku ergänzen. Falls nein bzw. bei Direktexposition: HTTPS-Endpunkt in Kestrel konfigurieren oder das Setzen des Cookie-`Secure`-Flags in Produktion von `Request.IsHttps` entkoppeln (immer `Secure`), außerdem `AllowedHosts` auf reale Hostnamen einschränken. Ergebnis: Betriebsentscheidung dokumentiert, Session-Diebstahl über HTTP ausgeschlossen. | `FinanceManager.Web/appsettings.Production.json:10-15`, `49-53`; `AuthController.cs:70-82`; `ProgramExtensions.cs:655-689` | S | Schließt das potenziell kritischste Risiko (unverschlüsseltes Auth-Cookie, Host-Header-Angriffe) | Repo-Nachweis siehe Komponente; Microsoft-Learn: „Enforce HTTPS in ASP.NET Core" (s. Abschnitt 9) |
| S-2 | **mittel** | **PBKDF2-Iterationszahl auf OWASP-Empfehlung anheben:** `Iterations` in `Pbkdf2IdentityPasswordHasher` von 100.000 auf 600.000 erhöhen (HMAC-SHA256); Login-Performance vorher/nachher messen (Ziel < 1 s). Da die Iterationszahl im Hash-Format gespeichert ist, bleiben Alt-Hashes verifizierbar. Optional `Mcp:TokenHash:Iterations` mit anheben. Ergebnis: Passwort-Hashes entsprechen der aktuellen OWASP-Empfehlung. | `FinanceManager.Infrastructure/Auth/Pbkdf2IdentityPasswordHasher.cs:33` | XS | Deutlich erhöhter Offline-Knack-Widerstand bei Datenbankverlust | OWASP Password Storage Cheat Sheet (s. Abschnitt 9) |
| S-3 | **mittel** | **CSP-Härtung gegen Inline-Scripts prüfen:** Evaluieren, ob `script-src`/`style-src` ohne `'unsafe-inline'` auskommen (Nonce/Hash-Ansatz, Blazor-Limitationen zum Stichtag prüfen). Falls nicht auflösbar: Risiko als akzeptierten Restbefund in der Sicherheitsdokumentation festhalten und halbjährlich neu bewerten. Ergebnis: dokumentierte Entscheidung bzw. verschärfte CSP. | `FinanceManager.Web/Services/SecurityHeadersPolicy.cs:8-14` | M | Wirksamerer XSS-Schutz für die gesamte Blazor-Oberfläche | Repo-Nachweis; OWASP CSP Cheat Sheet (s. Abschnitt 9) |
| S-4 | **niedrig** | **Rate-Limiting auf den Login-Endpunkt ausdehnen:** `[EnableRateLimiting(RateLimitPolicies.AuthSensitive)]` (oder eine eigene, etwas großzügigere Login-Policy) auf `AuthController` `login` anwenden. Ergebnis: Password-Spraying über viele Konten wird zusätzlich zu Lockout/IP-Block auf IP-Ebene gebremst. | `FinanceManager.Web/Controllers/AuthController.cs:51`; `RateLimitPolicies.cs:12` | XS | Verteidigung in der Tiefe gegen verteiltes Ausprobieren | Repo-Nachweis (`AuthController.cs:97-99` zeigt das vorhandene Muster) |
| S-5 | **niedrig** | **CSRF-Check verstärken oder SameSite-Modell dokumentieren:** Prüfen, ob der Presence-Check durch Antiforgery-Tokens mit Benutzerbindung ersetzt werden kann; andernfalls die bestehende Begründung (Prerender/Circuit-Wechsel) plus SameSite=Lax-Mitigation als bewusste Entscheidung dokumentieren. Ergebnis: nachvollziehbare CSRF-Schutzarchitektur. | `FinanceManager.Web/Infrastructure/CookieCsrfProtectionMiddleware.cs:33-37` | S–M | Reduziert Restrisiko bei künftigen SameSite-/Browser-Änderungen | Repo-Nachweis |
| S-6 | **niedrig** | **Autorisierungsentscheidung `HelpController` festlegen:** Bewusst entscheiden und dokumentieren, ob Hilfeinhalte anonym abrufbar sein sollen; falls nein, `[Authorize]` ergänzen. Gleiches gilt als Nachweis für die beabsichtigte Token-Lebensdauer bei anonymen Attachment-Downloads. Ergebnis: dokumentierte, geprüfte Exposition. | `FinanceManager.Web/Controllers/HelpController.cs:14`; `AttachmentsController.cs:277-331` | XS | Schließt unbeabsichtigte Informationspreisgabe aus | Repo-Nachweis |

### 8.2 Strategische Modernisierung und Hygiene

| # | Priorität | Empfehlung | Komponente/Paket | Aufwand | Nutzen | Quelle/Beleg |
|---|---|---|---|---|---|---|
| M-1 | **hoch** | **itext-Abhängigkeit entfernen oder Lizenz klären:** Die einzige gefundene Nutzung (`using iText.StyledXmlParser.Jsoup.Nodes` in `SetupImportService.cs:16`) durch eine MIT-/BSD-lizenzierte Alternative ersetzen (z. B. das bereits referenzierte AngleSharp oder einen schlanken HTML-Parser) und `itext` + `itext.bouncy-castle-adapter` aus allen Projekten entfernen. Falls eine kommerzielle iText-Lizenz existiert, stattdessen Lizenznachweis im Repo dokumentieren. Ergebnis: MIT-Lizenz des Projekts wieder unstrittig, zwei Pakete weniger. | `itext`/`itext.bouncy-castle-adapter` 9.8.1.1, `FinanceManager.Infrastructure.csproj:22-23` | S | Beseitigt AGPL-Copyleft-Konflikt mit der MIT-Lizenz; reduziert Lieferkettenfläche | Lizenzangaben nuget.org/itextpdf.com (s. Abschnitt 9); `LICENSE` (MIT); Nutzungsnachweis repo-belegt |
| M-2 | **hoch** | **Vendored `msTools.*`-Lieferkette transparent machen:** Für `msTools.Updater` (RC!) und `msTools.Web.Blazor` einen Pflegeprozess definieren: Bezugsquelle/Upstream-Repository dokumentieren, Update-Kadenz festlegen, Integrität der `.nupkg` (Hash) im Repo festhalten, RC durch stabile Version ersetzen, sobald verfügbar. Vor einer Aktivierung von `Updates.Enabled` zusätzlich Signatur-/Hashprüfung der geladenen Release-Assets nachweisen. Ergebnis: nachvollziehbare Lieferkette für die updatekritische Komponente. | `external/msTools.Updater/msTools.Updater.0.11.0-rc.8.nupkg`; `NuGet.config:1-10` | M | Reduziert das größte ungeprüfte Supply-Chain-Risiko des Projekts | Repo-Nachweis; `nuget-outdated.log` („Nicht in den Quellen gefunden") |
| M-3 | **mittel** | **Ungenutzte Paketreferenzen entfernen:** `Portable.BouncyCastle` (keine Nutzung), die sechs ungenutzten Serilog-Pakete sowie die per NU1510 als redundant gemeldeten `Microsoft.Extensions.Http`/`Microsoft.Extensions.Identity.Core` in `FinanceManager.Web` entfernen — oder, falls Serilog gewünscht ist, Serilog tatsächlich als Logging-Backend einführen und den eigenen `FileLoggerProvider` ablösen (dann M statt XS). Ergebnis: kleinere Angriffs-/Updatefläche, weniger Restore-Rauschen. | `FinanceManager.Infrastructure.csproj:32`; `FinanceManager.Web.csproj:76-81` | XS–S | Weniger Lieferketten- und Pflegeoberfläche ohne Funktionsverlust | Repo-Nachweis (Nutzungssuche); `nuget-restore.log` (NU1510) |
| M-4 | **mittel** | **Microsoft-Versionslinien vereinheitlichen:** Entscheidung treffen und festhalten — entweder alles auf die .NET-10-LTS-Linie `10.0.x` ausrichten (empfohlen, solange das Target `net10.0` ist) oder bewusst vollständig auf `11.x` heben. Die drei Ausreißer (`KeyDerivation`, `Caching.Memory`, `Hosting.Abstractions` je 11.0.0) angleichen. Ergebnis: konsistente transitive Auflösung und eindeutige Servicing-Zuordnung. | `FinanceManager.*/*.csproj` (s. Abschnitt 2.1) | XS | Vorhersehbares Patchverhalten; vereinfachte CVE-Einordnung | Repo-Nachweis; `nuget-outdated.log` |
| M-5 | **mittel** | **2.3.14-Linie durch `FrameworkReference` ersetzen prüfen:** Für `FinanceManager.Infrastructure` evaluieren, ob `<FrameworkReference Include="Microsoft.AspNetCore.App" />` die Paketreferenz `Microsoft.AspNetCore.Identity` 2.3.14 ersetzen kann; testseitig `Microsoft.AspNetCore.Mvc.Core` 2.3.14 auf tatsächliche Notwendigkeit prüfen. Ergebnis: keine Legacy-Paketlinie mehr oder dokumentierte Begründung. | `FinanceManager.Infrastructure.csproj:24`; `FinanceManager.Tests.csproj:38` | S | Zukunftssichere, von Microsoft empfohlene Referenzform | Microsoft-Migrationsdoku „Framework reference" (s. Abschnitt 9); repo-belegt |
| M-6 | **mittel** | **IdentityModel zeitnah aktualisieren:** `Microsoft.IdentityModel.Tokens`/`System.IdentityModel.Tokens.Jwt` 8.23.0 → 8.25.0 im nächsten Pflegelauf mitnehmen (sicherheitskritische Bibliothek, Updates ohne CVE-Druck einplanen statt auf Advisories zu warten). Ergebnis: aktuelle JWT-Basis. | `FinanceManager.Infrastructure.csproj:30`, `33` u. a. | XS | Frühzeitiger Bezug von Sicherheits-/Stabilitätsfixes | `nuget-outdated.log` |
| M-7 | **mittel** | **E2E-Stabilität und Laufzeit adressieren:** Timeout-Fehlschlag `AccountsOverview_StatisticsFailure_ShowsErrorAndLeavesTableUsable` reproduzieren und stabilisieren; Gesamtlaufzeit der Suite messen und ggf. parallelisieren/kategorisieren, damit das CI-Gate verlässlich bleibt. Ergebnis: belastbares E2E-Gate. | `FinanceManager.Tests.E2E` (`AccountsOverviewStatisticsPlaywrightTests.cs:424`) | M | Verhindert schleichende Gate-Erosion durch Flakiness | `inventory/test-results/e2e.log`; `inventory/tests.md` |
| M-8 | **niedrig** | **SchemaPatcher schrittweise in EF-Migrationen überführen:** Neue Schemaänderungen ausschließlich per `dotnet ef migrations add`; vorhandene ALTER-Patches mittelfristig als echte Migrationen nachziehen und den Patcher auf einmalige Datenmigrationen begrenzen. Ergebnis: eine einzige Schema-Wahrheit. | `FinanceManager.Infrastructure/Setup/SchemaPatcher.cs`; `Migrations/` (183 Dateien) | L | Weniger Startzeit-Rauschen, nachvollziehbare Schemahistorie | Repo-Nachweis; `inventory/tests.md` (ALTER-Versuche im Log) |
| M-9 | **niedrig** | **npm/Actions in das Security-Gate einbeziehen:** Composite Action bzw. Wochenscan um `npm audit` (Release-Tooling) und ggf. GitHub-Actions-Pinning-Prüfung erweitern. Ergebnis: CVE-Gate deckt alle drei Dependabot-Ökosysteme ab. | `.github/actions/security-scan/action.yml`; `package.json` | S | Schließt Scan-Lücke in der Release-Kette | Repo-Nachweis (Scan scannt nur NuGet) |
| M-10 | **niedrig** | **SDK pinnen:** `global.json` um eine SDK-Version/Rollforward-Policy für `net10`-SDKs ergänzen. Ergebnis: reproduzierbare Builds und vergleichbare Review-Snapshots. | `global.json` | XS | Reproduzierbarkeit lokal/CI | `inventory/tests.md` (lokal SDK 11.0.100 vs. CI 10.0.x) |
| M-11 | **niedrig** | **OpenTelemetry als optionale Diagnose evaluieren:** Metriken/Tracing nur bei konkretem Betriebsbedarf einführen; klein starten (ASP.NET-Core-/EF-Core-Instrumentierung). Ergebnis: Entscheidungsvorlage, kein Zwang. | `ProgramExtensions.ConfigureLogging` u. a. | M | Bessere Diagnose im Betrieb | Repo-Nachweis (keine Telemetrie vorhanden) |
| M-12 | **niedrig** | **FluentAssertions-Lizenzlage festhalten:** Einmalig prüfen und dokumentieren, dass die Nutzung der v8-Xceed-Lizenz im nicht-kommerziellen OSS-Kontext zulässig ist — oder auf v7/alternative Assertions ausweichen. Ergebnis: dokumentierte Lizenzentscheidung. | `FluentAssertions` 8.11.0 (nur Testprojekte) | XS | Lizenzklarheit | `inventory/test-results/e2e.log`; Xceed-Lizenzinfo (s. Abschnitt 9) |
| M-13 | **niedrig** | **`ProgramExtensions` entzerren:** Auth-, MCP-, Pipeline- und Migrationsabschnitte in benannte Erweiterungsmodule auslagern, um den sicherheitsrelevanten Pipeline-Code reviewbarer zu machen. Ergebnis: geringeres Regressionrisiko an der Middleware-Reihenfolge. | `FinanceManager.Web/ProgramExtensions.cs` | M | Wartbarkeit sicherheitskritischer Konfiguration | Repo-Nachweis |

### 8.3 Übersicht nach Priorität

| Priorität | Sofort sicherheitsrelevant | Strategisch | Summe |
|---|---|---|---|
| kritisch | 0 (kein repo-belegter kritischer Befund; S-1 wäre kritisch bei direkter HTTP-Exposition — deploymentabhängig) | 0 | 0 |
| hoch | 1 (S-1, deploymentabhängig) | 2 (M-1, M-2) | 3 |
| mittel | 2 (S-2, S-3) | 5 (M-3 bis M-7) | 7 |
| niedrig | 3 (S-4, S-5, S-6) | 6 (M-8 bis M-13) | 9 |

## 9. Quellen und Evidenz

**Repository-interne Evidenz (Stichtag 2026-12-06, Commit `527aaaf781d61a88420700bb7c82b80b93d5a912`):**

- Scan-Rohlogs: `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/test-results/` (`nuget-vulnerable.log`, `nuget-outdated.log`, `nuget-deprecated.log`, `nuget-restore.log`, `build-unit-integration.log`, `e2e.log`)
- Detailinventare: gleicher Pfad, `inventory/*.md`
- Code-Nachweise: jeweils inline in den Befunden mit Dateipfad/Zeile zitiert

**Externe Quellen (Recherche 2026-12-06, nach bestem Wissen):**

| Thema | Quelle |
|---|---|
| PBKDF2-Iterationen (600.000 für HMAC-SHA256) | OWASP Password Storage Cheat Sheet, https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html |
| .NET-10-LTS-Supportzyklus | Microsoft .NET Support Lifecycle, https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core |
| HTTPS-Erzwingung/HSTS in ASP.NET Core | Microsoft Learn, https://learn.microsoft.com/aspnet/core/security/enforcing-ssl |
| `FrameworkReference` statt 2.x-Pakete in Bibliotheken | Microsoft Learn, Migration 2.2→3.0 „Framework reference", https://learn.microsoft.com/aspnet/core/migration/22-to-30 |
| `Microsoft.AspNetCore.Identity` 2.3.x als aktuelle Paketlinie | NuGet Gallery, https://www.nuget.org/packages/Microsoft.AspNetCore.Identity/ |
| iText-AGPL-/Duallizenz | NuGet Gallery https://www.nuget.org/packages/itext sowie https://itextpdf.com (Lizenzinformationen) |
| Fluent-Assertions-/Xceed-Lizenzmodell | https://xceed.com/products/unit-testing/fluent-assertions/ (im Testlauf ausgegebener Lizenztext) |
| CSP-Härtung | OWASP Content Security Policy Cheat Sheet, https://cheatsheetseries.owasp.org/cheatsheets/Content_Security_Policy_Cheat_Sheet.html |

**Wichtige Transparenzanmerkung zu CVEs:** Der NuGet-Vulnerability-Scan vom Stichtag meldete **keine** anfälligen Pakete; folglich zitiert dieser Bericht bewusst **keine** CVE-IDs. Alle versions- und lizenzbezogenen Empfehlungen beruhen auf Scan-Logs, Repository-Nachweisen oder den oben genannten Hersteller-/Community-Quellen. Versionsstände „neueste laut Scan" beziehen sich auf den Scan-Zeitpunkt 2026-12-06.

## 10. Annahmen und Bewertungslücken

1. **Produktivbetrieb unbekannt:** Reverse Proxy, TLS-Terminierung, Exposure (LAN/Internet), Hosting-Form und Update-Prozess sind nicht repo-belegt. Transport- und Exposure-Risiken (S-1) sind als deploymentabhängig gekennzeichnet; keine endgültige Risikoaussage auf unbekannter Infrastruktur.
2. **Keine Baseline:** Es existiert kein früherer Review-Bericht; Vergleichsaussagen „neu seit …" entfallen.
3. **E2E-Stand:** Der E2E-Lauf war bei Faktenaufnahme nicht abgeschlossen; die beobachtete Instabilität ist eine Momentaufnahme, keine endgültige Gesamtaussage über die Suite.
4. **Kein vollständiger npm-/Actions-CVE-Scan:** Diese Ökosysteme wurden nur im Kontext der Build-/Release-Kette betrachtet (Scope-Ausschluss).
5. **Vendored Pakete als Blackbox:** Inhalt und Herkunft der `.nupkg`-Dateien wurden nicht binär analysiert; die Empfehlung M-2 adressiert genau diese Lücke.
6. **Lizenzbewertungen sind keine Rechtsberatung:** itext/AGPL- und FluentAssertions-Feststellungen beschreiben den erkennbaren Konflikt bzw. Prüfbedarf, ersetzen aber keine verbindliche juristische Klärung.
7. **Externe Recherche ohne Live-Verifikation aller Versionsstände:** Framework-Einordnungen beruhen auf Herstellerdokumentation nach bestem Wissen; der verbindliche Versionsabgleich erfolgte über die Scan-Logs vom Stichtag.
