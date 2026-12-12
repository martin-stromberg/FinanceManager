# Projektplan – maintenance bundle

## Übersicht

Projekt: maintenance bundle  
Ziel: Die fünf Maintenance-Teilissues #666, #661, #663, #654 und #656 sowie die Dependabot-Änderungen aus PR #643 und PR #644 werden koordiniert in einem gemeinsamen Pull Request gegen `staging` umgesetzt. Die fachlichen Themen bleiben in erkennbaren Einzelcommits reviewbar. Die Projektartefakte liegen unter `docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/`.

Betroffene Bereiche: Build-/SDK-Konfiguration, Start- und Middleware-Struktur, EF-Core-Migrationen und Datenbank-Upgrade-Verhalten, Paketreferenzen/Dependency-Graph, Tests und Entwicklerdokumentation.

## Grobe Vorgehensentscheidungen

1. **Reproduzierbare Build-Basis zuerst:** #663 wird zuerst umgesetzt, damit alle weiteren Build- und Testläufe lokal reproduzierbar auf der .NET-10-Linie arbeiten.
2. **Struktur vor Verhaltenskorrektur:** #666 wird verbindlich vor #661 umgesetzt. Die Entzerrung von `ProgramExtensions` erfolgt verhaltensneutral; Änderungen an Migrations-/Startlogik erfolgen erst danach an den entzerrten Stellen.
3. **Schemaänderungen gehören in EF-Migrationen; nicht migrierbare Altdatenbanken erhalten einen kontrollierten Wiederherstellungspfad:** Für #661 wird schemaänderndes SQL aus dem Laufzeit-Patcher entfernt. Normale Migrationspfade nutzen die vorhandene EF-Historie. `EnsureCreated`- bzw. nicht migrierbare Datenbanken müssen erkannt, umbenannt und durch eine neue migrierte Datenbank mit Datenübernahme ersetzt werden.
4. **Nicht-schemabezogene Laufzeit-Sonderfälle bleiben explizit und getestet:** Backup-Dateimigration und Aggregate-Rebuild-Enqueue dürfen als klar benannte Post-Migration-Tasks bestehen bleiben, wenn Zweck, Idempotenz und Tests dokumentiert sind.
5. **Dependency-Arbeiten werden gemeinsam geprüft, aber thematisch getrennt committed:** #654 (Option A), #656 und die Dependabot-Updates erhalten eigene erkennbare Commits. Der Paketgraph wird erst nach allen Änderungen final bewertet.
6. **Ein PR, keine Parallel-PRs:** Die Dependabot-PRs #643/#644 werden nicht zusätzlich gemergt, wenn ihre Änderungen im Bundle enthalten sind; ihr Umgang wird im Abschluss dokumentiert.
7. **Projektbezogene Abweichung vom generischen Schritt-Branch-Modell:** Die Umsetzung erfolgt direkt auf dem vorhandenen Projektbranch in klar getrennten Themencommits, weil der Nutzer ausdrücklich genau einen gemeinsamen PR mit commitweiser Themengliederung verlangt. Fachliche Planung, Umsetzung, Prüfung und Abnahme bleiben dennoch getrennte Phasen.

## Entwicklungsschritte

### Schritt 1: .NET SDK reproduzierbar pinnen (#663)

**Beschreibung:** Ergänze `global.json` um eine vollständige SDK-Version der .NET-10-Linie mit expliziter Rollforward-Policy, ohne die vorhandene `test`-Konfiguration für Microsoft.Testing.Platform zu verlieren. Wähle eine pragmatische Pinning-Tiefe, die innerhalb der 10er-Linie Patch-/Feature-Updates erlaubt, aber kein .NET 11 auswählt. Dokumentiere die Entscheidung in der zentralen Entwicklerdokumentation bzw. README: benötigte SDK-Linie, Bedeutung von `global.json`, Verhalten bei neueren installierten SDKs und Abstimmung mit der CI-Strategie `10.0.x`. Prüfe lokal `dotnet --version` sowie mindestens Restore/Build.

**Akzeptanzkriterien:**
- `global.json` enthält `sdk.version` der .NET-10-Linie, `rollForward` und unverändert die `test`-Konfiguration.
- `dotnet --version` im Repository löst zu einem `10.0.*`-SDK auf, obwohl `11.0.100` installiert ist.
- CI-/Dokumentationshinweise widersprechen der gewählten Strategie nicht.
- `dotnet restore` und Build laufen mit der gewählten SDK-Linie.

**Abhängigkeiten:** Keine  
**Betroffene Bereiche:** Build/Tooling, Dokumentation

### Schritt 2: `ProgramExtensions` in benannte Erweiterungsmodule entzerren (#666)

**Beschreibung:** Zerlege die Startkonfiguration aus `FinanceManager.Web/ProgramExtensions.cs` verhaltensneutral in verständliche, benannte statische Erweiterungsmodule unter `FinanceManager.Web/Extensions/` oder einer vergleichbar klaren vorhandenen Struktur. Die öffentliche Aufrufkette in `Program.cs` (`ConfigureLogging`, `RegisterAppServices`, `ConfigureMiddleware`, `ApplyMigrationsAndSeed`, `ApplyPersistedUpdateSettings`) bleibt zentral und in Reihenfolge erkennbar. Gruppiere DI-Registrierungen fachlich (u. a. Localization/Core, RateLimiting/DataProtection, BackgroundTasks, HttpClient/SelfUpdate/externe Provider, Auth/Identity, MCP). Verschiebe die Middleware-Pipeline 1:1 samt aller Ordnungsbegründungen, CSP-Reexecution-Keys, ForwardedHeaders-Vertrauensgrenze, MCP-Kill-Switch und Localization-after-Authentication-Regel. Hilfsmethoden wie `ExtractMcpHint` und `SetInitialConfiguration` werden dem jeweiligen Concern-Modul zugeordnet. Keine inhaltliche Änderung von DI-Lebensdauern, Konfigurationswerten oder Middleware-Reihenfolge.

**Akzeptanzkriterien:**
- Kein Modul ist ein neuer über großer Hotspot; die bisherigen >400-/240-zeiligen Implementierungsblöcke sind fachlich aufgeteilt.
- `Program.cs` bzw. die verbleibende Fassade zeigt die Orchestrierungsreihenfolge weiterhin zentral.
- Middleware-Reihenfolge und sicherheitsrelevante Kommentare sind unverändert bzw. 1:1 mitverschoben.
- Build und relevante Pipeline-/Security-/Integrationstests laufen; keine Verhaltensänderung ist beabsichtigt.

**Abhängigkeiten:** 1  
**Betroffene Bereiche:** Web-Start, Middleware, DI, Sicherheit

### Schritt 3: Schema-Patches und historische Datenbanken in einen kontrollierten EF-/Recovery-Pfad überführen (#661)

**Beschreibung:** Entferne schemaänderndes SQL aus dem Laufzeit-Patcher und trenne verbleibende nicht-schemabezogene Arbeiten klar. Inventarisiere und dokumentiere die bisherigen Patcher-Bestandteile sowie die unterstützten Datenbank-Ausgangszustände. Nutze die vorhandene EF-Migrationshistorie als primäre Wahrheit; erzeuge neue Migrationen nur per `dotnet ef migrations add`, falls für das Zielschema tatsächlich noch Änderungen fehlen. Implementiere den geforderten Schutz für nicht migrierbare historische Datenbanken: Erkennt der Start eine Datenbank ohne verwertbare Migrationshistorie bzw. eine `EnsureCreated`-/inkompatible Datenbank, darf die Anwendung nicht einfach scheitern. Die vorhandene Datenbankdatei muss umbenannt/als Backup erhalten bleiben, eine neue Datenbank mit Migrationen angelegt und vorhandene Daten übernommen werden. Datenübernahme muss tabellen- und spaltenverträglich erfolgen und darf keine unbekannten Altschemata als vollständig migriert behandeln. Die Backup-Dateimigration und der Aggregate-Rebuild-Enqueue dürfen nur als klar benannte, idempotente und getestete Post-Migration-Sonderfälle verbleiben. Ergänze Migrationstests für frische Datenbanken und die wichtigsten historischen Ausgangszustände; dokumentiere nicht reversible Teile und Grenzen.

**Akzeptanzkriterien:**
- `SchemaPatcher` enthält kein schemaänderndes SQL mehr (`ALTER TABLE`, `CREATE INDEX`, vergleichbare DDL).
- Verbleibende Post-Migration-Aufgaben sind klar benannt, begründet, idempotent und getestet.
- Frische Datenbanken werden vollständig über EF-Migrationen erzeugt.
- Nicht migrierbare Altdatenbanken werden erkannt, umbenannt und durch eine neue migrierte Datenbank mit Datenübernahme ersetzt; es gibt keinen stillschweigenden Datenverlust.
- Upgrade-Matrix und Tests dokumentieren die unterstützten Ausgangszustände inklusive Grenzen.
- Backup-/Restore-, Migrations- und relevante Integrations-/Startpfadtests laufen.

**Abhängigkeiten:** 2  
**Betroffene Bereiche:** EF-Migrationen, SQLite, Startinitialisierung, Backup/Restore, BackgroundTasks

### Schritt 4: Ungenutzte Paketreferenzen entfernen und Logging-Option A umsetzen (#654)

**Beschreibung:** Entferne die ungenutzten Serilog-Pakete aus `FinanceManager.Web` und `FinanceManager.Tests` gemäß Option A; der eigene `FileLoggerProvider` bleibt unverändert das Datei-Logging-Backend. Entferne außerdem die nachweislich redundanten Referenzen `Microsoft.Extensions.Http` und `Microsoft.Extensions.Identity.Core` aus dem Webprojekt sowie `Portable.BouncyCastle` aus `FinanceManager.Infrastructure`, sofern Build und PDF-/Krypto-Smoke-Tests keine versteckte Laufzeitnutzung zeigen. Dokumentiere die Logging-Entscheidung und etwaige verbleibende Referenzen mit Begründung.

**Akzeptanzkriterien:**
- Keine ungenutzten Serilog-Referenzen bleiben in Web/Tests.
- `Portable.BouncyCastle` ist entfernt oder nur mit konkretem Nachweis/Begründung erhalten.
- Die NU1510-Redundanzen aus dem Befund sind beseitigt, ohne neue NU1605-/NU1510-Probleme.
- Restore, Build und relevante Tests einschließlich PDF-Import-/Smoke-Nachweis laufen.

**Abhängigkeiten:** 1  
**Betroffene Bereiche:** Dependency-Management, Logging, PDF-Import

### Schritt 5: Legacy-ASP.NET-Core-2.3-Pakete durch geprüfte aktuelle Referenzform ersetzen (#656)

**Beschreibung:** Entferne `Microsoft.AspNetCore.Identity` 2.3.14 aus `FinanceManager.Infrastructure` und `Microsoft.AspNetCore.Mvc.Core` 2.3.14 aus `FinanceManager.Tests`. Prüfe die tatsächlich benötigten Typen/Assemblies. Verwende bevorzugt `<FrameworkReference Include="Microsoft.AspNetCore.App" />`, soweit erforderlich und technisch belegt — insbesondere für `SignInManager<User>` und MVC-Typen in Controller-Tests. Reduziere unnötige oder konfliktträchtige direkte Paketreferenzen nur im unmittelbaren Zusammenhang dieser Änderung. Prüfe anschließend den transitiven Paketgraph auf verbleibende ASP.NET-Core-2.3.x-Reste.

**Akzeptanzkriterien:**
- Keine direkten Paketreferenzen auf `Microsoft.AspNetCore.Identity` oder `Microsoft.AspNetCore.Mvc.Core` 2.3.14 bleiben.
- Die gewählte Referenzform ist technisch dokumentiert.
- Restore/Build sowie Auth-/Identity- und Controller-Tests laufen.
- `dotnet list package --include-transitive` wurde geprüft; verbleibende 2.3.x-Reste sind entfernt oder mit Ursache dokumentiert.

**Abhängigkeiten:** 4  
**Betroffene Bereiche:** Dependency-Management, Identity/Auth, Tests

### Schritt 6: Dependabot-Updates aus PR #643 und PR #644 integrieren

**Beschreibung:** Übernehme die Paketupdates aus PR #643 (`Microsoft.IdentityModel.Tokens` und `System.IdentityModel.Tokens.Jwt` 8.23.0 → 8.25.0, `Microsoft.Playwright` 1.65.1 → 1.65.2) und PR #644 (`xunit.v3` 4.0.3 → 4.0.4 in allen betroffenen Testprojekten) auf dem nach Schritt 5 finalen Dependency-Stand. Die ursprünglichen Dependabot-PRs werden nicht parallel gemergt; ihr abschließender Umgang wird im Bundle-PR dokumentiert.

**Akzeptanzkriterien:**
- Alle betroffenen Projektdateien enthalten konsistent die Zielversionen.
- Restore, Build und Tests laufen.
- Der Paketgraph ist nach den Updates geprüft und dokumentiert.

**Abhängigkeiten:** 5  
**Betroffene Bereiche:** Dependency-Management, Tests, Auth/JWT, Playwright

### Schritt 7: Gesamtverifikation, Dokumentation und PR-Abschluss

**Beschreibung:** Führe abschließend Restore, Build, relevante Unit-/Integrations-/Migrationstests und möglichst E2E-/Security-Checks aus. Dokumentiere die Dependency-Graph-Prüfung, Upgrade-Matrix, bewusste Abweichungen und den Umgang mit den Dependabot-PRs. Aktualisiere Projektstatus und erstelle genau einen PR gegen `staging`, der Issue #675 und die Teilissues per Closing-Keywords verknüpft. Überwache PR-Checks mit Fail-fast-Verhalten und reagiere auf Fehler.

**Akzeptanzkriterien:**
- Alle erforderlichen Nachweise sind dokumentiert und reproduzierbar.
- Genau ein vollständiger PR gegen `staging` existiert.
- PR-Checks werden überwacht; Fehler werden behoben oder als Blocker gemeldet.

**Abhängigkeiten:** 1, 2, 3, 4, 5, 6  
**Betroffene Bereiche:** Verifikation, Dokumentation, PR/CI

## Übersichtstabelle

| # | Titel | Abhängigkeiten | Betroffene Bereiche |
|---|-------|----------------|---------------------|
| 1 | .NET SDK reproduzierbar pinnen (#663) | Keine | Build/Tooling, Dokumentation |
| 2 | `ProgramExtensions` entzerren (#666) | 1 | Web-Start, Middleware, DI, Sicherheit |
| 3 | Schema-Patches und historische DBs überführen (#661) | 2 | EF-Migrationen, SQLite, Start, Backup/Restore |
| 4 | Ungenutzte Pakete entfernen / Logging Option A (#654) | 1 | Dependencies, Logging, PDF |
| 5 | Legacy-ASP.NET-Core-2.3-Pakete ersetzen (#656) | 4 | Dependencies, Identity, Tests |
| 6 | Dependabot-Updates aus PR #643/#644 integrieren | 5 | Dependencies, Tests, JWT, Playwright |
| 7 | Gesamtverifikation, Dokumentation und PR-Abschluss | 1–6 | Verifikation, Docs, PR/CI |

## Offene Punkte

Keine unbeantworteten Scope-Fragen. PR #644 ist durch das abgehakte Klärungskästchen im Issue als zweiter Dependabot-Integrationskandidat bestätigt. Die konkrete SQLite-Datenübernahme und die Upgrade-Matrix sind technische Detailplanung in Schritt 3, keine Scope-Frage. Der abschließende Umgang mit den Dependabot-PRs wird in Schritt 7 dokumentiert.
