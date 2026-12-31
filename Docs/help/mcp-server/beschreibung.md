← [Zurück zur Übersicht](index.md)

# MCP-Server — Beschreibung

## Zweck

Der MCP-Server öffnet FinanceManager für externe KI-Systeme (z. B. ChatGPT, Claude, Copilot oder lokale LLMs). Über das Protokoll MCP (Model Context Protocol) greift ein KI-System kontrolliert auf die Finanzdaten seines Benutzers zu — immer im Namen und unterhalb der Rechte des Benutzers, niemals darüber hinaus.

Der Zugriff erfolgt ausschließlich über fachliche Werkzeuge (Tools) auf denselben Anwendungsdiensten, die auch die Weboberfläche nutzt. Es gibt keinen direkten Datenbankzugriff und keinen alternativen Schreibpfad: Buchungen entstehen weiterhin nur durch die Verbuchung von Kontoauszugsentwürfen, Rücknahmen nur als Storno.

Bei der Kontaktauflösung von Kontoauszügen folgt MCP derselben Eindeutigkeitsregel wie die Oberfläche: Die Analyse (`fm_statement_draft_analyze`) und die Kontaktauflösung (`fm_contacts_suggest`) melden mehrere passende Kontakte nur als einzelne niedrigkonfidente Kandidaten mit `ambiguous = true`; es gibt dann keinen automatisch bevorzugten Kontakt und keinen Neuanlagevorschlag. Füllt ein KI-System eine Kontaktlücke bewusst über `fm_statement_draft_complete`, gilt diese Zuordnung ebenso wie eine manuelle Auswahl in der Oberfläche als geschützt und wird bei späterer Reklassifikation nicht verworfen.

Die Sparplan-Analyse (`fm_savings_plan_analysis`) weist mit `scheduleDeficit` zusätzlich den Rückstand eines Plans gegenüber seinem erkannten Einzahlungsrhythmus aus — ein positiver Wert bedeutet ausgefallene Einzahlungen. Der Deficit zählt nur den laufenden Finanzierungszyklus seit der letzten fälligen Entnahme (bzw. dem letzten erreichten Zieldatum oder der ersten Einzahlung); Entnahmen erscheinen getrennt als `disbursements`, stornierte Buchungen fließen nicht ein, und revolvierende Pläne melden `null` statt eines Deficits. Die `observedMonthlyRate` folgt der beobachteten Einzahlungskadenz aus den Buchungen (Median der Belegmonats-Abstände der dominanten Betragsklasse), nicht dem Ausgaben-Fälligkeitsintervall des Plans — `interval` greift nur als Fallback bei nicht ableitbarer Kadenz.

Die Wertpapier-Analyse (`fm_securities_analysis`) liefert zu jedem ausgegebenen Wertpapier zusätzlich das Feld `latestPrice` mit dem zuletzt gespeicherten Schlusskurs und seinem Datum — immer, auch wenn keine Kurshistorie angefordert wurde. `null` bedeutet, dass noch kein Kurs gespeichert ist. Wie aktuell ein Kurs ist, ergibt sich allein aus dem mitgelieferten Datum; das KI-System muss dafür keinen separaten Kursabruf starten. Preisfehler werden transparent: Neben `hasPriceError` nennen `priceErrorSinceUtc` und `untrusted_data.priceErrorMessage` Zeitpunkt und Text des letzten bekannten Providerfehlers — ein leeres `prices`-Array ist dagegen kein Fehler, und `openQuantity` folgt der kanonischen stornoaufgelösten Positionssemantik (vollständige Paare eliminiert, inkonsistente Reste wirksam, negative Werte sichtbar, Phantompositionen als `0`) und weist bei negativem Wert auf eine Buchungsinkonsistenz hin, nicht auf eine Short-Position. Optional aggregiert `includeStatistics` serverseitig über die gefilterte Menge: Positions- und Papieranzahl, Marktwerte je Währung und Kategorie (`openQuantity` × letzter gespeicherter Kurs), unbewertete Positionen sowie ein währungsreiner Gesamtwert — Mehrwährungsportfolios erhalten stattdessen `null`. Mit `includeEurValue` liefert jede Position zusätzlich `valueEur` (EUR-Gegenwert zum Kursdatum, Fremdwährungskurse als „Währung je 1 EUR" aus dem globalen `CurrencyExchangeRates`-Pool, bei Bedarf einmalig via Frankfurter/EZB nachgeladen) samt `fxRate`-Beleg; die Statistik ergänzt dann `marketValueEur` und `totalMarketValueEur`.

## Funktionsweise

### Aktivierung durch den Administrator

Die MCP-Integration ist standardmäßig deaktiviert (Opt-in). Ein Administrator schaltet sie auf der Seite **MCP-Sicherheit** (`/card/mcp-security`) über zwei getrennte Schalter frei:

- **MCP aktiviert**: Die Schnittstelle `/mcp` nimmt Anfragen an; deaktiviert antwortet sie mit `503`.
- **Schreibzugriff aktiviert**: Werkzeuge mit Schreibwirkung werden zugelassen; deaktiviert bleiben Lese-, Vorschlags- und Meta-Werkzeuge nutzbar.

Die Seite zeigt Administratoren außerdem eine Sicherheitsübersicht über alle Zugänge der Installation — ausschließlich Metadaten (Status, Stufe, Nutzungszeitpunkte, Sicherheitsereignisse), keine Fachdaten und keine Tokeninhalte anderer Benutzer.

### MCP-Zugang anlegen

Jeder Benutzer verwaltet seine eigenen Zugänge auf der Seite **MCP-Zugänge** (`/list/mcp-accesses`). Ein Zugang ist ein benutzerbezogenes Berechtigungsobjekt mit eigenem Token — fachlich ein „API-Benutzerkonto im Namen des Benutzers". Mehrere Zugänge pro Benutzer sind vorgesehen, etwa getrennt nach KI-System oder Zweck, damit Widerruf und Rechte granular bleiben.

Der Anlage-Assistent führt in drei Schritten:

1. **Stammdaten**: Name (eindeutig je Benutzer), optionale Beschreibung sowie in den erweiterten Angaben ein optionales Ablaufdatum und eine IP-Bindung (kommagetrennte Liste erlaubter Client-Adressen und -Bereiche).
2. **Freigabestufe**: Eine der fünf Stufen sowie der Genehmigungsmodus — genehmigungspflichtige Aktionen werden je Aktion freigegeben, als dauerhaft vorab genehmigt behandelt oder (Expertenmodus „Granular") über ein eigenes Tupel-Profil aus Datentyp und Recht vorab freigegeben.
3. **Token**: Das erzeugte Zugriffstoken wird genau einmal im Klartext angezeigt und muss sofort in die Konfiguration des KI-Systems übernommen werden. Ohne TLS-Verschlüsselung weist die Oberfläche auf das Risiko der Klartextübertragung hin.

Die fünf Freigabestufen im Überblick:

| Stufe | Wirkung |
|-------|---------|
| **Analyse** | Reines Auswertungsprofil: Leserechte auf allen Datentypen, keine Schreibwirkung. |
| **Assistent** | Lesen plus Vorschläge (z. B. Kategorisierungs- und Regelvorschläge); Vorschläge werden nicht gespeichert. |
| **Sachbearbeiter** | Lesen, Vorschlagen sowie Vervollständigen, Ändern und Erstellen auf Kontoauszugsentwürfen und vervollständigenden Stammdaten; keine Buchung, kein Löschen. |
| **Buchhalter** | Volles Prozessrecht inklusive Verbuchung und Storno — stets an die Genehmigungsregeln gebunden. |
| **Individuell** | Frei zusammengesetztes Rechteprofil aus Scope-Zeilen (Datentyp × Rechteart × Filter). |

Bei Stufe **Individuell** pflegt der Benutzer das Rechteprofil im Rechte-Editor: Je Zeile stehen ein Datentyp, eine Rechteart und optionale Filter (Kontotypen sowie Kontakt-, Wertpapier-, Sparplan- und Anhangkategorien) zur Verfügung.

### KI-System verbinden

Nach der Anlage tragen Sie das einmalig angezeigte Token (`fm_mcp_…`) in Ihrem KI-System ein. Zwei Angaben sind dafür immer nötig:

- **Adresse**: `https://<ihr-server>/mcp` (bei lokalem Betrieb ohne TLS entsprechend `http://<ihr-server>/mcp`)
- **Zugriffstoken**: das persönliche Token des Zugangs, übergeben als `Authorization: Bearer fm_mcp_…`

Beispiele für gängige Clients — die genauen Bezeichnungen der Einstellungen können je nach Version leicht abweichen:

- **ChatGPT**: In den Einstellungen unter **Connectors** einen eigenen Connector anlegen („Add connector"), dort die Adresse `/mcp` als Server-URL eintragen und das Token als Autorisierungs-Header `Authorization: Bearer fm_mcp_…` hinterlegen.
- **Claude**: In den Einstellungen unter **Connectors** auf „Benutzerdefinierten Connector hinzufügen" gehen, die Server-URL `/mcp` eintragen und in den erweiterten Einstellungen den Header `Authorization: Bearer fm_mcp_…` ergänzen. In Claude Desktop lässt sich der Server alternativ direkt in der Konfigurationsdatei `claude_desktop_config.json` eintragen:

  ```json
  {
    "mcpServers": {
      "financemanager": {
        "type": "http",
        "url": "https://<ihr-server>/mcp",
        "headers": { "Authorization": "Bearer fm_mcp_..." }
      }
    }
  }
  ```

- **VS Code / KI-Assistenten mit MCP-Unterstützung** (z. B. Cline): Legen Sie im lokalen Repository bei Bedarf den Ordner `.vscode` und darin die Datei `mcp.json` anhand des folgenden Beispiels selbst an. Diese lokale Konfiguration wird nicht vom Repository mitgeliefert; der genaue Pfad `.vscode/mcp.json` wird von Git ignoriert. Tragen Sie einen Server vom Typ `http` ein. Über eine `inputs`-Variable fragt VS Code das Token beim ersten Aufruf ab, statt es in der Datei zu speichern (`"password": true` maskiert die Eingabe):

  ```json
  {
    "servers": {
      "financemanager": {
        "type": "http",
        "url": "https://<ihr-server>/mcp",
        "headers": {
          "Authorization": "Bearer ${input:fm-mcp-token}"
        }
      }
    },
    "inputs": [
      {
        "id": "fm-mcp-token",
        "type": "promptString",
        "description": "FinanceManager MCP access token (fm_mcp_...)",
        "password": true
      }
    ]
  }
  ```

  Clients ohne `inputs`-Unterstützung tragen das Token weiterhin direkt im Header ein (`"Authorization": "Bearer fm_mcp_..."`). Eine Datei mit Klartext-Token gehört nicht in die Versionskontrolle.

- **Lokale LLM-Werkzeuge** (z. B. MCP Inspector, LibreChat, OpenWebUI): Dort die Adresse als „Streamable-HTTP"- oder „Remote-MCP"-Server mit demselben Autorisierungs-Header eintragen.

Nach dem Eintragen ruft der Client die Werkzeugliste (`tools/list`) selbständig ab; die verfügbaren Werkzeuge und ihr Kontext beschreibt das Werkzeug `fm_capabilities_describe`. Schlägt der Verbindungsaufbau fehl, helfen diese Prüfpunkte:

- Ist der MCP-Server vom Administrator freigegeben (Schalter **MCP aktiviert** auf `/card/mcp-security`)? Ein `503` bedeutet: nicht aktiviert.
- Ist der Zugang aktiv und nicht abgelaufen oder widerrufen (`/list/mcp-accesses`)? Ein `401` bedeutet: Token ungültig.
- Ist die Adresse mit `/mcp` am Ende (nicht nur der Hostname) eingetragen?
- Bei gesetzter IP-Bindung des Zugangs: Gehostete KI-Dienste wie ChatGPT oder Claude senden von wechselnden Ausgangsadressen — eine enge IP-Bindung ist für sie ungeeignet; sie eignet sich vor allem für lokale Clients im eigenen Netz.
- Von außerhalb des eigenen Netzes sollte der Zugriff grundsätzlich über HTTPS erfolgen; auf unverschlüsseltem HTTP würde das Token im Klartext mitreisen.

### Zugang verwalten

In der Detailkarte eines Zugangs (`/card/mcp-accesses/{id}`) stehen bereit:

- **Aktivieren/Deaktivieren**: sofort wirksame Umschaltung; ein deaktiviertes Token wird ab der nächsten Anfrage abgelehnt.
- **Token rotieren**: erzeugt ein neues Token (wieder einmalige Klartextanzeige) und macht das alte sofort ungültig. Die Rotation ist zugleich der Reaktivierungsweg eines widerrufenen Zugangs.
- **Widerrufen**: endgültige Sperrung mit dokumentiertem Grund; das Protokoll des Zugangs bleibt erhalten.
- **Bearbeiten und Speichern**: Die Karte führt alle Änderungen als gemeinsamen lokalen Entwurf — die Kartenfelder (Name, Beschreibung, Stufe, Genehmigungsmodus, Ablaufdatum, IP-Bindung) ebenso wie das Rechteprofil (Scope-Matrix), die Filter und die vorab erteilten Freigaben. Nichts davon wird bei der Eingabe sofort wirksam; erst das zentrale Ribbon-„Speichern" persistiert alle geänderten Bereiche in einem Zug. Bereiche mit offenen Entwürfen kennzeichnet ein Badge „Ungespeicherte Änderungen"; „Speichern" und „Zurücksetzen" sind nur aktiviert, solange irgendein Bereich offene Entwürfe enthält. Sicherheitsrelevante Bestätigungsdialoge (Stufenabsenkung, Rechteerweiterung, neue Schreib-/Verwaltungsfreigaben, Wechsel in die Vorab-Genehmigung mit Buch-/Löschrecht) erscheinen gesammelt vor dem ersten Server-Aufruf — wird eine Bestätigung abgelehnt, wird nichts gespeichert. Bleibt ein Speichervorgang in einem späteren Bereich erfolglos (Teilerfolg), bleiben die nicht gespeicherten Bereiche als Entwurf markiert, und ein erneutes „Speichern" wiederholt sie gefahrlos. Welche Bereiche bearbeitbar sind, folgt der jeweils resultierenden Zielkonfiguration inklusive ungespeicherter Feldänderungen: Die Matrix ist bei resultierender Stufe „Individuell" editierbar, die Freigaben bei resultierendem Modus „Granular"; verlieren offene Entwürfe durch eine Feldänderung ihre Grundlage (z. B. Stufe zurück auf eine Vorlage oder Modus weg von „Granular"), erklärt ein Hinweis den Konflikt, und die betroffenen Entwürfe werden nicht wirksam. Filter für neu hinzugefügte, noch nicht gespeicherte Matrixzeilen stehen erst nach dem ersten Speichern zur Verfügung — ein Hinweis im Filterabschnitt macht das sichtbar.
- **Zurücksetzen**: verwirft alle ungespeicherten Entwürfe der vier Bereiche gemeinsam — Kartenfelder, Rechteprofil, Filter und Freigaben — und stellt den zuletzt geladenen bzw. gespeicherten Stand wieder her, ohne den Server zu befragen. Bereits erfolgreich gespeicherte Änderungen macht das Zurücksetzen nicht rückgängig.
- **Von Vorlage anpassen**: Bei einem Zugang mit Standardstufe schaltet diese Schaltfläche im Rechte-Editor sofort auf die Stufe „Individuell" um und übernimmt das bisherige Rechteprofil als bearbeitbare Vorlage — dieser Übergang bleibt bewusst ein sofort persistierender Sonderfall und nimmt offene Kartenfeld-Änderungen gleich mit. Fachlich weiterhin gültige Entwürfe vorab erteilter Freigaben bleiben dabei erhalten.
- **Nutzung**: Aufrufzähler, Erfolgs- und Fehlerquoten, häufigste Werkzeuge und die letzten Aufrufe aus dem Protokoll, mit Verweis in die Audit-Timeline.
- **Monitoring**: Warteschlangentiefe, Alter der ältesten offenen Anforderung und Ergebniszähler der Anforderungen des Zugangs.

### Genehmigungscenter

Werkzeugaufrufe mit hoher Wirkung — etwa Verbuchung, Storno oder das Verwerfen von Entwürfen — erzeugen je nach Stufe und Genehmigungsmodus eine **Anforderung**. Diese erscheint im Genehmigungscenter (`/card/mcp-approvals`), erreichbar über die Zugangsliste oder das Badge des Navigationseintrags (Anzahl offener Anforderungen).

Jede Anforderung enthält Werkzeugname, den eingefrorenen Parametersatz zum Zeitpunkt der Anfrage, eine serverseitige Auswirkungsvorschau sowie die optionale Begründung des KI-Systems — ausdrücklich als ungeprüften Inhalt gekennzeichnet. Der Benutzer entscheidet einzeln oder im Stapel (bis zu 50 Anforderungen) über **Genehmigen** oder **Ablehnen**; eine eigene noch offene Anforderung lässt sich zurückziehen. Genehmigte Anforderungen gehen in eine Warteschlange und werden genau einmal über den regulären Anwendungsdienst ausgeführt; Erfolg, Fehlschlag oder Ablauf sind im Protokoll nachverfolgbar. Das KI-System erfragt den Status über das Werkzeug `fm_task_status` oder erhält Statusmeldungen über den Server-Ereignisstrom der `/mcp`-Schnittstelle.

### Audit-Timeline

Die Audit-Timeline (`/card/mcp-audit`) zeigt das revisionssichere Protokoll aller MCP-Ereignisse des eigenen Benutzers: Werkzeugaufrufe, Datenänderungen inklusive Feld-Vorher/Nachher-Werten, Zugangsereignisse (Anlage, Rotation, Widerruf), Genehmigungsentscheidungen und Sicherheitsereignisse. Filter stehen für Zeitraum, Kategorie, Zugang, Werkzeug, Ergebnis und Korrelations-ID zur Verfügung; die Korrelations-ID verknüpft Werkzeugaufruf, Anforderung und Protokolleinträge. Über die Kettenprüfung wird die Integrität der Hash-Kette verifiziert; das Protokoll kann als CSV- oder JSON-Datei exportiert werden.

## Beispiele

- Ein Benutzer legt den Zugang „ChatGPT Analyse" auf Stufe **Analyse** an, kopiert das einmalig angezeigte Token in die ChatGPT-Konfiguration und lässt Ausgaben auswerten — ohne jede Schreibmöglichkeit.
- Ein lokales LLM erhält einen Zugang auf Stufe **Sachbearbeiter** mit Ablaufdatum in 30 Tagen und IP-Bindung an das Heimnetz; es vervollständigt Kontoauszugsentwürfe, darf aber nicht buchen.
- Ein **Buchhalter**-Zugang im Modus „je Aktion genehmigen" löst eine Verbuchung aus; der Benutzer prüft die eingefrorenen Parameter im Genehmigungscenter und gibt frei — die Ausführung erfolgt danach aus der Warteschlange.
- Ein Benutzer hat ein Token verloren und rotiert es; das alte Token ist ab sofort ungültig.
- Ein Administrator bemerkt auffällige Sicherheitsereignisse und deaktiviert über `/card/mcp-security` den Schreibzugriff für die gesamte Installation, während die Lesezugriffe weiterlaufen.

## Einschränkungen

- Die MCP-Integration ist ein Opt-in-Feature: Solange die Schalter nicht gesetzt sind, ist `/mcp` nicht erreichbar und die zugehörigen Menüeinträge werden ausgeblendet.
- Ein Zugang kann nie mehr als sein Besitzer: Der Zugriff auf fremde oder nur eingeschränkt geteilte Daten ist durch das Benutzerrecht und die Rolle der Kontofreigabe gedeckelt; auch die Admin-Rolle gewährt keinen Fremdzugriff.
- Das Token wird genau einmal angezeigt; es lässt sich nicht erneut abrufen, nur rotieren. Gespeichert wird ausschließlich ein Hash.
- Kritische Wirkungen (Verbuchung, Storno, Löschung) sind nie „still": Sie erfordern mindestens eine dokumentierte Genehmigung — je Aktion oder als vorab erteilte Dauerfreigabe des Zugangs.
- Kontoauszugsentwürfe, die einem Kreditkartenkonto zugeordnet sind, können nicht eigenständig gebucht werden — die Verbuchung erfolgt ausschließlich indirekt als Split einer Auszugszeile des abbuchenden Girokontos (dieselbe Regel wie in der Oberfläche).
- Rate-Limits begrenzen die Anfragelast je Werkzeugklasse; bei Überschreitung antwortet der Server mit `429`.
- Backups enthalten kein Tokenmaterial; ein wiederhergestellter Zugang gilt als widerrufen und wird erst durch eine Token-Rotation wieder nutzbar.
- Eine Anomalieerkennung meldet auffällige Häufungen von Berechtigungsverweigerungen und Ausführungsfehlern als Benachrichtigung an den Besitzer und die Administratoren.
- Das Protokoll wird nach gestaffelten Aufbewahrungsfristen bereinigt; die Bereinigung ist selbst in der Hash-Kette dokumentiert.
