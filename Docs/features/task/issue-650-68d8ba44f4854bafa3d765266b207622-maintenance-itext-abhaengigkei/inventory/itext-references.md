# Repoweite `itext`-/`iText`-Vorkommen

Bestandsaufnahme ohne Änderung am Produktivstand. Die Suche erfolgte tokenbasiert und case-insensitiv über die versionierten Quelldateien (`git ls-files`) zuzüglich der bereits vorhandenen, noch uncommitteten Aufgabenartefakte `requirement.md` und `todo.md`. Build- und generierte Arbeitsverzeichnisse (`bin`, `obj`, `TestResults`, `.git`) wurden nicht als Quellbestand gewertet.

Wichtig: Eine reine Substringsuche nach `itext` erzeugt im deutschen Wort **Freitext** zahlreiche false positives (z. B. in `README.md` und MCP-Dokumenten). Diese werden hier nicht als iText-Referenz gewertet.

## Aktive, echte iText-Referenzen

| Datei:Zeile | Bereich | Aktueller Inhalt | Einordnung |
|---|---|---|---|
| `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:22` | Projektdatei / Produktivabhängigkeit | `<PackageReference Include="itext" Version="9.8.1.1" />` | Aktive direkte Paketreferenz |
| `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:23` | Projektdatei / Produktivabhängigkeit | `<PackageReference Include="itext.bouncy-castle-adapter" Version="9.8.1.1" />` | Aktive direkte Paketreferenz |
| `FinanceManager.Web/FinanceManager.Web.csproj:60` | Projektdatei / Webabhängigkeit | `<PackageReference Include="itext.bouncy-castle-adapter" Version="9.8.1.1" />` | Aktive direkte Paketreferenz |
| `FinanceManager.Tests/FinanceManager.Tests.csproj:14` | Projektdatei / Testabhängigkeit | `<PackageReference Include="itext.bouncy-castle-adapter" Version="9.8.1.1" />` | Aktive direkte Paketreferenz |
| `FinanceManager.Infrastructure/Setup/SetupImportService.cs:16` | Produktivcode | `using iText.StyledXmlParser.Jsoup.Nodes;` | Einzige echte `iText.*`-Namespace-Direktive im C#-Bestand; keine Typverwendung im Rumpf gefunden |
| `FinanceManager.Web/Components/Pages/Legal.razor:30` | UI / Legal | Link und Anzeigename `itext` | Aktiver Drittkomponenten-Eintrag |
| `FinanceManager.Web/Components/Pages/Legal.razor:31` | UI / Legal | Link und Anzeigename `itext.bouncy-castle-adapter` | Aktiver Drittkomponenten-Eintrag |
| `.github/dependabot.yml:40` | Dependabot-Konfiguration | Kommentarbeispiel `itext + itext.bouncy-castle-adapter` | Aktiver Kommentar, keine Paketgruppen-Regel mit eigenem iText-Pattern |

## Lexikalischer Treffer ohne iText-Bezug

| Datei:Zeile | Inhalt | Einordnung |
|---|---|---|
| `FinanceManager.Web/Services/Help/HelpContentRenderer.cs:89` | `IText text => System.Net.WebUtility.HtmlEncode(text.Data),` | **Keine iText-Nutzung.** `IText` stammt hier aus `AngleSharp.Dom` (`using AngleSharp.Dom;` in Zeile 2) und bezeichnet einen HTML-Textknoten. Die Groß-/Kleinschreibung fällt bei einer case-insensitiven Suche auf, ist aber namensgleich bzw. ähnlich, nicht paketbezogen. |

## Historische Dokumente

| Datei:Zeile | Inhalt | Einordnung |
|---|---|---|
| `.github/upgrades/scenarios/new-dotnet-version_5399b1/assessment.md:82` | Paketzeile `itext`, damalige Version `9.4.0` | Historischer, generierter Upgrade-Assessment zum .NET-10-Upgrade; nicht aktuell (aktuell ist `9.8.1.1`) |
| `.github/upgrades/scenarios/new-dotnet-version_5399b1/assessment.md:83` | Paketzeile `itext.bouncy-castle-adapter`, damalige Version `9.4.0` | Historischer, generierter Upgrade-Assessment; laut Anforderung nicht nachträglich umzuschreiben |

## Aktuelle Aufgaben-/Prozessdokumente

Diese Dateien gehören zur laufenden Bearbeitung von Issue #650 und sind keine Produktiv- oder Projektdokumentation im engeren Sinn:

- `Docs/features/task/issue-650-68d8ba44f4854bafa3d765266b207622-maintenance-itext-abhaengigkei/requirement.md`: 15 tokenbasierte Treffer in den Zeilen 1, 5, 9, 11, 12, 21, 22, 23, 24, 26, 33, 35, 38, 48 und 49.
- `Docs/features/task/issue-650-68d8ba44f4854bafa3d765266b207622-maintenance-itext-abhaengigkei/todo.md`: 2 Treffer in den Zeilen 3 und 8, jeweils durch den Branch-/Pfadnamen.

## Ignorierte lokale Arbeits-/ Austauschartefakte

Diese Dateien liegen im Arbeitsverzeichnis, sind aber durch `.gitignore` bzw. `.git/info/exclude` ignoriert und nicht Teil des versionierten Projektbestands:

- `issue.md`: 7 Treffer in den Zeilen 1, 4, 10, 16, 21, 22 und 28. Enthält die ursprüngliche Issue-/Aufgabenbeschreibung.
- `.softwareschmiede-scm-exchange/`: 94 Treffer in 5 JSON-/Markdown-Austauschdateien. Die Treffer wiederholen im Wesentlichen die Issue-Analyse und -Beschreibung; mehrere JSON-Dateien sind minifiziert, daher stehen viele Treffer in jeweils einer einzigen physischen Zeile. Konkret:
  - `.softwareschmiede-scm-exchange/3f8be9db-10fa-40d7-9f2e-4bde87005c3f/5a54e464-1048-4ad5-85b3-8833eadb0f25/request.json`: 10 Treffer in Zeile 1
  - `.softwareschmiede-scm-exchange/3f8be9db-10fa-40d7-9f2e-4bde87005c3f/b99de3e4-9c69-4969-9d4e-3513257c6fea/analysis-comment.md`: 18 Treffer
  - `.softwareschmiede-scm-exchange/3f8be9db-10fa-40d7-9f2e-4bde87005c3f/b99de3e4-9c69-4969-9d4e-3513257c6fea/issue-body.md`: 28 Treffer
  - `.softwareschmiede-scm-exchange/3f8be9db-10fa-40d7-9f2e-4bde87005c3f/b99de3e4-9c69-4969-9d4e-3513257c6fea/request.json`: 10 Treffer in Zeile 1
  - `.softwareschmiede-scm-exchange/3f8be9db-10fa-40d7-9f2e-4bde87005c3f/c97ee72f-8043-4e4d-9e2d-b54c09f63c9d/request.json`: 28 Treffer in Zeile 1

## Nicht gefundene aktive Referenzen

In der untersuchten aktiven Quellstruktur wurden keine weiteren echten tokenbasierten `itext`-/`iText`-Vorkommen gefunden in:

- Produktivcode von `FinanceManager.Application`, `FinanceManager.Domain`, `FinanceManager.Infrastructure`, `FinanceManager.Shared` und `FinanceManager.Web` außer der oben genannten using-Direktive,
- Testcode außer der direkten Paketreferenz in `FinanceManager.Tests.csproj`,
- Razor-/UI-Dateien außer `Legal.razor`,
- aktiven GitHub-Workflows außer dem Dependabot-Kommentar,
- aktiver Benutzer-/Entwicklerdokumentation unter `Docs/help` und `Docs/planung`,
- `README.md` und `LICENSE`.

`itext.commons` kommt in keiner Projektdatei als direkte `PackageReference` vor; das Paket erscheint nur transitiv im Paketgraph (siehe [Paketgraph](paketgraph.md)).