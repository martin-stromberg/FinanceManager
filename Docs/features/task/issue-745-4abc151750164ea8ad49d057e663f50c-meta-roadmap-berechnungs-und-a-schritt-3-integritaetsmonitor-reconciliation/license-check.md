# Lizenzprüfung der Abhängigkeiten — Schritt 3 (Integritätsmonitor / Reconciliation)

**Status: Keine Lizenzrisiken**

Datum: 2026-12-29
Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-3-integritaetsmonitor-reconciliation`

## Prüfumfang und Methode

1. Vergleich des vollständigen Arbeitsstands (committete Branch-Historie + uncommitteter Implementierungsstand) gegen den Merge-Base mit `main` (`5ab911b36085f8e10ef6539546aed4447d78c837`, zugleich aktueller main-Stand).
2. Diff-Prüfung aller Abhängigkeitsmanifeste und Lockfiles: `*.csproj` (alle Projekte), `package.json`, `package-lock.json`, `NuGet.config`, `external/`.
3. Zusätzlich Prüfung des reinen Schritt-3-Arbeitsstands (`git diff HEAD`, uncommitteter Implementierungsstand inkl. Review-Korrekturen) auf Abhängigkeitsänderungen.
4. Scan aller neuen Dateien (untracked) nach Fremdcode-Markern (`copyright`, `licensed under`, `all rights reserved`, Lizenztexte) sowie Prüfung neuer/geänderter Assets (`wwwroot/icons`, `wwwroot/js`, Testdaten).

## Ergebnis: Neue Abhängigkeiten durch diesen Schritt

**Nein — der Implementierungsstand dieses Schritts führt keine neue externe Abhängigkeit ein.**

Beleg: `git diff HEAD` über `*.csproj`, `package.json`, `package-lock.json` zeigt ausschließlich:

- `FinanceManager.Tests/FinanceManager.Tests.csproj`: `<InternalsVisibleTo>`-Einträge und `<None Update>` für Testdaten — keine `PackageReference`-Änderung.
- `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj`: Verlinkung der Testdaten-ZIP — keine `PackageReference`-Änderung.
- Keine Änderung an `package.json` / `package-lock.json` im uncommitteten Stand.

## Geänderte Abhängigkeitsversionen im Gesamtbranch (nicht schritteigen)

Der Branch enthält über die Staging-/Main-Backmerges (u. a. Dependabot-PRs #698, #699) Versionsanhebungen bereits bestehender Abhängigkeiten. Diese stammen nicht aus der Implementierung dieses Schritts, wurden aber vorsorglich lizenzbewertet:

| Paket | Änderung | Lizenz | Bewertung |
|---|---|---|---|
| AngleSharp | 1.11.1 → 1.11.2 | MIT | Unbedenklich, permissiv, Lizenz unverändert |
| Markdig | 1.6.0 → 1.8.0 | BSD-2-Clause | Unbedenklich, permissiv, Lizenz unverändert |
| xunit.runner.visualstudio | 3.1.5 → 4.0.2 | Apache-2.0 | Unbedenklich, permissiv, nur Testwerkzeug (keine Auslieferung) |
| Microsoft.Playwright | 1.65.2 → 1.66.1 | Apache-2.0 | Unbedenklich, permissiv, nur E2E-Testwerkzeug |
| playwright (npm) | 1.65.2 → 1.66.1 | Apache-2.0 | Unbedenklich, permissiv, nur Testwerkzeug |

Es wurden **keine neuen Pakete** hinzugefügt (Diff zeigt nur Versionsänderungen vorhandener `PackageReference`-Einträge; keine neue `node_modules/`-Sektion in `package-lock.json`).

## Vendored / externe Artefakte

- `external/msTools.Updater/msTools.Updater.1.0.0-rc.1.nupkg` und `external/msTools.Web.Blazor/msTools.Web.Blazor.1.0.0.nupkg`: unverändert (`git diff <merge-base> --name-status -- external/` leer), freigegebene Erstanbieter-Pakete des Repository-Inhabers gemäß AGENTS.md. Keine Änderung, keine neue Lizenzrelevanz.
- `NuGet.config` unverändert (lokale Quelle `external/msTools.Updater`).

## Fremdcode-, Asset- und Lizenztextprüfung

- **Testdaten-ZIP** `FinanceManager.Tests/TestData/Backups/legacy-backup-v3-pre-reconciliation.zip`: Inhalt ist ausschließlich `backup-20261228233129.ndjson` — ein durch die anwendungseigene `BackupService`-Exportfunktion erzeugtes Backup eigener Testdaten. Kein Fremdmaterial, keine Lizenzpflicht.
- **EF-Migration** `20261228233706_AddAccountReconciliation(.Designer).cs`: per `dotnet ef migrations add` generierter eigener Code (projektkonform), keine Lizenzrelevanz.
- **Neue C#-Dateien** (Domain/Application/Infrastructure/Shared/Web/Tests): Scan sämtlicher neuer `.cs`-Dateien nach `copyright`, `licensed under`, `all rights reserved`, `MIT License`, `Apache License` — keine Treffer. Kein kopierter Fremdcode erkennbar; Neuentwicklungen im Projektstil.
- **Icons** (`wwwroot/icons/sprite.svg`): zwei neue Symbole (`eye`, `spinner`) im selben selbst gezeichneten Stroke-Stil wie die Bestandssymbole; keine Übernahme aus einem externen Icon-Set erkennbar (keine Lucide/Heroicons/Font-Awesome-/Material-Referenzen).
- **JS/CSS** (`wwwroot/js/auth.js`, `wwwroot/js/scroll.js` — aus Upstream-Merges stammend, `wwwroot/css/app.AccountReconciliation.css` neu): eigener Repository-Code ohne Lizenzheader oder Fremdvermerke.
- Keine Schriftarten, Bilder, Screenshots oder sonstige Fremdassets hinzugefügt.

## Verbleibende Risiken

Keine. Es bestehen keine Copyleft-Verpflichtungen (keine GPL/LGPL/AGPL/MPL-Abhängigkeit im betroffenen Umfang), keine neuen Lizenztext- oder Attributionspflichten und keine neuen externen Lieferantenpakete.

## Ausgeführte Kommandos / Belege

- `git status --short` — Ermittlung des uncommitteten Implementierungsstands und neuer Dateien.
- `git merge-base HEAD main` → `5ab911b36085f8e10ef6539546aed4447d78c837`.
- `git diff HEAD --name-only` gefiltert auf `*.csproj`, `package.json`, `package-lock.json`, `external/` — keine Abhängigkeitsänderung im Schritt-3-Stand.
- `git diff <merge-base> -- '*.csproj'` / `-- package.json` / `-- package-lock.json` — nur Versionsanhebungen bestehender Pakete (siehe Tabelle).
- `git diff <merge-base> --unified=0` gefiltert auf `PackageReference` — keine neuen Paketreferenzen.
- `git diff <merge-base> --name-status -- external/` — keine Änderung.
- `python -c "zipfile … namelist()"` — Inhalt der Testdaten-ZIP verifiziert (`backup-*.ndjson`, anwendungseigenes Format).
- `grep -liE "copyright|licensed under|all rights reserved|…"` über alle neuen `.cs`-Dateien sowie neue JS/CSS — keine Treffer.
