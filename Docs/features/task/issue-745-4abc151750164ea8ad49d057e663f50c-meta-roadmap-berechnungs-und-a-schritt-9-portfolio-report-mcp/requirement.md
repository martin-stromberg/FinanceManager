# Übersetzte Anforderung: MCP-Aktivierung des Portfolio-Analyseberichts (Schritt 9 des Meta-Projekts #745, Issue #742)

## Anforderungstyp

`Feature-Wunsch` — Aktivierung eines in Schritt 8 vorbereiteten, abgenommenen MCP-Vertrags.
Die Owner-Freigabe ist erteilt (Anwender, 01.01.2027, dokumentiert in
`Docs/projects/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a/step-progress.md`:
„Die Schritt-9-Freigabe ist hiermit erteilt. Wir sind in der Pre-Release-Phase. Erst mit Abschluss
des Projekts wird es eine stabile Version geben.").

## Fachliche Zusammenfassung

Der in Schritt 8 implementierte, aber bewusst nicht registrierte read-only MCP-Vertrag
`fm_portfolio_analysis_report` wird unverändert aktiviert: Descriptor und Handler werden in der
MCP-DI-Registrierung eingetragen, so dass das Werkzeug in `tools/list` sichtbar und über die
produktive `/mcp`-Strecke aufrufbar wird. Es handelt sich um eine reine Aktivierung — keine
Neuberechnungslogik, keine Vertragsänderung. Die Schritt-8-Architektur (gemeinsamer
Berechnungs-/Cachepfad mit REST über `IPortfolioAnalysisReportCacheService`, reine Projektion,
keine MCP-eigene Finanzmathematik) bleibt unverändert.

## Fachlicher Scope

- **Verarbeitungseinheit:** Ein lesender MCP-`tools/call` für den Depot-Analysebericht des
  Zugangsbesitzers.
- **Auslösendes Ereignis:** `tools/call` mit Name `fm_portfolio_analysis_report` über den
  produktiven `/mcp`-Endpunkt.
- **Erwartete Wirkung:**
  1. `tools/list` enthält `fm_portfolio_analysis_report` mit korrektem Schema, Sicherheitsklasse
     lesend und Scope `(Reports, Lesen)`.
  2. Der parameterlose Aufruf liefert den vollständigen Bericht (alle sechs Bereiche).
  3. `sections` schränkt auf die dokumentierten Bereiche ein; `forceRefresh` (optional, Default
     `false`) nutzt denselben gemeinsamen Neuberechnungspfad.
  4. Numerische Gleichheit mit dem REST-Ergebnis (`GET /api/portfolio/analysis-report`) bei
     identischem Datenstand.
- **Berechtigungen:** ausschließlich lesender Reportzugriff `(Reports, Lesen)` — Konvention wie
  bestehende Report-/Analyse-Scopes. Kontexte ohne vollständige Sicht erhalten fail-closed
  klassifizierte Fehler (`Err_Mcp_ScopeDenied` bei fehlendem Scope,
  `Err_Mcp_ReportVisibilityRestricted` bei aktiven datensatzscharfen Einschränkungen), keine
  Teilberichte.
- **Test-Inversion:** Die Schritt-8-Nicht-Aufrufbarkeits-Tests
  (`McpPortfolioAnalysisReportPublicationTests`) werden umgekehrt zu Aktivierungsnachweisen:
  Entdeckbarkeit in `tools/list`, erfolgreicher Aufruf über die echte `/mcp`-Strecke,
  Berechtigungsdurchgriff (fehlender Scope → klassifizierter Fehler), numerische Gleichheit mit
  dem REST-Ergebnis.
- **Dokumentation:** `Docs/help/mcp-server/api.md`, `Docs/help/mcp-server/business-rules.md` und
  `Docs/planung/mcp-integration/scope-und-toolkatalog.md` werden von „vorbereitet/nicht
  registriert" auf den aktivierten Stand gezogen. Die Vertragsinhalte selbst
  (Eur-Suffix-Namensregel, fxQuality, sections/forceRefresh/Fehlerklassifikation) sind bereits
  verbindlich dokumentiert und bleiben unverändert gültig.

## Scope-Ausschlüsse

1. Keine neue Berechnungslogik (FIFO, Rendite, Cashflow, Depotentwicklung, FX bleiben im
   gemeinsamen Pfad) — reine Aktivierung.
2. Keine Vertragsänderung: Der abgenommene Schritt-8-Vertrag wird unverändert aktiviert
   (Owner-Einordnung: in der Pre-Release-Phase wären Vertragsänderungen zulässig, aber nicht
   gewünscht).
3. Keine UI-Änderung.
4. Keine produktive Verifikation gegen die Linux-Produktivinstallation in diesem Schritt —
   Nachweisumgebung ist die lokale Teststrecke (Integrationstests gegen die echte
   `/mcp`-Strecke des Test-Hosts).
5. Kein Push, kein PR, kein Branch-Wechsel — projektseitig geregelt.
6. Kein Closing-Keyword für #742 in Commits — das Closing erfolgt projektseitig beim Merge.

## Betroffene Klassen und Komponenten

- Geändert: `FinanceManager.Web/Extensions/McpServiceExtensions.cs` — DI-Registrierung von
  Descriptor (Singleton) und Handler (Scoped).
- Geändert: `FinanceManager.Web/Mcp/Tools/FmPortfolioAnalysisReportTool.cs` — Descriptor-Metadaten
  (Description ohne „nicht registriert"-Vorbehalt, `SinceVersion`-Veröffentlichungsmetainformation),
  XML-Dokumentation der Aktivierung.
- Unverändert: `McpPortfolioAnalysisReportProjection.cs`, Handler-Logik, Cachepfad.
- Geändert/invertiert: `FinanceManager.Tests.Integration/Mcp/McpPortfolioAnalysisReportPublicationTests.cs`.
- Unverändert weiterlaufend: `FinanceManager.Tests/Web/Mcp/Tools/FmPortfolioAnalysisReportToolTests.cs`
  (19 direkte Handler-/Projektionstests).
- Geändert: drei Dokumentationsdateien (siehe oben).

## Offene Fragen

Keine. Die Berechtigungszuordnung `(Reports, Lesen)` ist durch den abgenommenen Vertrag und die
Owner-Entscheidung in Issue #742 verbindlich. Die Katalogversionsfrage (`SinceVersion`) wird der
etablierten Konvention folgend entschieden und im Plan dokumentiert.
