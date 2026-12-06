# Paketgraph und Projektreferenzen

Grundlage ist der unveränderte Ausgangstand auf `origin/staging` bzw. Commit `527aaaf781d61a88420700bb7c82b80b93d5a912`. Der maschinenlesbare bzw. vollständige Kommando-Nachweis liegt in [test-results/package-graph.log](test-results/package-graph.log); der Befehl lautete `dotnet list FinanceManager.sln package --include-transitive` und endete mit Exit-Code 0.

## Direkte `PackageReference`-Einträge

| Projektdatei | Direkte iText-Referenzen | Zeilen | Weitere relevante PDF-/HTML-Pakete |
|---|---:|---|---|
| `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj` | `itext` 9.8.1.1; `itext.bouncy-castle-adapter` 9.8.1.1 | 22–23 | `PdfPig` 0.1.16 in Zeile 31; `Portable.BouncyCastle` 1.9.0 in Zeile 32 |
| `FinanceManager.Web/FinanceManager.Web.csproj` | `itext.bouncy-castle-adapter` 9.8.1.1 | 60 | `AngleSharp` 1.11.0 in Zeile 59; `PdfPig` 0.1.16 in Zeile 75 |
| `FinanceManager.Tests/FinanceManager.Tests.csproj` | `itext.bouncy-castle-adapter` 9.8.1.1 | 14 | `AngleSharp` 1.11.0 in Zeile 13; `PdfPig` 0.1.16 in Zeile 29 |
| `FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj` | keine | – | `PdfPig` 0.1.16 in Zeile 15 |
| `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj` | keine | – | keine |
| `FinanceManager.Application/FinanceManager.Application.csproj` | keine | – | keine |
| `FinanceManager.Domain/FinanceManager.Domain.csproj` | keine | – | keine |
| `FinanceManager.Shared/FinanceManager.Shared.csproj` | keine | – | keine Paketreferenzen |
| `tools/FinanceManager.HelpSearchIndexGenerator/FinanceManager.HelpSearchIndexGenerator.csproj` | keine | – | keine Paketreferenzen |

Es existiert keine `packages.lock.json` im Repository.

## Aufgelöster Paketgraph im Ausgangstand

| Projekt | Top-Level `itext*` | Transitive `itext*`-Pakete | Bemerkung |
|---|---|---|---|
| `FinanceManager.Infrastructure` | `itext` 9.8.1.1; `itext.bouncy-castle-adapter` 9.8.1.1 | `itext.commons` 9.8.1.1 | Direktbetroffenes Produktivprojekt |
| `FinanceManager.Web` | `itext.bouncy-castle-adapter` 9.8.1.1 | `itext` 9.8.1.1; `itext.commons` 9.8.1.1 | `itext` kommt hier nicht als direkte Referenz vor, sondern über die Projekt-/Paket transitive Auflösung |
| `FinanceManager.Tests` | `itext.bouncy-castle-adapter` 9.8.1.1 | `itext` 9.8.1.1; `itext.commons` 9.8.1.1 | Direkter Adapter-Verweis plus transitive Auflösung über die referenzierten Projekte |
| `FinanceManager.Tests.Integration` | keine | `itext` 9.8.1.1; `itext.bouncy-castle-adapter` 9.8.1.1; `itext.commons` 9.8.1.1 | Transitiv über Projektverweise auf `FinanceManager.Web` und `FinanceManager.Tests` |
| `FinanceManager.Tests.E2E` | keine | `itext` 9.8.1.1; `itext.bouncy-castle-adapter` 9.8.1.1; `itext.commons` 9.8.1.1 | Transitiv über Projektverweise auf `FinanceManager.Web` und `FinanceManager.Tests.Integration` |
| `FinanceManager.Application`, `FinanceManager.Domain`, `FinanceManager.Shared`, `FinanceManager.HelpSearchIndexGenerator` | keine | keine | Keine iText-Pakete im jeweiligen Paketgraphen |

Zusätzlich löst `itext.bouncy-castle-adapter` das transitive Paket `BouncyCastle.Cryptography` 2.7.0 auf. Dieses ist nicht identisch mit dem separat direkt referenzierten `Portable.BouncyCastle` 1.9.0 in `FinanceManager.Infrastructure`.

## Paketabhängigkeiten und Lizenzmetadaten der NuGet-Pakete

Aus den im lokalen NuGet-Cache vorliegenden `.nuspec`-Dateien der Version 9.8.1.1:

| Paket | Direkte relevante Paketabhängigkeiten | Lizenzmetadatum |
|---|---|---|
| `itext` 9.8.1.1 | `itext.commons` 9.8.1.1; je Zielframework u. a. `System.Security.Cryptography.Xml`, `Microsoft.Extensions.DependencyModel`, `Microsoft.DotNet.PlatformAbstractions` | `licenseUrl` zeigt auf `https://www.gnu.org/licenses/agpl.html`; `requireLicenseAcceptance=true` |
| `itext.bouncy-castle-adapter` 9.8.1.1 | `itext.commons` 9.8.1.1; `BouncyCastle.Cryptography` 2.7.0 | `licenseUrl` zeigt auf `https://www.gnu.org/licenses/agpl.html`; `requireLicenseAcceptance=true` |
| `itext.commons` 9.8.1.1 | u. a. `Microsoft.Extensions.Logging` | `licenseUrl` zeigt auf `https://www.gnu.org/licenses/agpl.html`; `requireLicenseAcceptance=true` |

Der Adapter deklariert selbst keine Abhängigkeit auf das Kernpaket `itext`; er hängt direkt an `itext.commons` und `BouncyCastle.Cryptography`. Das Kernpaket `itext` in den Web-/Testgraphen ist daher nicht allein durch den Adapter erklärbar, sondern durch die direkte Referenz in `FinanceManager.Infrastructure` und deren Projektverweise.

## Bestehende PDF-/HTML-Verarbeitung ohne iText

- `FinanceManager.Infrastructure/Statements/Files/PdfStatementFile.cs` verwendet `UglyToad.PdfPig` aktiv:
  - Zeile 5: `using UglyToad.PdfPig.Content;`
  - Zeilen 132–145: PDF-Validierung mit `UglyToad.PdfPig.PdfDocument.Open(fileBytes)`
  - Zeilen 157–320: Text-/Tabellenextraktion aus PDF-Seiten und Wörtern
- `FinanceManager.Web/Services/Help/HelpContentRenderer.cs` verwendet AngleSharp aktiv:
  - Zeilen 2–3: `using AngleSharp.Dom;` und `using AngleSharp.Html.Parser;`
  - Zeilen 78–92: HTML-Parsing und Bereinigung über `HtmlParser`, `INode`, `IText` und `IElement`

Damit existiert bereits produktive PDF-Lese-/Validierungslogik über PdfPig und produktive HTML-Parsinglogik über AngleSharp; im Produktivcode wurde keine iText-Typnutzung gefunden.