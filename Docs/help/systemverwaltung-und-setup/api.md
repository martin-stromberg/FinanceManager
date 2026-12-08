← [Zurück zur Übersicht](index.md)

# Systemverwaltung und Setup — API

## Übersicht

Dieser Bereich nutzt mehrere Controller für Authentifizierung, Administration, Benutzerpräferenzen, Benachrichtigungen und Betrieb.

Alle Antworten tragen globale Sicherheits-Header (`Content-Security-Policy`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`, `X-Content-Type-Options`). Zustandsändernde Requests (`POST`/`PUT`/`DELETE`/`PATCH`), die per Auth-Cookie authentifiziert sind und einen autorisierten Endpunkt aufrufen, benötigen zusätzlich ein Antiforgery-Token im `RequestVerificationToken`-Header; Bearer-authentifizierte und anonyme Aufrufe sind davon ausgenommen.

## Rate Limiting

Der anonyme Endpunkt `POST /api/auth/login` unterliegt der eigenen Policy `auth-login` (Fixed-Window pro Client-IP, Standard 30 Aufrufe je 30 Sekunden). Jeder den Endpunkt erreichende Login-Request verbraucht Kontingent — unabhängig davon, ob er später fachlich mit `200`, `401` oder `400` enden würde. Bei Überschreitung wird er vor Modellbindung und Passwortprüfung mit `429 Too Many Requests` und einem JSON-`ApiErrorDto` abgelehnt (`origin = API_Auth`, `code/error = Err_LoginRateLimited`, generische nicht enumerierende `message`). Grenzen: `RateLimiting:AuthLogin:PermitLimit`, `RateLimiting:AuthLogin:WindowSeconds`.

Die anonymen Endpunkte `POST /api/auth/register` und `GET /api/users/exists` unterliegen weiterhin der getrennten Policy `auth-sensitive` (Fixed-Window pro Quelladresse, Standard 20 Aufrufe je 10 Sekunden). Bei Überschreitung antwortet die API mit `429 Too Many Requests`. Grenzen: `RateLimiting:AuthSensitive:PermitLimit`, `RateLimiting:AuthSensitive:WindowSeconds`. Die Kontingente von `auth-login` und `auth-sensitive` werden nicht geteilt.

## Endpunkte / Methoden

### `POST /api/auth/login`

**Beschreibung:** Anmeldung.

**Antworten:**
- `200 OK` bei erfolgreicher Anmeldung (Set-Cookie `FinanceManager.Auth`).
- `400` bei ungültigem Request-Modell.
- `401 ApiErrorDto` mit `Err_InvalidCredentials` bei ungültiger Anmeldung (generische Meldung).
- `429 ApiErrorDto` mit `Err_LoginRateLimited` bei Überschreitung des Login-Rate-Limits; der Request erreicht dann keine Passwortprüfung mehr.

### `POST /api/auth/register`

**Beschreibung:** Registrierung. Standardmäßig nur für den ersten Benutzer geöffnet (`Auth:AllowSelfRegistration`).

**Antworten:**
- `200 OK` bei erfolgreicher Registrierung (Set-Cookie `FinanceManager.Auth`).
- `403 ApiErrorDto` mit `Err_RegistrationDisabled`, wenn die Selbstregistrierung deaktiviert ist und bereits ein Benutzer existiert.
- `409 ApiErrorDto` mit `Err_Conflict_UserAlreadyExists` bei vergebenem Benutzernamen.
- `400 ApiErrorDto` mit `Err_InvalidRegistration` bei allen übrigen Fehlern (generische Meldung).
- `429 Too Many Requests` bei Überschreitung des Rate-Limits.

### `GET /api/users/exists`

**Beschreibung:** Anonyme Abfrage, ob mindestens ein Benutzer existiert (`AnyUsersResponse`). Wird für die Login-/Register-Umleitung benötigt und bleibt anonym erreichbar.

**Antworten:**
- `200 OK` mit `AnyUsersResponse(bool)`.
- `429 Too Many Requests` bei Überschreitung des Rate-Limits.

### `GET /api/user-settings/profile`

**Beschreibung:** Profil laden.

Die Antwort zeigt fuer AlphaVantage nur Statusinformationen wie
`HasAlphaVantageApiKey` und `ShareAlphaVantageApiKey`. Der gespeicherte API Key
wird nie im Klartext ausgeliefert.

### `PUT /api/user-settings/profile`

**Beschreibung:** Profil speichern, einschliesslich AlphaVantage-Key-Status.

Ein neu uebergebener `AlphaVantageApiKey` wird vor der Persistenz geschuetzt.
`ClearAlphaVantageApiKey = true` entfernt den gespeicherten Wert. Die
Sharing-Einstellung `ShareAlphaVantageApiKey` steuert nur, ob ein Admin-Key als
Fallback fuer andere Benutzer verwendet werden darf; sie gibt den Klartext-Key
nicht ueber die API aus.

### `PUT /api/user-settings/import-split`

**Beschreibung:** Import-Split-Einstellungen speichern.

### `PUT /api/user/settings/password`

**Beschreibung:** Ändert das Passwort des aktuell angemeldeten Benutzers nach Prüfung des bisherigen Passworts. Bei Erfolg wird das Auth-Cookie `FinanceManager.Auth` mit einem neuen JWT (rotierter Security Stamp) neu ausgestellt, damit die laufende Sitzung gültig bleibt.

**Berechtigung:** JWT-Bearer-Authentifizierung (`[Authorize]` auf `UserSettingsController`).

**Request-Body:** `ChangePasswordRequest`

```json
{
  "currentPassword": "alt",
  "newPassword": "neu-mit-1-ziffer"
}
```

**Parameter:**

| Name | Typ | Pflicht | Beschreibung |
|------|-----|---------|--------------|
| `CurrentPassword` | `string` | Ja | Bisheriges Passwort (`[Required]`) |
| `NewPassword` | `string` | Ja | Neues Passwort (`[Required]`, `[MinLength(8)]`); muss serverseitig die `Identity:Password`-Policy erfüllen |

**Antworten:**
- `204 No Content` bei erfolgreicher Änderung (Set-Cookie mit neuem Auth-Token).
- `400 ValidationProblem` bei ungültigem Payload.
- `400 ApiErrorDto` mit `Err_InvalidCurrentPassword` (falsches bisheriges Passwort), `Err_PasswordPolicyViolation` (Policy-Verletzung) oder `Err_UserNotFound`.
- `404 Not Found`, wenn der Benutzer nicht gefunden wird.

### `GET /api/admin/users`

**Beschreibung:** Benutzerverwaltung.

**Berechtigung:** Die Admin-User-Management-Endpunkte unter `api/admin/users` erfordern serverseitig die Rolle `Admin`. Authentifizierte Nicht-Admins erhalten `403 Forbidden`.

### `GET /api/admin/ip-blocks`

**Beschreibung:** IP-Blocklisten verwalten.

### `POST /api/setup/backups`

**Beschreibung:** Backup erstellen.

### `POST /api/setup/backups/upload`

**Beschreibung:** ZIP-Backup hochladen.

**Request:** `multipart/form-data` mit Datei.

**Validierung:** Es werden nur ZIP-Dateien mit genau einem zulässigen NDJSON-Eintrag (`backup.ndjson` oder `backup-*.ndjson`) akzeptiert. Die Standardlimits sind 100 MB komprimiert, 250 MB entpackt, maximal ein ZIP-Entry und Kompressionsverhältnis höchstens 25. Die Backup-Metadaten müssen `Type = "Backup"` und `Version = 3` enthalten. Die Request-Größe ist über `Backups:Security:MaxUploadBytes` begrenzt (plus Multipart-Overhead).

Die Datei wird unter einer servergenerierten Ablagekennung im benutzerbezogenen Verzeichnis `backups/{userId}` gespeichert; der angezeigte `FileName` bleibt der übergebene Name.

**Antworten:**
- `200 OK` mit `BackupDto` bei erfolgreichem Upload.
- `400 ApiErrorDto` bei leerer Datei, doppeltem Dateinamen oder ungültigem Backup-Format.

### `POST /api/setup/backups/{id}/apply`

**Beschreibung:** Backup synchron wiederherstellen. Der Restore ist destruktiv und ersetzt vorhandene Daten.

**Request-Body:** `BackupRestoreRequestDto`

```json
{
  "confirmationText": "backup-20260716120000.zip",
  "expectedFileName": "backup-20260716120000.zip"
}
```

`confirmationText` muss exakt dem gespeicherten Backup-Dateinamen entsprechen. `expectedFileName` ist optional, wird aber bei Angabe ebenfalls exakt gegen den gespeicherten Dateinamen geprüft.

**Antworten:**
- `204 No Content` bei erfolgreichem Restore.
- `404 Not Found`, wenn das Backup nicht existiert.
- `400 ApiErrorDto` bei fehlender/falscher Bestätigung, ungültiger Backup-Datei oder Importfehler.

### `POST /api/setup/backups/{id}/apply/start`

**Beschreibung:** Restore als Hintergrundtask starten. Der Task wird nur nach serverseitig erfolgreicher Dateinamen-Bestätigung angelegt.

**Request-Body:** `BackupRestoreRequestDto` wie bei `POST /api/setup/backups/{id}/apply`.

**Antworten:**
- `200 OK` mit `BackupRestoreStatusDto`, wenn der Restore-Task angelegt wurde.
- `404 Not Found`, wenn das Backup nicht existiert.
- `400 ApiErrorDto` bei fehlender/falscher Bestätigung.
- `409 ApiErrorDto`, wenn bereits ein Restore läuft oder in der Warteschlange steht.

### `GET /api/setup/backups/restore/status`

**Beschreibung:** Status des aktuellen oder letzten Restore-Hintergrundtasks abrufen.

### `POST /api/setup/backups/restore/cancel`

**Beschreibung:** Laufenden Restore-Hintergrundtask abbrechen.

### `GET /api/setup/update/status`

**Beschreibung:** Self-Update-Status abrufen, inklusive installierter Version,
verfuegbarer Version, Plattform, Lock, geplanter Installationszeit und
Release-Metadaten.

**Berechtigung:** Rolle `Admin`.

### `GET /api/setup/update/settings`

**Beschreibung:** Self-Update-Einstellungen abrufen.

**Berechtigung:** Rolle `Admin`.

### `PUT /api/setup/update/settings`

**Beschreibung:** Self-Update-Einstellungen speichern. Relevante Felder sind
Aktivierung, Start- und Enduhrzeit des taeglichen Prueffensters,
RepositoryOwner, RepositoryName, ManifestAssetName, geplante Uhrzeit, Servicename fuer das aktuelle System,
optionaler Windows-EXE-Pfad, WorkingDirectory und HealthTimeoutSeconds.

**Berechtigung:** Rolle `Admin`.

### `POST /api/setup/update/check`

**Beschreibung:** Update-Manifest aus der konfigurierten Quelle abrufen
(GitHub-Release oder lokaler Ordner, gesteuert ueber `Updates:SourceType`),
passendes Asset fuer die aktuelle Runtime auswaehlen, ZIP laden (sofern
`Updates:EnableAutomaticDownload` aktiviert ist) und gegen Manifest sowie
sichere ZIP-Eintragspfade validieren.

**Berechtigung:** Rolle `Admin`.

### `POST /api/setup/update/schedule`

**Beschreibung:** Geplante Installationszeit speichern. Der Scheduler startet
ein vorbereitetes Update bei erreichter Uhrzeit automatisch mit Downtime-
Bestaetigung im Serverpfad.

**Request-Body:** `UpdateScheduleRequest`

```json
{
  "scheduledInstallTime": "02:30:00"
}
```

`scheduledInstallTime = null` entfernt die geplante Uhrzeit.

**Berechtigung:** Rolle `Admin`.

### `POST /api/setup/update/install/start`

**Beschreibung:** Vorbereitetes Update installieren. Der Request muss
`ConfirmDowntime = true` enthalten. Vor dem Start validiert der Server Lock,
Paketstatus, Service-/EXE-Ziel und erzeugt ein externes Update-Skript.

**Antworten:**
- `200 OK` mit `UpdateStatusDto`, wenn der externe Installationsprozess
  gestartet wurde.
- `400 ApiErrorDto`, wenn Downtime-Bestaetigung, Service-/EXE-Konfiguration
  oder Installationsvalidierung fehlen.
- `404 ApiErrorDto`, wenn kein vorbereitetes Updatepaket vorhanden ist.
- `409 ApiErrorDto`, wenn ein Update-Lock aktiv ist.

### `POST /api/setup/update/lock/reset`

**Beschreibung:** Update-Lock administrativ zuruecksetzen. Der Reset wird
abgelehnt, wenn kein Lock vorhanden ist, die Lock-Datei juenger als das
konfigurierte Health-Timeout ist, die Lock-Datei nicht geloescht werden kann
oder ein sonstiger technischer Reset-Fehler auftritt. Der Endpunkt ist fuer
verwaiste Installationslocks gedacht. Reset-Fehler werden mit eigenen Fehlercodes
zurueckgegeben: `Err_Update_Reset_NoLock`, `Err_Update_Reset_LockNotStale`,
`Err_Update_Reset_DeleteFailed` oder `Err_Update_Reset_Failed`. Die Meldung
`Err_Update_InstallRunning` wird nicht als pauschaler Reset-Fehler verwendet.

**Berechtigung:** Rolle `Admin`.

### `GET /api/notifications`

**Beschreibung:** Benachrichtigungen laden.

### `GET /api/background-tasks/active`

**Beschreibung:** Laufende und wartende Hintergrundtasks des aktuellen Benutzers laden.

**Berechtigung:** JWT-Bearer-Authentifizierung. Nicht authentifizierte Anfragen werden mit `401 Unauthorized` abgelehnt.

**UI-Verhalten:** Das globale Statuspanel ruft diesen Endpunkt nur bei authentifiziertem Benutzerkontext wiederkehrend auf. Erhält das Panel während einer laufenden Sitzung dennoch `401 Unauthorized`, stoppt es das Polling für die aktuelle Komponenteninstanz.

### `DELETE /api/background-tasks/{id}`

**Beschreibung:** Laufenden Hintergrundtask abbrechen oder wartenden Hintergrundtask entfernen, sofern der Task dem aktuellen Benutzer gehört.

**Berechtigung:** JWT-Bearer-Authentifizierung.

### `POST /api/background-tasks/aggregates/rebuild`

**Beschreibung:** Rebuild von Aggregaten starten.

---

## security.txt

### `GET /security.txt` und `GET /.well-known/security.txt`

**Beschreibung:** RFC-9116-konformen Plaintext abrufen.

**Berechtigung:** Keine (öffentlich, `[AllowAnonymous]`).

**Antworten:**
- `200 OK` mit `Content-Type: text/plain; charset=utf-8` wenn `Contact` konfiguriert ist.
- `503 Service Unavailable` mit `{ "error": "security.txt is not configured yet." }` wenn das Kontaktfeld noch leer ist.

---

### `GET /.well-known/security.md`

**Beschreibung:** Markdown-Darstellung der security.txt abrufen. Jede Direktive wird als `## Direktive` Abschnittsüberschrift gerendert.

**Berechtigung:** Keine (öffentlich).

**Antworten:**
- `200 OK` mit `Content-Type: text/markdown; charset=utf-8`
- `503 Service Unavailable` wenn nicht konfiguriert.

---

### `GET /.well-known/security.html`

**Beschreibung:** HTML-Darstellung der security.txt abrufen. Jede Direktive wird als `<section><h2>…</h2><p>…</p></section>` gerendert. Werte werden HTML-enkodiert ausgegeben.

**Berechtigung:** Keine (öffentlich).

**Antworten:**
- `200 OK` mit `Content-Type: text/html; charset=utf-8`
- `503 Service Unavailable` wenn nicht konfiguriert.

---

### `GET /api/admin/security-txt`

**Beschreibung:** Aktuelle security.txt-Einstellungen als `SecurityTxtSettingsDto` laden.

**Berechtigung:** JWT-Bearer, Rolle `Admin`.

**Antworten:**
- `200 OK` mit `SecurityTxtSettingsDto`.
- `403 Forbidden` ohne Admin-Rolle.

**Beispielantwort:**
```json
{
  "contact": "mailto:security@example.com",
  "expires": "2027-01-01T00:00:00+00:00",
  "canonical": "https://security.example.com/.well-known/security.txt",
  "encryption": null,
  "acknowledgments": null,
  "preferredLanguages": "de, en",
  "policy": null,
  "hiring": null
}
```

---

### `PUT /api/admin/security-txt`

**Beschreibung:** security.txt-Einstellungen aktualisieren.

**Berechtigung:** JWT-Bearer, Rolle `Admin`.

**Request-Body:** `SecurityTxtSettingsUpdateRequest`

```json
{
  "contact": "mailto:security@example.com",
  "expires": "2027-01-01T00:00:00+00:00",
  "canonical": "https://security.example.com/.well-known/security.txt",
  "encryption": "https://example.com/pgp-key.asc",
  "acknowledgments": null,
  "preferredLanguages": "de, en",
  "policy": null,
  "hiring": null
}
```

**Parameter:**

| Name | Typ | Pflicht | Max. Länge | Beschreibung |
|------|-----|---------|-----------|--------------|
| `Contact` | `string` | Ja | 2048 | URI oder mailto-Adresse |
| `Expires` | `DateTimeOffset` | Ja | – | ISO-8601-Ablaufdatum |
| `Canonical` | `string?` | Nein | 2048 | Absolute HTTPS-URL ohne Query/Fragment; kein localhost/Loopback |
| `Encryption` | `string?` | Nein | 2048 | URI zum öffentlichen Schlüssel |
| `Acknowledgments` | `string?` | Nein | 2048 | URI zur Danksagungsseite |
| `PreferredLanguages` | `string?` | Nein | 2048 | Kommagetrennte BCP-47-Tags |
| `Policy` | `string?` | Nein | 2048 | URI zur Sicherheitsrichtlinie |
| `Hiring` | `string?` | Nein | 2048 | URI zur Stellenausschreibungsseite |

**Antworten:**
- `204 No Content` bei Erfolg.
- `400 ValidationProblem` bei fehlenden Pflichtfeldern, ungültigem `Canonical` oder überschrittener Maximallänge.
- `403 Forbidden` ohne Admin-Rolle.

---

## Well-Known-Endpunkte

### `GET /.well-known/change-password`

**Beschreibung:** W3C-Well-Known-URI (RFC 8615), der per HTTP-Weiterleitung auf die konfigurierte Passwort-ändern-Seite verweist — u. a. für Browser und Passwortmanager als standardisierte Auffind-Adresse. Der Endpunkt ist pfadbasiert und schema-/hostname-unabhängig.

**Berechtigung:** Keine (öffentlich, `[AllowAnonymous]` auf `WellKnownController.GetChangePasswordRedirectAsync`).

**Antworten:**
- `302 Found` mit `Location`-Header auf die konfigurierte `ChangePasswordUrl` (lokaler Pfad oder absolute `http`/`https`-URL) und leerem Body.
- `403 Forbidden` bei gesperrter IP (`IpBlockMiddleware`).

Ohne gültige gespeicherte Konfiguration wird auf den Standard `/change-password` weitergeleitet (`WellKnownSettings.DefaultChangePasswordUrl`).

---

### `GET /api/admin/well-known`

**Beschreibung:** Aktuelle Well-Known-Einstellungen als `WellKnownSettingsDto` laden (`WellKnownController.GetSettingsAsync`).

**Berechtigung:** JWT-Bearer, Rolle `Admin`.

**Antworten:**
- `200 OK` mit `WellKnownSettingsDto`.
- `403 Forbidden` ohne Admin-Rolle.

**Beispielantwort:**
```json
{
  "changePasswordUrl": "/change-password"
}
```

---

### `PUT /api/admin/well-known`

**Beschreibung:** Well-Known-Einstellungen aktualisieren (`WellKnownController.UpdateSettingsAsync`). Änderungen wirken sofort auf den nächsten Aufruf des öffentlichen Endpunkts (kein Caching).

**Berechtigung:** JWT-Bearer, Rolle `Admin`.

**Request-Body:** `WellKnownSettingsUpdateRequest`

```json
{
  "changePasswordUrl": "/change-password"
}
```

**Parameter:**

| Name | Typ | Pflicht | Max. Länge | Beschreibung |
|------|-----|---------|-----------|--------------|
| `ChangePasswordUrl` | `string` | Ja | 2048 | Lokaler Root-Pfad (`/…`, nicht `//…`) oder absolute `http`-/`https`-URL (`IValidatableObject`-Prüfung) |

**Antworten:**
- `204 No Content` bei Erfolg.
- `400 ValidationProblem` bei fehlendem oder strukturell ungültigem Wert.
- `403 Forbidden` ohne Admin-Rolle.
