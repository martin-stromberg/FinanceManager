# Paketreferenzen, xUnit-Stand und Using-Struktur

## Direkte Paket- und Projektreferenzen

## `FinanceManager.Tests`

Datei: `FinanceManager.Tests/FinanceManager.Tests.csproj`

### Paketreferenzen

| Zeile | Paket | Version | Zusatz |
|---:|---|---|---|
| 13 | `AngleSharp` | `1.11.0` | — |
| 14 | `itext.bouncy-castle-adapter` | `9.8.1.1` | — |
| 15 | `Microsoft.AspNetCore.Authentication.JwtBearer` | `10.0.15` | — |
| 16 | `Microsoft.AspNetCore.Cryptography.KeyDerivation` | `11.0.0` | — |
| 17 | `Microsoft.AspNetCore.WebUtilities` | `10.0.15` | — |
| 18 | `Microsoft.EntityFrameworkCore` | `10.0.15` | — |
| 19 | `Microsoft.EntityFrameworkCore.InMemory` | `10.0.15` | — |
| 20 | `Microsoft.EntityFrameworkCore.Sqlite` | `10.0.15` | — |
| 21 | `Microsoft.Extensions.Caching.Memory` | `11.0.0` | — |
| 22 | `Microsoft.Extensions.Hosting.Abstractions` | `11.0.0` | — |
| 23 | `Microsoft.Extensions.Http` | `10.0.15` | — |
| 24 | `Microsoft.IdentityModel.Tokens` | `8.23.0` | — |
| 25 | `Microsoft.NET.Test.Sdk` | `18.12.0` | — |
| 26 | `Microsoft.Testing.Extensions.CodeCoverage` | `18.12.0` | — |
| 27 | `msTools.Updater` | `0.11.0-rc.8` | — |
| 28 | `msTools.Web.Blazor` | `1.0.0` | — |
| 29 | `PdfPig` | `0.1.16` | — |
| 30 | `Serilog.Sinks.Console` | `6.1.1` | — |
| 31 | `System.IdentityModel.Tokens.Jwt` | `8.23.0` | — |
| 32 | `System.Security.Cryptography.Xml` | `10.0.15` | — |
| 33 | `xunit.runner.visualstudio` | `3.1.5` | migrationsrelevant |
| 37 | `Moq` | `4.21.0` | — |
| 38 | `Microsoft.AspNetCore.Mvc.Core` | `2.3.14` | — |
| 39 | `bunit` | `2.15.2` | — |
| 40 | `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | `10.0.15` | — |
| 41 | `Microsoft.Extensions.Identity.Core` | `10.0.15` | — |
| 42 | `FluentAssertions` | `8.11.0` | migrationsrelevant |
| 43 | `xunit.v3` | `4.0.3` | migrationsrelevant |

### Projektreferenzen

| Zeile | Referenz |
|---:|---|
| 47 | `..\FinanceManager.Application\FinanceManager.Application.csproj` |
| 48 | `..\FinanceManager.Infrastructure\FinanceManager.Infrastructure.csproj` |
| 49 | `..\FinanceManager.Domain\FinanceManager.Domain.csproj` |
| 50 | `..\FinanceManager.Web\FinanceManager.Web.csproj` |
| 51 | `..\FinanceManager.Shared\FinanceManager.Shared.csproj` |

### MSBuild-Using-Einträge

| Zeile | Using |
|---:|---|
| 59 | `Xunit` |

### Auflösung aus `obj/project.assets.json`

- FluentAssertions-Ziel: `FluentAssertions/8.11.0`
- xUnit-bezogene Bibliotheken: `xunit.analyzers/2.3.0`, `xunit.runner.visualstudio/3.1.5`, `xunit.v3/4.0.3`, `xunit.v3.assert/4.0.3`, `xunit.v3.common/4.0.3`, `xunit.v3.core.mtp-v2/4.0.3`, `xunit.v3.extensibility.core/4.0.3`, `xunit.v3.mtp-v2/4.0.3`, `xunit.v3.runner.common/4.0.3`, `xunit.v3.runner.inproc.console/4.0.3`

## `FinanceManager.Tests.Integration`

Datei: `FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj`

### Paketreferenzen

| Zeile | Paket | Version | Zusatz |
|---:|---|---|---|
| 11 | `Microsoft.AspNetCore.WebUtilities` | `10.0.15` | — |
| 12 | `Microsoft.NET.Test.Sdk` | `18.12.0` | — |
| 13 | `Microsoft.Testing.Extensions.CodeCoverage` | `18.12.0` | — |
| 14 | `Microsoft.AspNetCore.Mvc.Testing` | `10.0.15` | — |
| 15 | `PdfPig` | `0.1.16` | — |
| 16 | `System.Security.Cryptography.Xml` | `10.0.15` | — |
| 17 | `msTools.Updater` | `0.11.0-rc.8` | — |
| 18 | `xunit.runner.visualstudio` | `3.1.5` | migrationsrelevant |
| 22 | `FluentAssertions` | `8.11.0` | migrationsrelevant |
| 23 | `xunit.v3` | `4.0.3` | migrationsrelevant |

### Projektreferenzen

| Zeile | Referenz |
|---:|---|
| 26 | `..\FinanceManager.Web\FinanceManager.Web.csproj` |
| 27 | `..\FinanceManager.Shared\FinanceManager.Shared.csproj` |
| 28 | `..\FinanceManager.Tests\FinanceManager.Tests.csproj` |

### MSBuild-Using-Einträge

| Zeile | Using |
|---:|---|
| — | kein projektweiter `<Using Include>`-Eintrag |

### Auflösung aus `obj/project.assets.json`

- FluentAssertions-Ziel: `FluentAssertions/8.11.0`
- xUnit-bezogene Bibliotheken: `xunit.analyzers/2.3.0`, `xunit.runner.visualstudio/3.1.5`, `xunit.v3/4.0.3`, `xunit.v3.assert/4.0.3`, `xunit.v3.common/4.0.3`, `xunit.v3.core.mtp-v2/4.0.3`, `xunit.v3.extensibility.core/4.0.3`, `xunit.v3.mtp-v2/4.0.3`, `xunit.v3.runner.common/4.0.3`, `xunit.v3.runner.inproc.console/4.0.3`

## `FinanceManager.Tests.E2E`

Datei: `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj`

### Paketreferenzen

| Zeile | Paket | Version | Zusatz |
|---:|---|---|---|
| 14 | `FluentAssertions` | `8.11.0` | migrationsrelevant |
| 15 | `Microsoft.AspNetCore.Mvc.Testing` | `10.0.15` | — |
| 16 | `Microsoft.AspNetCore.WebUtilities` | `10.0.15` | — |
| 17 | `Microsoft.NET.Test.Sdk` | `18.12.0` | — |
| 18 | `Microsoft.Playwright` | `1.65.1` | — |
| 19 | `System.Security.Cryptography.Xml` | `10.0.15` | — |
| 20 | `xunit.v3` | `4.0.3` | migrationsrelevant |
| 21 | `xunit.runner.visualstudio` | `3.1.5` | migrationsrelevant |

### Projektreferenzen

| Zeile | Referenz |
|---:|---|
| 32 | `..\FinanceManager.Web\FinanceManager.Web.csproj` |
| 33 | `..\FinanceManager.Shared\FinanceManager.Shared.csproj` |
| 34 | `..\FinanceManager.Tests.Integration\FinanceManager.Tests.Integration.csproj` |

### MSBuild-Using-Einträge

| Zeile | Using |
|---:|---|
| 28 | `Xunit` |

### Auflösung aus `obj/project.assets.json`

- FluentAssertions-Ziel: `FluentAssertions/8.11.0`
- xUnit-bezogene Bibliotheken: `xunit.analyzers/2.3.0`, `xunit.runner.visualstudio/3.1.5`, `xunit.v3/4.0.3`, `xunit.v3.assert/4.0.3`, `xunit.v3.common/4.0.3`, `xunit.v3.core.mtp-v2/4.0.3`, `xunit.v3.extensibility.core/4.0.3`, `xunit.v3.mtp-v2/4.0.3`, `xunit.v3.runner.common/4.0.3`, `xunit.v3.runner.inproc.console/4.0.3`

## Versionsbefunde im Detail

- Alle drei Testprojekte referenzieren `FluentAssertions` direkt in Version `8.11.0`. In `project.assets.json` ist es ohne eigene Paketabhängigkeiten aufgelöst.
- Alle drei Testprojekte referenzieren `xunit.v3` direkt in Version `4.0.3`; aufgelöst werden außerdem `xunit.v3.assert/4.0.3`, `xunit.v3.core.mtp-v2/4.0.3`, `xunit.v3.extensibility.core/4.0.3` und weitere xunit.v3-Pakete derselben Version.
- `xunit.runner.visualstudio` ist in allen drei Projekten Version `3.1.5`; transitiv erscheint `xunit.analyzers/2.3.0`.
- `global.json` aktiviert repo-weit `Microsoft.Testing.Platform` (`"test": { "runner": "Microsoft.Testing.Platform" }`).
- Zentrale Paketverwaltung ist nicht vorhanden: es existiert kein `Directory.Packages.props`; `Directory.Build.props` enthält nur einen `DefaultItemExcludes`-Eintrag.

## Using-Struktur

- `FinanceManager.Tests/GlobalUsings.cs` enthält ausschließlich DTO- und ViewModel-Namespace-Usings, kein FluentAssertions. Zusätzlich steht in `FinanceManager.Tests.csproj:59` `<Using Include="Xunit" />`. 91 Testdateien besitzen jeweils eine lokale `using FluentAssertions;`-Zeile. 72 Dateien enthalten zusätzlich explizit `using Xunit;`.
- `FinanceManager.Tests.Integration/GlobalUsings.cs` enthält nur DTO-Namespace-Usings, kein FluentAssertions und kein Xunit. Die Projektdatei enthält keinen `<Using Include="Xunit" />`-Eintrag. 38 betroffene Testdateien besitzen lokale `using FluentAssertions;`-Zeilen; 46 der 49 C#-Dateien enthalten explizit `using Xunit;` (die drei Ausnahmen sind `GlobalUsings.cs`, `TestJwtTokens.cs`, `TestWebApplicationFactory.cs`).
- `FinanceManager.Tests.E2E/GlobalUsings.cs:2` enthält `global using FluentAssertions;`; außerdem globale Usings für `System.Text`, `Microsoft.Playwright` und DTOs. Die Projektdatei enthält in Zeile 28 `<Using Include="Xunit" />`. Keine E2E-C#-Datei enthält ein explizites `using Xunit;`; 57 Dateien nutzen `.Should()` ohne lokale FluentAssertions-Using-Zeile.
- Es wurden keine `using FluentAssertions.<Namespace>`-Varianten und keine vollqualifizierten `FluentAssertions.*`-Aufrufe gefunden.

## xUnit-`Assert`-Verfügbarkeit

Der repo-intern nachvollziehbare Befund ist in [assertion-apis.md](assertion-apis.md) dokumentiert: die gebaute `xunit.v3.assert.dll` aus Version `4.0.3` wurde per Reflexion gelesen. Dort sind u. a. `Equal`, `Equivalent`, `EquivalentWithExclusions`, `Contains`, `DoesNotContain`, `Single`, `All`, `Collection`, `InRange`, `Matches`, `Same`, `IsType`, `IsAssignableFrom`, `Throws` und `ThrowsAsync` sichtbar. Eigene `GreaterThan`- oder `LessThan`-Methoden sind in der reflektierten Methodenliste nicht enthalten.

## Produktivcode und transitive Nutzung

- In `FinanceManager.Application`, `FinanceManager.Domain`, `FinanceManager.Infrastructure`, `FinanceManager.Shared` und `FinanceManager.Web` wurde keine `FluentAssertions`-Paketreferenz und keine Using-Zeile gefunden.
- Die aufgelösten `project.assets.json` dieser Produktivprojekte enthalten keinen `FluentAssertions`-Eintrag.
- Die einzigen drei direkten Paketreferenzen stehen in den drei Testprojekten.
- Zusätzlich enthält die produktive Rechtsseite `FinanceManager.Web/Components/Pages/Legal.razor:55` einen Eintrag `FluentAssertions` in der Auflistung `ThirdParty_TestPackages`; es handelt sich um einen dokumentarischen Verweis, nicht um eine Assertion-Nutzung.
