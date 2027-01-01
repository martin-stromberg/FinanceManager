# AGENTS.md

Diese Datei beschreibt Prinzipien, die bei der Implementierung neuer Features in diesem Projekt zwingend zu beachten sind. Sie ist die einzige verbindliche Quelle für Repository-, Struktur- und Programmierrichtlinien, unabhängig vom KI-Anbieter. Die README bleibt Projekteinstieg.

## Backup-Vollständigkeit bei neuen Datenbankfeldern

Jedes neue persistierte Feld muss im Benutzer-Backup enthalten sein, und alte Backups müssen weiterhin eingelesen werden können:

- **Neues Feld an einer bestehenden Entität:** In den `*BackupDto`-Record der Entität (z. B. `Account.AccountBackupDto`) sowie in `ToBackupDto()` und `AssignBackupDto()` aufnehmen. Neue DTO-Parameter erhalten immer einen Default-Wert (z. B. `bool SecurityProcessingEnabled = true`), damit die Deserialisierung alter Backups ohne dieses Feld nicht fehlschlägt.
- **Neue Entität bzw. Collection:** In `BackupService.BuildBackupDataAsync` exportieren und in `SetupImportService` mit `TryGetProperty`-Guard importieren (fehlende Sektion = leere Liste). Neue Sektionen werden **nicht** in `RequiredDataProperties` aufgenommen, da die Schema-Validierung alter Backups sonst fehlschlägt.
- **Absicherung:** Änderungen durch Backup/Restore-Tests belegen (siehe `FinanceManager.Tests/Infrastructure/*Backup*Tests.cs`).

## Benutzerbezug der Datensätze

- Jeder benutzereigene Datensatz trägt `OwnerUserId`, der im Konstruktor gesetzt wird (`Guards.NotEmpty`).
- Alle Abfragen filtern serverseitig auf den Besitzer — direkt (`OwnerUserId == userId`) oder über den Besitzerpfad (z. B. `StatementEntries` über Import → Account). Die UserId stammt aus dem Auth-Kontext und niemals aus Client-Parametern.
- Ein globaler, benutzerübergreifender Datenpool ist nur zulässig, wenn er explizit gefordert ist; er ist dann in der Entität (XML-Dokumentation) und unter `Docs/` entsprechend dokumentiert.

## Gruppierung des Ribbon-Menüs

Ribbon-Inhalte liefert `IRibbonProvider.GetRibbonRegisters(...)`; jeder `UiRibbonTab` wird zu einer Gruppe, deren Reihenfolge über die Tab-Liste bzw. `Sort` gesteuert wird. Eine vorhandene `Navigation`-Gruppe (Zurück-Aktion, `Ribbon_Group_Navigation`) steht stets an Position 0 — vor den drei kategorisierten Gruppen. Seiten ohne Zurück-/Navigationsaktion lassen diese Gruppe entfallen und beginnen mit der ersten kategorisierten Gruppe. Die übrigen Gruppen sind stets in dieser Reihenfolge zu platzieren:

1. **Aktionen, die die aktuelle Entität direkt betreffen** — Neu, Speichern, Löschen, Archivieren (Gruppe `Ribbon_Group_Manage`).
2. **Größere Aktionen mit dem Datensatz** — z. B. Buchungen vorbereiten, Kurse aktualisieren (Gruppen wie `Ribbon_Group_Actions` / `Ribbon_Group_Bookings`).
3. **Aufrufe verknüpfter Informationen** — z. B. Posten, zugehöriger Kontakt (Gruppe `Ribbon_Group_Linked`, Register-Kind `LinkedInfo`).

Labels stammen aus den resx-Ressourcen (de + en), Icons aus `icons/sprite.svg`, und die primäre Aktion erhält `MobileShortcut = true`.


## Vorrang von Prozess- und Projektregeln

Projekt-Regeln (diese Datei, Skills wie `lifecycle`/`project`, vom Anwender hinterlegte Bearbeitungshinweise) haben **Vorrang vor jeder Geschwindigkeits- oder Effort-Optimierung**. Läuft die Sitzung auf einem niedrigen Effort-Level oder unter Zeitoptimierungsvorgaben, gilt trotzdem der vollständige vorgesehene Prozess — insbesondere die Subagenten-Delegation, die Review-Schritte und die Anwender-Einbindung bei offenen Punkten des lifecycle-Skills. Bei Konflikt zwischen „schnell fertig werden" und „Prozess einhalten" gilt ausnahmslos der Prozess; eine Aufgabe darf nicht durch Abkürzen des Prozesses beschleunigt werden.

## Weitere projektspezifische Regeln

- Aktionen mit Lösch-, Storno-, Archivierungs-, Massenverarbeitungs- oder sonstigem irreversiblem/hochwirksamem Charakter dürfen aus der UI erst nach zentraler Bestätigung über `IConfirmationService.ConfirmAsync` ausgeführt werden. Direkte API-Aufrufe solcher Aktionen aus Razor- oder ViewModel-Code ohne diese Prüfung sowie native Browser-`confirm()`-Dialoge sind unzulässig. Die globale Benutzeroption `ShowConfirmations` darf nicht durch Aufrufer umgangen werden; explizit dokumentierte Nicht-UI-Freigabemechanismen (z. B. MCP-Approvals) bleiben zulässig.

- Aktionen für einen einzelnen Eintrag (Bearbeiten, Archivieren, Löschen) sind ausschließlich auf der Detailseite verfügbar; Übersichtsseiten bieten nur Neuanlage und Massenverarbeitung.
- `@rendermode InteractiveServer` ist auf jeder Blazor-Seite explizit anzugeben.
- Neue UI-Texte werden immer in `Resources/*.resx` für de und en gepflegt — keine hartkodierten Strings.
- EF-Migrationen werden nur per `dotnet ef migrations add <Name>` erzeugt (Developer PowerShell), niemals manuell geschrieben.
- Neue Enum-Mitglieder sind in `EnumCoverageTests` zu ergänzen — der Test assertiert die vollständige Memberliste und schlägt sonst fehl.
- Interne Links und Assets niemals root-absolut referenzieren: `href="/…"`, `src="/…"`, `NavigateTo("/…")`, `fetch("/…")`, `url(/…)` und `window.location`-Zuweisungen werden vom Browser stets gegen die Domain-Wurzel aufgelöst und ignorieren `<base href>` und `UsePathBase()` (Reverse-Proxy-Unterordner). Interne Ziele werden relativ angegeben (`href="list/accounts"`, `NavigateTo("card/contacts/{id}")`, `fetch("api/…")`); die Präfix-Auflösung übernimmt das dynamische `<base href>` aus `Request.PathBase` (`App.razor`). Ausnahmen: serverseitig erzeugte URLs mit explizitem `Request.PathBase` (z. B. `AuthenticationRedirectMiddleware`) sowie Routing-Deklarationen (`@page`, Endpoint-Mappings).
- Diese Fehlerklasse trat bereits zweimal auf (Fixes `0890dd16`/`23898593`/`0ba3b200`, Rückfall durch Redesign PR #591) — bei neuem oder umgebautem UI-Markup sind die genannten Stellen aktiv gegenzuprüfen; der Guard-Test `RazorRootAbsolutePathTests` lehnt root-absolute `href`/`src`-Literale in `*.razor` ab.

## Projektstruktur und Ablagekonventionen

Pfadkürzel `Domain/`, `Application/`, `Infrastructure/`, `Shared/` und `Web/` stehen jeweils für die Rootprojekte `FinanceManager.<Name>/`; unqualifizierte Unterpfade beziehen sich auf das in der Zeile genannte Projekt.

**Verbindlichkeit:** Neue und geänderte Artefakte müssen diesen Regeln entsprechen. Änderungen an abweichenden Bestandsartefakten benötigen entweder eine freigegebene Konsolidierung oder eine ausdrücklich dokumentierte Ausnahme. Eine Ausnahme nennt ID, betroffenen Bereich, Grund, genehmigenden Issue-Kommentar und Prüfanlass/Review-Zeitpunkt. Strukturausnahmen dürfen nicht aus einer beschreibenden README oder historischen Planung abgeleitet werden. Der monatliche Architekturreview prüft neue Drift und fällige Ausnahmen gegen diesen Abschnitt. Implementierungs- und Code-Reviews benennen betroffene Regeln/Ausnahme-IDs.

| Artefaktart | Verbindlicher Zielort und Benennung |
|---|---|
| Solution/Projekte | Die Solution liegt als `FinanceManager.sln` im Root. Neue Produktbibliotheken gehören nach `FinanceManager.<Verantwortung>/` mit gleichnamiger `.csproj`; neue Werkzeuge nach `tools/FinanceManager.<Werkzeug>/`. Neue Projektgrenzen benötigen eine Architekturentscheidung; ein Namespace darf nicht als punktgetrenntes Ersatzverzeichnis neben einem vorhandenen Projekt angelegt werden. |
| C#-Typen | Neue Typdateien heißen `<Typname>.cs` (PascalCase); Interfaces `I<Name>.cs`. Namespaces folgen Projekt und Fachbereich. Partielle Typen dürfen `<Typ>.<Bereich>.cs` heißen. Neue selbständige Typen erhalten eigene Dateien; eingebettete Backup-Records und unmittelbar zugehörige kleine Vertragstypen dürfen beim besitzenden Typ verbleiben, wenn dies im Review begründet ist. Generierte Dateien folgen dem Generator. |
| Entities/Value Objects/Domainlogik | Neue fachliche Typen gehören nach `FinanceManager.Domain/<Fachbereich>/`; gemeinsame Basistypen in den Domain-Root. Neue fachliche Enums liegen beim Fachbereich als `<Name>.cs`. Bestehende Sammeldateien bleiben nur gemäß Ausnahme bestehen. Backup-Records dürfen wie bisher in der Entität liegen; die Backup-Vollständigkeitsregel bleibt verbindlich. |
| DTOs/Clients | Neue öffentliche, schichtübergreifende API-Verträge gehören nach `FinanceManager.Shared/Dtos/<Fachbereich>/` und heißen `<Name>Dto`, `<Name>Request` oder `<Name>Response`. Neue Client-Operationen ergänzen `Shared/IApiClient.cs` und `Shared/ApiClient.<Bereich>.cs`. Rein interne Transport-/Hilfstypen bleiben in der besitzenden Schicht beim Feature (z. B. Help-Suchindex-DTOs), ohne neue öffentliche Shared-Abhängigkeit zu erzwingen. |
| Services | Neue Use-Case-Verträge/Anwendungslogik gehören nach `Application/<Fachbereich>/`, neue Persistenz-/Anbieterimplementierungen nach `Infrastructure/<Fachbereich>/`; Services heißen `<Name>Service`, Schnittstellen `I<Name>Service`, spezialisierte Provider/Executor/Worker entsprechend ihrer Rolle. UI-/Hostdienste gehören nach `Web/Services/<Bereich>/`; hosttechnische Middleware nach `Web/Infrastructure/<Bereich>/`, MCP-Transport nach `Web/Mcp/<Bereich>/`. Keine EF-Persistenz unter Web/Data neu anlegen. |
| Controller/Mapping | Neue HTTP-Controller gehören nach `FinanceManager.Web/Controllers/<Name>Controller.cs`; reine Abbildungen nach `<besitzendes Projekt>/Mappings/<Name>Mapper.cs`. Host-Endpunktlogik bleibt in Web, fachliche Logik in Application/Domain. |
| Persistenz/Migrationen/Daten | Der bestehende `Infrastructure/AppDbContext.cs` bleibt Einstieg. Neue Hauptkontext-Migrationen gehören nach `Infrastructure/Migrations/`. Migrationen einer bestehenden separaten Linie bleiben in deren vorhandenem Pfad `Infrastructure/Data/Migrations/Identity/`; vor Erstellung ist der tatsächlich zugehörige DbContext anhand der Metadaten zu bestimmen. Erzeugen ausschließlich mit `dotnet ef migrations add <ShortDescription> --context <Context> --output-dir <Ziel>`; Zeitpräfix/Designer/Snapshot erzeugt EF, nicht manuell umbenennen. Neue hostbezogene statische Datendateien gehören nach `Web/Data/<Name>.json`. |
| Razor-Seiten/Komponenten | Neue routbare Seiten gehören nach `Web/Components/Pages/<Fachbereich>/<Name>.razor`; ausschließlich dort verwendete Unterkomponenten dürfen daneben liegen. Wiederverwendbare Komponenten gehören nach `Web/Components/<Fachbereich>/`, Layouts nach `Components/Layout/`. Dateiname PascalCase; Code-behind `<Name>.razor.cs`, isolierte Styles `<Name>.razor.css` direkt daneben. `Components/App.razor`, Routing-/Importdateien bleiben technische Einstiege. Kein neuer Bereich unter `Web/Shared/`. |
| ViewModels | Neue UI-Zustandsmodelle gehören nach `Web/ViewModels/<Fachbereich>/<Name>ViewModel.cs`; gemeinsame Basen/Verträge nach `ViewModels/Common/`. Präsentationszeilen/-werte dürfen `<Name>ListItem`/`<Name>Settings` heißen. Keine neuen fachlichen ViewModels im Projektroot. |
| Ressourcen | Neue lokalisierte Texte gehören nach `Web/Resources/<Bereich>/<Name>.de.resx` und `.en.resx`, passend zum Localizer/Marker und Namespace. Neutrale Ressourcen sind nur für bewusstes Fallback/Marker zulässig. Keine Umbenennung bestehender Ressourcen ohne Bindungsprüfung. |
| Assets/Styles | Neue JS-Module gehören nach `Web/wwwroot/js/<funktion-in-kebab-case>.js`, Icons nach `wwwroot/icons/` bzw. `icons/symbols/`. Globale/Bereichsstyles gehören nach `wwwroot/css/app.<Bereich>.css`, Dark-Overrides nach `theme.Dark.<Bereich>.css`; isolierte Styles stehen bei der Razor-Komponente. Keine doppelte Definition derselben Style-Verantwortung. `app.css`, `ribbon.css`, Manifest und Help-Frontend unter `wwwroot/help/{css,js}` sind explizite Einstiege. |
| Unit-/Komponenten-/Guardtests | Neue Tests gehören nach `FinanceManager.Tests/<Quellprojektkurzname>/<Quell-Unterpfad>/<Typ>Tests.cs`, z. B. `Domain/Contacts/ContactMatcherTests.cs` oder `Web/Components/…`. Querschnittsguards nach `FinanceManager.Tests/Architecture/`, Hilfen nach `TestHelpers/`. Bestehende fachliche/technische Ordner sind eine dokumentierte Baseline; keine Massenumzüge. Methoden folgen dem Testnamenmuster der allgemeinen Programmierrichtlinien. Eine Klasse darf mehrere fachlich zusammengehörige Querschnittsaspekte prüfen. |
| Integration/E2E | Neue Integrationstests gehören nach `FinanceManager.Tests.Integration/<Bereich>/<Name>Tests.cs`, API-Client-Tests nach `ApiClient/`, gemeinsame Hilfen nach `Infrastructure/`. Neue E2E-Fälle gehören nach `FinanceManager.Tests.E2E/Tests/<Bereich>/<Name>Tests.cs`, Browserhilfen nach `Helpers/`, Host-/Fixturecode nach `Infrastructure/`. Fixtures/Testdaten liegen im jeweiligen Testprojekt unter `TestData/<Bereich>/` und werden gezielt eingebunden. |
| Skripte und Skripttests | Neue aufrufbare Helfer gehören nach `scripts/<Bereich>/<zweck-in-kebab-case>.<ext>`; einfache repositoryweite Release-/Audit-Helfer dürfen direkt unter `scripts/` liegen. Neue Node-Tests heißen `<Name>.test.mjs` beim Skript; Tests von Web-JS erhalten dort einen gleichnamigen funktionalen Test. Python-Neuanlagen verwenden ebenfalls kebab-case im Dateinamen. Node-Unterprojekte behalten ihre lokalen Manifeste/Lockfiles. |
| Tools | Neue ausführbare .NET-Entwicklungswerkzeuge gehören nach `tools/FinanceManager.<Name>/`; Build-/Compile-Verlinkungen sind im Projekt explizit und im Review nachvollziehbar zu halten. Generierter Code gehört nach `obj/`, Ausgaben nach einem ignorierten `artifacts/`, nicht zu Quelltexten. |
| Doku/Lifecycle | Neue Anwenderhilfe gehört nach `Docs/help/<thema-in-kebab-case>/`, Betrieb/Architekturpflege nach `Docs/maintenance/<thema>.md`, Designbelege nach `Docs/design/`, Screenshots nach `Docs/screenshots/`. Neue Featurebelege gehören nach `Docs/features/<branchname>/`, Projektbelege nach `Docs/projects/<branchname>/` mit den vom jeweiligen Prozess verlangten Dateinamen (`requirement.md`, `plan.md`, `project-plan.md` usw.). Schrägstriche im Branchnamen bleiben Pfadsegmente. Dauerhafte Konzepte dürfen nach `Docs/planung/<thema>/`, müssen aber vom zugehörigen Projektbeleg referenziert sein. Großschreibung `Docs` ist verbindlich. |
| Root und Konfiguration | Neue Rootdateien sind nur für Solution-/Tool-Einstiege oder etablierte Repositorydokumente zulässig: AGENTS, README, CONTRIBUTING, CI-CD, CHANGELOG, LICENSE sowie `.git*`, `global.json`, `Directory.Build.props`, `NuGet.config`, Node-Manifeste/Lockfile, `release.config.js`. Neue fachliche Doku gehört unter Docs. App-Konfiguration nach `Web/appsettings[.<Environment>].json`, Entwicklungsprofile nach `Web/Properties/`; keine Secrets oder lokalen Laufzeitzustände versionieren. Neue Änderungsnotizen werden gemäß Releaseprozess in CHANGELOG bzw. Docs/RELEASE_NOTES gepflegt. Ausdrücklich freigegebene Ausnahme: `changes.log` bleibt die kumulative Historie seit Einführung, gepflegt durch Lifecycle `update-docs`; Release Notes beschreiben separat die Änderungen relativ zur aktuellen Releaseversion. Darüber hinaus keine weitere parallele Chronik eröffnen. |
| CI/Release/Hooks | Neue Workflows nach `.github/workflows/<zweck>.yml`, wiederverwendbare Actions nach `.github/actions/<zweck>/action.yml`, Security-Ausnahmen nach `.github/security/`, Hooks/Installer nach `.githooks/`. Namen kebab-case; bestehende technisch vorgegebene Namen bleiben erhalten. Upgradeprotokolle dürfen unter `.github/upgrades/scenarios/<szenario>/` liegen. |
| external und Ausgaben | Neue Lieferantenpakete gehören nur nach eigener Freigabe nach `external/<Paketname>/<Paketname>.<Version>.nupkg`. Quellen/Versionen nicht unabhängig von NuGet-/Releaseabhängigkeiten ändern. `.git`, bin/obj, node_modules und Test-/Buildausgaben sind keine Strukturdrift des Quellbestands; versehentlich versionierte Ausgaben sind gesondert zu melden und nach Freigabe zu entfernen. Kuratierte Testbaselines/Designinventare sind zulässige Belege, keine beliebig zu löschenden Ausgaben. |

## Migration und Freigabe (Issue #706)

Am 19.12.2026 hat der Repository-Inhaber [im Bearbeitungsdialog (Freigabeprotokoll)](https://github.com/martin-stromberg/FinanceManager/issues/706#issuecomment-7872462992) die Migration von AGENT.md nach AGENTS.md und die Übernahme der Copilot-Regeln freigegeben. Die alten Regeldateien entfallen. Historische Lifecycle-Belege und Änderungsprotokolle dürfen die damaligen Namen enthalten; aktuelle Dokumentation verweist auf AGENTS.md.

Freigegeben sind R, E1–E7 und K1–K3 in einem gemeinsamen PR gegen staging mit getrennten Commits. Dieses Bootstrap-Issue wird bis zum Abschluss bewusst ohne Lifecycle-Skill bearbeitet. Automatisierte Strukturprüfungen und die Monatsreview-Erweiterung gehören zum bestehenden Issue #707 und sind hier nicht umzusetzen. Größere Umzüge benötigen eigene Freigaben; Folge-Issues: [UI/Assets #711](https://github.com/martin-stromberg/FinanceManager/issues/711), [Testablage #712](https://github.com/martin-stromberg/FinanceManager/issues/712), [Dokumentation/Metadaten #713](https://github.com/martin-stromberg/FinanceManager/issues/713).

## Dokumentierte Strukturausnahmen

Die folgenden Ausnahmen E1–E7 wurden mit dem Vorschlag zu Issue #706 freigegeben. Sie gelten für den vorhandenen Bestand; neue Artefakte folgen der Konvention. Beim Prüfanlass muss eine Ausnahme erneut bestätigt oder eine Konsolidierung freigegeben werden. S/M/L bezeichnen den geschätzten Konsolidierungsaufwand.

| ID / Bereich | Behandlung | Aufwand | Grund, Abhängigkeiten und Prüfanlass |
|---|---|---|---|
| E1 — bestehende Komponenten direkt in Components/Pages | Bestandsausnahme statt UI-Umzug; neue gemeinsame Komponenten in Components/<Bereich>. | M für Umzug, S für Ausnahme | Razor-Namespaces/_Imports, Tests, CSS/JS und Links. Grund: Regressions-/Konfliktrisiko; prüfen beim nächsten Umbau des jeweiligen UI-Bereichs. |
| E2 — beide Infrastructure-Migrationspfade | Historische Linien belassen, keine Umbenennung/Verlagerung. | L für Konsolidierung | Context-/Snapshot-/Migrations-IDs, existierende Datenbanken. Grund: Schemahistorie stabil halten; prüfen bei geplanter DbContext-/Migrationsarchitekturänderung. |
| E3 — verbleibende historische Testablage | [Baselineinventur #712](https://github.com/martin-stromberg/FinanceManager/issues/712#issuecomment-7874294076) abzüglich der unten kumulativ aufgeführten 16 Umzüge (E3-01 bis E3-06); neue Tests nach kanonischer Zuordnung. | L für Gesamtumzug | Restbereiche, Gründe und Prüfanlässe siehe E3-Präzisierung. [Schriftliche Paketfreigabe](https://github.com/martin-stromberg/FinanceManager/issues/712#issuecomment-7874443268); Namespaces und Projektverweise bleiben erhalten. Die offene E2E-Abnahme von Draft #728 bleibt bestehen. |
| E4 — `Domain/Enums.cs`, Rootdienste Application, `ViewModels/ViewModelBase.cs`, Rootfactory/-hilfen | Bestand belassen; keine unbelegte Zusammenlegung von Basistypen. | M | Semantik-/DI-/Namespaceprüfung nötig. Grund: struktureller Name beweist keine Redundanz; prüfen beim fachlichen Umbau des betroffenen Typs. |
| E5 — bestehende CSS-Verteilung/Ressourcen | Globale/isolierte CSS- und Localizer-Struktur ausdrücklich zulassen. | M für Umzüge | CSS-/CSP-/Ressourcenprüfungen, Localizer-Bindungen. Grund: stabile CSS-/Ressourcenbindungen; prüfen beim nächsten Umbau des betroffenen Bereichs. |
| E6 — 15 direkte `Docs/features/*tasks.md`, 18 Dateien unter `Docs/features/fix-security-450-461/`, gepflegte `Docs/planung/mcp-integration/`, `changes.log` | Historische Direktdateien und fix-security-Baseline bleiben erhalten; Repository-Maintainer prüfen sie bei Änderungen im jeweiligen Bereich oder im regulären Architekturreview. MCP-Verantwortliche pflegen Konzepte bei relevanten MCP-Änderungen. Lifecycle-/Projektprozesse verwalten aktive Belege bis zu ihren Abschlussprüfungen. | M bei späterer Konsolidierung | Provenienz und gepflegte Konzepte; initiale Bereinigung gemäß #713 durchgeführt: [Nachweis](Docs/maintenance/documentation-metadata-cleanup-results.md). Regulärer Architekturreview prüft verbleibenden Umfang und Zuständigkeit; kein Sondertermin. `changes.log` pflegt Lifecycle `update-docs` als kumulative Historie; der Releaseprozess pflegt versionsrelative Release Notes. Diese ausdrücklich freigegebene Unterscheidung ist die Ausnahme vom Verbot zusätzlicher paralleler Chroniken. |
| E7 — `external/`, Help-Tool-Quellverlinkungen, lokale Node-Unterprojekte | Dokumentierte technische Ausnahmen, keine Konsolidierung in diesem Issue. | L für Entkopplung | NuGet-/Lieferantenquelle, Buildreihenfolge, Help-Publish, Paketlockfiles. Grund: explizite technische Kopplung; Prüfung bei Paketwechsel bzw. Help-Build-/Werkzeugänderung. |

Nach [Freigabe der Entscheidungsvorlage zu #711](https://github.com/martin-stromberg/FinanceManager/issues/711#issuecomment-7873021982) wurden QuickEdit nach `Web/Components/StatementDrafts/` und die klassischen Scripts auth.js/scroll.js nach `Web/wwwroot/js/` konsolidiert. Erst nach erfolgreichem Solution-Build, 94 Unit-/Guardtests, 79 Integrationstests, allen 321 E2E-Fällen und zusätzlichem Root-/PathBase-Asset-Smoke wurden ausschließlich diese Teilbereiche aus E1/E5 entfernt. [Nachweise](Docs/maintenance/ui-asset-consolidation-results.md). Die übrigen Pages-Komponenten sowie CSS-/Localizer-/Ressourcenverteilungen bleiben ausdrücklich ausgenommen; eine ES-Modul-Umstellung ist separat in [#715](https://github.com/martin-stromberg/FinanceManager/issues/715) zu entscheiden.

### E3-Präzisierung – kumulativer Stand (Issue #712)

E3-01, E3-02, E3-03, E3-04 und E3-06 sind bereits in staging integriert. Der Repository-Inhaber beauftragte am 20.12.2026 die Konfliktauflösung in #728; dieser PR ergänzt ausschließlich die freigegebenen E3-05-Umzüge. Die ursprüngliche [Paketfreigabe](https://github.com/martin-stromberg/FinanceManager/issues/712#issuecomment-7874443268) gilt unverändert. #728 bleibt Draft mit offener E2E-Abnahme; die strukturelle Restbestandsbeschreibung ist keine fachliche Abnahme oder Mergefreigabe.

| Paket | Bisheriger Pfad | Kanonischer Pfad |
|---|---|---|
| E3-01 | `FinanceManager.Tests/Services/ConfirmationServiceTests.cs` | `FinanceManager.Tests/Web/Services/ConfirmationServiceTests.cs` |
| E3-01 | `FinanceManager.Tests/Services/KpiLocalStorageCacheTests.cs` | `FinanceManager.Tests/Web/Services/KpiLocalStorageCacheTests.cs` |
| E3-02 | `FinanceManager.Tests/Common/EnumCoverageTests.cs` | `FinanceManager.Tests/Architecture/EnumCoverageTests.cs` |
| E3-02 | `FinanceManager.Tests/Web/RazorRootAbsolutePathTests.cs` | `FinanceManager.Tests/Architecture/RazorRootAbsolutePathTests.cs` |
| E3-03 | `FinanceManager.Tests.Integration/HelpEndpointAuthorizationIntegrationTests.cs` | `FinanceManager.Tests.Integration/Help/HelpEndpointAuthorizationIntegrationTests.cs` |
| E3-03 | `FinanceManager.Tests.Integration/HelpSecurityMiddlewareTests.cs` | `FinanceManager.Tests.Integration/Help/HelpSecurityMiddlewareTests.cs` |
| E3-04 | `FinanceManager.Tests.Integration/CspRenderTests.cs` | `FinanceManager.Tests.Integration/Csp/CspRenderTests.cs` |
| E3-04 | `FinanceManager.Tests.Integration/ReconnectModalRenderTests.cs` | `FinanceManager.Tests.Integration/Csp/ReconnectModalRenderTests.cs` |
| E3-04 | `FinanceManager.Tests.Integration/SecurityHeadersTests.cs` | `FinanceManager.Tests.Integration/Csp/SecurityHeadersTests.cs` |
| E3-05 | `FinanceManager.Tests.Integration/CspTestHelpers.cs` | `FinanceManager.Tests.Integration/Infrastructure/CspTestHelpers.cs` |
| E3-05 | `FinanceManager.Tests.Integration/McpIntegrationTestBase.cs` | `FinanceManager.Tests.Integration/Infrastructure/McpIntegrationTestBase.cs` |
| E3-05 | `FinanceManager.Tests.Integration/RemoteIpTestStartupFilter.cs` | `FinanceManager.Tests.Integration/Infrastructure/RemoteIpTestStartupFilter.cs` |
| E3-05 | `FinanceManager.Tests.Integration/TestJwtTokens.cs` | `FinanceManager.Tests.Integration/Infrastructure/TestJwtTokens.cs` |
| E3-05 | `FinanceManager.Tests.Integration/TestWebApplicationFactory.cs` | `FinanceManager.Tests.Integration/Infrastructure/TestWebApplicationFactory.cs` |
| E3-05 | `FinanceManager.Tests.Integration/TestWebApplicationFactoryConcurrencyTests.cs` | `FinanceManager.Tests.Integration/Infrastructure/TestWebApplicationFactoryConcurrencyTests.cs` |
| E3-06 | `FinanceManager.Tests.E2E/Infrastructure/SessionExpiryFixtureConfigurationTests.cs` | `FinanceManager.Tests.E2E/Tests/Infrastructure/SessionExpiryFixtureConfigurationTests.cs` |

Der verbleibende Bestand ist die vollständige [Einzelinventur zum Commit c89a260a](https://github.com/martin-stromberg/FinanceManager/issues/712#issuecomment-7874294076) **abzüglich genau dieser 16 bisherigen Pfade**. Diese kumulative Formel erhält auch die bereits integrierten Abzüge aus E3-01/02/03/04/06. Bereits kanonische Inventurzeilen begründen keine weitere Migrationspflicht. Dateiinhalt, Namespace, Typen, Assertions, Testdaten und Assembly-/Projektzuordnung der aufgeführten Dateien bleiben unverändert.

- **Unit-/Komponentenbestand:** übrige historische Fach-/Technikordner und abweichende Quellunterpfade der Unit-Inventur, insbesondere mehrdeutige Budget-/MCP-/Report-/ViewModel- und ApiClient-Partial-Zuordnungen. Grund: fachliche Verantwortung bzw. Nutzen eines Umzugs einzeln prüfen; Prüfanlass: Umbau der jeweiligen Suite oder gesondertes Migrationspaket.
- **Integration-Root:** `AttachmentDownloadAuthorizationIntegrationTests.cs`, `AuthRateLimitingTests.cs`, `CookieCsrfProtectionTests.cs`, `E2ESwitchesProductionTests.cs`, `McpAccountsManageTypeChangeTests.cs`, `McpEndpointTests.cs`, `McpPostingReverseEndToEndTests.cs`, `McpSavingsPlanLinkTests.cs`, `McpSecuritiesAnalysisTests.cs`, `McpStatementDraftContactAmbiguityTests.cs`, `UpdateControllerIntegrationTests.cs`, `WellKnownEndpointIntegrationTests.cs`. Grund: verbleibende fachliche HTTP-/Hostfälle; Prüfanlass: Umbau des jeweiligen Bereichs oder gesondertes Migrationspaket. Die gemeinsamen Integrationshilfen und ihre Concurrency-Tests liegen unter `Infrastructure/`. `GlobalUsings.cs` bleibt Projekteinstieg.
- **Gemeinsame Hilfen und Daten:** Unit-`TestHelpers/`, Datenfabriken in `Budget/Domain/`, `Statements/`, `Updates/` und `TestHelpers/` sowie beide JSON-Baselines unter `Web/Security/` bleiben bestehen. Grund: Integration→Unit-Verweis, transitive E2E-Nutzung, `UpdateStatusTestData` außerhalb von TestHelpers und feste CSP-Baselinepfade; Prüfanlass: gesondert freigegebene Entkopplung oder Daten-/Guardmigration.
- **E2E:** vorhandene Bereiche unter `Tests/`, Browserhilfen und Host-Fixtures bleiben erhalten. Der Konfigurationsguard liegt nun unter `Tests/Infrastructure/`. Gemischte Seederrollen unter `Helpers/` benötigen vor einem späteren Umzug eine Browser-/Host-/Testdatenentscheidung. Grund: Ablage allein beweist keine andere Verantwortung; Prüfanlass: Umbau der betroffenen Fixture bzw. gesondertes Datenpaket.

Keine Gesamtsuite-Migration. Neue Strukturautomatisierung und Monatsreview-Erweiterungen bleiben bei #707. Nachweise zu den bereits integrierten Teilpaketen: [Konsolidierungsbeleg](Docs/maintenance/test-layout-consolidation-results.md). Aktueller staging-Abgleich und weiterhin offene E2E-Abnahme von #728: [Konfliktauflösungsbeleg](Docs/maintenance/test-layout-e3-05-conflict-resolution.md).

## Allgemeine Programmierrichtlinien

Diese Richtlinien definieren konsistente, wartbare und sichere Standards für die Solution.

## 1. Allgemeine Grundsätze
- Sprache für Code, Kommentare und Commits: Englisch (UI-Texte lokalisiert via Ressourcen).
- Single Responsibility: Jede Klasse, Methode, Datei hat klaren Zweck.
- KISS / DRY / YAGNI konsequent anwenden.
- Defensive & intention‑revealing code (aussagekräftige Namen > Kommentare). Kommentare nur für Warum / Kontext / Randbedingungen.
- TODO und Ziel Kommentare verwenden um Absichten zu verdeutlichen.
- Führe eine Bestandsaufnahme der bestehenden Implementierung durch, bevor neue Dateien erstellt werden. Vermeide die Erstellung von doppelten Artefakten.

## 2. C# Konventionen
### 2.1 Naming
- PascalCase: Classes, Records, Interfaces (I prefix), Methods, Properties, Events.
- camelCase: Local variables, parameters.
- _camelCase: Private fields.
- CONSTANT_CASE: Nur für wirklich globale Konstanten (sonst readonly static PascalCase).
- Async-Methoden enden auf `Async`.

### 2.2 Stil & Struktur
- Immer geschweifte Klammern bei Kontrollblöcken (if/else/for/while/foreach/using) auch bei Einzelzeilen.
- Eine Anweisung pro Zeile; keine verketteten Zuweisungen.
- Guard Clauses statt tiefer Verschachtelung.
- Keine magischen Zahlen/Strings: Konstanten, Enums oder konfigurierte Optionen.
- Max. Methodenlänge: thematisch sinnvolle Einheit (Richtwert < 40 Zeilen). Größere Blöcke extrahieren.
- Typdateien und eingebettete Typen richten sich nach „Projektstruktur und Ablagekonventionen“.
- Vermeide regions außer für umfangreiche partielle Klassen oder logisch gruppierte öffentliche API; kein Feingranular-Spam.
- Nullable Reference Types aktivieren (<Nullable>enable</Nullable> in allen csproj). Null-Handhabung explizit (ArgumentNullException / Optionals).
- immer `async`/`await` nutzen, wenn Datenbank‑ oder API‑Zugriffe stattfinden.
- Jeder Für jeden Befehlsblock (if, for, while, etc.) sind geschweifte Klammern zu verwenden, auch wenn der Block nur eine Anweisung enthält.

### 2.3 Dokumentation
- Öffentliche / geschützte APIs: XML-Dokumentation (Summary + param + returns + exceptions bei Bedarf).
- Interne / private nur bei nicht offensichtlicher Intention.
- Jede Klasse, in der ein IDisposable-Objekt erzeugt, ist für dessen Freigabe zuständig. Falls diese Verantwortung einmal an andere Objekte weitergegeben werden muss, muss dies in den Dokumentationskommentaren beschrieben sein.

### 2.4 Exceptions
- Domänenspezifische Fehler: Eigene DomainException (nicht für Control Flow missbrauchen).
- Throw früh (Fail Fast). Kein Swallowing stillschweigend. Catch nur zur: (a) Kontextanreicherung (wrap), (b) Mapping auf fachliche Reaktion, (c) Logging an Systemgrenzen.
- Middleware wandelt technische Exceptions in ProblemDetails.

### 2.5 Async / Parallel
- Async durchgängig bis Aufrufer (kein .Result / .Wait()).
- CancellationToken Parameter für IO-/DB-/externen Zugriff; konsequent weiterreichen.
- Keine Fire-and-Forget Tasks ohne Fehlerkanal – wenn nötig, über BackgroundService / Channel / Queue abstrahieren.

### 2.6 Dependency Injection
- Services klar trennen: Application (UseCases), Domain (reine Logik), Infrastructure (DB, APIs).
- Lifetime:
  - Singleton: Stateless / pure / Konfiguration.
  - Scoped: EF DbContext, Services mit Kontextabhängigkeit.
  - Transient: Kurzlebige Hilfsobjekte.
- Singletons injizieren keine Scoped/Transient direkt (Factory oder IServiceScopeFactory verwenden).
- Registriere Services als Singleton wenn mehrere Thread nur eine Verbindung zu einer Ressource herstellen sollen.
- Vermeide Benutzerkontexte in Singletons.
- Singletons dürfen keine Transient oder Scoped Services direkt injizieren. Nutze stattdessen ein Factory-Pattern oder Lazy-loading.

### 2.7 Ressourcen & IDisposable
- Der Ersteller eines IDisposable ist für Dispose verantwortlich (Ownership klar dokumentieren).
- `IAsyncDisposable` nutzen wo async Clean-up nötig.

### 2.8 Logging
- ILogger<T>. Provider zentral konfiguriert.
- Log-Level Guidance:
  - Trace/Debug: Entwicklungsdiagnostik.
  - Information: Geschäftsrelevante Events (Import abgeschlossen, Konto geteilt, Kursabruf gestartet/beendet). Nicht jede Service-Methode automatisch loggen → Vermeide Log Noise.
  - Warning: Erwartbare aber ungewöhnliche Zustände (Retry, Rate Limit nahe).
  - Error: Fehler, Operation abgebrochen.
  - Critical: System nicht funktionsfähig.
- Keine sensiblen Werte (Passwörter, vollständige Tokens, personenbezogene Volltexte) im Log.
- Nutze das ILogger<>-Interface für die Protokollierung.
- Jede öffentliche Methode eines Service sollte mit einem Informations-Log starten, der den Aufruf mit seinen Parametern protokolliert.
- Benutzerbezogene Daten sind in den Protokollen auf ein Minimum zu reduzieren und nur auszugeben, wenn sie dem Verständnis über den Programmablauf dienen.
- Try-Catch-Blöcke, die dem Abfangen unerwarteter Fehlerzustände dienen, sollen den Ausnahmefehler als Error protokollieren.
- Ausnahmefehler, die dem Ablauf der Geschäftslogik dienen brauchen nicht protokolliert sein und wenn, dann als Information oder Debug-Log.

### 2.9 Security & Secrets
- Keine Secrets im Code/Repo. Nutzung von User Secrets / Environment Variablen / Secret Store.
- Passwort-Hash: Argon2id (Fallback bcrypt mit cost >= 12). Kein Klartext, keine reversible Verschlüsselung.
- Eingaben validieren (FluentValidation oder DataAnnotations). Output-Encoding bei Rendering.
- Prinzip minimaler Rechte bei Konto-Sharing.

### 2.10 Daten / EF Core
- Separate DbContext pro Bounded Context falls nötig (vorerst einer).
- Keine Lazy Loading Proxies; explizite Includes oder projektion auf DTO.
- Standard: AsNoTracking für reine Leseabfragen.
- Migrationserzeugung und Dateinamen: siehe „Projektstruktur und Ablagekonventionen“.
- Transaktionen auf Service-/UseCase-Ebene bündeln.
- Concurrency-Tokens (RowVersion) wo parallele Aktualisierung kritisch.

### 2.11 DTO / Domain / ViewModel
- Domain Entities: Geschäftslogik + Invarianten (keine UI-Attribute).
- DTOs: API Contract (Request/Response), keine Navigation-Properties direkt exponieren.
- ViewModels: UI-spezifische Aggregation/State (Blazor / MAUI). Mapping über Mapper (manuell oder AutoMapper sparsam).

### 2.12 Internationalisierung
- Keine hartkodierten UI Strings in Komponenten / Services; Nutzung von resx Ressourcen pro Kultur (de, en). Fallback-Kette: User -> Browser -> de.
- Datums-/Zahlenformat via CultureInfo.CurrentUICulture.

### 2.13 Code Quality
- Roslyn Analyzer + StyleCop / EditorConfig aktivieren.
- `dotnet format` in CI.
- Cyclomatic Complexity beobachten; Refactoring bei Hotspots.

### 2.14 Performance
- Linq nur soweit nötig, keine überflüssigen ToList().
- Caching für häufige, unveränderte Abfragen (MemoryCache / Distributed). Invalidation klar definieren.

## 3. Unit Tests
### 3.1 Allgemein
- Framework: xUnit, Assertions: FluentAssertions, Mocking: bevorzugt Moq (oder NSubstitute).
- Testmethoden-Pattern: Arrange / Act / Assert (AAA) mit Leerzeilen trennen.
- Tests isoliert, deterministisch, kein externer I/O. Datenbank → InMemory / SQLite InMemory pro Test frisch.
- Naming: `<MethodName>_Should<Erwartung>_When<Umstand>()`.
- Testablage, Zuordnung und Querschnittstests richten sich nach „Projektstruktur und Ablagekonventionen“.
- Minimale, sinnvolle Assertions (meist 1 fachliche Kernaussage). Mehrfach Assertions nur wenn thematisch untrennbar.
- Vermeide die Verwendung von `Thread.Sleep` in Tests.
- Vermeide die Verwendung von `async void` in Testmethoden.
- Vermeide die Verwendung von `try-catch` in Testmethoden.
- Vermeide die Verwendung von `Console.WriteLine` in Testmethoden.
- Bei der Verwendung eines DbContext mit einer InMemory-Datenbank in Tests, stelle sicher, dass die Datenbank für jeden Test neu initialisiert wird, um Seiteneffekte zu vermeiden.
- Bei der Verwendung von DbContext mit einer InMemory-Datenbank in Tests, registriere den DbContext als Scoped in der Test-Setup-Methode, um sicherzustellen, dass jeder Test eine neue Instanz erhält.
- Füge XML-Kommentare zu Testmethoden hinzu, um deren Zweck und Verhalten zu dokumentieren. Halte die Kommentare minimal und fokussiert auf die jeweilige Methode.
- Bevorzuge explizite, fest codierte Mock-Daten (IReadOnlyList/arrays) in Tests statt programmgenerierter Mocks; deterministische GUIDs/Collections für weniger fehleranfällige Tests.

### 3.2 Coverage & Fokus
- Kritische Domain/Service Logik abdecken (Happy + Edge + Fehlerpfade).
- Kein künstliches 100% Ziel, Qualität > Quantität. Mindestziel initial 70% für Kern-Domain, evaluieren.

## 4. Projekttyp-spezifische Richtlinien

Folgend wrden projekttypische Strukturen und Konventionen für verschiedenste Arten von Projekte beschrieben. Nicht alle sind für das aktuelle Projekt relevant, aber sie bieten eine gute Grundlage für zukünftige Erweiterungen oder Projekte.

### 4.1 Blazor Server
- Ablageorte: siehe „Projektstruktur und Ablagekonventionen“.
- Razor Components schlank: UI Binding + minimale Orchestrierung. Business in Services / Domain.
- Code-Behind (.razor.cs) nur bei umfangreicher (> ~150 Zeilen) oder wiederverwendbarer Logik.
- Validierung: DataAnnotations + EditForm + ValidationSummary / ValidationMessage.
- JS Interop getrennt in dateibenannte .js Dateien pro Funktionalitätsblock.
- CSS-Ablage: siehe „Projektstruktur und Ablagekonventionen“.
- SignalR nur für tatsächliche Echtzeitbedarfe (Kursevents / KPI-Liveupdate).
- **@rendermode InteractiveServer muss explizit in jeder Blazor-Seite angegeben werden, auch wenn AddInteractiveServerRenderMode() beim Startup aufgerufen wird. Dies ist erforderlich für die korrekte Render-Mode-Auflösung.**

### 4.2 Web API (integriert im Blazor Projekt oder separat)
- Ablageorte: siehe „Projektstruktur und Ablagekonventionen“; neue Projekttypen benötigen eine Architekturentscheidung.
- Controller: Dünn (Parameter → DTO Validierung → Service → Ergebnis mapping). Kein Geschäftslogik-Duplikat.
- Konsistentes Fehlerformat: ProblemDetails.
- Global Exception Handling Middleware.
- Pagination/Filter/Sort Query Parameter: Standard (page, pageSize, sort, filter). Max pageSize begrenzen.
- Versionierung vorbereiten (z.B. URL oder Header) – optional initial.

### 4.3 .NET MAUI
- Ablageorte: siehe „Projektstruktur und Ablagekonventionen“; neue Projekttypen benötigen eine Architekturentscheidung.
- MVVM Pattern strikt (INotifyPropertyChanged). Keine direkte Logik in Code-Behind außer UI-spezifische Event-Wiring.
- Gemeinsame Logik via Shared/Domain Assemblies wiederverwenden.

## 5. Logging & Observability
- CorrelationId (RequestId) pro eingehendem API/Blazor Circuit Request propagieren.
- Strukturierte Logs (Serilog mit Enrichment: MachineName, Environment, UserId optional anonymisiert).
- Metriken (Prometheus/OpenTelemetry) perspektivisch; Events (Domain Events) debugbar.

## 6. Security & Privacy
- JWT (kurzlebig) + optional Refresh Token (Rotation). Blacklist bei Logout / Kompromittierung.
- Rate Limiting für Kurs-API und Auth Endpoints.
- Input Validation + Output Encoding (Razor AntiXSS standardmäßig, keine Raw HTML ohne Prüfung).
- GDPR: Lösch-/Anonymisierungspfad für Benutzerdaten (Owner-Löschung → Transfer oder Delete per Businessregel).

## 7. Internationalisierung (i18n)
- Ressourcenablage: siehe „Projektstruktur und Ablagekonventionen“.
- Fallback-Kette implementieren (siehe GR-012 im Anforderungskatalog).
- Keine Format-Strings ohne Kultur (nutze string.Format(CultureInfo.CurrentUICulture,...)).

## 8. Build & Qualitätssicherung
- EditorConfig erzwingt Formatierung; CI führt `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes` aus.
- Analyzers / Warning Level = TreatWarningsAsErrors (nach Stabilisierung).
- Abhängigkeiten regelmäßig prüfen (Dependabot / Renovate). Sicherheitsupdates bevorzugt.

## 9. Git & Branching (Empfehlung)
- main: stabile Releases.
- staging: Integrationszweig für Testversionen; alle Aufgaben-PRs richten sich gegen staging. main erhält Releases über den bestehenden Promotion-Prozess.
- feature/<kurz-beschreibung>, bugfix/<id>, hotfix/<id>.
- Conventional Commits: `feat:`, `fix:`, `refactor:`, `test:`, `docs:`, `chore:`.
- Pull Requests: Code Review Pflicht (min. 1 Approver), CI grün vor Merge.

## 10. Performance & Skalierung
- N+1 vermeiden (Explizite Includes / Projektion).
- Batch-Verarbeitung für große Imports (Streaming / Chunking > 1000 Zeilen).
- Caching invalidieren bei Schreiboperationen (Konto-/Posten-/Kursdaten) über schlanke Cache Keys.

## 11. Fehlerbehandlung
- Einheitliche Exception → ProblemDetails Mapping (Code, Title, Detail, TraceId).
- Domänenvalidierungen liefern aussagekräftige Fehlermeldungen (lokalisierbar).
- Retries (Polly) nur bei transienten Fehlern (HTTP 5xx, Timeout, Rate Limit) mit Exponential Backoff & Jitter.

## 12. Beispiel Service Skeleton
```csharp
public sealed class AccountImportService : IAccountImportService
{
    private readonly ILogger<AccountImportService> _logger;
    private readonly IImportStrategyResolver _strategyResolver;

    public AccountImportService(ILogger<AccountImportService> logger, IImportStrategyResolver strategyResolver)
    {
        _logger = logger;
        _strategyResolver = strategyResolver;
    }

    public async Task<ImportResult> ImportAsync(Stream file, string fileName, Guid accountId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(file);
        var strategy = _strategyResolver.Resolve(fileName);
        _logger.LogInformation("Starting import {FileName} for {AccountId} using {Strategy}", fileName, accountId, strategy.GetType().Name);
        return await strategy.ExecuteAsync(file, accountId, ct);
    }
}
```

## 13. Anti-Pattern (vermeiden)
- God Classes / Service mit gemischten Verantwortlichkeiten.
- Anemische Domain ohne Invarianten (Logik gehört nicht ausschließlich in Services, fachliche Regeln auch in Entities/ValueObjects platzieren).
- Statische Hilfsklassen mit verstecktem Zustand.
- Copy-Paste Mapping.
- Übermäßiges Logging jeder Kleinigkeit.
- Direktes Binden von EF Entities an UI.
- Verwendung von `async void` außer bei Event-Handlern.
- Verwendung von `.Result` oder `.Wait()` auf asynchronen Methoden.
- Kein manuelles Erstellen der EF-Datenbankmigrationsklasse. Benutze stets die Developer Powershell mit dem Befehl `dotnet ef migrations add <MigrationName>` um Migrationsklassen zu erstellen.
- Verwendung von `Thread.Sleep` in produktivem Code.

## 14. Offene Erweiterungen (künftige Ergänzungen)
- OpenTelemetry Tracing.
- Caching Layer Konkretisierung (Redis optional).
- Domain Events → Integration Events Architektur.
- Feature Flags (z.B. für neue Importformate).

## 15. Projektspezifisches
- Die Funktionalität der verschiedenen Bereiche muss einheitlich sein.
- Stammdatenverwaltungen bieten eine Übersichtsseite mit tabellarischer Auflistung der Daten.
- Mit einem Klick auf einen Eintrag öffnet sich die Detailseite.
- **Alle Aktionen, die nur einen einzelnen Eintrag betreffen (z.B. Bearbeiten, Archivieren, Löschen), sind ausschließlich auf der Detailseite verfügbar.**
- In der Übersichtsseite dürfen nur Aktionen für die Neuanlage oder für Massenverarbeitungen angeboten werden.
- Die Aktionen auf der Detailseite werden i.d.R. in einer Aktionsleiste als Schaltflächen mit Symbolen zwischen Überschrift und Inhalt angeboten.
- Die Symbole für die Aktionen werden in einer sprite.svg-Datei bereitgestellt.

---
Diese Richtlinien werden stetig weiterentwickelt; Änderungen über Pull Request dokumentieren.
