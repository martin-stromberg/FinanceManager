# Projektanforderung: Maintenance-Bundle (Issue #675)

- **Issue:** https://github.com/martin-stromberg/FinanceManager/issues/675 — „maintenance bundle"
- **Projektbranch:** `task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle`
- **Projektartefakte:** `docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/`
- **Ausgangsbasis:** aktueller `staging`-Stand

## 1. Ziel

Koordinierte Umsetzung von fünf Maintenance-Befunden aus dem Architektur- & Sicherheitsreview 2026-12 als ein kleines, gebündeltes Projekt. Issue #675 ist der übergreifende Projekt- und Steuerungsissue; die fachlichen Details, Akzeptanzkriterien und offenen Punkte der Einzelmaßnahmen bleiben in den verlinkten Teilissues maßgeblich.

Ziel ist ein fachlich vollständiger, reviewfähiger Gesamtstand, bei dem Build-Tooling, Abhängigkeiten und die Start-/Migrationsstruktur der Anwendung bereinigt und abgesichert sind — ohne Verhaltensänderung der Anwendung und ohne Datenverlust in Bestandsinstallationen.

## 2. Fachliche Anforderungen

### 2.1 Umfang (genau diese Teilissues, keine Erweiterung)

| Issue | Thema | Einordnung |
|---|---|---|
| [#666](https://github.com/martin-stromberg/FinanceManager/issues/666) | `ProgramExtensions` in benannte Erweiterungsmodule entzerren | Start-/Migrations-/Pipeline-Struktur |
| [#661](https://github.com/martin-stromberg/FinanceManager/issues/661) | `SchemaPatcher` schrittweise in EF-Migrationen überführen | Start-/Migrations-/Pipeline-Struktur |
| [#663](https://github.com/martin-stromberg/FinanceManager/issues/663) | .NET SDK in `global.json` pinnen | Build- und Tooling-Basis |
| [#654](https://github.com/martin-stromberg/FinanceManager/issues/654) | Ungenutzte Paketreferenzen entfernen bzw. Logging-Backend entscheiden | Dependency-Hygiene |
| [#656](https://github.com/martin-stromberg/FinanceManager/issues/656) | Legacy-ASP.NET-Core-2.3-Pakete durch geprüfte aktuelle Referenzform ersetzen | Dependency-Hygiene |

### 2.2 Einzelanforderungen

**#663 — .NET SDK pinnen**
- Einführung einer `global.json`, die die .NET-10-SDK-Linie reproduzierbar für lokale Builds und CI festlegt.

**#666 — `ProgramExtensions` entzerren**
- Aufteilung der Startkonfiguration in benannte, verständliche Erweiterungsmodule.
- Verhaltensneutral: Middleware-Reihenfolge, DI-Lebensdauern und sicherheitsrelevante Startlogik dürfen nicht unbeabsichtigt verändert werden; notwendige Änderungen sind zu begründen und abzusichern.
- **Muss vor #661 umgesetzt werden.**

**#661 — `SchemaPatcher` in EF-Migrationen überführen**
- Schemaänderndes SQL wird in den dokumentierten EF-Migrationspfad überführt oder verbleibt nur als ausdrücklich begründeter, getesteter Sonderfall.
- **Alle historischen Datenbank-/Release-Stände müssen unterstützt werden.** Kann eine Datenbank ohne die erforderliche Schemaänderung nicht sicher migriert werden, ist dieser Zustand zu erkennen; die vorhandene Datenbank ist umzubenennen, eine neue Datenbank anzulegen und die Daten zu übernehmen.
- Absicherung aller unterstützten historischen Ausgangszustände durch eine dokumentierte Upgrade-Matrix und geeignete Tests.
- Bereits veröffentlichte Migrationshistorie wird nicht stillschweigend umgeschrieben.
- Umsetzung auf Basis der entzerrten Startstruktur aus #666.

**#654 — Paketreferenzen / Logging-Backend (Option A)**
- **Beschlossene Entscheidung: Option A.** Serilog wird entfernt; der vorhandene `FileLoggerProvider` bleibt das Datei-Logging-Backend.
- Eine Serilog-Einführung ist nicht Teil dieses Bundles.
- Die Entscheidung ist zu dokumentieren.

**#656 — Legacy-ASP.NET-Core-2.3-Pakete**
- Die Legacy-Referenzen sind zu entfernen oder durch eine technisch belegte aktuelle Referenzform zu ersetzen.
- Koordiniert mit #654: Paketgraph, transitive Abhängigkeiten und NU1510-/NU1605-Warnungen sind gemeinsam zu prüfen.

### 2.3 Zusätzlich zu integrierende Pull-Request-Änderungen

- **PR [#643](https://github.com/martin-stromberg/FinanceManager/pull/643) (belegte Vorgabe):** Dependabot-Updates `Microsoft.IdentityModel.Tokens` und `System.IdentityModel.Tokens.Jwt` 8.23.0 → 8.25.0 sowie `Microsoft.Playwright` 1.65.1 → 1.65.2. Diese Änderungen sind in den gemeinsamen Bundle-PR zu übernehmen, statt parallel separat gemergt zu werden.
- **PR [#644](https://github.com/martin-stromberg/FinanceManager/pull/644) (`xunit.v3` 4.0.3 → 4.0.4) (bestätigte Vorgabe):** Der Issue-Kommentar nannte irrtümlich „#656" als zusätzlichen Pull Request; #656 ist jedoch kein PR, sondern Teilissue des Bundles. Das Klärungskästchen in Issue #675 ist inzwischen abgehakt und bestätigt, dass PR #644 als zweiter Dependabot-PR gemeint ist.
- Dependabot-PRs, deren Änderungen vollständig in den Bundle-PR übernommen wurden, dürfen nicht zusätzlich gemergt werden; ihr abschließender Umgang ist im PR bzw. Projektstatus zu dokumentieren.

## 3. Betroffene Bereiche

- **Build/Tooling:** `global.json`, CI-Build-Reproduzierbarkeit (.NET-10-SDK-Linie).
- **Abhängigkeiten:** Paketreferenzen der Projektdateien (Serilog-Entfernung, Legacy-ASP.NET-Core-2.3-Pakete, Dependabot-Versionen), transitiver Paketgraph, NU1510-/NU1605-Warnungen.
- **Startstruktur:** `ProgramExtensions` bzw. Start-up-/Middleware-Konfiguration der Anwendung.
- **Datenbankmigration:** `SchemaPatcher`, EF-Migrationspfad, Upgrade-Pfade für historische Datenbank-/Release-Stände inkl. Erkennen/Umbenennen/Neuanlegen nicht migrierbarer Datenbanken mit Datenübernahme.
- **Tests/Dokumentation:** Upgrade-Matrix, Migrations- und Backup-/Restore-Tests, Security-/Dependency-Checks, Entscheidungsdokumentation.

## 4. Abläufe, Commit- und PR-Strategie

### 4.1 Verbindliche Vorgaben

- **Genau ein gemeinsamer Pull Request gegen `staging`** für alle Anpassungen des Bundles.
- Die einzelnen Themen bleiben innerhalb dieses PRs in **klar getrennten, sprechenden Commits** erkennbar — klein genug und thematisch klar genug, um jede Teilmaßnahme commitweise reviewen zu können.
- **Ausgangsbasis ist der aktuelle `staging`-Stand.** PR #648 ist der fachliche Ursprungsstand, aus dem die Maintenance-Issues entstanden sind; zwischenzeitliche `staging`-Commits sind beim Rebase bzw. bei der Integration zu berücksichtigen.
- Projektartefakte (Anforderung, Bestandsaufnahme, Plan, Schrittverfolgung, Abschlussnachweise) werden unter `docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/` nach dem etablierten Projektartefakt-Verfahren abgelegt.
- Der PR verknüpft dieses Bundle und die betroffenen Teilissues nachvollziehbar (Closing-Keywords gemäß den Projektregeln, soweit zutreffend).

### 4.2 Empfohlene Umsetzungsreihenfolge (Commit-Abfolge im gemeinsamen PR)

Die verbindliche Reihenfolge wird im Projektplan festgehalten. Empfohlen ist:

1. Projektartefakte und Umsetzungsplan initialisieren.
2. **#663** umsetzen (reproduzierbare .NET-10-SDK-Linie für lokale Builds und CI).
3. **#666** verhaltensneutral umsetzen; sicherheitsrelevante Start-/Middleware-Reihenfolge absichern.
4. **#661** auf Basis der entzerrten Startstruktur umsetzen, einschließlich Upgrade-Pfade für alle Bestandsdatenbanken.
5. **#654** (Option A) und **#656** koordiniert umsetzen; Paketgraph, transitive Abhängigkeiten und NU1510-/NU1605-Warnungen gemeinsam prüfen.
6. Dependabot-Änderungen aus **PR #643** und **PR #644** auf dem finalen Dependency-Stand übernehmen.

Die Schritte 2–6 bilden keine eigenständigen PRs; sie beschreiben die fachliche Reihenfolge der Commits im gemeinsamen Bundle-PR. Verbindlich ist dabei: **#666 vor #661**.

### 4.3 Leitplanken

- Keine Verhaltensänderung über die in den Teilissues und hier beschriebenen Ziele hinaus.
- Middleware-Reihenfolge, DI-Lebensdauern und sicherheitsrelevante Startlogik dürfen nicht unbeabsichtigt verändert werden.
- Bestehende Installationen und Datenbanken müssen ohne Datenverlust aktualisiert werden können.
- Backup-/Restore-Verträglichkeit und benutzerbezogene Datensicherheit bleiben unverändert erhalten.
- Der Scope wird nicht über die aufgeführten Issues und ausdrücklich genannten PR-Änderungen hinaus erweitert.

## 5. Konfiguration

- **Projektbranch:** `task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle` (bereits vorhanden).
- **Zielbranch des PR:** `staging`.
- **Ablageort Projektartefakte:** `docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/`.
- **SDK-Pinning:** `global.json` auf der .NET-10-SDK-Linie (konkrete Version im Rahmen von #663 festzulegen).
- **Logging-Backend:** bestehender `FileLoggerProvider` (Serilog wird entfernt).

## 6. Akzeptanzkriterien

- [ ] Die Projektartefakte unter `docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/` enthalten Anforderung, Bestandsaufnahme, Plan, Schrittverfolgung und Abschlussnachweise gemäß Projektverfahren.
- [ ] Es existiert genau ein fachlich vollständiger Pull Request gegen `staging`; die einzelnen Themen sind in erkennbaren Commits gegliedert.
- [ ] #663 ist umgesetzt; Repository-Builds verwenden reproduzierbar die gewählte .NET-10-SDK-Linie.
- [ ] #666 ist vor #661 umgesetzt; die Startkonfiguration ist in benannte, verständliche Erweiterungsmodule aufgeteilt, ohne unbegründete Änderung der Middleware- und Startreihenfolge.
- [ ] #661 ist umgesetzt; schemaänderndes SQL ist in den dokumentierten EF-Migrationspfad überführt oder verbleibt nur als ausdrücklich begründeter, getesteter Sonderfall.
- [ ] Für #661 sind alle historischen Datenbank-/Release-Stände unterstützt. Nicht direkt migrierbare Datenbanken werden erkannt, umbenannt und durch eine neue Datenbank mit Datenübernahme ersetzt.
- [ ] #654 ist mit Option A umgesetzt; Serilog-Referenzen sind entfernt, der vorhandene `FileLoggerProvider` bleibt bestehen, und die Entscheidung ist dokumentiert.
- [ ] #656 ist umgesetzt; die Legacy-ASP.NET-Core-2.3-Referenzen sind entfernt oder durch eine technisch belegte aktuelle Referenzform ersetzt.
- [ ] Die Änderungen aus PR #643 sind vollständig im Bundle-PR enthalten oder eine begründete Abweichung ist dokumentiert. Die Änderungen aus PR #644 sind vollständig im Bundle-PR enthalten oder eine begründete Abweichung ist dokumentiert.
- [ ] Der Abhängigkeitsgraph wurde nach allen Dependency-Arbeiten geprüft; verbleibende Legacy- oder transitive Auffälligkeiten sind mit Ursache dokumentiert.
- [ ] Build, relevante Unit-/Integrations-/E2E-Tests, Backup-/Restore- und Migrationstests sowie Security-/Dependency-Checks sind für den finalen Stand grün.
- [ ] Der PR verknüpft dieses Bundle und die betroffenen Teilissues nachvollziehbar; Abschlussentscheidungen und bewusste Abweichungen sind dokumentiert.

## 7. Explizite Nicht-Ziele

- Kein Upgrade des Target Frameworks und keine allgemeine Modernisierung aller Abhängigkeiten.
- Keine neue Produktfunktionalität.
- Keine Einführung von Serilog (explizit ausgeschlossen durch die Option-A-Entscheidung zu #654).
- Keine Erweiterung des Scopes über die fünf Teilissues und die genannten Dependabot-PR-Änderungen hinaus.
- Keine stillschweigende Umschreibung bereits veröffentlichter Migrationshistorie.
- Kein separates Mergen der Dependabot-PRs, deren Änderungen im Bundle-PR enthalten sind.

## 8. Belegte Vorgaben vs. Annahmen

### Belegte Vorgaben (aus Issue #675 und dessen Kommentaren)

- Genau ein gemeinsamer Pull Request gegen `staging` für das gesamte Bundle.
- Einzelne Themen in klar getrennten, sprechenden Commits innerhalb dieses PRs; commitweise Reviewfähigkeit.
- Projektartefakte unter `docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/` nach dem etablierten Projektverfahren.
- Reihenfolge: zuerst **#666**, danach **#661**.
- **#654: Option A** — Serilog wird entfernt; `FileLoggerProvider` bleibt.
- **#661:** Alle historischen Datenbank-/Release-Stände müssen unterstützt werden; nicht migrierbare Datenbanken sind zu erkennen, umzubenennen, neu anzulegen und die Daten sind zu übernehmen.
- **Ausgangsbasis:** aktueller `staging`-Stand (PR #648 als fachlicher Ursprungsstand; zwischenzeitliche `staging`-Commits beim Rebase berücksichtigen).
- **PR #643** (IdentityModel 8.23.0→8.25.0, Playwright 1.65.1→1.65.2) ist in den Bundle-PR zu integrieren, statt separat gemergt zu werden.
- Umfang exakt die fünf Teilissues #666, #661, #663, #654, #656 — keine Scope-Erweiterung.

### Annahmen / klärungsbedürftige Punkte (keine gesicherten Vorgaben)

- Die konkrete SDK-Version in `global.json` (nur die .NET-10-Linie ist vorgegeben).
- Die im Issue als „empfohlen" bezeichnete Commit-Reihenfolge (Schritte 2–6) ist eine fachliche Empfehlung; verbindlich ist nur #666 vor #661 — die finale Reihenfolge wird im Projektplan festgelegt.

## 9. Offene Fragen

1. **Commit-Reihenfolge der Dependency-Arbeiten:** Die konkrete Abfolge der Dependency-Commits (#654/#656) und der Dependabot-Integration im gemeinsamen PR ist im Projektplan festzulegen.
2. **Umgang mit den Dependabot-PRs nach Übernahme:** Schließen der Dependabot-PRs (#643, ggf. #644) mit Verweis auf den Bundle-PR — der abschließende Umgang ist im PR bzw. Projektstatus zu dokumentieren.
3. **Upgrade-Matrix für #661:** Welche konkreten historischen Release-Stände existieren und müssen als Ausgangszustände in die Upgrade-Matrix und die Tests aufgenommen werden? (Detailklärung im Rahmen von #661.)
