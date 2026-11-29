# Anforderung — Kreditkartenkonto dokumentieren (Issue #626)

## Fachliche Zusammenfassung

Die Anwender-Dokumentation unter `Docs/help/` sowie die `README.md` werden um den Kontotyp „Kreditkartenkonto" (`AccountType.CreditCard`) erweitert, der im Code bereits vollständig implementiert ist. Zusätzlich wird der zugrunde liegende Split-Mechanismus der Kontoauszugsverarbeitung (`SplitDraftId`-Verknüpfung von `StatementDraftEntry`-Zeilen über `StatementDraftService`) im selben Zug vollständig dokumentiert. Es handelt sich um eine reine Dokumentationsaufgabe ohne Codeänderung; Konsistenz mit der bereits existierenden Beschreibung in `Docs/help/mcp-server/` ist herzustellen.

## Fachlicher Scope

- **Verarbeitungseinheit:** Die deutschsprachige Anwender-Hilfe (`Docs/help/`) und die `README.md` als Dokumentationsbestand — konkret die Bereiche `konten-und-buchungen/` (Kontotypen) und `kontoauszuege-und-import/` (Split-Mechanismus und Kreditkarten-Sonderregeln). Zum Scope gehört ausschließlich die textliche Beschreibung bereits vorhandenen Codeverhaltens, nicht dessen Änderung.
- **Auslösende Ereignisse:** Einmalige Dokumentationsergänzung (Issue #626) — kein Laufzeit-Ereignis, keine Nutzeraktion im System.
- **Erwartete Wirkung:** Der Anwender findet den Kontotyp „Kreditkartenkonto" in der Hilfe und der `README.md` verständlich beschrieben; die Regel „Kreditkarten-Abrechnungen werden ausschließlich indirekt als Split einer Eltern-Auszugszeile gebucht" ist samt Rahmenbedingungen dokumentiert und deckt sich mit dem Codeverhalten (`StatementDraftService`) sowie der MCP-Server-Dokumentation.
- **Umgang mit fehlenden Objekten:** Keine — alle beschriebenen fachlichen Objekte (`AccountType.CreditCard`, `SplitDraftId`, `IsPaymentIntermediary`, `AssignStatementOverlay`, Fehlercodes) existieren bereits im Code und werden wiederverwendet/dokumentiert, nicht neu erzeugt.
- **Scope-Ausschlüsse:**
  - Keine Codeänderungen (kein Datenmodell, keine Services, keine UI-Komponenten, keine EF-Migrationen, keine resx-Texte).
  - Keine englischsprachigen Hilfetexte — die Hilfe existiert nur auf Deutsch und wird nicht übersetzt (explizit im Issue entschieden).
  - Kein Umbau des Hilfe-Systems selbst (Struktur `index.md`/`beschreibung.md`/`datenmodell.md`/`business-rules.md`/`ablauf-anwender.md` bleibt).
  - Keine funktionale Erweiterung des Split-Mechanismus oder des Kontotyps — nur deren Dokumentation.

## Betroffene Klassen und Komponenten

Es werden ausschließlich Dokumentationsdateien geändert/ergänzt; die folgenden Code-Artefakte sind die fachliche Quelle der Beschreibung (nur referenziert, nicht geändert):

**Zu ändernde Dokumentationsdateien:**

- `Docs/help/konten-und-buchungen/datenmodell.md` — beim Feld `Account.Type` die `AccountType`-Werte `Giro`, `Savings`, `CreditCard` aufführen.
- `Docs/help/konten-und-buchungen/beschreibung.md` — Kontotyp „Kreditkartenkonto" als Abrechnungskonto einer Kreditkarte kurz einordnen (inkl. Hinweis: Typ nur bei Neuanlage wählbar; Sparplan-Verknüpfung ausgeschlossen).
- `Docs/help/konten-und-buchungen/business-rules.md` — ggf. Randnotiz: Kreditkartenkonten sind von der Sparplan-Verknüpfung ausgeschlossen.
- `Docs/help/kontoauszuege-und-import/business-rules.md` — neue Business Rule „nur indirekte Buchung als Split" (inkl. `CARD_REQUIRES_PARENT`) sowie vollständige Split-Rahmenbedingungen (`SPLIT_DRAFT_HAS_ACCOUNT` inkl. `CreditCard`-Ausnahme, `SPLIT_AMOUNT_MISMATCH`, `SPLIT_CYCLE_DETECTED`, `UploadGroupId`-Unterschiedlichkeit, einmalige Verknüpfbarkeit).
- `Docs/help/kontoauszuege-und-import/beschreibung.md` und `ablauf-anwender.md` — fachliche Einordnung und Anwender-Ablauf des Splits.
- `Docs/help/kontoauszuege-und-import/datenmodell.md` — `SplitDraftId` bei `StatementDraftEntry` nachtragen (das Feld liegt auf der **Zeile**, nicht auf dem Entwurf — `StatementDraft.cs:395`).
- `README.md` — Kontotyp kurz nennen und auf die Hilfe verweisen.
- `Docs/help/mcp-server/` — Konsistenz prüfen bzw. Querverweise setzen (bereits beschrieben in `api.md:85,167-168`, `beschreibung.md:143`, `business-rules.md:156-166`, `datenmodell.md:37`).

**Referenzierte Code-Artefakte (fachliche Quelle):**

- `FinanceManager.Shared/Dtos/Accounts/AccountType.cs` — Enum `AccountType` (`Giro = 0`, `Savings = 1`, `CreditCard = 2`).
- `FinanceManager.Domain/Statements/StatementDraft.cs` — `StatementDraftEntry.SplitDraftId` (Zeile 395), Setter/Clear-Logik.
- `FinanceManager.Domain/Contacts/Contact.cs` — `Contact.IsPaymentIntermediary` (Zeile 57), Merkmal „Zahlungsvermittler".
- `FinanceManager.Infrastructure/Statements/StatementDraftService.cs` — `ValidateAsync`, `CommitAsync`, `BookSplitDraftGroupAsync`, `SetAccountAsync`; Fehlercodes `CARD_REQUIRES_PARENT`, `SPLIT_DRAFT_HAS_ACCOUNT`, `SPLIT_AMOUNT_MISMATCH`, `SPLIT_CYCLE_DETECTED`; `UploadGroupId`-Prüfung.
- `FinanceManager.Web/Components/Shared/AssignStatementOverlay.razor` — Overlay zur Split-Zuordnung.
- `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlanCardViewModel.cs` — Zeile 234: verknüpfbare Konten nur `AccountType.Savings`.
- Ribbon-Aktionen „Aufteilungsaufzug zuordnen" / „Kontoauszugzuordnung entfernen" auf der Entwurfszeilen-/`StatementDraftEntry`-Karte.

**Tests:** Keine neuen Tests — Dokumentationsänderung ohne Code-Impact.

## Implementierungsansatz

- Reine Markdown-Arbeit in den genannten Hilfe-Dateien; bestehende Datei-Konventionen übernehmen (Titelmuster „# Bereich — Datenmodell", Rückverweis `← [Zurück zur Übersicht](index.md)`, Tabellenformat der Datenmodelle, Business-Rule-Schema „Beschreibung/Bedingungen/Verhalten/Umsetzung" wie in `kontoauszuege-und-import/business-rules.md` etabliert).
- Beschreibung strikt am Ist-Stand des Codes ausrichten: Entwurfs-Validierung meldet `CARD_REQUIRES_PARENT`, `CommitAsync` lehnt Karten-Entwürfe ab, Buchung ausschließlich als Split-Entwurf einer Eltern-Auszugszeile mit Buchungen auf dem Elternkonto (`BookSplitDraftGroupAsync`); `CreditCard`-Ausnahme von `SPLIT_DRAFT_HAS_ACCOUNT`; Split-Kind-Entwurf darf nachträglich nur noch einem `CreditCard`-Konto zugeordnet werden (`SetAccountAsync`).
- Technische Bezeichner (Fehlercodes, Property-Namen, Methoden) im Original und in Backticks; Fehlercode-Benennung in `business-rules.md`/`api.md` angleichen (MCP-Doku verwendet `Err_StatementDraft_CardRequiresParent` als API-Mapping).
- `README.md`: ergänzender Satz beim Kontoauszugs-/Konten-Feature-Block mit Verweis auf `Docs/help/`.
- Konsistenz-Abgleich mit `Docs/help/mcp-server/`: gleiche Regelaussage, dort wo sinnvoll Querverweise in beide Richtungen.

## Konfiguration

Keine — das Feature ist nicht konfigurierbar und es wird keine neue Konfiguration eingeführt.

## Offene Fragen

- Wo genau die Randnotiz „Kreditkartenkonten sind von der Sparplan-Verknüpfung ausgeschlossen" abgelegt wird: `konten-und-buchungen/business-rules.md`, `konten-und-buchungen/beschreibung.md` (Einschränkungen) oder zusätzlich `Docs/help/sparplaene/business-rules.md` (Annahme: an der naheliegendsten Stelle in `konten-und-buchungen/`, da der Issue sie als Randnotiz führt).
- Ob von `Docs/help/mcp-server/` ein Rückverweis auf die neue `kontoauszuege-und-import/`-Beschreibung gesetzt werden soll oder die Konsistenz-Prüfung dort ohne Inhaltsänderung auskommt.
- Ob `Docs/help/konten-und-buchungen/business-rules.md` ebenfalls den Kontotyp erwähnen soll (der Issue nennt die Datei in der Ausgangslage, listet sie in den Aufgaben aber nicht explizit) — Annahme: optional, nur falls sich die Sparplan-Randnotiz dort einordnen lässt.
