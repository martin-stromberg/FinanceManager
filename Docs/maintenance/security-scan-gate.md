# Security-Scan-Gate für NuGet, npm und GitHub Actions

Dieses Dokument beschreibt das repositoryweite Sicherheitsgate für Abhängigkeiten: den wöchentlichen NuGet-/npm-Scan, den befristeten npm-Ausnahmemechanismus, den lockfile-basierten Playwright-Bezug und das SHA-Pinning externer GitHub Actions.

## Scope und Gate-Platzierung

Der eigenständige Workflow `.github/workflows/security-scan.yml` läuft wöchentlich montags um 04:00 UTC und zusätzlich manuell per `workflow_dispatch`. Er prüft zwei Ökosysteme:

1. **NuGet:** `FinanceManager.sln`, direkte und transitive Pakete, über `dotnet list package --vulnerable --include-transitive --format json --output-version 1`.
2. **npm:** die Root-`package-lock.json` der Release-/CI-Toolchain, direkte und transitive Pakete, über `npm audit --audit-level=high --json` und die repositoryeigene Auswertung `scripts/audit-npm-security.mjs`.

Die separaten npm-Bäume `scripts/screenshots` und `scripts/stitch` gehören nicht zu diesem Gate. PR-CI (`pr-staging-ci.yml`) und Staging-CI (`staging-ci.yml`) verwenden dieselbe Composite Action weiterhin nur mit dem NuGet-Teilscan; dort ist `scan-npm` nicht aktiviert. Das npm-Gate ist bewusst nur im Wochenscan aktiv.

Die Scanlogik liegt zentral in `.github/actions/security-scan/action.yml`. Der optionale npm-Teilscan wird über den Composite-Input `scan-npm: 'true'` aktiviert. Ein Nicht-Null-Exit des NuGet-Scanbefehls ist ebenfalls ein Scan-/Konfigurationsfehler und wird unmittelbar nach dem Befehl vor jeder JSON-Auswertung zu Exit-Code 1. Die NuGet-Befundentscheidung wird ausschließlich strukturiert aus den `vulnerabilities`-Arrays in `projects[].frameworks[].topLevelPackages[]` und `projects[].frameworks[].transitivePackages[]` abgeleitet; lokalisierte Konsolentexte werden nicht sicherheitsentscheidend geparst. Nicht parsebares oder schemafremdes JSON ist ein Scan-/Konfigurationsfehler. Fehlen bei aktiviertem Scan Node, npm, die Root-`package-lock.json` oder die Ausnahmedatei, endet der Schritt mit einer eindeutigen Konfigurationsfehlermeldung und Exit-Code 1. Ein fehlendes Objekt oder ein abgebrochener Scan wird niemals als grünes Ergebnis behandelt.

## Schwellwert, Ergebnisse und Artefakte

Der npm-Schwellwert ist fest `high`. Nicht ausgenommene Advisories mit Severity `high` oder `critical` lassen den Workflow scheitern. `moderate`- und niedrigere Befunde werden weiterhin im Bericht ausgewiesen, führen aber nicht zum Fail.

Der Workflow lädt unabhängig vom Ergebnis zwei getrennte Artefakte hoch:

| Artefakt | Inhalt | Zweck |
|----------|--------|-------|
| `vulnerable-packages-scan` bzw. der beim Aufruf konfigurierte `artifact-name` | `vulnerable-packages-scan.log` | NuGet-Scanlog |
| `npm-audit-scan` bzw. der konfigurierte `npm-artifact-name` | `npm-audit-scan.log`, `npm-audit-report.json` | lesbare npm-Übersicht und maschinenlesbares Ergebnis inklusive eingebettetem Audit-Roh-JSON |

Beide Artefakte werden mit `if: always()` und einer Aufbewahrungsfrist von 14 Tagen hochgeladen. Dadurch bleibt der npm-Befund auch sichtbar, wenn der NuGet-Teilscan bereits fehlgeschlagen ist, und umgekehrt. Das NuGet-Log enthält eine lesbare Zusammenfassung der strukturiert erkannten Befunde sowie die eingebettete JSON-Rohausgabe von `dotnet list`.

## Auswertung des npm-Audit-JSON

`npm audit` besitzt keine Ignore-Liste. Deshalb wertet `scripts/audit-npm-security.mjs` die JSON-Ausgabe selbst aus:

- Objekte in `via` sind eigene Advisory-Befunde des jeweiligen Paket-Findings.
- Strings in `via` verweisen auf abhängige Paket-Findings und werden rekursiv bewertet.
- Ein Paket bleibt gate-relevant, wenn mindestens ein eigener, nicht exakt ausgenommener `high`/`critical`-Advisory-Befund oder mindestens ein abhängiges Paket mit verbleibender `high`/`critical`-Relevanz existiert.
- Ausnahmen wirken nur auf eigene Objekt-`via`-Einträge des exakt benannten Pakets und nur bei exakt übereinstimmender GHSA-ID. Es gibt keine Wildcards.
- Zyklische Abhängigkeitsgraphen werden über eine SCC-Zerlegung endlich und vollständig ausgewertet. Ein Zyklus ohne eigene oder erreichbare, nicht ausgenommene `high`/`critical`-Ursache ist nicht gate-relevant; reine `moderate`/`low`-Zyklen bleiben Report-only.
- Exit-Code 1 entsteht bei verbleibenden gate-relevanten Befunden, ungültiger Ausnahme-Konfiguration, fehlender Lock-Datei, nicht parsebarer Audit-Ausgabe oder einem npm-/Registry-Fehler. Exit-Code 0 bedeutet: kein nicht ausgenommener `high`/`critical`-Befund.

## Format und Pflege der npm-Ausnahmen

Die maschinenlesbare Ausnahmedatei liegt unter `.github/security/npm-audit-exceptions.json` und hat Version 1:

```json
{
  "version": 1,
  "exceptions": [
    {
      "package": "tar",
      "advisories": ["GHSA-25mm-r35j-6hgm"],
      "reason": "Transitive npm-CLI-Abhängigkeit ohne nicht-brechenden Fix; der betroffene Packaging-Pfad ist im konfigurierten Release-Lauf nicht aktiv.",
      "dependencyPath": "semantic-release > @semantic-release/npm > npm > tar",
      "createdAt": "2026-12-11",
      "expiresAt": "2027-03-11"
    }
  ]
}
```

Pflichtregeln:

- `package`, `reason` und `dependencyPath` dürfen nicht leer sein.
- `advisories` muss mindestens eine vollständige GHSA-ID im Format `GHSA-xxxx-xxxx-xxxx` enthalten.
- `createdAt` und `expiresAt` sind ISO-8601-Kalenderdaten oder UTC-Datetime-Werte; der Kalendertag und die Uhrzeit müssen tatsächlich existieren. UTC-Datetime-Werte dürfen Sekundenfraktionen beliebiger Ziffernzahl enthalten; zeitliche Vergleiche erfolgen mit der Millisekundenpräzision von JavaScript-`Date`.
- `createdAt` darf nicht in der Zukunft liegen; `expiresAt` muss in der Zukunft und höchstens 90 Tage nach `createdAt` liegen.
- Abgelaufene, unvollständige, ungültige oder zu lange befristete Einträge sind Konfigurationsfehler und lassen den Scan fehlschlagen.

Zum Implementierungsstand sind nur die verbleibenden `high`-Advisories der transitiven Kette `semantic-release > @semantic-release/npm > npm > tar` einzeln ausgenommen. Hintergrund: Das aktuelle npm-Paket liefert die betroffene `tar`-Version auch in aktueller Version mit; der von npm vorgeschlagene Pfad auf `semantic-release@21.1.2` wäre ein Breaking Change. Zusätzlich ist `@semantic-release/npm` in `release.config.js` nicht als aktives Plugin konfiguriert, sodass der betroffene Packaging-/Tar-Pfad im tatsächlichen Release-Lauf nicht ausgeführt wird. Der moderate `tar`-Befund und moderate `glob`/`minimatch`-Befunde sind nicht ausgenommen und bleiben als Report-only-Befunde sichtbar.

### Neue Ausnahme oder Erneuerung

1. Zuerst prüfen, ob ein nicht-brechendes Update der betroffenen Abhängigkeit verfügbar ist. Ausnahmen sind nur für nicht zeitnah behebbare transitive Befunde zulässig.
2. Die GHSA-ID aus dem aktuellen Audit-JSON übernehmen — keine ungefähren IDs, keine Wildcards und keine pauschalen Paket-Ausnahmen.
3. Paket, Advisory-Liste, fachliche Begründung, Dependency-Path, aktuelles `createdAt` und ein neues `expiresAt` höchstens 90 Tage später eintragen.
4. Den lokalen Lauf `node scripts/audit-npm-security.mjs` ausführen und prüfen, dass die Ausnahme im `npm-audit-scan.log` ausdrücklich als aktiv erscheint.
5. Bei Ablauf die Ausnahme entfernen, durch ein Update ersetzen oder mit erneuter Begründung, neuem `createdAt` und erneut maximal 90-tägiger Frist erneuern.

Neue Advisories desselben Pakets sind nicht automatisch gedeckt, weil jede GHSA einzeln und exakt hinterlegt sein muss.

## NuGet-Sicherheitsbaseline

Die NuGet-Befundsbewertung bleibt fachlich unverändert: Es gibt keinen NuGet-Ausnahmemechanismus und keine neue Filterregel. Damit der Gesamtscan nicht aus einem bereits bekannten, separaten Grund dauerhaft rot bleibt, wurde die zum Implementierungsstand patchbare NuGet-Baseline begrenzt bereinigt:

- Direkte `Microsoft.*`/`System.*`-Paketreferenzen der 10.0.x-Linie wurden gemeinsam von `10.0.15` auf `10.0.16` angehoben.
- `Microsoft.AspNetCore.Mvc.Core` wurde innerhalb der vorhandenen 2.3.x-Linie von `2.3.14` auf `2.3.15` angehoben.
- `Microsoft.Bcl.Cryptography` `10.0.16` ist in `FinanceManager.Infrastructure`, `FinanceManager.Web` und `FinanceManager.Tests` als direkter Patch-Pin enthalten.
- `Microsoft.Extensions.Validation` `10.0.16` ist in `FinanceManager.Tests` als direkter Patch-Pin enthalten.

Die beiden direkten Pins sind notwendig, weil die upstream Pakete weiterhin verwundbare Mindestversionen deklarieren können und NuGet ohne direkten Pin diese Mindeststände auflösen würde. Es erfolgte bewusst kein Sprung auf eine neue Major-Linie. Neue oder später veröffentlichte NuGet-Befunde werden durch dieses Verfahren nicht verdeckt und sind separate Security-Befunde.

## Playwright-Bezug

Die Browserinstallation in PR- und Staging-CI verwendet keinen ad hoc bezogenen `npx playwright@<version>`-Download mehr. Die Root-`package.json` enthält stattdessen exakt:

```json
"playwright": "1.65.1"
```

Die Version ist auf das NuGet-Paket `Microsoft.Playwright` `1.65.1` der .NET-E2E-Tests abgestimmt. `@playwright/test` wird nicht verwendet, weil die E2E-Tests xUnit/.NET-Tests sind und keinen JavaScript-Testrunner besitzen.

Nach `npm ci` lautet der CI-Befehl:

```text
node node_modules/playwright/cli.js install --with-deps
```

Der direkte Aufruf der im installierten Paket enthaltenen CLI erzwingt den lockfile-geprüften Bezug und vermeidet jeden npx-Fallback außerhalb der Root-`package-lock.json`. Der separate Screenshot-Baum `scripts/screenshots` behält sein eigenes npm-Manifest und ist nicht Teil dieser Root-Toolchain.

## SHA-Pinning externer GitHub Actions

Alle externen `uses:`-Referenzen unter `.github/workflows/` und `.github/actions/` werden als vollständiger 40-stelliger Commit-SHA mit exaktem Versionskommentar eingebunden:

```yaml
uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7.0.1
```

Zum Implementierungsstand gelten diese Pins:

| Action | Commit-SHA | Kommentar |
|--------|------------|-----------|
| `actions/checkout` | `3d3c42e5aac5ba805825da76410c181273ba90b1` | `# v7.0.1` |
| `actions/setup-dotnet` | `0f4a354dd5547a28c70b7853dbd95d5b67886e73` | `# v6.1.0` |
| `actions/setup-node` | `8fccf151e3ba8038c300f83b40c8fd1e94f9c5ce` | `# v7.2.0` |
| `actions/upload-artifact` | `cf430e030ddbb5b0abf93d22962f4752f3646cd9` | `# v7.0.2` |

Lokale Composite Actions bleiben unverändert in der Form `uses: ./.github/actions/...`, weil sie zum selben Repository-Checkout gehören. Es gibt bewusst keinen Advisory-Scan der Action-Repositories selbst; der Actions-Umfang dieses Gates ist auf das immutable Pinning begrenzt.

Dependabot benötigt keine Konfigurationsänderung: `.github/dependabot.yml` ist bereits wöchentlich für `package-ecosystem: github-actions` gegen `staging` aktiv. Dependabot unterstützt SHA-Pins mit exaktem Versionskommentar und kann künftige Action-Updates als Pull Requests vorschlagen.

Die Konvention wird durch `scripts/workflow-security.test.mjs` automatisiert geprüft. Der Test lehnt mutable `@vX`-Referenzen, fehlende SHA-Pins, Major-Tag-Kommentare wie `# v7` und ad hoc bezogene Playwright-CLI-Versionen ab. Außerdem prüft er, dass `scan-npm: 'true'` nur in `security-scan.yml` vorkommt.

## Evidenz aus dem Architektur-Sicherheitsreview

Die Umsetzung bezieht sich direkt auf das ungemergte Architektur-Sicherheitsreview aus PR #648:

- Datei: `Docs/maintenance/architecture-security-review-2026-12.md`
- Branch: `origin/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview`
- Commit: `4bf73a5b47ccbd435cb5b94fd64a38e61534690a`
- Blob: `df528f34b6a4cfa67a3b87e213cd8a5f98aff3e9`

Die Datei wurde nicht in diesen Branch kopiert, sondern ist als externe Git-Evidenz zu verstehen. Befund **E-1** stellt dort fest, dass das bisherige Security-Gate npm und GitHub-Actions-Versionen nicht mit einem Advisory-Gate abdeckt. Empfehlung **M-9** schlägt die Einbeziehung von npm und Actions in das Security-Gate vor. Dieser Umsetzungsstand adressiert beide Punkte durch das npm-Gate mit maschinell geprüften Ausnahmen und das projektweite SHA-Pinning der externen Actions.
