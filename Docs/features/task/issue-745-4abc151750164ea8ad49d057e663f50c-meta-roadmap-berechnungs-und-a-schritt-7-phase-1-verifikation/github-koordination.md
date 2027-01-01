# GitHub-Koordination — Schritt 7

Stand: begonnen 2026-12-31. Finale Einträge erfolgen nach Abschluss der Verifikation.

## 1. Checkboxen in Issue #745 (autorisierte Aktualisierung)

Ausgangszustand (selbst gelesen, gh issue view 745, 2026-12-31):

- [ ] #735 — Aggregatposten buchungsbegleitend aktualisieren
- [x] #740 — bereits ERLEDIGT markiert (22.12.2026)
- [ ] #734 — openQuantity im MCP
- [ ] #741 — FX-Umrechnung
- [ ] #742 / #739 (Phase 2), #738 / #737 (Phase 3) — nicht Gegenstand dieses Schritts

Geplant nach erfolgreicher Verifikation (Erledigungsdefinition: PR-Merge nach `staging` + erfolgreiche Pre-Release-Generierung):

- [x] #735 — erledigt durch Schritt 2/3, integriert über PR #756, Verifikation über Reconciliationsnachweis in diesem Schritt
- [x] #734 — erledigt durch Schritt 5, integriert über PR #756, Referenzbestände in diesem Schritt verifiziert
- [x] #741 — erledigt durch Schritt 6, integriert über PR #756, EUR-Referenzwerte in diesem Schritt verifiziert

Zur Checkbox #739 (Phase 2): Die Umsetzung (Schritt 4) ist bereits abgenommen („Verifikation abgeschlossen") und fließt mit demselben Merge in das Pre-Release ein. Die Phase-2-Koordination samt Checkbox-Nachweis ist ausdrücklich Schritt 10 vorbehalten (pending-verification.md); die Checkbox wird daher in diesem Schritt NICHT verändert, obwohl der Integrationsstand sie technisch bereits erfüllen wird — die formale Nachverfolgung bleibt beim zuständigen Phasenschritt. Dokumentiert, damit keine doppelte oder widersprüchliche Pflege entsteht.

Die Checkboxen werden mit einem kurzen Verweis auf die Verifikation versehen, sofern das Issue-Format das zulässt (bestehendes Muster: „ERLEDIGT ✅" mit Datums-/Hinweistext bei #740).

## 2. Folgeissue FX-/Kurseffekt-Trennung

Status: keine vorhandene Issue mit diesem Scope gefunden (`gh issue list --search "Kurseffekt"` / `--search "FX"`, 2026-12-31). Anlage ist vorgesehen — Entwurf:

**Titel:** feat: FX- und Kurseffekt der Depotperformance getrennt ausweisen

**Body (Entwurf):**

```
## Zusammenfassung

Die seit #741 währungsrichtig in EUR bewertete Depotanalyse weist die Kursperformance bereinigt als kombinierten Wert aus, der den Währungseffekt enthält (vgl. Referenzrechnung Depotanalyse_2026.xlsx: „Kursperformance bereinigt enthält damit den Währungseffekt"). Gewünscht ist eine getrennte Ausweisung von Wertpapier-Kurseffekt (in der Positionswährung) und FX-Effekt (Währungsbewegung EUR vs. Positionswährung), damit Anwender erkennen können, welcher Anteil der Performance aus der Kursentwicklung des Wertpapiers und welcher aus der Währungsentwicklung stammt.

## Hintergrund

- #741 hat die positionsweise EUR-Bewertung eingeführt und die Trennung ausdrücklich als Nicht-Ziel in ein Folgeissue verwiesen (verbindliche fachliche Entscheidung: „FX-/Kurseffekt-Trennung erfolgt in einem Folgeissue").
- Die FX-Infrastruktur liefert bereits je Position verwendete FX-Kurse und Stichtage (FX-Qualitätsmetadaten im Berichts-DTO); die Trennung kann darauf aufbauen.

## Fachliche Anforderung (Vorschlag, vor Umsetzung zu bestätigen)

1. Je Fremdwährungsposition und aggregiert wird die Performance des Berichtszeitraums in einen Kurseffekt (Bewertung zu konstantem FX-Kurs) und einen FX-Effekt (Währungseinfluss bei variablem FX-Kurs) zerlegt.
2. Die Zerlegung ist in der UI sichtbar und maschinell im Datenübertragungsvertrag ausgewiesen.
3. EUR-Positionen haben definitionsgemäß keinen FX-Effekt.
4. Die bestehende EUR-Gesamtbewertung und die kanonische Storno-/Positionsemantik bleiben unverändert.

## Hinweise

- Keine Implementierung im Meta-Projekt #745; das Issue ist bewusst als separate Folgeerweiterung angelegt (Projektplan Schritt 7).
- Referenz: Meta-Issue #745, Abschnitt „Bewusst nicht verfolgt / separat zu behandeln".
```

**Ergebnis:** Issue **#762** angelegt am 2026-12-31 (vor Abschluss der Werteverifikation, da rein koordinativ und verifikationsunabhängig): https://github.com/martin-stromberg/FinanceManager/issues/762 — Titel „feat: FX-Effekt und Kurseffekt in der Depotanalyse getrennt ausweisen". Der finale Body orientiert sich an den fachlichen Leitplanken aus #741 (Kurskonvention, EUR-Abrechnungsbeträge, Ersatzkursregeln, Qualitätsausweis) und benennt die Nicht-Ziele sowie die Einordnung (keine Implementierung in #745).

## 3. PR-Integrationsnachweise

- PR #756 gemergt 2026-12-31 21:32 UTC durch martin-stromberg, Merge-Commit `ad6319565359cf7adc6ea656e978acda1eb905f4` auf `staging`.
- Pre-Release **v1.40.0-rc.15** erfolgreich generiert (Workflow-Run 53041687385, completed/success 22:38 UTC); `targetCommitish` deckungsgleich mit Merge-Commit; Assets linux-x64/win-x64 + update.json. Details: integration-evidence.md.

## 4. Durchgeführte Checkbox-Aktualisierung (2026-12-31 ~23:00 UTC)

Issue-Body #745 per `gh issue edit` aktualisiert (chirurgischer Diff gegen den zuvor gesicherten Ausgangszustand geprüft — keine fremden Zwischenänderungen):

- **[x] #735 — ERLEDIGT** ✅ (PR #756, Pre-Release v1.40.0-rc.15, Reconciliationsnachweis Schritt 7 erbracht)
- **[x] #734 — ERLEDIGT** ✅ (PR #756, Pre-Release v1.40.0-rc.15; Referenzbestände auf dem originalen Release-Artefakt exakt verifiziert inkl. Gegenprobe S&P 500)
- **[ ] #741 — INTEGRIERT, Klärung ausstehend** ⚠️ — bewusst NICHT als erledigt markiert: Implementierung integriert und Nettodividenden exakt verifiziert, aber zwei eskalierte Punkte (C4 Frankfurter-/v1-Defekt — Live-FX produktiv wirkungslos; C6 Referenzwertkonvention Nettoeinzahlungen/Kursperformance) erfordern die Anwenderentscheidung, bevor die Checkbox ehrlich auf erledigt gesetzt werden kann. Abweichung vom ursprünglichen Entwurf (der alle drei auf erledigt setzte) ist hier dokumentiert; die Entscheidung liegt beim Projektleiter/Anwender.
- #739 unverändert (Schritt 10 vorbehalten), #762-Verweis im Abschnitt „Bewusst nicht verfolgt" ergänzt.

Keine Kommentare an #745/#756 abgesetzt (Projektleiter-Auftrag: nur Checkboxen; der Abschlussbericht erfolgt im Projekt-Protokoll, nicht als Issue-Kommentar).

## 5. Produktiver Endstand nach dem Auto-Update (2027-01-01)

Die produktive Installation von v1.40.0-rc.15 ist inzwischen nachgewiesen (Details integration-evidence.md/test-results.md). An den GitHub-Koordinationsentscheidungen ändert das nichts: #735/#734 bleiben erledigt, #741 bleibt bewusst nicht als erledigt markiert, weil der Frankfurter-Fix PR #763 noch nicht integriert ist und die übrigen fachlichen Produkt-/Datenentscheidungen offen sind. Es wurden keine weiteren Issue-Kommentare oder Checkbox-Änderungen vorgenommen.
