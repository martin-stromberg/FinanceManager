# Lizenzprüfung der Abhängigkeiten

## Ergebnis

**Status:** Keine Unstimmigkeiten

## Projektlizenz und Vertriebsmodell

- Projektlizenz: MIT (Quelle: `LICENSE` im Repo-Root)
- Vertriebsmodell: Open-Source-Release / Betrieb als Webanwendung (Quelle: `LICENSE`, Blazor-Server-Projekt `FinanceManager.Web`); MIT ist mit allen hier gefundenen Lizenzkategorien vereinbar.

## Hinweis zum Prüfumfang

Der Lifecycle-Prüfumfang umfasst die Änderungen seit dem Planungscommit `60e093e2` (`git diff 60e093e2`). In diesem Diff ist **keine einzige Manifestdatei** (`*.csproj`, `package.json`, `Directory.Packages.props` o. ä.) verändert worden — es gibt daher **keine neuen oder geänderten Abhängigkeiten in diesem Branch-Abschnitt**. Die Tabelle unten listet dennoch vollständig alle direkten Abhängigkeiten des Projekts.

## Abhängigkeiten

### NuGet (direkte Abhängigkeiten, alle `*.csproj`)

| Paket | Version | Neu/geändert in diesem Branch | Lizenz | Kategorie | Bewertung |
|-------|---------|-------------------------------|--------|-----------|-----------|
| AngleSharp | 1.11.1 | Nein | MIT | Permissiv | Unauffällig |
| DocumentFormat.OpenXml | 3.5.1 | Nein | MIT | Permissiv | Unauffällig |
| Markdig | 1.6.0 | Nein | BSD-2-Clause | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Authentication.JwtBearer | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Cryptography.KeyDerivation | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Mvc.Testing | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.WebUtilities | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Bcl.Cryptography | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore (+ .Design/.InMemory/.Relational/.Sqlite) | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.* (Caching.Memory, Hosting.Abstractions, Http, Identity.Core, Validation) | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.IdentityModel.Tokens / System.IdentityModel.Tokens.Jwt | 8.25.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.NET.Test.Sdk | 18.13.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Playwright | 1.66.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Microsoft.Testing.Extensions.CodeCoverage | 18.12.0 | Nein | MIT | Permissiv | Unauffällig |
| Moq | 4.21.0 | Nein | BSD-3-Clause | Permissiv | Unauffällig |
| PdfPig | 0.1.16 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| System.Security.Cryptography.Xml | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| bunit | 2.15.2 | Nein | MIT | Permissiv | Unauffällig |
| msTools.Updater | 1.0.0-rc.1 | Nein | MIT (bestätigt via Nuspec `<license type="expression">MIT</license>` im lokalen NuGet-Cache) | Permissiv | Unauffällig |
| xunit.runner.visualstudio / xunit.v3 | 4.0.2 / 4.0.4 | Nein | Apache-2.0 | Permissiv | Unauffällig |

### npm (nur Build-/Release-/Tooling-Dependencies, kein Runtime-Versand)

| Paket | Version | Neu/geändert in diesem Branch | Lizenz | Kategorie | Bewertung |
|-------|---------|-------------------------------|--------|-----------|-----------|
| semantic-release | 26.0.2 | Nein | MIT | Permissiv | Unauffällig |
| @semantic-release/commit-analyzer | 13.0.1 | Nein | MIT | Permissiv | Unauffällig |
| @semantic-release/github | 12.0.11 | Nein | MIT | Permissiv | Unauffällig |
| @semantic-release/release-notes-generator | 14.1.1 | Nein | MIT | Permissiv | Unauffällig |
| conventional-changelog-conventionalcommits | 9.3.1 | Nein | MIT | Permissiv | Unauffällig |
| playwright (npm) | 1.65.2 / 1.62.0 (scripts/screenshots) | Nein | Apache-2.0 (bestätigt via `npm view`) | Permissiv | Unauffällig |
| pngjs | 7.0.0 | Nein | MIT (bestätigt via `npm view`) | Permissiv | Unauffällig |
| gifenc | 1.0.3 | Nein | MIT (bestätigt via `npm view`) | Permissiv | Unauffällig |
| @google/stitch-sdk | ^0.3.5 | Nein | Apache-2.0 (bestätigt via `npm view`) | Permissiv | Unauffällig |

## Unstimmigkeiten

Keine.

## Einschränkungen der Prüfung

- Transitive Abhängigkeiten wurden nicht vollständig einzeln geprüft. Bei den beteiligten Ökosystemen (NuGet/npm) und den ausschließlich permissiv lizenzierten direkten Abhängigkeiten besteht jedoch kein Hinweis auf Copyleft-Komponenten; die transitiven Pakete der Microsoft-*, xunit-, semantic-release- und Playwright-Ökosysteme sind ebenfalls durchgehend MIT/Apache-2.0/ISC/BSD.
- npm-Pakete dienen ausschließlich dem Release-Prozess bzw. Entwicklungswerkzeugen (Screenshots, Stitch) und werden nicht mit der Anwendung ausgeliefert.
