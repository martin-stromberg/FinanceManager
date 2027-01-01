# Issue #712 – Analyse und Freigabevorlage E3

> Historischer Analysestand vor der Paketfreigabe. Freigabe, Umsetzung, PRs und offene E2E-Abnahme sind im [Umsetzungsstand](results.md) dokumentiert.

Stand: 19.12.2026. **Status: Analyse abgeschlossen, keine Migrationsfreigabe erteilt, keine Testdatei verschoben.**

## Verbindliche Basis und Startentscheidung

Analysiert wurde `staging` bei `c89a260a6aa83ea129e03ea2c34f3ae2bfd0a69d`. Der zunächst saubere Aufgabenbranch wurde ausschließlich per Fast-forward von `d1047890` auf diesen Stand gebracht. Es wurden weder der PR-Branch von #714 als Ersatzbasis verwendet noch eigene Migrationen übernommen.

GitHub meldet [#714](https://github.com/martin-stromberg/FinanceManager/pull/714) als am 19.12.2026 um 20:03:34 UTC nach `staging` gemergt. Die Startbedingung ist somit erfüllt; eine Sonderfreigabe für eine Vorab-Basis entfällt. Auch [#716](https://github.com/martin-stromberg/FinanceManager/pull/716) ist in der Basis enthalten (Merge 20:10:12 UTC). Dessen QuickEdit-/JS-Quellpfade sind bereits berücksichtigt. Maßgeblich ist ausschließlich `AGENTS.md`, Abschnitt „Projektstruktur und Ablagekonventionen“, einschließlich der weiterhin gültigen E3-Baseline.

## Inventur und Zuordnung

Die Inventur umfasst sämtliche versionierten C#-Dateien der drei Testprojekte, damit bestehende kanonische Bereiche, Hilfen und Restbestände sichtbar bleiben. Das ist eine Inventur, kein Vorschlag zum Gesamtumzug. Die vorhandenen `ApiClient/`- und `ViewModels/`-Unterordner des Integrationsprojekts sind als Kontext über den engeren Root-Scope hinaus erfasst; hierfür wird kein Migrationspaket beantragt. Das frühere separate Projekt `FinanceManager.Tests.Integration.ApiClient` ist nach #714 nicht mehr vorhanden.

| Projekt | C#-Dateien | Fact-/Theory-Deklarationen | Tatsächlich entdeckte Fälle |
|---|---:|---:|---:|
| `FinanceManager.Tests` | 406 | 3.139 | 3.585 |
| `FinanceManager.Tests.Integration` | 59 | 231 | 250 |
| `FinanceManager.Tests.E2E` | 114 | 305 | 321 |
| Summe | 579 | 3.675 | 4.156 |

Zusätzlich wurden die drei `.csproj` und beide versionierten JSON-Baselines unter `FinanceManager.Tests/Web/Security/` untersucht. Integration enthält 24 C#-Rootdateien einschließlich des `GlobalUsings.cs`-Einstiegs. Eine versionierte Unit-Datei (`Aggregates/PostingAggregateServiceSecuritySubTypeTests.cs`) ist leer; sie enthält keine entdeckten Tests und wird auch nicht gelöscht.

Vollständige Einzelinventur mit aktuellem Pfad, Art, primärer Quelle bzw. belegten Kandidaten, Zielvorschlag, Sicherheit und Paket:

- Unit/Komponenten/Guards: [Teil 1](inventory-1-1.md), [Teil 2](inventory-1-2.md), [Teil 3](inventory-1-3.md), [Teil 4](inventory-1-4.md), [Teil 5](inventory-1-5.md).
- Integration: [Inventur](inventory-2-1.md).
- E2E einschließlich Hilfen/Hostcode: [Teil 1](inventory-3-1.md), [Teil 2](inventory-3-2.md).
- [Maschinenlesbarer Bestandsbeleg](inventory.csv): zusätzlich Namespace, produktive `using`-Verweise, deklarierte einschließlich eingebetteter Typen, Pfadzugriffe und `partial`-Marker je Datei. Das ist ein eingefrorener Analysebeleg; es wird kein Generator oder neuer CI-Check eingeführt.

Die Zuordnung außerhalb der sechs Pakete ist konservativ: Ein im Test verwendeter, exakt zum Testtyp-Präfix passender Produktivtyp ergibt einen statischen Zielkandidaten. Mehrere partielle Quelldateien, abweichende Testnamen und mehrere verantwortliche Dienste werden ausdrücklich kenntlich gemacht. Solche Kandidaten sind keine vollständig inhaltlich abgenommenen späteren Migrationspakete. Für die sechs beantragten Pakete wurden Verantwortungen und Pfadabhängigkeiten zusätzlich konkret geprüft. Ein Bereichs-/Querschnittstest benötigt keinen einzelnen besitzenden Produktivtyp.

Konkrete unklare oder mehrdeutige Gruppen und ihre Behandlung:

| Bestand | Warum keine vorschnelle Einzelzuordnung? | Behandlung / Prüfanlass |
|---|---|---|
| `Budget/BudgetCrudServicesTests.cs`, Konsistenz-/PurposePattern-Tests | Category-, Purpose- und Rule-Dienste wirken zusammen; ein einzelner Dienst wäre eine künstliche Primärverantwortung. | Behalten; beim Umbau dieser Budget-Abläufe Bereichsverantwortung festlegen. |
| `Mcp/*ToolsTests.cs`, Approval-/Dispatch-/Audit-Pipeline, SecuritiesAnalysis-Varianten | Mehrere Handler/Delegates, Transport und fachliche Dienste; Klassenname entspricht nicht immer dem implementierenden Typ. | Behalten; Handler-/Querschnittsgrenze anhand der Assertions in einem eigenen Paket festlegen. |
| `Shared/ApiClient*Tests.cs`, `Infrastructure/Auth/ApiClient*` | Partieller ApiClient sowie passive Auth-/Pollingpfade; Dateiname allein bestimmt die geprüfte Partialdatei nicht. | Behalten; kein Wechsel in ein anderes Testprojekt, kein Zusammenlegen von Klassen. |
| `Reports/ReportAggregation*`, DTO-Enum-Mapping, `Infrastructure/BackupRestoreCoverageTests.cs` | Projektion über mehrere Produktivtypen bzw. explizite Vertrags-/Vollständigkeitsprüfung. | Querschnitt oder primäre Rechenquelle vor eigenem Paket festlegen. |
| abweichend benannte `ViewModels/*`-Tests, Ribbon-/Spalten-/Navigationstests | Historische Namen und gemeinsame UI-Verträge bilden nicht durchgehend einen vorhandenen einzelnen Typ ab. | Behalten; suitebezogen prüfen, keine künstliche Klasse-pro-Test-Regel. |
| `Auth/Pbkdf2RehashOnLoginIntegrationTests.cs` im Unit-Projekt | Prüft die Zusammenarbeit von Login, Identity und Persistenz. Ablageprojekt beweist keine reine Unit-Testart. | Als integrierender Test im Unit-Projekt dokumentiert behalten; Projektwechsel wäre eigenes Paket. |
| E2E-Seeder in `Helpers/`, Datenfabriken wie `CamtTestData`, `BudgetberichtTestFixtures`, `SecurityTxtSettingsTestData`, `UpdateStatusTestData` | Browserzugang, Hostinitialisierung und Datenherstellung sind teilweise gekoppelt; Datenfabrik ist nicht automatisch eine physische Ressourcendatei. | Kanonische Zielkandidaten unter projektbezogenem `TestData/<Bereich>/` bzw. `Infrastructure/` erst nach Rollen-/Konsumentenentscheidung paketieren. |

`HandoffDiagnosticsProbe.cs` enthält einen entdeckten Fact trotz des diagnostischen Namens. Er bleibt unter `Tests/Auth/`, wird nicht als bloße Browserhilfe verschoben und nicht aus der Entdeckung entfernt. `SessionExpiryFixtureConfigurationTests` hat dagegen vier Testmethoden/sechs Fälle im Hostcode-Verzeichnis und bildet das kleine Paket E3-06. Die übrigen E2E-Fälle unter `Tests/<Bereich>/` und Host-Fixtures unter `Infrastructure/` rechtfertigen keinen formalen Gesamtumzug.

## Abhängigkeiten und Grenzen

**Namespaces und Testnamen.** Es gibt 47 nichtleere Namespace-Werte sowie Tests ohne Namespace. Beispielsweise werden SavingsPlanAccountLink-Tests und `PostingsQueryServiceInformalTests` ohne `FinanceManager.Tests`-Präfix entdeckt. Eine Messung, die nur Namen mit diesem Präfix zählt, wäre unvollständig. Integration verwendet im Root überwiegend `FinanceManager.Tests.Integration`; E2E überwiegend `FinanceManager.Tests.E2E` trotz tieferer Dateipfade. Für alle sechs Pakete wird **Datei-Umzug ohne Namespace-, Klassen-, Methoden-, Assertion-, Attribut- oder Datenänderung** beantragt. Namespace-Anpassung wäre eine spätere ausdrückliche Entscheidung und würde neue Testnamen erfordern. Globale `using`-Dateien bleiben im Root.

**Projektverweise und gemeinsame Hilfen.** Unit referenziert Application, Infrastructure, Domain, Web und Shared. Integration referenziert Web, Shared und **Unit**. E2E referenziert Web, Shared und **Integration**, erhält Unit damit transitiv und importiert ebenfalls `FinanceManager.Tests.TestHelpers` global. `TestAssert` wird tatsächlich in Integration (`McpSavingsPlanLinkTests`, `TestWebApplicationFactoryConcurrencyTests`) und E2E (u. a. Import, ProfileSettings, StatementDrafts) verwendet. Besonders relevant ist außerdem `UpdateControllerIntegrationTests`: `using FinanceManager.Tests.Updates` und Aufrufe von `UpdateStatusTestData.InstallingSnapshot` an den bisherigen Zeilen 423/462. Gemeinsame Nutzung besteht also auch **außerhalb** von `TestHelpers/`. Vorschlag: Projektkette, Assembly-Namen, öffentliche Zugänglichkeiten und globale usings vorerst erhalten; Entkopplung benötigt ein eigenes, derzeit nicht beantragtes Paket. Ein neues Hilfsprojekt wird nicht eingeführt.

**Partielle und eingebettete Typen.** `CookieCsrfProtectionTests` und `HelpSecurityMiddlewareTests` sind `partial`; ihr jeweiliger expliziter Typ steht im Inventurstand jeweils in einer Datei. Die Partialdeklaration dient unter anderem generierten Regex-Methoden und begründet keine Aufteilung. `TestWebApplicationFactory.FixedTimeProvider`, lokale Fakes wie `KpiLocalStorageCacheTests.FakeJSRuntime` und unmittelbar zugehörige Records bleiben in der besitzenden Datei. `CamtTestData` enthält zusätzlich `ZipEntrySpec`; Datenpakete müssten beide Verbraucher berücksichtigen. Keine Klasse wird aufgeteilt oder zusammengelegt.

**Dateipfad-Guards und Daten.** `RazorRootAbsolutePathTests` löst vom Test-Ausgabeverzeichnis vier Elternstufen zum Repository auf; ein Quell-Datei-Umzug ändert diesen Ausgabepfad nicht. `SchemaPatcherSourceGuardTests` sucht aufsteigend die produktive Datei `FinanceManager.Infrastructure/Setup/SchemaPatcher.cs`. CSP-Guard und die bereichsbezogenen CSP-Migrationstests lesen produktive Razor-/C#-/JS-/CSS-Quellen. Der `CspInlineArtifactGuardTests` enthält zusätzlich feste Repositorypfade zu `FinanceManager.Tests/Web/Security/csp-inline-style-baseline.json` und `csp-inline-js-baseline.json`. Beide JSON-Dateien bleiben zunächst genau dort. Ein späterer gemeinsamer Umzug nach `TestData/Csp/` müsste diese beiden Pfadreferenzen minimal ändern; kein Baselineinhalt/Hash und keine Guardregel dürfte geändert werden. Dieser Datenumzug und der CSP-Querschnittsguard selbst sind **nicht** Teil von E3-02 oder E3-04.

Weitere tatsächliche Dateizugriffe sind zeilenweise markiert, insbesondere `FmWidthTokensAndPaletteTests`, HelpContent-Tests, JwtOptions-/Schema-/SQLite-Recovery-Tests sowie E2E-Evidence-, Help-, Download- und Screenshotcode. Diese Marker allein klassifizieren einen Test nicht als Querschnittsguard. Die sechs Pakete verändern weder Produktionsquellen noch Output-/Artefaktpfade. `TestWebApplicationFactory.WebProjectRoot` benutzt `AppContext.BaseDirectory` mit bestehender relativer Auflösung; E3-05 muss diese Auflösung und die fallback-basierten Webroots mitprüfen. Es wurde kein `CallerFilePath` im C#-Scope gefunden.

**Fixtures/Testdaten.** Es gibt keine versionierten externen Testdateien außer den zwei CSP-JSON-Baselines in den drei Projektverzeichnissen. Viele XML-/ZIP-/PDF-/Statusdaten werden im Code erzeugt oder in temporäre Verzeichnisse geschrieben; hierfür wird keine pauschale `Content Include`-Regel eingeführt. Die Test-csproj besitzen keine expliziten Daten-Copy-/EmbeddedResource-Einbindungen. Die Unit-csproj verlinkt dagegen `tools/FinanceManager.HelpSearchIndexGenerator/HelpSearchIndexGeneratorRunner.cs` als `Tools/HelpSearchIndexGeneratorRunner.cs`: vorhandene E7-Kopplung, außerhalb der Migration, unverändert. Host-/Fixturecode bleibt gemäß spezieller E2E-Regel in `Infrastructure/`; statische Ressourcen und reine Datenfabriken sind von diesem Hostcode zu unterscheiden. Projektübergreifende Daten bleiben bis zu einem gesondert freigegebenen Modell an ihrem Ort; keine stillschweigende Duplizierung.

**InternalsVisibleTo und CI.** Die repositoryweite Suche in versionierten `.cs`, `.csproj` und `.props` ergab keine `InternalsVisibleTo`-Deklaration. Die Projekt-/Assembly-Grenzen werden nicht verändert. `pr-staging-ci.yml` und `staging-ci.yml` bauen die drei Projekte, testen Unit mit `--filter-not-trait "Category=OsInterface"`, Integration ohne diesen Filter und E2E nach Browserinstallation. `release.yml` testet Unit/Integration in Release mit entsprechendem Unit-Traitfilter. Es wurde in diesen Workflows kein datei- oder FullyQualifiedName-basierter Testfilter gefunden. Test-/TRX-/Coverage-Pfade beziehen sich auf Projekt-/Ausgabeverzeichnisse und bleiben erhalten. Vor jedem Paket müssen aktuelle Workflowfilter erneut gelesen werden.

## PR-/Branch-Konflikte

GitHub-Abfrage: offen ist nur [#701](https://github.com/martin-stromberg/FinanceManager/pull/701), `staging` → `main`. Dieser Promotion-PR erhält künftige Migrationen mittelbar; er ist kein konkurrierender Feature-Branch und kein Ziel für diese Aufgaben-PRs. #714 und #716 sind gemergt. Die Branches zu #584/#710 und #708/#709 sind hinsichtlich des untersuchten Remote-Stands bereits in `staging` enthalten.

Zusätzlich wurden die vorhandenen Remote-Refs auf exklusive Commits gegenüber `origin/staging` geprüft. 17 ältere Branches haben noch exklusive Historie. Aus `git diff --name-only origin/staging...<branch>` ergibt sich genau eine direkte Überschneidung mit den 16 beantragten Vorher-/Nachherpfaden: `origin/49-DtoRecords` berührt `FinanceManager.Tests.Integration/TestWebApplicationFactory.cs` (65 exklusive Commits, letzter Commit 05.12.2025). E3-05 hat deshalb ein konkretes Altbranch-Konfliktrisiko. Weitere ungemergte Teständerungen liegen u. a. auf `49-viewmodels` (51 Testpfade), `70-valutadate-in-reports` (43) und `66-identitymanagement` (9); sie betreffen im Vergleich keine dieser 16 beantragten Dateien. Exklusive Historie beweist keine aktuelle Bearbeitung. Für diese alten Branches ist kein offener PR sichtbar; bei Wiederaufnahme oder nach zwischenzeitlichen neuen PRs muss neu geprüft werden. Keine fremden Branches werden geändert, gemergt oder gelöscht.

## Pakete zur ausdrücklichen Einzel-Freigabe

Alle Dateipfade sind im folgenden Abschnitt einzeln aufgeführt. Die Zahlen beziehen sich auf zu verschiebende Dateien; pro PR kommt die notwendige Dokumentationsänderung an `AGENTS.md` hinzu. Keine zusätzlichen Quelldateien sind stillschweigend umfasst. Bei neuen erforderlichen Referenzänderungen werden nur unmittelbar notwendige Stellen geändert und im PR einzeln benannt. Die Pakete sind unabhängig freigebbar; E3-05 ist wegen der gemeinsamen Infrastruktur bewusst ein eigenes Paket.

| ID | Bezeichnung | Umzugsdateien (+ AGENTS) | Methoden / entdeckte Fälle | Aufwand und Grund | Risiken / Abhängigkeiten | Verifikation zusätzlich zum gemeinsamen Protokoll |
|---|---|---:|---:|---|---|---|
| E3-01 | UI-Bestätigung und KPI-Browsercache | 2 (+1) | 16 / 18 | S: klare Web-Service-Zuordnung, keine Referenzänderung erwartet | lokale FakeJSRuntime bleibt eingebettet; keine direkte offene PR-Kollision | beide Klassen (18 Fälle), Unit-Suite gemäß vorhandenem CI-Traitfilter |
| E3-02 | Enum- und PathBase-Querschnittsguards | 2 (+1) | 62 / 62 | S: explizite übergreifende Guards, unveränderte Quellscans | AppContext-Rootauflösung und produktive Scanmenge erhalten; keine direkte offene PR-Kollision | alle 62 Fälle; vorhandene CSP-/Schema-Pfadguards zusätzlich ausführen |
| E3-03 | Help-Autorisierung und Pipeline | 2 (+1) | 17 / 33 | S: zusammenhängender Help-HTTP-Bereich, Namespaces bleiben | partielle Regex-Klasse und produktive Help-Assets; kein offener Feature-PR | beide Klassen und vollständige Integrationssuite (250 Fälle im Basisstand) |
| E3-04 | CSP-Render- und Headerintegration | 3 (+1) | 15 / 15 | S: kohärente Host-/Markup-Sicherheitsprüfung | `CspTestHelpers` bleibt erreichbar, auch wenn E3-05 separat freigegeben wird; CSP-Baselines bleiben liegen | drei Klassen, vollständige Integration, CSP-/Razor-Quellguards |
| E3-05 | Gemeinsame Integrations-Testinfrastruktur | 6 (+1) | 2 / 2 eigene; 571 konsumierende Integrations-/E2E-Fälle | M: wenige Dateien, aber breiter transitiver Host-/Fixtureeinfluss | `49-DtoRecords`-Kollision; Webroot-/SQLite-/Token-/StartupFilter-/MCP-Konsumenten einschließlich E2E | vollständige Integration und E2E, Factory-Concurrency, Webroot-/Fixture-Auflösung und Help-/CSP-Endpunkte |
| E3-06 | E2E-Fixture-Konfigurationsguard | 1 (+1) | 4 / 6 | S: Test aus Hostcode in bestehenden Testbereich | Fixturetyp bleibt in Infrastructure; Guard bleibt im E2E-Projekt | sechs Guardfälle und E2E-Suite; Timingwerte bleiben unverändert |

### E3-01 – Vorher → Nachher

- `FinanceManager.Tests/Services/ConfirmationServiceTests.cs` → `FinanceManager.Tests/Web/Services/ConfirmationServiceTests.cs`
- `FinanceManager.Tests/Services/KpiLocalStorageCacheTests.cs` → `FinanceManager.Tests/Web/Services/KpiLocalStorageCacheTests.cs`

Primäre Quellen: `FinanceManager.Web/Services/ConfirmationService.cs` und `KpiLocalStorageCache.cs`. Keine unklare Datei im Paket.

### E3-02 – Vorher → Nachher

- `FinanceManager.Tests/Common/EnumCoverageTests.cs` → `FinanceManager.Tests/Architecture/EnumCoverageTests.cs`
- `FinanceManager.Tests/Web/RazorRootAbsolutePathTests.cs` → `FinanceManager.Tests/Architecture/RazorRootAbsolutePathTests.cs`

Explizite Querschnittsverantwortung statt künstlicher Einzelquelle. Der CSP-Baselineumzug wird nicht mitgezogen.

### E3-03 – Vorher → Nachher

- `FinanceManager.Tests.Integration/HelpEndpointAuthorizationIntegrationTests.cs` → `FinanceManager.Tests.Integration/Help/HelpEndpointAuthorizationIntegrationTests.cs`
- `FinanceManager.Tests.Integration/HelpSecurityMiddlewareTests.cs` → `FinanceManager.Tests.Integration/Help/HelpSecurityMiddlewareTests.cs`

Primäre Verantwortung: Help-Endpunkte, Autorisierung und die in `Web/Program.cs` zusammengesetzte Pipeline; Controller und Middleware-Verhalten bleiben zusammen geprüft.

### E3-04 – Vorher → Nachher

- `FinanceManager.Tests.Integration/CspRenderTests.cs` → `FinanceManager.Tests.Integration/Csp/CspRenderTests.cs`
- `FinanceManager.Tests.Integration/ReconnectModalRenderTests.cs` → `FinanceManager.Tests.Integration/Csp/ReconnectModalRenderTests.cs`
- `FinanceManager.Tests.Integration/SecurityHeadersTests.cs` → `FinanceManager.Tests.Integration/Csp/SecurityHeadersTests.cs`

Primäre Verantwortung: CSP-/Headerkonfiguration in `Web/Program.cs`, `CspNonce` und serverseitiges Markup einschließlich `ReconnectModal.razor`. Keine Assertion oder Hashbaseline ändert sich.

### E3-05 – Vorher → Nachher

Für **genau** folgende sechs Dateinamen gilt jeweils `FinanceManager.Tests.Integration/<Dateiname>` → `FinanceManager.Tests.Integration/Infrastructure/<Dateiname>`:

- `CspTestHelpers.cs`
- `McpIntegrationTestBase.cs`
- `RemoteIpTestStartupFilter.cs`
- `TestJwtTokens.cs`
- `TestWebApplicationFactory.cs`
- `TestWebApplicationFactoryConcurrencyTests.cs`

Die Concurrency-Tests prüfen die Testinfrastruktur selbst. `GlobalUsings.cs`, die Sammlung `ApiClient/DemoDataSerialCollection.cs` und sämtliche Unit-TestHelpers sind ausgeschlossen. `TestJwtTokens` ist ausführbarer Token-/DI-Hilfscode, keine statische Testdatendatei; der Ort `Infrastructure/` entspricht dieser Verantwortung.

### E3-06 – Vorher → Nachher

- `FinanceManager.Tests.E2E/Infrastructure/SessionExpiryFixtureConfigurationTests.cs` → `FinanceManager.Tests.E2E/Tests/Infrastructure/SessionExpiryFixtureConfigurationTests.cs`

Primär geprüft wird `SessionExpiryWebAppFixture` mit unveränderten Lebensdauer-/Renewal-Einstellungen. Die Fixture selbst bleibt in `Infrastructure/`. Keine neue Projektgrenze.

## Verifikationsprotokoll und gemessene Baseline

Nach `dotnet restore FinanceManager.sln --ignore-failed-sources -v minimal` war `dotnet build FinanceManager.sln --no-restore -v minimal` erfolgreich: **0 Fehler, 150 Warnungen**, SDK 11.0.101. Vor dem Restore schlug der Versuch wegen fehlender `project.assets.json` mit NETSDK1004 fehl; es wurde hierfür kein Quellcode geändert.

Die erfolgreiche Testentdeckung wurde je Projekt mit folgendem Muster ausgeführt:

```powershell
dotnet test --project <Projekt>/<Projekt>.csproj --no-build --no-restore --list-tests
```

Alle drei Testprozesse beendeten die Entdeckung mit Exitcode 0. Bei dem konfigurierten Microsoft.Testing.Platform-Runner gehört `--list-tests` direkt an `dotnet test`; eine erste Übergabe hinter `--` wurde mit Handshakefehler abgewiesen und anschließend korrigiert. Aus den erfolgreichen Logs wurden **alle** eingerückten Testnamen inklusive Datenparameter, auch ohne Namespace, extrahiert, ordinal sortiert und mit LF plus abschließendem LF als UTF-8 gespeichert. Doppelte Namen werden als Multimenge erhalten.

| Projekt | Fälle | SHA-256 der sortierten Namensliste |
|---|---:|---|
| Unit | 3.585 | `8e437f25f3c9e30eca4a3a0698bd5f254c64d78ac05665bbf139372ef5cdbe7e` |
| Integration | 250 | `d7c9afec085848401aff422b65cb9b8eb891ef59f89efc02b806ff22704abbf3` |
| E2E | 321 | `0ad31a0a6f25e9c159cc769aa9fb55ffa1ab2acabf2449c8bfe9259e68544bf8` |

Vollständige Build-/Entdeckungslogs und Namenslisten liegen lokal unter dem ignorierten `artifacts/issue-712/`. Sie sind keine versionierte neue Automatisierung. Die Inventur ordnet sämtliche 4.156 entdeckten Fälle ihren jeweiligen Dateien zu. Diese Baseline ist ein Analysebefund und ersetzt **nicht** die erneute Vorher-Messung am tatsächlichen Paket-Startcommit. Es wurden bisher keine Tests ausgeführt; nur Build und Testentdeckung. Ein Vorher-/Nachher-Erfolg wird daher nicht behauptet.

Nach ausdrücklicher Paketfreigabe gilt pro Paket/PR:

1. Aktuellen `staging`-Commit, AGENTS-Fassung, PRs/Branches und freigegebene Liste prüfen. Frische erfolgreiche Baseline-Entdeckung für die drei Projekte sichern.
2. Genau die freigegebenen Dateien verschieben, Namespaces unverändert lassen. Notwendige Referenzänderungen einzeln dokumentieren; kein Formatieren/Refactoring. `git diff --find-renames` muss den beabsichtigten Dateiinhalt bestätigen.
3. `dotnet build FinanceManager.sln` erfolgreich ausführen. Erneute Entdeckung nach demselben Verfahren, Anzahl **und vollständige Namensmultimenge** für jedes betroffene sowie transitiv konsumierende Testprojekt vergleichen. Test-IDs sind nicht beantragt, da die CLI-Namensliste sie nicht ausgibt. Jede Differenz stoppt den Abschluss, bis sie erklärt und menschlich freigegeben ist.
4. Die in der Pakettabelle genannten Fälle/Suites und bestehenden Pfadguards ausführen. Vorhandene CI-Traitfilter bleiben unverändert; keine Umdeutung übersprungener Tests in Erfolge. Für E3-05/E3-06 braucht die vollständige E2E-Suite die vorhandene Browserinstallation und Hostvoraussetzungen; ein nicht durchgeführter Lauf bleibt offen.
5. E3 im selben Paket-PR präzisieren: verbleibende Vorherpfade/Inventurversion, Grund und Prüfanlass je Restbereich nennen; schriftlichen Paketfreigabekommentar verlinken. E3 nicht pauschal als erledigt markieren. Thematischer Commit, kleiner PR ausschließlich gegen `staging`.

## Restbestand und E3-Fortschreibung

Ohne Paketfreigabe bleibt E3 unverändert. Nach einer Teilfreigabe ergibt sich der Restbestand aus den Inventurzeilen abzüglich genau der tatsächlich umgezogenen Dateien. Mindestens folgende Bereiche bleiben, sofern nicht separat freigegeben: gemischte Unit-Fachordner und unklare Quellzuordnungen; übrige Integration-Roottests (Auth, Attachments, MCP, Updates, WellKnown, Production-Schalter); gemeinsame Unit-Hilfen und projektübergreifende Datenfabriken; CSP-Baselines und zugehöriger Querschnittsguard; gemischte E2E-Seederrollen. Gründe sind Erhalt fachlicher Verantwortung, transitive Nutzung, feste Baselinepfade oder noch fehlender Migrationsnutzen. Prüfanlass ist jeweils der fachliche Umbau der betroffenen Suite, eine Entkopplung der Testprojektkette oder ein gesondert beantragtes Daten-/Guardpaket. Bereits kanonische E2E-/API-Client-Bereiche sind keine künstlich offen gehaltene Migration.

Es wird kein Gesamtsuite-Umzug, keine neue Struktur-Automatisierung und keine Monatsreview-Erweiterung beantragt. Letztere bleiben bei #707.

## Erforderliche schriftliche Entscheidung des Repository-Inhabers

Vorschlag für eine direkt verwendbare Antwort:

> Ich gebe die Pakete **[E3-… einzeln nennen]** gemäß dieser Analyse frei. Dabei gelten reine Datei-Umzüge ohne Namespace-Anpassung, unveränderte Projektverweise und gemeinsame Hilfen, keine projektübergreifenden Datenumzüge sowie der Vergleich von Anzahl und vollständiger entdeckter Namensmultimenge einschließlich Datenparametern. Die vorgeschlagene Paketgröße von maximal sechs Umzugsdateien plus AGENTS-Änderung ist akzeptiert. Nicht genannte Pakete und Restbestände bleiben unverändert.

Alternativ können Paketumfang oder diese Strategiepunkte ausdrücklich geändert werden. Schweigen und eine allgemeine Zustimmung zur Analyse gelten nicht als Paketfreigabe. Diese Freigabeschranke stammt unmittelbar aus Schritt 2 des Nutzerauftrags/Issues #712: „Ohne Freigabe wird nichts verschoben.“
