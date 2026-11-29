# Dokumentations-Ist-Stand — Bestandsaufnahme

Da die Anforderung eine reine Dokumentationsaufgabe ist, erfasst dieses Detaildokument den IST-Zustand der zu ändernden Dokumentationsbestände.

## `Docs/help/` — Struktur und Konventionen

- Die Anwender-Hilfe liegt ausschließlich **deutschsprachig** vor (kein `en`-Pendant); jeder Bereich besitzt `index.md` plus thematische Unterseiten.
- Konventionen: Rückverweis `← [Zurück zur Übersicht](index.md)` in Zeile 1, Titelmuster `# {Bereich} — {Untertitel}`, Datenmodell-Tabellen `| Eigenschaft | Typ | Beschreibung |`, Business-Rule-Schema mit den Überschriften `**Beschreibung:**` / `**Bedingungen:**` / `**Verhalten:**` / `**Umsetzung:**`, optionale Mermaid-Diagramme (ER/flowchart).

## `Docs/help/konten-und-buchungen/`

Dateien: `index.md`, `beschreibung.md`, `api.md`, `datenmodell.md`, `business-rules.md`

- `datenmodell.md:13` — `Account`-Tabelle enthält `| Type | AccountType | Kontotyp |` **ohne Auflistung der Enum-Werte** (`Giro`, `Savings`, `CreditCard` werden nirgends im Bereich genannt).
- `beschreibung.md` — erwähnt „Kontotyp" nur in Zeile 26 (Bankübersicht-Gruppierung); kein Eintrag zum Kontotyp „Kreditkarte".
- `business-rules.md`, `api.md` — keinerlei `CreditCard`-/Kreditkarten-Nennung.
- **Fehlend:** jegliche Erwähnung von `AccountType.CreditCard` / „Kreditkartenkonto" im gesamten Bereich.

## `Docs/help/kontoauszuege-und-import/`

Dateien: `index.md`, `beschreibung.md`, `ablauf-anwender.md`, `ablauf-technisch.md`, `api.md`, `datenmodell.md`, `business-rules.md`, `troubleshooting.md`

- `beschreibung.md:11` — „Split" nur als Stichwort in der Nachbearbeitungs-Liste, ohne Erklärung.
- `datenmodell.md` — `StatementDraft`-Tabelle enthält `UploadGroupId` (Zeile 16); `StatementDraftEntry`-Tabelle (Zeilen 20–32) **ohne `SplitDraftId`**; ER-Diagramm (Zeilen 41–48) ohne Split-Beziehung.
- `business-rules.md` — Regeln zu Duplikaten, Postenart-Klassifizierung (`BookSplitDraftGroupAsync` nur beiläufig in Zeile 47 im Umsetzung-Verweis) und manueller Postenart; **keine** Regel zu Split, `CARD_REQUIRES_PARENT`, `SPLIT_*` oder `CreditCard`.
- `ablauf-technisch.md:56,62` — `BookSplitDraftGroupAsync` wird im Rahmen der Postenart-Übertragung genannt, der Split-Mechanismus selbst ist nicht beschrieben.
- `ablauf-anwender.md`, `api.md`, `troubleshooting.md` — keine Split-/Kreditkarten-Inhalte.
- **Fehlend:** gesamte fachliche Beschreibung des Split-Mechanismus, der Fehlercodes, der `UploadGroupId`-Gruppenbildung, des `IsPaymentIntermediary`-Merkmals und der CreditCard-Sonderregeln.

## `Docs/help/sparplaene/` (Konsistenz-Referenz)

- `business-rules.md:66` und `api.md:37` — bereits dokumentiert: nur Konten vom Typ `Savings` sind verknüpfbar; deckt die CreditCard-Ausschluss-Regel implizit ab.

## `Docs/help/mcp-server/` (bereits vollständig — Konsistenz-Referenz)

- `beschreibung.md:143` — Karten-Entwürfe nur indirekt als Split buchbar.
- `business-rules.md:156-166` — Regel „Kreditkarten-Abrechnungen buchen nur indirekt" inkl. `assignAccount`-Einschränkung und Umsetzung-Verweis (`AccountType.CreditCard`, `StatementDraftService`, `CARD_REQUIRES_PARENT`).
- `api.md:85` — `fm_accounts_manage` `accountType` inkl. `CreditCard`; `api.md:167-168` — `Err_StatementDraft_CardRequiresParent` und `Err_ValidationFailed`-Kontext.
- `datenmodell.md:37` — `AccountTypesCsv` mit allen drei `AccountType`-Werten inkl. CreditCard-Erläuterung.

## `README.md`

- Feature-/Überblick-Liste (um Zeile 18) enthält u. a. einen Eintrag zur Kontoauszugsverarbeitung; **keine** Nennung von Kontotypen, `CreditCard`, Kreditkarte oder Split im gesamten Dokument (grep-verifiziert).

## Zusammenfassung der Dokumentationslücke

| Dokument | IST |
|----------|-----|
| `konten-und-buchungen/*` | `AccountType`-Werte fehlen komplett; kein Kreditkartenkonto beschrieben |
| `kontoauszuege-und-import/*` | `SplitDraftId` fehlt im Datenmodell; Split-Mechanismus und Fehlercodes fehlen in Regeln/Beschreibung/Ablauf |
| `sparplaene/*` | Savings-Only-Regel bereits dokumentiert |
| `mcp-server/*` | Bereits vollständig und code-konform |
| `README.md` | Kein Hinweis auf Kreditkartenkonto/Split |
