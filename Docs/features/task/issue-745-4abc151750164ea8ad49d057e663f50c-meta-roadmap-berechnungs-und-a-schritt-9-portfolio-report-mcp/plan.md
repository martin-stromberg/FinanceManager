# Umsetzungsplan — Schritt 9: MCP-Aktivierung `fm_portfolio_analysis_report` (Issue #742)

Datum: 2027-01-01. Eingaben: `requirement.md`, `inventory.md`, Schritt-8-Feature-Artefakte,
Issue #742 samt Kommentaren, Owner-Freigabe 01.01.2027 (step-progress.md).

## Betriebsvertrag-Triage (§1): Systemform und Pflichtstufe

Systemform: **Feature** (Aktivierung eines read-only MCP-Werkzeugs). Bewertung der vier
Dienstkriterien:

1. Unbeaufsichtigter Dauerbetrieb/eigenständige Ereignisreaktion: **Nein** — reines
   anforderungsgetriebenes Lesetool ohne eigenen Hintergrundbetrieb.
2. Zeitliche/umgebungsbedingte Korrektheit (Token-Ablauf, Degradation, Drift): **Nein** — die
   Cache-Frischesemantik ist gemeinsamer Bestandspfad und in Schritt 8 nachgewiesen; dieser
   Schritt fügt keine zeitliche Logik hinzu.
3. Wiederanlauf nach Prozessende/Wirt-Neustart: **Nein** — zustandslose Anfragebehandlung.
4. Wirkung erst durch mehrgliedrige Kette über Systemgrenzen: **Nein** — ein synchroner
   Request/Response-Pfad innerhalb der Anwendung.

**Stufe 3** (klein/isoliert, eindeutig nicht dienstförmig): Umgebungsreferenz — verbindliche
externe Umgebungsbeschreibung der Entwicklungsmaschine, Revision r2, geprüft 2027-01-01 — und
dieser Satz begründeter Nichtanwendbarkeit genügen. Fehler-Injektionen, Kalenderzeit-Gatter,
Sonden und Kettenmatrix sind nicht anwendbar, weil keine Dienstbehauptung erhoben wird; die
fachlichen Abnahmepflichten (echte `/mcp`-Strecke, Berechtigungsdurchgriff, Numerikvergleich)
bleiben bestehen und sind unten verankert.

## Scope-Klärung

- **Verarbeitungseinheit:** ein lesender MCP-`tools/call` `fm_portfolio_analysis_report` des
  Zugangsbesitzers.
- **Auslösendes Ereignis:** JSON-RPC `tools/call` am produktiven `/mcp`-Endpunkt.
- **Erwartete Wirkung:** vollständiger bzw. per `sections` eingeschränkter Depot-Analysebericht
  in `structuredContent`, numerisch identisch zum REST-Ergebnis desselben Datenstands.
- **Noch nicht vorhandene Objekte:** keine — Benutzer ohne Depotdaten erhalten den dokumentierten
  Empty-Depot-Vertrag (bereits in Schritt 8 spezifiziert und getestet).
- **Scope-Ausschlüsse:** siehe requirement.md — alle durch die Owner-Freigabe bzw. den
  Projektkontext bestätigt (Status: **bestätigt**, 2027-01-01): keine Vertragsänderung, keine
  neue Berechnungslogik, keine UI, keine produktive Linux-Verifikation in diesem Schritt, kein
  Push/PR, kein Closing-Keyword.

## Akzeptanzszenarien

**S1 (Happy Path, Entdeckbarkeit + Vollbericht):** Ein Benutzer mit Depotdaten (Wertpapier,
Käufe, Kurse) und einem MCP-Zugang mit `(Reports, Lesen)` fragt `tools/list` an → das Tool ist
mit Schema, Klasse lesend und Scope-Deklaration enthalten. Parameterloser `tools/call` →
`structuredContent` trägt `contractVersion: 1`, `reportingCurrency: "EUR"`, `valuationDate`,
`generatedUtc`, `cacheValidUntilUtc`, `cacheHit`, `refreshForced`, alle sechs `sections` in
kanonischer Reihenfolge; kein `risk`-Objekt; Positions-/Betragfelder mit `Eur`-Suffix;
Namen/Labels unter `untrusted_data`.

**S2 (Bereichseinschränkung):** `tools/call` mit `sections: ["fxQuality"]` → Antwort enthält
nur `fxQuality` (plus Metadaten; `sections` spiegelt genau die Auswahl).

**S3 (forceRefresh):** Erstaufruf, dann `forceRefresh: true` → Antwort mit `cacheHit: false`,
`refreshForced: true`; Fachdaten unverändert, gemeinsamer Cacheeintrag erneuert.

**S4 (Numerische Gleichheit mit REST):** Derselbe Benutzer, gleicher Datenstand:
`GET /api/portfolio/analysis-report` (JWT) vs. MCP-Vollbericht — Stichwerte
`totalMarketValueEur`, `investedCapitalEur`, `unrealizedGainLossEur`, TWR/YtdReturn,
Cashflow-Werte und mindestens ein Positionswert (`marketValueEur` je Position) sind exakt gleich
(nach Number-Vergleich der serialisierten Werte).

**S5 (fail-closed, fehlender Scope):** Zugang der Stufe Individuell **ohne** `(Reports, Lesen)`
→ `tools/call` endet mit klassifiziertem `Err_Mcp_ScopeDenied`; `tools/list` zeigt das Tool
weiterhin (Listing ist zugangsunabhängig der volle Katalog — etablierte Konvention, siehe
`fm_capabilities_describe`/Registry).

**S6 (fail-closed, datensatzscharfe Einschränkung):** Zugang mit ausschließlich gefilterter
Reports-Lesen-Zeile (oder gefilterten Quelldatenarten ohne ungefilterte Zeile) →
`Err_Mcp_ReportVisibilityRestricted`, kein Teilbericht. (Die Matrix im Detail decken die 19
direkten Handlertests ab; die Integration prüft den Durchgriff über die echte Strecke an einem
repräsentativen Fall.)

**S7 (ungültige Argumente):** leeres `sections`-Array, unbekannter Wert, Duplikat, unbekanntes
Top-Level-Argument, nicht boolesches `forceRefresh` → `Err_Mcp_InvalidArguments` über die echte
Strecke (repräsentativ mindestens zwei Fälle; die vollständige Abdeckung liegt in den direkten
Handlertests).

**S8 (Regression/Nichtveröffentlichungs-Baseline):** alle bisherigen Schritt-8-Tests laufen
unverändert weiter (direkte Handler-/Projektionstests, Cachetests); Gesamtsuites grün.

## Umsetzungsschritte

1. **DI-Aktivierung** (`FinanceManager.Web/Extensions/McpServiceExtensions.cs`):
   - `AddSingleton<IMcpToolDescriptor, FmPortfolioAnalysisReportDescriptor>()` in der
     Descriptorliste — Position im Analyse/Reporting-Block nahe `FmSecuritiesAnalysisDescriptor`;
   - `AddScoped<IMcpToolHandler, FmPortfolioAnalysisReportToolHandler>()` in der Handlerliste
     an analoger Position;
   - Kommentarzeile zum Katalogstand anpassen (Tool ist jetzt Teil des Katalogs).
2. **Descriptor-Metadaten** (`FmPortfolioAnalysisReportTool.cs`):
   - Description: den Vorbehalt „Prepared contract: not registered or publicly callable until
     the separate activation step." entfernen (der Text erscheint in `tools/list`);
   - `SinceVersion`-Override entfernen → Default der Basisklasse (`katalog-v1`), der etablierten
     Pre-Release-Konvention folgend (Begründung inventory.md §3);
   - XML-Dokumentation beider Typen auf den aktivierten Stand ziehen (Aktivierung seit Schritt 9,
     Issue #742); Handler-Logik unverändert.
3. **Integrationstests invertieren/erweitern**
   (`FinanceManager.Tests.Integration/Mcp/McpPortfolioAnalysisReportPublicationTests.cs`):
   - Suite auf `McpIntegrationTestBase` umstellen (Bestandskonvention), Klassenkommentar auf den
     Aktivierungsnachweis umschreiben;
   - S1: Listing + parameterloser Aufruf mit geseedetem Depot (Wertpapier mit Kategorie, Käufe,
     Kurse — Seeding-Muster analog `McpPostingReconciliationTests`, kalenderinvariant: feste
     vergangene Daten relativ zu einem fixen Stichtag, kein `new DateTime(DateTime.UtcNow.Year, …)`);
   - S2/S3: sections/forceRefresh;
   - S4: Numerikvergleich REST↔MCP;
   - S5/S6: ScopeDenied + VisibilityRestricted über die echte Strecke;
   - S7: zwei repräsentative InvalidArguments-Fälle;
   - Benutzer- und Zugangserzeugung wie im Bestandsmuster; Bedingungs-Polling statt fester
     Sleeps, falls Hintergrundverhalten relevant (Cache-Berechnung ist synchron im Aufrufpfad —
     kein Polling nötig).
4. **Dokumentation**:
   - `Docs/help/mcp-server/api.md`: Abschnittstitel/Einordnung auf den aktiven Vertrag ziehen;
     Vertragsinhalt unverändert;
   - `Docs/help/mcp-server/business-rules.md` Zeile 39-Regel: aktivierter Stand;
   - `Docs/planung/mcp-integration/scope-und-toolkatalog.md`: T41-Zeile ohne
     „Entwurf, nicht aktiviert", Vertragsabschnitt auf Ist-Stand („seit Schritt 9 aktiviert"),
     Übersichtstabelle §7 um die Toolzeile ergänzen.
5. **Verifikation:** relevante Suites lokal grün (siehe Testplan), CI-Profil-Replikation
   (warnings-as-errors-Ausnahmeliste, `dotnet format --verify-no-changes --severity error`,
   NuGet-Scan), `git diff --check`.

## Testplan

| Nachweis | Ausführung |
|---|---|
| Invertierte Publication-/Aktivierungstests | `dotnet test FinanceManager.Tests.Integration --filter McpPortfolioAnalysisReportPublicationTests` |
| Direkte Handler-/Projektionstests (Schritt 8, müssen weiterlaufen) | `--filter FmPortfolioAnalysisReportToolTests` |
| Cachetests | `--filter PortfolioAnalysisReportCacheServiceTests` |
| Vollständige Unit-Suite | `dotnet test FinanceManager.Tests` |
| Vollständige Integrationssuite | `dotnet test FinanceManager.Tests.Integration` |
| Node-Guards | `npm test` bzw. etabliertes Guard-Kommando |
| CI-Profil | warnings-as-errors-Build, dotnet format, NuGet-Scan |

**Reale End-to-End-Abnahme:** Die Akzeptanzszenarien S1–S7 werden gegen die echte
`/mcp`-Strecke des Test-Hosts (WebApplicationFactory mit produktivem Dispatcher, PAT-Auth,
Scope-Evaluierung, Audit) ausgeführt — das ist die reale Drahtstrecke des Werkzeugs. Eine
browserbasierte UI-Abnahme entfällt (kein UI-Anteil); eine Abnahme gegen die produktive
Linux-Installation ist ausdrücklich dem Projektabschluss vorbehalten (Scope-Ausschluss,
Owner-Einordnung Pre-Release).

## Stabilitätsbilanz

| Berührter Bestand | Risiko | Fortbestandsnachweis |
|---|---|---|
| Übrige 38+ Katalog-Tools | Registry-Fail-fast bei fehlerhaftem neuen Descriptor würde den gesamten `/mcp`-Endpunkt brechen | vollständige Integrationssuite (enthält tools/list- und Dispatcher-Tests aller Bereiche), direkter Listing-Vergleich |
| REST-Portfoliobericht/UI | keine Codeänderung am gemeinsamen Pfad — nur Leseverhalten | `PortfolioAnalysisReportControllerTests`, vollständige Unit-Suite |
| MCP-Dispatcher/Audit | keine Änderung | bestehende MCP-Integrationstests |
| Dokumentation | Vertragsinhalte unverändert, nur Status | Review der drei Dateien im Diff |

## Katalogversions-Entscheidung (verbindlich für diesen Schritt)

`SinceVersion` meldet `katalog-v1` (Default der Basisklasse); die Registry-Konstante bleibt
`katalog-v1`. Begründung: etablierte Pre-Release-Praxis (T39/T40-Zugänge ohne Versionserhöhung),
Owner-Einordnung „Pre-Release-Phase — erst mit Projektabschluss stabile Version". Die
Nebenversionsregel des §6.3 greift erst mit versionierten Releases. Diese Entscheidung ist dem
Projektleiter im Abschlussbericht ausdrücklich zur Gegenprüfung vorzulegen.

## Offene Punkte

Keine.
