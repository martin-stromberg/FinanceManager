# Bestandsaufnahme: Abhängigkeiten und Plattform

Stand der Faktenaufnahme: 2026-12-06, Branch `task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview`, Commit `527aaaf781d61a88420700bb7c82b80b93d5a912`.

## Framework und SDK

- Alle produktiven Projekte und Testprojekte targeten `net10.0`; das Hilfsprojekt `tools/FinanceManager.HelpSearchIndexGenerator` ebenfalls (`FinanceManager.Web/FinanceManager.Web.csproj:6`, `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:4`, `tools/FinanceManager.HelpSearchIndexGenerator/FinanceManager.HelpSearchIndexGenerator.csproj:6`).
- `global.json` enthält keine SDK-Pinning-Version, sondern nur die Microsoft.Testing.Platform-Konfiguration (`global.json:1-5`).
- Die CI installiert `.NET 10.0.x` (`.github/workflows/staging-ci.yml:69-72`). Lokal waren die SDKs `10.0.404` und `11.0.100` installiert; `dotnet --info` wählte SDK `11.0.100`. Installierte Runtimes umfassen ASP.NET Core/.NET `10.0.15` und `11.0.0`.
- Die Produktivkonfiguration bindet Kestrel in `appsettings.Production.json` an `http://*:5003` (`FinanceManager.Web/appsettings.Production.json:10-15`).

## Paketquellen

`NuGet.config:1-10` definiert zwei lokale Paketquellen:

- `external/msTools.Web.Blazor`
- `external/msTools.Updater`

Vendored Pakete im Repository:

- `external/msTools.Web.Blazor/msTools.Web.Blazor.1.0.0.nupkg`
- `external/msTools.Updater/msTools.Updater.0.11.0-rc.8.nupkg`

Beim Restore wurden zusätzlich `https://api.nuget.org/v3/index.json` und der lokale Offline-Feed `C:\Program Files (x86)\Microsoft SDKs\NuGetPackages\` verwendet (Nachweis: `test-results/nuget-restore.log`).

## Direkte NuGet-PackageReferences

| Paket | Version | Fundstellen |
|---|---:|---|
| `AngleSharp` | `1.11.0` | `FinanceManager.Tests/FinanceManager.Tests.csproj:13`; `FinanceManager.Web/FinanceManager.Web.csproj:59` |
| `DocumentFormat.OpenXml` | `3.5.1` | `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:21` |
| `FluentAssertions` | `8.11.0` | `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj:14`; `FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj:22`; `FinanceManager.Tests/FinanceManager.Tests.csproj:42` |
| `Markdig` | `1.6.0` | `FinanceManager.Web/FinanceManager.Web.csproj:61` |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | `10.0.15` | `FinanceManager.Tests/FinanceManager.Tests.csproj:15`; `FinanceManager.Web/FinanceManager.Web.csproj:62` |
| `Microsoft.AspNetCore.Cryptography.KeyDerivation` | `11.0.0` | `FinanceManager.Application/FinanceManager.Application.csproj:4`; `FinanceManager.Domain/FinanceManager.Domain.csproj:16`; `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:28`; `FinanceManager.Tests/FinanceManager.Tests.csproj:16`; `FinanceManager.Web/FinanceManager.Web.csproj:63` |
| `Microsoft.AspNetCore.Identity` | `2.3.14` | `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:24` |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | `10.0.15` | `FinanceManager.Application/FinanceManager.Application.csproj:5`; `FinanceManager.Domain/FinanceManager.Domain.csproj:17`; `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:36`; `FinanceManager.Tests/FinanceManager.Tests.csproj:40`; `FinanceManager.Web/FinanceManager.Web.csproj:64` |
| `Microsoft.AspNetCore.Mvc.Core` | `2.3.14` | `FinanceManager.Tests/FinanceManager.Tests.csproj:38` |
| `Microsoft.AspNetCore.Mvc.Testing` | `10.0.15` | `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj:15`; `FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj:14` |
| `Microsoft.AspNetCore.WebUtilities` | `10.0.15` | `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:25`; `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj:16`; `FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj:11`; `FinanceManager.Tests/FinanceManager.Tests.csproj:17` |
| `Microsoft.EntityFrameworkCore` | `10.0.15` | `FinanceManager.Application/FinanceManager.Application.csproj:6`; `FinanceManager.Domain/FinanceManager.Domain.csproj:18`; `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:26`; `FinanceManager.Tests/FinanceManager.Tests.csproj:18`; `FinanceManager.Web/FinanceManager.Web.csproj:65` |
| `Microsoft.EntityFrameworkCore.Design` | `10.0.15` | `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:38`; `FinanceManager.Web/FinanceManager.Web.csproj:82` |
| `Microsoft.EntityFrameworkCore.InMemory` | `10.0.15` | `FinanceManager.Tests/FinanceManager.Tests.csproj:19` |
| `Microsoft.EntityFrameworkCore.Relational` | `10.0.15` | `FinanceManager.Web/FinanceManager.Web.csproj:67` |
| `Microsoft.EntityFrameworkCore.Sqlite` | `10.0.15` | `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:27`; `FinanceManager.Tests/FinanceManager.Tests.csproj:20`; `FinanceManager.Web/FinanceManager.Web.csproj:66` |
| `Microsoft.Extensions.Caching.Memory` | `11.0.0` | `FinanceManager.Application/FinanceManager.Application.csproj:7`; `FinanceManager.Domain/FinanceManager.Domain.csproj:19`; `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:35`; `FinanceManager.Tests/FinanceManager.Tests.csproj:21`; `FinanceManager.Web/FinanceManager.Web.csproj:68` |
| `Microsoft.Extensions.Hosting.Abstractions` | `11.0.0` | `FinanceManager.Application/FinanceManager.Application.csproj:8`; `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:29`; `FinanceManager.Tests/FinanceManager.Tests.csproj:22`; `FinanceManager.Web/FinanceManager.Web.csproj:69` |
| `Microsoft.Extensions.Http` | `10.0.15` | `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:34`; `FinanceManager.Tests/FinanceManager.Tests.csproj:23`; `FinanceManager.Web/FinanceManager.Web.csproj:70` |
| `Microsoft.Extensions.Identity.Core` | `10.0.15` | `FinanceManager.Application/FinanceManager.Application.csproj:9`; `FinanceManager.Domain/FinanceManager.Domain.csproj:20`; `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:37`; `FinanceManager.Tests/FinanceManager.Tests.csproj:41`; `FinanceManager.Web/FinanceManager.Web.csproj:71` |
| `Microsoft.IdentityModel.Tokens` | `8.23.0` | `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:30`; `FinanceManager.Tests/FinanceManager.Tests.csproj:24`; `FinanceManager.Web/FinanceManager.Web.csproj:72` |
| `Microsoft.NET.Test.Sdk` | `18.12.0` | `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj:17`; `FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj:12`; `FinanceManager.Tests/FinanceManager.Tests.csproj:25` |
| `Microsoft.Playwright` | `1.65.1` | `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj:18` |
| `Microsoft.Testing.Extensions.CodeCoverage` | `18.12.0` | `FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj:13`; `FinanceManager.Tests/FinanceManager.Tests.csproj:26` |
| `Moq` | `4.21.0` | `FinanceManager.Tests/FinanceManager.Tests.csproj:37` |
| `PdfPig` | `0.1.16` | `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:31`; `FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj:15`; `FinanceManager.Tests/FinanceManager.Tests.csproj:29`; `FinanceManager.Web/FinanceManager.Web.csproj:75` |
| `Portable.BouncyCastle` | `1.9.0` | `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:32` |
| `Serilog.AspNetCore` | `10.0.0` | `FinanceManager.Web/FinanceManager.Web.csproj:76` |
| `Serilog.Enrichers.Environment` | `3.0.1` | `FinanceManager.Web/FinanceManager.Web.csproj:77` |
| `Serilog.Enrichers.Process` | `3.0.0` | `FinanceManager.Web/FinanceManager.Web.csproj:78` |
| `Serilog.Enrichers.Thread` | `4.0.0` | `FinanceManager.Web/FinanceManager.Web.csproj:79` |
| `Serilog.Settings.Configuration` | `10.0.1` | `FinanceManager.Web/FinanceManager.Web.csproj:80` |
| `Serilog.Sinks.Console` | `6.1.1` | `FinanceManager.Tests/FinanceManager.Tests.csproj:30`; `FinanceManager.Web/FinanceManager.Web.csproj:81` |
| `System.IdentityModel.Tokens.Jwt` | `8.23.0` | `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:33`; `FinanceManager.Tests/FinanceManager.Tests.csproj:31`; `FinanceManager.Web/FinanceManager.Web.csproj:86` |
| `System.Security.Cryptography.Xml` | `10.0.15` | `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:42`; `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj:19`; `FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj:16`; `FinanceManager.Tests/FinanceManager.Tests.csproj:32` |
| `bunit` | `2.15.2` | `FinanceManager.Tests/FinanceManager.Tests.csproj:39` |
| `itext` | `9.8.1.1` | `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:22` |
| `itext.bouncy-castle-adapter` | `9.8.1.1` | `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:23`; `FinanceManager.Tests/FinanceManager.Tests.csproj:14`; `FinanceManager.Web/FinanceManager.Web.csproj:60` |
| `msTools.Updater` | `0.11.0-rc.8` | `FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj:17`; `FinanceManager.Tests/FinanceManager.Tests.csproj:27`; `FinanceManager.Web/FinanceManager.Web.csproj:73` |
| `msTools.Web.Blazor` | `1.0.0` | `FinanceManager.Tests/FinanceManager.Tests.csproj:28`; `FinanceManager.Web/FinanceManager.Web.csproj:74` |
| `xunit.runner.visualstudio` | `3.1.5` | `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj:21`; `FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj:18`; `FinanceManager.Tests/FinanceManager.Tests.csproj:33` |
| `xunit.v3` | `4.0.3` | `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj:20`; `FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj:23`; `FinanceManager.Tests/FinanceManager.Tests.csproj:43` |

`tools/FinanceManager.HelpSearchIndexGenerator` hat keine `PackageReference`, aber eine `FrameworkReference` auf `Microsoft.AspNetCore.App` (`tools/FinanceManager.HelpSearchIndexGenerator/FinanceManager.HelpSearchIndexGenerator.csproj:12-20`).

## Versionsverteilung und Konsistenzfeststellungen

- Microsoft-/EF-/ASP.NET-Core-Pakete sind überwiegend `10.0.15`; gleichzeitig sind `Microsoft.AspNetCore.Cryptography.KeyDerivation`, `Microsoft.Extensions.Caching.Memory` und `Microsoft.Extensions.Hosting.Abstractions` jeweils `11.0.0` referenziert.
- `Microsoft.AspNetCore.Identity` und testseitig `Microsoft.AspNetCore.Mvc.Core` sind jeweils in der älteren Versionslinie `2.3.14` referenziert.
- JWT/IdentityModel ist einheitlich `8.23.0`.
- itext und itext.bouncy-castle-adapter sind einheitlich `9.8.1.1`.
- Serilog ist nicht auf einer gemeinsamen Hauptlinie: `Serilog.AspNetCore 10.0.0`, `Serilog.Settings.Configuration 10.0.1`, `Serilog.Sinks.Console 6.1.1`, Enricher `3.x`/`4.x`.
- Lokale `msTools.*`-Pakete sind als `.nupkg` eingecheckt; `msTools.Updater` ist ein Release Candidate (`0.11.0-rc.8`).
- Bei einer Quellcodesuche nach `Org.BouncyCastle`/`BouncyCastle` wurde keine direkte Nutzung von `Portable.BouncyCastle` im Produktivcode gefunden. Für `itext` wurde nur die using-Direktive in `FinanceManager.Infrastructure/Setup/SetupImportService.cs:16` gefunden.

## Scan-Ergebnisse vom 2026-12-06

Ausgeführte Befehle im Repository-Wurzelverzeichnis:

| Befehl | Exit-Code | Ergebnis | Nachweis |
|---|---:|---|---|
| `dotnet restore FinanceManager.sln` | 0 | Restore erfolgreich; Warnung `NU1510` für `Microsoft.Extensions.Http` und `Microsoft.Extensions.Identity.Core` in `FinanceManager.Web` | [nuget-restore.log](test-results/nuget-restore.log) |
| `dotnet list FinanceManager.sln package --vulnerable --include-transitive` | 0 | Für alle 9 Projekte meldete der Befehl keine anfälligen Pakete gemäß den aktuellen Quellen | [nuget-vulnerable.log](test-results/nuget-vulnerable.log) |
| `dotnet list FinanceManager.sln package --outdated` | 0 | Mehrere Updates wurden angezeigt; die vollständige Ausgabe liegt als Rohdaten vor | [nuget-outdated.log](test-results/nuget-outdated.log) |
| `dotnet list FinanceManager.sln package --deprecated` | 0 | Für alle Projekte wurden keine als veraltet markierten Pakete gemeldet | [nuget-deprecated.log](test-results/nuget-deprecated.log) |

Auszug aus `--outdated` (jeweils angefordert/aufgelöst → neueste laut Scan):

- Microsoft `10.0.15`-Pakete → `11.0.0` (u. a. JwtBearer, Identity.EntityFrameworkCore, EntityFrameworkCore/Sqlite/Design/Relational, WebUtilities, Extensions.Http, Extensions.Identity.Core, System.Security.Cryptography.Xml, Mvc.Testing)
- `Microsoft.IdentityModel.Tokens` und `System.IdentityModel.Tokens.Jwt` `8.23.0` → `8.25.0`
- `Serilog.AspNetCore` `10.0.0` → `11.0.1`; `Serilog.Settings.Configuration` `10.0.1` → `11.0.1`; `Serilog.Sinks.Console` `6.1.1` → `6.1.2`
- `Microsoft.Playwright` `1.65.1` → `1.65.2`
- `xunit.v3` `4.0.3` → `4.0.4`; `xunit.runner.visualstudio` `3.1.5` → `4.0.2`
- `msTools.Updater` wurde in den konfigurierten Quellen nicht gefunden (lokales Paket vorhanden).
- Für `itext`, `itext.bouncy-castle-adapter`, `PdfPig`, `Portable.BouncyCastle`, `DocumentFormat.OpenXml`, `AngleSharp`, `Markdig`, `Moq`, `bunit` und `FluentAssertions` zeigte der Scan in der erfassten Ausgabe keine neueren Versionen.

## npm/Release-Abhängigkeiten

`package.json:1-19` enthält ausschließlich Release-Tooling als devDependencies: `semantic-release 26.0.1`, `@semantic-release/commit-analyzer 13.0.1`, `@semantic-release/github 12.0.11`, `@semantic-release/release-notes-generator 14.1.1`, `conventional-changelog-conventionalcommits 9.3.1`; Node `>=26.13` wird gefordert.
