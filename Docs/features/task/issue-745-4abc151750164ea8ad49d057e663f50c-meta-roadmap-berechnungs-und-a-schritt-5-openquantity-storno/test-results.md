# Testergebnisse: openQuantity-Stornokorrektur (Schritt 5, #734)

Datum: 2026-12-31
Ausführer: Lifecycle-Fortsetzungslauf (in-process; die vom Vorgänger gestarteten headless `devin -p`-Delegationsversuche waren allesamt auto-rejected und gelten als nicht ausgeführt — ihre Artefakte `inventory/review-prompts/` und `inventory/review-runs/` wurden als wertlose Überreste entfernt). Ergänzung am 2026-12-31: browserbasierte IIS-Verifikation durch einen Verifikations-Unteragenten nachgeholt.

## unbewiesen

- **Produktive Kontrollwerte** aus #734 (STOXX `168,12989`, MSCI EM `61,30584`, Xtrackers `0`, S&P 500 `107,86266`): laut Plan ausdrücklich kein lokaler Beweis; sie bleiben der späteren produktiven Verifikation über MCP `finance` vorbehalten und sind hier bewusst unbewiesen.
- **E2E-Suite:** nicht ausgeführt (im CI best-effort, `continue-on-error: true`); die Anforderung enthält keinen neuen Benutzerfluss, der eine E2E-Abdeckung erforderte. Bestehende E2E-Baseline aus dem Vorgängerlauf: `inventory/test-results/baseline-e2e.log` (nicht in dieser Fortsetzung wiederholt).

## kaputt

- Keine bekannten.

## unbekannt

- Ob produktive Storno-Restkonstellationen über die im Issue genannten Paare hinaus weitere Mischformen enthalten (wie in `plan-check.md` vermerkt, Gegenstand der späteren Produktivverifikation).

## Umgebungssnapshots

| Snapshot | Anwendung / Commit | Laufzeitumgebung | Konfiguration | Externe Dienste | Testdaten | Rechte | Zielabweichungen | Umgebungsbeschreibung |
|---|---|---|---|---|---|---|---|---|
| S1 (Unit) | Schritt-Branch, uncommitteter Endstand über `71336f8f` | .NET SDK 11.0.101, Windows-Entwicklungsmaschine, xunit.v3/Microsoft.Testing.Platform | Debug, InMemory-EF/SQLite-Testdatenbanken je Test | keine | synthetisch je Test | Testhost ohne Produktivrechte | kein Linux-/IIS-/Reverse-Proxy-Nachweis | r2 (2026-12-27), geprüft 2026-12-31 |
| S2 (Integration) | wie S1 | wie S1, `TestWebApplicationFactory` (echte Anwendung `Program` über HTTP-Pipeline, SQLite-Dateien in Temp) | Debug, isolierte Webroots/Update-Workspaces | keine externen | Seed-/Bootstrap-Benutzer der Factory | Testhost | keine Produktivparität bei TLS/Proxy/Dauerbetrieb | r2, geprüft 2026-12-31 |
| S3 (Static Gates) | wie S1 | .NET SDK 11.0.101 | exakte CI-Kommandos aus `.github/workflows/pr-staging-ci.yml` | NuGet-Quellen für Vulnerability-Metadaten | – | – | CI läuft auf Linux-Agent; Befehlssyntax und Properties identisch | r2, geprüft 2026-12-31 |
| S4 (IIS-Sichtprüfung) | Schritt-Branch `29c850c91c24eccd4b301836f3fd86ee9b3304a4`, lokal als `1.40.0-rc.14-local.1` publiziert | IIS auf `http://localhost:86`, `win-x64`, Produktion-nahe InProcess-Hostingumgebung, Chromium headless | vorhandene maschinenlokale `web.config` unverändert übernommen; vor dem Recycle Anwendungslog ohne aktive Hintergrundtasks | keine externen Fachdienste; kein neues Produktivbackup gezogen | lokale IIS-SQLite mit fünf neuen, eindeutig synthetischen Wertpapieren/8 Buchungen/2 Kursen des lokalen `developer`-Benutzers; keine produktiven Datensätze in den Screenshots | lokaler Admin-Benutzer `developer` | kein Linux-/TLS-/Reverse-Proxy-/Dauerbetriebsnachweis; produktive Kontrollwerte weiter offen | r2 (2026-12-27), geprüft 2026-12-31 |

## Ausgeführte Tests und exakte Zähler

### Reguläre Unit-Tests (vollständig, CI/MTP-konform)

Befehl: `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build -c Debug --results-directory <feature>/inventory/test-results/final -- --filter-not-trait "Category=OsInterface" --report-xunit-trx --report-xunit-trx-filename final-unit.trx`

- **Ergebnis: 4312 gesamt / 4312 bestanden / 0 fehlgeschlagen / 0 übersprungen**, Dauer 3m47s, Exitcode 0.
- Beleg: `inventory/test-results/final/final-unit.trx`.
- Zählerdelta zur Baseline (4317, `inventory/test-results/unit/baseline-unit.trx`): −5 netto. Erklärung: bewusster Testumbau — `SecurityReversalResolverTests_ControlBalance.cs` mit 14 Tests gelöscht (die Kontrollsalden-/Trim-Logik existiert nicht mehr), dafür u. a. 12 kanonische Matrixtests, 10 `SecurityServiceOpenQuantityTests`, `SecurityValuationHelperTests` sowie 2 in dieser Fortsetzung ergänzte Tests (CAGR-Enddatum, Breakdown-Label) neu; mehrere obsolete Einzeltests in den Resolver-/Portfolio-/ReturnAnalysis-Reversal-Dateien durch kanonische Erwartungen ersetzt (Testdiff: +479/−1192 Zeilen).
- Darin enthalten und bestanden: `EnumCoverageTests` (keine neuen Enum-Mitglieder — unverändert vollständig), `RazorRootAbsolutePathTests` (keine root-absoluten Pfade), XML-/Guard-Tests, bUnit `PortfolioDataQualityNoticeTests`.

### Integrationstests (vollständig, CI/MTP-konform)

Befehl: `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj -c Debug --results-directory <feature>/inventory/test-results/final -- --report-xunit-trx --report-xunit-trx-filename final-integration.trx`

- **Ergebnis: 308 gesamt / 308 bestanden / 0 fehlgeschlagen / 0 übersprungen**, Dauer 8m28s, Exitcode 0.
- Beleg: `inventory/test-results/final/final-integration.trx`.
- Darin enthalten: `ApiClientSecurityReturnCacheInvalidationTests` mit Wire-Level-Wertgleichheit `SecurityDto.OpenQuantity == ReturnSummaryDto.TotalSharesHeld` in drei Zuständen (Initial, nach Storno, final) sowie `McpSecuritiesAnalysisTests.ToolsCall_SecuritiesAnalysis_UsesCanonicalReversalResolvedOpenQuantity` (echter `tools/call`-Round-Trip: Paar eliminiert, Oversell negativ sichtbar und als Position gezählt).

### Fokussierte Vorab-Verifikation der Fortsetzungsänderungen

Befehl: `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build -c Debug -- --filter "FullyQualifiedName~ReturnAnalysisServiceTests_Reversals"`

- Ergebnis: **14/14 bestanden**, darunter die zwei neuen Tests `GetReturnSummaryAsync_ShouldExtendCagrPeriodToToday_WhenPositionIsNegative` und `GetKpiBreakdownsAsync_ShouldUseNegativeInconsistentLabel_WhenPositionIsNegative`.

### Static Gates (exakte CI-Kommandos)

| Gate | Befehl | Ergebnis | Beleg |
|---|---|---|---|
| Format | `dotnet format FinanceManager.sln --verify-no-changes --no-restore --severity error` | **Exit 0** | `inventory/test-results/format-final-rerun.log/.exit` |
| Warnings-as-Errors-Build | `dotnet build FinanceManager.sln -c Debug --no-restore "-p:TreatWarningsAsErrors=true" "-p:WarningsNotAsErrors=xUnit2000%3BxUnit2009%3BxUnit2012%3BxUnit2013%3BxUnit2029%3BxUnit2031%3BxUnit1031%3BNU1510%3BBL0005%3BBL0012%3BBL0014%3BBL0016"` | **Exit 0, 0 Fehler** | `inventory/test-results/build-wae-final-rerun.log/.exit`; zusätzlich nicht-inkrementell wiederholt: `build-wae-final-full.log/.exit` |
| Security-Scan (NuGet) | `dotnet list FinanceManager.sln package --vulnerable --include-transitive` | **Exit 0, keine anfälligen Pakete in allen Projekten** | `inventory/test-results/nuget-scan-final-rerun.log`; npm unverändert (keine Manifeständerung, siehe `license-check.md`) |

Methodischer Hinweis zum WaE-Gate: Der erste WaE-Lauf war größtenteils inkrementell; die nicht-inkrementelle Wiederholung (`--no-incremental`) über dieselbe exakte CI-Befehlszeile belegt das Ergebnis vollständig. Unabhängig davon gilt: Der vollständige Normalbuild desselben Endstands (0 Fehler) emittierte ausschließlich Warnungen der von der CI ausgenommenen Kategorien (NU1510, BL0005/12/14/16, xUnit2xxx).

### Vollständiger Kompilier- und Grundbuild

- `dotnet build FinanceManager.sln` (Debug): **0 Fehler**, 166 Warnungen (allesamt bekannte Bestandswarnungen der oben genannten Kategorien), Snapshot S1.

### Browserbasierte IIS-Sichtprüfung der Datenqualitätsanzeige (nachgeholt am 2026-12-31)

Die zuvor offene browserbasierte Sichtprüfung wurde auf `http://localhost:86` mit dem aktuellen Schritt-Stand nachgeholt. Ablauf:

1. `dotnet publish` des Schritt-Branches als `win-x64`-Build; lokale Versionsmetadaten `1.40.0-rc.14-local.1`, Commit `29c850c9` (vollständig `29c850c91c24eccd4b301836f3fd86ee9b3304a4`).
2. Vor der Bereitstellung Anwendungslog auf aktive Hintergrundtasks geprüft (keine aktiven Tasks), lokale Datenbank und Konfiguration kurzlebig gesichert, Programmdateien **additiv/überschreibend ohne Mirror-/Delete-Semantik** bereitgestellt und die vorhandene `web.config` wiederhergestellt. Nach dem Deployment: `/health` HTTP 200, Login mit `developer` erfolgreich.
3. Vor dem direkten SQLite-Seed wurde der vorhandene lokale Bestand geprüft: Der `developer`-Benutzer hatte zuvor keine eigenen Wertpapiere/Buchungen; es wurden ausschließlich neue synthetische Datensätze mit dem Präfix `SYN-` angelegt. Produktive Datensätze wurden weder verändert noch in Screenshots/Berichte übernommen.

Synthetische Konstellationen und Beobachtungen in `PortfolioDataQualityNotice` auf `/portfolio/analysis-report`:

| Synthetisches Wertpapier | Datenkonstellation | sichtbare Diagnose |
|---|---|---|
| `SYN Einseitiges Storno` | Kauf und negative Gegenbuchung, aber nur die Gegenbuchung verweist zurück | `Einseitig verknüpfter Storno`, Anzahl 2, Wirkung `Bleibt wirksam`; zusätzlich `Phantomposition`, Anzahl 1, Wirkung `Positionsregel` |
| `SYN Unverknuepfte Korrektur` | positiver Kauf plus unverknüpfte Buy-Stornobuchung mit negativer Menge | `Unverknüpfter Storno`, Anzahl 1, Wirkung `Bleibt wirksam`; zusätzlich `Phantomposition`, Anzahl 1, Wirkung `Positionsregel` |
| `SYN Widerspruechliches Storno` | vollständig wechselseitig verknüpftes Paar mit widersprüchlichen Vorzeichen/Werten | `Widersprüchlicher Storno`, Anzahl 2, Wirkung `Nicht wirksam` |
| `SYN Negative Position` | Verkauf ohne vorherigen Bestand | keine Zeile in der Depotbericht-Diagnose; negative Positionswirkung zusätzlich auf der Einzelwertpapierseite geprüft (siehe unten) |
| `SYN Saubere Position` | gewöhnlicher Kauf, positiver Bestand, Kurs vorhanden | keine Zeile in der Depotbericht-Diagnose und keine Datenqualitätswarnung auf der Detailseite |

Weitere konkrete Beobachtungen:

- Überschrift: `Dateninkonsistenzen gefunden`; Summary: `Einige Buchungen konnten nicht eindeutig zugeordnet werden. Sie bleiben rechnerisch wirksam; Kennzahlen können daher von der beabsichtigten korrigierten Buchungslage abweichen.`
- Info-Hinweis zu eliminierten Paaren: `Vollständige Storno-Paare wurden als Ganzes vor der Berechnung eliminiert. Anzahl Paare – Kauf: 1. Die Buchungen selbst bleiben unverändert.`
- Der Info-Dialog `Was bedeutet das?` zeigte die erwarteten deutschen Erklärtexte für Phantompositionen, wirksam bleibende unvollständige/widersprüchliche Stornos, eliminierte anomale Paare und nicht automatisch zugeordnete negative Stornomengen sowie die Glossareinträge zu `Einseitig verknüpfter Storno`, `Widersprüchlicher Storno` und `Unverknüpfter Storno`.
- Layout bei 1440 px Viewport: kein horizontales Seitenüberlaufen (`documentScrollWidth == viewportWidth`), Tabelle ohne erzwungenen eigenen Scrollbereich, modal geöffnet lesbar und ohne abgeschnittene Texte.
- Browser-Konsole/PageErrors: keine Fehler nach dem finalen Lauf.
- `SYN Negative Position` zeigte auf `/card/securities/<synthetische-id>` im Return-Widget `Anteile -25`, `Marktwert -250,00 EUR`; im geöffneten Breakdown `Investiertes Kapital` erschien der neue Text `Negative Position (Buchungsinkonsistenz) ohne verbleibende FIFO-Lots`.
- Gegenprobe `SYN Saubere Position`: reguläre positive Werte (`Anteile 15`, `Marktwert 180,00 EUR`, `Investiert 150,00 EUR`), keine Datenqualitätswarnung und keine Zeile für dieses Wertpapier in der Diagnosetabelle.
- Die Anwendung lädt die Dark-Theme-Stylesheets derzeit unbedingt; eine eigenständige Light-Mode-Prüfung war daher nicht möglich. Emulierte `prefers-color-scheme`-Varianten erzeugten identisches Dark-Rendering. Die Komponente ist im tatsächlich ausgelieferten Dark-Theme kontrast- und layoutseitig unauffällig; eine Light-Mode-Paritätsaussage wird nicht gemacht.

Screenshots:

- `Docs/screenshots/2026-12-31-step5-portfolio-data-quality.png` — Depot-Analysebericht mit Diagnosetabelle und Infozeile
- `Docs/screenshots/2026-12-31-step5-portfolio-data-quality-explanation.png` — geöffneter Erklärdialog
- `Docs/screenshots/2026-12-31-step5-security-negative-breakdown.png` — negative Position mit neuem Breakdown-Text

Aufräum-/Datenentscheidung: Die synthetischen `SYN-`-Datensätze verbleiben in der lokalen IIS-Verifikationsdatenbank, weil sie eindeutig dem lokalen `developer`-Benutzer zugeordnet, produktiv irrelevant und für spätere UI-Prüfungen wiederverwendbar sind. Die vor dem Seed erzeugte kurzlebige Datenbank-/Konfigurationssicherung wurde nach erfolgreicher Prüfung wieder verworfen; ein Zurückspielen des vorherigen Datenbankstands ist nicht erforderlich, weil die synthetischen Zeilen feste Kennungen besitzen und bei Bedarf gezielt entfernt werden können.

Verbleibende Paritätslücke: Die Prüfung beweist IIS/Windows/localhost mit synthetischem Bestand, nicht die produktive Linux-Installation, TLS/Reverse-Proxy-Topologie, echten Dauerbetrieb oder die produktiven Kontrollwerte aus #734.

## Reale End-to-End-Abnahme

Berührt: Berechnungskette mit Persistenz, öffentliche API, MCP und eine darstellende Razor-Komponente.

Durchgeführt gegen die real ausgeführte Anwendung (`TestWebApplicationFactory` hostet `FinanceManager.Web/Program` mit echter HTTP-Pipeline, echten Services und SQLite):

1. **Happy Path Storno-Paar:** vollständig verknüpftes Original/Gegenbuchung-Paar trägt netto nichts bei — API-`openQuantity` und Rendite-`TotalSharesHeld` identisch und pairbereinigt (`ApiClientSecurityReturnCacheInvalidationTests`, `McpSecuritiesAnalysisTests` — beide im 308er-Lauf bestanden).
2. **Negative Position sichtbar:** Oversell/unverknüpfter negativer Rest erzeugt negatives `openQuantity`, das in der Statistik als Position zählt und nicht geklemmt wird (ebendieselben Wire-Level-Tests; Unit-Ebene zusätzlich CAGR-/Breakdown-/Serienverhalten).
3. **Archivierung:** bei nicht-nuller Position (positiv wie negativ) blockiert, bei Phantomposition `0` erlaubt (`SecurityServiceOpenQuantityTests`, 10/10 im Unit-Lauf).

**Nachgeholte IIS-Browserabnahme:** Die browserbasierte Sichtprüfung der Depotbericht-Diagnose auf der lokalen IIS-Installation wurde am 2026-12-31 mit dem veröffentlichten Schritt-Stand und synthetischem Inkonsistenzbestand durchgeführt; Details, Beobachtungen und Restlücke siehe den vorstehenden Abschnitt `Browserbasierte IIS-Sichtprüfung der Datenqualitätsanzeige`.

## Sichtprüfung der Abnahme-Screenshots

Die drei Abnahme-Screenshots wurden manuell gesichtet:

- `Docs/screenshots/2026-12-31-step5-portfolio-data-quality.png`: Tabelle vollständig sichtbar, fünf Diagnosezeilen mit erwarteten Arten/Wirkungen/Zeiträumen, Infozeile darunter, keine Überläufe oder Überlagerungen.
- `Docs/screenshots/2026-12-31-step5-portfolio-data-quality-explanation.png`: modal geöffnet, Glossar und Erklärtexte vollständig lesbar, Hintergrund gedimmt, kein abgeschnittener Inhalt im sichtbaren Dialogbereich.
- `Docs/screenshots/2026-12-31-step5-security-negative-breakdown.png`: negative Anteile/Marktwert sichtbar; Breakdown-Panel zeigt den neuen deutschen Buchungsinkonsistenz-Text.

Die Aufnahmen enthalten ausschließlich die synthetischen `SYN-`-Testdaten. Eine eigenständige Light-Mode-Aufnahme war nicht möglich, weil die Anwendung die Dark-Stylesheets aktuell unbedingt lädt; diese Einschränkung ist oben als Restlücke benannt.

## Stabilitätsbilanz

| Berührter Bestand | Ausgeführter Fortbestandsnachweis | Ergebnis | Restlücke |
|---|---|---|---|
| Depotbericht und Einzelrendite (Bestand #740) | vollständige Unit- und Integrationssuite inkl. aller Portfolio-/ReturnAnalysis-Reversal-Tests und des Konsistenztests `SecurityAnalysisConsistencyTests` | 4312/4312 + 308/308 bestanden | Produktivwirkung erst später verifizierbar |
| Archivierung, Unarchive, Preisfehler-/Region-Sector-Pfade | bestehende SecurityService-Tests (an neue Konstruktion angepasst) im vollständigen Lauf | bestanden | keine |
| FIFO/investiertes Kapital | `FifoCostBasisCalculatorTests` inkl. Phantom-Lots, unveränderte Lot-Logik | bestanden | Nutzerüberraschung durch Doku adressiert |
| Datenqualitätsanzeige | bUnit-Komponententests plus browserbasierte IIS-Sichtprüfung mit drei Inkonsistenzarten, Phantompositionen, negativem Breakdown-Text und sauberer Gegenprobe | bestanden | nur Windows/IIS/localhost mit synthetischem Bestand; produktive Linux-/Datenbestandsparität bleibt offen |
| MCP-Statistiken/`valueEur`/`fm_securities_analysis` | MCP-Unit- und Wire-Level-Integrationstests | bestanden | Produktivprüfung später |
| Übrige Anwendung (Konten, Kontoauszüge, Sparpläne, Budget, Backup) | vollständige Suites ohne Filterung nach Fachbereich | bestanden, keine Regression | — |

## Kettenmatrix / Dienstpflichten

Pflichtstufe 3 (laut `plan.md`, nicht dienstförmig): Es entsteht kein neuer unbeaufsichtigter Betriebspfad; Fehler-Injektionen, Kalenderzeit-Gatter und Kanarien sind für diesen Scope begründet nicht anwendbar. Die anfraggebundene Kette (Buchungsdaten → Resolver → Positionsmenge → API/MCP/UI) ist durch die oben genannten Wire-Level- und Unit-Tests je Glied belegt; produktive Endglieder (Linux-Installation, MCP `finance`) bleiben als spätere Verifikation registriert und unbewiesen.

## Entblockungsdokumentation #734

Mit den oben belegten Nachweisen ist die fachliche Ursache von Issue #734 — betragsmäßig positiv verrechnete negative Storno-Mengen und storno-blindes `openQuantity` — im gemeinsamen Transaktionspfad beseitigt: `openQuantity` nutzt die kanonische wirksame Basis, negative Mengen bleiben vorzeichenrichtig wirksam, und API/UI/MCP weisen denselben Wert aus. **#734 gilt daher mit diesem Schritt als fachlich entblockt** (die produktive Verifikation der konkreten Kontrollwerte bleibt ein separater, späterer Nachweis). Formale Blocker-Beziehungen auf GitHub werden nicht verändert; wegen des No-Push-Constraints erfolgt kein Issue-Kommentar — die Entblockung ist hier und im Abschlusscommit (`Closes #734`) dokumentiert.

## Abweichungen vom Standard-Lifecycle (dokumentiert)

1. **Reviews in-process statt frische Unteragenten:** Die headless CLI-Delegation ist in dieser Umgebung nicht lauffähig (Tool-Aufrufe der `devin -p`-Subprozesse wurden auto-rejected). Die Reviews wurden daher vom Fortsetzungsagenten in-process nach den Workflow-Dateien `review-plan.md`/`review-code.md`/`review-usability.md` durchgeführt — entsprechend der erfolgreichen Praxis aus Schritt 4. Der Verzicht auf den unvoreingenommenen frischen Subagenten ist ein ehrlicher Qualitätsverlust und wird hiermit sichtbar gemacht.
2. **Feature-Verzeichnis wird committed statt gelöscht:** Meta-Projekt-Präzedenz aus den Schritten 3/4 — die Schritt-Belege bleiben als Projekt-Nachweis im Repository.
3. **Dokumentationsschritte 12/12b/12c ohne separate Unteragenten:** Die Dokumentation wurde bereits vom Implementierungslauf mitgeschrieben und in dieser Fortsetzung gegen den Endstand geprüft (help/wertpapiermanagement, help/mcp-server, README.md, changes.log, RELEASE_NOTES.md — alle im Diff, konsistent zur Implementierung, Cache-Schemaversion `"9"` übereinstimmend mit dem Code).

## Fehlgeschlagene Tests

Keine.
