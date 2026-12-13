# Umsetzungsplan: Hinweislinks im Kontoauszug berücksichtigen PathBase nicht (Issue #702)

Basisbranch: `staging`  
Eingaben: `requirement.md`, `inventory.md` und die Detailinventuren unter `inventory/`  
Ziel dieser Planung: den vorhandenen Hinweislink auf die Buchungsliste eines Kontos unter Reverse-Proxy-/`PathBase`-Hosting und unter Root-Hosting zuverlässig anwendungsintern zu machen, ohne den fachlichen Validierungs-, Buchungs- oder Stornierungsprozess zu verändern.

## Kernthese und gewählte Lösung

Der Fehler entsteht in `FinanceManager.Infrastructure/Statements/StatementDraftService.cs` (aktuell um Zeile 2317): Die Validierungsnachricht `PRELIMINARY_POSTINGS_WILL_BE_REVERSED` transportiert das Linkziel als zweites Pipe-Segment mit führendem Schrägstrich (`/list/postings/account/{accountId}`). `FinanceManager.Web/Components/Shared/ValidationResultPanel.razor` (aktuell Zeilen 78–90) verlangt diesen führenden Schrägstrich sogar und gibt den Pfad unverändert als dynamisches `href` aus (Zeile 33). Der Browser löst ein solches root-absolutes `href` immer gegen die Domain-Wurzel auf und ignoriert das dynamische `<base href>` aus `Request.PathBase`.

Die risikoärmste korrekte Lösung ist:

1. Die Infrastruktur erzeugt denselben Pipe-Schlüssel und dasselbe zweite Pipe-Segment weiterhin, aber als **anwendungsrelative** Route `list/postings/account/{accountId}` ohne führenden Schrägstrich.
2. `ValidationResultPanel` akzeptiert das neue relative Format und normalisiert zusätzlich das bisherige Legacy-Format mit einem führenden Schrägstrich auf dieselbe relative Ausgabe. Es validiert das Ziel gegen die bekannte interne Buchungslistenroute, statt beliebige Pipe-Inhalte als URL zu übernehmen.
3. `RelatedRecordKind="accounts"` und `RelatedRecordId=accountId` bleiben unverändert erhalten. Das DTO wird nicht erweitert, positional verändert oder in seinem Pipe-Vertrag umgebaut.
4. Das gerenderte `href` ist immer relativ. Die Browser-Auflösung übernimmt das vorhandene dynamische `<base href>`: unter `/finance` entsteht `/finance/list/postings/account/{accountId}`, unter Root-Hosting weiterhin `/list/postings/account/{accountId}`.

Eine strukturierte DTO-Erweiterung oder ein vollständiger Ersatz des Pipe-Parameters ist **nicht** geplant: Das Pipe-Format `Key|param…` ist bereits über REST und MCP sichtbar, wird an mehreren UI-Stellen lokalisiert und soll aus Kompatibilitätsgründen nicht unnötig gebrochen werden. Die einzige beabsichtigte Vertragsänderung ist die Korrektur des UI-internen Pfadwertes von root-absolut zu anwendungsrelativ; Anzahl, Reihenfolge und Bedeutung der Pipe-Segmente sowie die RelatedRecord-Felder bleiben gleich.

### Bewertete Alternativen

| Alternative | Bewertung | Entscheidung |
|-------------|-----------|--------------|
| Nur im `ValidationResultPanel` den führenden Schrägstrich entfernen, die Infrastruktur unverändert lassen | Maximal wire-kompatibel, aber die Anwendung erzeugt weiterhin eine root-absolute interne Route als Nutzlast. Die Regressionssicherung für die Infrastruktur-Nutzlast und der projektweite Grundsatz gegen root-absolute interne Ziele wären nicht erfüllt. | Abgelehnt |
| Neues strukturiertes Linkziel-Feld im `DraftValidationMessageDto` | Architekturell sauberer, erweitert aber den API-Vertrag für genau einen Spezialfall, verlangt Default-/Kompatibilitätsregeln und lässt die vorhandene Pipe-Nutzlast trotzdem weiter bestehen. | Abgelehnt, weil für diesen Bugfix unnötig und nicht risikoärmer |
| Link im Panel allein aus `RelatedRecordKind="accounts"`/`RelatedRecordId` ableiten | Vermeidet Nutzung des Pipe-Pfads im UI, ignoriert aber den vorhandenen Vertragsinhalt und kollidiert mit der dokumentierten Kartenrouten-Semantik der RelatedRecord-Felder; die Infrastruktur-Nutzlast bliebe zusätzlich unkorrigiert. | Abgelehnt |
| Pipe-Form und RelatedRecord-Felder beibehalten, Pfadwert relativ erzeugen und im Panel legacy-tolerant normalisieren | Kleinste fachlich korrekte Änderung; keine Schemaänderung, keine zusätzliche Konsumentenlogik, UI-Route bleibt explizit die Buchungsliste. | **Gewählt** |

## Fachlicher Scope

| Feld | Verbindliche Festlegung |
|------|--------------------------|
| Verarbeitungseinheit | Die Validierung eines **nicht vorläufigen** Kontoauszug-Entwurfs (`StatementDraft`) mit erkanntem Bankkonto (`DetectedAccountId`). Verarbeitet wird jeweils ein Entwurf bzw. bei Entry-Validierung dessen Entwurfskontext; die vorliegende Änderung betrifft nur die allgemeine, entwurfsbezogene Validierungsnachricht mit `EntryId == null`. |
| Auslösende Ereignisse | Primär: Der Benutzer öffnet die Kontoauszugskarte und startet die Ribbon-Aktion „Prüfen“/„Validate“. Dieselbe serverseitige Nachricht kann zusätzlich beim Buchen mit Warnungen im selben `ValidationResultPanel` erscheinen; dieser zweite Anzeigezyklus profitiert automatisch von derselben Korrektur, wird aber nicht fachlich verändert. |
| Fachliche Bedingung | Mindestens eine vorläufige Bankbuchung desselben Kontos existiert und ist noch nicht storniert (`IsPreliminary && !ReversedByPostingId.HasValue`). Diese Bedingung bleibt unverändert. |
| Erwartete Wirkung | Im Validierungspanel erscheint weiterhin derselbe lokalisierte Warnhinweis. Der zugehörige Link öffnet zuverlässig die **Buchungsliste des Kontos** unter `list/postings/account/{accountId}` — nicht eine Einzelbuchung und nicht die Kontokarte. Der Link bleibt sowohl unter einem konfigurierten Unterpfad wie `/finance` als auch bei Root-Hosting innerhalb der FinanceManager-Anwendung. |
| Umgang mit noch nicht vorhandenen Objekten | Ist kein Konto erkannt, existiert keine unbediente vorläufige Buchung oder wurde sie bereits storniert, wird — wie bisher — keine solche Warnung und damit kein solcher Link erzeugt. Existiert die Zielentität erst beim späteren Klick nicht mehr, greift das vorhandene Fehler-/NotFound-Verhalten der Zielseite; dafür wird keine neue Fachlogik eingeführt. Ist die Linknutzlast beschädigt, extern oder nicht als interne Buchungslistenroute erkennbar, rendert das Panel keinen klickbaren Link; der Warnhinweis selbst bleibt sichtbar. |
| Linkziel | Verbindlich `list/postings/account/{accountId}`. Damit ist die in der Ausgangsfrage offene Zielklärung entschieden: Die Liste ist fachlich korrekt, weil mehrere vorläufige Buchungen betroffen sein können. Der generische RelatedRecord-Fallback auf `card/accounts/{accountId}` ist **kein** Ersatzziel für diesen Hinweis. |
| Query-/`back`-Parameter | Der `back`-Wert bleibt anwendungsrelativ und wird weiterhin mit `Uri.EscapeDataString` kodiert angehängt. Bereits im Ziel vorhandene Query-Parameter dürfen nicht verworfen werden; `back` wird mit `?` oder `&` korrekt ergänzt. |

### Bewusste Scope-Ausschlüsse

| # | Ausschluss | Begründung / Status |
|---|------------|---------------------|
| 1 | Keine Änderung an der fachlichen Buchungs-, Stornierungs- oder Validierungsbedingung | Expliziter Scope der Anforderung; die vorhandene Stornierungslogik ist durch bestehende Tests abgedeckt und nicht fehlerhaft. |
| 2 | Keine Änderung der Warnungstexte, Übersetzungen, Icons, Ribbon-Gruppen oder Panel-Sichtbarkeitsregeln | Der gemeldete Fehler betrifft nur die Navigation des Links. Da keine neuen UI-Texte entstehen, ist keine resx-Änderung nötig. |
| 3 | Keine DTO-Schemaänderung und keine neue strukturierte Linkziel-Übergabe | Die Pipe-Struktur und RelatedRecord-Felder sind ein de-facto-Vertrag für REST-/MCP-Konsumenten. Die risikoarme Entscheidung ist die Beibehaltung dieses Formats. |
| 4 | Keine generische URL-Infrastruktur und keine breite Refaktorierung sämtlicher dynamischer `href`-Erzeuger | Für dieses Issue reicht die spezifische, sichere Behandlung der einzigen bekannten pfadtragenden Validierungsnachricht. Ein größerer Umbau wäre unverhältnismäßig. |
| 5 | Keine Korrektur des separat beobachteten `DefaultChangePasswordUrl = "/change-password"` in `WellKnownSettings` | Diese Stelle betrifft einen konfigurierbaren Redirect-/Well-known-Endpunkt und nicht den Hinweislink. Sie ist durch den Anforderungsscope („ausschließlich die Navigation über den Hinweislink“) ausgeschlossen und sollte bei Bedarf als eigene Aufgabe bewertet werden. |
| 6 | Keine EF-Migration, keine Backup-Erweiterung, keine Enum-Erweiterung | Es wird kein persistiertes Feld, keine Entität und kein Enum-Mitglied hinzugefügt. |

## Akzeptanzszenarien

| # | Szenario | Auslöser / Ausgangszustand | Vollständiger Prüfpfad | Sichtbare bzw. messbare Wirkung | Nachweis |
|---|----------|-----------------------------|------------------------|----------------------------------|----------|
| 1 | **Happy Path unter Reverse-Proxy `/finance`** | Benutzer ist angemeldet; ein Bankkonto besitzt gebuchte, noch nicht stornierte vorläufige Buchungen; anschließend liegt ein nicht vorläufiger Kontoauszug für dasselbe Konto als Entwurf vor | Benutzer öffnet `/finance/card/statement-drafts/{draftId}` und klickt die echte Ribbon-Aktion `Validate` | Das Validierungspanel zeigt den unveränderten Warnhinweis und einen Link. Das href-Attribut beginnt mit `list/postings/account/` und **nicht** mit `/`. Die browserseitig aufgelöste URL beginnt mit `{server}/finance/list/postings/account/`. | Neuer Playwright-E2E-Test unter `PathBaseWebAppFixture`; Screenshot des Panels |
| 2 | **Link-Klick und Rückweg unter `/finance`** | Wie Szenario 1; Panel und Link sind sichtbar | Benutzer klickt den Link und danach die Zurück-Aktion der Buchungsliste | Der Browser landet auf `/finance/list/postings/account/{accountId}?…`, die Buchungsliste ist sichtbar. Der erhaltene `back`-Parameter führt innerhalb der Anwendung zurück nach `/finance/card/statement-drafts/{draftId}`; kein Request verlässt das `/finance`-Präfix. | Derselbe E2E-Test; Screenshot der geöffneten Buchungsliste |
| 3 | **Root-Hosting bleibt funktionsfähig** | Gleiche fachliche Datenlage ohne konfigurierten `PathBase` | Benutzer öffnet die Entwurfskarte, prüft, klickt den Link | Derselbe relative href-Wert wird vom Browser gegen `/` aufgelöst und erreicht `/list/postings/account/{accountId}`. Es entsteht kein unerwartetes `/finance`-Präfix. | Root-Hosting-Playwright-Test mit expliziter browserseitiger Auflösungs-Assertion; bUnit pinnt zusätzlich den relativen href |
| 4 | **Keine vorläufige unbediente Buchung** | Nicht vorläufiger Entwurf ohne erkanntes Konto, ohne vorläufige Buchung oder nur mit bereits stornierten vorläufigen Buchungen | `ValidateAsync` wird auf Service-Ebene ausgeführt | Keine Nachricht mit Code `PRELIMINARY_POSTINGS_WILL_BE_REVERSED`; kein Link; keine Änderung an anderen Validierungsergebnissen | Service-Unit-Tests |
| 5 | **Kompatibilität der Infrastruktur-Nutzlast** | Positive Validierungsbedingung | `GET /api/statement-drafts/{draftId}/validate` (der Endpunkt ist verbindlich ein HTTP-GET: `[HttpGet("{draftId:guid}/validate")]` in `StatementDraftsController.cs`; clientseitig `ApiClient.StatementDrafts_ValidateAsync` mit `GetAsync`) bzw. Serviceaufruf | `Message` hat weiterhin die Form `Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED\|list/postings/account/{accountId}` mit genau zwei Pipe-Segmenten; `RelatedRecordKind` ist weiterhin `accounts`, `RelatedRecordId` die Konto-Id. Kein Segment beginnt root-absolut mit `/list/…`. | Service-Unit-Test und API-Integrationstest |
| 6 | **Legacy-/Sicherheitsverhalten im Panel** | Die Nachricht enthält das alte root-absolute Segment `/list/postings/account/{id}` oder eine manipulierte/externe URL | bUnit rendert `ValidationResultPanel` direkt | Legacy-interne Ziele werden relativ normalisiert. Protokoll-relative, externe, nicht zur Buchungslistenroute passende oder ungültige Ziele erzeugen keinen klickbaren Link. | Erweiterte `ValidationResultPanelTests` |
| 7 | **Query- und Fragment-Zusammensetzung** | Das Pipe-Ziel enthält zukünftig eine eigene Query und/oder ein Fragment | bUnit rendert die Nachricht | Vorhandene Query-Parameter bleiben erhalten; `back` wird mit `&` statt einem zweiten `?` ergänzt und bleibt korrekt kodiert. Bei einem Ziel mit Fragment wird `back` **vor** dem Fragment ergänzt, und das Fragment bleibt vollständig erhalten (z. B. `list/postings/account/{id}?x=1#details` → `list/postings/account/{id}?x=1&back={escapedCurrentUrl}#details`). | bUnit-Tests |
| 8 | **Regressionsschutz gegen root-absolute Validierungspfade** | Zukünftige Änderung erzeugt erneut `Validation_…\|/list/…` o. ä. | Unit-Test scannt Produktivcode | Der erweiterte Guard schlägt mit Datei- und Zeilenangabe fehl. | Erweiterung von `RazorRootAbsolutePathTests` inklusive Selbsttest der Regex |

## Technische Umsetzung

### 1. Infrastruktur-Nutzlast korrigieren

Datei: `FinanceManager.Infrastructure/Statements/StatementDraftService.cs`

- In `ValidateAsync` nur das Linksegment der Nachricht `PRELIMINARY_POSTINGS_WILL_BE_REVERSED` von
  `Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED|/list/postings/account/{accountId}`
  auf
  `Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED|list/postings/account/{accountId}`
  ändern.
- Die Bedingung (`!draft.IsPreliminary`, `DetectedAccountId`, unbediente vorläufige Bankbuchung), `Code`, `Severity`, `DraftId`, `EntryId`, `RelatedRecordKind` und `RelatedRecordId` bleiben unverändert.
- Keine neue Route als separate Konstante in der Infrastructure einführen, solange der bestehende Vertrag nur diese eine Stelle betrifft; ein größerer Architekturumbau ist bewusst ausgeschlossen.

### 2. Linkaufbau im ValidationResultPanel absichern

Datei: `FinanceManager.Web/Components/Shared/ValidationResultPanel.razor`

- Den Spezialfall für `Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED` nicht mehr an `parts[1].StartsWith("/")` koppeln.
- Eine kleine private Normalisierungslogik einführen, die:
  1. leere Werte, absolute URIs, protokoll-relative URLs (`//…`) und nicht zur erwarteten internen Buchungslistenroute passende Werte verwirft;
  2. das neue Format `list/postings/account/{guid}` unverändert akzeptiert;
  3. das Legacy-Format `/list/postings/account/{guid}` durch Entfernen genau des führenden Schrägstrichs normalisiert;
  4. vor Query/Fragment prüft, dass der Pfad exakt `list/postings/account/{guid}` ist;
  5. vorhandene Query-/Fragmentbestandteile nicht verwirft und `back` vor einem Fragment mit `?` oder `&` ergänzt;
  6. den `back`-Wert weiterhin mit `Uri.EscapeDataString(currentUrl)` kodiert.
- Bei ungültiger Linknutzlast `null` zurückgeben, sodass kein Link gerendert wird. Nicht auf `card/accounts/{id}` zurückfallen, weil das ausdrücklich nicht das fachlich geforderte Ziel ist.
- Der generische RelatedRecord-Pfad für andere Validierungsnachrichten (`card/{kind}/{id}?back=…`) bleibt unverändert.
- Die Lokalisierung (`GetLocalizedMessage`) bleibt unverändert; der Pfad-Parameter ist weiterhin nur ein technischer Parameter und nicht Teil des sichtbaren Textes.

### 3. Guard verbessern

Datei: `FinanceManager.Tests/Web/RazorRootAbsolutePathTests.cs`

- Zusätzlichen gezielten Guard einführen, der **verbindlich alle fünf Produktivprojekte** scannt: `FinanceManager.Domain`, `FinanceManager.Application`, `FinanceManager.Infrastructure`, `FinanceManager.Shared` und `FinanceManager.Web`. Diese Liste ist nicht optional und nicht auf Infrastructure beschränkbar, weil Pipe-Nutzlasten konzeptuell auch in anderen Projekten entstehen können (z. B. erzeugen ViewModels in `FinanceManager.Web` Validierungsstrings). Gesucht werden Validierungsnutzlasten mit root-absoluten internen Routen, z. B. dem Muster `Validation_…|/list/…`, `Validation_…|/card/…`, `Validation_…|/reports/…` oder vergleichbaren internen Präfixen. Da die Regex ohnehin eng eingegrenzt ist und der negative Selbsttest Fehlalarme ausschließt, entsteht durch den vollständigen Scan-Umfang kein Mehraufwand.
- Den Guard weiterhin bewusst eng auf Validierungs-/Pipe-Nutzlasten begrenzen, damit legitime serverseitige Pfade (`Request.PathBase + "/login"`), externe APIs, Dateipfade und Routing-Deklarationen keine Fehlalarme erzeugen.
- Den vorhandenen Selbsttest `GuardPatterns_ShouldMatchKnownViolationVectors` bzw. einen analogen Selbsttest um Positive Pins (`Validation_X|/list/…` wird erkannt) und Negative Pins (`Validation_X|list/…`, gewöhnliche Pipe-Fachparameter, externe `/api/…`-Pfade externer Dienste) erweitern.
- Die dokumentierten Residuallücken im Header um den jetzt abgedeckten bzw. weiterhin nicht generisch abgedeckten Daten-Nutzlast-Vektor präzisieren.

### 4. API-/MCP-Kompatibilität absichern

- `DraftValidationMessageDto` unverändert lassen.
- Einen API-Integrationstest ergänzen, der die rohe Vertragsform der Validate-Antwort assertiert: Schlüssel, Pipe-Segmentanzahl, relatives Ziel, RelatedRecord-Felder. Der Zugriff erfolgt über den tatsächlichen Endpunkt `GET /api/statement-drafts/{draftId}/validate` (HTTP-GET, kein POST) bzw. clientseitig `StatementDrafts_ValidateAsync`.
- Kein separates MCP-Formatverhalten ändern. Die MCP-Tools reichen `Message` bereits unverändert weiter und parsen die Pipe-Segmente nicht; deshalb genügt der API-Vertragstest als direkte Absicherung der gemeinsamen Nutzlast. Es wird kein neuer MCP-Endpunktvertrag geschaffen und kein zusätzlicher automatisierter MCP-Test benötigt.

## Querschnittsliste

| Stelle aus dem Inventory | Befund | Einordnung | Geplante Behandlung |
|--------------------------|--------|------------|---------------------|
| `FinanceManager.Infrastructure/Statements/StatementDraftService.cs` (~2317) | Erzeugt die einzige bekannte Validierungsnachricht mit eingebettetem internem Pfad, aktuell root-absolut | **Im Scope** | Pfadsegment relativ erzeugen; Service-Unit-Test pinnt Nutzlast |
| `FinanceManager.Web/Components/Shared/ValidationResultPanel.razor` (33, 78–104) | Dynamisches `href`; Spezialfall verlangt `StartsWith("/")` und übernimmt Pipe-Pfad direkt | **Im Scope** | Sichere Normalisierung/Validierung, robuste Query-Ergänzung, bUnit-Tests |
| Generischer RelatedRecord-Pfad in `ValidationResultPanel.razor` (92–103) | Bereits relativ (`card/{kind}/{id}`), aber semantisch eine Kartenroute | **Nur abgesichert** | Nicht als Ziel der PRELIMINARY-Nachricht verwenden; bestehender bUnit-Test muss grün bleiben |
| `StatementDraftEntriesListViewModel.cs` (~802), `QuickEditTable.razor` (~161), `BudgetImpactValidationPanel.razor` (~67), `BudgetImpactSummaryPanel.razor` (~67) | Lokalisieren dasselbe `Key\|param…`-Format, erzeugen aber keine Links | **Außerhalb des direkten Scope, kompatibilitätsrelevant** | Keine Codeänderung; Format bleibt erhalten, API-Vertragstest belegt Kompatibilität |
| `StatementDraftsController` Validate-Endpunkt und `ApiClient.StatementDrafts.cs` | Geben `DraftValidationMessageDto` unverändert weiter | **Nur abgesichert** | API-Integrationstest assertiert Vertrag |
| `FmStatementDraftValidateTool` / `FmStatementDraftPrepareBookingTool` | MCP gibt `Message` roh als `untrusted_data` aus bzw. zählt nur Severity/EntryId | **Nur abgesichert** | Kein Parsing/Formatumbau; Vertragsform bleibt gleich, daher kein separater Breaking Change |
| `FinanceManager.Tests/Web/RazorRootAbsolutePathTests.cs` | Scannt nur Literale in `FinanceManager.Web`; erkennt Daten-Nutzlasten in Infrastructure nicht | **Im Scope** | Gezielt erweitern, inklusive Selbsttest und aktualisierter Lückendoku |
| Positive relative Muster in `BankAccountCardViewModel.cs` (~585), `ContactCardViewModel.cs` (~300), `SavingsPlanCardViewModel.cs` (~899–900), `SecurityCardViewModel.cs` (~396/398), `StatementDraftEntryCardViewModel.cs` und `NavigationManagerExtensions.cs` | Erzeugen interne Links korrekt relativ | **Außerhalb des Scope** | Keine Änderung; als Referenzmuster nutzen |
| Dynamische href-/Navigationstellen in `CardPage.razor`, `GenericCardPage.razor`, `ListPage.razor` | Aktuell durchgehend relativ bzw. `back`-validiert; nicht Ursache dieses Fehlers | **Nur abgesichert** | Kein Umbau; E2E-Rückweg über die Buchungsliste prüft die relevante `ListPage`-Kette mit |
| `App.razor` dynamisches `<base href>`, `UsePathBaseRouting` in `MiddlewarePipelineExtensions.cs` | Korrekte zentrale PathBase-Mechanik | **Außerhalb des Scope** | Keine Änderung; E2E prüft ihre Wirkung am realen Link |
| `AuthenticationRedirectMiddleware.cs`, `AuthController.cs`, `InternalApiBaseAddressResolver.cs`, `HttpClientExtensions.cs`, `FmAdminBackupsTool.cs` | Serverseitige URLs werden explizit mit `Request.PathBase` bzw. Konfiguration erzeugt — erlaubte Ausnahme | **Außerhalb des Scope** | Keine Änderung |
| `WellKnownSettings.cs` (`DefaultChangePasswordUrl = "/change-password"`) und Verwendungen | Gleiche Fehlerklasse potenziell denkbar, aber Redirect-/Konfigurations-Thema außerhalb des Hinweislinks | **Bewusst außerhalb des Scope** | Nicht ändern; als mögliche Folgeaufgabe separat bewerten |
| `AuthReturnUrl.cs`, `JwtRefreshMiddleware.cs`, `HelpSecurityPolicy.cs`, Pfadklassifizierungen mit `/api/…` | Request-Klassifizierung oder explizit begründete Redirect-Behandlung, keine gerenderten internen Links | **Außerhalb des Scope** | Keine Änderung |
| `wwwroot`-Skripte und Razor-Markup | Inventory fand keine root-absoluten internen Literale; `@page`-Deklarationen sind erlaubte Routing-Ausnahmen | **Außerhalb des Scope** | Bestehender Guard bleibt bestehen |
| `NagerDate*.cs` (`/api/v3/PublicHolidays/…`) | Externe API-Pfade gegen externe Basis-URL, keine internen Routen | **Außerhalb des Scope** | Keine Änderung |
| Test-only `page.GotoAsync("/…")` in bestehenden E2E-Tests | Playwright-Navigation löst nicht über `<base href>` auf; nicht der fehlerhafte Benutzerlink | **Außerhalb des Produktivscope** | Für die neuen PathBase-Tests API-Aufrufe relativ (`api/…`) ausführen, damit sie das reale Browserverhalten nicht verfälschen |
| `AccountsApiSeedHelper.CreateAccountAsync` (E2E-Testinfrastruktur) | Übergibt aktuell `/api/accounts`, obwohl `BrowserApiHelper` relative API-Pfade dokumentiert; unter PathBase wäre das keine realistische anwendungsrelative Auflösung | **Nur testseitig im Scope** | Auf `api/accounts` umstellen; keine Produktivwirkung, aber korrekte Voraussetzung für den neuen PathBase-E2E |

## Konkrete Tests

### Unit-Tests: Infrastruktur-Nutzlast

Zielort: `FinanceManager.Tests/Statements/StatementDraftServiceTests.cs`. Die Tests seeden die benötigten Entitäten direkt in der ohnehin pro Test frischen SQLite-/InMemory-Datenbank dieser Suite; es wird keine neue Parallel-Testklasse ohne Bestandsbezug erzeugt.

| Testname | Kernassertion |
|----------|---------------|
| `ValidateAsync_ShouldEmitApplicationRelativePostingListTarget_WhenUnreversedPreliminaryPostingExists` | Nach Seeding eines nicht vorläufigen Entwurfs mit erkanntem Konto und einer unbedienten vorläufigen Bankbuchung enthält das Ergebnis genau eine Nachricht mit `Code == "PRELIMINARY_POSTINGS_WILL_BE_REVERSED"`; `Message` ist exakt `Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED\|list/postings/account/{accountId}`; das zweite Segment beginnt nicht mit `/`; `RelatedRecordKind == "accounts"` und `RelatedRecordId == accountId` bleiben erhalten. |
| `ValidateAsync_ShouldNotEmitPreliminaryWarning_WhenPreliminaryPostingAlreadyReversed` | Eine bereits stornierte vorläufige Buchung erzeugt die Warnung nicht. Damit wird die unveränderte fachliche Bedingung abgesichert, ohne Buchungslogik zu ändern. |

### Component-Tests: UI-Rendering

Zielort: `FinanceManager.Tests/Components/ValidationResultPanelTests.cs`

| Testname | Kernassertion |
|----------|---------------|
| `PreliminaryWarning_WithRelativePayload_RendersPostingListLink` | Für `Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED\|list/postings/account/{accountId}` rendert genau ein `a.validation-result-related-link`; href ist exakt `list/postings/account/{accountId}?back={escapedCurrentUrl}` ohne führenden Schrägstrich. |
| `PreliminaryWarning_WithLegacyRootAbsolutePayload_RendersRelativePostingListLink` | Für dasselbe Ziel mit Legacy-`/`-Präfix ist die gerenderte href trotzdem relativ und identisch zum neuen Format. |
| `PreliminaryWarning_WithExistingQuery_AppendsBackWithAmpersand` | Bei einem Ziel mit vorhandener Query bleibt diese erhalten und `back` wird mit `&` angehängt; der `back`-Wert bleibt escaped. |
| `PreliminaryWarning_WithQueryAndFragment_AppendsBackBeforeFragment_AndPreservesFragment` | Für ein Ziel mit Query **und** Fragment, z. B. `list/postings/account/{id}?x=1#details`, ist der gerenderte href exakt `list/postings/account/{id}?x=1&back={escapedCurrentUrl}#details`: `back` wird **vor** dem Fragment ergänzt, das Fragment `#details` bleibt vollständig erhalten, und es entsteht weder ein zweites `?` noch ein `?back=…` hinter dem `#`. |
| `PreliminaryWarning_WithExternalOrMalformedPayload_DoesNotRenderLink` | Externe absolute URLs (`https://evil.example/…`), protokoll-relative URLs (`//evil.example/…`) oder Pfade außerhalb von `list/postings/account/{guid}` erzeugen **gar keinen** Anchor (`a.validation-result-related-link` ist im Markup nicht vorhanden); die Warnmeldung bleibt sichtbar. **Verbindliche Testgestalt:** Die Nachricht trägt dabei die realen Metadaten `RelatedRecordKind="accounts"` und `RelatedRecordId=accountId` — genau wie die echte Infrastruktur-Nutzlast. Damit ist bewiesen, dass bei externer/malformierter Pipe-Nutzlast **kein** Fallback auf den generischen Kartenlink `card/accounts/{id}` gerendert wird: Assertiert wird sowohl die Abwesenheit jedes Anchors als auch explizit, dass kein href mit `card/accounts/{accountId}` (auch nicht mit Query-Anteil) im Markup vorkommt. Ein Negativtest ohne diese RelatedRecord-Felder wäre wirkungslos, weil eine fehlerhafte Implementierung mit stillem Kartenlink-Fallback ohnehin keinen Fallback-Kandidaten hätte. |
| Bestehender `GeneralMessage_WithRelatedRecord_RendersCardLink` | Muss unverändert grün bleiben und weiterhin `card/savings-plans/{id}?back=…` pinnen. |

### Guard-Tests

Zielort: `FinanceManager.Tests/Web/RazorRootAbsolutePathTests.cs`

| Testname | Kernassertion |
|----------|---------------|
| `ValidationPayloads_ShouldNotContainRootAbsoluteInternalRoutes` | Scannt verbindlich alle fünf Produktivprojekte (`Domain`, `Application`, `Infrastructure`, `Shared`, `Web`) und meldet root-absolute interne Routen in `Validation_…\|…`-Nutzlasten mit Datei/Zeile. Nach der Produktivkorrektur ist die Trefferliste leer. |
| Erweiterter Selbsttest der Guard-Regexen | Positive Pins für `Validation_X\|/list/…` und `Validation_X\|/card/…`; negative Pins für `Validation_X\|list/…`, Fachparameter wie Namen/Datum und erlaubte externe oder serverseitig präfixierte Pfade. |

### Integrations-/Vertragstest

Zielort: neue fokussierte Klasse `FinanceManager.Tests.Integration/ApiClient/ApiClientStatementDraftValidationTests.cs`.

| Testname | Kernassertion |
|----------|---------------|
| `StatementDraftsValidateAsync_ShouldReturnStablePipeContract_WithApplicationRelativePostingListTarget` | Über die echte Validate-API `GET /api/statement-drafts/{draftId}/validate` — der Endpunkt ist verbindlich ein HTTP-**GET** (`[HttpGet("{draftId:guid}/validate")]` in `FinanceManager.Web/Controllers/StatementDraftsController.cs`, kein POST); der Aufruf erfolgt clientseitig über `ApiClient.StatementDrafts_ValidateAsync` (intern `GetAsync`, `FinanceManager.Shared/ApiClient.StatementDrafts.cs`): Nachricht kommt als DTO an; eine Zerlegung am Pipe-Zeichen liefert weiterhin zwei Segmente; erstes Segment ist der unveränderte Schlüssel; zweites Segment ist exakt die relative Buchungslistenroute; RelatedRecord-Felder sind unverändert. |

Der Test registriert den Benutzer über die API, seedet Konto, unbediente vorläufige Buchung und nicht vorläufigen Entwurf anschließend direkt in der isolierten Datenbank der `TestWebApplicationFactory` und führt nur den Validate-Zugriff über den echten HTTP/DTO-Vertrag aus — ausschließlich per `StatementDrafts_ValidateAsync` bzw. einem expliziten HTTP-GET; ein POST-Aufruf würde gegen den nicht existierenden POST-Endpunkt scheitern und ist nicht zulässig. Dadurch bleibt der Vertragstest kurz und deterministisch; die vollständige fachliche Benutzerstrecke wird zusätzlich durch die E2E-Tests abgedeckt.

### E2E-/Abnahme-Tests mit Screenshots

Neue Testdateien: `FinanceManager.Tests.E2E/Tests/StatementDrafts/StatementDraftValidationLinkPathBasePlaywrightTests.cs` mit `[Collection(PathBaseCollection.Name)]` und `PathBaseWebAppFixture` sowie `FinanceManager.Tests.E2E/Tests/StatementDrafts/StatementDraftValidationLinkRootPlaywrightTests.cs` mit `PlaywrightWebAppFixture`. Gemeinsame, deterministische Seed-Schritte werden in einem testinternen Helfer `FinanceManager.Tests.E2E/Helpers/StatementDraftValidationLinkSeedHelper.cs` gebündelt, damit beide Hosting-Varianten exakt denselben fachlichen Fluss verwenden.

**Verbindliches Seeding-Modell (nach dem Präzedenzfall `PreliminaryStatementDraftE2ETests.cs`, dort Zeilen ~152–158):**

- Der **vorläufige** Kontoauszug bleibt ein vollständiger fachlicher Benutzer-/Buchungsfluss: Entwurf per API erzeugen, Eintrag per Batch-Update ausfüllen, Kontakt setzen, über die Book-API buchen — das ist erforderlich, weil nur eine real gebuchte, unbediente vorläufige Buchung die Validierungsbedingung auslöst.
- Der **reelle** (nicht vorläufige) Kontoauszug wird dagegen **direkt in der Datenbank geseedet** — analog `PreliminaryStatementDraftE2ETests.cs`: `StatementDraft` mit `SetDetectedAccount(account.Id)` plus `AddEntry(...)` über einen testseitigen `AppDbContext` (in `PathBaseWebAppFixture`/`PlaywrightWebAppFixture` gegen die jeweilige Test-SQLite-DB) anlegen und speichern. Der Upload-API-Weg wird **nicht** verwendet: Er zöge ohne Nutzen eine Parser-/Format-Abhängigkeit (CSV-Struktur, IBAN-Erkennung) in den Test, obwohl der Upload selbst für keine Assertion benötigt wird. Die Validate-Prüfung des reellen Entwurfs erfolgt anschließend über die echte UI (Ribbon `#Validate`) und ist damit weiterhin ein vollständiger Benutzerfluss.

| Testname | Hosting | Ablauf und Assertion |
|----------|---------|----------------------|
| `ValidateRealStatement_PreliminaryWarningLink_StaysWithinPathBase_AndBackReturnsToDraft` | `/finance` | Vollständiger Benutzerfluss: Benutzer anlegen/anmelden; Konto per API anlegen; vorläufigen Entwurf erzeugen, Eintrag ausfüllen, Kontakt setzen und buchen; reellen Kontoauszug für dasselbe Konto **direkt in der Datenbank seeden** (`StatementDraft` + `SetDetectedAccount` + `AddEntry`, Präzedenz `PreliminaryStatementDraftE2ETests.cs`); `/finance/card/statement-drafts/{realDraftId}` im Browser öffnen; echte Ribbon-Schaltfläche `#Validate` klicken; Panel und `a.validation-result-related-link` abwarten. href-Attribut relativ assertieren; browserseitige Auflösung `a => a.href` muss unter `{server}/finance/list/postings/account/{accountId}` liegen. Link anklicken; absolute Path-Bedingung `/finance/list/postings/account/{accountId}` und sichtbare Buchungsliste assertieren. `back`-Query auf encoded Draft-Route prüfen; `#Back` klicken und Rückkehr nach `/finance/card/statement-drafts/{realDraftId}` assertieren. |
| `ValidateRealStatement_PreliminaryWarningLink_ResolvesAtRoot_WhenNoPathBaseConfigured` | Root | Derselbe fachliche Fluss gegen Root-Hosting. Der href bleibt identisch relativ, die browserseitige Auflösung liegt aber unter `/list/postings/account/{accountId}` und der Klick öffnet die Liste erfolgreich. |

**Screenshot- und Sichtprüfungsplan:**

- Nach dem sichtbaren Validierungspanel unter `/finance`: Full-page-Screenshot `issue702-validation-warning-pathbase.png`.
- Nach erfolgreichem Link-Klick auf die Buchungsliste unter `/finance`: Full-page-Screenshot `issue702-postings-list-pathbase.png`.
- Ablageort ist `TestResults/E2E/artifacts/`; dieses Verzeichnis wird bereits von den CI-Workflows als Artefaktverzeichnis hochgeladen und kann im späteren SCM-/Abnahme-Artefaktverzeichnis unverändert bereitgestellt werden.
- Die Sichtprüfung ist ausdrücklich Teil der späteren Testdokumentation (`test-results.md`): Ein Mensch bzw. dazu delegierter Unteragent prüft die beiden PNGs darauf, dass der Hinweistext und der Link sichtbar sind, die Buchungsliste vollständig im Anwendungslayout erscheint und keine Browser-Fehlerseite/Domain-Root-Navigation sichtbar ist. Das bloße Vorhandensein der Dateien gilt nicht als Sichtprüfung.

## Umsetzungsreihenfolge

1. **Fehlschlagende Regressionstests zuerst ergänzen**  
   Service-Test für die Nutzlast, bUnit-Tests für den relativen/legacy/ungültigen Linkfall und Guard-Erweiterung schreiben. Erwartung: mindestens Nutzlast- und Panel-Tests schlagen vor der Produktivänderung fehl.

2. **Infrastruktur minimal korrigieren**  
   Nur das Pipe-Segment in `StatementDraftService.ValidateAsync` relativ machen. Danach muss der Service-Test grün werden.

3. **ValidationResultPanel robust machen**  
   Normalisierung/Validierung und robuste Query-Ergänzung implementieren. Danach müssen die bUnit-Tests grün werden; der generische RelatedRecord-Test darf sich nicht verändern.

4. **Guard vervollständigen**  
   Scan- und Selbsttest implementieren; sicherstellen, dass die bestehenden Guard-Suiten ohne neue Fehlalarme laufen.

5. **API-Vertragstest ergänzen**  
   Integrationstest für die Validate-Antwort implementieren und ausführen.

6. **E2E-Abnahme implementieren**  
   PathBase-Szenario mit echtem Browserfluss, Link-Klick, Rückweg und beiden Screenshots implementieren. Root-Hosting-Auflösung ebenfalls automatisieren. Für Browser-API-Seeding unter PathBase relative API-Pfade (`api/…`) verwenden; keine unbeabsichtigte root-absolute Auflösung als Testabkürzung. `AccountsApiSeedHelper.CreateAccountAsync` wird testseitig von dem undokumentierten Literal `/api/accounts` auf das dokumentierte relative `api/accounts` umgestellt, damit der vorhandene Helper auch unter `<base href="/finance/">` korrekt arbeitet; alle übrigen neuen Seed-Aufrufe folgen ebenfalls dieser relativen Form.

7. **Nichtfunktionale Projektregeln prüfen**  
   Keine resx-Änderung nötig, weil keine neuen sichtbaren Texte entstehen. Kein neues Blazor-`@page`, daher keine neue `@rendermode`-Pflicht. Keine EF-/Backup-/Enum-Änderung. Interne Links in neuem oder geändertem Markup aktiv gegen die AGENT.md-Regel prüfen.

8. **Dokumentation und Release-Hinweise vorbereiten**  
   Fachliche Hilfe muss voraussichtlich nicht geändert werden, weil das dokumentierte Sollverhalten nun erst korrekt funktioniert. In der späteren Dokumentationsphase ist dennoch gezielt zu prüfen, ob `Docs/help/konten-und-buchungen/vorlaeufige-buchungen.md` oder die Kontoauszugs-Hilfe den Prüfhinweis bereits beschreibt; falls nein, ist keine neue Feature-Doku erforderlich. Der Bugfix gehört verbindlich in **beide** Release-Artefakte — das ist die nachweislich etablierte Projektkonvention bei Bugfixes (vgl. die analogen Issue-Commits `2561c2d0` für Issue #625 und `1bbe104f` für Issue #628, die jeweils beide Dateien im selben Commit pflegten):
   - `Docs/RELEASE_NOTES.md` **verbindlich bilingual** — die etablierte Projektkonvention verlangt bei nutzerwirksamen Bugfixes parallel beide Sprachsektionen (vgl. Bugfix-Commit `2561c2d0` für Issue #625, der beide Sektionen im selben Diff pflegte):
     - im englischen Abschnitt `## What's New` (`Docs/RELEASE_NOTES.md`, aktuell ab Zeile 7): englischer Eintrag mit Issue-Bezug, z. B. „Fixed: The warning link in the statement draft validation panel now respects the configured path base … (issue #702)";
     - im deutschen Abschnitt `## Neuerungen` (aktuell ab Zeile 40): sinngemäßer deutscher Eintrag mit Issue-Bezug, z. B. „Behoben: Der Hinweislink im Validierungspanel des Kontoauszugs berücksichtigt jetzt den konfigurierten Unterpfad (PathBase) … (Issue #702)".
   - Root-`CHANGELOG.md` unter `## [Unreleased]` in der Kategorie **„Fixed"**: Kurzbeschreibung des Bugs (Hinweislink im Kontoauszug-Validierungspanel ignorierte `PathBase`/Unterpfad) und der Korrektur mit Issue-Verweis `(Issue #702)`, analog den vorhandenen Keep-a-Changelog-Einträgen. Diese Pflicht bleibt **zusätzlich** zu den beiden RELEASE_NOTES-Einträgen bestehen.
   
   **Verifikation:** Vor dem Commit ist per Diff-Sichtung sicherzustellen, dass **alle drei** Stellen tatsächlich ergänzt wurden — englischer `What's New`-Eintrag, deutscher `Neuerungen`-Eintrag und `CHANGELOG.md`. Der Issue-Commit muss das Closing-Keyword (z. B. `Fixes #702` im Body) enthalten, damit GitHub das Issue bei Erreichen des Default-Branches automatisch schließt.

## Verifikationsplan

Mindestens auszuführen und in `test-results.md` zu dokumentieren:

```powershell
dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj -- --filter "FullyQualifiedName~ValidationResultPanelTests|FullyQualifiedName~StatementDraftServiceTests|FullyQualifiedName~RazorRootAbsolutePathTests"
dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj -- --filter "FullyQualifiedName~StatementDraftValidation"
dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj -- --filter "FullyQualifiedName~StatementDraftValidationLink"
```

Vor Abschluss zusätzlich — analog zur CI werden xUnit-/MTP-spezifische Argumente nach `--` übergeben:

```powershell
dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj -- --filter-not-trait "Category=OsInterface"
dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj
dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj
```

Falls der vollständige E2E-Lauf wegen bekannter, bereits baseline-seitig dokumentierter Fehlschläge nicht vollständig grün wird, ist das mit konkreten Testnamen, Baseline-Nachweis und Bezug zur Änderung zu dokumentieren. Neue Fehlschläge in den oben genannten Zieltests sind dagegen Merge-Blocker.

## Risiken und Gegenmaßnahmen

| Risiko | Bewertung / Gegenmaßnahme |
|--------|----------------------------|
| Externe REST-/MCP-Konsumenten haben den führenden Schrägstrich als Teil des Wertes erwartet | Bewusst akzeptierte, kleine Verhaltenskorrektur: Das Pipe-**Format** bleibt stabil; nur der fehlerhafte Pfadwert wird korrigiert. API-Vertragstest dokumentiert die neue Form. Das Panel versteht zusätzlich das Legacy-Format. |
| Lockern von `StartsWith("/")` macht das Panel anfällig für manipulierte URLs | Wird durch Whitelisting der konkreten internen Buchungslistenroute, Ablehnung absoluter/protokoll-relativer URLs und bUnit-Negativtests verhindert. |
| Query-Zusammensetzung erzeugt doppelte `?` oder verliert Parameter | Explizite Implementierung mit `?`/`&` und Fragment-Behandlung; bUnit-Test. |
| Guard erzeugt Fehlalarme bei externen APIs oder legitimen serverseitigen Pfaden | Guard bewusst auf `Validation_…\|`-Nutzlasten und interne Routenpräfixe begrenzen; Negative Pins im Selbsttest. |
| E2E-Setup wird durch root-absolute Browser-API-Pfade unter `/finance` selbst fehleranfällig | Neue Tests verwenden nach dem Login relative API-Pfade oder explizit präfixierte Pfade; `AuthGateway` erhält im PathBase-Fall das Präfix. |
| Root-Hosting-Regression bleibt unbemerkt, wenn nur `/finance` getestet wird | Zusätzlicher Root-Hosting-Browsertest mit browserseitiger Auflösungs-Assertion ist Pflichtbestand der Abnahme. |

## Offene Punkte

Keine. Die in der Anforderung genannten Punkte sind für diese Umsetzung entschieden:

- „Hinweislinks“ im Plural: Repoweit existiert nur dieser eine pfadtragende Validierungshinweis; die Querschnittsliste ordnet alle gefundenen verwandten Stellen ein.
- Linkziel: verbindlich die Buchungsliste `list/postings/account/{accountId}`, nicht Einzelbuchung und nicht Kontokarte.
- Kompatibilität: Pipe-Format, Segmentreihenfolge und RelatedRecord-Felder bleiben erhalten; lediglich der fehlerhafte führende Schrägstrich entfällt, und das Panel bleibt legacy-tolerant.
- Fehlende Reverse-Proxy-Details: Der Test verwendet das etablierte, repräsentative `/finance`-Setup der `PathBaseWebAppFixture`; zusätzlich wird Root-Hosting geprüft.
