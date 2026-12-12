# Tests: Bestand und Ausgangszustand

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt (mit Zeitzone): 2026-12-12, Lauf gestartet ca. 15:05 Uhr lokaler Zeit (UTC+1, Windows) / 14:05 UTC
- Branch und Commit-ID: `task/issue-660-47cc4a33a5344bd49cef4b4453e6a2ab-security-autorisierung-fuer-hi`, HEAD = `527aaaf7` („Backmerge from main to staging (#647)")
- Uncommittete Änderungen im getesteten Stand: nur die untracked-Dateien der Feature-Dokumentation unter `docs/features/task/issue-660-…/` (`requirement.md`, `issue-original.md`, `todo.md` sowie diese Inventory-Dateien) — keinerlei Änderungen an Produktiv- oder Testcode
- Testumgebung und Runtime-/SDK-Versionen: Windows 11 (Git Bash/MSYS), .NET SDK `11.0.101`, Projekt-Ziel `net10.0`, xUnit v3 mit Microsoft.Testing.Platform (repo-weit via `global.json` aktiviert, laut CI-Kommentaren)
- Ermittelte Testsuiten und Quellen der Testbefehle: `Docs/development.md` nennt `dotnet test FinanceManager.sln` für alle drei Testprojekte (`FinanceManager.Tests`, `FinanceManager.Tests.Integration`, `FinanceManager.Tests.E2E`). CI (`.github/workflows/pr-staging-ci.yml`, Job `build-and-test`) führt sie getrennt aus: Unit-Tests mit `--filter-not-trait "Category=OsInterface"` + Coverage, Integrationstests separat mit Coverage, E2E-Tests **best-effort** (nicht blockierend, da auf gehosteten Runnern unzuverlässig).

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| 1a — `FinanceManager.Tests` (Unit) | `dotnet test FinanceManager.sln --nologo` (ohne Filter, alle drei Suiten in einem Lauf) | Repo-Wurzel | 0 (Suite erfolgreich) | **3156** | **0** | 0 (`?0` im MTP-Summary) | [Log](test-results/dotnet-test-sln.log), Zeile 5487: `erfolgreich [+3156/x0/?0] (48s 731ms)` |
| 1b — `FinanceManager.Tests.Integration` | (gleicher Gesamtlauf) | Repo-Wurzel | 0 (Suite erfolgreich) | **203** | **0** | 0 | [Log](test-results/dotnet-test-sln.log), Zeile 9462: `erfolgreich [+203/x0/?0] (7m 53s 949ms)` |
| 1c — `FinanceManager.Tests.E2E` (Playwright) | (gleicher Gesamtlauf) | Repo-Wurzel | unbekannt — Suite zum Dokumentationszeitpunkt noch im Lauf (s. Hinweis unten) | unbekannt | unbekannt | unbekannt | [Log](test-results/dotnet-test-sln.log) |

**Hinweis zu Lauf 1c:** Die E2E-Suite (Playwright/browserbasiert) ist im Projekt ausdrücklich **best-effort** (CI: `continue-on-error`, nicht blockierend). Zum Dokumentationszeitpunkt (ca. 15:25 Uhr lokal, ca. 20 Minuten nach Laufbeginn) war sie noch nicht abgeschlossen. Das Log unter `inventory/test-results/dotnet-test-sln.log` wird fortlaufend geschrieben; der finale Stand ist dort nachzulesen. Die beiden blockierenden Suiten (Unit, Integration) sind vollständig und fehlerfrei durchgelaufen.

### Nachgewiesene bestehende Testfehler

**Keine.** In den beiden vollständig durchgelaufenen Suiten (`FinanceManager.Tests`: 3156/3156, `FinanceManager.Tests.Integration`: 203/203) gab es keinen einzigen Fehlschlag. Über die E2E-Tests wird wegen des unvollständigen Laufs keine Aussage getroffen.

### Testlücken und Ausführungsprobleme

- Der E2E-Teil (`FinanceManager.Tests.E2E`, Playwright) war zum Dokumentationszeitpunkt nicht abgeschlossen — kein Erfolg/Fehlschlag-Nachweis für diese Suite; CI führt sie ohnehin nicht blockierend aus.
- In der CI werden Unit-Tests mit dem Filter `--filter-not-trait "Category=OsInterface"` ausgeführt; der Lauf hier lief **ohne** diesen Filter — d. h. auch die `OsInterface`-Tests liefen mit und sind in den 3156 erfolgreichen Tests enthalten.

## Testklassen (bestehende Abdeckung im Bereich der Anforderung)

### `AttachmentsControllerTests` (`FinanceManager.Tests/Controllers/AttachmentsControllerTests.cs`)

Unit-Tests direkt am Controller mit `TestCurrentUser` (**`IsAuthenticated` ist immer `true`**, Z. 37), gemocktem `IAttachmentService` (strict) und `DataProtectionProvider.Create("tests")` (Z. 94). Konstruktor-Aufruf in `Create()` (Z. 97) übergibt den `IDataProtectionProvider` — **bricht bei Entfernung der Konstruktor-Abhängigkeit und muss angepasst werden**.

- `UploadAsync_ShouldReject_EmptyFile` / `…_TooLarge` / `…_UnsupportedContentType` / `…_UnsafeSvg` / `…_HeaderBytesMismatch` / `…_TextWithNulByte` — Upload-Validierung
- `UploadAsync_ShouldAccept_ValidPdf` / `…_SafeSvg` / `…_Normalize_EmptyClientContentType_FromBytes` — Upload-Erfolgspfade
- `UploadAsync_ShouldUse_RuntimeConfiguredAttachmentSizeLimits` / `…_Normalize_InvalidConfiguredAttachmentSizeLimits` — Size-Limit-Filter
- `UploadAsync_ShouldCreateUrl_WhenUrlProvided` / `…_Reject_WhenNeitherFileNorUrlProvided` / `…_Reject_InvalidEntityKind` / `…_Pass_CategoryId_ToService_OnUpload` / `…_OnCreateUrl`
- `DownloadAsync_ShouldReturn_NotFound_WhenMissing` (Z. 517) — Download mit authentifiziertem User, Service liefert `null` → 404
- `DownloadAsync_ShouldReturn_FileContentResult` (Z. 535) — erfolgreicher Download (authentifiziert)
- `DownloadAsync_ShouldFallback_RiskyContentType_ToOctetStream` (Z. 557) — nosniff-Downgrade
- `DownloadAsync_ShouldReturnSvgContentType_ForStoredSvg` (Z. 580)
- `DownloadAsync_ShouldServe_CatalogSymbol_FromWebRoot` (Z. 604) — **Katalog-Auflösung** mit geseedetem Asset im Temp-Webroot
- `DownloadAsync_ShouldReturn_NotFound_WhenCatalogAssetMissing` (Z. 632) — Katalog-GUID ohne Datei → 404
- `DeleteAsync_…` / `UpdateAsync_…` / `UpdateCategoryAsync_…` / `ListAsync_…` / `ListCategoriesAsync_…` / `CreateCategoryAsync_…` — CRUD/Kategorien

**Nicht vorhanden:** kein Test für den anonymen Token-Zweig, kein Test für `CreateDownloadTokenAsync`, kein Test mit `IsAuthenticated = false` — der anonyme Pfad ist aktuell **ungetestet**. Keine Attribut-Tests zu `[AllowAnonymous]`/`[Authorize]` am `AttachmentsController`.

### `HelpControllerSecurityTests` (`FinanceManager.Tests/Controllers/HelpControllerSecurityTests.cs`)

Unit-Tests mit temporärem Webroot pro Test; Fokus Sanitizing/Integrität, **keine Autorisierungstests**:

- `GetMarkdown_ReturnsSanitizedHtml` / `…_NestedDocumentForCatchAllHelpPath` / `…_WithRealValidatorBlocksManipulatedMarkdown` / `…_BlocksWhenManifestIsMissing` / `…_SanitizesNestedTablesCodeAndLinks` / `…_ReturnsNotFoundForTechnicalOnlyDocument`
- `GetHelpPage_SanitizesLegacyHtml` / `…_WithRealValidatorBlocksManipulatedLegacyHtml`
- `GetSearchIndex_ReturnsNotFoundWhenStaticIndexIsMissing` (Theory de/en) / `…_DropsInvalidDocuments` / `…_DropsDocumentsWithMissingRequiredFields` / `…_WithRealValidatorBlocksManipulatedJson` / `…_RejectsIndexWithoutDocumentsArray`
- `HelpSearchScript_DoesNotUseHtmlInterpolationOrInlineHandlers` — statische Prüfung von `help-search.js`

**Nicht vorhanden:** kein Test, der das Vorhandensein/Fehlen von `[AllowAnonymous]`/`[Authorize]` am `HelpController` prüft; keine anonym/authentifiziert-Zugriffstests.

### `ApiClientAttachmentsStandardSymbolTests` (`FinanceManager.Tests.Integration/ApiClient/ApiClientAttachmentsStandardSymbolTests.cs`)

Integrationstests über `TestWebApplicationFactory` mit **anonymem** HTTP-Client:

- `Download_EveryCatalogSymbol_Anonymous_ReturnsSvg` — alle 6 Katalog-GUIDs liefern anonym 200 + `image/svg+xml`
- `Download_UnknownId_Anonymous_Returns404` — unbekannte GUID ohne Token → 404 (verifies aktuellen anonymen Pfad)

**Relevant für die Umsetzung:** Der zweite Test prüft implizit den Status quo (anonyme 404 ohne Token); nach der Umstellung des Autorisierungsmodells muss geprüft werden, ob das erwartete Verhalten unverändert 404 oder künftig 401/403 ist.

### Weitere berührte Testklassen

- `HelpSecurityMiddlewareTests` (`FinanceManager.Tests.Integration/HelpSecurityMiddlewareTests.cs`) — CSP-/Security-Headers der Hilfe-Pfade, statische Asset-Blockade ohne Manifest, Logout-Formular; u. a. `HelpRoutes_IncludeRestrictiveContentSecurityPolicy`, `UnknownHelpFileExtension_IsBlockedBeforeStaticFiles`, `StaticHelpAssetRequest_IsBlockedWhenManifestIsMissing`. Testet implizit die **anonyme** Erreichbarkeit der Hilfe-Oberfläche mit.
- `UsersControllerTests_Authorization` (`FinanceManager.Tests/Controllers/`) — **Muster-Vorbild** für Attribut-Tests: `Class_AuthorizeAttribute_RequiresAuthentication` (Z. 58) und `HasAnyUsersAsync_AllowAnonymous_RemainsPubliclyReachable` (Z. 67) prüfen per Reflection die Attribute.
- `WellKnownControllerTests` (`FinanceManager.Tests/Controllers/`) — `GetChangePassword_AllowAnonymousAttributePresent` (Z. 108) — gleiches Reflection-Muster.
- `CookieCsrfProtectionTests` (`FinanceManager.Tests.Integration/`) — CSRF-Ausnahme für `[AllowAnonymous]`-Endpunkte.
- `WellKnownEndpointIntegrationTests` (`FinanceManager.Tests.Integration/`) — anonyme Erreichbarkeit der Well-known-Endpunkte.
- `StandardSymbolPickerPanelTests`, `CardInfoBoxesTests`, `CardPageTests` (`FinanceManager.Tests/Components/`) — bUnit-Tests, die die Renderpfade `api/attachments/{id}/download` in `<img src>` verifizieren.
- `AccountCardUxPlaywrightTests` (`FinanceManager.Tests.E2E/Tests/Accounts/`, Z. 272–353) — E2E-Tests prüfen, dass Katalog-Symbole im Browser über `api/attachments/{catalogId}/download` gerendert werden (best-effort-Suite).
- `RequestLoggingMiddlewareTests` (`FinanceManager.Tests/Infrastructure/`) — Z. 35–66: der Query-Parameter `token` wird im Request-Logging redacted (`token=%5BREDACTED%5D`); Beispiel-URL ist ausgerechnet `/api/attachments/id/download?token=…` — nach Entfernung des Token-Parameters ggf. inhaltlich obsolet, funktional aber unabhängig (generische Redaction).

## Hilfsmethoden

### `AttachmentsControllerTests.Create()` (Z. 63–105)

- Baut den Controller mit Mocks; `TestCurrentUser` mit fest verdrahtetem `IsAuthenticated => true`; `TestWebHostEnvironment` zeigt auf Temp-Pfad für Katalog-Asset-Seeding; `DataProtectionProvider.Create("tests")` als echte DataProtection-Instanz.

### `TestWebApplicationFactory` (`FinanceManager.Tests.Integration/TestWebApplicationFactory.cs`)

- Gemeinsame Factory aller Integrationstests; liefert sowohl anonyme Clients (`_factory.CreateClient(...)`) als auch authentifizierte (siehe andere Integrationstests, `TestJwtTokens.cs` für Token-Erzeugung).
