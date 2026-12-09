# Plan-Check: `style-src 'unsafe-inline'` vollständig entfernen (Issue #672)

**Status: Plan lückenhaft**

Geprüft: überarbeiteter `plan.md` gegen `requirement.md`, `inventory.md`, alle Detaildokumente unter `inventory/`, die Befunde aus `plan-check.1.md` sowie den tatsächlichen Repository-Stand auf Commit `9bd4a1f8` (`FinanceManager.Web`, Guard, LoadingBar-Paket, Playwright-/Screenshot-Infrastruktur).

---

## 1. Ergebnis zur ersten Prüfung

Die acht Hauptbefunde aus `plan-check.1.md` sind erkennbar aufgegriffen worden; die meisten sind vollständig adressiert:

| Befund aus `plan-check.1.md` | Bewertung im überarbeiteten Plan |
|---|---|
| `LoadingBarService`, DI und Aufrufstellen fehlen | **Weitgehend adressiert.** Abschnitt 8.1–8.6 und Paket 8 erfassen Komponente, Options, DI, Service-API (`StartAsync`, `StopAsync`, beide `RunAsync`-Überladungen), `MainLayout`, `Ribbon`, `ListPage`, `BudgetReport` und direkte JS-Stop-Aufrufe. Die decompilierte Paket-Service-API bestätigt die im Plan genannten vier öffentlichen Methoden. Restdetails siehe unten Befund 4. |
| Falsche Charakterisierung als Fortschrittsbalken | **Adressiert.** Der Plan beschreibt nun korrekt die indeterminierte Sweep-Animation mit `is-visible`, `is-running`, Reflow-Restart und ohne `--fm-progress-percent` (`plan.md:421-428`, `496-503`). |
| Unvollständiger LoadingBar-Verhaltenskontrakt | **Weitgehend adressiert.** Zufallsfarbe aus `data-loading-colors`, `crypto.getRandomValues`, Sequenzzähler, Klick-/Submit-/Validation-Tracking, `pageshow`, Mobile-Top und Tests sind enthalten. |
| Visuelle Baselines falsch sequenziert | **Adressiert.** Paket 0 erzeugt Baselines zwingend vor produktiver Migration (`plan.md:267-315`, `541-567`). |
| `[style]`-Live-DOM-Assertion widerspricht CSSOM | **Adressiert.** Der Plan trennt statischen Quelltest, Response-HTML, Live-DOM-Whitelist und bUnit ausdrücklich (`plan.md:55-109`). |
| Prerender-/Timingverhalten nicht betrachtet | **Adressiert.** SVG-Präferenz, interaktiver Bridge-Zeitpunkt, neutrale Defaults, No-JS-Grenze, Enhanced Navigation, Idempotenz, Circuit-/Reconnect-Hinweise und E2E-Wartebedingungen sind in `plan.md:234-245` beschrieben. |
| Drei-Engine-CSSOM-Annahme ohne Gate | **Adressiert.** Ein verbindliches Go/No-Go-Gate in Chromium/Edge, Firefox und WebKit ist vor Massenmigration vorgesehen (`plan.md:247-263`). |
| E2E-Lücken Logout/Ribbon/Download/Setup-Import | **Adressiert.** Der Mindestumfang enthält jetzt Login/Logout, Ribbon-Aktionen, Upload, Download, Clipboard, Setup/Import, Bericht/Chart, MCP, Attachments und LoadingBar (`plan.md:891-909`). |
| Guard-Heuristik für `.cs` unsicher | **Adressiert.** Explizite OpenXML-Zeilen-Hashes, Positive-Control `SavingsPlansListViewModel` und Negative-Controls ersetzen die Heuristik (`plan.md:319-350`). |
| Pfad-/Dokumentations-/Paletten-/Width-Token-Kleinpunkte | **Adressiert.** Der Pfad `FinanceManager.Web/Services/SecurityHeadersPolicy.cs` ist korrekt, konkrete Dokumentationsdateien sind benannt, der Paletten-Obergrenzentest ist Paket 1 zugeordnet und das Width-/Overlay-Aufruferinventar ist verbindlicher Bestandteil von Paket 0. |

Damit ist die Überarbeitung deutlich vollständiger als der erste Entwurf. Sie ist aber noch nicht vollständig umsetzungs- und nachweissicher.

---

## 2. Verbleibende beziehungsweise neue Lücken

### 2.1 Schwer: Blazor-Reconnect-UI erzeugt unter `net10.0` weiterhin ein dynamisches `<style>`-Element

Der Plan behandelt Circuit/Reconnect nur im Zusammenhang der eigenen CSSOM-Bridge (`plan.md:243-244`). Er übersieht die **frameworkseitige Reconnect-Anzeige** von Blazor Server.

Fakten:

- Die App targetet `net10.0` (`FinanceManager.Web/FinanceManager.Web.csproj:6`).
- `App.razor` lädt `_framework/blazor.web.js` (`FinanceManager.Web/Components/App.razor:84-89`).
- Im Produktivmarkup existiert kein eigenes Element mit `id="components-reconnect-modal"`; ein Repo-weiter Scan findet keinen entsprechenden `ReconnectModal`/Custom-UI-Ersatz.
- Die .NET-10-Implementierung `DefaultReconnectDisplay` erzeugt beim Verbindungsverlust ein Shadow-DOM mit `document.createElement('style')` und `style.innerHTML = DefaultReconnectDisplay.Css`; zusätzlich schreibt sie direkt `element.style.display`. Genau dieses Standardverhalten war für Microsoft der Grund, in .NET 10 eine CSP-kompatible `ReconnectModal`-Template-Komponente einzuführen (siehe dotnet/aspnetcore PR #60376 sowie `src/Components/Web.JS/src/Platform/Circuits/DefaultReconnectDisplay.ts` und `UserSpecifiedDisplay.ts` im `release/10.0`-Branch).

Konsequenz: Nach Entfernen von `style-src 'unsafe-inline'` ist der erste Circuit-Verbindungsverlust ein produktiver Pfad mit unerwarteter CSP-Verletzung und potenziell ungestylter/defekter Reconnect-UI. Die normale interaktive Surface erfüllt dann die Anforderung „ohne UI- oder Funktionsregressionen“ nicht. Der kontrollierte Negativtest und die normalen Navigations-E2Es decken das nicht ab, solange kein Circuit-Disconnect erzeugt wird.

**Korrektur:**

1. Vor Paket 10 eine eigene, serverseitig gerenderte Reconnect-UI mit `id="components-reconnect-modal"` einplanen, analog der .NET-10-Template-Lösung. Sie muss alle relevanten Zustandsklassen berücksichtigen (`components-reconnect-show`, `-hide`, `-retrying`, `-failed`, `-paused`, `-resume-failed`, `-rejected`) und ihre Gestaltung vollständig aus externer CSS-Datei beziehen.
2. Retry/Resume/Reload-Verhalten und das `components-reconnect-state-changed`-Ereignis festlegen; die UX soll dem bisherigen Framework-Dialog entsprechen oder bewusst als bereinigte Abweichung dokumentiert werden.
3. Einen Reconnect-/Disconnect-Nachweis unter finaler CSP vorsehen: mindestens automatisierter Nachweis in einer Engine plus dokumentierter engineübergreifender manueller Nachweis oder eine realisierbare browserübergreifende Automatisierung. Es muss nachgewiesen werden, dass kein dynamisches `<style>` des Frameworks entsteht und keine `style-src`-Verletzung in der Konsole erscheint.
4. Die Risiko-Tabelle und Definition of Done um „Framework-Reconnect-UI“ ergänzen. Die bisherige Aussage in `inventory/build-test-abhaengigkeiten.md`, frameworkinterne Inline-Styles seien nicht beobachtet worden, gilt nur für das Initialdokument und ist für den Disconnect-Pfad nicht ausreichend.

### 2.2 Mittel: Visuelle Baselines sind weder eindeutig enginebezogen noch für die LoadingBar deterministisch

Paket 0 verlangt Screenshots und Messungen „für alle definierten Routen und Viewports“ (`plan.md:273-279`), benennt aber die Browser-Engine nicht als Baseline-Dimension. Paket 9 verlangt später eine Nachmessung „in allen verfügbaren Engines“ (`plan.md:824`). Ohne enginebezogene Vorher-Baselines ist ein belastbarer Vorher/Nachher-Vergleich in Firefox/WebKit nicht möglich; ein Vergleich gegen Chromium-Baselines würde browserbedingte Renderingunterschiede als Regressionen ausweisen.

Zusätzlich ist die sichtbare LoadingBar-Baseline nicht reproduzierbar deterministisch: Die Farbe wird pro Start zufällig aus sieben Farben gewählt (`financeManager.js:30-39`, Plan `plan.md:427`, `501-502`). Die vorgesehene kontrollierte Baseline per `financeManager.loadingBar.start()` (`plan.md:294`) erzeugt deshalb bei Vorher- und Nachher-Lauf regelmäßig verschiedene Farben. Ein Screenshot-Vergleich würde falsch positiv anschlagen.

**Korrektur:**

- Baseline-Manifest explizit um `engine` erweitern und Baselines in allen drei Engines oder eine bewusst andere, dokumentierte Vergleichsarchitektur festlegen.
- Für die LoadingBar einen deterministischen Modus definieren: kontrollierter `crypto.getRandomValues`-Stub im Baseline-/Nachmessskript, eine einfarbige Testpalette oder Maskierung/Farbtoleranz plus geometrische Assertions. Die Wahl muss im Plan stehen, nicht erst bei Implementierung.

### 2.3 Mittel: Guard-Scope für produktive JavaScript-Dateien bleibt trotz JS-Verboten unklar

Der Plan verbietet clientseitig erzeugte Style-Artefakte und gefährliche JS-Operationen (`plan.md:61-72`) und nennt Produktiv-JavaScript ausdrücklich im Scope (`plan.md:119`). Abschnitt 7.1 sagt aber nur, dass `.razor` und `.cs` „grundsätzlich im Scan“ bleiben (`plan.md:327`); es wird nicht festgelegt, dass `FinanceManager.Web/wwwroot/js/**/*.js` in den neuen Guard für `setAttribute('style')`, `cssText`, dynamische `<style>`-Elemente, `insertRule` und direkte `element.style.*`-Nutzung einbezogen wird. Der heutige Guard scannt tatsächlich nur Razor für `<style>` (`FinanceManager.Tests/Web/Security/CspInlineArtifactGuardTests.cs:49`) und `.razor`/`.cs` für den Ratchet (`CspInlineArtifactGuardTests.cs:95`). Die Formulierung „soweit statisch zuverlässig möglich“ in Paket 1 (`plan.md:582`) ist kein verbindlicher Schutz.

**Korrektur:**

- Explizit festlegen, welche produktiven `wwwroot/js`-Dateien der statische Guard scannt.
- Positive-/Negative-Controls für `element.style.display`, `style.setProperty`, `cssText`, `setAttribute('style')`, `document.createElement('style')` und `insertRule` definieren.
- Erlaubte Ausnahmen exakt benennen: zentrale `fm-css-vars.js`, finaler LoadingBar-Farbsetter und gegebenenfalls weitere begründete Einzelfälle. Ohne diese Präzisierung kann ein Rückfall in produktivem JS unentdeckt bleiben.

### 2.4 Mittel: „Bewusst zugelassener Sonderfall“ bei Download/Clipboard widerspricht der sonst strengen Live-DOM-Whitelist

Die Migrationsmatrix lässt für Download-/Clipboard-Helfer offen, dass direkte `display`/`position`/`left`-Zuweisungen „als bewusst zugelassener Sonderfall verbleiben“ (`plan.md:155`). Gleichzeitig darf nach Abschnitt 2.3 ein Live-DOM-`[style]` nur erlaubte `--fm-*`- oder LoadingBar-Custom-Properties enthalten; Standard-Eigenschaften wie `display`, `position` und `left` sind ausdrücklich Fehler (`plan.md:101-105`). Ein schnell entfernter temporärer Anchor oder Textarea kann dieser Assertion zwar zufällig entgehen, das ist aber kein sauberer Vertrag. Zudem bleibt unklar, wer den Sonderfall genehmigt, wo er registriert wird und warum er überhaupt nötig ist.

**Korrektur:**

- Für die drei bekannten Zugriffe eine konkrete Entscheidung treffen statt „soweit“: Download-Link auf `hidden`/Klasse umstellen; Clipboard-Textarea auf eine externe Offscreen-Klasse umstellen. Ein verbleibender Sonderfall sollte nur nach expliziter technischer Begründung mit Registry-Eintrag und angepasster Live-DOM-Assertion zulässig sein.

### 2.5 Niedrig bis mittel: Die LoadingBar ist konzeptionell vollständig ersetzbar, aber der CSS-/API-Vertrag ist noch nicht wörtlich vollständig

Die lokale Ersetzung kann das externe Paket grundsätzlich vollständig ablösen: Service-API, DI, Aufrufstellen, indeterminierte Animation und JS-Verhalten sind erfasst. Dennoch fehlen für die Zusage „vollständiger Vertrag“ einige konkrete Eigenschaften aus der Paket-CSS-Isolation:

- initialer Farb-Default `currentColor` beziehungsweise dessen Umbenennung,
- `left: 0`, `overflow: hidden`, initiales `opacity: 0` und `transform: translateZ(0)` auf dem Root,
- exakte Pseudo-Element-Positionierung des Sweeps (`top: 0`, `bottom: 0`).

Der Plan nennt zwar volle Breite, fixed, pointer-events, Höhe, Top, z-index sowie Gradient/Glow/Timing (`plan.md:486-503`), aber nicht die komplette Baseline des decompilierten Paket-Styles. Außerdem bleibt unklar, ob Komponentenparameter weiterhin Optionswerte wie im Paket überschreiben dürfen oder ob nur Options/DI unterstützt wird. Für die aktuelle App mit `<LoadingBar />` ist das funktional unerheblich; für die Aussage „vollständig ersetzt“ sollte die Kompatibilitätsgrenze jedoch ausdrücklich sein.

**Korrektur:** Den Paket-CSS-Vertrag vollständig in den Plan übernehmen und festlegen, ob die alte Parameter-Override-Semantik erhalten bleibt oder bewusst auf die produktiv genutzte zentrale Konfiguration eingeschränkt wird.

### 2.6 Niedrig bis mittel: Review-/Umsetzungsgröße großer Pakete ist weiterhin optimistisch

Die Paketstruktur ist fachlich sinnvoll, aber Paket 5 umfasst allein 317 Roh Treffer in acht MCP-Dateien, Paket 7 weitere 156 in 22 Dateien. Die Aussage „jedes Paket ist reviewbar“ (`plan.md:537-539`) ist ohne weitere Unterteilung oder Commit-Strategie für diese Pakete nicht realistisch belegt. Das ist kein fachlicher Widerspruch, aber ein Umsetzungsrisiko innerhalb eines einzelnen großen Branches/PRs.

**Korrektur:** Große Pakete in datei- oder panelweise Unterpakete/Commits zerlegen (z. B. MCP Security Overview, Rights Editor, Approvals, Extras, Wizard jeweils separat) und festlegen, dass jedes Unterpaket Baseline, Tests und visuellen Vergleich für seinen Bereich abschließt. Eine grobe Reihenfolge nach Risiko/Abhängigkeit erhöht die Umsetzbarkeit.

---

## 3. Bewertung der zentralen Prüffragen

### LoadingBar-Service-Kompatibilität

Der lokale Ersatz kann das Paket **grundsätzlich vollständig ablösen**, ohne das beobachtete App-Verhalten oder die Tests zwingend zu brechen: Die Service-API ist klein und im Plan korrekt erfasst; alle produktiven Aufrufstellen sind identifiziert; das JS-Verhalten ist weitgehend vollständig beschrieben; das Paket ist nur als kompiliertes `.nupkg` vorhanden und wird nicht anderweitig benötigt. Voraussetzung ist die Präzisierung des CSS-/Konfigurationsvertrags nach Befund 2.5 sowie die vollständige Bereinigung von Namespace, Paketreferenz und statischen Web-Assets.

### Sequenz visueller Baselines

Die Sequenz ist jetzt korrekt: Paket 0 vor jeder produktiven Migration. Die Engine-Dimension und LoadingBar-Zufallsfarbe müssen jedoch nach Befund 2.2 präzisiert werden, damit die Baseline tatsächlich vergleichbar ist.

### Response-HTML vs. Live-DOM bei CSSOM

Die Unterscheidung ist fachlich sauber und mit der Anforderung vereinbar. Die Anforderung erlaubt in §7.4 ausdrücklich browserübergreifend verifizierte CSSOM-Nutzung ohne blockiertes Inline-Style-Attribut. Der Plan begrenzt das Akzeptanzkriterium nachvollziehbar auf serverseitig oder als Markup produktiv gerenderte Artefakte und verbietet zusätzlich HTML-String-/Markup-Injektion. Die Live-DOM-Materialisierung einzelner validierter Custom Properties ist daher keine Umgehung im Sinne des Issues, solange die Whitelist eng bleibt und der Go/No-Go-Nachweis erbracht wird.

### CSSOM-Gate, Prerendering, Enhanced Navigation, Circuit/Reconnect

CSSOM-Gate, Prerendering und Enhanced Navigation sind ausreichend geplant. Circuit/Reconnect ist **nicht** ausreichend geplant, weil nur die eigene Bridge betrachtet wird, nicht aber die frameworkseitige Standard-Reconnect-UI (Befund 2.1).

### Datei-/Baseline-Arithmetik

Die Arithmetik ist vollständig und konsistent nachvollziehbar:

- Paket 2: 72
- Paket 3: 47
- Paket 4: 145
- Paket 5: 317
- Paket 6: 97
- Paket 7: 156
- Summe: 834 rohe Baseline-Treffer in den 66 browserrelevanten Baseline-Dateien
- plus 4 OpenXML-Treffer in `BudgetReportExportService.cs` = 838 rohe Baseline-Treffer in 67 Dateien

Der scheinbare Unterschied zu 833 semantischen serverseitigen Kandidaten ist erklärbar: Die Paketwerte sind bewusst Rohwerte je Datei; `MainLayout.razor` enthält einen zusätzlichen Kommentar-Fehltreffer, dessen Normalisierung der Plan explizit vorsieht. Hier liegt kein neuer Rechenfehler vor.

### Guard-Strategie

Die `.cs`-Strategie mit exakten OpenXML-Zeilen-Hashes, Positive-Control `SavingsPlansListViewModel` und Negative-Controls ist belastbar und deutlich besser als die ursprüngliche Heuristik. Der produktive JavaScript-Scope des neuen Guards ist dagegen nicht verbindlich definiert (Befund 2.3).

### E2E-/Browsermatrix-/Screenshot-Nachweis

Der funktionale E2E-Mindestumfang ist nun vollständig gegenüber der Anforderung, inklusive Logout, Ribbon, Download, Clipboard und Setup/Import. Die Drei-Engine-Infrastruktur existiert bereits. Unvollständig bleiben der Reconnect-Nachweis, die enginebezogene visuelle Baseline und die Deterministik des LoadingBar-Screenshotvergleichs.

### Realistische Umsetzbarkeit innerhalb des Branches

Die Migration ist grundsätzlich in einem Branch sequenziell umsetzbar, weil Paket 0 die Messlatte und Entscheidungsgates vorschaltet und die Policy erst zuletzt geändert wird. Wegen der sehr großen Pakete 5 und 7 sowie des bislang fehlenden Reconnect-Workstreams ist der aktuelle Plan aber noch nicht realistisch vollständig. Er benötigt Unterpakete/Commit-Strategie und die zusätzliche Reconnect-UI als eigenen verbindlichen Arbeitspunkt.

---

## 4. Konkrete Korrekturübersicht

| # | Priorität | Erforderliche Korrektur |
|---:|---|---|
| 1 | schwer | CSP-kompatible eigene `components-reconnect-modal`-UI einschließlich externer Zustands-CSS, Retry/Resume-Verhalten und Disconnect-Nachweis unter finaler CSP ergänzen. |
| 2 | mittel | Visuelle Baselines eindeutig pro Engine dimensionieren oder eine explizit begründete alternative Vergleichsarchitektur festlegen. |
| 3 | mittel | LoadingBar-Screenshots deterministisch machen oder Farbdifferenzen durch definierte Maskierung/Toleranz plus Geometrie-Assertions neutralisieren. |
| 4 | mittel | Guard-Scope für produktive `wwwroot/js`-Dateien exakt definieren; Positive-/Negative-Controls und erlaubte Ausnahmen für CSSOM benennen. |
| 5 | mittel | Download-/Clipboard-„Sonderfall“ konkret entscheiden; vorzugsweise vollständig auf `hidden`/externe Klassen migrieren oder exakt registriert in die Live-DOM-Whitelist aufnehmen. |
| 6 | niedrig bis mittel | LoadingBar-CSS vollständig übernehmen (`currentColor`-Default, `left`, `overflow`, initiales `opacity`, `translateZ`, Pseudo-Element) und Parameter-/Options-Kompatibilität explizit festlegen. |
| 7 | niedrig bis mittel | MCP- und Restpakete in kleinere reviewbare Unterpakete/Commits zerlegen und deren jeweilige Abschlusskriterien festlegen. |

Erst nach Ergänzung insbesondere der Reconnect-UI/des Reconnect-Nachweises sowie der Guard- und Baseline-Präzisierungen ist der Plan als vollständig umsetzbar zu betrachten.
