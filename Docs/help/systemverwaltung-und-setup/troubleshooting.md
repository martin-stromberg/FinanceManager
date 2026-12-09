← [Zurück zur Übersicht](index.md)

# Systemverwaltung und Setup — Fehlerbehebung

## `security.txt` liefert HTTP 503

**Symptom:** Aufruf von `/security.txt` oder `/.well-known/security.txt` liefert `503 Service Unavailable`.

**Ursache:** Das Pflichtfeld `Contact` ist in den `security.txt`-Einstellungen noch leer.

**Lösung:**
1. Als Administrator den Setup-Bereich **security.txt** öffnen.
2. Ein gültiges Feld **Kontakt** (z. B. `mailto:security@example.com`) und ein Ablaufdatum in der Zukunft eintragen.
3. Speichern und die öffentliche Adresse erneut aufrufen.

## Speichern schlägt wegen `Canonical` fehl

**Symptom:** Beim Speichern der `security.txt`-Einstellungen erscheint ein Validierungsfehler.

**Ursache:** Der Wert in **Canonical** erfüllt die Regeln für öffentliche HTTPS-Adressen nicht.

**Lösung:**
1. Prüfen, dass `Canonical` eine absolute `https://`-URL ist.
2. Query-String (`?`) und Fragment (`#`) entfernen.
3. Keine localhost- oder Loopback-Adresse verwenden.
4. Erneut speichern.

> **Hinweis:** Ein leeres `Canonical`-Feld ist erlaubt.

## `Canonical` bleibt leer und Ausgabe bricht serverseitig ab

**Symptom:** Nach dem Leeren von `Canonical` wird keine gültige Ausgabe erzeugt und im Betrieb tritt ein Konfigurationsfehler auf.

**Ursache:** Der Fallback auf `Api:BaseAddress` kann nicht gebildet werden, weil der Wert fehlt oder keine absolute URL ist.

**Lösung:**
1. `Api:BaseAddress` in der Serverkonfiguration setzen.
2. Auf absolute URL prüfen (z. B. `https://finance.example.com/`).
3. Anwendung neu starten und Ausgabe erneut prüfen.

## Passwort ändern meldet „Das aktuelle Passwort ist nicht korrekt."

**Symptom:** Auf der Seite **Passwort ändern** erscheint nach dem Absenden die Meldung „Das aktuelle Passwort ist nicht korrekt.".

**Ursache:** Die Eingabe im Feld **Aktuelles Passwort** stimmt nicht mit dem bisherigen Passwort überein.

**Lösung:**
1. Das aktuelle Passwort erneut eingeben (Groß-/Kleinschreibung und Tastaturlayout prüfen).
2. Erneut auf **Passwort ändern** klicken.

> **Hinweis:** Wer das aktuelle Passwort nicht mehr kennt, muss es von einem Administrator zurücksetzen lassen; eine Wiederherstellung ohne Administrator ist nicht möglich.

## Passwort ändern meldet „Das neue Passwort erfüllt die Passwort-Richtlinien nicht."

**Symptom:** Auf der Seite **Passwort ändern** erscheint nach dem Absenden die Meldung „Das neue Passwort erfüllt die Passwort-Richtlinien nicht.".

**Ursache:** Das neue Passwort verstößt gegen die konfigurierten Passwort-Regeln (unter anderem mindestens 8 Zeichen und mindestens eine Ziffer).

**Lösung:**
1. Ein längeres Passwort mit mindestens einer Ziffer wählen.
2. Die Eingabe unter **Neues Passwort bestätigen** exakt wiederholen.
3. Erneut absenden.

## Nach der Passwortänderung sind andere Geräte abgemeldet

**Symptom:** Nach einer erfolgreichen Passwortänderung müssen Sie sich auf anderen Geräten oder in anderen Browsern neu anmelden.

**Ursache:** Das ist gewolltes Sicherheitsverhalten — beim Passwortwechsel werden alle bisher ausgestellten Anmeldetoken ungültig.

**Lösung:**
1. Auf den betroffenen Geräten mit dem neuen Passwort anmelden.

> **Hinweis:** Die Sitzung, in der die Passwortänderung erfolgte, bleibt ohne Neueingabe angemeldet.

## Registrierungsseite leitet auf die Anmeldung um

**Symptom:** Der Aufruf von `/register` führt auf die Anmeldeseite, obwohl ein neues Konto benötigt wird.

**Ursache:** Die Selbstregistrierung ist auf den ersten Benutzer beschränkt und es existiert bereits mindestens ein Konto.

**Lösung:**
1. Als Administrator anmelden.
2. Das neue Konto über die Benutzerverwaltung anlegen.
3. Alternativ die offene Selbstregistrierung per Konfiguration `Auth:AllowSelfRegistration = true` aktivieren (Neustart erforderlich).

## Login antwortet mit HTTP 429 oder „zu viele Anmeldeversuche“

**Symptom:** `POST /api/auth/login` liefert `429 Too Many Requests` bzw. die Loginseite zeigt eine vorübergehende Sperr-Meldung, obwohl kein fachlicher Benutzer-Lockout vorliegt.

**Ursache:** Das client-IP-basierte Login-Rate-Limit der Policy `auth-login` (Standard: 30 Requests je 30 Sekunden) wurde überschritten. Erfolgreiche, fehlgeschlagene und ungültige Login-Requests zählen gleichermaßen.

**Lösung:**
1. Das kurze Zeitfenster abwarten und die Anmeldung erneut versuchen.
2. Prüfen, ob viele legitime Clients dieselbe öffentliche Adresse verwenden (NAT, Firmennetz, zentraler Proxy). In diesem Fall `RateLimiting:AuthLogin:PermitLimit` erhöhen oder `RateLimiting:AuthLogin:WindowSeconds` verkürzen.
3. Bei Reverse-Proxy-Betrieb sicherstellen, dass `ReverseProxy:KnownProxies` oder `ReverseProxy:KnownNetworks` korrekt gesetzt ist. Ohne vertrauenswürdige Proxy-Konfiguration wird die Proxy-Adresse als Quelle verwendet und alle Clients teilen sich ein Kontingent.
4. Nicht positive oder ungültige Werte korrigieren — sie werden als Fehlkonfiguration behandelt und können den Start verhindern.

## API antwortet mit HTTP 429 auf Registrierung oder `users/exists`

**Symptom:** `POST /api/auth/register` oder `GET /api/users/exists` liefern `429 Too Many Requests`.

**Ursache:** Das Rate-Limit der Policy `auth-sensitive` (Standard: 20 Aufrufe je 10 Sekunden pro Quelladresse) wurde überschritten. Das Kontingent ist unabhängig vom Login-Rate-Limit.

**Lösung:**
1. Das Zeitfenster abwarten und den Aufruf wiederholen.
2. Bei legitimen Engpässen (z. B. viele Clients hinter derselben Adresse) die Grenzen über `RateLimiting:AuthSensitive:PermitLimit` und `RateLimiting:AuthSensitive:WindowSeconds` anheben.

> **Hinweis:** Läuft die Anwendung hinter einem Reverse-Proxy ohne konfigurierte `ReverseProxy:KnownProxies`/`KnownNetworks`, teilen alle Clients die Partition der Proxy-Adresse — siehe nächster Abschnitt.

## Hinter einem Reverse-Proxy stimmen Client-IP oder Protokoll nicht

**Symptom:** Rate-Limits oder IP-Sperren greifen auf die Proxy-Adresse statt auf die Client-Adresse, oder das Schema wird als HTTP statt HTTPS erkannt.

**Ursache:** Forwarded-Headers werden nur von vertrauenswürdigen Proxies berücksichtigt; ohne Eintrag werden sie ignoriert.

**Lösung:**
1. Die Adresse(n) des Reverse-Proxys unter `ReverseProxy:KnownProxies` (IPs) oder `ReverseProxy:KnownNetworks` (CIDR-Subnetze, semikolongetrennt) eintragen.
2. Anwendung neu starten und die übernommene Client-Adresse prüfen.

> **Hinweis:** Direkter HTTP-Zugriff im LAN benötigt keine Konfiguration und bleibt funktionsfähig.

## Anmeldung erfolgreich, aber die Oberfläche lädt keine Daten (interne 401)

**Symptom:** Der Login ist serverseitig erfolgreich und das Auth-Cookie wird gesetzt, aber die Oberfläche zeigt anschließend keine Daten bzw. kehrt auf die Anmeldeseite zurück. Im Serverlog erscheinen interne API-Aufrufe mit `401` ohne jede Token-Validierungsfehlermeldung (`Bearer was not authenticated`).

**Ursache:** Die serverseitigen internen API-Aufrufe erreichen die Anwendung ohne Bearer-Token. Typische Konstellationen:

1. Die Anwendung läuft in einer veralteten Programmversion hinter einem TLS-terminierenden Reverse-Proxy: Die internen Aufrufe nahmen den öffentlichen Umweg über den Proxy („Hairpin"), dessen origin-übergreifender HTTP→HTTPS-Redirect den `Authorization`-Header verwirft. Behoben — interne Aufrufe zielen in der plain-HTTP-Topologie automatisch direkt auf den eigenen Listener (siehe [Server-Installation](server-installation.md), Abschnitt B).
2. `Api:BaseAddress` ist explizit auf eine öffentliche oder anderweitig redirectende Adresse gesetzt — der konfigurierte Wert hat stets Vorrang und umgeht damit die automatische Listener-Adressierung.
3. Gemischte Topologie: Die Anwendung lauscht gleichzeitig auf HTTP **und** HTTPS (oder ein HTTPS-Port ist konfiguriert) hinter einem TLS-terminierenden Proxy. In dieser Kombination kann keine sichere interne Adresse automatisch abgeleitet werden; ohne explizite Konfiguration bleibt der öffentliche Umweg bestehen.

**Lösung:**
1. Die Programmversion aktualisieren, falls sie den Loopback-Fix noch nicht enthält.
2. Ein gesetztes `Api:BaseAddress` prüfen: In der Standard-Reverse-Proxy-Topologie leer lassen oder direkt auf den internen plain-HTTP-Listener zeigen lassen (z. B. `Api__BaseAddress=http://127.0.0.1:5003` — bei Unterpfad-Betrieb inklusive PathBase, z. B. `http://127.0.0.1:5003/finance`).
3. Bei gemischten HTTP+HTTPS-Listenern hinter einem TLS-terminierenden Proxy: Diese Topologie ist nicht automatisch abgedeckt. Ein plain-HTTP-Wert in `Api:BaseAddress` ist hier **keine** funktionierende Lösung, weil `UseHttpsRedirection` auch den explizit adressierten plain-HTTP-Self-Call auf HTTPS redirecten und .NET dabei den `Authorization`-Header erneut verwerfen würde. Empfohlen ist, den internen HTTPS-Listener/HTTPS-Port zu entfernen und die Anwendung plain-HTTP-only hinter dem Proxy zu betreiben (danach greift die automatische Listener-Adressierung); erst dann `Api:BaseAddress` wie unter 2. leer lassen oder auf den plain-HTTP-Listener zeigen. Wo gemischte Listener bewusst beibehalten werden (Betreiberfall ohne produktseitig garantierte Abhilfe), müsste `Api:BaseAddress` eine HTTPS-Adresse ohne weiteren Redirect und mit für die Server-Zertifikatsvalidierung passendem/vertrauenswürdigem Zertifikat sein — typischerweise der öffentliche HTTPS-Endpunkt, sofern Hairpin/DNS/Zertifikat funktionieren; zusätzlich muss die Forwarded-Headers-Vertrauenskonfiguration (`ReverseProxy:KnownProxies`/`KnownNetworks`) korrekt sein, damit öffentlicher HTTPS-Verkehr nicht selbst falsch redirectet wird (Details siehe [Server-Installation](server-installation.md), Abschnitt B). Anschließend die Anwendung neu starten.

**Diagnose:** Zur produktiven Nachdiagnose kann die nicht-sensitive `AuthHandoff.*`-Diagnose auf Debug-Level aktiviert werden. Sie protokolliert ausschließlich boolesche Zustände (z. B. Token vorhanden ja/nein), Auflösungs- und Host-Klassen der internen Basisadresse sowie Pfadklassen, in denen GUIDs, numerische IDs und IBANs maskiert sind; Query-Werte werden grundsätzlich nicht protokolliert. Tokens, Cookies, Handoff-Keys und Benutzer-IDs sind niemals Teil dieser Ereignisse. Im Produktionsdefault ist die Diagnose inert (Debug-Level unterhalb der konfigurierten Schwellwerte). Aktivierung per Environment-Variablen und Neustart:

```bash
Logging__LogLevel__FinanceManager.Web.Infrastructure.Auth=Debug
Logging__LogLevel__FinanceManager.Web.Infrastructure.RequestLoggingMiddleware=Debug
Logging__LogLevel__InternalApiBaseAddress=Debug
```

Das Ereignis `AuthHandoff.InternalApiBaseAddress` zeigt je Client-Erzeugung den Auflösungspfad (`configured`/`loopback`/`request-derived`/`fallback`); `Resolution=loopback` belegt die aktive Listener-Adressierung. Nach der Diagnose sollten die Variablen wieder entfernt werden.

> **Hinweis:** Die interne Listener-Adressierung ist unabhängig von der Forwarded-Headers-Konfiguration — der Login funktioniert auch ohne eingetragene `ReverseProxy:KnownProxies`/`KnownNetworks`. Diese Konfiguration bleibt dennoch erforderlich, damit Client-IP und Protokoll korrekt übernommen werden (Rate-Limits, IP-Sperren, Cookie-`Secure`-Attribut) — siehe vorheriger Abschnitt.

## Backup-Datei kann nach dem Update nicht heruntergeladen werden

**Symptom:** Ein vor dem Update erstelltes Backup lässt sich nicht herunterladen oder wiederherstellen (`404`).

**Ursache:** Beim ersten Start werden Dateien aus dem früheren gemeinsamen `backups`-Ordner in die benutzerbezogenen Verzeichnisse `backups/{userId}` verschoben. Konnte eine Datei nicht verschoben werden (z. B. fehlende Datei oder Dateisystemfehler), zeigt der Eintrag auf einen nicht auflösbaren Pfad.

**Lösung:**
1. Die Anwendungslogs nach dem Start auf Warnungen der Backup-Storage-Migration prüfen.
2. Die Datei manuell aus `backups/` in das Verzeichnis `backups/{userId}` des Besitzers verschieben und die Anwendung neu starten (die Migration ist idempotent).

## Nach einem Restore fehlen einzelne Einträge

**Symptom:** Nach dem Wiederherstellen eines Backups fehlen einzelne Kontoauszugs-Einträge, Benachrichtigungen, Kontofreigaben oder verknüpfte IBANs — obwohl sie im Backup enthalten waren.

**Ursache:** Der Import toleriert Dubletten und nicht auflösbare Verweise, statt den Restore abzubrechen. Übersprungen werden unter anderem `StatementEntries` mit bereits vorhandenem `RawHash` (globaler Unique-Index), bereits vorhandene `Notifications`, doppelte `StatementImports`/`AccountShares`/`AccountLinkedIbans` sowie Einträge, deren Konto oder Kontoauszugs-Import nicht im Backup enthalten ist.

**Lösung:**
1. Die Anwendungslogs auf Warnungen der Form `ImportVersion3: ... skipped - duplicate` prüfen — dort steht, welche Einträge übersprungen wurden.
2. Soll der Bestand vollständig ersetzt werden, den destruktiven Restore (Vorhandene Daten ersetzen) verwenden statt eines Merge-Imports.

> **Hinweis:** Kontofreigaben auf Konten anderer Benutzer behalten beim Restore ihre ursprüngliche Referenz und bleiben auf derselben Installation gültig; auf einer anderen Installation können sie ins Leere zeigen.

## Restore mit einer älteren Programmversion hat Daten verloren

**Symptom:** Nach einem Restore, der mit einer Programmversion vor dieser Korrektur ausgeführt wurde, fehlen die Kontoauszugs-Import-Historie, die Benachrichtigungen und die Kontofreigaben — obwohl sie im Backup enthalten waren.

**Ursache:** Frühere Versionen löschten `StatementImports`/`StatementEntries`, `Notifications` und `AccountShares` beim Restore, schrieben die Sektionen aber nicht zurück. Zusätzlich waren `AccountLinkedIbans` und `PortfolioKpiConfigurations` gar nicht im Backup enthalten.

**Lösung:**
1. Die Programmversion aktualisieren — ab dieser Version werden alle Sektionen wiederhergestellt.
2. Verlorene Daten lassen sich nicht nachträglich aus dem Restore zurückholen: Die Kontoauszugs-Import-Historie kann durch erneutes Einlesen der Kontoauszugsdateien neu aufgebaut werden; Benachrichtigungen und Freigaben müssen neu entstehen beziehungsweise neu vergeben werden.

> **Hinweis:** Vor jedem Restore empfiehlt es sich, ein frisches Backup anzulegen — erst recht vor dem ersten Restore nach einem Programmupdate.

## `/.well-known/change-password` leitet nicht auf das gewünschte Ziel weiter

**Symptom:** Der Aufruf von `/.well-known/change-password` landet auf einer anderen Seite als erwartet.

**Ursache:** Die hinterlegte **Passwort-ändern-URL** in der Setup-Sektion **Well-Known** ist nicht gesetzt, ungültig oder verweist auf ein anderes Ziel. Ungültige gespeicherte Werte werden durch den Standard `/change-password` ersetzt.

**Lösung:**
1. Als Administrator den Setup-Bereich **Well-Known** öffnen.
2. Das Feld **Passwort-ändern-URL** prüfen und korrigieren (lokaler Pfad mit führendem `/` oder absolute `http`/`https`-Adresse).
3. Speichern und die öffentliche Adresse erneut aufrufen.
