# Umsetzungsplan: npm- und GitHub-Actions-Ökosysteme ins Security-Gate einbeziehen (Issue #662)

Branch: `task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action`
Basis: `staging`

## Zielbild und Übersicht

Der wöchentliche Workflow `security-scan.yml` wird um ein npm-Security-Gate für die Root-`package-lock.json` ergänzt. Der bisher ad hoc bezogene Playwright-CLI-Bedarf der CI wird als exakt gepinnte npm-`devDependency` in Root-`package.json`/Lock-Datei überführt, die derzeit behebbaren high/critical-npm-Befunde werden durch eine nicht-brechende Aktualisierung der Release-Tooling-Lock-Abhängigkeiten beseitigt, und verbleibende nicht fixbare transitive Advisories werden über eine maschinell geprüfte, befristete Ausnahme-Liste behandelt. Zusätzlich werden alle externen `uses:`-Referenzen unter `.github/workflows/` und `.github/actions/` auf vollständige Commit-SHAs mit Versionskommentar umgestellt. Damit der Wochenscan nachweisbar in einem sauberen Endzustand landen kann, wird die bereits rote NuGet-Baseline begrenzt auf die vorhandenen, patchbaren Sicherheitsbefunde aktualisiert — inklusive gezielter direkter Patch-Pins für zwei transitive Pakete, deren upstream Mindestversionen weiterhin verwundbar wären; die NuGet-Gate-Logik, PR-/Staging-CI-Verhalten und Dependabot-Grundkonfiguration bleiben fachlich unverändert.

## Scope-Klärung

Verbindliche fachliche Abgrenzung vor der Umsetzung — übernommen bzw. konkretisiert aus dem Abschnitt `Fachlicher Scope` der `requirement.md`; die vom Repository-Inhaber getroffenen Entscheidungen (nur Wochenscan, Schwellwert `high`, Playwright in `package.json`, SHA-Pinning im Scope, PR-#648-Evidenz) sind hier bereits eingearbeitet:

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Ein vollständiger Lauf des Workflows `security-scan.yml` über die deklarierten Root-Abhängigkeitsökosysteme NuGet (`FinanceManager.sln`, direkt + transitiv) und npm (Root-`package-lock.json` der semantic-release-/CI-Toolchain, direkt + transitiv, einschließlich des neuen Root-`playwright`-Pakets). Die separaten npm-Bäume `scripts/screenshots` und `scripts/stitch` gehören nicht zur Verarbeitungseinheit. |
| Auslösende Ereignisse | Zeitgesteuerter Schedule montags 04:00 UTC sowie manueller `workflow_dispatch` von `security-scan.yml`. PR- und Staging-CI lösen weiterhin nur das NuGet-Gate aus. |
| Erwartete Wirkung | Der Workflow scheitert sichtbar rot, wenn NuGet-Befunde nach bestehender Regel oder nicht ausgenommene npm-Advisories mit Severity `high`/`critical` vorliegen. NuGet- und npm-Scanlogs liegen unabhängig vom Ergebnis als separate Artefakte vor. Das npm-Ergebnis ist maschinell und menschenlesbar nachvollziehbar; moderate npm-Befunde werden ausgewiesen, führen aber nicht zum Fail. |
| Umgang mit fehlenden Objekten | `package-lock.json` existiert und wird wiederverwendet, aber mit `playwright` und den nicht-brechenden Sicherheitsupdates regeneriert. `scripts/audit-npm-security.mjs`, `.github/security/npm-audit-exceptions.json` und `Docs/maintenance/security-scan-gate.md` existieren noch nicht und werden erzeugt. Node 26 ist im Wochenscan noch nicht eingerichtet und wird als Workflow-Schritt ergänzt. Fehlen zur Laufzeit `package-lock.json`, die Ausnahme-Datei oder Node/npm trotz aktiviertem npm-Scan, endet der npm-Scan mit einer eindeutigen Konfigurationsfehlermeldung statt stillschweigendem Überspringen. Lokale Composite Actions werden wiederverwendet und nicht verworfen. |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Kein npm-Gate in `pr-staging-ci.yml` und `staging-ci.yml` | Vom Repository-Inhaber verbindlich entschieden; dort bleibt die Composite Action mit Standard-`scan-npm: false` NuGet-only. | bestätigt (Vorgabe requirement.md, 2026-12-11) |
| 2 | Keine automatische Behebung im Gate (`npm audit fix` o. ä.) | Das Gate ist eine Prüfung, kein Mutationsmechanismus; Updates erfolgen bewusst im Implementierungs- bzw. späteren Dependency-PR. | bestätigt (Vorgabe requirement.md, 2026-12-11) |
| 3 | Kein Advisory-Scan der GitHub Actions selbst | Der Actions-Umfang ist verbindlich auf SHA-Pinning begrenzt; GHSA-Scanning von Action-Repositories wäre ein zusätzliches Werkzeug/Verfahren. | bestätigt (Vorgabe requirement.md, 2026-12-11) |
| 4 | Keine Änderung am Dependabot-Verhalten und keine zusätzlichen Dependabot-Ziele für `scripts/screenshots`/`scripts/stitch` | Dependabot für NuGet, Root-npm und GitHub Actions ist bereits wöchentlich gegen `staging` aktiv; die nested Tooling-Bäume sind nicht Teil der angeforderten semantic-release-Kette. | bestätigt (Vorgabe requirement.md, 2026-12-11) |
| 5 | Nested npm-Lockfiles `scripts/screenshots/package-lock.json` und `scripts/stitch/package-lock.json` werden nicht in den Scan einbezogen | Die Anforderung benennt ausdrücklich die Root-`package-lock.json`/semantic-release-Kette. Eine Ausweitung würde zusätzliche Tooling-Abhängigkeiten und Ausnahmen ohne fachlichen Auftrag verändern. | bestätigt (abgeleitet aus requirement.md, 2026-12-11) |
| 6 | Das NuGet-Gate erhält keinen neuen Ausnahmemechanismus und keine geänderte Scanner-/Fail-Logik; darüber hinaus erfolgt keine allgemeine NuGet-Modernisierung oder Major-/Minor-Anhebung | Die Anforderung sagt ausdrücklich, NuGet-Befunde behalten ihr bestehendes Verhalten. Lediglich die zum Planungsstand bereits vorhandenen, durch Patch-Versionen behebbaren NuGet-Sicherheitsbefunde werden als Validierungsvoraussetzung bereinigt, damit der Wochenscan nicht aus einem bereits bekannten, separaten Grund dauerhaft rot bleibt. | bestätigt (konkretisiert aus requirement.md und der Endzustandsvorgabe, 2026-12-11) |
| 7 | Die organisatorische Wiedereröffnung des geschlossenen GitHub-Issues ist nicht Teil der Implementierung | Issue-Status ist keine technische Voraussetzung für Workflow-/npm-Änderungen und wird außerhalb des Branches verwaltet. | bestätigt (Vorgabe requirement.md, 2026-12-11) |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Platzierung der npm-Scanlogik | Die bestehende lokale Composite Action `.github/actions/security-scan` wird um den String-Input `scan-npm` (Default `'false'`) sowie die npm-spezifischen Inputs `npm-exceptions-path` und `npm-artifact-name` erweitert; nur `security-scan.yml` übergibt `scan-npm: 'true'`. | Die Scanlogik bleibt an genau einer Stelle und folgt dem im Workflow-Kommentar genannten No-Duplication-Prinzip. Der Default verhindert eine Verhaltensänderung in PR-/Staging-CI. Eine zweite Composite Action nur für npm würde den Gate-/Artefakt-Zusammenhang künstlich zerteilen. |
| Ausnahmemechanismus | Neues, repo-eigenes Node-Skript `scripts/audit-npm-security.mjs` wertet `npm audit --audit-level=high --json` aus und filtert ausschließlich exakt hinterlegte `(package, GHSA)`-Paare aus `.github/security/npm-audit-exceptions.json`; nicht fixbare Abhängigkeitsketten werden rekursiv neu bewertet. | `npm audit` kennt keine Ignore-Liste. Ein eigenes kleines Skript ist transparent, testbar und vermeidet eine neue Drittanbieter-Laufzeitabhängigkeit. Exakte GHSA-/Paket-Bindung verhindert, dass zukünftige Advisories unbemerkt pauschal mitausgenommen werden; eine reine manuelle Dokumentation wäre nicht CI-wirksam. |
| Befristung von Ausnahmen | Jede Ausnahme trägt `reason`, `dependencyPath`, `createdAt` und ein verpflichtendes `expiresAt`; abgelaufene, unvollständige oder mehr als 90 Tage nach `createdAt` endende Einträge sind Konfigurationsfehler. Bei Erneuerung wird `createdAt` erneut gesetzt, sodass auch jede verlängerte Frist maximal 90 Tage beträgt. | Verhindert dauerhafte, ungeprüfte Security-Ausnahmen und erzwingt eine erneute Bewertung, ohne den Wochenscan bei einem real nicht fixbaren Advisory dauerhaft rot zu machen. |
| Bereinigung vor Gate-Aktivierung | Vor Aktivierung des Gates werden `semantic-release` auf `26.0.2` angehoben und `playwright` aufgenommen. Danach wird die Lock-Datei zuerst mit `npm install --package-lock-only --ignore-scripts` auf die geänderten Root-Manifeste synchronisiert; erst anschließend wird `npm audit fix --package-lock-only --ignore-scripts` **ohne** `--force` für die nicht-brechenden transitiven Sicherheitsupdates ausgeführt. | Eine kontrollierte Probe gegen den aktuellen Registry-/Audit-Stand zeigt: `cross-spawn` wird auf `7.1.2`, `handlebars` auf `4.7.10` und `undici` auf eine nicht mehr betroffene 7.30.x-Version gehoben; critical verschwindet vollständig. Als high bleiben nur die transitive `npm`/`tar`-Kette sowie moderate Befunde unterhalb des Schwellwerts übrig. Das ist eine nachweisbar bessere Ausgangslage als ein sofort dauerhaft rotes Gate. |
| NuGet-Sicherheitsbaseline | Alle vorhandenen direkten `Microsoft.*`/`System.*`-Paketreferenzen der 10.0.x-Linie werden gemeinsam von `10.0.15` auf `10.0.16` angehoben; `Microsoft.AspNetCore.Mvc.Core` wird innerhalb der vorhandenen 2.3.x-Linie von `2.3.14` auf `2.3.15` angehoben. Zusätzlich werden die beiden verwundbaren transitiven Pakete gezielt direkt auf `10.0.16` gepinnt: `Microsoft.Bcl.Cryptography` in den Projekten mit direkten IdentityModel-Referenzen (`FinanceManager.Infrastructure`, `FinanceManager.Web`, `FinanceManager.Tests`) und `Microsoft.Extensions.Validation` in `FinanceManager.Tests`. Es erfolgt bewusst kein Sprung auf 11.x und keine Ausnahme-/Filterlogik für NuGet. | Die zum Inventurstand gemeldeten Advisories sind in genau diesen Patch-Ständen behoben (`10.0.16` bzw. `2.3.15`). Die Microsoft-/EF-/Identity-Paketfamilie muss wegen transitiver Versionsabhängigkeiten gemeinsam angehoben werden. Die Transitive-Pins sind erforderlich, weil `Microsoft.IdentityModel.Tokens` auch in der aktuellen 8.x-Linie nur eine Mindestabhängigkeit `Microsoft.Bcl.Cryptography >= 10.0.2` deklariert und `bunit` nur Mindeststände der AspNetCore-Components-Kette `>= 10.0.13`; NuGet würde ohne direkten Pin weiterhin die verwundbaren Minimalversionen auflösen. Eine kontrollierte Probe in einer temporären Projektkopie mit genau diesen Änderungen ergab `dotnet list FinanceManager.sln package --vulnerable --include-transitive` mit Exit-Code 0 und ohne GHSA-Treffer. Ein Major-/Framework-Wechsel wäre dagegen außerhalb dieses Infrastruktur-Issues. Diese begrenzte Bereinigung verändert die NuGet-Gate-Regel nicht, sondern schafft die Voraussetzung für einen grünen Gesamtscan. |
| Erste npm-Ausnahme | Nur die nach der nicht-brechenden Bereinigung verbleibenden high-Advisories von `tar` unter `node_modules/npm/node_modules/tar` werden einzeln per GHSA ausgenommen; das übergeordnete `npm`-Finding wird nicht separat pauschal ausgenommen, sondern verliert durch die rekursive Auswertung seine high/critical-Gate-Relevanz, wenn alle high/critical-Ursachen in `tar` ausgenommen sind. Verbleibende moderate Ursachen in `tar`/`glob`/`minimatch` werden weiterhin berichtet. | Zum Planungsstand sind dies 22 high-GHSA-Einträge in der Kette `semantic-release` → `@semantic-release/npm` → `npm` → `tar`; der einzige moderate `tar`-Befund bleibt nicht Teil der Ausnahme. `npm` liefert die verwundbare `tar`-Version selbst in aktueller Version mit; der von npm vorgeschlagene Downgrade-Pfad auf `semantic-release@21.1.2` ist ein Breaking Change und keine zulässige Behebung. Zusätzlich ist `@semantic-release/npm` in `release.config.js` nicht als aktives Plugin konfiguriert, sodass der betroffene Packaging-/Tar-Pfad im tatsächlichen Release-Lauf nicht ausgeführt wird. Die exakte GHSA-Liste wird bei Implementierung aus dem dann aktuellen Audit-JSON erzeugt und im Log belegt, weil Advisory-Datenbanken zeitabhängig sind. |
| Playwright-Paket und Version | `playwright` wird als exakte `devDependency` mit Version `1.65.1` in Root-`package.json` aufgenommen; `@playwright/test` wird nicht verwendet. | Das npm-Paket `playwright` stellt die benötigte CLI `playwright install`; `@playwright/test` ist ein JS-Testrunner, der im .NET/xUnit-Setup nicht existiert. `1.65.1` ist exakt auf die bereits verwendete NuGet-Version `Microsoft.Playwright` `1.65.1` abgestimmt und damit weniger riskant als sowohl der alte CI-Stand `1.64.1` als auch ein unkoordiniertes Latest (`1.66.0`). Die Lizenz ist Apache-2.0 (kein Copyleft-Risiko). |
| Playwright-Aufruf | In `pr-staging-ci.yml` und `staging-ci.yml` wird nach `npm ci` `node node_modules/playwright/cli.js install --with-deps` verwendet. | Der direkte Aufruf der im installierten Paket enthaltenen CLI-Datei erzwingt den lokalen, lockfile-geprüften Bezug und vermeidet jeden npx-Fallback-Download außerhalb der Lock-Datei; gleichzeitig ist der Aufruf über `node` auf Windows- und Linux-Runnern gleichermaßen nutzbar. |
| SHA-Pinning | Alle externen Actions werden als `owner/repo@<40-stelliger-commit-sha> # vX.Y.Z` eingebunden. Der SHA wird unmittelbar vor der Änderung mit `git ls-remote` für den bisherigen Major-Tag erneut aufgelöst; als Kommentar wird der höchste exakte `vX.Y.Z`-Release-Tag gewählt, dessen dereferenziertes Ziel derselbe Commit ist. Zum Planungsstand sind das `actions/checkout` → `# v7.0.1`, `actions/setup-dotnet` → `# v6.1.0`, `actions/setup-node` → `# v7.2.0` und `actions/upload-artifact` → `# v7.0.2`. Lokale `uses: ./.github/actions/...` bleiben unverändert. | Vollständige SHAs sind immutable; ein exakter Versionskommentar ist das von Dependabot unterstützte Update-Muster. Ein Kommentar nur mit dem mutablen Major-Tag (`# v7`/`# v6`) wäre für Dependabot dagegen kein verlässliches neueres-Versions-Signal. Die Inventur-SHAs sind Momentaufnahmen und werden wegen der Mutabilität der Major-Tags nicht blind übernommen. Lokale Actions stammen aus demselben Checkout und benötigen kein externes Pinning. Workflow Dependency Lockfiles (`gh actions-lock`) wären zwar eine neuere Alternative, sind aber nicht die verbindlich gewählte Lösung dieses Issues. |
| Dokumentationsziel | Neues Betreiberdokument `Docs/maintenance/security-scan-gate.md`; die PR-#648-Datei wird nicht kopiert, sondern als externe Git-Evidenz mit Branch `origin/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview`, Commit `4bf73a5b47ccbd435cb5b94fd64a38e61534690a` und Blob `df528f34b6a4cfa67a3b87e213cd8a5f98aff3e9` zitiert. | `Docs/maintenance/` ist der vorhandene Ort für Betreiberprozesse. PR #648 ist geschlossen und ungemergt; eine Komplettübernahme des Architektur-Reviews wäre außerhalb dieses Issues. Die zitierte Evidenz trifft diese Umsetzung direkt: Befund E-1 stellt fest, dass das Security-Gate npm und GitHub-Actions-Versionen nicht mit einem Advisory-Gate abdeckt; Empfehlung M-9 schlägt genau die Einbeziehung von npm/Actions in das Security-Gate vor. |
| Strukturelle Absicherung | Neue Node-Tests `scripts/audit-npm-security.test.mjs` und `scripts/workflow-security.test.mjs`; der vorhandene npm-Script `test:release-version` wird um diese Testdateien erweitert. | Es gibt keine Anwendungskomponente, aber die Audit-Filterlogik und die projektweite Pinning-Konvention sind fehleranfällig. Die vorhandene Node-Testinfrastruktur ist der passende, bereits etablierte Mechanismus; UI-/Browser-E2E-Tests wären ohne UI nicht aussagekräftig. |

## Programmabläufe

### Wöchentlicher Security-Scan mit NuGet und npm

1. `security-scan.yml` wird durch den Schedule (`cron: '0 4 * * 1'`) oder manuell per `workflow_dispatch` gestartet.
2. Der Job checkt das Repository aus und richtet weiterhin .NET 10 ein; neu zusätzlich Node 26 über `actions/setup-node` (SHA-gepinnt), damit `node`/`npm` der Root-Engine `>=26.13` entsprechen.
3. `dotnet restore` läuft wie bisher.
4. Der Schritt `Scan for vulnerable packages` ruft `./.github/actions/security-scan` mit bestehendem `solution-path`/`artifact-name` und neu `scan-npm: 'true'` auf.
5. Die Composite Action führt zuerst den unveränderten NuGet-Scan aus, schreibt `vulnerable-packages-scan.log` und markiert den Job bei erkannten NuGet-Befunden als fehlgeschlagen.
6. Der npm-Schritt der Composite Action läuft mit `if: always() && inputs.scan-npm == 'true'`, damit das npm-Ergebnis auch dann erzeugt wird, wenn der NuGet-Scan bereits einen Befund gemeldet hat.
7. Der npm-Schritt prüft zuerst die Verfügbarkeit von `node`, `npm`, `package-lock.json` und `.github/security/npm-audit-exceptions.json`; bei fehlender Voraussetzung wird eine eindeutige Konfigurationsfehlermeldung ausgegeben und zusätzlich in `npm-audit-scan.log` geschrieben, damit auch dieser Fehlerpfad ein Artefakt erzeugt. Der Schritt schlägt anschließend fehl.
8. `scripts/audit-npm-security.mjs` startet plattformübergreifend `npm audit --audit-level=high --json` (unter Windows den npm-CMD-Shim), akzeptiert dabei sowohl Exit-Code 0 als auch den befundbedingten Exit-Code 1, parst stdout als Audit-JSON und bricht bei nicht parsebarer Ausgabe/Registry- oder Lockfile-Fehlern mit einem klaren Fehler ab.
9. Das Skript validiert die Ausnahme-Datei, filtert nur unexpired, exakt passende `(package, GHSA)`-Ausnahmen und propagiert die verbleibenden high/critical-Befunde über `via`-Abhängigkeitsverweise. Es schreibt `npm-audit-report.json` als maschinenlesbares Ergebnisobjekt mit Schwellwert, Gesamtstatus, Zählungen, aktiven Ausnahmen, verbleibenden gate-relevanten Befunden, moderaten Report-only-Befunden und eingebettetem Audit-Roh-JSON sowie `npm-audit-scan.log` als lesbare Übersicht.
10. Das Skript endet mit Exit-Code 1, wenn mindestens ein nicht ausgenommener high/critical-Befund verbleibt oder die Konfiguration ungültig ist; sonst mit Exit-Code 0. Moderate/low-Befunde werden nur berichtet.
11. Die bestehende NuGet-Artefaktstufe lädt `vulnerable-packages-scan.log` weiterhin mit `if: always()` hoch. Eine neue zweite Artefaktstufe lädt bei aktiviertem npm-Scan ebenfalls mit `if: always()` `npm-audit-scan.log` und `npm-audit-report.json` unter `npm-artifact-name` mit `retention-days: 14` hoch.
12. Der Workflow ist grün nur dann, wenn sowohl NuGet- als auch npm-Teilscan ohne nicht ausgenommene gate-relevante Befunde sind. Er ist rot, wenn einer der beiden Teilscans fehlschlägt; beide Logs bleiben als Artefakte sichtbar.

Beteiligte Klassen/Komponenten: `.github/workflows/security-scan.yml`, `.github/actions/security-scan/action.yml`, `scripts/audit-npm-security.mjs`, `.github/security/npm-audit-exceptions.json`, `actions/upload-artifact`

### NuGet-Sicherheitsbaseline bereinigen

1. Alle direkten `Microsoft.*`/`System.*`-Paketreferenzen mit Version `10.0.15` in den sieben vorhandenen Projektdateien werden gemeinsam auf `10.0.16` angehoben.
2. `Microsoft.AspNetCore.Mvc.Core` in `FinanceManager.Tests/FinanceManager.Tests.csproj` wird von `2.3.14` auf `2.3.15` angehoben.
3. `Microsoft.Bcl.Cryptography` wird als gezielter transitiver Patch-Pin `10.0.16` in `FinanceManager.Infrastructure`, `FinanceManager.Web` und `FinanceManager.Tests` ergänzt; `Microsoft.Extensions.Validation` wird als gezielter transitiver Patch-Pin `10.0.16` in `FinanceManager.Tests` ergänzt.
4. `dotnet restore FinanceManager.sln` löst dadurch die bislang verwundbaren transitiven Mindeststände `Microsoft.Bcl.Cryptography` `10.0.2` und `Microsoft.Extensions.Validation` `10.0.13` in den gepatchten 10.0.16-Ständen auf.
5. `dotnet list FinanceManager.sln package --vulnerable --include-transitive` wird erneut ausgeführt. Neue oder seither unfixierte Befunde werden nicht durch diese Aufgabe ausgeblendet; sie wären ein separater aktueller Security-Befund. Die bekannten Inventur-Befunde GHSA-47j5-f64q-w7xc, GHSA-fq9x-gv3c-8fxr, GHSA-jhxf-6qff-p2jg, GHSA-c35g-x539-955v und GHSA-rqwp-67g9-2w53 müssen verschwunden sein.
6. Die NuGet-Scanner- und Textauswertungslogik bleibt unverändert.

Beteiligte Klassen/Komponenten: `FinanceManager.Web.csproj`, `FinanceManager.Application.csproj`, `FinanceManager.Domain.csproj`, `FinanceManager.Infrastructure.csproj`, die drei Testprojektdateien, `dotnet list package --vulnerable`

### Playwright-Bezug über die Root-Lock-Datei

1. `package.json` erhält exakt `"playwright": "1.65.1"` als `devDependency`.
2. `semantic-release` wird auf `26.0.2` gehoben; anschließend wird `package-lock.json` einschließlich nicht-brechender Audit-Fixes regeneriert.
3. `npm ci` in `pr-staging-ci.yml` und `staging-ci.yml` installiert dadurch die Playwright-CLI integritätsgeprüft aus der Root-Lock-Datei.
4. Beide Workflows ersetzen `npx playwright@1.64.1 install --with-deps` durch `node node_modules/playwright/cli.js install --with-deps`.
5. Die .NET-E2E-Tests verwenden weiterhin NuGet `Microsoft.Playwright` 1.65.1; der npm-Bezug dient ausschließlich der Browserinstallation.
6. Der separate Screenshot-Baum `scripts/screenshots` bleibt bei seinem eigenen `playwright` 1.62.0 unverändert.

Beteiligte Klassen/Komponenten: `package.json`, `package-lock.json`, `.github/workflows/pr-staging-ci.yml`, `.github/workflows/staging-ci.yml`, `FinanceManager.Tests.E2E`

### Projektweites SHA-Pinning externer Actions

1. Vor der Bearbeitung werden die bisher verwendeten Major-Tags erneut per `git ls-remote` auf den Ziel-Commit aufgelöst — bei annotierten Tags über das `^{}`-Dereferencing — und zusätzlich der höchste exakte `vX.Y.Z`-Tag ermittelt, dessen dereferenziertes Ziel derselbe Commit ist.
2. Jede externe Referenz wird auf den zum Auflösungszeitpunkt aktuellen vollständigen Commit-SHA umgestellt und mit diesem exakten Release-Tag als Kommentar versehen, z. B. `uses: actions/checkout@<sha> # v7.0.1`.
3. Die Umstellung erfolgt an allen in der Querschnittsliste genannten externen Stellen in Workflows und Composite Actions; die vier Workflow-Dateien ohne `uses:` bleiben unverändert.
4. Lokale Composite Actions bleiben als `uses: ./.github/actions/...` erhalten.
5. `scripts/workflow-security.test.mjs` liest alle `.github/workflows/*.yml` und `.github/actions/*/action.yml` und lehnt externe `uses:`-Referenzen ab, die keinen 40-stelligen Hex-SHA plus exakten `# vX.Y.Z`-Versionskommentar tragen.
6. Dependabot benötigt keine Konfigurationsänderung, weil `package-ecosystem: github-actions` bereits wöchentlich gegen `staging` aktiv ist und SHA+Tag-Kommentar unterstützt.

Beteiligte Klassen/Komponenten: alle Dateien unter `.github/workflows/` und `.github/actions/`, `.github/dependabot.yml` (unverändert), `scripts/workflow-security.test.mjs`

### Pflege und Erneuerung einer npm-Ausnahme

1. Zeigt ein Scan einen high/critical-Befund, prüft die zuständige Person zuerst, ob ein nicht-brechendes Update der betroffenen Abhängigkeit verfügbar ist; Ausnahmen sind nur für nicht zeitnah behebbare transitive Befunde zulässig.
2. Für eine neue Ausnahme wird die GHSA aus dem Audit-JSON in `.github/security/npm-audit-exceptions.json` aufgenommen, zusammen mit betroffenem Paket, Dependency-Path, fachlicher Begründung, Erstellungsdatum und Ablaufdatum.
3. Der nächste Scan weist die Ausnahme im `npm-audit-scan.log` ausdrücklich als aktiv aus.
4. Neue Advisories desselben Pakets sind nicht automatisch gedeckt, weil die GHSA exakt hinterlegt sein muss.
5. Ist `expiresAt` erreicht, die Frist länger als 90 Tage oder das Format ungültig, schlägt der Scan mit Konfigurationsfehler fehl; die Ausnahme muss dann entfernt, durch ein Update ersetzt oder mit neuer Begründung, neuem `createdAt` und erneut maximal 90-tägiger Frist erneuert werden.

Beteiligte Klassen/Komponenten: `.github/security/npm-audit-exceptions.json`, `scripts/audit-npm-security.mjs`, `Docs/maintenance/security-scan-gate.md`

## Neue Klassen

Keine Anwendungsklassen. Für diese Infrastrukturaufgabe werden stattdessen folgende neue Artefakte erstellt:

| Artefakt | Typ | Zweck |
|----------|-----|-------|
| `scripts/audit-npm-security.mjs` | Node-Skript / Gateway zu `npm audit` | Führt den Audit aus, validiert Ausnahmen, filtert exakt hinterlegte Advisories, erzeugt JSON-/Textlogs und liefert den Gate-Exit-Code. |
| `scripts/audit-npm-security.test.mjs` | Node-Testdatei | Unit-/Fixture-Tests der Filter-, Propagations-, Datums- und Fehlerlogik. |
| `scripts/workflow-security.test.mjs` | Node-Testdatei | Textuelle Guard-Tests für SHA-Pinning, Playwright-Bezug und Weekly-only-Aktivierung des npm-Gates. |
| `.github/security/npm-audit-exceptions.json` | JSON-Konfiguration | Befristete, dokumentierte Advisory-Ausnahmen für das npm-Gate. |
| `Docs/maintenance/security-scan-gate.md` | Betreiberdokumentation | Dokumentiert Scope, Schwellwert, Artefakte, Fail-Verhalten, Ausnahmeprozess, Actions-Pinning und PR-#648-Evidenz. |

## Änderungen an bestehenden Klassen

Keine Anwendungsklassen. Bestehende Infrastrukturdateien ändern sich wie folgt:

### `.github/actions/security-scan/action.yml` (Composite Action)

- **Neue Inputs:** `scan-npm` (`'true'`/`'false'`, Default `'false'`) — aktiviert den npm-Teilscan; `npm-exceptions-path` (Default `.github/security/npm-audit-exceptions.json`) — Pfad zur Ausnahme-Datei; `npm-artifact-name` (Default `npm-audit-scan`) — Name des npm-Artefakts.
- **Neue Schritte:** npm-Voraussetzungs-/Audit-Schritt mit `if: always() && inputs.scan-npm == 'true'`; npm-Artefakt-Upload mit derselben Bedingung und — analog zum NuGet-Log — `retention-days: 14`.
- **Geänderte Schritte:** Beschreibung und Kommentare werden von NuGet-only auf NuGet plus optionalem npm-Gate präzisiert; `actions/upload-artifact` wird SHA-gepinnt.
- **Unverändert:** NuGet-Scanner, Erkennungslogik und Standardverhalten für PR-/Staging-CI.

### `.github/workflows/security-scan.yml` (Workflow)

- **Neue Schritte:** `Setup Node.js` mit Node 26 vor dem Scan.
- **Geänderte Schritte:** Aufruf der Composite Action erhält `scan-npm: 'true'`; externe Actions werden SHA-gepinnt; Kopfkommentare beschreiben NuGet plus npm statt NuGet-only.
- **Unverändert:** Schedule, `workflow_dispatch`, Concurrency, Windows-Runner und `dotnet restore`.

### `.github/workflows/pr-staging-ci.yml` (Workflow)

- **Geänderte Schritte:** Browserinstallation wird auf `node node_modules/playwright/cli.js install --with-deps` umgestellt; alle externen `uses:` werden SHA-gepinnt.
- **Unverändert:** Aufruf der Security-Composite-Action ohne `scan-npm`; dadurch kein npm-Gate in der PR-CI.

### `.github/workflows/staging-ci.yml` (Workflow)

- **Geänderte Schritte:** Browserinstallation analog PR-CI; alle externen `uses:` werden SHA-gepinnt.
- **Unverändert:** Aufruf der Security-Composite-Action ohne `scan-npm`; dadurch kein npm-Gate in der Staging-CI.

### `.github/workflows/release.yml`, `staging-to-main-promotion.yml`, `sync-staging-with-main.yml` (Workflows)

- **Geänderte Schritte:** ausschließlich SHA-Pinning der externen `uses:`-Referenzen.
- **Unverändert:** Release-, Promotions- und Backmerge-Logik.

### `.github/actions/build-and-package/action.yml` (Composite Action)

- **Geänderte Schritte:** `actions/setup-dotnet` wird SHA-gepinnt.
- **Unverändert:** Build-, Publish-, Packaging- und Manifest-Verhalten.

### Projektdateien `FinanceManager.*/*.csproj` (NuGet-Manifeste)

- **Geänderte Paketversionen:** Alle direkten `Microsoft.*`/`System.*`-Referenzen `10.0.15` → `10.0.16` in `FinanceManager.Web`, `FinanceManager.Application`, `FinanceManager.Domain`, `FinanceManager.Infrastructure`, `FinanceManager.Tests`, `FinanceManager.Tests.Integration` und `FinanceManager.Tests.E2E`.
- **Geänderte Paketversion:** `Microsoft.AspNetCore.Mvc.Core` `2.3.14` → `2.3.15` in `FinanceManager.Tests`.
- **Neue gezielte Transitive-Pins:** `Microsoft.Bcl.Cryptography` `10.0.16` in `FinanceManager.Infrastructure`, `FinanceManager.Web` und `FinanceManager.Tests`; `Microsoft.Extensions.Validation` `10.0.16` in `FinanceManager.Tests`. Diese Pins sind keine neue Produktivfunktion, sondern die NuGet-übliche Auflösung verwundbarer transitiver Mindestversionen auf den gepatchten Patchstand.
- **Unverändert:** Zielframework `net10.0`, Projektreferenzen, übrige Paketmajorstände und die NuGet-Gate-Logik.

### `package.json` / `package-lock.json` (npm-Manifeste)

- **Neue Abhängigkeit:** `playwright` `1.65.1` exakt als `devDependency`.
- **Geänderte Abhängigkeit:** `semantic-release` `26.0.1` → `26.0.2`.
- **Lock-Datei:** vollständige, npm-konsistente Regeneration/Aktualisierung einschließlich nicht-brechender Sicherheitsupdates der transitiven Pakete.
- **Script:** `test:release-version` um die beiden neuen Node-Testdateien erweitern.

## Datenbankmigrationen

Keine.

## Validierungsregeln

Die verbindliche Struktur der Ausnahme-Datei ist:

```json
{
  "version": 1,
  "exceptions": [
    {
      "package": "tar",
      "advisories": ["GHSA-25mm-r35j-6hgm"],
      "reason": "Transitive npm-CLI-Abhängigkeit ohne nicht-brechenden Fix; Packaging-Pfad ist im konfigurierten Release-Lauf nicht aktiv.",
      "dependencyPath": "semantic-release > @semantic-release/npm > npm > tar",
      "createdAt": "2026-12-11",
      "expiresAt": "2026-03-11"
    }
  ]
}
```

`createdAt`/`expiresAt` sind ISO-8601-Kalenderdaten oder UTC-Datetime-Werte; bei der Implementierung werden die tatsächlichen Erstellungs-/Ablaufdaten und die dann gültigen vollständigen GHSA-IDs eingesetzt. Das Beispiel zeigt nur das Schema, nicht die finale Begründungs- oder Datumsinstanz.

| Feld / Objekt | Regel | Fehlerfall |
|---------------|-------|------------|
| `.github/security/npm-audit-exceptions.json` | JSON mit `version: 1` und `exceptions`; jede Ausnahme enthält nicht-leeres `package`, mindestens eine gültige `GHSA-....`-ID in `advisories`, nicht-leere `reason`/`dependencyPath`, ISO-Daten `createdAt`/`expiresAt`; `expiresAt` muss in der Zukunft und höchstens 90 Tage nach `createdAt` liegen. | Fehlende/ungültige Datei, leere Pflichtfelder, ungültige GHSA-/Datumsformate, abgelaufene Ausnahme oder überlange Frist → Konfigurationsfehler und Scan-Exit 1. |
| Audit-Ausnahme | Wirksam nur bei exaktem Paketnamen und exakt enthaltener GHSA-ID; Wildcards sind nicht zulässig. Moderate/low-Advisories werden nicht als gate-relevant gewertet. | Nicht passende oder fehlende Ausnahme → Advisory bleibt wirksam und führt bei high/critical zu Exit 1. |
| `package-lock.json` | Muss im Repository-Root vorhanden sein; Audit-stdout muss parsebares JSON sein. | Fehlende Lock-Datei, Registry-/npm-Fehler oder nicht parsebare Ausgabe → eindeutiger Scanfehler, kein stilles Grün. |
| Node/npm im Wochenscan | Bei `scan-npm: 'true'` müssen `node` und `npm` ausführbar sein; der Workflow richtet Node 26 ein. | Fehlende Tools → eindeutige Konfigurationsfehlermeldung und Exit 1. |
| Externe `uses:`-Referenzen | Alle externen Referenzen in `.github/workflows/*.yml` und `.github/actions/*/action.yml` müssen `@` + 40 hexadezimale SHA-Zeichen sowie einen exakten Versionskommentar im Format `# vX.Y.Z` tragen. | Mutable `@vX`-Referenz, fehlender Kommentar oder nur ein Major-Kommentar `# vX` → Guard-Test schlägt fehl. |
| Lokale `uses:`-Referenzen | Müssen mit `./.github/actions/` beginnen und bleiben vom SHA-Pinning ausgenommen. | Versehentliche externe Versionsreferenz auf eine lokale Action → Guard-Test/Review schlägt fehl. |
| Playwright-Aufruf | Workflows dürfen kein `npx playwright@` mehr enthalten; der Browserinstallationsbefehl muss `node node_modules/playwright/cli.js install --with-deps` verwenden. | Ad-hoc-Version oder npx-Fallback → Guard-Test schlägt fehl. |
| npm-Gate-Platzierung | `scan-npm: 'true'` darf nur in `security-scan.yml` gesetzt sein; `pr-staging-ci.yml` und `staging-ci.yml` dürfen den Input nicht aktivieren. | Aktivierung außerhalb des Wochenscans → Guard-Test schlägt fehl. |

## Konfigurationsänderungen

Keine Anwendungs- oder Benutzerkonfiguration (`appsettings`) und keine Datenbankkonfiguration. Infrastrukturbezogene Einstellungen:

| Eintrag | Typ | Standardwert | Zweck |
|---------|-----|--------------|-------|
| `scan-npm` (Composite-Input) | String `'true'`/`'false'` | `'false'` | Aktiviert den npm-Teilscan ausschließlich im Wochenscan. |
| `npm-exceptions-path` (Composite-Input) | Pfadstring | `.github/security/npm-audit-exceptions.json` | Legt die maschinenlesbare Ausnahme-Datei fest. |
| `npm-artifact-name` (Composite-Input) | String | `npm-audit-scan` | Benennt das npm-Scan-Artefakt separat vom NuGet-Artefakt. |
| `.github/security/npm-audit-exceptions.json` | JSON-Datei | Version 1, anfangs nur die nach Bereinigung verbleibende `tar`-Kette | Dokumentiert und erzwingt befristete Advisory-Ausnahmen. |

## Seiteneffekte und Risiken

- **NuGet-Sicherheitsbaseline:** Die Paketbereinigung ist bewusst auf die zum Planungsstand bekannten und patchbaren Befunde begrenzt. Sie erzeugt keinen Schutz gegen nach diesem Stand neu veröffentlichte Advisories; solche neuen Befunde wären ein separater Security-Arbeitsstrang und dürfen nicht still in diesem Issue mitbearbeitet oder ausgeblendet werden. Die gemeinsame 10.0.x-Anhebung kann transitive Versionskonflikte auslösen, weshalb Restore/Build/Tests verbindlich vor dem Workflow-Nachweis laufen müssen.
- **Locale-abhängige NuGet-Textauswertung:** Die bestehende Composite Action sucht englische Textmarker; lokale deutsche Ausgaben sind damit nicht gleichwertig reproduzierbar. Das wird nicht geändert, aber bei der Interpretation lokaler NuGet-Nachweise berücksichtigt.
- **Registry-/Advisory-Zeitabhängigkeit:** npm-Audit- und GitHub-Tag-Auflösungen sind Momentaufnahmen. Die Implementierung muss SHAs und Audit-Ergebnis zum eigenen Ausführungszeitpunkt erneut erfassen; die Planungswerte dienen als erwartete Richtung, nicht als ungeprüfter Endwert.
- **Ausnahme kann veralten:** Die `tar`-Ausnahme ist bewusst befristet. Nach Ablauf wird der Scan rot, bis aktualisiert oder erneuert wird. Das ist gewünschtes Fail-closed-Verhalten.
- **Größere Root-Installation:** Root-`npm ci` installiert künftig zusätzlich `playwright`/`playwright-core`. Das erhöht die Installationsmenge geringfügig, ersetzt aber den bisherigen npx-Ad-hoc-Download und verbessert Integritätsprüfung und Auditbarkeit.
- **Versionssprünge im Release-Tooling:** `semantic-release` 26.0.2 ist ein Patch-Update; transitive Updates können dennoch Release-Verhalten beeinflussen. Absicherung über bestehende Release-Node-Tests, den Staging-Dry-Run und PR-/Staging-CI.
- **Aktions-Pinning verzögert implizite Minor-/Patch-Updates:** Das ist der beabsichtigte Sicherheitsgewinn. Dependabot bleibt der Update-Pfad; bis Dependabot-PRs laufen, bleiben ältere SHAs bewusst stabil.
- **Lizenzprüfung:** `playwright` ist Apache-2.0, die übrigen berührten npm-Pakete im Planungsstand MIT; kein Copyleft-Risiko absehbar. Die verbindliche Lizenzprüfung erfolgt nach Implementierung im Lifecycle-Schritt `/license-check`.
- **Node-Version lokal:** Die Inventurmaschine nutzt Node 24, während `package.json` Node >=26.13 verlangt. Lokale npm-Befunde können daher EBADENGINE-Warnungen enthalten; verbindlich ist die CI-Node-26-Ausführung.
- **Workflow-Semantik:** Lokale YAML-Parser prüfen nur Syntax. Deshalb ist der manuelle `workflow_dispatch` nach Push ein verpflichtender Abnahmebestandteil.

### Querschnittsliste (projektweite Konventionsänderung)

Alle Fundstellen aus `inventory/querschnitt.md` werden einzeln geführt. „Migriert“ bedeutet bei externen Actions: vollständiger Commit-SHA plus exakter `vX.Y.Z`-Versionskommentar. Die Zeilenangaben beziehen sich auf den Inventurstand und können sich während der Bearbeitung verschieben.

| Fundstelle | Entscheidung | Begründung |
|------------|-------------|------------|
| `.github/actions/build-and-package/action.yml:34` | Migriert | Externe `actions/setup-dotnet@v6`-Referenz wird SHA-gepinnt; Build-/Package-Verhalten bleibt gleich. |
| `.github/actions/security-scan/action.yml:38` | Migriert | Externe `actions/upload-artifact@v7`-Referenz wird SHA-gepinnt; Upload-Verhalten bleibt gleich. |
| `.github/workflows/pr-staging-ci.yml:34` | Migriert | Externer `actions/checkout@v7` im `detect-backmerge`-Job wird SHA-gepinnt. |
| `.github/workflows/pr-staging-ci.yml:73` | Migriert | Externer `actions/checkout@v7` im `static-checks`-Job wird SHA-gepinnt. |
| `.github/workflows/pr-staging-ci.yml:76` | Migriert | Externer `actions/setup-dotnet@v6` wird SHA-gepinnt. |
| `.github/workflows/pr-staging-ci.yml:117` | Migriert | Externer `actions/checkout@v7` im `build-and-test`-Job wird SHA-gepinnt. |
| `.github/workflows/pr-staging-ci.yml:120` | Migriert | Externer `actions/setup-dotnet@v6` wird SHA-gepinnt. |
| `.github/workflows/pr-staging-ci.yml:128` | Migriert | Externer `actions/setup-node@v7` wird SHA-gepinnt. |
| `.github/workflows/pr-staging-ci.yml:211` | Migriert | Externer `actions/upload-artifact@v7` für Coverage wird SHA-gepinnt. |
| `.github/workflows/pr-staging-ci.yml:219` | Migriert | Externer `actions/upload-artifact@v7` für reguläre Testergebnisse wird SHA-gepinnt. |
| `.github/workflows/pr-staging-ci.yml:229` | Migriert | Externer `actions/upload-artifact@v7` für E2E-Ergebnisse wird SHA-gepinnt. |
| `.github/workflows/pr-staging-ci.yml:240` | Migriert | Externer `actions/upload-artifact@v7` für Playwright-Traces wird SHA-gepinnt. |
| `.github/workflows/release.yml:28` | Migriert | Externer `actions/checkout@v7` wird SHA-gepinnt. |
| `.github/workflows/release.yml:34` | Migriert | Externer `actions/setup-node@v7` wird SHA-gepinnt. |
| `.github/workflows/release.yml:40` | Migriert | Externer `actions/setup-dotnet@v6` wird SHA-gepinnt. |
| `.github/workflows/security-scan.yml:26` | Migriert | Externer `actions/checkout@v7` wird SHA-gepinnt. |
| `.github/workflows/security-scan.yml:29` | Migriert | Externer `actions/setup-dotnet@v6` wird SHA-gepinnt. |
| `.github/workflows/staging-ci.yml:31` | Migriert | Externer `actions/checkout@v7` im `detect-backmerge`-Job wird SHA-gepinnt. |
| `.github/workflows/staging-ci.yml:67` | Migriert | Externer `actions/checkout@v7` im `static-checks`-Job wird SHA-gepinnt. |
| `.github/workflows/staging-ci.yml:70` | Migriert | Externer `actions/setup-dotnet@v6` wird SHA-gepinnt. |
| `.github/workflows/staging-ci.yml:107` | Migriert | Externer `actions/checkout@v7` im `build-and-test`-Job wird SHA-gepinnt. |
| `.github/workflows/staging-ci.yml:110` | Migriert | Externer `actions/setup-dotnet@v6` wird SHA-gepinnt. |
| `.github/workflows/staging-ci.yml:118` | Migriert | Externer `actions/setup-node@v7` wird SHA-gepinnt. |
| `.github/workflows/staging-ci.yml:185` | Migriert | Externer `actions/upload-artifact@v7` für Coverage wird SHA-gepinnt. |
| `.github/workflows/staging-ci.yml:193` | Migriert | Externer `actions/upload-artifact@v7` für reguläre Testergebnisse wird SHA-gepinnt. |
| `.github/workflows/staging-ci.yml:203` | Migriert | Externer `actions/upload-artifact@v7` für E2E-Ergebnisse wird SHA-gepinnt. |
| `.github/workflows/staging-ci.yml:214` | Migriert | Externer `actions/upload-artifact@v7` für Playwright-Traces wird SHA-gepinnt. |
| `.github/workflows/staging-ci.yml:233` | Migriert | Externer `actions/checkout@v7` im `version`-Job wird SHA-gepinnt. |
| `.github/workflows/staging-ci.yml:239` | Migriert | Externer `actions/setup-node@v7` wird SHA-gepinnt. |
| `.github/workflows/staging-ci.yml:326` | Migriert | Externer `actions/checkout@v7` im `prerelease`-Job wird SHA-gepinnt. |
| `.github/workflows/staging-ci.yml:333` | Migriert | Externer `actions/setup-node@v7` wird SHA-gepinnt. |
| `.github/workflows/staging-to-main-promotion.yml:34` | Migriert | Externer `actions/checkout@v7` wird SHA-gepinnt. |
| `.github/workflows/sync-staging-with-main.yml:32` | Migriert | Externer `actions/checkout@v7` wird SHA-gepinnt. |
| `.github/workflows/pr-staging-ci.yml:95` | Bewusst unverändert | Lokale Composite Action `./.github/actions/security-scan` gehört zum selben Checkout; externes SHA-Pinning ist nicht anwendbar. |
| `.github/workflows/security-scan.yml:38` | Bewusst unverändert | Lokale Composite Action `./.github/actions/security-scan` gehört zum selben Checkout; der Aufruf erhält nur den zusätzlichen Input `scan-npm: 'true'`. |
| `.github/workflows/staging-ci.yml:88` | Bewusst unverändert | Lokale Composite Action `./.github/actions/security-scan` gehört zum selben Checkout; externes SHA-Pinning ist nicht anwendbar. |
| `.github/workflows/release.yml:118` | Bewusst unverändert | Lokale Composite Action `./.github/actions/build-and-package` gehört zum selben Checkout; externes SHA-Pinning ist nicht anwendbar. |
| `.github/workflows/staging-ci.yml:356` | Bewusst unverändert | Lokale Composite Action `./.github/actions/build-and-package` gehört zum selben Checkout; externes SHA-Pinning ist nicht anwendbar. |
| `.github/workflows/pr-staging-ci.yml:134` (`npm ci`) | Migriert im Effekt, Zeile bleibt Befehl | Der Befehl bleibt `npm ci`, installiert aber künftig auch das Root-Playwright-Paket integritätsgeprüft aus der aktualisierten Lock-Datei. |
| `.github/workflows/staging-ci.yml:124` (`npm ci`) | Migriert im Effekt, Zeile bleibt Befehl | Der Befehl bleibt `npm ci`, installiert aber künftig auch das Root-Playwright-Paket integritätsgeprüft aus der aktualisierten Lock-Datei. |
| `.github/workflows/staging-ci.yml:245` (`npm ci`) | Bewusst unverändert | Release-Versions-Dry-Run benötigt weiterhin die Root-Toolchain; keine Playwright-spezifische Änderung nötig, profitiert aber automatisch von der bereinigten Lock-Datei. |
| `.github/workflows/release.yml:45` (`npm ci`) | Bewusst unverändert | Release-Toolchain bleibt `npm ci`; sie profitiert automatisch von der bereinigten Lock-Datei und dem gepinnten Playwright, ohne Verhaltensänderung am Release. |
| `.github/workflows/pr-staging-ci.yml:137` (`npx playwright@1.64.1`) | Migriert | Wird durch `node node_modules/playwright/cli.js install --with-deps` aus dem Root-Lockfile ersetzt. |
| `.github/workflows/staging-ci.yml:127` (`npx playwright@1.64.1`) | Migriert | Wird durch `node node_modules/playwright/cli.js install --with-deps` aus dem Root-Lockfile ersetzt. |
| `.github/workflows/security-scan.yml` (kein npm-Setup/kein npm-Scan im Ist) | Migriert | Der Wochenscan erhält Node-26-Setup und aktiviert den optionalen npm-Teilscan der Composite Action. |
| `scripts/screenshots/package-lock.json` | Bewusst unverändert | Separater Tooling-Baum außerhalb der angeforderten Root-/semantic-release-Kette; keine Scope-Ausweitung. |
| `scripts/stitch/package-lock.json` | Bewusst unverändert | Separater Tooling-Baum außerhalb der angeforderten Root-/semantic-release-Kette; keine Scope-Ausweitung. |

## Umsetzungsreihenfolge

1. **Baseline erneut prüfen und externe Action-SHAs auflösen**
   - Voraussetzungen: Netzwerkzugriff auf npm, NuGet und GitHub; vorhandene Inventur.
   - Beschreibung: `npm audit --audit-level=high --json` und `dotnet list FinanceManager.sln package --vulnerable --include-transitive` erneut ausführen, aktuelle Action-Tag-Ziel-Commits sowie die jeweils auf denselben dereferenzierten Commit zeigenden exakten `vX.Y.Z`-Tags mit `git ls-remote` ermitteln und Abweichungen zur Inventur kurz in der Implementierungsnotiz/PR-Beschreibung festhalten. Keine Produktänderung.

2. **NuGet-Sicherheitsbaseline patchbegrenzt bereinigen**
   - Voraussetzungen: Schritt 1; vorhandene .NET-Projektdateien und NuGet-Zugang.
   - Beschreibung: Alle direkten `Microsoft.*`/`System.*`-Referenzen der 10.0.x-Linie gemeinsam von `10.0.15` auf `10.0.16` sowie `Microsoft.AspNetCore.Mvc.Core` von `2.3.14` auf `2.3.15` anheben; keine 11.x-/Major-Anhebung. Zusätzlich `Microsoft.Bcl.Cryptography` `10.0.16` in den drei Projekten mit direkten IdentityModel-Referenzen und `Microsoft.Extensions.Validation` `10.0.16` in `FinanceManager.Tests` als direkte Transitive-Pins ergänzen, weil die jeweiligen upstream Pakete weiterhin verwundbare Mindestversionen deklarieren. `dotnet restore FinanceManager.sln`, Build und `dotnet list FinanceManager.sln package --vulnerable --include-transitive` ausführen. Erwartung: Die zum Planungsstand bekannten NuGet-GHSAs verschwinden; bei neuen/unfixierten Befunden wird nicht gefiltert, sondern der separate Befund im PR benannt.

3. **Root-npm-Manifest bereinigen und Playwright aufnehmen**
   - Voraussetzungen: Schritt 1; npm mit Node-26-kompatibler Umgebung oder CI-naher lokaler Node-26-Ausführung.
   - Beschreibung: `package.json` um exakt `playwright` `1.65.1` ergänzen, `semantic-release` auf `26.0.2` setzen, Lock-Datei regenerieren, nicht-brechendes `npm audit fix --package-lock-only --ignore-scripts` anwenden, kein `--force`. Der Fix-Befehl kann wegen der bekanntlich unfixbaren Restkette trotz erfolgreicher Lock-Aktualisierung mit Exit-Code 1 enden; deshalb ist nicht der rohe Exit-Code allein, sondern der anschließende Audit-Befund maßgeblich. Danach `npm ci`/`npm ci --dry-run` und `npm audit` zur Kontrolle ausführen. Erwartetes Ergebnis: critical = 0; high nur noch auf der `npm`/`tar`-Kette; moderate bleiben berichtbar.

4. **Audit-Auswertungsskript und Ausnahme-Datei erstellen**
   - Voraussetzungen: Schritt 3, damit die tatsächlich verbleibenden Advisories bekannt sind; vorhandene Node-Testinfrastruktur.
   - Beschreibung: `scripts/audit-npm-security.mjs` modular implementieren (`extractAdvisoryId`, `loadExceptions`, `evaluateAuditReport`, `renderReport`, `main`), `.github/security/npm-audit-exceptions.json` mit den aktuellen high-`tar`-GHSAs, Begründung und maximal 90-tägiger Frist erzeugen. Die Bewertung ist verbindlich rekursiv: Objekt-`via`-Einträge sind eigene Advisory-Befunde des jeweiligen Vulnerability-Schlüssels; String-`via`-Einträge verweisen auf abhängige Paket-Findings. Ein Paket bleibt high/critical-relevant, wenn es mindestens einen eigenen, nicht exakt ausgenommenen high/critical-Advisory-Befund oder mindestens ein abhängiges Paket mit verbleibender high/critical-Relevanz hat. Ausnahmen gelten nur für eigene Objekt-`via`-Einträge des exakt benannten Pakets. Die Rekursion wird memoisiert; ein Zyklus ohne bereits belegte vollständige Ausnahme wird konservativ als nicht bereinigt gewertet, damit Ausnahmen niemals durch Graphenstruktur versehentlich vererbt werden. Das Skript schreibt `npm-audit-report.json` und `npm-audit-scan.log`.

5. **Tests für Audit-Auswertung und Workflow-Konventionen ergänzen**
   - Voraussetzungen: Schritt 4; bestehende Skripte `node:test`.
   - Beschreibung: `scripts/audit-npm-security.test.mjs` für Filter-/Propagations-/Ablauf- und Fehlerfälle anlegen; `scripts/workflow-security.test.mjs` für SHA-Pinning, Playwright-Aufruf und Weekly-only-Platzierung anlegen; `test:release-version` in `package.json` um beide Testdateien erweitern.

6. **Composite Action um optionalen npm-Scan erweitern**
   - Voraussetzungen: Schritte 4-5; Verständnis der bestehenden Composite-Action.
   - Beschreibung: Inputs hinzufügen, npm-Schritt und Artefakt-Upload implementieren, Upload-Action pinnen, Beschreibung anpassen. Darauf achten, dass Standardaufrufe ohne `scan-npm` bytegleiches fachliches NuGet-Verhalten behalten.

7. **Wochenscan aktivieren**
   - Voraussetzungen: Schritt 6.
   - Beschreibung: `security-scan.yml` um Node-26-Setup ergänzen, `scan-npm: 'true'` übergeben, Kopfkommentare aktualisieren und externe Actions dieser Datei pinnen.

8. **Playwright-Aufrufe in PR-/Staging-CI umstellen**
   - Voraussetzungen: Schritt 3 (Root-Playwright im Lockfile).
   - Beschreibung: In beiden Workflows den Browserinstallationsbefehl auf `node node_modules/playwright/cli.js install --with-deps` ändern.

9. **Alle externen Actions projektweit SHA-pinnen**
   - Voraussetzungen: Schritt 1; Schritte 6-8 dürfen parallel vorbereitet sein, müssen aber vor dem Guard-Lauf integriert werden.
   - Beschreibung: Alle in der Querschnittsliste als „Migriert“ markierten externen Referenzen umstellen. Lokale Composite-Action-Verweise nicht verändern. Nach der Migration `git diff` gezielt auf vergessene mutable `@v`-Referenzen prüfen.

10. **Dokumentation erstellen**
    - Voraussetzungen: Schritte 2-9 zumindest im Entwurf; PR-#648-Referenzbranch lokal verfügbar.
    - Beschreibung: `Docs/maintenance/security-scan-gate.md` mit Scope, Gate-Platzierung, Schwellwert, Artefakten, Ausnahmeformat, Erneuerungsprozess, NuGet-Baseline-Patch, Playwright-Entscheidung, SHA-Pinning/Dependabot-Hinweis und exakter PR-#648-Evidenz (Befund E-1, Empfehlung M-9, Branch-/Commit-/Blob-Bezug) erstellen.

11. **Lokale und textuelle Validierung**
    - Voraussetzungen: Schritte 1-10.
    - Beschreibung: `npm run test:release-version`, PyYAML-Parse aller Workflows/Actions, `dotnet restore`, Build der drei Testprojekte, reguläre .NET-Tests und Integrationstests, `npm ci` oder CI-naher Dry-Run mit Node 26, direkter Lauf `node scripts/audit-npm-security.mjs` gegen die echte Lock-Datei und Grep/Guard auf mutable Tags. Node-24-EBADENGINE-Warnungen lokal dokumentieren, falls keine Node-26-Ausführung möglich ist.

12. **Remote-Validierung per Pull Request und `workflow_dispatch`**
    - Voraussetzungen: Schritte 1-11 committet und auf den Remote-Branch gepusht.
    - Beschreibung: PR-Checks fail-fast beobachten. Anschließend `security-scan.yml` manuell per `gh workflow run`/`workflow_dispatch` auf dem Taskbranch auslösen, Lauf beobachten und Artefakte `vulnerable-packages-scan` sowie `npm-audit-scan` herunterladen/prüfen. Ein grüner Gesamtlauf ist der Abnahmeendzustand. Schlägt der NuGet-Teil wegen eines nach der Baseline-Bereinigung neu veröffentlichten oder weiterhin unfixierten Befunds fehl, ist das kein npm-Validierungserfolg und kein Freifahrtschein: Ursache und betroffene Advisory müssen im PR explizit dokumentiert und als separater Security-Befund behandelt werden; kein npm-Ausnahmeintrag darf NuGet-Befunde verdecken.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `extractAdvisoryId` | `scripts/audit-npm-security.test.mjs` | Extrahiert GHSA-IDs aus npm-Advisory-URLs und lehnt ungültige/fernere Formate kontrolliert ab. |
| `loadExceptions` valid schema | `scripts/audit-npm-security.test.mjs` | Akzeptiert eine gültige Ausnahme-Datei mit allen Pflichtfeldern. |
| `loadExceptions` rejects malformed entries | `scripts/audit-npm-security.test.mjs` | Fehlende Paketangabe, leere Begründung, ungültige GHSA, ungültiges Datum, abgelaufene Ausnahme und eine Frist über 90 Tage führen zu Konfigurationsfehlern. |
| high advisory without exception fails | `scripts/audit-npm-security.test.mjs` | Ein direkter high/critical-Auditbefund ohne passende Ausnahme erzeugt Exit-/Ergebnisstatus Fail. |
| exact exception passes | `scripts/audit-npm-security.test.mjs` | Exakt passendes `(package, GHSA)` mit gültiger Frist entfernt den gate-relevanten Befund und erscheint als aktiv ausgenommen im lesbaren Report. |
| wrong package/advisory does not pass | `scripts/audit-npm-security.test.mjs` | Falsche Paketzuordnung oder abweichende GHSA wird nicht angewendet. |
| dependency-chain propagation | `scripts/audit-npm-security.test.mjs` | Ist die hohe Ursache in `tar` vollständig ausgenommen, wird das davon abhängige `npm`-Finding nicht mehr als verbleibender high/critical-Befund gewertet; ohne vollständige Ausnahme bleibt es failing. |
| dependency-cycle remains conservative | `scripts/audit-npm-security.test.mjs` | Ein zyklischer `via`-Graph erbt keine Ausnahme versehentlich und wird ohne eigene vollständig ausgenommene high/critical-Ursache konservativ als nicht bereinigt gewertet. |
| moderate-only report passes | `scripts/audit-npm-security.test.mjs` | Moderate/low-Befunde werden ausgewiesen, erzeugen aber kein Gate-Fail. |
| unparsable audit output/config error | `scripts/audit-npm-security.test.mjs` | Nicht-JSON-Output oder fehlende Auditdaten erzeugen eindeutigen Fehler statt stillem Erfolg. |
| external uses are SHA-pinned | `scripts/workflow-security.test.mjs` | Scannt alle Workflow-/Action-Dateien und lehnt externe `uses:` ohne 40-stelligen SHA plus exakten `# vX.Y.Z`-Versionskommentar ab. |
| local uses remain allowed | `scripts/workflow-security.test.mjs` | `uses: ./.github/actions/...` wird korrekt als lokale Referenz akzeptiert. |
| no ad hoc playwright version | `scripts/workflow-security.test.mjs` | Kein Workflow enthält `npx playwright@`; erwarteter Befehl ist `node node_modules/playwright/cli.js install --with-deps`. |
| npm gate is weekly-only | `scripts/workflow-security.test.mjs` | `scan-npm: 'true'` existiert nur in `security-scan.yml`; PR-/Staging-CI aktivieren den Input nicht. |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `npm run test:release-version` als aggregierender npm-Script | Wird um die zwei neuen Testdateien erweitert; die bestehenden 26 Tests selbst bleiben inhaltlich unverändert. |
| `scripts/resolve-release-version.test.mjs` | Keine inhaltliche Anpassung erwartet; die vorhandenen `release.yml`-Regressionstests prüfen Concurrency und Tag-Checkout, keine `uses:`-Tags. Muss nach dem SHA-Pinning lediglich weiterhin grün laufen. |
| `scripts/generate-update-manifest.test.mjs` | Keine Anpassung; muss nach den Lock-/Tooling-Updates weiterhin grün laufen. |

### E2E-Tests (primärer Funktionsnachweis)

Keine Browser-/UI-E2E-Tests und keine Screenshots geplant. Die Anforderung betrifft ausschließlich CI-/Sicherheitsinfrastruktur ohne über die Anwendungs-UI erreichbaren Benutzerfluss; es gibt keine Dialoge, keine Benutzeraktionen in Blazor und keine sichtbare Anwendungsseite. Der reale System-End-to-end-Nachweis ist stattdessen der Workflow-Lauf vom `workflow_dispatch`-Auslöser bis zu den GitHub-Actions-Artefakten, ergänzt durch PR-/Staging-CI als Nachweis der unveränderten bzw. umgestellten CI-Pfade. Diese Workflow-Validierung ist in den Akzeptanzszenarien verbindlich geplant; UI-E2E-Tests würden die Infrastrukturänderung nicht zusätzlich absichern.

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | Manueller `workflow_dispatch` bis zu beiden Artefakten | Reale GitHub-Actions-Abnahme, kein Testprojekt | Happy Path des Gesamtsystems | Nur GitHub Actions kann Composite-Action-Semantik, Permissions, Artefakt-Upload und Runner-Umgebung realitätsnah ausführen. |
| Pflicht | PR-/Staging-CI nutzt lockfile-basiertes Playwright ohne npm-Gate | Reale PR-CI-Abnahme, kein Testprojekt | Playwright-Umstellung und Scope-Grenze | Der Browserinstallationspfad hängt von Runner, `npm ci`, npx und Systempaketen ab und ist lokal nicht gleichwertig. |

Welche bestehenden E2E-Tests müssen angepasst werden?

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| Keine. | Es wird keine Anwendungs-UI geändert; `FinanceManager.Tests.E2E` bleibt fachlich unverändert. Der bereits vorhandene Browser-Smoke-/CI-Lauf dient nur als indirekter Kompatibilitätsnachweis der Browserinstallation. |

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: manueller Wochenscan bis zum Artefakt | Maintainer startet `security-scan.yml` per `workflow_dispatch` auf dem Taskbranch | `package-lock.json` aktualisiert; Ausnahme-Datei vorhanden und unexpired; Node setup im Workflow vorhanden; keine ungelösten nicht-ausgenommenen npm-high/critical-Befunde; NuGet-Sicherheitsbaseline auf den gepatchten Ständen und ohne aktuelle Befunde | GitHub queued/running → Checkout → .NET-/Node-Setup → Restore → Composite Action → NuGet-Scan → npm-Audit/Filterung → Uploads | Workflow-Run ist in GitHub Actions sichtbar. Der Workflow ist grün; der npm-Schritt ist grün unter ausgewiesener, befristeter Ausnahme. Artefakte `vulnerable-packages-scan` und `npm-audit-scan` sind vorhanden; letzteres enthält `npm-audit-scan.log` und `npm-audit-report.json`. | Realer `workflow_dispatch` nach Push; Run-URL, Status der Einzelschritte und Artefaktliste werden im PR dokumentiert. Während der Wartezustände queued/in-progress ist der Run in Actions sichtbar; keine lokale Sitzung nötig. Bei Abbruch/Timeout kann derselbe Branch erneut per `workflow_dispatch` gestartet werden. |
| 2 | Nicht ausgenommener neuer npm-high/critical-Befund | Schedule oder manueller Lauf nach Aufnahme eines neuen Test-/Beispiel-Advisory-Fixtures bzw. reale Advisory-Lage | Ausnahme-Datei enthält die neue GHSA nicht | npm audit liefert high/critical → Skript filtert keine passende Ausnahme → Exit 1 → Upload läuft trotzdem | Workflow wird rot; GitHub-Step zeigt eindeutige Fehlermeldung mit Paket/GHSA; Artefakt enthält den ungefilterten Befund und Hinweis auf fehlende Ausnahme/Behebung | Unit-Test `high advisory without exception fails` plus, falls real reproduzierbar, manueller Skriptlauf gegen ein Fixture. Keine dauerhafte rote Mainline als Nachweis erforderlich. |
| 3 | Dokumentierte Ausnahme wirkt nur exakt und befristet | Manueller Skriptlauf oder Workflow nach Aufnahme der `tar`-Ausnahmen | Verbleibende `npm`/`tar`-Kette ohne nicht-brechenden upstream Fix; gültige Ausnahme-Datei vorhanden | Audit erkennt high-`tar`-Advisories → alle high/critical-GHSAs passen exakt → rekursive high/critical-Bewertung von `npm` entfällt → Exit 0 | `npm-audit-scan.log` nennt jede aktive Ausnahme inklusive Begründung und `expiresAt`; der npm-Schritt ist grün. Moderate Befunde werden weiterhin als Bericht ausgewiesen. | Unit-Tests `exact exception passes` und `dependency-chain propagation`; zusätzlich echter lokaler/CI-Lauf gegen die bereinigte Lock-Datei. |
| 4 | Abgelaufene oder fehlerhafte Ausnahme | Schedule/manueller Lauf nach Ablaufdatum oder versehentlicher Beschädigung der JSON-Datei | `expiresAt` in Vergangenheit, Pflichtfeld fehlt oder JSON unparsebar | Voraussetzungs-/Schema-Validierung läuft vor oder während der Audit-Auswertung | npm-Schritt schlägt mit klarer Konfigurationsfehlermeldung fehl; kein stilles Ignorieren der Konfiguration; Artefakt bzw. Step-Log erklärt die notwendige Erneuerung/Korrektur | Unit-Tests zur Schema-/Ablaufvalidierung; optionaler manueller Negativlauf mit Fixture. |
| 5 | Fehlende Laufzeitvoraussetzung | Versehentliches Aktivieren von `scan-npm` ohne vorheriges Node-Setup oder Löschen der Lock-/Ausnahme-Datei | Node/npm oder Pflichtdatei fehlt | Composite-npm-Schritt prüft Voraussetzungen vor dem Audit | Eindeutige Fehlermeldung wie „scan-npm requires Node/npm“ bzw. fehlende Datei; kein irreführendes grünes Ergebnis | Unit-/Fixture-Test bzw. gezielter lokaler Negativaufruf des Skripts; Workflow-Guard reduziert die Wahrscheinlichkeit. |
| 6 | PR-CI: kein npm-Gate, aber lockfile-basierte Browserinstallation | Pull Request gegen `staging` | PR-/Staging-Workflow nutzt Composite Action ohne `scan-npm`; Root-Lock enthält Playwright | `static-checks` führt nur NuGet-Gate aus; `build-and-test` führt `npm ci` aus; Browserinstallation läuft mit `node node_modules/playwright/cli.js` | In `static-checks` erscheint kein npm-Audit-Schritt/Artefakt. In `build-and-test` ist die Playwright-Installation erfolgreich oder schlägt bei fehlendem Lock-Bezug klar fehl; kein Download einer `@1.64.1`-CLI außerhalb der Lock-Datei. | Realer PR-Check auf den Taskbranch; Step-Logs und `workflow-security.test.mjs`. Warte-/Abbruchverhalten wie normale PR-Checks; bei erneutem Push startet Concurrency kontrolliert neu. |
| 7 | SHA-Pinning ist vollständig und dependabot-kompatibel | Implementierungs-Commit / lokaler Guard / späterer Dependabot-Lauf | Alle externen Actions zuvor auf mutablem Major-Tag | Guard scannt alle Workflow-/Action-Dateien; externe `uses:` enthalten SHA und Kommentar; lokale Actions bleiben lokal | Kein `actions/...@v6/v7` bleibt als mutable Referenz bestehen; Kommentare zeigen den exakten Release-Tag im Format `vX.Y.Z`. Dependabot-Konfiguration bleibt unverändert und kann künftige PRs erzeugen. | `workflow-security.test.mjs`, Grep über `.github`, Diff-Review. Dependabot-Verhalten wird langfristig durch den bereits aktiven Wochenmechanismus beobachtet, aber nicht für diesen Branch künstlich erzwungen. |

## Offene Punkte

Keine.
