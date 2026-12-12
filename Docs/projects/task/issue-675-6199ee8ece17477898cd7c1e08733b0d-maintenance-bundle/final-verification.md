# Abschlussverifikation – maintenance bundle

Stand: finaler Branchstand vor PR-Erstellung.

## Build und statische Prüfungen

- `dotnet format FinanceManager.sln --verify-no-changes --no-restore --severity error`: **bestanden** (Exit 0).
- CI-näher Build mit `TreatWarningsAsErrors=true` und den in `pr-staging-ci.yml` freigegebenen Warnungsausnahmen: **bestanden**, 0 Fehler, 94 Warnungen; alle verbleibenden Warnungen gehören zu den freigegebenen xUnit-/BL0005-Kategorien.
- `dotnet list FinanceManager.sln package --vulnerable --include-transitive`: **keine vulnerable Pakete** in allen Projekten.
- Pre-commit-Hooks bei allen Commits: bestanden (XML-Dokumentation, Lokalisierung, Razor-/Stub-/Enum-/Secret-Checks, soweit im Hook verfügbar).

## Tests

- Unit-Tests `FinanceManager.Tests` mit Coverage/TRX: **3183/3183 bestanden**, 0 fehlgeschlagen, 0 übersprungen.
- Integrations-Tests `FinanceManager.Tests.Integration` mit Coverage/TRX: **214/214 bestanden**, 0 fehlgeschlagen, 0 übersprungen.
- Darin enthalten bzw. ergänzend relevant:
  - `LegacySqliteDatabaseRecoveryTests`: 9/9 bestanden.
  - `UserImportSettingsRebuildGuardTests`: 2/2 bestanden.
  - `SchemaPatcherTests`/`SchemaPatcherSourceGuardTests`: bestanden.
- Release-Publish `FinanceManager.Web -c Release`: erfolgreich.
- E2E-/Smoke-Nachweis der einzigen sichtbaren Razor-Änderung: veröffentlichte Anwendung mit frischer SQLite-Datenbank gestartet, Benutzer registriert und angemeldet, `/legal` im Browser geöffnet und als Vollbildschirm-Screenshot geprüft. Die Seite rendert vollständig; die entfernten Serilog-/Legacy-Pakete erscheinen nicht mehr in der Drittanbieterliste. Nachweisdatei: SCM-Anhang `legal-dependencies.png`.
- Die vollständige E2E-Suite wurde lokal nicht komplett ausgeführt; sie ist Teil der PR-CI. Für diese Änderung sind die relevanten Pfade zusätzlich durch Integrations-/Startuptests und den Browser-Smoke-Nachweis abgedeckt.

## Datenbank-/Upgrade-Verifikation

- Upgrade-Matrix in `upgrade-matrix.md` aktualisiert und durch synthetische SQLite-Fixtures sowie EF-Migrationsprüfung abgedeckt.
- `LegacySqliteDatabaseRecovery` wurde gegen Pre-Identity-, Pre-v1.20- und Pre-v1.31-Fixtures sowie gegen aktuelle/neue Datenbanken getestet.
- `UserImportSettingsRebuildGuard` wurde gegen den historischen Pre-v1.20-Verlustpfad getestet: nicht-default Benutzereinstellungen bleiben über den `FixUserImportSplitSettings`-Rebuild erhalten.
- Frischer Datenbankstart erfolgt regulär ohne Legacy-Rename- oder Recovery-Pfad; der Browser-Smoke-Lauf nutzte eine neue leere SQLite-Datei und startete erfolgreich.

## Dependency-Verifikation

- Keine 2.3.x-ASP.NET-Core-Pakete, keine Serilog-Pakete und keine Portable-BouncyCastle-Pakete mehr direkt oder transitiv im Paketgraph.
- `Microsoft.IdentityModel.Tokens`/`System.IdentityModel.Tokens.Jwt`: 8.25.0.
- `Microsoft.Playwright`: 1.65.2.
- `xunit.v3`: 4.0.4.
- Verbleibende transitive Abhängigkeiten und ihre Ursachen sind in `steps/04-06-dependencies.md` dokumentiert.

## Bewusste Abweichungen und Annahmen

- PR #644 wurde als der im Auftrag vermutlich gemeinte zweite Dependabot-PR interpretiert und integriert. Diese Annahme ist seit Projektplanung dokumentiert; eine ausdrückliche nachträgliche Bestätigung erfolgte nicht.
- Die vollständige E2E-Laufzeitvalidierung erfolgt durch die PR-CI statt vollständig lokal.
- Bereits in der Vergangenheit durch das ursprüngliche v1.20-Upgrade verlorene Benutzereinstellungen können nicht rekonstruiert werden. Der neue Guard verhindert den Verlust für noch nicht aktualisierte Pre-v1.20-Datenbanken.
