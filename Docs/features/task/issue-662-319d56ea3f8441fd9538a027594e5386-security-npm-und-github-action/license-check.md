# Lizenzprüfung der Abhängigkeiten

## Ergebnis

**Status:** Keine Unstimmigkeiten

## Projektlizenz und Vertriebsmodell

- Projektlizenz: MIT (Quelle: `LICENSE`)
- Vertriebsmodell: Weitergabe/Open-Source-Release (Quelle: `README.md`, öffentliches GitHub-Repository `martin-stromberg/FinanceManager`, MIT-Lizenzbadge und Lizenzdatei). Die Anwendung kann zusätzlich als Netzwerkdienst betrieben werden; es wurden jedoch keine AGPL- oder sonstigen netzwerkcopyleftierten Abhängigkeiten festgestellt.

Prüfgegenstand waren die im finalen Branch-Diff gegenüber dem aktualisierten `origin/staging` neuen oder versionsveränderten Abhängigkeiten aus `package.json`/`package-lock.json` sowie den geänderten, extern versioniert referenzierten GitHub Actions. Nach dem Backmerge von `origin/staging` enthält der Branch keine eigene NuGet-Versionsänderung mehr: Die 10.0.16-Sicherheitsbaseline und die Transitive-Pins waren bereits parallel im Staging-Stand eingeflossen. Der aktuelle Arbeitsstand des Branches wurde einbezogen.

## Abhängigkeiten

### NuGet

Im finalen Branch-Diff gibt es keine neue oder versionsveränderte NuGet-Abhängigkeit. Die zuvor in dieser Aufgabe vorgesehene 10.0.16-Bereinigung war beim Backmerge bereits Bestandteil von `origin/staging`; die Konfliktauflösung übernahm daher unverändert die Staging-Projektdateien. Eine erneute Lizenzbewertung unveränderter NuGet-Pakete war nicht erforderlich.

### npm: direkte Pakete und geänderte transitive Pakete

Die npm-Pakete sind ausschließlich Entwicklungs-/Release- bzw. Testwerkzeuge (`devDependencies`) und werden nicht als Bestandteil der Blazor-Anwendung ausgeliefert. Unabhängig davon sind alle ermittelten Lizenzen permissiv und daher auch bei Weitergabe unauffällig.

| Paket | Version | Neu/geändert in diesem Branch | Lizenz | Kategorie | Bewertung |
|-------|---------|-------------------------------|--------|-----------|-----------|
| playwright | neu: 1.65.2 | Ja, direkt | Apache-2.0 | Permissiv | Unauffällig |
| semantic-release | 26.0.1 → 26.0.2 | Ja, direkt | MIT | Permissiv | Unauffällig |
| playwright-core | neu: 1.65.2 | Ja, transitiv | Apache-2.0 | Permissiv | Unauffällig |
| @semantic-release/core | 1.0.0-beta.13 → 1.0.0 | Ja, transitiv | MIT | Permissiv | Unauffällig |
| conventional-changelog-angular | 9.4.0 → 9.4.1 | Ja, transitiv | ISC | Permissiv | Unauffällig |
| conventional-commits-parser | 7.1.4 → 7.1.5 | Ja, transitiv | MIT | Permissiv | Unauffällig |
| hosted-git-info | 9.0.3 → 10.1.1 | Ja, transitiv | ISC | Permissiv | Unauffällig |
| hosted-git-info (nested unter normalize-package-data) | neu: 9.0.3 | Ja, transitiv | ISC | Permissiv | Unauffällig |
| lru-cache | 11.5.3 → 11.6.0 | Ja, transitiv | BlueOak-1.0.0 | Permissiv | Unauffällig |
| cross-spawn | 7.0.6 → 7.1.2 | Ja, transitiv | MIT | Permissiv | Unauffällig |
| handlebars | 4.7.9 → 4.7.10 | Ja, transitiv | MIT | Permissiv | Unauffällig |
| js-yaml | 5.5.0 → 5.6.0 | Ja, transitiv | MIT | Permissiv | Unauffällig |
| undici | 7.28.0 → 7.30.5 | Ja, transitiv | MIT | Permissiv | Unauffällig |

### GitHub Actions

Die externen Actions wurden im Branch nicht als Quellcode in das Repository kopiert, sondern werden ausschließlich in CI als versionierte Remote-Referenzen ausgeführt. Die Referenzierung wurde von Major-Tags auf Commit-SHA-Pins mit Versionskommentar umgestellt. Alle vier Actions sind MIT-lizenziert und damit unauffällig.

| Paket | Version | Neu/geändert in diesem Branch | Lizenz | Kategorie | Bewertung |
|-------|---------|-------------------------------|--------|-----------|-----------|
| actions/checkout | `@v7` → SHA `3d3c42e5aac5ba805825da76410c181273ba90b1` (Kommentar: v7.0.1) | Ja | MIT | Permissiv | Unauffällig |
| actions/setup-dotnet | `@v6` → SHA `0f4a354dd5547a28c70b7853dbd95d5b67886e73` (Kommentar: v6.1.0) | Ja | MIT | Permissiv | Unauffällig |
| actions/setup-node | `@v7` → SHA `8fccf151e3ba8038c300f83b40c8fd1e94f9c5ce` (Kommentar: v7.2.0) | Ja | MIT | Permissiv | Unauffällig |
| actions/upload-artifact | `@v7` → SHA `cf430e030ddbb5b0abf93d22962f4752f3646cd9` (Kommentar: v7.0.2) | Ja | MIT | Permissiv | Unauffällig |

## Unstimmigkeiten

Keine Unstimmigkeiten.

## Einschränkungen der Prüfung

- NuGet-Pakete wurden nicht erneut bewertet, weil der finale Diff keine NuGet-Änderung enthält.
- Die npm-Lizenzen stammen aus den maschinellen `license`-Feldern in `package-lock.json`; für jedes neue/geänderte npm-Paket im Lockfile-Diff lag eine solche Angabe vor.
- Die GitHub-Actions-Lizenzen wurden über die Lizenzmetadaten der jeweiligen `actions/*`-Repositories ermittelt. Es wurde nur die Lizenzvereinbarkeit der versionierten Action-Referenzierung bewertet, nicht die Sicherheits- oder Vertrauenswürdigkeit einzelner Action-Revisionen.
