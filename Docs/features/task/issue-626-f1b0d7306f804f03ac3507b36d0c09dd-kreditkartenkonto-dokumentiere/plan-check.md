# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| `AccountType`-Werte `Giro`/`Savings`/`CreditCard` in `konten-und-buchungen/datenmodell.md` aufführen | Schritt 1 + Abschnitt „Änderungen an bestehenden Dateien" (`Account`-Tabelle, Zeile `Type`) | Akzeptanzszenario 1 + Konsistenzprüfung Schritt 10 (keine Code-Tests, reine Doku — begründet) | Abgedeckt |
| Kontotyp „Kreditkartenkonto" in `konten-und-buchungen/beschreibung.md` einordnen (nur bei Neuanlage wählbar, Sparplan-Ausschluss) | Schritt 2 (Funktionsweise-Absatz, Beispiel- und Einschränkungs-Bullets) | Akzeptanzszenario 1 | Abgedeckt |
| Randnotiz Sparplan-Verknüpfung in `konten-und-buchungen/business-rules.md` | Schritt 3 (eigene Regel im Beschreibung/Bedingungen/Verhalten/Umsetzung-Schema); Ablageort als begründete Designentscheidung (offene Frage 1) | Akzeptanzszenario 1 (Einschränkungs-Hinweis) | Abgedeckt |
| Regel „nur indirekte Buchung als Split" inkl. `CARD_REQUIRES_PARENT` in `kontoauszuege-und-import/business-rules.md` | Schritt 5, Regel „Kreditkarten-Abrechnungen buchen nur indirekt" (inkl. `CommitAsync`-Wurf, `BookCoreAsync`-Ablehnung, `SetAccountAsync`-Regel, MCP-Mapping `Err_StatementDraft_CardRequiresParent`) | Akzeptanzszenario 2 | Abgedeckt |
| Vollständige Split-Rahmenbedingungen (`SPLIT_DRAFT_HAS_ACCOUNT` inkl. `CreditCard`-Ausnahme, `SPLIT_AMOUNT_MISMATCH`, `SPLIT_CYCLE_DETECTED`, `UploadGroupId`-Unterschiedlichkeit, einmalige Verknüpfbarkeit) | Schritt 5, Regel „Aufteilung (Split) einer Entwurfszeile" — alle Codes plus `INTERMEDIARY_NO_SPLIT`, `IsPaymentIntermediary`-Pflicht, `ContactId`-Pflicht, Buchungswirkung auf Eltern-Konto (Betrag-0-Posten, Eltern-Referenzen) | Akzeptanzszenario 2 | Abgedeckt |
| `SplitDraftId` in `kontoauszuege-und-import/datenmodell.md` bei `StatementDraftEntry` nachtragen (auf der Zeile, nicht dem Entwurf) | Schritt 4 — korrekt in der `StatementDraftEntry`-Tabelle platziert; zusätzlich `UploadGroupId`-Präzisierung, Beziehungs-Bullet, Mermaid-Kante | Akzeptanzszenario 2 (indirekt über Regel-Verweis) + Schritt 10 | Abgedeckt |
| Fachliche Einordnung und Anwender-Ablauf in `kontoauszuege-und-import/beschreibung.md` und `ablauf-anwender.md` | Schritte 6 und 7 (Split-Absatz, Beispiel/Einschränkung, Anwenderschritt mit Ribbon-Aktionen, Overlay, `SplitSum`/Differenz) | Akzeptanzszenarien 2 und 3 | Abgedeckt |
| `README.md`-Ergänzung mit Verweis auf Hilfe | Schritt 9 (Halbsatz im Kontoauszugs-Bullet, Verweis `Docs/help/`) | Akzeptanzszenario 5 | Abgedeckt |
| Konsistenz mit `Docs/help/mcp-server/` (Querverweise beide Richtungen) | Schritt 8 (Rückverweis in `mcp-server/business-rules.md`) + Designentscheidung (neue Regeln verweisen im Umsetzung-Teil auf `../mcp-server/`); Fehlercode-Benennung `Err_StatementDraft_CardRequiresParent` ↔ `CARD_REQUIRES_PARENT` abgegrenzt | Akzeptanzszenario 4 (Link-Check, Textabgleich) | Abgedeckt |

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Lesen der Hilfe-Texte (einziger „Benutzerfluss" einer reinen Dokumentationsänderung) | Keiner | Nicht erforderlich mit Begründung: Plan begründet nachvollziehbar, dass kein über UI/Nutzeraktion erreichbarer Laufzeitablauf geändert wird (nur statische Markdown-Dateien); kein E2E-Muster für Hilfe-Textinhalte existiert. Funktionsnachweis über Akzeptanzszenarien (Sichtprüfung/Review) und Konsistenzprüfung (Schritt 10) — regelkonform |
| Hilfe-Suche findet neue Inhalte | Keiner, aber Build-Nachweis (`GenerateHelpSearchIndexes`-Target) eingeplant | Nicht erforderlich — Index-Generierung ist bestehender Build-Mechanismus; Akzeptanzszenario 6 deckt die Wirkung ab |

## Hinweise

- **Korrektur einer Plan-Aussage bei der Umsetzung:** Plan-Abschnitt „Programmabläufe" (Schritt 2 des Split-Ablaufs) beschreibt die Overlay-Kandidaten als „offene Entwürfe ohne Konto-Nicht-`CreditCard`-Zuordnung". Der reale UI-Filter ist enger: `StatementDraftEntryCardViewModel.cs:1064` filtert auf `DetectedAccountId == null` — Entwürfe mit bereits zugeordnetem `CreditCard`-Konto werden im Overlay **nicht** als Kandidaten angeboten. Die `CreditCard`-Ausnahme existiert nur serverseitig in `SetEntrySplitDraftAsync` (Zeilen 1672–1684). Der Hilfetext sollte daher „ohne Kontozuordnung" formulieren, um nicht fälschlich zu suggerieren, dass CreditCard-zugeordnete Entwürfe im Auswahl-Overlay erscheinen.
- Die drei offenen Fragen aus `requirement.md` sind alle mit begründeter Entscheidung im Abschnitt „Designentscheidungen" beantwortet (Sparplan-Randnotiz in `konten-und-buchungen/business-rules.md`, MCP-Querverweise in beide Richtungen, keine zweite Kreditkarten-Regel im Konten-Bereich).
- Scope-Klärung ist vollständig gefüllt; alle vier Scope-Ausschlüsse tragen Begründung und Status `bestätigt`. Akzeptanzszenarien enthalten einen vollständigen Happy Path (Szenario 1) und benennen jeweils den Ausgangszustand inkl. Ist-Lücken.
- `Docs/help/kontoauszuege-und-import/ablauf-technisch.md` und `troubleshooting.md` werden bewusst nicht geändert (im Plan unter „Seiteneffekte und Risiken" begründet) — deckt sich mit dem fachlichen Scope der Anforderung.
- Alle vom Plan verwendeten Code-Aussagen wurden gegen `inventory/logic.md`/`models.md` gegengeprüft und stimmen mit dem Ist-Stand überein (Fehlercodes, Prüfkette von `SetEntrySplitDraftAsync`, Buchungswirkung von `BookSplitDraftGroupAsync`, `SetAccountAsync`-Sonderregel, Ribbon-Bezeichner `Ribbon_AssignStatement` = „Aufteilungsaufzug zuordnen").
