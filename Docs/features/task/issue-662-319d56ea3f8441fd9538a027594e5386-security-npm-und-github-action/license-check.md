# Lizenzprüfung der Abhängigkeiten

## Ergebnis

**Status:** Keine Unstimmigkeiten

## Projektlizenz und Vertriebsmodell

- Projektlizenz: MIT (Quelle: `LICENSE`)
- Vertriebsmodell: Weitergabe/Open-Source-Release (Quelle: `README.md`, öffentliches GitHub-Repository `martin-stromberg/FinanceManager`, MIT-Lizenzbadge und Lizenzdatei). Die Anwendung kann zusätzlich als Netzwerkdienst betrieben werden; es wurden jedoch keine AGPL- oder sonstigen netzwerkcopyleftierten Abhängigkeiten festgestellt.

Prüfgegenstand waren die im Branch gegenüber dem Merge-Base `527aaaf781d61a88420700bb7c82b80b93d5a912` (`staging`) neuen oder versionsveränderten Abhängigkeiten aus `package.json`/`package-lock.json`, den geänderten `*.csproj`-Dateien sowie den geänderten, extern versioniert referenzierten GitHub Actions. Der aktuelle Arbeitsstand des Branches wurde einbezogen.

## Abhängigkeiten

### NuGet: direkte Paketreferenzen und ausdrückliche Transitive-Pins

| Paket | Version | Neu/geändert in diesem Branch | Lizenz | Kategorie | Bewertung |
|-------|---------|-------------------------------|--------|-----------|-----------|
| Microsoft.AspNetCore.Authentication.JwtBearer | 10.0.15 → 10.0.16 | Ja | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 10.0.15 → 10.0.16 | Ja | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Mvc.Core | 2.3.14 → 2.3.15 | Ja | Apache-2.0 (`licenseUrl` zeigt auf ASP.NET Core 2.0 License) | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Mvc.Testing | 10.0.15 → 10.0.16 | Ja | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.WebUtilities | 10.0.15 → 10.0.16 | Ja | MIT | Permissiv | Unauffällig |
| Microsoft.Bcl.Cryptography | neu: 10.0.16 | Ja | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore | 10.0.15 → 10.0.16 | Ja | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore.Design | 10.0.15 → 10.0.16 | Ja | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore.InMemory | 10.0.15 → 10.0.16 | Ja | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore.Relational | 10.0.15 → 10.0.16 | Ja | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore.Sqlite | 10.0.15 → 10.0.16 | Ja | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Http | 10.0.15 → 10.0.16 | Ja | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Identity.Core | 10.0.15 → 10.0.16 | Ja | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Validation | neu: 10.0.16 | Ja | MIT | Permissiv | Unauffällig |
| System.Security.Cryptography.Xml | 10.0.15 → 10.0.16 | Ja | MIT | Permissiv | Unauffällig |

### NuGet: mit den Patchupdates geänderte transitive Pakete

Die NuGet-Projektdateien verwenden keine `packages.lock.json`. Die aktuell aufgelöste 10.0.16-Closure wurde daher aus den vorhandenen `obj/project.assets.json`-Dateien ermittelt. Alle nachfolgenden transitiv aufgelösten `Microsoft.*`-/`System.*`-Pakete der Version 10.0.16 enthalten in ihren jeweiligen NuGet-Nuspec-Metadaten die Lizenzexpression `MIT`, sind permissiv lizenziert und im MIT-lizenzierten Open-Source-Projekt unauffällig:

`Microsoft.AspNetCore.App.Internal.Assets`, `Microsoft.AspNetCore.TestHost`, `Microsoft.Data.Sqlite.Core`, `Microsoft.EntityFrameworkCore.Abstractions`, `Microsoft.EntityFrameworkCore.Analyzers`, `Microsoft.EntityFrameworkCore.Sqlite.Core`, `Microsoft.Extensions.Configuration`, `Microsoft.Extensions.Configuration.Abstractions`, `Microsoft.Extensions.Configuration.Binder`, `Microsoft.Extensions.Configuration.CommandLine`, `Microsoft.Extensions.Configuration.EnvironmentVariables`, `Microsoft.Extensions.Configuration.FileExtensions`, `Microsoft.Extensions.Configuration.Json`, `Microsoft.Extensions.Configuration.UserSecrets`, `Microsoft.Extensions.DependencyInjection`, `Microsoft.Extensions.DependencyModel`, `Microsoft.Extensions.Diagnostics`, `Microsoft.Extensions.Diagnostics.Abstractions`, `Microsoft.Extensions.FileProviders.Physical`, `Microsoft.Extensions.FileSystemGlobbing`, `Microsoft.Extensions.Hosting`, `Microsoft.Extensions.Identity.Stores`, `Microsoft.Extensions.Logging`, `Microsoft.Extensions.Logging.Configuration`, `Microsoft.Extensions.Logging.Console`, `Microsoft.Extensions.Logging.Debug`, `Microsoft.Extensions.Logging.EventLog`, `Microsoft.Extensions.Logging.EventSource`, `Microsoft.Extensions.Options.ConfigurationExtensions`, `Microsoft.Net.Http.Headers`, `System.Diagnostics.EventLog`, `System.Security.Cryptography.Pkcs`.

| Paket | Version | Neu/geändert in diesem Branch | Lizenz | Kategorie | Bewertung |
|-------|---------|-------------------------------|--------|-----------|-----------|
| Oben aufgeführte transitive Microsoft/System-Pakete | 10.0.16 | Ja | MIT | Permissiv | Unauffällig |

### npm: direkte Pakete und geänderte transitive Pakete

Die npm-Pakete sind ausschließlich Entwicklungs-/Release- bzw. Testwerkzeuge (`devDependencies`) und werden nicht als Bestandteil der Blazor-Anwendung ausgeliefert. Unabhängig davon sind alle ermittelten Lizenzen permissiv und daher auch bei Weitergabe unauffällig.

| Paket | Version | Neu/geändert in diesem Branch | Lizenz | Kategorie | Bewertung |
|-------|---------|-------------------------------|--------|-----------|-----------|
| playwright | neu: 1.65.1 | Ja, direkt | Apache-2.0 | Permissiv | Unauffällig |
| semantic-release | 26.0.1 → 26.0.2 | Ja, direkt | MIT | Permissiv | Unauffällig |
| playwright-core | neu: 1.65.1 | Ja, transitiv | Apache-2.0 | Permissiv | Unauffällig |
| @semantic-release/core | 1.0.0-beta.13 → 1.0.0 | Ja, transitiv | MIT | Permissiv | Unauffällig |
| conventional-changelog-angular | 9.4.0 → 9.4.1 | Ja, transitiv | ISC | Permissiv | Unauffällig |
| conventional-commits-parser | 7.1.4 → 7.1.5 | Ja, transitiv | MIT | Permissiv | Unauffällig |
| hosted-git-info | 9.0.3 → 10.1.1 | Ja, transitiv | ISC | Permissiv | Unauffällig |
| hosted-git-info (nested unter normalize-package-data) | neu: 9.0.3 | Ja, transitiv | ISC | Permissiv | Unauffällig |
| lru-cache | 11.5.3 → 11.6.0 | Ja, transitiv | BlueOak-1.0.0 | Permissiv | Unauffällig |
| cross-spawn | 7.0.6 → 7.1.2 | Ja, transitiv | MIT | Permissiv | Unauffällig |
| handlebars | 4.7.9 → 4.7.10 | Ja, transitiv | MIT | Permissiv | Unauffällig |
| js-yaml | 5.5.0 → 5.6.0 | Ja, transitiv | MIT | Permissiv | Unauffällig |
| undici | 7.28.0 → 7.30.5 | Ja, transitiv | MIT | Permissiv | Unauffällig |

### GitHub Actions

Die externen Actions wurden im Branch nicht als Quellcode in das Repository kopiert, sondern werden ausschließlich in CI als versionierte Remote-Referenzen ausgeführt. Die Referenzierung wurde von Major-Tags auf Commit-SHA-Pins mit Versionskommentar umgestellt. Alle vier Actions sind MIT-lizenziert und damit unauffällig.

| Paket | Version | Neu/geändert in diesem Branch | Lizenz | Kategorie | Bewertung |
|-------|---------|-------------------------------|--------|-----------|-----------|
| actions/checkout | `@v7` → SHA `3d3c42e5aac5ba805825da76410c181273ba90b1` (Kommentar: v7.0.1) | Ja | MIT | Permissiv | Unauffällig |
| actions/setup-dotnet | `@v6` → SHA `0f4a354dd5547a28c70b7853dbd95d5b67886e73` (Kommentar: v6.1.0) | Ja | MIT | Permissiv | Unauffällig |
| actions/setup-node | `@v7` → SHA `8fccf151e3ba8038c300f83b40c8fd1e94f9c5ce` (Kommentar: v7.2.0) | Ja | MIT | Permissiv | Unauffällig |
| actions/upload-artifact | `@v7` → SHA `cf430e030ddbb5b0abf93d22962f4752f3646cd9` (Kommentar: v7.0.2) | Ja | MIT | Permissiv | Unauffällig |

## Unstimmigkeiten

Keine Unstimmigkeiten.

## Einschränkungen der Prüfung

- NuGet verwendet in diesem Repository keine Lockdateien. Die transitive NuGet-Prüfung basiert deshalb auf den aktuell vorhandenen `obj/project.assets.json`-Auflösungen und den lokalen NuGet-Nuspec-Metadaten; eine vollständige differenzielle transitive Basisaufstellung von `staging` ist ohne erneuten Restore des Basisbranches nicht möglich. Die direkt geänderten Pakete und die im aktuellen Restore auf 10.0.16 gezogene Microsoft/System-Closure wurden dennoch vollständig auf ihre Lizenzmetadaten geprüft.
- Die npm-Lizenzen stammen aus den maschinellen `license`-Feldern in `package-lock.json`; für jedes neue/geänderte npm-Paket im Lockfile-Diff lag eine solche Angabe vor.
- Die GitHub-Actions-Lizenzen wurden über die Lizenzmetadaten der jeweiligen `actions/*`-Repositories ermittelt. Es wurde nur die Lizenzvereinbarkeit der versionierten Action-Referenzierung bewertet, nicht die Sicherheits- oder Vertrauenswürdigkeit einzelner Action-Revisionen.
