# Usability-Review

Vierte, unabhängige Bewertung nach der gezielten Korrektur des Befunds N1 aus `review-usability.3.md` (Dismiss-× der Home-Benachrichtigungen im Dark Theme praktisch unsichtbar). Die früheren Bewertungen (`review-usability.1.md` mit 8 Befunden, `review-usability.2.md` grün vor Abnahmekorrekturen, `review-usability.3.md` mit Befund N1) wurden nur als Regressionscheckliste herangezogen. Alle Aussagen wurden am aktuellen uncommitteten Stand eigenständig geprüft; als gerenderte Grundlage dient ausschließlich die neue Evidence-runId `20261229T193200Z-974952b3e8504f348cf3634564a8e1bb` (12 PNGs, Chromium, en-US, Dark-only).

## Status

**Keine Befunde**

N1 ist gerendert und statisch geschlossen; die Korrektur erzeugt keine neuen Usability-, Kontrast- oder Layoutprobleme, und alle acht Altbefunde bleiben gerendert bzw. statisch geschlossen.

## Sichtumfang

- **Geprüfte Oberflächen:** Protokollliste des Kontenabgleichs, Periodendetails inkl. Kontokontext-Kopfbereich, Rohdaten-/Nachweiswerte, Integritäts-Divergenz-, Abschluss- und Fehlerbenachrichtigungen inkl. Dismiss-Schaltfläche, Leerzustand — jeweils Desktop (1280×900) und mobil (390×844).
- **Visuelle Sichtung:** Alle 12 PNGs unter `FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/dark-only/20261229T193200Z-974952b3e8504f348cf3634564a8e1bb/` wurden tatsächlich bildlich gesichtet, nicht nur auf Existenz geprüft. Artefakte außerhalb dieser runId wurden nicht herangezogen.
- **Statische Prüfung der N1-Korrektur:** `theme.Dark.HomeNotifications.css` (vollständig), `app.HomeNotifications.css` (Dismiss-Block), `icons/sprite.svg` (close-Symbol).
- **Zusätzlich gemeldete, nicht eigenständig wiederholte Nachweise:** 26/26 fokussierte Tests sowie 6/6 Visual-Evidence-Runs mit gerenderten Kontrast-Assertions ≥ 3:1 (Implementierungsmeldung); die Kontrasthöhe wurde im Review zusätzlich durch die eigene Bildsichtung plausibilisiert.
- **Theme-Hinweis:** Gemäß Anwenderentscheidung existiert nur das Dark Theme; das Fehlen eines Light Themes wird nicht als Befund gewertet.

## N1-Bewertung: geschlossen

**Befund N1 (aus `review-usability.3.md`):** Die Dismiss-Schaltfläche `.notif-dismiss` setzte keine eigene Farbe und erbte über die globale Button-Regel den dunklen Akzent-Kontrastton; da das close-Symbol mit `stroke="currentColor"`/`fill="none"` zeichnet, war das × auf Info- und Warnflächen praktisch unsichtbar.

**Korrektur, statisch verifiziert:**

- `theme.Dark.HomeNotifications.css:37-39` — `.notif-dismiss` erhält jetzt `color: var(--text)`; ein Kommentar dokumentiert ausdrücklich den N1-Bezug und den `stroke="currentColor"`-Mechanismus.
- `theme.Dark.HomeNotifications.css:41-43` — `.notif-item.warn .notif-dismiss` erhält `color: var(--warning)` (helle Amberfarbe auf der warnbraunen Fläche).
- `theme.Dark.HomeNotifications.css:48-51` — Hover unterdrückt das generische helle Akzent-Rechteck (`background: transparent`) und gibt die Rückmeldung stattdessen über die Glyphenfarbe (`color: var(--accent)`) — konsistent mit der Icon-Button-Designsprache, keine Hover-Farbfläche, die das × wieder verschwinden ließe.
- `theme.Dark.HomeNotifications.css:53-56` — `:focus-visible` erhält eine 2-px-Akzent-Kontur mit Offset; Tastaturbedienung ist damit sichtbar fokussiert.
- `app.HomeNotifications.css:96-99` — Disabled-Zustand bleibt bei `opacity: .55`; er tritt nur während der laufenden Dismiss-Verarbeitung auf und ist als Übergangszustand vertretbar abgedimmt, nicht als dauerhafter Zustand.
- `icons/sprite.svg:32` — das close-Symbol zeichnet weiterhin ausschließlich über `stroke="currentColor"`; die Farbkette wirkt damit tatsächlich auf die Glyphe.

**Korrektur, gerendert verifiziert (alle sechs Benachrichtigungs-Screenshots der neuen runId):**

- Info-Benachrichtigung (Abschluss), Desktop und mobil: Das × ist als helle, klar erkennbare Glyphe auf der dunklen Info-Fläche sichtbar — in Normalgröße ohne Vergrößerung wahrnehmbar, eindeutig als Schließen-Symbol lesbar.
- Warn-Benachrichtigungen (Fehler und Integritätsdivergenz), Desktop und mobil: Das × erscheint in hellem Amber/Gold auf der warnbraunen Fläche und hebt sich deutlich ab — ebenfalls in Normalgröße klar erkennbar.
- Die gemeldeten gerenderten Kontrast-Assertions ≥ 3:1 passen zur WCAG-1.4.11-Erwartung für nicht-textuelle Bedienelemente und decken sich mit dem subjektiven Befund der Bildsichtung (kein weiteres Vergrößern nötig, anders als in `review-usability.3.md`).
- Kein Layoutbruch durch die Korrektur: Die Schaltfläche sitzt unverändert mittig-rechts im Benachrichtigungsblock, ohne Textüberlagerung, ohne Verschiebung der Aktions-Schaltflächen, auch in der schmalen mobilen Kartenansicht (390 px).

**Bewertung:** N1 ist vollständig geschlossen — Erreichbarkeit, Erkennbarkeit und Verständlichkeit der Dismiss-Aktion sind im einzigen existierenden Theme auf beiden Benachrichtigungsarten und beiden Viewports hergestellt; Hover-, Focus- und Disabled-Zustände sind statisch schlüssig geregelt.

## Altbefunde (Regression gegen `review-usability.1.md`, an der neuen runId erneut gerendert geprüft)

1. **Desktop-Lesbarkeit der Protokollübersicht — weiterhin geschlossen.** `reconciliation-protocol-list-desktop-dark.png` zeigt die siebenspaltige Tabelle mit vollständigen Kontonamen (`GiroLegacy`, `GiroMixed`, `GiroConsistent`), voll ausgeschriebenen Spaltenüberschriften und rot hervorgehobener negativer Differenz `-¤749.24`; keine Ellipsen.
2. **Kontokontext auf der Detailseite — weiterhin geschlossen.** `reconciliation-period-details-desktop-dark.png` zeigt „Reconciliation of account: GiroMixed" mit Status, Quelle, Salden, Differenz und den vier Zählern plus Erklärsatz.
3. **Muted-Styling der Beweiszeilen — weiterhin geschlossen.** Die Unreadable-Zeile ist auf dem Desktop warnfarben hinterlegt (volle Deckkraft), mobil mit warnfarbener Kantenmarkierung (`reconciliation-period-details-mobile-dark.png`).
4. **Verständliche Sonderzustände — weiterhin geschlossen.** Der „Unreadable"-Erklärblock ist in Liste und Detail gerendert sichtbar; der Rohwert `unreadable (stored value: not-a-number)` ist Desktop zweizeilig und mobil mehrzeilig vollständig umbrochen lesbar.
5. **Wiederherstellungspfad — weiterhin geschlossen** (unverändert statisch; die N1-Korrektur ist reines HomeNotifications-CSS und berührt diesen Pfad nicht).
6. **Integritätswarnung/Ziel — weiterhin geschlossen.** Die Divergenz-Benachrichtigung erklärt Klartext („differs by -5.00 from the sum of the postings … No data was changed.") mit beschrifteter Aktion „Review account", warnfarben abgesetzt.
7. **Beschriftete Öffnen-Aktion/Metadaten — weiterhin geschlossen.** „Open reconciliation protocol"/„Review account" sichtbar beschriftet; Metadatenzeile „Reported on: 12/29/2026 8:31 PM" statt Rohschlüssel.
8. **Schutz des Pflicht-Hintergrundlaufs — weiterhin geschlossen** (unverändert; kein Abbrechen-/Entfernen-Angebot für den Pflichtlauf, erklärender Hinweis zweisprachig vorhanden — durch die reine CSS-Korrektur nicht berührt).

## Neue Befunde

Keine. Die Korrektur beschränkt sich auf Farb-/Zustandsregeln der Dismiss-Schaltfläche und einen dokumentierenden Kommentar; sie führt keine neuen Bedienelemente, Texte oder Layoutänderungen ein. Die Bildsichtung aller 12 PNGs zeigt keine neuen Kontrast-, Überlauf-, Überlagerungs- oder Verständnisprobleme. Die Amber-Glyphe auf der Warnfläche ist zwar farblich näher am Hintergrundton als die helle Glyphe auf der Info-Fläche, bleibt aber durch den hellen Farbton eindeutig erkennbar (durch die Kontrast-Assertions ≥ 3:1 zusätzlich abgesichert) und ist semantisch stimmig (Warnfarbe auf Warnmeldung).

## Screenshots

Vollständig gesichtet (jeweils bildlich ausgewertet, Chromium, en-US, Dark, runId `20261229T193200Z-974952b3e8504f348cf3634564a8e1bb`):

| Datei | Inhalt der Sichtung |
|---|---|
| `reconciliation-empty-state-desktop-dark.png` | Leere Protokolltabelle mit Spaltenkopf, Zeile „No items", verständlicher Leerzustands-Satz „No reconciliation was required for this user." im Summary-Block |
| `reconciliation-empty-state-mobile-dark.png` | Gleicher Leerzustand in der mobilen Ansicht, vollständig lesbar, kein Überlauf |
| `reconciliation-protocol-list-desktop-dark.png` | Lesbare 7-Spalten-Tabelle, vollständige Namen/Überschriften, Laufzusammenfassung mit Zählern und Unreadable-Erklärblock mit warnfarbener Kantenmarkierung |
| `reconciliation-protocol-list-mobile-dark.png` | Kartenansicht je Konto mit beschrifteten Feldern (Source, Status, Salden, Differenz, Wrong/Missing/Surplus/Unreadable, Captured at), warnfarbene Kante an der GiroMixed-Karte, darunter vollständige Zusammenfassung und Erklärblock; kein horizontales Überlaufen |
| `reconciliation-period-details-desktop-dark.png` | Kontokontext-Kopf, Erklärsatz, Unreadable-Hinweisblock, Periodentabelle mit warnfarbener Unreadable-Zeile und vollständig umbrochenem Rohwert |
| `reconciliation-period-details-mobile-dark.png` | Kartenansicht der Periodenwerte, Unreadable-Karte warnfarben markiert, Rohwert `unreadable (stored value: not-a-number)` vollständig lesbar |
| `reconciliation-completion-notification-desktop-dark.png` | Info-Benachrichtigung „Account reconciliation completed" mit Klartext-Zählern, „Reported on"-Zeile, beschrifteter Aktion; **Dismiss-× hell und klar sichtbar** |
| `reconciliation-completion-notification-mobile-dark.png` | Gleiche Meldung mobil; × ebenso klar sichtbar, keine Textüberlagerung |
| `reconciliation-failure-notification-desktop-dark.png` | Warngetönte Fehlermeldung mit Fortsetzungsaussage; **× in hellem Amber deutlich sichtbar** |
| `reconciliation-failure-notification-mobile-dark.png` | Gleiche Meldung mobil; × ebenso deutlich sichtbar |
| `reconciliation-divergence-notification-desktop-dark.png` | Integritätswarnung in Klartext mit „Review account"; darunter Abschlussmeldung; **× auf beiden Benachrichtigungsarten (amber auf warn, hell auf info) sichtbar** |
| `reconciliation-divergence-notification-mobile-dark.png` | Gleiche Kombination mobil; beide × klar erkennbar, Aktions-Schaltflächen voll beschriftet |

## Restrisiken

- Hover- und Focus-Zustand der Dismiss-Schaltfläche sind statisch schlüssig geregelt, aber nicht gerendert nachgewiesen (Screenshots zeigen den Ruhezustand); die Regeln sind einfach und einseitig auf die Glyphenfarbe gerichtet, das Restrisiko ist gering.
- Die Zusatzzeile „Additionally diverging period values: 0" verwendet weiterhin das unerklärte Fachwort „period values" (bereits in `review-usability.2.md`/`.3.md` benannt; Kernbotschaft ist Klartext).
- Die Zähler im Detailkopf („Wrong", „Missing", „Surplus", „Unreadable") bleiben knappe Fachbegriffe mit umgebendem Erklärtext, aber ohne eigene Erklärung je Zähler.
- Sehr lange reale Kontonamen und große Kontenbestände oberhalb einer Listenseite sind weiterhin ohne gerenderten Nachweis.
- Die generische Zeile „No items" oberhalb der Leerzustands-Erklärung wirkt weiterhin redundant (kosmetisch).
- Eigene Live-Bedienung wurde nicht durchgeführt; die Bewertung stützt sich auf die gerenderten Vollbilder der neuen runId und die statische Code-/Ressourcenprüfung.
