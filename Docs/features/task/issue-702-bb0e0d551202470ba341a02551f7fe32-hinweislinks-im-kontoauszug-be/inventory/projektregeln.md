# Relevante Projektregeln (AGENT.md, copilot-instructions.md)

## Aus `AGENT.md` — direkt einschlägig

1. **Regel „Interne Links und Assets niemals root-absolut referenzieren"** — die Kernregel dieser Aufgabe, wörtlich:
   > `href="/…"`, `src="/…"`, `NavigateTo("/…")`, `fetch("/…")`, `url(/…)` und `window.location`-Zuweisungen werden vom Browser stets gegen die Domain-Wurzel aufgelöst und ignorieren `<base href>` und `UsePathBase()`. Interne Ziele werden relativ angegeben (`href="list/accounts"`, `NavigateTo("card/contacts/{id}")`, `fetch("api/…")`); die Präfix-Auflösung übernimmt das dynamische `<base href>` aus `Request.PathBase` (`App.razor`). Ausnahmen: serverseitig erzeugte URLs mit explizitem `Request.PathBase` (z. B. `AuthenticationRedirectMiddleware`) sowie Routing-Deklarationen (`@page`, Endpoint-Mappings).
2. **Wiederholungsgefahr:** „Diese Fehlerklasse trat bereits zweimal auf (Fixes `0890dd16`/`23898593`/`0ba3b200`, Rückfall durch Redesign PR #591) — bei neuem oder umgebautem UI-Markup sind die genannten Stellen aktiv gegenzuprüfen; der Guard-Test `RazorRootAbsolutePathTests` lehnt root-absolute `href`/`src`-Literale in `*.razor` ab." — Der vorliegende Fehler entkam dem Guard über den Daten-Nutzlast-Vektor (s. `querschnitt.md`).
3. **Vorrang von Prozess- und Projektregeln:** Der vollständige lifecycle-Prozess (Subagenten-Delegation, Review-Schritte, Anwender-Einbindung bei offenen Punkten) hat Vorrang vor jeder Effort-/Geschwindigkeitsoptimierung.
4. **Benutzerbezug:** Serverseitige Filterung auf Besitzer — für diese Aufgabe nur randrelevant (Validierung läuft bereits owner-scoped, `ValidateAsync(…, ownerUserId, …)`).
5. **Backup-Regel:** Betrifft diese Aufgabe nicht (kein neues persistiertes Feld); bei einer DTO-Erweiterung von `DraftValidationMessageDto` ist analog zu beachten: neue Record-Parameter mit Default-Werten, damit Deserialisierung älterer Nutzlasten nicht bricht.
6. **UI-Texte:** Keine hartcodierten Strings; resx de/en — relevant falls Linktexte/Hinweise angepasst werden (aktuell `Validation_OpenRelatedRecord`).

## Aus `.github/copilot-instructions.md` — ausgewählt relevant

- §1: Bestandsaufnahme vor Neuerstellung, keine Duplikate (diese Inventur).
- §2.12/§7: i18n über resx, Fallback-Kette.
- §3: Testkonventionen (xUnit, AAA, Naming, XML-Doku, keine Thread.Sleep/async void/try-catch, InMemory-DB frisch pro Test, explizite feste Testdaten).
- §4.1 Blazor: Razor-Komponenten schlank, Logik in ViewModels/Services — die Linkziel-Erzeugung gehört konzeptionell nicht in Infrastruktur-Fachlogik; diese Richtlinie stützt den Befund, dass ein UI-Navigationspfad in `StatementDraftService` fehlplatziert ist (Schichtenverstoß: Infrastructure erzeugt Web-Routenwissen).
- §4.2 Web API: Controller dünn, DTO-Vertrag klar — relevant bei einer etwaigen strukturierten DTO-Erweiterung.
- §15: Einheitlichkeit der Bereiche — das Linkziel (Buchungsliste) folgt dem Standard-Routenschema `list/postings/account/{id}`.

## Verhaltensimplikationen für die Umsetzung (reine Ableitung, keine Entscheidung)

- Jede Lösung muss das Akzeptanzkriterium „Regressionssicherung" erfüllen — der bestehende Guard allein reicht nachweislich nicht; die Inventur benennt die Ebenen bUnit (`ValidationResultPanelTests`-Muster), Integration (ApiClient/MCP) und E2E (`PathBaseSmokePlaywrightTests`-Muster, Screenshots möglich).
- Offene Anforderungspunkte (Plural der Links, Listen- vs. Karten-Ziel, Format-Kompatibilität für API/MCP) sind nach AGENT.md-Prozessregel mit dem Anwender zu klären, bevor implementiert wird.
