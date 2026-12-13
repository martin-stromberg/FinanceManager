# Bestand: Dokumentationskonventionen, CI-Zielschema und Referenz-Review

## Ablageorte und Schreibweise

- Das Repository verwendet im aktuellen Branch die Großschreibweise `Docs/` (z. B. `Docs/maintenance/`, `Docs/features/`, `Docs/help/`). Auf der Windows-Arbeitskopie sind Pfade case-insensitiv; Git zeigt die vorhandenen Pfade als `Docs/...`.
- `Docs/maintenance/` existiert und enthält aktuell nur:
  - `dependency-upgrade-process.md`
  - `help-content-publishing.md`
  - `mstools-web-blazor-integration.md`
- Eine bestehende Dokumentation des Security-Gates, eines npm-Ausnahmemechanismus oder eines Actions-Pinning-Verfahrens ist in `Docs/maintenance/` nicht vorhanden.
- Die Benutzer-/Betriebsdokumentation liegt unter `Docs/help/`; entwicklerbezogene Prozess- und Betreiberdokumente liegen teilweise unter `Docs/maintenance/`, teilweise in `Docs/development.md`.
- `Docs/development.md` nennt .NET SDK 10.0 und für release-nahe Aufgaben Node.js 26.x als Voraussetzungen (Zeilen 17-24) sowie die drei Testprojekte und den Gesamtbefehl `dotnet test FinanceManager.sln` (Zeilen 174-192).
- `.github/copilot-instructions.md` nennt allgemein `dotnet build`, `dotnet test` und `dotnet format --verify-no-changes` als CI-Qualitätssicherung (Zeile 181) sowie regelmäßige Abhängigkeitsprüfung per Dependabot/Renovate mit bevorzugten Security-Updates (Zeile 183).

## `ci-target-schema.md` und `ci-inventory.md`

Die Workflow-/Release-Dateien verweisen mehrfach auf ein CI-Zielschema und einmal auf ein CI-Inventar:

| Referenz | Fundstellen |
|---|---|
| `ci-target-schema.md` Abschnitt 3 | `.github/workflows/staging-ci.yml:3-4` |
| `ci-target-schema.md` Abschnitt 4.2 | `.github/workflows/pr-staging-ci.yml:66-68` |
| `ci-target-schema.md` Abschnitt 4.5 | `.github/workflows/pr-staging-ci.yml:151-153`, `:192-193` |
| `ci-target-schema.md` Abschnitt 4.7 | `.github/actions/build-and-package/action.yml:122-124` |
| `ci-target-schema.md` Abschnitt 4.8 | `release.config.js:75-81`, `scripts/resolve-release-version.mjs:8-9` |
| `ci-target-schema.md` Abschnitt 4.9 | `.github/workflows/security-scan.yml:3-7` |
| `ci-target-schema.md` Abschnitt 4.10 | `.github/workflows/release.yml:47-54` |
| `ci-target-schema.md` Abschnitt 11 | `.github/workflows/release.yml:84-90` |
| `ci-inventory.md` Abschnitt 8/10, decision 20 | `.github/workflows/pr-staging-ci.yml:23-28` |

Weder `ci-target-schema.md` noch `ci-inventory.md` ist im aktuellen Repository-Bestand oder in der lokalen Historie dieses Repositories vorhanden; eine Suche im übergeordneten lokalen Arbeitsbereich fand ebenfalls keine Datei. Nachweis der Suche: [ci-schema-search.log](test-results/ci-schema-search.log). Die Verweise sind daher im aktuellen Checkout nicht auflösbar. Der für diese Anforderung wichtige inhaltliche Kern steht aber unmittelbar im Workflow-Kommentar selbst: Die Scanlogik soll nur einmal existieren und nicht zwischen den Triggerpunkten dupliziert werden (`.github/workflows/security-scan.yml:3-7`).

## Referenzdatei aus PR #648 / Issue-635-Branch

Geforderte Referenz: `Docs/maintenance/architecture-security-review-2026-12.md` aus `origin/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview`.

### Verfügbarkeit im aktuellen Bestand

- Die Datei ist im aktuellen Branch **nicht** vorhanden; `Docs/maintenance/` enthält sie nicht.
- Der Referenzbranch steht lokal als `origin/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview` zur Verfügung.
- Branch-Spitze: `4bf73a5b47ccbd435cb5b94fd64a38e61534690a` vom 2026-12-06 09:41:44 +0100 (`review: Lifecycle-Artefakte finalisiert (Issue #635)`).
- Blob-ID der Referenzdatei an dieser Branch-Spitze: `df528f34b6a4cfa67a3b87e213cd8a5f98aff3e9`.
- Der Merge-Base des aktuellen Branch-Commits `527aaaf781d61a88420700bb7c82b80b93d5a912` mit dem Referenzbranch ist genau `527aaaf781d61a88420700bb7c82b80b93d5a912`; der Referenzbranch baut also unmittelbar auf dem hier untersuchten Stand auf.
- `gh pr view 648` zeigt PR #648 als `state: CLOSED`, `mergedAt: null`, Basis `staging`, Head `task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview`. Der PR ist damit geschlossen, aber nicht gemergt; Nachweis [pr-648-state.json](test-results/pr-648-state.json).

### Relevante Evidenz aus der Referenzdatei

Die Datei wurde ausschließlich lesend per `git show` aus dem Referenzbranch ausgewertet und nicht in dieses Feature-Verzeichnis kopiert. Relevante Aussagen mit Zeilenbezug zur Branch-Version:

- Der Bericht ist ein reiner Analysebericht ohne Produktcode-, Konfigurations- oder Workflow-Änderung; Bewertungsstichtag 2026-12-06, geprüfter Commit `527aaaf781d61a88420700bb7c82b80b93d5a912` (Zeilen 5-15).
- Er stellt positiv fest, dass Dependabot wöchentlich für NuGet/npm/GitHub-Actions gegen `staging` läuft und dass ein CVE-Scan als Composite Action in PR-CI, Staging-CI und Wochenworkflow mit hartem Fail-Gate existiert (Zeilen 217-225).
- Befund **E-1**: „Scan deckt npm nicht mit CVE-Gate ab" — das Security-Gate scannt nur NuGet; npm-Pakete der semantic-release-Kette und GitHub-Actions-Versionen erhalten zwar Dependabot-Updates, aber kein Advisory-Gate (Zeilen 224-227).
- Empfehlung **M-9**: npm/Actions in das Security-Gate einbeziehen; Composite Action bzw. Wochenscan um `npm audit` und ggf. GitHub-Actions-Pinning-Prüfung erweitern, damit das CVE-Gate alle drei Dependabot-Ökosysteme abdeckt (Zeile 263).
- In den Bewertungslücken steht ausdrücklich, dass kein vollständiger npm-/Actions-CVE-Scan durchgeführt wurde und diese Ökosysteme nur im Kontext der Build-/Release-Kette betrachtet wurden (Zeilen 301-307).
- Die Referenz meldet zum Stichtag 2026-12-06 keine NuGet-CVE-Befunde (Zeile 299). Das ist zeitabhängige Evidenz: Der neue Baseline-Scan dieser Bestandsaufnahme vom 2026-12-11 zeigt inzwischen NuGet-Befunde; siehe [tests.md](tests.md) und [security-scan.md](security-scan.md).

### Umgang in dieser Bestandsaufnahme

- Keine Kopie der Datei wurde angelegt; diese Bestandsaufnahme zitiert nur die relevanten Befunde und nennt Branch, Commit und Blob-ID.
- Da PR #648 geschlossen und nicht gemergt ist, ist die Datei kein allgemein verfügbarer Bestand von `staging` oder dieses Branches. Eine spätere Dokumentations- oder Implementierungsentscheidung muss daher bewusst festlegen, ob sie lediglich als externe Git-Evidenz referenziert wird oder ob ihre Inhalte durch eine organisatorische Übernahme des Issue-635-Branches verfügbar werden. Diese Bestandsaufnahme trifft diese Entscheidung nicht.
