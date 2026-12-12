← [Zurück zur Übersicht](index.md)

# Anhänge — API

## Übersicht

Die Schnittstelle wird über `AttachmentsController` bereitgestellt.

## Endpunkte / Methoden

### `GET /api/attachments/{entityKind}/{entityId}`

**Beschreibung:** Liefert Anhänge einer Entität.

### `POST /api/attachments/{entityKind}/{entityId}`

**Beschreibung:** Lädt Anhang hoch.

### `GET /api/attachments/{id}/download`

**Beschreibung:** Lädt Anhang herunter. Benutzerbezogene Anhänge werden ausschließlich authentifiziert und nur für den Besitzer ausgeliefert. Sonderfall: Gehört `{id}` zum `StandardSymbolCatalog` (fest kodierte GUIDs der mitgelieferten Standard-Symbilder unter `wwwroot/icons/symbols/`), wird die statische Datei ohne Authentifizierung ausgeliefert — zu Katalog-IDs existiert kein Anhangs-Datensatz, sodass der gleiche URL-Pfad Symbole unabhängig von ihrer Herkunft (Upload oder Katalog) auflöst.

**Authentifizierung:** JWT-Bearer-Token oder Auth-Cookie — erforderlich für benutzerbezogene Anhänge, nicht erforderlich für `StandardSymbolCatalog`-GUIDs.

**Antwortcodes:**

| Code | Fall |
|------|------|
| `200` | Anhang oder Katalog-Symbol vorhanden und zugreifbar |
| `401` | Anonymer Zugriff auf eine Nicht-Katalog-GUID — unabhängig davon, ob der Anhang existiert |
| `404` | Anhang nicht vorhanden, gelöscht oder im Besitz eines anderen Benutzers; Katalog-Datei fehlt unter `wwwroot` |

**Entfernter Endpunkt:** `POST /api/attachments/{id}/download-token` existiert nicht mehr (die Route antwortet mit `404`). Der frühere anonyme Token-Download wurde vollständig entfernt; bereits ausgestellte Download-Tokens und ein übergebener `token`-Query-Parameter haben keine Wirkung mehr. Es gibt keine Konfigurations- oder Übergangsoption.

### `PUT /api/attachments/{id}`

**Beschreibung:** Aktualisiert Metadaten.

### `PUT /api/attachments/{id}/category`

**Beschreibung:** Setzt Kategorie.

### `GET /api/attachments/categories`

**Beschreibung:** Liefert Anhangkategorien.

### `POST /api/attachments/categories`

**Beschreibung:** Legt Anhangkategorie an.
