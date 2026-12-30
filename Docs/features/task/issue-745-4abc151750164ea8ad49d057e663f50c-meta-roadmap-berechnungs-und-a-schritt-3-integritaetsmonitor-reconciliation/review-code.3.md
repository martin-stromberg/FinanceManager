# Code-Review (finale Nachprüfung nach den Abnahme-Korrekturen)

Unabhängige erneute technische Prüfung des uncommitteten Arbeitsstands des Branches. Dieses Review ersetzt die frühere Kopie dieser Datei; die älteren Durchgänge bleiben als `review-code.1.md` (vier Befunde) und `review-code.2.md` (grünes Review vor den Abnahmekorrekturen) archiviert. Schwerpunkt dieser Prüfung sind die seit `review-code.2.md` geänderten Abnahme-/UI-/Harness-Stellen: Portreservierung in `PlaywrightWebAppFixture`, Browser-Engine-Konfiguration (`PlaywrightTestOptions`, `BrowserLaunchHelper`, `PlaywrightBrowserSession`, `BlazorServerSyncPlaywrightTests`), Lastmessungs-/Engine-Artefakte (`AccountIntegrityLoadMeasurementTests`), Visual Evidence (`ReconciliationVisualEvidence`, `AccountReconciliationVisualEvidenceTests`, Visual-Fixtures), das Attachments-Load-Gate/ID-Dedupe (`AttachmentsPanel.razor`), der CSS-Umbruch (`app.GenericPages.css`), der Testtext `differs` und die Dark-only-Nachweise. Es wurden keine Produkt- oder Testdateien geändert; die Prüfung war lesend, ergänzt um eigene fokussierte Testläufe und eine Sichtstichprobe der erzeugten Nachweisartefakte.

## Ergebnis

**Status:** Keine Befunde

Die seit `review-code.2.md` vorgenommenen Abnahme-Korrekturen sind technisch sauber umgesetzt und durch eigene reale Testläufe dieser Sitzung belegt (alle grün, siehe Abschnitt „Tests"). Die vier Altbefunde aus `review-code.1.md` bleiben geschlossen; die Korrekturiteration hat an diesen Stellen nichts verändert. Es wurden keine neuen technisch begründeten, reproduzierbaren Befunde gefunden.

## Bewertung der aktuellen Änderungen seit review-code.2.md

### 1. Portreservierung (`PlaywrightWebAppFixture.cs`) — korrekt

- **Ressourcenlebensdauer:** `PortPairReservation` hält beide `TcpListener` (Primär- und Nachfolgeport) von der Reservierung in `InitializeAsync` bis unmittelbar vor dem `Process.Start` offen (`PlaywrightWebAppFixture.cs:240-243`) und wird in `DisposeAsync` (Zeilen 279-280) sowie bei jeder Wiederholung erneut ausgegeben/freigegeben. Kein Leckpfad: auch bei reprobe wird die alte Reservierung vor der neuen freigegeben; die Listener sind prozesslokale Sockets, die spätestens mit dem Testhost enden.
- **Racefreiheit beim Initialstart:** Das frühere probe-close-use-later-Fenster ist geschlossen. Das verbleibende Millisekunden-Fenster zwischen Reservierungsfreigabe und Kestrel-Bind ist dokumentiert und durch bis zu sechs Bind-Versuche mit zeitlich gestaffeltem Backoff plus frischer Re-Reservierung (`allowPortReprobe` beim Initialstart, Zeilen 249-268) absorbiert. Die Re-Probe aktualisiert `_port`, `_httpPort`, `_directBaseUrl` und `_baseUrl` konsistent; `GetDirectBaseUrl` ist virtuell und wird je Versuch neu aufgerufen, sodass auch die Reverse-Proxy-Subklassen korrekte Werte sehen. Der Forwarder der Reverse-Proxy-Fixtures wird erst nach der Basisinitialisierung gegen die finale Adresse erzeugt (`ReverseProxyWebAppFixture.cs:76-83`), Neustarts behalten den stabilen Port definitionsgemäß bei.
- **Bind-Fehlererkennung:** Die Retry-Bedingung prüft den Teilstring `address already in use` im Serverlog. Verifiziert gegen die installierte Laufzeit (`Microsoft.AspNetCore.Server.Kestrel.Core.dll` 11.0.1): Kestrel protokolliert wörtlich `Failed to bind to address {endpoint}: address already in use.` — die Erkennung greift real, nicht nur im Quelltext der älteren Version.
- **Neustarts:** `StopServerAsync`/`RestartServerAsync` erzwingen die korrekte Reihenfolge (InvalidOperationException bei laufendem Server), die Restart-Umgebungen kumulieren in Reihenfolge nach dem Constructor-Environment, WAL-Begleitdateien bleiben bis zur finalen Entsorgung erhalten. Der `_serverStopRequested`-Guard verhindert, dass die Readiness-Probe einen absichtlich gestoppten Server als Frühexit missdeutet. Indirekt real belegt: `AccountIntegrityNotificationTests` (mehrere Neustarts auf demselben Port) und die Visual-Fixtures (kontrollierte Stop/Start-Zyklen) liefen in dieser Sitzung grün.
- **Verbleibende Restlücke (Beobachtung, kein Befund):** Während der gestoppten Phase eines Neustarts wird das Portpaar nicht erneut aktiv gehalten. Eine parallel initialisierende Fixture könnte theoretisch genau diesen ephemeralen Port zugewiesen bekommen; da sie ihn für ihre Serverlebensdauer hält, würden die fünf Bind-Retries des Neustarts nicht helfen. Das Zeitfenster ist klein (Stop→Start meist wenige Sekunden), der ephemerale Portraum groß, und Fixture-Initialisierungen konzentrieren sich auf den Suite-Beginn, während Neustart-Tests später laufen. Eine aktive Re-Reservierung desselben Portpaars während der Stop-Phase wäre eine mögliche zusätzliche Härtung, ist aber keine nachweislich ausgelöste Fehlerquelle.

### 2. Browser-Engine-Konfiguration — korrekt, keine irreführenden Nachweise

- **Default-Verhalten:** Ohne `PLAYWRIGHT_BROWSER_ENGINE` bleibt Chromium der Default (`PlaywrightTestOptions.cs:34-37`) — das bisherige Verhalten ist unverändert. Ungültige Werte schlagen beim Parsen sofort fehl statt stillschweigend die falsche Engine zu testen (Zeilen 44-45).
- **Fehlklassifikation ausgeschlossen:** Der msedge-Channel wird nur für Chromium gesetzt (`BrowserLaunchHelper.cs:68-77`); Firefox/WebKit erhalten bewusst keine chromium-internen Args. Explizit enginegebundene Tests (CSP-Verbund `CspHardeningPlaywrightTests`, Cross-Engine-`InlineData`, `ReconnectModalPlaywrightTests`) übergeben die Engine weiterhin selbst — ihre Klassifikation ist vom Schalter unberührt, wie in `continue.md` behauptet und im Code verifiziert.
- **Nachweis-Attribution:** `PlaywrightBrowserSession.Engine` wird am einzigen Konstruktionsort (`PlaywrightWebAppFixture.cs:407-411`) explizit durchgereicht; die Visual Evidence schreibt die tatsächliche Engine je Capture in `evidence-manifest.txt`, das Lastmessungs-Artefakt trägt `BrowserEngine`, und der Baseline-Vergleich lehnt engine-abweichende Artefakte mit klarer Fehlermeldung ab (`AccountIntegrityLoadMeasurementTests.cs:174-183`). Ein Firefox-Fallback-Artefakt kann damit nicht als Chromium-Messung missverstanden werden.
- **Beobachtung (kein Befund):** Der optionale Konstruktorparameter `engine = Chromium` in `PlaywrightBrowserSession` ist ein potenzieller künftiger Fehlattributionspunkt, falls ein neuer Aufrufstellen-Inhaber das Argument vergisst. Derzeit existiert genau eine Aufrufstelle, die den Wert korrekt übergibt; eine Kapselung ist damit nicht erforderlich.

### 3. Lastmessung/Engine-Artefakte — korrekt

- Engine-Konsistenzregel, same-artifact-Invarianz (aktiver Monitor vs. deaktivierter Monitor, 20 %/50 ms), Write-Latency-Probe mit absolutem 500-ms-Budget und Neustart-Median-Grenze sind nachvollziehbar implementiert. Die Messung bleibt ohne `FM_E2E_PERFORMANCE=1` inert und erzeugt nicht einmal eine Fixture — die normale Suite ist unberührt.
- **Beobachtung (kein Befund):** Schließt die Reconciliation theoretisch vor der ersten Probe-Iteration ab, scheitert die Messung an `Assert.NotEmpty(writeProbe.SamplesMs)`. Bei 40 Konten mit je vollem Scan/Korrektur/Verifikation-Pfad ist das praktisch ausgeschlossen; es ist ein opt-in-Messlauf, keine Suite-Blockade.

### 4. Visual Evidence — korrekt und wahrheitsgemäß

- Die Matrix ist `desktop-dark`/`mobile-dark` mit `ColorScheme.Dark` — keine Light-Scheinpaare mehr. `AssertDarkProductThemeAsync` prüft vor jedem Screenshot real: dark-mode-Klasse am Body, `prefers-color-scheme: dark` aktiv/light inaktiv, dunkles `color-scheme`, dunkle Hintergrund-Luminanz (< 0,2) und helle Schrift-Luminanz (> 0,5). Die Geometrie-/Kontrast-/Überlauf-Assertions sind engineunabhängig (BoundingBoxes, Computed Styles mit Alpha-Kompositing der Hintergrundkette).
- Die Ausgabe geht in ein lauffrisches Verzeichnis `acceptance-shots/reconciliation/dark-only/<runId>/`; veraltete byteidentische Pseudo-Paare im Überordner sind eindeutig als solche erkennbar. Das Manifest dieser Sitzung (Lauf `20261229T191324Z-…`): `browserEngines=Chromium`, `productTheme=dark-only`, `captureCount=12`, je Capture Zeitstempel und Engine — stichprobenartig verifiziert.
- Sichtstichprobe dieser Sitzung (`reconciliation-period-details-desktop-dark.png`): dunkle Darstellung, Evidence-Zeile mit Warning-Tint bei voller Opazität, der Rohwert `unreadable (stored value: not-a-number)` ist vollständig umgebrochen und lesbar, kein horizontaler Überlauf. Die CSS-Korrektur wirkt wie beabsichtigt.
- Konsistenz mit `plan.md`: Zeile 898 verlangt revisionssicher genau diese Dark-only-Matrix; Zeile 900 dokumentiert die Anwenderentscheidung vom 2026-12-29. Umsetzung und Plan stimmen überein.

### 5. Attachments-Load-Gate/ID-Dedupe (`AttachmentsPanel.razor`) — korrekt

- **Concurrency:** `_loadGate` (SemaphoreSlim 1/1) serialisiert Reset- und Scroll-Loads vollständig; `skip = _items.Count` wird innerhalb des Gates berechnet, die doppelte Anhängung derselben Serverseite ist damit strukturell ausgeschlossen. Die ID-Dedupe (`Zeilen 274-280`) absorbiert zusätzlich Restüberlappungen. Release erfolgt im `finally` auch im Ausnahmefall — kein Deadlock; `_loadingMore` verhindert Scroll-Reentrancy bereits vor dem Gate. Blazor-JSInvokable-Aufrufe werden ohnehin auf dem Synchronisationskontext serialisiert.
- **Endlosschutz:** Der IntersectionObserver feuert nur bei Überschneidungsänderungen (`attachments.js`, `rootMargin 150px`); ohne neue Einträge ändert sich das Layout nicht, kein Refeuer — eine Endlosschleife ist strukturell nicht möglich. Serverseitig begrenzt `HasMore` die Folgeladevorgänge.
- **UX-/Datenverhalten:** Das ursprüngliche Doppelzeilen-Problem (Strict-Mode-Verletzung des CSP-Tests) war eine echte UI-Race und ist im Produktcode statt im Test korrigiert — richtige Zuordnung. Der Bestandsschutz durch `catch`-Blöcke und die Vollaktualisierung nach Upload/Löschen/Editieren sind unverändert.
- **Beobachtung (kein Befund):** Bei gleichzeitigen fremden Uploads während des Scrollens kann die skip-basierte Blätterung theoretisch einzelne Einträge überspringen oder ohne Fortschritt stehen bleiben, bis ein Reset erfolgt — ein der Skip-Paging-Grundform immanenter Kompromiss, kein Regressionsbefund dieser Änderung.

### 6. CSS-Umbruch (`app.GenericPages.css`) — korrekt

Die Regeln sind auf `.evidence-row` innerhalb des generischen Listenkontexts begrenzt (Tabelle und mobile Karte); andere Listen behalten das nowrap/Ellipsis-Verhalten. `overflow-wrap: anywhere` hält lange ununterbrochene Rohwerte in der Spalte, `color-mix` mit Fallback-Variable ist reine Darstellung ohne Script-/CSP-Wirkung. Keine root-absoluten Referenzen eingeführt; der Guard `RazorRootAbsolutePathTests` lief grün.

### 7. Testtext `differs` — korrekte Zuordnung

Die Produktressource (`Pages.en.resx:3986`) war stets korrekt; der veraltete Testtext wurde produktseitig unverändert nur im Test ausgerichtet (`AccountIntegrityNotificationTests.cs:56`). In dieser Sitzung 3/3 grün.

### 8. CSP-/Sicherheitswirkung, Datenschutz, Ownerfilter — unverändert intakt

- Die Abnahme-Korrekturen berühren keine CSP-relevante Stelle: keine Inline-Skripte/-Styles, keine neuen externen Ressourcen, `color-mix` ist reine CSS-Funktion. Die CSP-Tests bleiben explizit chromiumklassifiziert und vom Engine-Schalter unberührt.
- Datenschutzprüfung gegen die `plan.md`-Grenzen (Zeilen 135-143): Der Monitor-Hinweis an den Besitzer darf Kontoname, Saldodifferenz und Anzahl abweichender Periodenwerte enthalten (`AccountIntegrity_Finding_Message`) — ausdrücklich so geplant, kein Verstoß. Rohtexte unlesbarer Werte erscheinen ausschließlich in der besitzer gefilterten Protokollansicht. Admin-/Systemmeldungen und Taskfehler enthalten weiterhin nur Anzahlen/Codes. Die Ownerfilterung der Lese-Endpunkte wurde in `review-code.2.md` verifiziert und ist unverändert.
- Dark-only ist eine Produktdarstellungsentscheidung ohne Sicherheitswirkung; die dokumentierte Zielsetzung (kein weiteres Theme geplant) ist in `plan.md:900` revisionssicher festgehalten.

## Neue Befunde

Keine.

## Tests dieser Review-Sitzung (reale Läufe auf dem unveränderten Arbeitsstand)

| Lauf | Ergebnis | Bemerkung |
|---|---:|---|
| Build `FinanceManager.Tests.E2E` (`-c Debug --no-restore`, inkl. aller Projektdeps) | **0 Fehler**, Exit 0 | nur vorbekannte NU1510-/Analyzerwarnungen |
| `BlazorServerSyncPlaywrightTests` (E2E, Standardengine Chromium) | **6/6 grün**, 4,6 s | Harness-/Engine-Nebenwirkungscheck; Chromium auf diesem Host nach Neustart wieder funktionsfähig |
| `AccountReconciliationVisualEvidenceTests` (E2E) | **6/6 grün**, 58 s | initialisiert drei schwere Fixtures mit Server-Neustarts — indirekter realer Nachweis der Portreservierung und der Restart-Stabilität; schrieb 12 PNGs + Manifest (Chromium, dark-only) |
| `AccountIntegrityNotificationTests` (E2E) | **3/3 grün**, 36 s | enthält den korrigierten `differs`-Test und mehrere Neustarts auf demselben Port |
| Unit-Fokus `CardPageTests` + `Attachments*` + `RazorRootAbsolutePathTests` + `AccountReconciliationResourceTests` | **75/75 grün**, 3,2 s | Attachments-/CardPage-Nebenwirkungen, Root-Pfad-Guard, Ressourcen-Guard |
| Artefakt-Sichtung `evidence-manifest.txt` + Desktop-Periodenbild | bestanden | Engine-/Theme-Attribute korrekt, Rohwert vollständig lesbar, kein Überlauf |

Zuvor verworfener Ansatz: `--logger`-Syntax wird von der Microsoft.Testing.Platform nicht unterstützt; die Läufe wurden ohne diese Option wiederholt. Ein Unit-Testbuild scheiterte zunächst an einer DLL-Sperre durch parallel laufende E2E-Serverprozesse (MSB3027) — Infrastrukturüberlagerung dieser Sitzung, kein Produktbefund; der Lauf erfolgte anschließend mit `--no-build` gegen die minutenaktuelle, nachweislich aktuelle Assembly (kein Quelltext jünger als die DLLs).

**Nicht ausgeführt (gemäß Auftrag):** komplette E2E-Abnahme, Integrationssuite, Lastmessung (`FM_E2E_PERFORMANCE=1`), Kalenderzeit-Gatter der Tasks 180/181.

## Restlücken / unbewiesen

- Die vollständige E2E-Suite, die Visual Evidence im Gesamtkontext und beide Lastmessungen der erneuten Abnahme (Tasks 175-179) stehen noch aus; die Engine muss innerhalb von Baseline-/Finalmessung konsistent sein (Engine-Vergleichsguard). Die fokussierten Läufe dieser Sitzung ersetzen diese Abnahme nicht.
- Explizit chromiumklassifizierte CSP-Tests wurden in dieser Sitzung nicht erneut ausgeführt; nach dem Host-Neustart ist Chromium in den hier gelaufenen Suits funktionsfähig, was für die CSP-Ausführbarkeit spricht, aber nicht beweist.
- Physikalisch beschädigte SQLite-Images (`SQLITE_CORRUPT`/`SQLITE_NOTADB`), sehr große Produktbestände und pathologische Dubletten-Bereinigung bleiben wie in den Vorreviews unbewiesen; der externe Erstlauf mit realem Bestand bleibt Projektschritt 7.
- Nebenbedingungen als Beobachtungen (keine Befunde): fehlende aktive Port-Haltung während der Neustart-Stop-Phase, optionaler Engine-Defaultparameter in `PlaywrightBrowserSession`, Zero-Sample-Grenzfall der Write-Probe, Skip-Paging-Grundverhalten bei gleichzeitigen Fremduploads.
