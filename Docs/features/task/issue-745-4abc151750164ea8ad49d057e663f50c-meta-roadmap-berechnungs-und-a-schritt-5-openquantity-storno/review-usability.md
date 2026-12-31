# Usability-Review

## Ergebnis

**Status:** Keine Befunde

Datum: 2026-12-31
Prüfer: Lifecycle-interner Review in-process (Fortsetzungslauf)
Basisbranch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a` (Namenskonvention `-schritt-5-…`)

## unbewiesen

- Die reale browserbasierte Sichtprüfung der geänderten Datenqualitätsanzeige auf der lokalen IIS-Installation steht noch aus bzw. wird in `test-results.md` entschieden/dokumentiert; dieses Review bewertet Markup und Texte, nicht das gerenderte Ergebnis.

## kaputt

- Keine.

## unbekannt

- Keine.

## Ausgangsinteraktionen aus der Anforderung

Die Anforderung (`requirement.md`) ist eine Berechnungs- und Vertragskorrektur ohne neue Benutzerinteraktion: Sie verlangt keine Auswahl, Eingabe oder Zuordnung durch den Anwender. Einzige berührte Oberfläche ist die bestehende kompakte Datenqualitätsanzeige des Depotberichts (`PortfolioDataQualityNotice.razor`), deren Texte und Tabellenaussage an die neue Semantik angepasst wurden. Einziges interaktives Element ist der bereits bestehende Wertpapier-Link je Befundzeile.

## Prüfung der geänderten Oberfläche

Geprüft: `FinanceManager.Web/Components/Pages/Portfolio/PortfolioDataQualityNotice.razor` (vollständig gelesen) sowie die neuen resx-Texte in `Pages.de.resx`/`Pages.en.resx`.

- **Interne/technische Identifikatoren:** Keine. Die Anzeige verwendet Wertpapiernamen als Klartext-Link, Kind-Bezeichnungen aus lokalisierten Ressourcen und eine Wirkungs-Spalte mit Klartext („Bleibt wirksam", „Nicht wirksam", „Positionsregel"). Keine GUIDs, internen Codes oder Rohschlüssel in der Anzeige.
- **Verständlichkeit für Laien:** Die Erklärtexte sind in einfacher Sprache formuliert und erklären die Konsequenz („bleiben in der Berechnung wirksam. Dadurch können Bestand, investiertes Kapital … abweichen") statt technischer Interna. Das Glossar erklärt je Befundart in einem Satz die Bedeutung und verweist bei mehrdeutigen Fällen auf die Wirkungs-Spalte. Der deutsche und englische Textbestand ist paritätisch.
- **Aktionswirksamkeit:** Der einzige anklickbare Bestandteil (Wertpapiername) verlinkt auf die Wertpapier-Detailseite mit Back-Parameter — ein funktionierender, bereits bestehender Navigationspfad, relativ statt root-absolut (`card/securities/{id}?back=…`). Keine neuen Schaltflächen, keine wirkungslosen Aktionen, keine Zustandsblockaden.
- **Auswahl-/Identifikationsaufgaben:** Nicht vorhanden — die Anzeige ist rein informativ; eine Auswahl ist nicht Teil der Anforderung.
- **Erläuterung statt Sackgasse:** Die Tabelle zeigt jetzt je Zeile, ob ein Befund in die Berechnung eingeht oder nicht. Damit ist die früher mehrdeutige Aussage (Buchung „ausgeschlossen", obwohl sie teilweise einfloss) für den Anwender eindeutig aufgelöst — genau der fachliche Zweck dieser Korrektur.

## Geprüfte Interaktionen

- Datenqualitätshinweis im Depotbericht lesen und je Zeile die Wirkung erkennen → unauffällig
- Wertpapier-Link zur Detailseite folgen → unauffällig

## Geprüfte Dateien

- `FinanceManager.Web/Components/Pages/Portfolio/PortfolioDataQualityNotice.razor`
- `FinanceManager.Web/Resources/Pages.de.resx` (geänderte/neue Schlüssel)
- `FinanceManager.Web/Resources/Pages.en.resx` (geänderte/neue Schlüssel)
