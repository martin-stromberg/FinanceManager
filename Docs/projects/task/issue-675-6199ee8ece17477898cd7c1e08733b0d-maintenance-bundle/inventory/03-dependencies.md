# Detail: Paketreferenzen, Serilog, Legacy-2.3.x, Dependabot (#654/#656/PR #643/#644)

Stand: frischer Checkout, **kein `obj/`** — transitive Analyse per `dotnet list package --include-transitive` steht als erster Umsetzungsschritt noch aus. Nachfolgende Nutzungsnachweise beruhen auf ripgrep über den gesamten Quellcode.

## 1. Paketreferenzen je Projekt (Auszug, bundle-relevant)

### FinanceManager.Web (`Microsoft.NET.Sdk.Web`, net10.0)
- Serilog-Block: `Serilog.AspNetCore` 10.0.0, `Serilog.Enrichers.Environment` 3.0.1, `Serilog.Enrichers.Process` 3.0.0, `Serilog.Enrichers.Thread` 4.0.0, `Serilog.Settings.Configuration` 10.0.1, `Serilog.Sinks.Console` 6.1.1
- `Microsoft.IdentityModel.Tokens` 8.23.0, `System.IdentityModel.Tokens.Jwt` 8.23.0 (PR-#643-Ziele)
- `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.15, `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.15, EFCore/Sqlite/Relational 10.0.15, `Microsoft.Extensions.Http` 10.0.15, `Microsoft.Extensions.Identity.Core` 10.0.15, `Microsoft.Extensions.Caching.Memory`/`Hosting.Abstractions` 11.0.0, `Microsoft.AspNetCore.Cryptography.KeyDerivation` 11.0.0
- `AngleSharp` 1.11.0, `Markdig` 1.6.0, `PdfPig` 0.1.16, `msTools.Updater` 0.11.0-rc.8, `msTools.Web.Blazor` 1.0.0, `Microsoft.EntityFrameworkCore.Design` 10.0.15
- Aufgrund des Web-SDK implizite `FrameworkReference Microsoft.AspNetCore.App` — mehrere der expliziten `Microsoft.*`-Pakete sind damit potenziell NU1510-Kandidaten.

### FinanceManager.Infrastructure (Classlib, net10.0)
- **`Microsoft.AspNetCore.Identity` 2.3.14** — Legacy (#656)
- `Portable.BouncyCastle` 1.9.0 — ungenutzt (#654-Kandidat)
- `Microsoft.IdentityModel.Tokens`/`System.IdentityModel.Tokens.Jwt` 8.23.0, `Microsoft.Extensions.Http` 10.0.15, Identity.Core/Identity.EFCore 10.0.15, EFCore+Sqlite 10.0.15, KeyDerivation/Hosting.Abstractions/Caching.Memory 11.0.0, `Microsoft.AspNetCore.WebUtilities` 10.0.15, `DocumentFormat.OpenXml` 3.5.1, `PdfPig` 0.1.16, `System.Security.Cryptography.Xml` 10.0.15, EFCore.Design
- **Kein** `FrameworkReference` — Grund, warum `SignInManager` heute nur über das Legacy-Paket verfügbar ist.

### FinanceManager.Tests (Classlib, net10.0)
- **`Microsoft.AspNetCore.Mvc.Core` 2.3.14** — Legacy (#656)
- `Serilog.Sinks.Console` 6.1.1 — ungenutzt (#654)
- `xunit.v3` 4.0.3 (PR-#644-Ziel), `Microsoft.IdentityModel.Tokens`/Jwt 8.23.0 (PR-#643), bunit 2.15.2, Moq 4.21.0, AngleSharp, JwtBearer 10.0.15, EFCore/InMemory/Sqlite 10.0.15, u. a.

### FinanceManager.Tests.E2E
- `Microsoft.Playwright` 1.65.1 (PR-#643-Ziel 1.65.2), `xunit.v3` 4.0.3, `Microsoft.AspNetCore.Mvc.Testing` 10.0.15

### FinanceManager.Tests.Integration
- `xunit.v3` 4.0.3, Mvc.Testing 10.0.15, PdfPig, msTools.Updater

### FinanceManager.Application / FinanceManager.Domain
- Beide: Identity.EFCore 10.0.15, EFCore 10.0.15, Identity.Core 10.0.15, KeyDerivation 11.0.0, Caching.Memory/Hosting.Abstractions (nur Application). Bemerkenswert: Domain-Projekt mit ASP.NET-Referenzen (außerhalb des Bundle-Scopes, nur Auffälligkeit).

### tools/FinanceManager.HelpSearchIndexGenerator
- **Präzedenzfall:** `<FrameworkReference Include="Microsoft.AspNetCore.App" />` — genau die Referenzform, die #656 für Infrastructure/Tests prüfen soll.

## 2. Serilog — Nutzungsnachweis (#654, Option A)

- **Kein einziger Code-Verweis** in `FinanceManager.Web`, `FinanceManager.Tests`, `FinanceManager.Tests.Integration`, `FinanceManager.Tests.E2E`: kein `UseSerilog`, keine `using Serilog`, keine Serilog-Konfiguration in `appsettings*.json` (grep: 0 Treffer).
- Einzige Treffer überhaupt: Credits-Links in `FinanceManager.Web/Components/Pages/Legal.razor` Z. 43–48 (6 Listenpunkte) — bei Paketentfernung mitzubereinigen, sonst verweist die Credits-Seite auf nicht mehr ausgelieferte Komponenten.
- `ConfigureLogging` (ProgramExtensions.cs Z. 69–82) nutzt ausschließlich `Microsoft.Extensions.Logging` + eigenen `FileLoggerProvider`.
- `FileLoggerProvider`-Implementierung vollständig vorhanden: `FinanceManager.Web/Infrastructure/Logging/FileLoggerProvider.cs`, `FileLoggerOptions.cs`, `FileLoggingBuilderExtensions.cs` — die Option-A-Entscheidung (FileLogger bleibt) erfordert **keine** neue Implementierung, nur Entfernung der Serilog-Pakete + Credits + Dokumentation der Entscheidung.

## 3. Portable.BouncyCastle — Nutzungsnachweis

- Kein `Org.BouncyCastle`-using und kein sonstiger Verweis im gesamten Produktiv- und Testcode.
- Referenziert nur in `FinanceManager.Infrastructure.csproj` (Z. 30). Vermutung: historisch manuell hinzugefügt oder transitive PdfPig-Erfordernis früherer Versionen — PdfPig 0.1.16 zieht BouncyCastle nicht mehr zwingend. **Verifikation:** nach Restore `dotnet list package --include-transitive` prüfen, ob BouncyCastle transitiv benötigt wird; falls nein → entfernen.

## 4. Legacy-ASP.NET-Core-2.3-Pakete (#656) — Nutzungsnachweise

### `Microsoft.AspNetCore.Identity` 2.3.14 (Infrastructure)
- Nutzungsgrund: **`SignInManager<User>`** in `FinanceManager.Infrastructure/Auth/UserAuthService.cs` (Z. 22 Feld, Z. 46/55 Konstruktor) sowie Erwähnung in `Pbkdf2IdentityPasswordHasher.cs` Z. 133. `UserManager<>` selbst stammt aus `Microsoft.Extensions.Identity.Core` (modern referenziert); `SignInManager` liegt dagegen in der Assembly `Microsoft.AspNetCore.Identity`, die modern **nur** über das Shared Framework `Microsoft.AspNetCore.App` kommt — es gibt kein aktuelles NuGet-Paket dafür.
- Die 2.3.14-Kette zieht transitiv u. a. `Microsoft.AspNetCore.Authentication.Cookies` 2.3.x, `Microsoft.AspNetCore.Hosting.Abstractions` 2.3.x, `Microsoft.AspNetCore.Http*` 2.3.x — potenzielle Konflikte mit den 10.x/11.x-Verweisen; genau die Klasse von Problemen, die NU1605 (in allen csproj als Error!) und NU1510 (in CI bewusst entschärft, `WarningsNotAsErrors` in `pr-staging-ci.yml` Z. 106 / `staging-ci.yml` Z. 96) betreffen.
- **Ersatzform:** `<FrameworkReference Include="Microsoft.AspNetCore.App" />` in der Infrastructure-csproj — technisch belegt, im Repo bereits etabliert (tools-Projekt). Nebeneffekt prüfen: FrameworkReference macht die Classlib von der ASP.NET-Core-Runtime abhängig (Deployment hat sie ohnehin, da die Web-App sie hostet).

### `Microsoft.AspNetCore.Mvc.Core` 2.3.14 (FinanceManager.Tests)
- Nutzungsgrund: 17 Testdateien unter `FinanceManager.Tests/Controllers` mit `using Microsoft.AspNetCore.Mvc` plus `Mvc.Abstractions`/`Mvc.Filters`/`Mvc.ModelBinding` (z. B. `AttachmentsControllerTests.cs` Z. 10–13). Die Tests instanziieren Controller direkt und brauchen `ControllerBase`, `ActionResult`-Typen etc.
- Das Tests-Projekt ist keine Web-SDK und hat keine eigene FrameworkReference; ob die implizite FrameworkReference des referenzierten Web-Projekts **transitiv** wirkt, ist zu verifizieren (SDK-Verhalten: FrameworkReference fließt über ProjectReference, jedoch u. U. nicht in alle Compile-Szenarien von Testprojekten — empirisch nach Restore prüfen). Fallback: explizite FrameworkReference in der Test-csproj.
- **Risiko des Ist-Zustands:** Die 2.3.14-MVC-Assemblys können Typen beschatten, die eigentlich aus dem modernen Shared Framework kommen sollten — Controller-Tests laufen damit ggf. gegen ASP.NET-Core-2.3-Typen statt gegen die produktiv verwendeten 10.x-Typen. Das ist ein fachliches Qualitätsproblem der Tests, nicht nur Dependency-Hygiene.

## 5. Microsoft.Extensions.Http / Identity.Core / weitere Dubletten

- `Microsoft.Extensions.Http` 10.0.15: in Infrastructure genutzt (`NagerDateHolidayProvider`, `NagerDateSubdivisionService` — IHttpClientFactory), in Web über die Shared-Framework-Zugehörigkeit potenziell redundant. Für Classlibs bleibt das Paket nötig.
- `Microsoft.Extensions.Identity.Core` 10.0.15 in Application/Domain/Infrastructure/Web/Tests: in den Classlibs erforderlich (UserManager-Typen), im Web-Projekt NU1510-Kandidat.
- EFCore/Identity.EFCore-Referenzen in **Domain** und **Application** sind architektonisch auffällig, aber **nicht Scope** des Bundles — nur im Abschlussbericht als beobachtete Auffälligkeit dokumentieren.
- In allen csproj ist `NU1605` als Error konfiguriert (Debug+Release) — Downgrades schlagen damit als Build-Fehler durch; die gemeinsame Prüfung des Paketgraphen (#654/#656) muss diese Einstellung unverändert grün halten.

## 6. Dependabot-PRs (per `gh` verifiziert, beide OPEN)

### PR #643 — „Bump Microsoft.IdentityModel.Tokens and 2 others"
- `Microsoft.IdentityModel.Tokens` 8.23.0 → 8.25.0 und `System.IdentityModel.Tokens.Jwt` 8.23.0 → 8.25.0 in: `FinanceManager.Infrastructure.csproj`, `FinanceManager.Web.csproj`, `FinanceManager.Tests.csproj` (je 2 Zeilen)
- `Microsoft.Playwright` 1.65.1 → 1.65.2 in `FinanceManager.Tests.E2E.csproj`
- Repo-Ist-Stand bestätigt: überall 8.23.0 bzw. 1.65.1 — die PR-Deltas sind exakt auf den Bundle-Stand anwendbar.

### PR #644 — „Bump xunit.v3 from 4.0.3 to 4.0.4"
- `xunit.v3` 4.0.3 → 4.0.4 in `FinanceManager.Tests.csproj`, `FinanceManager.Tests.E2E.csproj`, `FinanceManager.Tests.Integration.csproj`
- Einordnung als gemeinter zweiter PR ist **Annahme** (requirement.md § 8/9) — vor Implementierungsbeginn bestätigen.

### Umgang nach Übernahme
Beide PRs nach Integration in den Bundle-PR **schließen** (nicht mergen) mit Verweis auf den Bundle-PR; Dokumentation im PR/Projektstatus (requirement.md § 4, § 9.3).

## 7. CI-/Security-Checks mit Dependency-Bezug

- `security-scan.yml` — restore-basiert (Details: dotnet restore + Scan-Schritte); im finalen Stand grün erforderlich.
- `weekly-nuget-review.yml` — erzeugt nur wöchentliche Review-Issues (kein Build-Gate).
- Build-Gates: `TreatWarningsAsErrors=true` mit `WarningsNotAsErrors` u. a. **NU1510** in `pr-staging-ci.yml` Z. 106 / `staging-ci.yml` Z. 96 — nach Bereinigung der Legacy-/Redundanz-Referenzen prüfen, ob NU1510 weiterhin entschärft bleiben muss oder ob die Ausnahmeliste reduziert werden kann (Beleg für die Dependency-Prüfung im Abschluss).
