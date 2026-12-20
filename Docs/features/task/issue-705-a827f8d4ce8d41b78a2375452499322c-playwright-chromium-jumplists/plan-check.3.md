# Planprüfung (3. Runde): `--disable-custom-jumplist` für alle Playwright-Chromium-Starts

**Status: Plan lückenhaft**

**Issue:** #705 · **Branch:** `task/issue-705-a827f8d4ce8d41b78a2375452499322c-playwright-chromium-jumplists` · **Geprüft:** 2026-12-20 (dritte, eigenständige Prüfung nach Schließung von L1–L4/N1–N3)
**Prüfumfang:** requirement.md, inventory.md + Detaildokumente (`inventory/querschnitt.md`, `inventory/playwright-konfiguration.md`, `inventory/test-infrastruktur.md`), plan.md (überarbeitet), plan-check.1.md, plan-check.2.md; unabhängige Verifikation an csproj-Dateien, Workflows, package.json, Muster-Vorbild `RazorRootAbsolutePathTests.cs`, Quellcode-Zeilen und repoweiten Greps.

## Zusammenfassung

Die Befunde L1–L4 und N1–N3 sind **tatsächlich und konsistent geschlossen** — die Schließung wurde nicht nur diffbasiert, sondern gegen den Quellbestand eigenverifiziert (Details unten). Der Plan ist in allen tatsächlichen Annahmen korrekt und bis auf **eine** kleine, präzise behebbare Lücke vollständig implementierbar: Die C#-Exklusivitätsregel A erfasst `LaunchPersistentContextAsync(` nicht, während die JS-Seite das äquivalente `chromium.launchPersistentContext` ausdrücklich und begründet miterfasst — eine unbegründete Asymmetrie im zentralen Regressionsschutz (AK3) gegenüber derselben Artefakt-Klasse. Die Korrektur ist eine einzelne Zeile in der Scan-Spezifikation bzw. eine ausdrückliche Residualbereichs-Dokumentation.

## Verifikation der Schließung von L1–L4 und N1–N3

### N1 — Teilstring-Widerspruch Regel A: **gelöst** ✔ (eigenverifiziert auf Zeichenebene)

- Die Helfer-Methode heißt verbindlich `LaunchBrowserAsync` (Schritt 2.1). Zeichenkettenprüfung: `LaunchBrowserAsync(` enthält den Teilstring `LaunchAsync(` **nicht** (auf `Launch` folgt `Browser`) — die Exklusivitätsregel bleibt ein reiner Literalscan ohne Empfänger-Heuristiken, exakt wie in Schritt 1.1 behauptet.
- Eigenverifiziert am Ist-Stand: `LaunchAsync(` kommt repoweit in `*.cs` (ohne `bin/`/`obj/`) ausschließlich an drei Stellen vor — `PlaywrightWebAppFixture.cs` Z. 340 + 348 und `BlazorServerSyncPlaywrightTests.cs` Z. 184 (Grep über das gesamte Repository, keine weiteren Treffer außerhalb des E2E-Projekts). Nach dem geplanten Fix steht das Literal also tatsächlich nur noch in `BrowserLaunchHelper.cs`; die Erwartung in Schritt 2.5 ist erfüllbar.
- Die namensgleiche private Fixture-Methode `LaunchBrowserAsync` existiert bereits (Z. 318, eigenverifiziert) — die bewusste Namensgleichheit (Schritt 2.3) ist unproblematisch und kollidiert nicht mit dem Scan.
- Verbleibende Umgehungsformen (Whitespace-Variante `LaunchAsync (`, Aliasing des BrowserType) fallen unter denselben akzeptierten Residualbereichs-Charakter wie beim Muster-Vorbild `RazorRootAbsolutePathTests` (dort Z. 17–25 explizit so gehandhabt) — kein Befund.

### N2 — `node_modules`-Falsch-Positive: **gelöst** ✔

- Schritt 1.2 legt verbindliche Ausschlüsse fest (`node_modules/`, `.git/`, `bin/`, `obj/`) und benennt `scripts/screenshots/node_modules/` ausdrücklich mit korrekter Begründung (lokale Installation von `playwright` 1.62.0 laut `scripts/screenshots/package.json`, eigenverifiziert vorhanden samt `package-lock.json`).
- C#-Seite: `bin/`/`obj/`-Exklusion jetzt in Schritt 1.1 explizit; die Behauptung „Standard beim Muster-Vorbild" stimmt — `RazorRootAbsolutePathTests.cs` Z. 406 filtert tatsächlich Segmente `bin`/`obj` (eigenverifiziert).

### N3 — Scan-Muster-Mehrdeutigkeit: **gelöst** ✔ (eigenverifiziert)

- Verbindliches Muster ist jetzt das Literal `chromium.launch`; die Datenfluss-Klammeralternative ist gestrichen. Eigenverifiziert: Die legitimen Firefox/WebKit-Direktaufrufe existieren in `cssom-gate.js` Z. 123/126 und `csp-visual-baseline.js` Z. 177/180 als `firefox.launch(`/`webkit.launch(` — beide enthalten `chromium.launch` nicht, lösen den Guard also zutreffend nicht aus, und Schritt 3.2 („Firefox/WebKit-Zweige unverändert chromium-arg-frei") ist damit konsistent.
- Alias-Umgehung ist als dokumentierter Residualbereich benannt, ohne Pflicht-Zusatzheuristik — vorbildkonform und akzeptabel.

### L1 — Fabrik-Test im E2E-Projekt: **gelöst** ✔ (csproj eigenverifiziert)

- `FinanceManager.Tests.E2E.csproj` Z. 16/19/20: `Microsoft.NET.Test.Sdk` 18.13.0, `xunit.v3` 4.0.4, Runner vorhanden — eigene Testinfrastruktur, `BrowserLaunchHelperTests` im selben Assembly testbar, kein `InternalsVisibleTo` nötig (internal sichtbar innerhalb desselben Projekts).
- Nebenbefund (nicht blockierend, bereits in Runde 2 notiert, weiterhin gültig): Z. 38/42 setzen `CS1591` in `WarningsAsErrors` — der neue Helfer und die Testklasse benötigen XML-Dokumentation; reine Implementierungshürde.

### L2 — Zirkularität des Scans: **gelöst** ✔

- Helfer kapselt Optionserzeugung **und** Launch inkl. msedge-Fallback; der Scan ist eine echte Exklusivitätsregel. Ist-Stand der Fallback-Semantik (`PlaywrightWebAppFixture.cs` Z. 333–352, eigenverifiziert: Primär mit Channel, `catch` → `Channel = null` → gleiche `opts` erneut) wird laut Plan unverändert übernommen — Args gehen im Fallback nicht verloren.

### L3 — Scan-Glob: **gelöst** ✔ (repoweit eigenverifiziert)

- Grep über `scripts/**/*.js|*.mjs|*.cjs` (ohne `node_modules`): `chromium.launch` kommt in **exakt** den neun Dateien J1–J9 vor, in keiner weiteren Datei unter `scripts/`, `tools/` oder `.githooks/` — Scan-Reichweite „ganz `scripts/`" ist damit vollständig und die Querschnittsliste im Plan (11 Startpunkte) deckt sich exakt mit dem Ist-Stand.
- `scripts/screenshots/lib/` existiert mit `app-harness.js` (eigenverifiziert) — der Ablageort des neuen Moduls ist belegt und regelkonform (kebab-case, beim Skriptbereich).

### L4 — CI-Wirksamkeit: **gelöst** ✔ (Workflows eigenverifiziert)

- `pr-staging-ci.yml` Z. 113/116 (Job `build & test`, `windows-latest`), Z. 132–136 (`setup-node`, gepinnt), Z. 142 (`npm ci`); `staging-ci.yml` Z. 102/105, Z. 119–123, Z. 129 analog — die Vorbedingungen stimmen exakt, ein einzelner Run-Schritt ist ein Minimal-Eingriff. Root-`package.json` zählt in `test:release-version` vier Testdateien explizit auf (eigenverifiziert) — die Pflicht-Ergänzung in Schritt 1.3 ist korrekt erkannt.

## Neuer Befund (einzige verbleibende Lücke)

### K1 — C#-Regel A erfasst `LaunchPersistentContextAsync(` nicht — unbegründete Asymmetrie zur JS-Seite (klein, aber konkret)

**Beleg:**

- Schritt 1.1, Regel A verbietet ausschließlich das Literal `LaunchAsync(`. Die Zeichenkette `LaunchPersistentContextAsync(` enthält diesen Teilstring **nicht** (auf `Launch` folgt `Persistent`) — ein künftiger direkter Persistent-Context-Start im E2E-Projekt würde den Guard nicht auslösen, obwohl er einen vollwertigen Chromium-Prozess mit Profil startet und damit exakt dieselbe Jumplist-Artefakt-Klasse erzeugt, die dieses Issue beseitigt (requirement.md Z. 16/28).
- Die JS-Seite des **selben Plans** behandelt den äquivalenten Fall ausdrücklich als erfasst: Schritt 1.2 — „Das Literal erfasst nebenbei auch `chromium.launchPersistentContext` (Teilstring)". Der Plan zeigt dort also erkennbare Absicht, Persistent-Context-Starts in den Regressionsschutz einzubeziehen — auf der C#-Seite fehlt das stillschweigend, und der dokumentierte Residualbereich in Schritt 1.1 nennt nur Browser-Starts **außerhalb** des E2E-Projekts, nicht diesen projektinternen Umgehungspfad.
- Persistent-Context ist zudem kein exotischer Pfad: Er ist das Standard-Playwright-Muster für dauerhafte Authentifizierungszustände (storageState-Alternative) und damit eine realistische künftige Erweiterung genau dieser E2E-Suite. Aktuell existiert kein solcher Aufruf (repoweiter Grep `LaunchPersistentContext` über `*.cs` ohne `bin/`/`obj/`: kein Treffer — eigenverifiziert), es geht also ausschließlich um die Endgültigkeit der Scan-Regel, nicht um einen Ist-Mangel.

**Korrektur (eine von beiden, einzeilig):**

1. Regel A in Schritt 1.1 um das zweite Literal `LaunchPersistentContextAsync(` erweitern („verbotene Literale: `LaunchAsync(` und `LaunchPersistentContextAsync(`, Whitelist unverändert") — deckt sich mit der JS-Intention und kostet eine Scan-Zeile; oder
2. falls bewusst nicht gewollt: ausdrücklich als Residualbereich im Guard-Kommentar und in Schritt 1.1 dokumentieren (mit Begründung) — dann ist die Asymmetrie zur JS-Seite wenigstens eine entschiedene statt einer übersehenen.

Variante 1 ist naheliegend, weil sie die im Plan bereits dokumentierte JS-Intention spiegelt.

## Kleinere Anmerkungen (nicht blockierend)

- **Modul-Ladezeit im Guard-Test:** Der Positiv-Test von `mergeChromiumArgs` (Schritt 3.3) importiert `lib/browser-launch.js`. Verlangt das Modul beim Laden top-level `require('playwright')`, hängt der reine Scan-/Merge-Test von der Playwright-Auflösbarkeit ab. In CI ist das unproblematisch (Root-`npm ci` installiert `playwright` 1.66.0 laut Root-`package.json`, Auflösung von `scripts/screenshots/lib/` über aufsteigende `node_modules`-Suche gegeben); robust gegenüber lokalen Teilinstallationen ist ein lazily-required Playwright innerhalb der Launch-Funktion. Implementierungsdetail, keine Planänderung nötig — bei der Implementierung beachten.
- **Schritt 3.1, „bzw."-Formulierung** („Firefox/WebKit bleiben außerhalb des Helfers **bzw.** erhalten eine engine-neutrale Variante"): zwei alternative Umsetzungen, beide zulässig und mit dem Scan verträglich — geringfügige Offenheit, aber ohne Mehrdeutigkeit für die Akzeptanz, da beide Varianten die Schalter-frei-Eigenschaft sicherstellen. Keine Korrektur erforderlich.
- Benennung `test:release-version` für einen Skript, das künftig auch Browser-Launch-Guards ausführt, ist semantisch ungenau, aber kosmetisch und im Bestand etabliert — kein Befund.

## Bewertung je Prüffrage

| Prüffrage | Ergebnis |
|---|---|---|
| L1–L4 und N1–N3 tatsächlich implementierbar und konsistent gelöst? | **Ja** — alle sieben eigenverifiziert; `LaunchBrowserAsync` kollidiert nachweislich nicht mit `LaunchAsync(`, Scan-Exklusionen vollständig (`node_modules`/`.git`/`bin`/`obj` in JS, `bin`/`obj` in C#), JS-Verbot trifft nur Chromium (`firefox.launch`/`webkit.launch` Z. 123/126/177/180 eigenverifiziert unberührt) |
| Scan-Regeln in endgültiger Form konkret implementierbar? | Bis auf **K1** ja: beide Guards sind reine Literalscans mit exakten Whitelists, Exklusionen und Inhaltsregeln; K1 ist die einzige verbliebene Unvollständigkeit (projektinterner Persistent-Context-Umgehungspfad in C# weder erfasst noch als Residual entschieden) |
| Alle Akzeptanzkriterien abgedeckt (CI-Regressionsschutz, realer Chromium-Lauf, Windows-CustomDestinations)? | Ja — AK1/AK2 über Querschnittsliste (11/11 Startpunkte verifiziert) + zentrale Helfer je Technologie; AK3 über beide Guards inkl. CI-Verankerung (`npm run test:release-version` in beiden `build & test`-Jobs, Vorbedingungen verifiziert) und Mutationsprobe; AK4 über repräsentative Läufe mit ausdrücklicher Real-Lauf-Pflicht (Schritt 4.2/4.3, AS5); AK5 über read-only Vorher/Nachher-Differenz mit positivem Kalibrator (Schritt 5) |
| Workflow-/csproj-/package.json-Annahmen korrekt? | Ja, ausnahmslos eigenverifiziert: Jobnamen, Runner, Node-Setup/`npm ci`-Zeilen in beiden Workflows; Test-Sdk/xunit.v3 und `CS1591` in der E2E-csproj; explizite Aufzählung in Root-`package.json`; `lib/`-Ablage existiert; Namespace-Ungenauigkeit des Vorbilds (`FinanceManager.Tests.Web` bei Ordner `Architecture/`, Z. 3 eigenverifiziert) korrekt erkannt und sauber aufgelöst |
| Neue unbestätigte Scope-Ausschlüsse / Widersprüche zu AGENTS.md / unklare Abnahme? | Keine. Ablageorte regelkonform (`scripts/screenshots/browser-launch.test.mjs` als `<Name>.test.mjs` beim Skript; `FinanceManager.Tests/Architecture/ChromiumLaunchGuardTests.cs` als Querschnittsguard; `FinanceManager.Tests.E2E/Tests/Infrastructure/BrowserLaunchHelperTests.cs` gemäß E2E-Regel; Fixture-Helfer in `Infrastructure/`). CI-Einbindung jetzt transparent deklariert statt eigenmächtig ausgeschlossen. Fehlerbericht-Prozess (rot → Fix → Nachweis) eingehalten. Keine unklaren Test-/Abnahmeanforderungen |

## Ergebnis

Der Plan ist in dieser Runde faktisch vollständig verifiziert und alle Vorbedenken sind tragfähig geschlossen. Einzig **K1** ist eine echte, wenn auch kleine Lücke in der Endgültigkeit der Scan-Regeln: Der projektinterne Umgehungspfad `LaunchPersistentContextAsync` ist auf der C#-Seite weder erfasst noch begründet ausgenommen, während die JS-Seite denselben Fall ausdrücklich einbezieht. Die Korrektur besteht in **einer einzigen ergänzenden Zeile** in Schritt 1.1 (Literal erweitern oder Residual dokumentieren). Da die Prüffrage „Scan-Regeln in ihrer endgültigen Form konkret implementierbar" erst nach dieser Entscheidung uneingeschränkt mit ja beantwortet werden kann, lautet der Status **Plan lückenhaft** — mit dem ausdrücklichen Hinweis, dass keine inhaltliche Neuausrichtung erforderlich ist und nach der Ein-Zeilen-Korrektur keine weiteren Prüfpunkte offen sind.
