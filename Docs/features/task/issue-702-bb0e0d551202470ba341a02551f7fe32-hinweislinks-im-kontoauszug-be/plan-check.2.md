# Plan-Check: Hinweislinks im Kontoauszug berücksichtigen PathBase nicht (Issue #702)

Status: Plan lückenhaft

Geprüft gegen `requirement.md`, `inventory.md` inkl. Detaildokumente, den aktualisierten `plan.md`, die archivierte erste Prüfung `plan-check.1.md`, `AGENT.md`, `.github/copilot-instructions.md` sowie den tatsächlichen Code- und Testbestand. Die drei Befunde aus `plan-check.1.md` sind erkennbar adressiert: `CHANGELOG.md` ist jetzt im Plan, der Guard-Scan ist projektweise verbindlich erweitert, und der reelle Kontoauszug soll nicht mehr über den Upload, sondern direkt in der Datenbank geseedet werden. Bei der erneuten Gesamtprüfung blieben jedoch drei kleinere, aber verbindlich zu korrigierende Mängel.

## Geprüfte Kriterien und Befunde

### 1. Technische Lösung unter PathBase und Root-Hosting — grundsätzlich korrekt

- Die Fehlerursache ist korrekt identifiziert: `FinanceManager.Infrastructure/Statements/StatementDraftService.cs:2317` erzeugt aktuell `Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED|/list/postings/account/{accountId}` mit führendem Schrägstrich; `FinanceManager.Web/Components/Shared/ValidationResultPanel.razor:86-88` verlangt diesen Schrägstrich und übernimmt den Wert in `href` (Zeile 33).
- Die geplante Korrektur auf ein relatives Ziel `list/postings/account/{accountId}` ist unter beiden Hosting-Formen fachlich und browserseitig richtig: Das dynamische `<base href>` aus `FinanceManager.Web/Components/App.razor` sorgt unter `/finance` für `/finance/list/postings/account/{id}` und bei Root-Hosting weiterhin für `/list/postings/account/{id}`.
- Die Zielroute existiert als `@page "/list/{Kind}/{SubKind?}/{Id?}"` in `FinanceManager.Web/Components/Pages/ListPage.razor`; dasselbe relative Routenmuster wird bereits in `BankAccountCardViewModel.cs` verwendet.
- Die geplante Whitelist-/Normalisierungslogik ist im Kern geeignet: exakte Buchungslistenroute akzeptieren, Legacy-`/list/…` normalisieren, absolute/protokoll-relative/fremde Ziele verwerfen und nicht auf die Kontokarte zurückfallen. Das schließt die durch das Aufweichen von `StartsWith("/")` entstehende Injection-Gefahr ausreichend ab.
- Die Rücknavigationskette ist real vorhanden: `ListPage.razor:101/157/220-223` liest und sanitisiert `back` und navigiert damit zurück. Der geplante anwendungsrelative `back`-Wert aus `NavigationManager.ToBaseRelativePath(...)` passt zu dieser Kette.

### 2. Tests, echter UI-Fluss, Screenshots, Sichtprüfung und Rücknavigation — weitgehend vollständig und realisierbar

- Der geplante E2E-Fluss ist kein reiner API-Test: Die Validate-Auslösung erfolgt über die echte Ribbon-Schaltfläche `#Validate`, der Link wird im Browser angeklickt, die browserseitige Auflösung wird per `a => a.href` geprüft, die Buchungsliste wird sichtbar erwartet und `#Back` soll zur Kontoauszugskarte zurückführen. Das erfüllt den tatsächlichen Abnahmebedarf.
- Die beiden benannten Screenshots `issue702-validation-warning-pathbase.png` und `issue702-postings-list-pathbase.png`, der Ablageort `TestResults/E2E/artifacts/` sowie die ausdrücklich geforderte menschliche oder delegierte Sichtprüfung in `test-results.md` sind ausreichend eingeplant. Der Artefaktpfad ist in den CI-Workflows vorhanden.
- Der Root-Hosting-Gegentest ist notwendig und korrekt eingeplant; er verhindert, dass die Korrektur nur unter `/finance` geprüft wird.
- Die verwendeten Infrastrukturen existieren: `PathBaseWebAppFixture` mit `PathBase=/finance`, `PlaywrightWebAppFixture`, bUnit-Paneltests, SQLite-/InMemory-Service-Tests und das E2E-Seeding-Präzedenz in `PreliminaryStatementDraftE2ETests.cs`.
- Kleine Implementierungsklarstellung ohne eigenständige Lücke: Die Root-E2E-Klasse muss dem bestehenden xUnit-Muster folgen und ebenfalls `[Collection(PlaywrightCollection.CollectionName)]` tragen; ein direkter Constructor-Inject von `PlaywrightWebAppFixture` ohne Collection-/Class-Fixture wäre nicht lauffähig.

### 3. DB-Seeding des reellen Kontoauszugs und vorläufiger Buchungsfluss — fachlich ausreichend

- Die Validate-Bedingung in `StatementDraftService.cs:2312-2319` ist unabhängig vom Upload-Weg: nicht-vorläufiger Entwurf, `DetectedAccountId` gesetzt und mindestens eine Bankbuchung mit `IsPreliminary && !ReversedByPostingId.HasValue` für dasselbe Konto.
- `StatementDraft` ist per Konstruktor standardmäßig `IsPreliminary = false` (`FinanceManager.Domain/Statements/StatementDraft.cs:34`); `SetDetectedAccount` und `AddEntry` sind öffentlich vorhanden. Das direkte DB-Seeding reicht daher aus, um die Warnung deterministisch auszulösen.
- Der vorläufige Fluss bleibt vollständig: vorläufigen Entwurf per API erzeugen, Eintrag per Batch-Update fachlich füllen, Kontakt setzen und buchen. Genau dieser Weg erzeugt die benötigte reale, unbediente vorläufige Buchung; der spätere reelle Entwurf muss für die Validate-Warnung nicht selbst gebucht werden.
- Der Verzicht auf den Upload-API-Weg ist richtig, weil er Parser- und Formatdetails in den Test zöge, ohne eine zusätzliche relevante Assertion zu liefern.

### 4. Guard-Umfang und Regex-Eingrenzung — jetzt weitgehend verbindlich und realistisch

- Der Scan aller fünf Produktivprojekte (`Domain`, `Application`, `Infrastructure`, `Shared`, `Web`) ist nun ausdrücklich verbindlich statt optional formuliert. Damit ist der erste Guard-Befund behoben.
- Die Begrenzung auf `Validation_…|`-Nutzlasten mit internen Routenpräfixen ist realistisch und vermeidet Fehlalarme bei erlaubten serverseitigen `Request.PathBase`-Pfaden, Routing-Deklarationen und externen API-Pfaden. Positive und negative Selbsttests sind eingeplant.
- Hinweis ohne eigene Lücke: Bei der Implementierung sollte der Dateiglob trotzdem explizit auf alle relevanten Quellträger festgelegt werden (mindestens `*.cs` und `*.razor` bzw. `*.razor.cs`, soweit in den Projekten vorhanden), damit die projektweite Scan-Zusage nicht versehentlich auf reine `*.cs`-Dateien eingeschränkt wird.

### 5. Pipe-, API- und MCP-Kompatibilität — Konzept tragfähig, aber ein faktischer Endpoint-Fehler im Plan

- Die Entscheidung, Schlüssel, Pipe-Segmentanzahl, Segmentreihenfolge und `RelatedRecord`-Felder stabil zu halten und nur den fehlerhaften Pfadwert zu korrigieren, ist eine vertretbare Minimaländerung. Die MCP-Tools reichen `Message` roh weiter bzw. parsen die Pipe-Segmente nicht; ein separater MCP-Endpunkttest ist daher nicht zwingend.
- Der geplante API-Vertragstest ist grundsätzlich die richtige Absicherung. Allerdings enthält der Plan einen falschen HTTP-Methodenaufruf; Details siehe Lücke 1.

### 6. Query-/Fragment-Sicherheit und Negative Cases — teilweise unzureichend verbindlich getestet

- Die geforderte Normalisierung deckt absolute URLs, protokoll-relative URLs und Nicht-Buchungslistenrouten ab; das ist die richtige Sicherheitsrichtung.
- Die Fragment-Behandlung ist zwar als Implementierungsanforderung benannt, aber nicht testseitig gepinnt. Außerdem müssen die Negativtests die reale DTO-Gestalt inklusive `RelatedRecordKind="accounts"`/`RelatedRecordId` verwenden, um tatsächlich zu beweisen, dass kein unzulässiger Fallback auf `card/accounts/{id}` erfolgt. Details siehe Lücke 3.

### 7. Versteckte offene Punkte und scopebeschränkende Annahmen — keine weiteren gefunden

- Die Pluralfrage ist durch die repoweite Suche ausreichend beantwortet: Nur diese eine Validierungsnachricht trägt derzeit einen internen Pfad.
- Das Linkziel `list/postings/account/{accountId}` ist durch das Soll-Verhalten der Anforderung selbst vorgegeben und keine unbestätigte Eigenentscheidung.
- Der bewusste Ausschluss von `WellKnownSettings.DefaultChangePasswordUrl` ist durch den engen Anforderungsscope gedeckt und transparent dokumentiert.
- Die API-sichtbare Änderung des Pfadwerts ist als bewusstes Restrisiko dokumentiert; angesichts des Akzeptanzkriteriums, dass interne Ziele nicht root-absolut ausgegeben werden, ist das keine versteckte Annahme.

## Lücken und Korrekturvorgaben

### Lücke 1: Der Plan nennt die Validate-API mit der falschen HTTP-Methode

In `plan.md:60` steht als Nachweisweg `POST /api/statement-drafts/{id}/validate`. Der tatsächliche Endpunkt ist jedoch `GET`: `FinanceManager.Web/Controllers/StatementDraftsController.cs:881-886` deklariert `[HttpGet("{draftId:guid}/validate")]`, und auch der interne Client verwendet `GetAsync` (`FinanceManager.Shared/ApiClient.StatementDrafts.cs:466-470`). Ein nach dem Planwortlaut geschriebener Vertragstest gegen POST würde scheitern, obwohl das Produktivverhalten korrekt ist.

**Korrekturvorgabe:** In den Akzeptanzszenarien und in der Testbeschreibung verbindlich `GET /api/statement-drafts/{id}/validate` nennen. Der Integrationstest soll die echte Validate-API über `StatementDrafts_ValidateAsync` bzw. einen expliziten GET aufrufen.

### Lücke 2: Die Release-Notes-Pflicht ist weiterhin nicht ausreichend konkret

Die Aufnahme von `CHANGELOG.md` ist behoben: `plan.md:219-223` verlangt jetzt zutreffend einen `## [Unreleased]`/`### Fixed`-Eintrag mit Issue-Verweis. Für `Docs/RELEASE_NOTES.md` steht dort aber weiterhin nur „im dort vorgesehenen Abschnitt". Die etablierte Projektkonvention bei nutzerwirksamen Änderungen und Bugfixes verlangt parallel einen englischen und einen deutschen Eintrag; die Datei enthält dafür die Sprachsektionen `## What's New` (`Docs/RELEASE_NOTES.md:7`) und `## Neuerungen` (`Docs/RELEASE_NOTES.md:40`). Der vergleichbare Bugfix-Commit `2561c2d0` für Issue #625 pflegte beide Sprachsektionen im selben Diff.

**Korrekturvorgabe:** Schritt 8 präzisieren: Der Bugfix ist in `Docs/RELEASE_NOTES.md` sowohl im aktuellen englischen Abschnitt „What's New" als auch im deutschen Abschnitt „Neuerungen" mit Issue-Bezug `(issue #702)`/`(Issue #702)` einzutragen. Die bereits geplante Diff-Sichtung soll ausdrücklich alle drei Stellen prüfen: englisch, deutsch und `CHANGELOG.md`.

### Lücke 3: Fragment-Handling und der Fallback-Negativnachweis sind nicht testverbindlich genug

Der Plan verlangt in `plan.md:89` und `plan.md:251`, Query-/Fragmentbestandteile zu erhalten und `back` vor einem Fragment korrekt einzufügen. Der einzige konkret geplante Query-Test (`PreliminaryWarning_WithExistingQuery_AppendsBackWithAmpersand`, `plan.md:151`) deckt aber nur eine vorhandene Query ohne Fragment ab. Damit kann eine fehlerhafte Implementierung wie `...#frag?back=...` oder ein verworfenes Fragment unbemerkt bleiben.

Zusätzlich ist für die Negativtests (`plan.md:152`) nicht verbindlich festgelegt, dass die realen `RelatedRecord`-Metadaten mitgeseedet werden. Ohne `RelatedRecordKind="accounts"` und `RelatedRecordId=accountId` würde auch eine fehlerhafte Implementierung grün, die bei ungültigem Pipe-Ziel still auf den generischen Kartenlink zurückfällt — genau dieser Fallback ist im Plan aber ausdrücklich verboten.

**Korrekturvorgaben:**

1. Einen bUnit-Test für ein Ziel mit Query und Fragment ergänzen, der die geplante Reihenfolge pinnt, z. B. `list/postings/account/{id}?x=1#details` → `list/postings/account/{id}?x=1&back={escapedCurrentUrl}#details`.
2. Für alle realistischen PRELIMINARY-Paneltests — insbesondere die externe/manipulierte-Payload-Negativtests — `RelatedRecordKind="accounts"` und `RelatedRecordId=accountId` setzen und assertieren, dass gar kein Anchor gerendert wird. Damit wird der verbotene Fallback auf `card/accounts/{id}` tatsächlich ausgeschlossen.

## Begründung der Gesamtbewertung

Der Plan ist in seiner zentralen technischen Richtung weiterhin belastbar: Die relative Linkerzeugung löst das PathBase-Problem korrekt, der fachliche Scope bleibt eng, die Seeding-Strategie ist realistisch, der echte UI-Fluss inklusive Link-Klick, Rücknavigation, Screenshots und Sichtprüfung ist vorhanden, und die drei früheren Hauptbefunde sind im Wesentlichen eingearbeitet. Trotzdem ist der Plan noch nicht vollständig frei von verbindlichen Fehlern: Er dokumentiert die Validate-API mit einer nicht existierenden POST-Methodenform, lässt die zweisprachige Release-Notes-Pflicht unbestimmt und pinnt einen explizit geforderten Fragment-/Fallback-Randfall nicht testseitig. Die Korrekturen sind klein und erfordern keine Neukonzeption; erst danach ist der Plan ohne zusätzliche Annahmen oder Nachklärungen vollständig umsetzbar.
