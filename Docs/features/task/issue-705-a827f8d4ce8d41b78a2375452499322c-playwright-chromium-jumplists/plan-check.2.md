# Planprüfung (2. Runde): `--disable-custom-jumplist` für alle Playwright-Chromium-Starts

**Status: Plan lückenhaft**

**Issue:** #705 · **Branch:** `task/issue-705-a827f8d4ce8d41b78a2375452499322c-playwright-chromium-jumplists` · **Geprüft:** 2026-12-20 (zweite, eigenständige Prüfung nach Überarbeitung)
**Prüfumfang:** requirement.md, inventory.md + Detaildokumente, plan.md (überarbeitet), plan-check.1.md; unabhängige Verifikation an csproj-Dateien, Workflows, package.json, Quellcode-Zeilen und repoweiten Greps.

## Zusammenfassung

Die vier Lücken L1–L4 aus `plan-check.1.md` sind adressiert und die gewählten Lösungen sind grundsätzlich tragfähig — die Verifikation der zugrunde liegenden Tatsachen (E2E-eigenes Test-Sdk/xunit, keine Projektreferenz `FinanceManager.Tests` → E2E, Node-Setup/`npm ci` in beiden `build & test`-Jobs) bestätigt die Plan-Annahmen ausnahmslos. Die frische, vollständige Eigenprüfung hat jedoch **einen neuen, harten internen Widerspruch** im Scan-Guard-Design gefunden (N1): Die Exklusivitätsregel A kann nach dem geplanten Fix per Zeichenkettenlogik niemals grün werden, weil die Aufrufer den Helfer unter dem Namen `BrowserLaunchHelper.LaunchAsync(...)` aufrufen — das Literal `LaunchAsync(` steht dann zwangsläufig auch in den Fixture-Dateien. Dazu kommt eine fehlende `node_modules`-Exklusion im JS-Scan (N2), die den Guard bei lokaler Installation der Screenshot-Abhängigkeiten massenhaft falsch-positiv macht. Beide Korrekturen sind klein und präzise umsetzbar, müssen aber im Plan festgelegt werden, weil sie Benennung bzw. Scan-Spezifikation betreffen.

## Verifikation der Lückenschließung L1–L4

### L1 — Fabrik-Test ohne Projektreferenz: **gelöst** ✔

- Eigenverifiziert: `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj` enthält `Microsoft.NET.Test.Sdk` (18.13.0), `xunit.v3` (4.0.4) und `xunit.runner.visualstudio` — eigene Testinfrastruktur vorhanden, Option (a) ist umsetzbar.
- Eigenverifiziert: `FinanceManager.Tests/FinanceManager.Tests.csproj` referenziert nur `Application`, `Infrastructure`, `Domain`, `Web`, `Shared` — **keine** E2E-Referenz; der Plan führt auch keine ein und begründet das explizit (Schritt 2.2, Offene Punkte Nr. 3).
- Die testbare interne Optionserzeugung (`internal static CreateOptions`) ist im selben Assembly testbar — kein `InternalsVisibleTo` nötig. Konsistent.

### L2 — Datenfluss-Scan nicht operationalisierbar: **konzeptionell gelöst, aber neue Widersprüchlichkeit N1** ⚠

Der planseitige Ausweg (Helfer kapselt den Launch selbst, Scan wird zur einfachen Exklusivitätsregel) ist der richtige strukturelle Ansatz und beseitigt die Zirkularität des ersten Entwurfs. Die konkrete Spezifikation ist jedoch in sich widersprüchlich — siehe N1 unten.

### L3 — Scan-Glob-Widerspruch: **gelöst** ✔

- Schritt 1.2 legt einheitlich fest: ganz `scripts/`, alle drei Erweiterungen `.js`/`.mjs`/`.cjs`, Whitelist exakt zwei Dateien, Inhaltsregel auf das zentrale Modul. Der frühere Widerspruch zwischen Schritt 1.2 und der Risiko-Mitigation ist beseitigt (Risikotabelle Z. 159 nun deckungsgleich).
- Eigenverifiziert: `scripts/stitch/` enthält keine `chromium.launch`/`.launch(`-Vorkommen (Grep ohne Treffer); `.cjs`/`.mjs`-Dateien existieren unter `scripts/` (u. a. `verify-release-version.cjs`), die Erweiterung der Glob ist also sachlich begründet.

### L4 — CI-Wirksamkeit des JS-Guards: **gelöst** ✔

- Eigenverifiziert: `pr-staging-ci.yml` (Job `build & test`, Z. 113/116) und `staging-ci.yml` (Job `build & test`, Z. 101–105) enthalten jeweils `Setup Node.js` (`setup-node`, node-version 26, npm-Cache) und `npm ci` — die behauptete Vorbedingung stimmt exakt. Ein einzelner Run-Schritt `npm run test:release-version` ist tatsächlich ein < 6-Zeilen-Eingriff, kein Workflow-Umbau.
- Zusätzlich geprüft (neues Risiko, entkräftet): Die Jobs laufen auf `windows-latest` (`pr-staging-ci.yml` Z. 116, `staging-ci.yml` Z. 105); der einzige bestehende Node-Test mit externem Prozessaufruf (`workflow-security.test.mjs` Z. 95) nutzt `pwsh`, das auf Windows-Runnern vorinstalliert ist — die vier bestehenden Testdateien sind plattformtauglich. `workflow-security.test.mjs` prüft nur `uses:`-Pinning; ein zusätzlicher `run:`-Schritt verletzt keine seiner Regeln (eigene Lektüre der Testdatei).
- Die Scope-Entscheidung ist jetzt nicht mehr eigenmächtig-ausgeschlossen, sondern als Teil des Regressionsschutzes deklariert und in der Scope-Tabelle begründet — das ist eine vertretbare, transparente Auslegung von AK3 („verhindert Regressionen").

## Neue Befunde

### N1 — Regel A ist mit dem geplanten Helfer-Namen nicht erfüllbar: interner Widerspruch (blockierend)

**Beleg direkt aus dem Plan:**

- Schritt 1.1, Regel A: „Das Literal `LaunchAsync(` darf ausschließlich in der einen zentralen Datei `Infrastructure/BrowserLaunchHelper.cs` vorkommen […]. Jeder weitere Fund — auch in neuen/zukünftigen Dateien — lässt den Test fehlschlagen."
- Schritt 2.3: „die Fixture ruft nur noch `BrowserLaunchHelper.LaunchAsync(...)` auf" — und AS2/Schritt 2.4 für C2 analog.

Die Zeichenkette `BrowserLaunchHelper.LaunchAsync(` **enthält** das Literal `LaunchAsync(` als Teilstring. Ein reiner Dateiscan ohne Datenfluss-Annahmen (ausdrücklich so gefordert, Teststrategie-Tabelle Z. 144) findet das Literal daher nach dem Fix in `PlaywrightWebAppFixture.cs` und `BlazorServerSyncPlaywrightTests.cs` — die Erwartung in Schritt 2.5 („C#-Scan-Guard […] werden grün") ist unter den spezifizierten Regeln **unmöglich**. Der Plan widerspricht sich hier selbst; die Begründung in Schritt 1.1 („nicht zirkulär, weil die Fixtures nach Schritt 2 keinen eigenen Launch mehr durchführen") verwechselt die semantische Ebene (kein eigener Launch) mit der Textebene (das Literal steht im Aufruf).

**Korrektur (eine der beiden Varianten festlegen):**

1. **Helfer-Methode umbenennen**, sodass ihr Name das Literal nicht enthält — z. B. `BrowserLaunchHelper.LaunchBrowserAsync(...)` oder `StartBrowserAsync(...)`: `LaunchBrowserAsync(` enthält den Teilstring `LaunchAsync(` nicht (auf `Launch` folgt `Browser`). Die Exklusivitätsregel bleibt dann exakt wie spezifiziert implementierbar. Diese Variante ist die einfachste und hält die Scan-Regel frei von Empfänger-Heuristiken.
2. Alternativ die Scan-Regel verfeinern (z. B. Regex auf den Playwright-Empfänger `(browserType|Chromium|Firefox|Webkit)\.LaunchAsync\(` bzw. negative Lookbehind-Exklusion von `BrowserLaunchHelper.`) — funktioniert, ist aber fehleranfälliger und muss dann vollständig im Plan spezifiziert sein, inklusive der Frage, ob Aliasing (`var bt = playwright.Chromium; bt.LaunchAsync(...)`) erfasst oder als dokumentierter Residualbereich akzeptiert wird.

### N2 — JS-Scan ohne `node_modules`-Exklusion nicht korrekt operationalisiert (blockierend für Schritt 1.2)

**Beleg:** `scripts/screenshots/package.json` deklariert echte Abhängigkeiten (`playwright` 1.62.0, `pngjs`, `gifenc`) und es existiert eine `package-lock.json` in demselben Verzeichnis — eine lokale Installation erzeugt `scripts/screenshots/node_modules/` mit tausenden `.js`-Dateien, von denen etliche (Playwright-Quellen) das Muster `chromium.launch` enthalten. Die Scan-Spezifikation „alle Dateien `scripts/**/*.js`/`*.mjs`/`*.cjs`" (Schritt 1.2) ohne Ausnahme von `node_modules` würde den Guard bei installierten Abhängigkeiten permanent rot werden lassen — unabhängig von jeder Regression. In CI tritt das nicht auf (dort läuft nur Root-`npm ci`, verifiziert), lokal ist es aber realistisch, da die Screenshot-Skripte ihre Abhängigkeiten irgendwoher auflösen müssen.

**Korrektur:** In Schritt 1.2 explizit ergänzen: Der Scan schließt alle `node_modules/`-Segmente (und ggf. `bin/obj`-analoge generierte Pfade) aus. Ein-Satz-Präzisierung; zugleich für den C#-Guard in Schritt 1.1 die `bin/`/`obj/`-Exklusion festlegen (Standard beim Muster-Vorbild, aber im Plan nicht genannt).

### N3 — Scan-Muster `.launch(` vs. `chromium.launch` gegenüber Firefox/WebKit-Zweigen präzisieren (klein)

Schritt 1.2 nennt als Muster „`chromium.launch` (bzw. allgemein `.launch(` auf einem Chromium-BrowserType)". Die Klammer-Alternative ist wieder eine Datenfluss-Formulierung, die ein Dateiscan nicht entscheiden kann — und wörtlich als „verbiete `.launch(` überall" gelesen, träfe sie nach dem Fix die **legitimen** Firefox/WebKit-Zweige in J7/J9 (`cssom-gate.js` Z. 123/126, `csp-visual-baseline.js` Z. 177/180 — eigenverifiziert), denn `firefox.launch(`/`webkit.launch(` enthalten `.launch(`. Schritt 3.2 sagt gleichzeitig „Firefox/WebKit-Zweige unverändert chromium-arg-frei", d. h. diese Direktaufrufe bleiben bestehen.

**Korrektur:** Das verbindliche Muster auf das Literal `chromium.launch` festlegen (das erfasst nebenbei auch `chromium.launchPersistentContext`, da Teilstring) und die Klammer-Alternative streichen oder als dokumentierten Residualbereich benennen (Alias-Umgehung wie `const bt = playwright.chromium; bt.launch(...)` ist akzeptabel, solange der Mutationsnachweis die Primärform abdeckt — analog zur vorbildlichen Residualbereichs-Dokumentation in `RazorRootAbsolutePathTests`).

## Kleinere Anmerkungen (nicht blockierend)

- Schritt 1.1 nennt als „korrekten Namespace" `FinanceManager.Tests.Architecture` mit `RazorRootAbsolutePathTests.cs` als Muster-Vorbild — das Vorbild selbst liegt zwar physisch in `FinanceManager.Tests/Architecture/`, deklariert aber den Namespace `FinanceManager.Tests.Web` (Datei Z. 3, eigenverifiziert). Die Abweichung ist unerheblich, die Behauptung im Plan ist aber ungenau; bei der Implementierung einfach den Ordner- Namespace konsistent wählen.
- Die Selbst-Whitelist der Guard-Testdatei `browser-launch.test.mjs` (Schritt 1.2) ist zulässig und transparent begründet (Dummy-Daten/Muster im Testcode). Optional ließe sie sich vermeiden, wenn der Test das Muster zur Laufzeit zusammensetzt — keine Pflicht.
- Schritt 2.2: Die E2E-csproj setzt `CS1591` in `WarningsAsErrors` (eigenverifiziert) — neue öffentliche/interne Typen benötigen XML-Dokumentation; reine Implementierungshürde, kein Planungsproblem.
- Die CI-Ergänzung berührt die kommentierte Job-Architektur (`ci-target-schema.md`-Verweise in den Workflows) nicht strukturell — ein zusätzlicher Run-Schritt im bestehenden Job ist mit dem hybriden Jobmodell vereinbar; kein Widerspruch festgestellt.

## Bewertung je Prüffrage

| Prüffrage | Ergebnis |
|---|---|
| L1–L4 implementierbar und widerspruchsfrei gelöst? | L1, L3, L4: ja (eigenverifiziert). L2: Konzept ja, aber neue inhärente Widersprüchlichkeit N1 im Zusammenspiel von Regel A und Helfer-Name |
| Jedes Akzeptanzkriterium nachvollziehbar abgedeckt? | AK1/AK2/AK4/AK5: ja. AK3: ja für C# über `dotnet test` und für JS über den neuen CI-Schritt — **sobald** N1/N2 korrigiert sind; aktuell kann der C#-Guard per Spezifikation nie grün werden |
| Akzeptanzszenarien vollständig (Happy Path, Channel-Fallback, Nicht-Chromium, CI, Windows-Nachweis)? | Ja — AS1–AS5 vollständig; Fallback in beiden Technologien explizit im zentralen Helfer; Nicht-Chromium engine-selektiv; CI-Ausführung jetzt konkret verortet und verifiziert; Windows-Nachweis read-only mit positivem Kalibrator |
| Fehlerbericht-Prozess (erst reproduzierende/fehlschlagende Tests, dann Fix)? | Ja — Schritt 1 (rot, dokumentierte Reproduktion) vor Schritt 2/3 (Fix) vor Schritt 4/5 (Verifikation/Nachweis); Mutationsprobe in AS3 übererfüllt die Anforderung |
| Scan-Guards konkret implementierbar, ohne Datenfluss-Annahmen, ohne unzulässige Selbst-Whitelist? | **Nein, noch nicht** — N1 (Literal-Teilstring-Widerspruch), N2 (fehlende `node_modules`-Exklusion), N3 (Mehrdeutigkeit `.launch(` vs. `chromium.launch` gegenüber Firefox/WebKit-Zweigen). Selbst-Whitelist der JS-Guard-Datei ist zulässig und begründet |
| Dateipfade, Projektverweise, Workflow-Eingriffe korrekt und regelkonform? | Ja, alle stichprobenartig eigenverifiziert: csproj-Referenzen, xunit/Test-Sdk im E2E-Projekt, Node-Setup/`npm ci` in beiden Ziel-Workflows, Jobnamen `build & test`, Runner-Plattform `windows-latest` (pwsh verfügbar), Ablageorte `scripts/screenshots/lib/` (existiert mit `app-harness.js`) und `FinanceManager.Tests/Architecture/` regelkonform |
| Neue Risiken/Widersprüche durch CI-Einbeziehung? | Keine strukturellen: kein Eingriff in Job-Modell, keine Konflikte mit `workflow-security.test.mjs` (prüft nur `uses:`-Pinning), Plattformtauglichkeit der vier Bestandstests gegeben. Einzig verbleibendes Restrisiko: die Bestandstests liefen bislang nie in CI — erstmalige CI-Ausführung kann latente Umgebungsprobleme aufdecken; das ist jedoch ein Erstbefund, kein Planungsfehler, und wird durch den Fail-fast-Charakter des neuen Schritts sofort sichtbar |

## Ergebnis

Der Plan ist in dieser Runde substanziell besser und in allen verifikationspflichtigen Tatsachen korrekt. Die verbleibenden Lücken sind klein, aber konkret und nachweisbar: **N1 ist ein harter interner Widerspruch, der den zentralen Regressionsschutz (AK3, C#) per Zeichenkettenlogik unerfüllbar macht**, und N2/N3 betreffen dieselbe Implementierbarkeitsfrage auf der JS-Seite. Da die Prüffrage „Scan-Guards konkret implementierbar" eindeutig mit nein zu beantworten ist, lautet der Status **Plan lückenhaft**. Alle drei Korrekturen sind präzise umsetzbar (Methodenbenennung bzw. Scan-Regex festlegen; `node_modules`-/`bin`/`obj`-Exklusion ergänzen; Scan-Muster auf das Literal `chromium.launch` festlegen) und erfordern keine inhaltliche Neuausrichtung des Plans.
