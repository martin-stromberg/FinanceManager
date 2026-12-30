# Usability-Review

Dritte, unabhängige Bewertung nach den Abnahmekorrekturen. Die früheren Bewertungen liegen archiviert als `review-usability.1.md` (8 Befunde) und `review-usability.2.md` (grün, vor den späteren Korrekturen) und wurden nur als Regressionscheckliste herangezogen. Alle Aussagen wurden am aktuellen uncommitteten Stand eigenständig geprüft; erstmals liegen jetzt auch gerenderte Browser-Vollbilder des aktuellen UI-Stands vor (runId `20261229T185530Z-d54bcbce17de4b15a3710b518d025b43`), die in `review-usability.2.md` noch als unbewiesen ausgewiesen waren.

## Status

**Befunde vorhanden**

Ein neuer Befund (N1): Die Schließen-Schaltfläche der Benachrichtigungen ist im einzigen existierenden Dark Theme praktisch unsichtbar. Alle acht Altbefunde bleiben geschlossen; die seit `review-usability.2.md` vorgenommenen Korrekturen (Rohdaten-Zeilenumbruch, Attachments-Panel-Ladeserialisierung, Engine-Protokollierung, Dark-only-Nachweise) erzeugen sonst keine neue Verständnis-, Lesbarkeits-, Handlungs- oder Datenschutzbarriere.

## Sichtumfang

- **Geprüfte Oberflächen:** Protokollliste des Kontenabgleichs, Periodendetails inkl. Kontokontext-Kopfbereich, Rohdaten-/Nachweiswerte (`unreadable (stored value: …)`), Integritäts-Divergenz-, Abschluss- und Fehlerbenachrichtigungen, Hintergrundtask-Erklärungen, Leerzustand — jeweils Desktop (1280×900) und mobil (390×844).
- **Visuelle Sichtung:** Alle 12 aktuellen Dark-only-Screenshots unter `FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/dark-only/20261229T185530Z-d54bcbce17de4b15a3710b518d025b43/` (Chromium, Locale en-US) wurden tatsächlich bildlich gesichtet, nicht nur auf Existenz geprüft; die Dismiss-Problematik wurde zusätzlich per vergrößertem Bildausschnitt verifiziert. Konkret gesehen:
  - `reconciliation-protocol-list-desktop-dark.png`: Siebenspaltige Tabelle mit vollständig lesbaren Kontonamen (`GiroLegacy`, `GiroMixed`, `GiroConsistent`), voll ausgeschriebenen Spaltenüberschriften (Account, Source, Previous balance, New balance, Difference, Status, Captured at), negative Differenz `-¤749.24` rot hervorgehoben; darunter vollständige Laufzusammenfassung mit Klartext-Erklärblock zu „Unreadable". Keine Ellipsen-Verkürzung mehr.
  - `reconciliation-period-details-desktop-dark.png`: Kopfbereich „Reconciliation of account: GiroMixed" mit Status, Quelle, Salden, Differenz und den vier Zählern; Erklärsatz zur Bedeutung der Periodenwerte; Warnhinweis-Block; darunter die Periodentabelle, in der die Unreadable-Zeile warnfarben hinterlegt ist und der Rohwert `unreadable (stored value: not-a-number)` vollständig und zweizeilig umbrochen lesbar ist — der Zeilenumbruch-Nachweiswert wird nicht mehr abgeschnitten.
  - `reconciliation-protocol-list-mobile-dark.png` / `reconciliation-period-details-mobile-dark.png`: Kartenansicht mit beschrifteten Feldern, kein horizontales Überlaufen; die Unreadable-Karte trägt eine warnfarbene Kantenmarkierung und vollständig umbrochenen Rohwert.
  - `reconciliation-completion-notification-desktop/mobile-dark.png`: Benachrichtigung „Account reconciliation completed" mit Klartext-Zählern, Metadatenzeile „Reported on: 12/29/2026 7:55 PM" (kein Rohschlüssel `ScheduledOn` mehr) und sichtbar beschrifteter Aktion „Open reconciliation protocol".
  - `reconciliation-failure-notification-desktop/mobile-dark.png`: Warngetönte Fehlerbenachrichtigung mit verständlicher Fortsetzungsaussage („will continue on the next application start. Accounts already protocolled are not processed again.") und beschrifteter Protokoll-Aktion.
  - `reconciliation-divergence-notification-desktop/mobile-dark.png`: Integritätswarnung in Klartext („The stored balance of account GiroLegacy differs by -5.00 from the sum of the postings of this account. … No data was changed.") mit beschrifteter Aktion „Review account", warnfarben abgesetzt.
  - `reconciliation-empty-state-desktop/mobile-dark.png`: Leerzustand mit verständlichem Satz „No reconciliation was required for this user."; die generische Zeile „No items" wirkt weiterhin redundant, ist aber nicht irreführend.
- **Code-/Ressourcenprüfung:** `HomeNotifications.razor`, `BackgroundTaskStatusPanel.razor`, `AttachmentsPanel.razor` (Diff der Ladeserialisierung), `app.GenericPages.css` (Evidence-Rows), `app.HomeNotifications.css`, `theme.Dark.HomeNotifications.css`, `theme.Dark.css` (Button-Farbkette), `icons/sprite.svg` (close-Symbol), resx-Paare de/en.
- **Nicht erneut geprüft (unbewiesen):** Eigene Live-Klickstrecke mit laufendem Server; großer Kontenbestand oberhalb einer Listenseite; sehr lange reale Kontonamen. Die Lokalisierung der Screenshots ist en-US; die de/en-Schlüsselparität wurde stattdessen statisch vollständig geprüft (Reconciliation-/AccountIntegrity-Schlüssel in `Pages.*.resx`: 50/50 identisch; `HomeNotifications.*.resx` und `BackgroundTaskStatusPanel.*.resx`: ohne einseitige Schlüssel).
- **Theme-Hinweis:** Gemäß Anwenderentscheidung existiert nur das Dark Theme; das Fehlen eines Light Themes wird nicht als Befund gewertet.

## Altbefunde (Regression gegen `review-usability.1.md`)

1. **Desktop-Lesbarkeit der Protokollübersicht — weiterhin geschlossen, jetzt auch gerendert bewiesen.** Die 1280-px-Aufnahme zeigt vollständige Kontonamen und voll ausgeschriebene Spaltenüberschriften ohne Ellipsen; die in `review-usability.2.md` noch ausstehende gerenderte Endkontrolle ist damit erbracht.
2. **Kontokontext auf der Detailseite — weiterhin geschlossen, gerendert bewiesen.** Der Kopfbereich nennt „Reconciliation of account: GiroMixed" mit allen Lauf- und Zählinformationen plus Erklärsatz.
3. **Muted-Styling der Beweiszeilen — weiterhin geschlossen, gerendert bewiesen.** Die Unreadable-Zeile ist warnfarben hervorgehoben (volle Deckkraft), nicht abgedunkelt; mobil mit warnfarbener Kantenmarkierung (`app.GenericPages.css:233-253`).
4. **Verständliche Sonderzustände — weiterhin geschlossen.** Der Erklärblock zu „Unreadable" mit Ursache, Folge und nächstem Schritt ist in Liste und Detail gerendert sichtbar; der Rohwert ist als „stored value" eingeordnet und dank des neuen Zeilenumbruchs (`white-space: normal; overflow-wrap: anywhere` auf Evidence-Zellen) vollständig lesbar statt ellipsiert.
5. **Wiederherstellungspfad — weiterhin geschlossen** (statisch geprüft; die Texte `Reconciliation_InterruptedRestorePart`/`Reconciliation_Summary_InterruptedRestore` sind unverändert vorhanden, de/en).
6. **Integritätswarnung/Ziel — weiterhin geschlossen, gerendert bewiesen.** Die Divergenz-Benachrichtigung erklärt in Klartext, wogegen der Saldo abweicht, dass keine Daten geändert wurden, und bietet die beschriftete Aktion „Review account"; die Zielverdrahtung auf die Kontokarte mit Integritätsflag ist unverändert (`HomeNotifications.razor:208-226`).
7. **Beschriftete Öffnen-Aktion/Metadaten — weiterhin geschlossen, gerendert bewiesen.** „Open reconciliation protocol"/„Review account" als sichtbar beschriftete Schaltflächen; Metadatenzeile „Reported on" statt `ScheduledOn`.
8. **Schutz des Pflicht-Hintergrundlaufs — weiterhin geschlossen.** Für `AccountReconciliation` werden keine Abbrechen-/Entfernen-Schaltflächen gerendert; der erklärende Hinweis `Bgt_MandatorySystemTask` ist in de und en vorhanden und gepflegt.

## Neue Befunde

### N1. `HomeNotifications.razor` / Schließen-Schaltfläche der Benachrichtigungen ist praktisch unsichtbar

- **Erreichbarkeit / Handlungsfähigkeit** — Die Dismiss-Schaltfläche jeder Benachrichtigung ist im einzigen vorhandenen Dark Theme faktisch nicht erkennbar. Die Schaltfläche `.notif-dismiss` setzt keinerlei eigene Farbe (`app.HomeNotifications.css:81-88`); über die globale Regel `button { color: var(--accent-contrast) }` (`theme.Dark.css:118-121`) erbt sie den sehr dunklen Akzent-Kontrastton. Das Schließen-Symbol zeichnet mit `stroke="currentColor"` (`icons/sprite.svg`, Symbol `close`), die Theme-Regel `.notif-dismiss .ico { fill: var(--warning) }` (`theme.Dark.HomeNotifications.css:33-35`) greift daher nicht (das Symbol nutzt `fill="none"`). Ergebnis, im vergrößerten Bildausschnitt der aktuellen Screenshots verifiziert: Das × erscheint fast schwarz/dunkelgrün sowohl auf dem dunklen Info-Hintergrund (z. B. Abschlussbenachrichtigung) als auch auf dem warnbraunen Hintergrund (Fehler- und Integritätsbenachrichtigung) und ist in Normalgröße praktisch nicht wahrnehmbar. Eine Endanwenderin findet damit nicht heraus, wie sie eine gelesene Abgleichs- oder Integritätsbenachrichtigung entfernen kann; die Meldungen bleiben dauerhaft auf der Startseite stehen, obwohl die Dismiss-Funktion technisch vollständig verdrahtet ist (`HomeNotifications.razor:46-49`, `aria-label` vorhanden — Screenreader sind nicht betroffen, sehende Maus-/Touch-Nutzer dagegen schon).
- **Empfehlung:** Der Schaltfläche eine zum Hintergrund kontrastierende `color` geben (z. B. `color: var(--text)` bzw. auf Warnflächen `var(--warning)`), damit `currentColor` des Symbols wirkt; alternativ die Theme-Regel auf `stroke` umstellen. Da dies alle Benachrichtigungen betrifft, genügt eine zentrale Korrektur in `app.HomeNotifications.css`/`theme.Dark.HomeNotifications.css`; eine gerenderte Gegenprobe per Screenshot sollte die Sichtbarkeit auf beiden Benachrichtigungsarten belegen.

## Weitere geprüfte neue Korrekturen ohne Befund

- **Rohdaten-Zeilenumbruch:** Evidence-Zellen umbrechen statt zu ellipsieren; im Screenshot vollständig lesbar, ohne Layoutbruch der Tabelle — kein neuer Befund.
- **Attachments-Panel-Load-Verhalten:** Die Ladeserialisierung per Semaphore plus ID-Dedupe (`AttachmentsPanel.razor`) verhindert doppelt erscheinende Anhänge; rein korrigierend, ohne neue sichtbare Bedienelemente oder Texte — kein neuer Befund.
- **Engine-Protokollierung / Hintergrundtask-Texte:** Der Pflichtlauf-Hinweis ist zweisprachig vollständig; keine neuen technischen Schlüssel in benutzersichtbaren Texten festgestellt.
- **Relative Navigation:** Alle Benachrichtigungsziele bleiben relativ (`list/accounts/reconciliation?back=…`, `card/accounts/{id}?back=…&integrity=1`) — kein Verstoß gegen die Pfadregel.

## Screenshots

Vollständig gesichtet (jeweils bildlich ausgewertet, Chromium, en-US, Dark):

| Datei | Inhalt der Sichtung |
|---|---|
| `reconciliation-protocol-list-desktop-dark.png` | lesbare 7-Spalten-Tabelle, vollständige Namen/Überschriften, Zusammenfassung + Erklärblock |
| `reconciliation-protocol-list-mobile-dark.png` | Karten mit beschrifteten Feldern, kein Überlauf |
| `reconciliation-period-details-desktop-dark.png` | Kontokontext-Kopf, warnfarbene Unreadable-Zeile mit umbrochenem Rohwert |
| `reconciliation-period-details-mobile-dark.png` | Kartenansicht inkl. warnmarkierter Unreadable-Karte |
| `reconciliation-completion-notification-desktop/mobile-dark.png` | Abschlussmeldung, „Reported on", beschriftete Aktion |
| `reconciliation-failure-notification-desktop/mobile-dark.png` | Fehlermeldung mit Fortsetzungsaussage; hier Dismiss-× vergrößert verifiziert |
| `reconciliation-divergence-notification-desktop/mobile-dark.png` | Integritätswarnung in Klartext mit „Review account" |
| `reconciliation-empty-state-desktop/mobile-dark.png` | verständlicher Leerzustand |

Veraltete Scheinpaare außerhalb der runId-Verzeichnisse wurden nicht herangezogen.

## Restrisiken

- Die Zusatzzeile „Additionally diverging period values: 0" in der Integritätsbenachrichtigung verwendet weiterhin das Fachwort „period values" ohne eigenständige Erklärung im Benachrichtigungstext (bereits in `review-usability.2.md` als Restrisiko benannt; die Kernbotschaft ist Klartext).
- Die Zähler im Detailkopf („Wrong", „Missing", „Surplus", „Unreadable") sind sehr knappe Fachbegriffe; der umgebende Erklärtext ordnet sie ein, eine eigenständige Erklärung je Zähler fehlt.
- Sehr lange reale Kontonamen und große Kontenbestände oberhalb einer Listenseite sind ohne gerenderten Nachweis; die Kontospalte ist die breiteste der Tabelle und die Detailseite zeigt den Namen vollständig, ein Restrisiko bei extremen Namenslängen bleibt.
- Die generische Zeile „No items" oberhalb der verständlichen Leerzustands-Erklärung wirkt redundant (kosmetisch, ohne Verständnisbarriere).
- Eigene Live-Bedienung wurde in dieser Sitzung nicht durchgeführt; die Bewertung stützt sich auf die gerenderten Vollbilder des aktuellen Stands und die statische Code-/Ressourcenprüfung.
