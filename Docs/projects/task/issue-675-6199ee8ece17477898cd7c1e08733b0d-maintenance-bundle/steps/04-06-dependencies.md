# Schritte 4–6 – Dependency-Bereinigung (#654, #656, Dependabot #643/#644)

## Umsetzung

### #654 Option A – Serilog entfernt

Vorherige Prüfung per grep: keine einzige Code-Verwendung von Serilog in `*.cs`/`*.razor`
(einziger Treffer war die Drittanbieter-Liste in `Legal.razor`). Der eigene
`FileLoggerProvider` (`Infrastructure/Logging`) ist unverändert und wird weiterhin
über `LoggingExtensions.ConfigureLogging`/`AddFile` genutzt.

Entfernt aus **FinanceManager.Web**: `Serilog.AspNetCore`, `Serilog.Enrichers.Environment`,
`Serilog.Enrichers.Process`, `Serilog.Enrichers.Thread`, `Serilog.Settings.Configuration`,
`Serilog.Sinks.Console`. Entfernt aus **FinanceManager.Tests**: `Serilog.Sinks.Console`.
Die Serilog-Einträge in `Components/Pages/Legal.razor` wurden ebenfalls entfernt.

### Redundante direkte Referenzen

- **FinanceManager.Web**: `Microsoft.Extensions.Http` und `Microsoft.Extensions.Identity.Core`
  entfernt. Beide sind für ein `Microsoft.NET.Sdk.Web`-Projekt Teil des impliziten
  FrameworkReference `Microsoft.AspNetCore.App` bzw. transitiv über
  `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.15 abgedeckt; Nutzung
  (`IHttpClientFactory` in `AlphaVantagePriceProvider`, `FrankfurterFxRateProvider` u. a.)
  kompiliert weiterhin — Nachweis über erfolgreichen Build.
- **FinanceManager.Infrastructure**: `Portable.BouncyCastle` entfernt. Vorherige Prüfung:
  keine direkte Nutzung (`using Org.BouncyCastle` im gesamten Repo ohne Treffer,
  PdfPig 0.1.16 hat keine BouncyCastle-Abhängigkeit). PDF-bezogene Tests
  (u. a. `AttachmentServiceTests`, `StatementDraftsControllerTests`) laufen grün.
- **FinanceManager.Infrastructure** (Folge der neuen FrameworkReference, NU1510):
  zusätzlich entfernt: `Microsoft.AspNetCore.WebUtilities`, `Microsoft.Extensions.Http`,
  `Microsoft.Extensions.Identity.Core`, `System.Security.Cryptography.Xml` — alle durch
  das Shared Framework abgedeckt (NU1510-Meldung „automatisch verfügbar"), danach
  warnungsfreier Build.

### #656 – Legacy 2.3.x ersetzt

- `Microsoft.AspNetCore.Identity` **2.3.14** aus Infrastructure entfernt und durch
  `<FrameworkReference Include="Microsoft.AspNetCore.App" />` ersetzt (Muster wie im
  tools-Projekt `FinanceManager.HelpSearchIndexGenerator`). `SignInManager<User>` in
  `Infrastructure/Auth/UserAuthService.cs` kompiliert unverändert gegen die
  Shared-Framework-Assembly.
- `Microsoft.AspNetCore.Mvc.Core` **2.3.14** aus FinanceManager.Tests entfernt —
  kein Ersatz nötig: der FrameworkReference fließt transitiv über die Projektreferenz
  auf `FinanceManager.Web` (Web-SDK). MVC-Typen in den Controller-Tests kompilieren
  und laufen ohne 2.3.x-Laufzeittypen. Der Eintrag in `Legal.razor` wurde entfernt.

### Dependabot #643/#644

- `Microsoft.IdentityModel.Tokens` + `System.IdentityModel.Tokens.Jwt`: 8.23.0 → **8.25.0**
  (Web, Tests, Infrastructure).
- `Microsoft.Playwright`: 1.65.1 → **1.65.2** (Tests.E2E).
- `xunit.v3`: 4.0.3 → **4.0.4** (Tests, Tests.E2E, Tests.Integration).

## Verifikation

- `dotnet restore FinanceManager.sln`: erfolgreich.
- `dotnet build FinanceManager.sln --no-restore`: **erfolgreich, 0 Fehler, keine
  NU1510-/NU1605-Warnungen**.
- `dotnet test FinanceManager.Tests` (3168 Tests, inkl. sämtlicher Controller-,
  Auth- und PDF-/Attachment-Tests): **3168/3168 bestanden, 0 fehlgeschlagen** (~50 s).
- `dotnet list package --include-transitive` über alle fünf Projekte: **keine
  2.3.x-Pakete, kein Serilog, kein BouncyCastle, kein Mvc.Core** mehr im gesamten Graph
  (weder direkt noch transitiv).

## Paketgraph-Befund / verbleibende transitive Reste

- `Microsoft.IdentityModel.Protocols` / `…OpenIdConnect` **8.19.2** transitiv — feste
  Abhängigkeit von `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.15, nur durch
  ein künftiges JwtBearer-Update lösbar, kein eigenständiger Handlungsbedarf.
- `System.Composition.*` 9.0.0, `System.CodeDom`/`System.Management` 10.0.11,
  `Microsoft.Bcl.Cryptography`/`System.IO.Packaging` 10.0.2 — transitive Reste aus
  EF-Core-Design-/Tooling-Kette und `msTools.Updater`; zur Laufzeit nicht relevant.
- `Humanizer.Core` 2.14.1, `SQLitePCLRaw.*` 2.1.13, `Mono.TextTemplating` 3.0.0,
  `Newtonsoft.Json` 13.0.4 — transitive Standardabhängigkeiten (EF Design / Sqlite /
  DocumentFormat.OpenXml), unauffällig.

## Risiken / Hinweise

- Während der Arbeiten entzerrte ein paralleler Agent `ProgramExtensions.cs`; der
  vorübergehende Mehrdeutigkeitsfehler CS0121 (`ConfigureLogging` doppelt) stammte aus
  diesem Zwischenstand und war **keine** Folge der Dependency-Änderungen. Nach Abschluss
  der Parallelarbeit baut die Lösung vollständig. Die neuen Extensions-Dateien
  (`Extensions/LoggingExtensions.cs`) verwenden kein Serilog — die Entfernung ist damit
  kompatibel.
- `Legal.razor` listet Drittanbieter manuell; bei künftigen Paketänderungen ist die
  Liste synchron zu halten (hier bereits erfolgt).
- `FinanceManager.Tests.Integration` wurde final vollständig ausgeführt: 214/214 bestanden.
  Tests.E2E wurde kompiliert; die vollständige E2E-Suite validiert die PR-CI. Für die einzige
  sichtbare Razor-Änderung (`Legal.razor`) wurde zusätzlich ein Browser-Smoke-Screenshot der
  veröffentlichten Anwendung geprüft.
