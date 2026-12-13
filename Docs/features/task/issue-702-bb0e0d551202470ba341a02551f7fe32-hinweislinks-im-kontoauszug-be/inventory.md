# Inventur: Hinweislinks im Kontoauszug berücksichtigen PathBase nicht (Issue #702)

Bestandsaufnahme zur Anforderung [requirement.md](requirement.md). Faktenorientiert, ohne Implementierungsvorschläge im Detail; Dateiangaben mit Zeilennummern beziehen sich auf den aktuellen Commit-Stand.

## Kernthese der Aufnahme

Der Fehler entsteht **serverseitig** in `FinanceManager.Infrastructure/Statements/StatementDraftService.cs:2317`, wo der Hinweis `PRELIMINARY_POSTINGS_WILL_BE_REVERSED` mit einem **root-absoluten** Pfad `/list/postings/account/{accountId}` als Pipe-Segment in der Validierungsnachricht erzeugt wird. Dieser Pfad wird vom `ValidationResultPanel.razor` (Zeile 78–90) unverändert in ein `href` übernommen. Der Browser löst `href="/list/…"` stets gegen die Domain-Wurzel auf und ignoriert `<base href>` bzw. `PathBase` — genau die in `AGENT.md` dokumentierte Fehlerklasse, die bereits zweimal auftrat und durch den Guard-Test `RazorRootAbsolutePathTests` abgesichert werden sollte. **Der Guard erfasst diesen Fall nicht**, weil der String (a) in `FinanceManager.Infrastructure` liegt (der Guard scannt nur `FinanceManager.Web`) und (b) kein Attribut-/NavigateTo-Literal ist, sondern Nutzlast einer Pipe-codierten Nachricht.

## Detaildokumente

| Dokument | Inhalt |
|---|---|
| [inventory/validierungsfluss.md](inventory/validierungsfluss.md) | Erzeugung, Transport, Lokalisierung und Darstellung von `PRELIMINARY_POSTINGS_WILL_BE_REVERSED` inkl. DTO und Pipe-Format; Linkerzeugung im `ValidationResultPanel`; generischer Alternativpfad (`RelatedRecordKind`/`RelatedRecordId`); API-/MCP-Konsumenten |
| [inventory/querschnitt.md](inventory/querschnitt.md) | Repoweite Aufnahme root-absoluter interner URLs/Pfade (href/src/NavigateTo/fetch/url(), serverseitig erzeugte Pfade mit führendem `/`), Guard-Test-Abdeckung und -Lücken |
| [inventory/pathbase.md](inventory/pathbase.md) | `PathBase`/`<base href>`/`UsePathBase()`-Mechanik in Anwendung und Test-Setup |
| [inventory/tests.md](inventory/tests.md) | Bestehende Unit-/Integrations-/E2E-Testinfrastruktur für StatementDrafts, ValidationResultPanel, PathBase/Reverse-Proxy; Screenshots |
| [inventory/projektregeln.md](inventory/projektregeln.md) | Relevante Regeln aus `AGENT.md` und `.github/copilot-instructions.md` |

## Zusammenfassung der wichtigsten Befunde

1. **Fehlerquelle:** `StatementDraftService.cs:2317` bettet `/list/postings/account/{draft.DetectedAccountId.Value}` (führender Slash!) als zweites Pipe-Segment in `Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED` ein. Es ist die **einzige** Validierungsnachricht, die einen Pfad im Pipe-Format transportiert — alle anderen Segmente sind Fachtext-Parameter (Name, Datum).
2. **Darstellung:** `ValidationResultPanel.razor:83-90` erkennt genau diesen Nachrichtentyp, verlangt `parts[1].StartsWith("/")` und hängt `?back={aktuelleUrl}` an. Das Ergebnis wird als `href` ausgegeben (Zeile 33). Der `back`-Parameter selbst ist korrekt anwendungsrelativ (`ToBaseRelativePath`, Zeile 80).
3. **Generischer Alternativpfad existiert:** Dieselbe Nachricht trägt bereits `RelatedRecordKind="accounts"` und `RelatedRecordId=accountId` — das Panel würde daraus `card/accounts/{id}` (relativ!) bauen (Zeile 103). Der Pipe-Pfad hat jedoch Vorrang und verweist fachlich auf die **Buchungsliste** (`list/postings/account/…`), nicht auf die Kontokarte — das ist kein 1:1-Ersatz und berührt den offenen Punkt der Anforderung, ob das Listen-Ziel fachlich beabsichtigt ist.
4. **Korrekte Muster existieren im selben Codebestand:** ViewModels erzeugen Buchungslisten-Links relativ ohne führenden Slash, z. B. `BankAccountCardViewModel.cs:585` (`$"list/postings/account/{Id}"`), `ContactCardViewModel.cs:300`, `SavingsPlanCardViewModel.cs:900`, `SecurityCardViewModel.cs:396`.
5. **Guard-Lücke:** `RazorRootAbsolutePathTests` scannt nur `FinanceManager.Web` (`*.razor`, `*.cs`, `wwwroot/*.js|css`) auf Literal-Muster; Infrastruktur-Nutzlasten und dynamisch gebaute `href="@variable"` sind strukturell nicht abgedeckt (Details in `querschnitt.md`).
6. **Konsumenten des Pipe-Formats:** Das Pipe-codierte `Message`-Feld wird neben dem Panel auch in `StatementDraftEntriesListViewModel.cs:802`, `QuickEditTable.razor:161`, `BudgetImpactValidationPanel.razor:67` und `BudgetImpactSummaryPanel.razor:67` lokalisiert; MCP-Tools (`FmStatementDraftValidateTool`, `FmStatementDraftPrepareBookingTool`) geben `Message` roh in `untrusted_data` aus — API-/MCP-Konsumenten sehen also den rohen Pipe-String inkl. des Pfads. Eine Formatänderung hat Kompatibilitätsbedarf (offener Punkt der Anforderung bestätigt).
7. **Testlücke:** Es existiert **kein** Test, der die Erzeugung oder den Inhalt von `PRELIMINARY_POSTINGS_WILL_BE_REVERSED` assertiert (repoweite Suche in allen drei Testprojekten ohne Treffer). `ValidationResultPanelTests` deckt nur den generischen `RelatedRecord`-Pfad ab, nicht den Pipe-Pfad-Zweig.
8. **Testinfrastruktur ist vorhanden:** `PathBaseWebAppFixture` (E2E, `PathBase=/finance`), `PathBaseSmokePlaywrightTests` mit etabliertem Muster „href-Attribut relativ + browserseitige Auflösung innerhalb des Präfixes", `PreliminaryStatementDraftE2ETests` mit Seed-Hilfen für genau das Reproduktionsszenario, bUnit-basierte `ValidationResultPanelTests`. Screenshots sind in E2E möglich (`page.ScreenshotAsync`, Artefakt-Capture in `PlaywrightBrowserSession`, `LoginHandoffDashboardEvidence`).

## Offene Punkte der Anforderung — Befundlage

- **Plural „Hinweislinks":** Repoweit wurde nur **ein** Validierungshinweis mit eingebettetem Pfad gefunden (`PRELIMINARY_POSTINGS_WILL_BE_REVERSED`). Kein zweiter Link-Typ im Panel vorhanden; der generische `RelatedRecord`-Pfad ist bereits relativ und korrekt.
- **Linkziel Liste statt Einzelbuchung:** Der Server liefert als Ziel die Buchungsliste des Kontos (`list/postings/account/{id}`) — fachlich plausibel, da mehrere vorläufige Buchungen betroffen sein können; die `RelatedRecord`-Metadaten zeigen zusätzlich auf die Kontokarte. Klärungsbedarf bleibt bestehen.
- **Kompatibilität API/MCP:** Bestätigt relevant — das Format `Key|param…` ist vertraglich sichtbar (MCP `untrusted_data`, REST-JSON). Details in `validierungsfluss.md`.
- **Betroffene Version:** Nicht ermittelbar aus dem Repo; der String steht seit Einführung des Hinweises root-absolut im Code.
