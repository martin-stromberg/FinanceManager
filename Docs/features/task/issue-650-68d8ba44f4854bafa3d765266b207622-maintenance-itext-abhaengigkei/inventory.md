# Bestandsaufnahme: iText-Abhängigkeit entfernen (Issue #650)

Ermittelt am 2026-12-06 auf Commit `527aaaf` (Branch `task/issue-650-68d8ba44f4854bafa3d765266b207622-maintenance-itext-abhaengigkei`, Stand „Backmerge from main to staging #647"). Bestandsaufnahme ohne Änderung am Produktivstand — es wurden ausschließlich Artefakte unter `docs/features/task/issue-650-68d8ba44f4854bafa3d765266b207622-maintenance-itext-abhaengigkei/` erzeugt.

## Kernergebnis

Die AGPLv3/kommerziell duallizenzierten Pakete `itext` und `itext.bouncy-castle-adapter` (9.8.1.1) werden **nirgends fachlich genutzt**. Die einzige echte iText-Referenz im C#-Produktivcode ist die using-Direktive `using iText.StyledXmlParser.Jsoup.Nodes;` in `SetupImportService.cs:16`, deren Namespace-Typen im Dateirumpf nicht verwendet werden. Der Entfernungspfad aus der Anforderung ist damit bestätigt und ohne Ersatzimplementierung möglich.

## Aktive iText-Vorkommen (Zusammenfassung)

| Ort | Art | Detail |
|---|---|---|
| `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj:22-23` | Direkte Paketreferenzen | `itext` + `itext.bouncy-castle-adapter` 9.8.1.1 |
| `FinanceManager.Web/FinanceManager.Web.csproj:60` | Direkte Paketreferenz | `itext.bouncy-castle-adapter` 9.8.1.1 |
| `FinanceManager.Tests/FinanceManager.Tests.csproj:14` | Direkte Paketreferenz | `itext.bouncy-castle-adapter` 9.8.1.1 |
| `FinanceManager.Infrastructure/Setup/SetupImportService.cs:16` | using-Direktive | `using iText.StyledXmlParser.Jsoup.Nodes;` — ohne Typverwendung (alle 18 öffentlichen Typnamen des Namespaces tokenbasiert geprüft: 0 Treffer) |
| `FinanceManager.Web/Components/Pages/Legal.razor:30-31` | Drittkomponentenliste | Einträge für beide Pakete |
| `.github/dependabot.yml:40` | Kommentar | `itext` als Gruppierungsbeispiel |
| Transitive Pakete | Paketgraph | `itext.commons` 9.8.1.1, `BouncyCastle.Cryptography` 2.7.0 — Lizenz der drei itext-Pakete laut Nuspec AGPL (`https://www.gnu.org/licenses/agpl.html`) |

Nicht betroffen (false positives / historisch):

- `FinanceManager.Web/Services/Help/HelpContentRenderer.cs:89` — `IText` ist hier **AngleSharp.Dom.IText** (AngleSharp 1.11.0 bereits referenziert), kein iText-Bezug.
- `.github/upgrades/scenarios/new-dotnet-version_5399b1/assessment.md:82-83` — historisches Upgrade-Dokument, wird nicht verändert.
- Substring-Treffer in „Freitext" (deutsches Wort) sind keine Referenzen.

## Betroffene Verarbeitungseinheit im Detail

`SetupImportService` (globaler Namespace, `public sealed`, `FinanceManager.Infrastructure/Setup/SetupImportService.cs`) implementiert `ISetupImportService` und importiert NDJSON-Backups (Version 3) mit ID-Remapping. Registrierung scoped in `ServiceCollectionExtensions.cs:115`; Aufrufer sind `BackupService.ApplyAsync` (`BackupService.cs:323-340`) und `AutoInitializationService` (`AutoInitializationService.cs:147-164`). Die Klasse hat keinerlei fachliche Abhängigkeit zu iText — die zu entfernende using-Direktive ist funktionslos.

Die vorhandene produktive PDF-Verarbeitung (`PdfStatementFile`) basiert auf `UglyToad.PdfPig` (`PdfPig` 0.1.16), nicht auf iText — ein Ersatzbedarf entsteht durch die Entfernung nicht.

## Testbaseline (Ausgangszustand)

| Suite | Ergebnis |
|---|---|
| `dotnet restore` / `dotnet build -c Debug` | erfolgreich (Exit 0; 59 vorhandene xUnit-Warnungen, NU1510-Hinweise — kein iText-Bezug) |
| Unit-Tests `FinanceManager.Tests` | **3156/3156 bestanden** |
| Integrations-Tests `FinanceManager.Tests.Integration` | **203/203 bestanden** (inkl. aller `ApiClientBackupsTests`) |
| Node-Release-Tests | **26/26 bestanden** |
| E2E-Tests `FinanceManager.Tests.E2E` | **272/273 bestanden** — einziger Fehler ist der bereits vorhandene, nicht iText-bezogene `BudgetReportBackNavigationPlaywrightTests`-Fehler (Details in [inventory/tests.md](inventory/tests.md)) |

Die backup-/importrelevanten Testklassen (`SetupImportServiceTests`, `BackupRestoreCoverageTests`, `BackupServiceTests` u. a.) sind vollständig grün und in [inventory/tests.md](inventory/tests.md) einzeln aufgelistet. Exakte Kommandos, Exit-Codes, trx- und Coverage-Dateien liegen in [inventory/test-results/](inventory/test-results/).

## Querschnitt

Es liegt keine Konventionänderung vor: Die Entfernung betrifft eine nicht genutzte Abhängigkeit und erfordert kein Muster, das an anderen Stellen nachgezogen werden müsste. Die repoweite Suche ist in [inventory/itext-references.md](inventory/itext-references.md) dokumentiert; ein eigenes Querschnittsdokument entfällt.

## Detaildokumente

| Dokument | Inhalt |
|---|---|
| [inventory/itext-references.md](inventory/itext-references.md) | Repoweite, tokenbasierte Suche aller `itext`/`iText`-Vorkommen mit Einordnung (aktiv, lexikalisch, historisch) |
| [inventory/paketgraph.md](inventory/paketgraph.md) | Direkte/transitive Paketreferenzen aller Projekte, Lizenznachweise, Fehlen von `packages.lock.json` |
| [inventory/interfaces.md](inventory/interfaces.md) | `ISetupImportService`-Vertrag, Implementierung, Registrierung |
| [inventory/logic.md](inventory/logic.md) | `SetupImportService`-Methodeninventar, iText-Bezugsprüfung, `PdfStatementFile` (PdfPig), `HelpContentRenderer`-Klärung |
| [inventory/tests.md](inventory/tests.md) | Testumgebung, Baseline-Ergebnisse, backup-/importrelevante Testmethoden im Einzelnen, bekannte vorhandene Abweichungen |
| [inventory/test-results/](inventory/test-results/) | Maschinenlesbare Nachweise: Kommandos, Exit-Codes, Logs, trx, Coverage |
