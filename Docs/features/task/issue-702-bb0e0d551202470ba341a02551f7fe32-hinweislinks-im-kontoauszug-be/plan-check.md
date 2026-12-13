# Plan-Check: Hinweislinks im Kontoauszug berücksichtigen PathBase nicht (Issue #702)

Status: Plan vollständig

Geprüft mit frischem Blick gegen `requirement.md`, `inventory.md` inkl. Detaildokumente, den aktuellen `plan.md`, die archivierten Prüfungen `plan-check.1.md`/`plan-check.2.md`, `AGENT.md` sowie den tatsächlichen Code- und Testbestand. Alle Befunde der beiden Vorprüfungen wurden nachverfolgt und sind korrekt im Plan nachgearbeitet.

## Geprüfte Kriterien und Befunde

### 1. Korrektheit der Lösung, keine verbliebenen falschen API-/HTTP-Annahmen — bestanden

- Fehlerquelle gegen den Code verifiziert: `FinanceManager.Infrastructure/Statements/StatementDraftService.cs:~2317` erzeugt weiterhin `Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED|/list/postings/account/{id}` root-absolut; `ValidationResultPanel.razor` verlangt in `BuildRelatedRecordUrl` tatsächlich `parts[1].StartsWith("/")` und übernimmt den Wert direkt als href. Die geplante Minimaländerung (relatives Segment + legacy-tolerante, whitelist-basierte Normalisierung im Panel) löst das Problem unter `/finance` und Root-Hosting korrekt über das dynamische `<base href>`.
- Die frühere Lücke 1 aus `plan-check.2.md` (falsche POST-Annahme) ist vollständig behoben: `plan.md:60`, `plan.md:107` und `plan.md:171-173` nennen den Endpunkt nun ausdrücklich und mehrfach als HTTP-**GET** (`[HttpGet("{draftId:guid}/validate")]`, verifiziert in `StatementDraftsController.cs:881`) samt clientseitigem `GetAsync` und verbieten explizit einen POST-Aufruf.
- Keine weiteren falschen HTTP-/API-Annahmen gefunden: Die Behauptungen zu MCP-Rohweitergabe, Pipe-Lokalisierung in den vier weiteren Konsumenten und RelatedRecord-Semantik wurden bereits in `plan-check.1.md` codeverifiziert und sind im Ist-Zustand unverändert zutreffend.

### 2. Testabdeckung (Unit, bUnit, Integration, E2E, Screenshot, Sichtprüfung) — bestanden

- Unit-Tests für die Nutzlast (positiv und bereits-storniert-Negativfall), bUnit-Tests inklusive Fragment-Pinning und verbindlichem Fallback-Negativnachweis mit realen RelatedRecord-Metadaten, erweiterter Guard mit Selbsttest, API-Vertragstest über den echten GET-Endpunkt sowie zwei E2E-Tests (PathBase `/finance` und Root) mit echtem Ribbon-Klick `#Validate`, Link-Klick, browserseitiger Auflösungs-Assertion, `#Back`-Rückweg, zwei benannten Screenshots und explizit geforderter menschlicher/delegierter Sichtprüfung sind konkret und vollständig eingeplant.
- Die frühere Lücke 3 aus `plan-check.2.md` ist präzise behoben: `PreliminaryWarning_WithQueryAndFragment_AppendsBackBeforeFragment_AndPreservesFragment` pinnt exakt das geforderte Reihenfolge-Beispiel, und der Negativtest schreibt verbindlich `RelatedRecordKind="accounts"`/`RelatedRecordId` samt Abwesenheits-Assertion jedes Anchors und explizitem Ausschluss des `card/accounts/`-Fallbacks vor.
- Alle referenzierten Infrastrukturen existieren repoweit: `PreliminaryStatementDraftE2ETests.cs` (Seeding-Präzedenz), `PathBaseWebAppFixture`/`PathBaseCollection` (verifiziert u. a. in `LoginHandoffPathBasePlaywrightTests.cs`), `AccountsApiSeedHelper.cs`, `BrowserApiHelper.cs`, `FinanceManager.Tests.Integration/ApiClient/` als Zielort und `TestResults/E2E/artifacts/` als CI-Artefaktpfad.

### 3. Release-/Changelog-Konvention — bestanden

- Die frühere Lücke 2 aus `plan-check.2.md` ist behoben: `plan.md:220-226` verlangt verbindlich alle drei Artefaktstellen — englischer `## What's New`-Eintrag, deutscher `## Neuerungen`-Eintrag (beide Sektionen existieren verifiziert in `Docs/RELEASE_NOTES.md:7`/`:40`) und `CHANGELOG.md` unter `## [Unreleased]`/`### Fixed` (verifiziert vorhanden: `CHANGELOG.md:9`/`:71`) — jeweils mit Issue-Bezug, Beispielwortlaut, Diff-Verifikation aller drei Stellen und dem Closing-Keyword `Fixes #702` gemäß den globalen Commit-Regeln.

### 4. Guard-Umfang, Sicherheit und Kompatibilität — bestanden

- Der Scan aller fünf Produktivprojekte ist jetzt ausdrücklich verbindlich (nicht mehr „sinnvoll auch"), die Regex-Eingrenzung auf `Validation_…|`-Nutzlasten mit internen Routenpräfixen vermeidet Fehlalarme bei erlaubten `Request.PathBase`-Pfaden und externen APIs, und positive/negative Selbsttest-Pins sind eingeplant.
- Sicherheitsaspekte sind vollständig adressiert: Whitelist der exakten Buchungslistenroute, Ablehnung absoluter/protokoll-relativer/manipulierter Ziele, kein stiller Kartenlink-Fallback, korrekte `?`/`&`/Fragment-Behandlung und `Uri.EscapeDataString`-Kodierung.
- Kompatibilität ist schlüssig abgewogen: Pipe-Format, Segmentanzahl/-reihenfolge und RelatedRecord-Felder bleiben stabil; nur der fehlerhafte Pfadwert wird korrigiert; das Panel versteht zusätzlich das Legacy-Format. Der bewusst akzeptierte kleine Vertragswertewandel ist als Restrisiko transparent dokumentiert.

### 5. Seed-/Browser-Strategie — bestanden

- Das zweistufige Seeding-Modell ist realistisch und hat einen exakten Präzedenzfall: vorläufige Buchung über den vollständigen fachlichen API-/Buchungsfluss (notwendig, weil nur eine real gebuchte unbediente vorläufige Buchung die Bedingung auslöst), reeller Entwurf direkt per `AppDbContext`/`SetDetectedAccount`/`AddEntry` in der isolierten Test-DB — deterministisch und ohne unnötige CSV-/Parser-Abhängigkeit. Die Validate-Auslösung selbst bleibt ein echter UI-Benutzerfluss.
- Die testseitige Umstellung von `AccountsApiSeedHelper.CreateAccountAsync` auf den dokumentierten relativen Pfad `api/accounts` ist korrekt begründet und in `plan-check.1.md` als bruchsicher für Bestandstests verifiziert worden.

### 6. Versteckte offene Punkte und Scope-Ausschlüsse — keine gefunden

- Die Plural-Frage („Hinweislinks") ist repoweit beantwortet (nur diese eine pfadtragende Validierungsnachricht), das Linkziel ist durch das Soll-Verhalten der Anforderung selbst vorgegeben, und der Ausschluss von `WellKnownSettings.DefaultChangePasswordUrl` ist durch den engen Anforderungsscope („ausschließlich die Navigation über den Hinweislink") gedeckt und transparent als mögliche Folgeaufgabe markiert — kein nicht akzeptabler Scope-Ausschluss.
- Projektregeln gemäß `AGENT.md` sind eingehalten: keine resx-/EF-/Backup-/Enum-Änderung nötig (korrekt begründet), keine neuen root-absoluten internen Ziele, Verifikationsplan mit CI-konformer `dotnet test … -- --filter`-Syntax und Baseline-Regelung für bekannte E2E-Vorfehler.

## Nicht blockierende Hinweise (Implementierungsdetails, keine Lücken)

1. Beim Guard sollte der Dateiglob explizit alle relevanten Quellträger (`*.cs`, `*.razor`, ggf. `*.razor.cs`) der fünf Projekte umfassen, damit die projektweite Scan-Zusage nicht versehentlich auf `*.cs` eingeschränkt wird — der Plan lässt das Glob-Detail bewusst der Implementierung.
2. Die Root-Hosting-E2E-Klasse muss dem xUnit-Muster der bestehenden Suite folgen (Collection-/Class-Fixture für `PlaywrightWebAppFixture` analog zur PathBase-Klasse); der Plan nennt das Collection-Attribut nur für die PathBase-Variante, die Fixture-Architektur erzwingt es aber ohnehin in der Implementierung.
3. Optional: Beim DB-Seeding des reellen Entwurfs in den E2E-Tests ist auf einen fachlich gültigen Minimal-Eintrag (Kontakt-/Betragspflichten der `AddEntry`-Signatur) zu achten — eine reine Implementierungskleinigkeit, die der Präzedenzfall `PreliminaryStatementDraftE2ETests.cs` bereits vorgibt.

## Begründung der Gesamtbewertung

Alle drei Befunde aus `plan-check.2.md` (falsche HTTP-Methode, unspezifische Release-Notes-Pflicht, fehlendes Fragment-/Fallback-Testpinning) sind verbindlich und korrekt im Plan nachgearbeitet; ebenso die Befunde aus `plan-check.1.md` (CHANGELOG-Pflicht, verbindlicher Guard-Umfang, DB-Seeding statt Upload). Die technische Kernthese wurde erneut gegen den aktuellen Code verifiziert und ist korrekt, die Testplanung ist auf allen Ebenen (Unit, bUnit, Guard, Integration, E2E, Screenshots, Sichtprüfung) konkret und mit existierender Infrastruktur realisierbar, Release-/Changelog-Konvention ist präzise festgelegt, und es verbleiben keine versteckten offenen Punkte oder unzulässigen Scope-Ausschlüsse. Der Plan ist ohne weitere fachliche Nachklärungen umsetzbar.
