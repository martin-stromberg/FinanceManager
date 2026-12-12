← [Zurück zur Übersicht](index.md)

# Anhänge — Business Rules

## Anhang braucht Datenquelle

**Beschreibung:** Ein Anhang ist nur gültig, wenn Binärinhalt, URL oder Referenz vorhanden ist.

**Bedingungen:**
- `Content`, `Url` und `ReferenceAttachmentId` werden geprüft.

**Verhalten:**
- Mindestens ein Wert vorhanden: Anhang gültig.
- Kein Wert vorhanden: Erstellung wird abgebrochen.

**Umsetzung:** Konstruktor `Attachment(...)`.

## Symbolanhänge sind fachlich markiert

**Beschreibung:** Symbole werden als spezielle Rollen im selben Anhangsmodell verwaltet.

**Bedingungen:**
- `Role = Symbol`.

**Verhalten:**
- Symbolanhänge können von Fachobjekten gezielt referenziert werden.

**Umsetzung:** `AttachmentRole` und Methoden wie `SetRole`.

## SVG-Symbole müssen sicher sein

**Beschreibung:** SVG-Dateien können als Symbolanhänge verwendet und angezeigt werden, wenn sie die serverseitige Inhaltsprüfung bestehen.

**Bedingungen:**
- Der Anhang wird als SVG-Bild erkannt.
- Der SVG-Inhalt enthält keine aktiven oder unsicheren Bestandteile.

**Verhalten:**
- Sichere SVG-Symbole werden mit Bild-MIME-Type bereitgestellt und können in Symbolanzeigen gerendert werden.
- Unsichere SVG-Dateien werden beim Upload abgelehnt.

**Umsetzung:** Attachment-Content-Policy für Upload-Prüfung und Download-MIME-Type.

## Downloads sind besitzergebunden und erfordern Anmeldung

**Beschreibung:** Benutzerbezogene Anhänge dürfen ausschließlich vom angemeldeten Besitzer heruntergeladen werden. Es gibt keine anonym teilbaren Download-Links; der frühere tokenbasierte anonyme Download wurde als Sicherheitsentscheidung vollständig entfernt (Issue #660). Einzige anonyme Ausnahme sind die festen GUIDs des `StandardSymbolCatalog`, die ausschließlich statische, nicht benutzerbezogene Symboldateien ausliefern.

**Bedingungen:**
- Download eines benutzerbezogenen Anhangs über `GET api/attachments/{id}/download`.
- Die Katalog-Prüfung (`StandardSymbolCatalog.TryGetEntry`) erfolgt vor jeder Benutzerprüfung.

**Verhalten:**
- Katalog-GUID: statische Datei wird anonym wie authentifiziert mit `200` ausgeliefert (`404`, wenn die Datei fehlt).
- Anonymer Zugriff auf eine Nicht-Katalog-GUID: `401` — unabhängig davon, ob der Anhang existiert, und auch dann, wenn ein veralteter `token`-Query-Parameter mitgeschickt wird.
- Angemeldeter Besitzer: `200` mit dem Dateiinhalt.
- Angemeldeter Fremdzugriff sowie nicht vorhandener oder gelöschter Anhang: einheitlich `404`, damit weder Benutzer- noch Objekt-Orakel entstehen.
- Der frühere Endpunkt `POST api/attachments/{id}/download-token` existiert nicht mehr; bereits ausgestellte Tokens verlieren ihre Wirkung.

**Umsetzung:** `AttachmentsController.DownloadAsync` (Katalog-Short-Circuit, dann `ICurrentUserService.IsAuthenticated`-Prüfung, dann Owner-gefilterte Auslieferung über `IAttachmentService.DownloadAsync`); die Owner-Filterung liegt in `AttachmentService`.
