# Lizenzprüfung der Abhängigkeiten

## Ergebnis

**Status:** Keine Unstimmigkeiten

## Projektlizenz und Vertriebsmodell

- Projektlizenz: MIT (Quelle: `LICENSE`, Zeile 1; zusätzlich verlinkt in `README.md`, Zeilen 5 und 104)
- Vertriebsmodell: Open-Source-Release mit Binärauslieferung über GitHub-Releases; die Anwendung ist eine Blazor-Server-Webanwendung und kann als Netzwerkdienst betrieben werden. Quellen: `README.md`, Zeilen 4, 9 und 38; `.github/actions/build-and-package/action.yml`, Zeilen 3–8 und 42–54 (self-contained Publish von `FinanceManager.Web` für `win-x64` und `linux-x64`, anschließend ZIP-Pakete).

## Prüfumfang seit Planungscommit `60e093e2`

Der aktuelle Lifecycle-Prüfumfang wurde mit `git diff 60e093e2` betrachtet. Darin sowie unter den untracked Dateien ist keine Manifestdatei (`*.csproj`, `package.json`, `package-lock.json`, `Directory.Packages.props`, `packages.config` oder Manifeste anderer Paketökosysteme) neu oder geändert. Folglich gibt es **keine neuen oder geänderten Drittanbieter-Abhängigkeiten in diesem Lifecycle-Abschnitt**; sämtliche Zeilen der Tabelle sind daher mit „Nein“ markiert. Die Änderungen betreffen fachlichen UI-Code, Ressourcen, Tests und Dokumentation.

Ermittelte Ökosysteme anhand vorhandener Manifeste: NuGet (`*.csproj`, `NuGet.config`) und npm (`package.json`/`package-lock.json` im Repo-Root sowie in `scripts/screenshots` und `scripts/stitch`). Es wurden keine Python-, Go-, Rust- oder Java-Manifeste gefunden.

## Abhängigkeiten

### NuGet — direkte Abhängigkeiten

Lizenzangaben wurden aus den `.nuspec`-Metadaten der exakt aufgelösten Versionen im lokalen NuGet-Cache ermittelt; bei dateibasierten Lizenzen wurde die mitgelieferte Lizenzdatei gelesen. Für das vendored Paket `msTools.Updater` wurde zusätzlich direkt das Paket `external/msTools.Updater/msTools.Updater.1.0.0-rc.1.nupkg` geprüft.

| Paket | Version | Neu/geändert in diesem Branch | Lizenz | Kategorie | Bewertung |
|-------|---------|-------------------------------|--------|-----------|-----------|
| AngleSharp | 1.11.1 | Nein | MIT | Permissiv | Unauffällig |
| bunit | 2.15.2 | Nein | MIT | Permissiv | Unauffällig |
| DocumentFormat.OpenXml | 3.5.1 | Nein | MIT | Permissiv | Unauffällig |
| Markdig | 1.6.0 | Nein | BSD-2-Clause | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Authentication.JwtBearer | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Cryptography.KeyDerivation | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Mvc.Testing | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.WebUtilities | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Bcl.Cryptography | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore.Design | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore.InMemory | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore.Relational | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore.Sqlite | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Caching.Memory | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Hosting.Abstractions | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Http | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Identity.Core | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Validation | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.IdentityModel.Tokens | 8.25.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.NET.Test.Sdk | 18.13.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Playwright | 1.66.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Testing.Extensions.CodeCoverage | 18.12.0 | Nein | Microsoft .NET Library License (`License.txt`) | Proprietär/Kommerziell | Unauffällig: Das Paket wird nur von `FinanceManager.Tests` und `FinanceManager.Tests.Integration` referenziert und nicht in den Release-Publish von `FinanceManager.Web` übernommen. Die Lizenz erlaubt ausdrücklich beliebig viele Installationen und Nutzung zum Entwerfen, Entwickeln und Testen eigener Anwendungen. Eine Weitergabe der proprietären Komponente im Release findet nicht statt. |
| Moq | 4.21.0 | Nein | BSD-3-Clause | Permissiv | Unauffällig |
| msTools.Updater | 1.0.0-rc.1 | Nein | MIT | Permissiv | Unauffällig |
| PdfPig | 0.1.16 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| System.IdentityModel.Tokens.Jwt | 8.25.0 | Nein | MIT | Permissiv | Unauffällig |
| System.Security.Cryptography.Xml | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| xunit.runner.visualstudio | 4.0.2 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| xunit.v3 | 4.0.4 | Nein | Apache-2.0 | Permissiv | Unauffällig |

### npm — direkte Abhängigkeiten

Die npm-Manifeste sind ausschließlich Release-, Test- bzw. Entwicklungswerkzeuge (`package.json`, Zeilen 7–18; `scripts/screenshots/package.json`, Zeilen 5–9; `scripts/stitch/package.json`, Zeilen 13–15). Sie werden nicht in die veröffentlichte Blazor-Anwendung kopiert. Lizenzangaben stammen aus den `package-lock.json`-Metadaten der exakt gelockten Versionen.

| Paket | Version | Neu/geändert in diesem Branch | Lizenz | Kategorie | Bewertung |
|-------|---------|-------------------------------|--------|-----------|-----------|
| @semantic-release/commit-analyzer | 13.0.1 | Nein | MIT | Permissiv | Unauffällig |
| @semantic-release/github | 12.0.11 | Nein | MIT | Permissiv | Unauffällig |
| @semantic-release/release-notes-generator | 14.1.1 | Nein | MIT | Permissiv | Unauffällig |
| conventional-changelog-conventionalcommits | 9.3.1 | Nein | ISC | Permissiv | Unauffällig |
| playwright | 1.65.2 (Root), 1.62.0 (`scripts/screenshots`) | Nein | Apache-2.0 | Permissiv | Unauffällig |
| semantic-release | 26.0.2 | Nein | MIT | Permissiv | Unauffällig |
| gifenc | 1.0.3 | Nein | MIT | Permissiv | Unauffällig |
| pngjs | 7.0.0 | Nein | MIT | Permissiv | Unauffällig |
| @google/stitch-sdk | 0.3.5 (deklariert als `^0.3.5`) | Nein | Apache-2.0 | Permissiv | Unauffällig |

## Transitive Abhängigkeiten — zusammenfassende Prüfung

- NuGet: `dotnet list FinanceManager.sln package --include-transitive --no-restore` konnte die transitiven Pakete auflisten. Die Auswertung der `project.assets.json`-Dateien ergab 129 eindeutige NuGet-Pakete inklusive direkter und transitiver Abhängigkeiten; für alle lag ein `.nuspec` im lokalen NuGet-Cache vor. Lizenzverteilung: 109 MIT, 16 Apache-2.0, 1 BSD-2-Clause, 1 BSD-3-Clause, 1 SQLite-`LICENSE.txt` mit ausdrücklicher Public-Domain-Feststellung sowie 1 Microsoft-.NET-Library-License (`Microsoft.Testing.Extensions.CodeCoverage`, oben bewertet). Es wurden keine GPL-, AGPL-, LGPL- oder MPL-Lizenzen gefunden.
- npm: Die drei Lockdateien enthalten Lizenzangaben für 465 (Root), 5 (`scripts/screenshots`) und 119 (`scripts/stitch`) installierte Paketpositionen inklusive transitiver Abhängigkeiten. Überwiegend handelt es sich um MIT, ISC, Apache-2.0 und BSD. Zusätzlich treten BlueOak-1.0.0, PSF-2.0, Artistic-2.0, CC-BY-3.0 und CC0-1.0 auf; diese betreffen Release-/Entwicklungswerkzeuge bzw. SPDX-Daten und keine mit der Anwendung ausgelieferte Runtime. Das im Root-Lock zunächst ohne `license`-Feld geführte transitive Paket `qrcode-terminal@0.12.0` wurde anhand des npm-Tarballs geprüft: Seine `package.json` enthält das Legacy-Feld `licenses: [{ type: "Apache 2.0" }]`, und die mitgelieferte `LICENSE` ist der Apache-2.0-Volltext. Es wurden keine GPL- oder AGPL-Lizenzen gefunden.

## Unstimmigkeiten

Keine.

## Einschränkungen der Prüfung

Keine. Direkte Abhängigkeiten wurden vollständig geprüft; transitive NuGet- und npm-Abhängigkeiten konnten mit den Ökosystemwerkzeugen bzw. Lock-/Assets-Dateien ebenfalls ausgewertet werden. Die Prüfung bewertet ausschließlich Software-Lizenzkompatibilität und ersetzt keine juristische Prüfung in strittigen Einzelfällen.
