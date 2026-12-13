# Plan-Check: Hinweislinks im Kontoauszug berücksichtigen PathBase nicht (Issue #702)

Status: Plan lückenhaft

Geprüft gegen `requirement.md`, `inventory.md` inkl. Detaildokumente, `plan.md`, `AGENT.md` und den tatsächlichen Code- bzw. Testbestand. Alle technischen Kernbehauptungen des Plans wurden per eigener Code-Recherche und teils empirisch verifiziert.

## Geprüfte Kriterien und Befunde

### 1. Behebt die Lösung den Bug unter PathBase und Root-Hosting wirklich? — Ja, verifiziert

- Fehlerquelle bestätigt: `FinanceManager.Infrastructure/Statements/StatementDraftService.cs:2317` erzeugt `Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED|/list/postings/account/{id}` root-absolut; `ValidationResultPanel.razor:86` verlangt sogar `parts[1].StartsWith("/")` und gibt den Wert unverändert als `href` aus (Zeile 33).
- Der Lösungsmechanismus ist korrekt: Ein relatives `href` (`list/postings/account/{id}?back=…`) wird vom Browser gegen das dynamische `<base href>` aus `Request.PathBase` aufgelöst — unter `/finance` entsteht `/finance/list/postings/account/…`, unter Root-Hosting `/list/postings/account/…`. Das ist genau die in `AGENT.md` geforderte Auflösung.
- Zielroute existiert: `ListPage.razor:1` deklariert `@page "/list/{Kind}/{SubKind?}/{Id?}"`, `list/postings/account/{id}` ist also eine gültige interne Route. Das identische relative Muster nutzt bereits `BankAccountCardViewModel.cs:585`.
- Rücknavigationskette ist real: `ListPage.razor:101/156/220` liest den `back`-Query-Parameter, sanitisiert ihn per `IsSameOriginUri` und navigiert relativ zurück — die Anwendungsrelativität des `back`-Werts (`ToBaseRelativePath`, ohne PathBase-Präfix) passt dazu, weil `NavigateTo` relativer Ziele gegen die BaseUri inkl. PathBase auflöst.

### 2. Pipe-Payload, Security-Normalisierung, Query/Fragment, Linkziel — korrekt und vollständig geplant

- Die Pipe-Nutzlast ist die **einzige** pfadtragende Validierungsnachricht repoweit (verifiziert per Suche in `FinanceManager.Infrastructure`/`Application`/`Domain`); die Plural-Frage der Anforderung ist damit faktisch beantwortet.
- Kein anderer Konsument hängt am führenden Schrägstrich: `StatementDraftEntriesListViewModel.cs:~800`, `QuickEditTable.razor`, `BudgetImpactValidationPanel.razor` und `BudgetImpactSummaryPanel.razor` lokalisieren das Pipe-Format nur; die resx-Texte (`Pages.de/en.resx:2850`) enthalten **keinen** `{0}`-Platzhalter — der Pfad ist nirgends sichtbarer Text. Die Planbehauptung „keine resx-Änderung nötig" ist korrekt.
- Die Whitelist-Normalisierung (exakt `list/postings/account/{guid}`, Ablehnung absoluter/protokoll-relativer/manipulierter Ziele, kein Fallback auf `card/accounts/{id}`) schließt die durch das Aufweichen von `StartsWith("/")` entstehende Injection-Lücke sauber; Query-/Fragment-Behandlung mit `?`/`&` und `Uri.EscapeDataString` ist vollständig spezifiziert und durch das Akzeptanzkriterium der Anforderung gedeckt.
- Linkziel-Entscheidung (Buchungsliste statt Einzelbuchung/Kontokarte) ist keine unbestätigte Eigenentscheidung: Die Anforderung selbst schreibt in den Soll-Verhalten/Akzeptanzkriterien `list/postings/account/{accountId}` verbindlich vor.

### 3. Querschnittsliste und Guard-Eingrenzung — vollständig, Eingrenzung sinnvoll

- Die Querschnittsliste ist vollständig: Alle per eigener Suche gefundenen verwandten Stellen (Pipe-Konsumenten, MCP-Tools `FinanceManager.Web/Mcp/Tools/FmStatementDraftValidateTool.cs`, positive Referenzmuster, erlaubte serverseitige `Request.PathBase`-Ausnahmen, `WellKnownSettings.cs`) sind eingeordnet.
- Der Guard wird korrekt auf `Validation_…|`-Nutzlasten mit internen Routenpräfixen eingegrenzt statt generisch alle `/`-Strings zu scannen; der geforderte Selbsttest mit positiven und negativen Pins verhindert Fehlalarme bei legitimen serverseitigen Pfaden und externen APIs (`NagerDate`).
- Kleinigkeit (unten als Lücke 2 aufgeführt): die Scan-Projektliste ist unverbindlich formuliert.

### 4. Testplanung — realistisch und vollständig

- Alle behaupteten Testinfrastrukturen existieren: `PathBaseWebAppFixture` (`PathBase=/finance`), `PlaywrightWebAppFixture`, bUnit-basierte `ValidationResultPanelTests` (inkl. `PagesStringLocalizer`-Muster und NavigationManager-Setup, das die geplanten href-Assertions exakt so zulässt), `FinanceManager.Tests/Statements/StatementDraftServiceTests.cs` mit pro Test frischer SQLite-InMemory-DB, Integrations-Seeding per `_factory.Services.CreateScope()` + `AppDbContext` (Präzedenzfall `ApiClientAccountsStatisticsTests.cs:60-62`).
- Der fachliche E2E-Fluss hat einen exakten Präzedenzfall: `PreliminaryStatementDraftE2ETests.cs` seedet Konto per `AccountsApiSeedHelper`, vorläufigen Entwurf per API, reellen Entwurf direkt in der DB und bucht beide — alle Plan-Schritte sind damit als machbar belegt. Auch der Upload-API-Weg hat Präzedenz (`CollectionAccountImportPlaywrightTests.cs:140` mit Multipart-Helfer in `BrowserApiHelper`).
- Ribbon-IDs stimmen: `Ribbon.razor:70` rendert `id="@item.Id"`, damit existieren `#Validate` und `#Back` als echte Selektoren.
- Echter Benutzerfluss, Klick auf den Link, Rücknavigation, browserseitige Auflösungs-Assertion (`a => a.href`), Root-Hosting-Gegentest, zwei benannte Screenshots und eine explizite menschliche/delegierte Sichtprüfung sind geplant — den Anforderungen vollumfänglich entsprechend. Der Artefaktpfad `TestResults/E2E/artifacts/` ist korrekt (verifiziert gegen `PlaywrightWebAppFixture.cs:624` und den CI-Upload-Step).

### 5. `AccountsApiSeedHelper`-Änderung — nötig, vertretbar, bricht keine Bestandstests

Verifiziert: `BrowserApiHelper` dokumentiert relative API-Pfade und ruft intern bereits `fetch('api/antiforgery')` relativ auf; das Literal `/api/accounts` in `CreateAccountAsync` wäre unter `<base href="/finance/">` root-absolut gegen die Domain-Wurzel aufgelöst und damit unter PathBase fehlerhaft (404, da die App nur unter dem Präfix gemountet ist). Die Umstellung auf `api/accounts` ist unter Root-Hosting resolution-neutral (`<base href="/">` → identische Ziel-URL) und der Helper wird erst nach dem Login auf einer App-Seite verwendet — kein Bestandstest bricht. Die Änderung ist testseitig korrekt begründet.

### 6. dotnet-test-Kommandos — empirisch verifiziert, passen zur Infrastruktur

Obwohl xunit.v3 auf Microsoft.Testing.Platform laut Microsoft-Dokumentation die VSTest-`--filter`-Syntax offiziell nicht unterstützt, wurde die Plankommando-Form **empirisch gegen dieses Repo verifiziert**:

- `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj -- --filter "FullyQualifiedName~RazorRootAbsolutePathTests"` → exakt 4/4 Tests der Klasse ausgeführt und bestanden (ohne Filter wären es >3000).
- `… --no-build -- --filter "FullyQualifiedName~ValidationResultPanelTests|FullyQualifiedName~RazorRootAbsolutePathTests"` → exakt 6/6 (4 + 2), die `|`-Oder-Verknüpfung funktioniert also ebenfalls.
- Die Vollsuite-Kommandos mit `--filter-not-trait` nach `--` entsprechen exakt der CI-Syntax (`staging-ci.yml`/`pr-staging-ci.yml`).

### 7. Dokumentations-/Release-Notes-Verhalten — **Lücke gefunden** (siehe unten)

### 8. Scope-Ausschlüsse und offene Punkte — sauber, keine versteckten Punkte

- Der Ausschluss von `WellKnownSettings.DefaultChangePasswordUrl = "/change-password"` ist durch den Anforderungsscope („ausschließlich die Navigation über den Hinweislink") gedeckt, transparent dokumentiert und als mögliche Folgeaufgabe markiert — kein versteckter Punkt, keine erforderliche Anwender-Einbindung, weil eine Korrektur den Anforderungsscope verletzen würde.
- Die übrigen in der Anforderung offenen Punkte sind entweder faktisch beantwortet (Plural, Kompatibilität — MCP/REST reichen `Message` roh weiter, das Format bleibt stabil) oder durch die Anforderung selbst entschieden (Linkziel). Die Legacy-Toleranz des Panels ist strenggenommen für same-version-Server/UI nicht zwingend nötig (Validierungsnachrichten sind transient, nicht persistiert), aber klein, defensiv und gutgetestet — kein Hindernis.

## Gefundene Lücken mit Korrekturvorgaben

### Lücke 1 (weicht von der Projektkonvention ab, muss korrigiert werden): `CHANGELOG.md` fehlt in der Dokumentationsplanung

Der Plan (Abschnitt „Umsetzungsreihenfolge", Schritt 8) sieht nur `Docs/RELEASE_NOTES.md` vor. Die etablierte Projektkonvention für Bugfixes verlangt jedoch **beide** Artefakte: die Root-`CHANGELOG.md` (Keep-a-Changelog-Format mit aktivem `## [Unreleased]`-Abschnitt) wird bei jedem Issue-commit mitgepflegt — Nachweis an zwei vergleichbaren Bugfix-Commits: `2561c2d0` (Issue #625: „RELEASE_NOTES.md + CHANGELOG.md ergänzt", beide Dateien im Diff) und `1bbe104f` (Issue #628: „RELEASE_NOTES.md + CHANGELOG.md + Hilfe-Doku ergänzt").

**Korrekturvorgabe:** Plan-Schritt 8 um einen expliziten Eintrag in `CHANGELOG.md` unter `[Unreleased]` (passende Kategorie „Fixed") ergänzen: Kurzbeschreibung des Bugs und der Korrektur mit Issue-Verweis `(Issue #702)`, analog den vorhandenen Einträgen.

### Lücke 2 (klein): Guard-Scan-Umfang unverbindlich formuliert

Der Plan schreibt „mindestens `FinanceManager.Infrastructure`; **sinnvoll auch** `FinanceManager.Application`, `FinanceManager.Domain`, `FinanceManager.Shared` und `FinanceManager.Web`". „Sinnvoll auch" ist keine verbindliche Festlegung — die Implementierung könnte den Scan legitim auf Infrastructure allein beschränken, obwohl die Pipe-Nutzlasten konzeptuell auch in anderen Produktivprojekten entstehen könnten (z. B. `FinanceManager.Web` selbst, wo ViewModels Validierungsstrings erzeugen).

**Korrekturvorgabe:** Den Scan-Umfang verbindlich festlegen: alle Produktivprojekte (`Domain`, `Application`, `Infrastructure`, `Shared`, `Web`) scannen, da die Regex ohnehin eng auf das `Validation_…|/…`-Muster eingegrenzt ist und der negative Selbsttest Fehlalarme ausschließt — der Mehraufwand ist null, die Lücke bei Verzicht aber real.

### Hinweis (keine Lücke, Robustheitsempfehlung): E2E-Seeding des reellen Kontoauszugs

Der Plan erzeugt den reellen Kontoauszug „per Upload-API". Das ist machbar (Präzedenz `CollectionAccountImportPlaywrightTests`), zieht aber eine Parser-/Format-Abhängigkeit in den Test (benötigte CSV-Struktur, IBAN-Erkennung). Der näherliegende Präzedenzfall für exakt dieses Szenario (`PreliminaryStatementDraftE2ETests.cs:152-158`) seedet den reellen Entwurf direkt in der Datenbank — deterministischer und mit weniger beweglichen Teilen. **Vorgabe:** Im Seed-Helfer den direkten DB-Weg als Standard wählen; Upload nur verwenden, wenn er ohnehin für eine andere Assertion benötigt wird.

## Begründung der Gesamtbewertung

Der Plan ist technisch ungewöhnlich gut abgesichert: Die Kernlösung ist korrekt und vollständig verifiziert, die Kompatibilitätsabwägung (Pipe-Format stabil, nur Pfadwert korrigiert, Panel legacy-tolerant) ist schlüssig, die Querschnittsliste deckt alle tatsächlich existierenden Stellen ab, und die Testplanung inklusive E2E-Benutzerfluss, Screenshots, Sichtprüfung und Rücknavigation erfüllt die Abnahmeanforderungen vollständig. Auch die testseitige Helper-Änderung und die dotnet-test-Kommandos wurden als korrekt nachgewiesen. Dennoch ist der Plan nicht vollständig: Er übernimmt die dokumentierte Projektkonvention zur `CHANGELOG.md`-Pflicht bei Bugfixes nicht (Lücke 1, ein explizit gefordertes Prüfkriterium) und lässt den Guard-Umfang unverbindlich (Lücke 2). Beide Korrekturen sind klein und ohne Neukonzeption einzuarbeiten; danach ist der Plan ohne weitere fachliche Klärung umsetzbar.
