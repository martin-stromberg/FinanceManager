# Zentrale Playwright-Browserstarts (Issue #705)

Betrifft: interne Test-/Entwicklungsinfrastruktur (E2E-Tests, Screenshot-/Diagnoseskripte). Keine Endanwenderfunktion — es existiert bewusst keine Anwenderhilfe unter `Docs/help/` zu diesem Thema.

## Hintergrund: Warum `--disable-custom-jumplist` und `--test-type`?

Jeder Chromium-basierte Browserstart erzeugt unter Windows pro Browserprofil Jumplist-Artefakte (`*.customDestinations-ms`) in `%AppData%\Microsoft\Windows\Recent\CustomDestinations`. Da Playwright-Tests mit temporären Einmalprofilen laufen, entstanden tausende dieser Dateien (Befund: 1.984 Dateien), die den Windows-Explorer belasten (u. a. Navigationsbaum/Icon-Verhalten).

Beide Schalter werden an jeden Chromium-Launch übergeben:

- **`--disable-custom-jumplist`**: Teil des Issue-#705-Vertrags; wirkt auf älteren Chromium-Pfaden, reicht allein bei aktuellen Chromium-Versionen aber nicht mehr aus. Wird aus Kompatibilitäts- und Vertragsgründen weiter gesetzt.
- **`--test-type`**: Der wirksame Schalter. Quellbelegt in Chromium HEAD: `JumpListUpdater::IsEnabled()` in `chrome/browser/jumplist_updater_win.cc` wird durch `switches::kTestType` unterdrückt (siehe chromium.googlesource.com). Für **msedge** (proprietär, nicht quellprüfbar) ist die Wirksamkeit eine **empirische Beobachtung** — nachgewiesen für Edge `159.0.4402.55` am 2026-12-20 im kontrollierten Lauf (Vorher/Nachher-Diff des `CustomDestinations`-Verzeichnisses, siehe Abschnitt „Wirkungsnachweis"). **Dieser Nachweis ist versionsgebunden** und bei Edge-Upgrades nicht als übertragbare Gewissheit zu behandeln.

`--test-type` ist nicht verhaltensneutral: Es ändert weiteres testorientiertes Verhalten in Chromium (u. a. werden Test-Infobars unterdrückt und das Shutdown-Verhalten beeinflusst). Das ist bewusst akzeptiert, weil beide zentralen Pfade ausschließlich Test-, Screenshot- und Diagnoseautomatisierung bedienen — niemals Produktionsbrowser. Firefox/WebKit erhalten die Schalter grundsätzlich nicht (chromium-intern).

## Verbindliche zentrale Module

Neue Playwright-Browserstarts dürfen **nur** über diese zentralen Pfade erfolgen:

| Technologie | Zentrales Modul | Verwendung |
|---|---|---|
| C# (.NET) | `FinanceManager.Tests.E2E/Infrastructure/BrowserLaunchHelper.cs` — Methode `LaunchBrowserAsync` (intern, engine-selektiv; kapselt Optionserzeugung, msedge-Channel-Primärstart und Fallback ohne Channel in einem Optionspfad) | Alle Browserstarts in `FinanceManager.Tests.E2E` (Fixtures wie `PlaywrightWebAppFixture`, `BlazorServerSyncBrowserFixture`) |
| JS (Node) | `scripts/screenshots/lib/browser-launch.js` — `BASE_CHROMIUM_ARGS`, `mergeChromiumArgs(extraArgs)`, `launchChromium({ headless, extraArgs, channelFallback })` | Alle Chromium-Starts unter `scripts/` (Screenshot-/Diagnoseskripte). Skriptspezifische Args werden über `extraArgs` gemergt; `channelFallback: true` kapselt das msedge-Fallback-Muster. `require('playwright')` erfolgt bewusst lazy innerhalb der Launch-Funktion. |

Die öffentliche C#-Methode heißt absichtlich `LaunchBrowserAsync` (nicht `LaunchAsync`), damit kein Aufruf das verbotene Scan-Literal enthält — siehe Guards.

## Regressionsschutz (Guards und CI)

Direkte Launch-Aufrufe außerhalb der zentralen Module werden von Scan-Guards abgelehnt:

- **C#:** `FinanceManager.Tests/Architecture/ChromiumLaunchGuardTests.cs` — Launch-Aufrufe werden nach dem Entfernen der C#-Kommentare (Zeilen-/Blockkommentare; eine Fake-Implementierung im Kommentar zählt nicht) volltextbasiert und whitespace-tolerant per Regex `Launch(?:PersistentContext)?Async\s*\(` erkannt — auch `LaunchAsync (options)` mit Leerzeichen wird erfasst. Solche Aufrufe sind in `FinanceManager.Tests.E2E` ausschließlich in `BrowserLaunchHelper.cs` erlaubt. Zusätzlich prüft eine Inhaltsregel die Schalter-Verdrahtung strukturell: Die Konstanten `DisableCustomJumplistArgument` (`--disable-custom-jumplist`) und `TestTypeArgument` (`--test-type`) müssen deklariert sein und gemeinsam als erste zwei Elemente — in dieser Reihenfolge — **einer einzigen** Args-Array-Initializer-Instanz zugewiesen werden (`options.Args = new[] { DisableCustomJumplistArgument, TestTypeArgument [, ...] }`; separate Zuweisungen oder umgekehrte Reihenfolge schlagen fehl). Die Regex trifft den erlaubten zentralen Aufruf `LaunchBrowserAsync` nicht. Läuft über den regulären `dotnet test`-Schritt in CI.
- **JS:** `scripts/screenshots/lib/browser-launch.test.mjs` — der Scan ist regex-basiert (kein reines Literal-Includes) und erkennt in `scripts/**/*.{js,mjs,cjs}` außerhalb der Whitelist (zentrales Modul + Guard selbst) drei syntaktische Umgehungsvektoren: die Punktform whitespace-tolerant (`chromium\s*\.\s*launch` — deckt auch `chromium.launchPersistentContext` ab), die Bracket-Form (`chromium['launch']`/`chromium["launch"]`, whitespace-tolerant) und eine einfache Destructuring-Heuristik (`const { launch } = chromium` u. ä.). Legitime `firefox.launch(`/`webkit.launch(`-Aufrufe bleiben erlaubt; `node_modules/`, `.git/`, `bin/`, `obj/` sind vom Scan ausgenommen. Zusätzlich enthält der Guard verhaltensnahe `launchChromium`-Tests mit gemocktem `playwright`-Modul (kein echter Browserstart): exakte Args-Reihenfolge `--disable-custom-jumplist`, `--test-type` im Normal- und msedge-Fallbackpfad, headless-Durchreichung und Retry-Semantik, dazu Positiv-Tests der Merge-Funktion und ein Fixture-Selbsttest der Scan-Vektoren. Läuft über `npm run test:release-version`, das in den `build & test`-Jobs von `pr-staging-ci.yml` und `staging-ci.yml` als eigener Schritt `Node guard tests` ausgeführt wird.

**Dokumentierte Residualbereiche:** Ein reiner Regex-Scan kann keine Datenflussanalyse leisten — komplexere Alias- und Datenfluss-Umgehungen (`const bt = playwright.chromium; bt.launch(...)`, zur Laufzeit zusammengesetzte Member-Namen wie `chromium['lau' + 'nch']` oder indirekte Requires) bleiben unerkannt; die Destructuring-Heuristik deckt nur den Einzeilfall ab. Browserstarts außerhalb von `FinanceManager.Tests.E2E` (z. B. künftig in `tools/`) erfasst der C#-Scan nicht, Browserstarts außerhalb von `scripts/` erfasst der JS-Scan nicht — bei Einführung von Playwright in weiteren Projekten ist der Scanbereich zu erweitern.

## Wirkungsnachweis Windows / CustomDestinations

Der Nachweis erfolgte am 2026-12-20 durchgehend read-only gegenüber `%AppData%\Microsoft\Windows\Recent\CustomDestinations` (reine Lese-Inventuren per `readdir`/`stat`, Vorher/Nachher-Diff, keine Dateiinhalte, nichts verändert). Innerhalb des Beobachtungsfensters liefen **drei kontrollierte Browser-Starts über die zentralen Pfade** — zweimal über den msedge-Channel (einmal msedge-Probe über `lib/browser-launch.js` mit `channelFallback: true`, einmal der E2E-Test über `BrowserLaunchHelper` mit msedge-Default) und einmal gebündeltes Chromium über `lib/browser-launch.js`. Ergebnis für Microsoft Edge **159.0.4402.55**: Dateianzahl **204 → 204**, `ADDED=[]`, `REMOVED=[]`, `CHANGED=[]` — also keine einzige neue oder geänderte Datei. Die verzögerte Verifikations-Inventur **+85 s** nach dem Schließen aller Browser-Prozesse (Absicherung gegen asynchrone Schreibvorgänge des Shell-/Jumplist-Subsystems) bestätigte das Ergebnis: ebenfalls 204 Dateien, Added/Changed leer.

Die **positive Kalibrierung** stammt nicht aus diesem finalen, akzeptierten Lauf, sondern aus der fehlgeschlagenen Voriteration bzw. den kontrollierten Vergleichsläufen: Dort erzeugte msedge **ohne** `--test-type` (sowohl ganz ohne Schalter als auch mit nur `--disable-custom-jumplist`) bei **jedem** Start genau eine neue `*.customDestinations-ms`-Datei (vier Starts → vier neue Dateien). Der Kontrast zum leeren Diff der finalen Iteration bei identischem Browser, Channel und Startpfad ist damit hergestellt; ein erneuter Kalibrator-Lauf wurde bewusst unterlassen, weil die read-only-Auflage das Entfernen einmal erzeugter Dateien verbietet und jede weitere Verunreinigung des Benutzerprofils ohne Nutzen wäre.

Die detaillierten Protokolle, Inventur-Snapshots und die maschinelle Diff-Auswertung liegen im PR-/Commit-Kontext des Issues #705 vor; das ursprüngliche Lifecycle-Feature-Verzeichnis wird am Ende des Lifecycles gelöscht und ist daher kein dauerhafter Belegort. Bei Zweifeln an der Wirksamkeit nach einem Edge-/Chromium-Versionswechsel ist dieser kontrollierte Lauf mit Nennung von Browserversion und Datum zu wiederholen.
