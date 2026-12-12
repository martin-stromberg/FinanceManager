# Tasks: Autorisierung für Hilfe- und Attachment-Endpunkte (Issue #660)

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | API-Vertrag | `Attachments_CreateDownloadTokenAsync` aus `FinanceManager.Shared/IApiClient.cs` entfernen | Offen | — |
| 2 | API-Vertrag | Implementierung `Attachments_CreateDownloadTokenAsync` aus `FinanceManager.Shared/ApiClient.Attachments.cs` entfernen | Offen | — |
| 3 | API-Vertrag | Datei `FinanceManager.Shared/Dtos/Attachments/AttachmentDownloadTokenDto.cs` löschen | Offen | — |
| 4 | API-Vertrag | Repoweite Referenzsuche nach `Attachments_CreateDownloadTokenAsync`, `AttachmentDownloadTokenDto` und `download-token` durchführen und Restreferenzen entfernen | Offen | — |
| 5 | Controller | `CreateDownloadTokenAsync` samt Route `POST api/attachments/{id}/download-token` aus `AttachmentsController` entfernen | Offen | — |
| 6 | Controller | `token`-Parameter aus `AttachmentsController.DownloadAsync` entfernen | Offen | — |
| 7 | Controller | Anonymen Token-Validierungszweig aus `AttachmentsController.DownloadAsync` entfernen | Offen | — |
| 8 | Controller | `_protector`, `ProtectorPurpose` und die Protector-Erzeugung aus `AttachmentsController` entfernen | Offen | — |
| 9 | Controller | Konstruktorparameter `IDataProtectionProvider dp` aus `AttachmentsController` entfernen | Offen | — |
| 10 | Controller | Nicht mehr benötigte `using`-Anweisungen für Data Protection in `AttachmentsController` entfernen | Offen | — |
| 11 | Autorisierung | In `AttachmentsController.DownloadAsync` anonyme Nicht-Katalog-Zugriffe mit `401 Unauthorized` beantworten, ohne `IAttachmentService` aufzurufen | Offen | — |
| 12 | Autorisierung | In `AttachmentsController.DownloadAsync` die Katalogauflösung über `StandardSymbolCatalog.TryGetEntry` vor der Authentifizierungsprüfung beibehalten | Offen | — |
| 13 | Autorisierung | In `AttachmentsController.DownloadAsync` den authentifizierten Owner-Download über `_service.DownloadAsync(_current.UserId, id, ct)` unverändert beibehalten | Offen | — |
| 14 | Autorisierung | `[AllowAnonymous]` an `AttachmentsController.DownloadAsync` bewusst beibehalten und den Kommentar/XML-Hinweis auf die Katalog-Ausnahme präzisieren | Offen | — |
| 15 | Autorisierung | XML-Dokumentation und `ProducesResponseType`-Metadaten von `AttachmentsController.DownloadAsync` auf die Vertragsantworten `200`, `401` und `404` aktualisieren | Offen | — |
| 16 | Autorisierung | Klassendokumentation von `AttachmentsController` vom Hinweis auf short-lived Tokens bereinigen | Offen | — |
| 17 | Autorisierung | `[AllowAnonymous]` auf Klassenebene des `HelpController` ergänzen | Offen | — |
| 18 | Autorisierung | XML-Dokumentation des `HelpController` um die bewusste öffentliche Bereitstellung integritätsgeprüfter und sanitisierten Hilfeinhalte erweitern | Offen | — |
| 19 | Dokumentation | In `Docs/development.md` die Entscheidung dokumentieren, dass `api/help` anonym und authentifiziert abrufbar ist | Offen | — |
| 20 | Dokumentation | In `Docs/development.md` die vollständige Entfernung des anonymen tokenbasierten Attachment-Downloads inklusive Wirkungslosigkeit alter Tokens dokumentieren | Offen | — |
| 21 | Dokumentation | In `Docs/development.md` den öffentlichen Sonderfall der `StandardSymbolCatalog`-GUIDs klar von benutzerbezogenen Attachments abgrenzen | Offen | — |
| 22 | Dokumentation | In `Docs/development.md` die festgelegten Antwortcodes `401`, `404` und `200` je Zugriffsfall samt Begründung dokumentieren | Offen | — |
| 23 | Dokumentation | Kontext von Befund B-6 und Empfehlung S-6 aus dem Security-Review in `Docs/development.md` zusammenfassen, ohne das ungemergte Review-Dokument zu kopieren | Offen | — |
| 24 | Dokumentation | Veraltete Token-Hinweise in Produktivkommentaren und Testbeschreibungen bereinigen | Offen | — |
| 25 | Unit-Tests | `AttachmentsControllerTests.Create()` an den Konstruktor ohne `IDataProtectionProvider` anpassen | Offen | — |
| 26 | Unit-Tests | `AttachmentsControllerTests.TestCurrentUser.IsAuthenticated` steuerbar machen | Offen | — |
| 27 | Unit-Tests | `HelpControllerSecurityTests.Class_AllowAnonymousAttribute_IsPresent` ergänzen | Offen | — |
| 28 | Unit-Tests | `AttachmentsControllerTests.DownloadAsync_AllowAnonymousAttribute_RemainsForCatalogAssets` ergänzen | Offen | — |
| 29 | Unit-Tests | `AttachmentsControllerTests.DownloadAsync_ShouldReturn_Unauthorized_WhenAnonymous` ergänzen | Offen | — |
| 30 | Unit-Tests | `AttachmentsControllerTests.DownloadAsync_ShouldIgnore_LegacyTokenQuery_WhenAnonymous` ergänzen | Offen | — |
| 31 | Unit-Tests | `AttachmentsControllerTests.DownloadAsync_ShouldServe_CatalogSymbol_WhenAnonymous` ergänzen | Offen | — |
| 32 | Unit-Tests | `AttachmentsControllerTests.DownloadAsync_ShouldReturn_NotFound_WhenCatalogAssetMissingAndAnonymous` ergänzen | Offen | — |
| 33 | Unit-Tests | `RequestLoggingMiddlewareTests` vom obsoleten Attachment-Token-Beispiel entkoppeln | Offen | — |
| 34 | Integrationstests | Testklasse `AttachmentDownloadAuthorizationIntegrationTests` anlegen | Offen | — |
| 35 | Integrationstests | Hilfsmethode `CreateTestUserAsync` für weitere Benutzer über `UserManager<User>` ergänzen | Offen | — |
| 36 | Integrationstests | Hilfsmethode `CreateBearerClientAsync` für authentifizierte HTTP-Clients mit `TestJwtTokens` ergänzen | Offen | — |
| 37 | Integrationstests | Hilfsmethode `UploadUrlAttachmentAsync` zum Anlegen eines minimalen Owner-Attachments ergänzen | Offen | — |
| 38 | Integrationstests | Test `Download_UserAttachment_Anonymous_Returns401` ergänzen | Offen | — |
| 39 | Integrationstests | Bestehenden Test `Download_UnknownId_Anonymous_Returns404` auf Erwartung `401` und neuen Namen umstellen | Offen | — |
| 40 | Integrationstests | Test `Download_UserAttachment_Owner_ReturnsFile` ergänzen | Offen | — |
| 41 | Integrationstests | Test `Download_UserAttachment_AuthenticatedForeignUser_Returns404` ergänzen | Offen | — |
| 42 | Integrationstests | Test `Download_MissingAttachment_Authenticated_Returns404` ergänzen | Offen | — |
| 43 | Integrationstests | Test `Download_UserAttachment_AnonymousWithLegacyToken_Returns401` ergänzen | Offen | — |
| 44 | Integrationstests | Test `CreateDownloadToken_Endpoint_Returns404` für anonyme und authentifizierte Aufrufe ergänzen | Offen | — |
| 45 | Integrationstests | Test `Download_EveryCatalogSymbol_Anonymous_ReturnsSvg` als Regression unverändert erfolgreich halten | Offen | — |
| 46 | Integrationstests | Explizite Tests `HelpApi_Anonymous_ReturnsSuccess` für repräsentative `api/help`-Endpunkte ergänzen | Offen | — |
| 47 | Integrationstests | Explizite Tests `HelpApi_Authenticated_ReturnsSuccess` für repräsentative `api/help`-Endpunkte ergänzen | Offen | — |
| 48 | E2E-Tests | Testdatei `FinanceManager.Tests.E2E/Tests/Attachments/AttachmentDownloadPlaywrightTests.cs` anlegen | Offen | — |
| 49 | E2E-Tests | E2E-Test `AuthenticatedOwner_DownloadsAttachment_FromAttachmentsPanel` implementieren | Offen | — |
| 50 | E2E-Tests | Im E2E-Test die BoundingBox des Attachments-Overlays und seines Inhalts prüfen | Offen | — |
| 51 | E2E-Tests | Im E2E-Test Dateiname und Inhalt des Browser-Downloads prüfen | Offen | — |
| 52 | Verifikation | `dotnet build FinanceManager.sln` ausführen und Compilerfehler beheben | Offen | — |
| 53 | Verifikation | Unit-Tests `FinanceManager.Tests` ausführen und Fehlschläge beheben | Offen | — |
| 54 | Verifikation | Integrationstests `FinanceManager.Tests.Integration` ausführen und Fehlschläge beheben | Offen | — |
| 55 | Verifikation | Relevante E2E-Tests einschließlich neuer Attachment-Download- und bestehender Symbol-Regressionstests ausführen | Offen | — |
