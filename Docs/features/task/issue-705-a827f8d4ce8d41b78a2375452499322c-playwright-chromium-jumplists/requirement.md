# Anforderung: Playwright-Chromium-Starts erzeugen Windows-Jumplist-Artefakte – `--disable-custom-jumplist` zentral erzwingen

## Metadaten

| Feld | Wert |
|------|------|
| Aufgaben-ID | a827f8d4-ce8d-41b7-8a23-75452499322c |
| Issue | #705 |
| Anforderungstyp | Fehlerbericht |
| Branch | `task/issue-705-a827f8d4ce8d41b78a2375452499322c-playwright-chromium-jumplists` |
| Erstellt | 2026-12-20 |
| Kurztitel | Chromium-Starts in E2E-Tests und Skripten erzeugen tausende Windows-Jumplist-Dateien; Schalter `--disable-custom-jumplist` fehlt |

## Ziel / Problem (Fehlerbeschreibung)

Bei der Diagnose einer Windows-Explorer-Instabilität wurden **1.984 Sprunglistendateien** in `%AppData%\Microsoft\Windows\Recent\CustomDestinations` gefunden, die von temporären Playwright-Chromium-Profilen stammen. Diese Flut unerwünschter Dateien belastet bzw. beschädigt profilbezogene Explorer-Zustände (u. a. Navigationsbaum/Icon-Verhalten). Zusätzlich werden die temporären Profile nicht zuverlässig aufgeräumt.

**Ursache:** Jeder Chromium-Start in diesem Repository erfolgt ohne den Schalter `--disable-custom-jumplist`, obwohl Chromium damit einen Mechanismus anbietet, diese benutzerbezogenen Jumplist-Artefakte für Testbrowser vollständig zu unterbinden.

## Befund im Repository

- `FinanceManager.Tests.E2E/Infrastructure/PlaywrightWebAppFixture.cs` erzeugt `BrowserTypeLaunchOptions` **ohne** `Args` und startet Chromium über `LaunchAsync`.
- Mehrere Skripte unter `scripts/screenshots/` starten Chromium direkt mit `chromium.launch(...)`, teils bereits mit anderen `args`, aber **ohne** den Jumplist-Schalter.
- `--disable-custom-jumplist` wird aktuell im gesamten Repository nicht gesetzt.

## Erwartetes Verhalten

Jeder Chromium-Start des Repositories — E2E-Tests, Browser-Fixtures, Screenshot-/Diagnoseskripte und zentrale Hilfsfunktionen — verwendet `--disable-custom-jumplist`, sodass unter Windows keine neuen `CustomDestinations`-Dateien für temporäre Testprofile entstehen.

## Geltungsbereich

- `FinanceManager.Tests.E2E` (Browser-Fixture, Launch-Optionen)
- `scripts/screenshots/` (alle Chromium-Startpunkte, inkl. Screenshot- und Diagnoseskripte)
- Zentrale Hilfsfunktionen / Launcher für Browser-Starts
- Edge-/Chromium-Channel-Fallbackpfad (sofern vorhanden)

## Aufgaben

1. `BrowserTypeLaunchOptions.Args` im E2E-Fixture (`PlaywrightWebAppFixture.cs`) um `--disable-custom-jumplist` ergänzen.
2. Für die JavaScript-Screenshot-/Diagnoseskripte eine **gemeinsame Launch-Konfiguration** bzw. ein **zentrales Argument-Array** einführen (z. B. gemeinsames Node-Modul unter `scripts/screenshots/`) und den Schalter dort ergänzen.
3. Prüfen, ob der Edge-/Chromium-Channel-Fallback denselben Optionspfad nutzt; falls nicht, auch dort den Schalter setzen.
4. Regressionsschutz etablieren (siehe Akzeptanzkriterien).

## Nicht-funktionale Anforderungen

- Die Lösung ist möglichst **zentral**, sodass neue Tests oder Skripte die Einstellung nicht erneut vergessen können.
- Keine Verhaltensänderung für die eigentlichen Test-/Screenshot-Funktionen; der Schalter ist rein chromium-intern.
- Keine Auswirkungen auf Nicht-Windows-Plattformen (Schalter ist dort wirkungslos, darf aber gesetzt werden).

## Akzeptanzkriterien

1. Jeder Chromium-Start des Repositories — E2E-Tests, Browser-Fixtures, Screenshot-/Diagnoseskripte und zentrale Hilfsfunktionen — verwendet `--disable-custom-jumplist`.
2. Die Konfiguration ist zentral abgelegt (ein Argument-Array / eine Launch-Konfiguration je Technologie), sodass neue Aufrufer den Schalter nicht erneut vergessen können.
3. Ein Guard-Test, ein zentraler Launcher oder eine gleichwertige Prüfung verhindert Regressionen (z. B. Test, der direkte `chromium.launch`-Aufrufe ohne zentrales Argument-Array ablehnt).
4. Die Testsuite bzw. mindestens ein repräsentativer Chromium-Lauf wurde mit der Änderung ausgeführt.
5. Auf Windows entsteht bei einem kontrollierten Playwright-Lauf **keine neue** `%AppData%\Microsoft\Windows\Recent\CustomDestinations`-Datei für das temporäre Testprofil (Nachweis durch Vorher/Nachher-Vergleich des Verzeichnisses).

## Risiken / Hinweise

- Bestehende `args` in einzelnen Skripten dürfen nicht verloren gehen — das zentrale Array muss mit skriptspezifischen Argumenten zusammengeführt werden.
- Bestandsdateien in `CustomDestinations` werden durch diese Änderung nicht bereinigt; der Fix verhindert nur neue Artefakte.

## Out of Scope

- Bereinigung der bereits vorhandenen Jumplist-Dateien auf Entwicklungsmaschinen.
- Änderungen an der Playwright-Version oder am Browser-Channel selbst.
- Zuverlässigere Aufräumlogik für temporäre Profile (nur thematisch benachbart, nicht Teil dieses Issues).

## Offene Fragen

1. Existiert bereits ein zentrales Node-Modul für Screenshot-Launch-Optionen oder muss es neu angelegt werden? (In der Planung zu klären.)
2. Gibt es weitere Browser-Startpunkte außerhalb von `FinanceManager.Tests.E2E` und `scripts/screenshots/` (z. B. weitere Skripte oder Tools)? (Inventarisierung im Implementierungsplan.)
