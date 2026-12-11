# Bestand: Dependabot-Konfiguration und Kompatibilität mit SHA-Pinning

Datei: `.github/dependabot.yml`

## Konfigurierte Ökosysteme

| Ökosystem | Zeilen | Verzeichnis/Zielbranch | Intervall | Gruppierung/Besonderheiten |
|---|---:|---|---|---|
| `nuget` | 3-58 | `directory: /`, `target-branch: staging` | weekly | Labels `dependencies`; Gruppen `microsoft`, `microsoft-security`, `test`, `third-party`. `msTools.*` ist in `third-party` ausgeschlossen; vendored Pakete werden dadurch nicht gruppiert aktualisiert. |
| `npm` | 59-78 | `directory: /`, `target-branch: staging` | weekly | Labels `dependencies`; Major-Updates von `conventional-changelog-conventionalcommits` werden ignoriert (Zeilen 66-71). Gruppe `npm` bündelt minor/patch aller Pakete. |
| `github-actions` | 80-93 | `directory: /`, `target-branch: staging` | weekly | Labels `dependencies`; Gruppe `github-actions` bündelt minor/patch aller Actions. |

Es sind keine `open-pull-requests-limit`-, `cooldown`- oder ecosystemspezifischen Experimenteroptionen konfiguriert. Die Konfiguration enthält auch keine separaten npm-Einträge für `scripts/screenshots` oder `scripts/stitch`.

## Abdeckung der npm-Manifeste

- Die Root-`package.json`/`package-lock.json` liegt direkt unter `/` und wird durch den npm-Eintrag abgedeckt.
- `scripts/screenshots/package.json` und `scripts/stitch/package.json` liegen in Unterverzeichnissen. Da in der vorhandenen Konfiguration nur `directory: /` steht, sind diese nested Manifeste nicht als eigene Dependabot-Ziele deklariert.

## Kompatibilität mit SHA-Pinning von GitHub Actions

Bestand und externe Dokumentationslage:

1. Die vorhandene Konfiguration aktiviert Dependabot bereits für `package-ecosystem: github-actions` gegen `staging` (`.github/dependabot.yml:80-93`).
2. GitHubs Dependabot-Dokumentation beschreibt, dass Dependabot bei GitHub Actions die Referenz „typically a version number or commit identifier" prüft und bei neueren Versionen einen Pull Request zur Aktualisierung der Referenz erstellt. Quelle: https://docs.github.com/en/code-security/concepts/supply-chain-security/dependabot-version-updates (Abschnitt „Updates for actions").
3. Der 2022 gemergte Dependabot-Core-PR [#5951](https://github.com/dependabot/dependabot-core/pull/5951) implementiert ausdrücklich das Aktualisieren von Versionskommentaren bei SHA-gepinnten Actions, Beispiel `uses: actions/checkout@01aecc # v2.1.0`. Damit ist das im Anforderungstext genannte Muster `owner/repo@<sha> # <tag>` grundsätzlich mit Dependabot kompatibel.
4. GitHubs Security-Guidance nennt inzwischen Workflow Dependency Lockfiles (`.github/workflows/actions.lock`, erzeugt über die CLI-Erweiterung `gh actions-lock`) als stärksten Schutz; für Repositories, die diesen Mechanismus einführen, löst er SHA-Pinning nach GitHubs Formulierung ab („supersedes"). Für Repositories ohne Lockfile wird weiterhin das Pinning auf vollständige Commit-SHAs empfohlen. Quellen: https://docs.github.com/en/actions/reference/security/secure-use und https://docs.github.com/en/actions/concepts/security/workflow-dependency-lockfiles. Das ist eine alternative/neuere GitHub-Strategie; die vorliegende Anforderung wählt jedoch ausdrücklich SHA-Pinning.
5. Die aktuelle Konfiguration ist wöchentlich und grouped. Ob und wie gruppierte PRs einzelne SHA-/Kommentar-Kombinationen darstellen, ist aus dem Repository nicht ableitbar; dazu liegen in diesem Bestand keine Dependabot-PR-Artefakte vor.

## Wechselwirkung mit der Anforderung im Ist-Zustand

- Dependabot ist aktuell das einzige automatisierte Update-Signal für npm und GitHub Actions; ein Workflow-Gate für npm existiert nicht.
- Das bestehende NuGet-Security-Gate ist unabhängig von Dependabot und liegt in `.github/actions/security-scan`.
- Dependabot verändert keine Workflow-Dateien im lokalen Bestand; es existieren aktuell nur mutable Tag-Referenzen und keine SHA-Pins, deren Update-Verhalten beobachtbar wäre.
