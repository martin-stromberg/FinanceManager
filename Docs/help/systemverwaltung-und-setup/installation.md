← [Zurück zur Übersicht](index.md)

# Systemverwaltung und Setup — Installation und Konfiguration

## Voraussetzungen

- Laufende Anwendung mit Datenbankmigrationen — das vorgelagerte Setup des
  Servers (Artefakt-Bezug, Service-Account, systemd-Unit, Reverse-Proxy) ist in
  der [Server-Installation](server-installation.md) beschrieben.
- Konfigurierte Authentifizierung und lokalisierte Ressourcen.

## Installationsschritte

1. Anwendung starten und initiale Migration/Seeding ausführen.
2. Administratorbenutzer anlegen.
3. Setup-Bereiche über die Seite `setup` prüfen.

## Konfiguration

| Parameter | Typ | Standardwert | Beschreibung |
|-----------|-----|--------------|--------------|
| `Jwt:Key` | string | leer | HMAC-Signaturschluessel fuer JWTs. In produktionsnahen Umgebungen muss der Wert extern bereitgestellt werden, z. B. ueber `Jwt__Key`, und mindestens 32 UTF-8-Bytes Schluesselmaterial enthalten. |
| `Jwt:Issuer` | string | `financemanager` | Erwarteter Token-Issuer fuer Ausstellung und Validierung. Bereitstellung per `Jwt__Issuer` ist moeglich. |
| `Jwt:Audience` | string | `financemanager` | Erwartete Token-Audience fuer Ausstellung und Validierung. Bereitstellung per `Jwt__Audience` ist moeglich. |
| `Jwt:LifetimeMinutes` | int | `30` | JWT- und Cookie-Lebensdauer in Minuten. Betriebsstandard ist `30`; produktionsnah muss der Wert groesser als `0` sein und darf maximal `1440` betragen. Bereitstellung per `Jwt__LifetimeMinutes` ist moeglich. |
| `Jwt:MinimumRenewalWindowMinutes` | int | `5` | Positive Untergrenze des Erneuerungsfensters in Minuten. Beide Refreshpfade verwenden das Maximum aus dieser Untergrenze und halber Tokenlaufzeit. Bereitstellung per `Jwt__MinimumRenewalWindowMinutes` ist moeglich. |
| `DataProtection:KeysPath` | string | leer | Optionaler Dateisystempfad fuer den ASP.NET-Core-Data-Protection-Key-Ring. Fuer produktionsnahe Deployments mit persistent verschluesselten AlphaVantage API Keys sollte der Pfad auf ein dauerhaftes, gesichertes Volume zeigen. |
| `Api:BaseAddress` | string | leer | Explizite Basisadresse des serverseitigen internen API-Clients. Bleibt der Wert leer, wird die Adresse automatisch abgeleitet — in der Reverse-Proxy-Topologie (nur plain-HTTP-Listener) direkt auf den eigenen Listener, siehe [Server-Installation](server-installation.md), Abschnitt B. Der Wert hat bei gesetzter Konfiguration immer Vorrang und ist in der Standard-Reverse-Proxy-Topologie nicht erforderlich. Sonderfall gemischte HTTP+HTTPS-Listener hinter einem TLS-terminierenden Proxy: nicht automatisch abgedeckt — empfohlen ist, den internen HTTPS-Listener/HTTPS-Port zu entfernen und plain-HTTP-only zu betreiben, denn ein plain-HTTP-Wert ist dort wegen `UseHttpsRedirection` keine funktionierende Lösung (der Self-Call würde ebenfalls auf HTTPS redirectet und verlöre den `Authorization`-Header); Details siehe [Server-Installation](server-installation.md), Abschnitt B. Wird zusätzlich als Fallback für `security.txt`-`Canonical` verwendet, wenn im Setup kein eigener Canonical-Wert gepflegt ist; dafür muss er als absolute URI konfiguriert sein. |
| `Updates:Enabled` | bool | `false` | Aktiviert die automatische Suche nach Updates. |
| `Updates:HostedServicesEnabled` | bool | `true` | Aktiviert die Hintergrunddienste fuer Updatepruefung und geplante Installation. |
| `Updates:SourceType` | string | `Github` | Update-Quelle: `Github` (Releases aus GitHub) oder `LocalFolder` (Manifest und Pakete aus lokalem Verzeichnis). |
| `Updates:LocalFolderPath` | string? | `null` | Lokales Verzeichnis mit Update-Manifest und Paketen (nur fuer `SourceType: LocalFolder`). |
| `Updates:IncludePrereleases` | bool | `false` | Beruecksichtigt GitHub-Vorabversionen bei automatischen und manuellen Update-Pruefungen, wenn aktiviert. |
| `Updates:EnableAutomaticDownload` | bool | `true` | Automatischer Download des Update-Pakets, sobald eine neuere Version erkannt wird. |
| `Updates:EnableAutomaticInstallation` | bool | `false` | Automatische Installation des vorbereiteten Update-Pakets zu konfigurierter Zeit oder bei nachfolgenden Hintergrundueberpruefungen. |
| `Updates:RepositoryOwner` / `Updates:RepositoryName` | string | `martin-stromberg` / `FinanceManager` | GitHub-Repository fuer `SourceType: Github`. Wird ignoriert bei `SourceType: LocalFolder`. |
| `Updates:ManifestAssetName` | string | `update.json` | Release-Asset mit Update-Metadaten (Github) oder Dateiname im lokalen Verzeichnis. |
| `Updates:WorkingDirectory` | string | `updates` | Betriebsverzeichnis fuer Pending-Paket, Status, Lock, Staging und Skripte. |
| `Updates:SourceCheckStartTime` | time | `20:00:00` | Beginn des taeglichen Zeitfensters fuer automatische Update-Pruefungen. |
| `Updates:SourceCheckEndTime` | time | `06:00:00` | Ende des taeglichen Zeitfensters; Fenster ueber Mitternacht werden unterstuetzt. |
| `Updates:ServiceName` | string? | leer | Service-Override fuer die aktuelle Plattform. Unter Windows ist dies der Windows-Dienst, unter Linux der systemd-Service. |
| `Updates:ExecutablePath` | string? | leer | Windows-Fallback ohne Service; muss absolut im aktuellen Anwendungsverzeichnis liegen. |
| `Updates:HealthTimeoutSeconds` | int | `120` | Maximale Wartezeit der Setup-UI auf die Wiedererreichbarkeit von `/health`. |
| `Updates:StopHostAfterScriptStart` | bool | `false` | Beendet den Host nach erfolgreichem Start des Installationsskripts. Standardverhalten bleibt, dass der Host laeuft. |
| `Updates:MaxAssetBytes` | int | `536870912` | Maximalgroesse eines Update-Pakets in Bytes (512 MB). |
| `ImportSplitMode` | Enum | `MonthlyOrFixed` | Strategie für Import-Splitting |
| `ImportMaxEntriesPerDraft` | int | `250` | Max. Entwurfszeilen pro Draft |
| `ImportMonthlySplitThreshold` | int? | `250` | Schwellwert für Monats-Split |
| `ImportMinEntriesPerDraft` | int | `8` | Min. Entwurfszeilen pro Draft |
| `MassImportDialogPolicy` | Enum | `OnMissingInformation` | Dialogverhalten im Massenimport |
| `Auth:AllowSelfRegistration` | bool | `false` | Öffnet die Selbstregistrierung für weitere Benutzer. Im Standard (`false`) kann sich nur der allererste Benutzer selbst registrieren; weitere Konten legt ein Administrator an. Bereitstellung per `Auth__AllowSelfRegistration` ist möglich. |
| `MassImport:MaxRequestBytes` | long | `150000000` | Maximale Request-Body-Größe des Massenimport-Endpunkts (ca. 143 MB; deckt die Base64-Inflation von `MaxTotalContentBytes` ab). |
| `MassImport:MaxFiles` | int | `50` | Maximale Dateianzahl pro Massenimport-Batch. |
| `MassImport:MaxBytesPerFile` | long | `10485760` | Maximale Rohbytes pro Datei im Massenimport (10 MB). |
| `MassImport:MaxTotalContentBytes` | long | `104857600` | Maximale Summe aller Dateiinhalte pro Batch (100 MB). |
| `Attachments:MaxSizeBytes` | long | `10485760` | Upload-Größenlimit für Anhänge sowie Symbol- und Kursimport-Uploads (10 MB). |
| `RateLimiting:AuthLogin:PermitLimit` | int | `30` | Zulässige Login-Aufrufe je Zeitfenster und Client-IP für `POST /api/auth/login` (Environment-Variable `RateLimiting__AuthLogin__PermitLimit`). |
| `RateLimiting:AuthLogin:WindowSeconds` | int | `30` | Fenstergröße des Login-Rate-Limits in Sekunden (Environment-Variable `RateLimiting__AuthLogin__WindowSeconds`). |
| `RateLimiting:AuthSensitive:PermitLimit` | int | `20` | Zulässige Aufrufe je Zeitfenster für die `auth-sensitive`-Endpunkte (Registrierung, `users/exists`) pro Quelladresse. |
| `RateLimiting:AuthSensitive:WindowSeconds` | int | `10` | Fenstergröße des Rate-Limits in Sekunden. |
| `ReverseProxy:KnownProxies` | string | leer | Semikolongetrennte IPs vertrauenswürdiger Reverse-Proxies, deren `X-Forwarded-For`-/`X-Forwarded-Proto`-Header berücksichtigt werden. |
| `ReverseProxy:KnownNetworks` | string | leer | Semikolongetrennte CIDR-Netze vertrauenswürdiger Proxies (z. B. `10.0.0.0/24;fd00::/8`). |
| `AllowedHosts` | string | `*` | Host-Header-Filterung (derzeit nicht ausgewertet — die Host-Filter-Middleware ist in der Anwendung nicht registriert). `*` lässt direkten HTTP-Zugriff per LAN-IP/Hostname und Zugriff hinter einem Reverse-Proxy zu; eine deployment-spezifische semikolongetrennte Liste erlaubter Hostnamen/IPs kann vorsorglich für künftige Versionen hinterlegt werden, hat aber aktuell keine Wirkung. |

## JWT-Konfiguration

Die Anwendung bindet die JWT-Einstellungen aus dem Abschnitt `Jwt`. In
produktionsnahen Umgebungen, also allen Umgebungen ausser `Development`, wird
die Konfiguration beim Start validiert. Der Start bricht ab, wenn
Pflichtwerte fehlen oder unsicher sind. Dadurch werden Deployments mit leerem
Secret, Platzhalterwerten oder zu langer Token-Lebensdauer nicht gestartet.

Fuer produktionsnahe Starts muessen mindestens diese Werte gesetzt sein:

```powershell
$env:Jwt__Key = "<mindestens-32-utf8-bytes-random-secret>"
$env:Jwt__Issuer = "financemanager"
$env:Jwt__Audience = "financemanager"
$env:Jwt__LifetimeMinutes = "30"
```

`Jwt__Key` darf nicht in `appsettings.Production.json` oder anderen
Repository-Dateien hinterlegt werden. Nutze eine Environment-Variable, ein
Container-Secret oder einen Secret Store der Zielplattform. Bekannte
Platzhalter wie `PLEASE_REPLACE_WITH_LONG_RANDOM_256BIT_SECRET_BASE64`,
`CHANGE_ME`, `REPLACE_ME` und `TODO` werden in produktionsnahen Umgebungen
abgelehnt.

`Jwt__Issuer` und `Jwt__Audience` werden sowohl beim Ausstellen als auch beim
Validieren von Bearer- und Cookie-JWTs verwendet. Aendere diese Werte nur
koordiniert, weil Tokens mit abweichendem Issuer oder abweichender Audience
als ungueltig gelten.

Ausgestellte JWTs enthalten den aktuellen Identity-`SecurityStamp`. Bei jeder
Request-Validierung und bei jedem Refresh wird der Benutzer aus der Datenbank
geladen. Inaktive Benutzer, fehlende Benutzer, abweichende SecurityStamps oder
abweichende Rollen fuehren zur Ablehnung des Tokens. Deaktivierung,
Aktivierung, Rollenwechsel und Passwortreset aktualisieren den SecurityStamp;
dadurch werden bereits ausgegebene Tokens dieses Benutzers ungueltig.

## Registrierung und Benutzeranlage

Die Selbstregistrierung ist auf den ersten Benutzer beschränkt. Solange noch
kein Konto existiert, leitet die Anwendung auf die Registrierungsseite um;
sobald ein Benutzer vorhanden ist, führt `/register` stattdessen auf die
Anmeldeseite. Weitere Konten werden über die Benutzerverwaltung durch einen
Administrator angelegt.

Für Installationen, in denen sich Benutzer weiterhin selbst registrieren
sollen, lässt sich das Verhalten per Konfiguration öffnen:

```powershell
$env:Auth__AllowSelfRegistration = "true"
```

Registrierung und die anonyme Abfrage `GET /api/users/exists` unterliegen
einem Rate-Limit pro Quelladresse (Policy `auth-sensitive`, Standard 20
Aufrufe je 10 Sekunden, Antwort `429`). Grenzen lassen sich über
`RateLimiting:AuthSensitive:PermitLimit` und
`RateLimiting:AuthSensitive:WindowSeconds` anpassen.

Der Login-Endpunkt `POST /api/auth/login` nutzt ein getrenntes Fixed-Window
pro Client-IP (Policy `auth-login`, Standard 30 Aufrufe je 30 Sekunden).
Erfolgreiche, fehlgeschlagene und fachlich ungültige Login-Requests verbrauchen
Kontingent; bei Überschreitung antwortet die API mit `429` und dem Fehlercode
`Err_LoginRateLimited`. Anpassbar ist das über `RateLimiting__AuthLogin__PermitLimit`
und `RateLimiting__AuthLogin__WindowSeconds`. Beide Werte müssen positive
ganze Zahlen sein; ungültige oder nicht positive Werte gelten als
Fehlkonfiguration und lassen den Start fehlschlagen.

Beispiel für Container/Reverse-Proxy-Deployments:

```bash
-e RateLimiting__AuthLogin__PermitLimit=30
-e RateLimiting__AuthLogin__WindowSeconds=30
```

Damit die Client-IP-Partitionierung hinter einem Proxy korrekt arbeitet, müssen
vertrauenswürdige Proxies wie im folgenden Abschnitt konfiguriert werden.

## Reverse-Proxy und Host-Header

Forwarded-Headers (`X-Forwarded-For`, `X-Forwarded-Proto`) werden nur von
konfigurierten vertrauenswürdigen Proxies berücksichtigt. Läuft die Anwendung
hinter einem Reverse-Proxy, sind dessen Adressen einzutragen, damit Client-IP
und Protokoll korrekt übernommen werden:

```powershell
$env:ReverseProxy__KnownProxies = "10.0.0.5;10.0.0.6"
$env:ReverseProxy__KnownNetworks = "10.0.0.0/24;fd00::/8"
```

Ohne Einträge werden Forwarded-Headers ignoriert — die Anwendung sieht dann
die Proxy-Adresse als Quelladresse. Direkter HTTP-Zugriff im LAN erfordert
keine Konfiguration.

`AllowedHosts` steht im Standard auf `*`. Der Wert wird in der aktuellen
Version nicht ausgewertet — die zugehörige Host-Filter-Middleware ist in der
Anwendung nicht registriert. Direkter Zugriff per LAN-IP oder Hostname
funktioniert daher ohne Zusatzkonfiguration; eine semikolongetrennte Liste der
tatsächlich verwendeten Hostnamen/IPs (z. B.
`"myserver;myserver.local;192.168.1.10"`) kann vorsorglich für künftige
Versionen hinterlegt werden, hat aber derzeit keine Wirkung.

## Data Protection und AlphaVantage API Keys

AlphaVantage API Keys werden vor der Persistenz mit ASP.NET Core Data
Protection geschuetzt und in der Datenbank mit dem Formatpraefix `dp:v1:`
abgelegt. Neue oder geaenderte Keys werden sofort geschuetzt gespeichert.
Vorhandene Altwerte ohne Praefix gelten als Klartext-Altbestand und werden beim
naechsten erfolgreichen Lesen fuer einen Kursabruf automatisch in das
geschuetzte Format ueberfuehrt.

Der Klartext-Key wird nur beim Erfassen, beim Verschluesseln und unmittelbar
vor dem Aufruf der AlphaVantage-API im Arbeitsspeicher verarbeitet. Logs,
Fehlermeldungen, Auditdaten und Profilantworten enthalten keinen Key-Wert. Die
Profil-API liefert nur, ob ein Key vorhanden ist und ob ein Admin ihn zur
gemeinsamen Nutzung freigegeben hat.

Fuer stabile Deployments muss der Data-Protection-Key-Ring erhalten bleiben.
Setze dazu `DataProtection__KeysPath` auf einen persistenten Pfad, zum
Beispiel:

```powershell
$env:DataProtection__KeysPath = "D:\FinanceManager\data-protection-keys"
```

Der Key-Ring muss wie ein Secret behandelt werden: Zugriff nur fuer den
Anwendungsprozess und berechtigte Betreiber, Aufnahme in gesicherte
Betriebsbackups, keine Ablage im Repository und kein Versand ueber Tickets oder
Logs. Geht der Key-Ring verloren oder wird zwischen Instanzen nicht geteilt,
koennen gespeicherte `dp:v1:`-Werte nach einem Deployment, Containerwechsel
oder Restore nicht mehr verlaesslich entschluesselt werden.

Ein Datenbank- oder Anwendungsbackup enthaelt damit nicht mehr den direkt
verwendbaren AlphaVantage-Klartext-Key. Ein Angreifer mit Datenbank-Backup
allein erhaelt nur geschuetzte Payloads. Wenn jedoch Datenbank/Backup und der
passende Data-Protection-Key-Ring gemeinsam kompromittiert werden, ist die
Schutzwirkung aufgehoben; der Key-Ring gehoert deshalb in die gleiche
Schutzklasse wie andere produktive Secrets.

Bereits vor der Umstellung kompromittierte AlphaVantage API Keys werden nicht
automatisch rotiert. Betreiber muessen betroffene Keys organisatorisch beim
externen Anbieter erneuern, alte Keys sperren und die neuen Keys in den
Benutzerprofilen hinterlegen.

## Self-Update-Betrieb

Das Self-Update ist im Setup nur fuer Administratoren sichtbar und wird durch
die externe Bibliothek `msTools.Updater` bereitgestellt. FinanceManager
referenziert als lokales NuGet-Paket `msTools.Updater 0.11.0-rc.8` unter
`external/msTools.Updater/msTools.Updater.0.11.0-rc.8.nupkg`. Updates koennen aus GitHub-Releases
(`Updates:SourceType: Github`, Standardwert) oder aus einem lokalen Verzeichnis
(`Updates:SourceType: LocalFolder`, `Updates:LocalFolderPath`) geladen werden.

Das Release-Manifest hat immer den Namen `update.json` und verweist auf
runtime-spezifische ZIP-Pakete fuer `win-x64` und `linux-x64`. Vor der
Installation werden Dateigroesse, SHA-256, ZIP-Struktur und sichere
Eintragspfade validiert.

### GitHub-Quelle konfigurieren

Die Anwendung liest das Release-Manifest standardmaessig aus
`martin-stromberg/FinanceManager` (konfigurierbar ueber `Updates:RepositoryOwner`
und `Updates:RepositoryName`). Das Asset `update.json` wird erwartet
(`Updates:ManifestAssetName`).

### Lokale Quelle konfigurieren

Alternativ koennen Updates aus einem lokalen Verzeichnis bezogen werden:

```json
{
  "Updates": {
    "SourceType": "LocalFolder",
    "LocalFolderPath": "/path/to/updates"
  }
}
```

Das Verzeichnis muss folgende Struktur aufweisen:
- `update.json` — Update-Manifest mit Metadaten und Asset-Verzeichnis
- `win-x64/` — Windows-Paket `FinanceManager-vX.Y.Z-win-x64.zip`
- `linux-x64/` — Linux-Paket `FinanceManager-vX.Y.Z-linux-x64.zip`

### Automatische Pruefungen und Installation

`Updates:EnableAutomaticDownload` steuert, ob das Paket nach erfolgter
Versionspruefung automatisch heruntergeladen wird. `Updates:EnableAutomaticInstallation`
steuert, ob das Paket automatisch installiert wird, sobald es vorbereitet ist.
`Updates:IncludePrereleases` bleibt standardmaessig deaktiviert; nur bei
aktivierter Option werden GitHub-Prereleases in die Suche einbezogen.

Der Hintergrunddienst `AutoUpdateCheckerService` prueft taeglich. Nur Pruefungen
innerhalb des aus `Updates:SourceCheckStartTime` und `Updates:SourceCheckEndTime`
abgeleiteten Zeitfensters werden ausgefuehrt; das Standardfenster `20:00:00` bis
`06:00:00` laeuft ueber Mitternacht.

Geplante Installationen werden ueber `POST /api/setup/update/schedule` konfiguriert
und von `AutoUpdateSchedulerService` zu konfigurierten Uhrzeiten ausgefuehrt
(hoechstens einmal pro Tag pro Uhrzeit).

### Service- und Zielkonfiguration

Produktive Installationen sollten einen eindeutigen Service konfigurieren:
`Updates:ServiceName` gilt fuer das aktuell installierte System. Unter Windows
ist dies der Windows-Dienst, unter Linux der systemd-Service. Ohne Override versucht die Anwendung
eine Best-Effort-Ermittlung fuer den aktuellen Prozess. Ist diese Ermittlung
nicht eindeutig oder fehlt ein notwendiger Service, lehnt der Installationsstart
mit einer konkreten Admin-Meldung ab. Unter Windows ist alternativ
`Updates:ExecutablePath` moeglich; der Pfad muss absolut sein und im aktuellen
Anwendungsverzeichnis liegen.

`Updates:WorkingDirectory` bestimmt das Betriebsverzeichnis fuer Pending-ZIP,
Staging, Status, Lock und erzeugte Skripte. Aenderungen ueber die Admin-UI
werden gespeichert und nach einem Neustart wieder angewendet. Der manuelle
Installationsstart verlangt eine Downtime-Bestaetigung.

`Updates:StopHostAfterScriptStart` beendet den Host nach erfolgreichem Start
des externen Installationsskripts (Standardwert: `false`, Host bleibt laufen).

## Überprüfung

- Login/Logout funktioniert.
- Nach der Erstregistrierung leitet `/register` auf die Anmeldeseite um;
  weitere Konten können nur über die Benutzerverwaltung angelegt werden
  (außer `Auth:AllowSelfRegistration` ist aktiviert).
- Der produktionsnahe Start bricht ohne `Jwt__Key` oder mit unsicherem
  `Jwt__Key` ab.
- Geschuetzte API-Aufrufe akzeptieren nur Tokens mit passendem Issuer,
  passender Audience, gueltiger Lebensdauer, gueltiger Signatur und aktuellem
  SecurityStamp.
- Deaktivierte Benutzer koennen sich nicht anmelden; vorhandene Tokens werden
  nicht mehr akzeptiert oder erneuert.
- Benutzerprofil und Benachrichtigungseinstellungen sind speicherbar.
- AlphaVantage API Keys werden in `AspNetUsers.AlphaVantageApiKey` nicht als
  Klartext, sondern mit `dp:v1:`-Praefix gespeichert und lassen sich nach
  Neustart mit unveraendertem Data-Protection-Key-Ring weiter verwenden.
- Backup kann erstellt und Restore-Status abgefragt werden.
- `/health` ist anonym erreichbar.
- Die Update-Sektion ist fuer Nicht-Admins nicht sichtbar und die
  Update-API akzeptiert nur Admin-Tokens.
- Ein Self-Update startet nur bei vorbereitetem Paket, gueltigem Lock-Zustand,
  validem Service-/EXE-Ziel und bestaetigter Downtime.
- Bei leerem Feld `Canonical` in der Setup-Sektion `security.txt` wird ein gültiger `Api:BaseAddress`-Wert als Fallback in der öffentlichen Ausgabe verwendet.
