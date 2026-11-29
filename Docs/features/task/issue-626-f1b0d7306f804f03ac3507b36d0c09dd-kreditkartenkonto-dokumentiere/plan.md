# Umsetzungsplan: Kreditkartenkonto dokumentieren (Issue #626)

## Übersicht

Die deutschsprachige Anwender-Hilfe unter `Docs/help/` (Bereiche `konten-und-buchungen/` und `kontoauszuege-und-import/`, plus ein Querverweis in `mcp-server/`) sowie die `README.md` werden um den im Code bereits vollständig implementierten Kontotyp „Kreditkartenkonto" (`AccountType.CreditCard`) und den Split-Mechanismus der Kontoauszugsverarbeitung (`StatementDraftEntry.SplitDraftId`, `StatementDraftService`) ergänzt. Es handelt sich um eine reine Markdown-Dokumentationsaufgabe ohne Code-, Migrations- oder Konfigurationsänderung; die bereits vollständige Beschreibung in `Docs/help/mcp-server/` dient als Konsistenz-Referenz.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Dokumentationsbestand: Markdown-Dateien unter `Docs/help/konten-und-buchungen/` (Kontotypen), `Docs/help/kontoauszuege-und-import/` (Split-Mechanismus und Kreditkarten-Sonderregeln), ein Rückverweis in `Docs/help/mcp-server/business-rules.md` sowie `README.md` |
| Auslösende Ereignisse | Einmalige Dokumentationsergänzung (Issue #626) — kein Laufzeit-Ereignis, keine Nutzeraktion im System |
| Erwartete Wirkung | Der Anwender findet den Kontotyp „Kreditkartenkonto" in der Hilfe und der `README.md` verständlich beschrieben; die Regel „Kreditkarten-Abrechnungen werden ausschließlich indirekt als Split einer Eltern-Auszugszeile gebucht" ist samt Rahmenbedingungen (`SPLIT_*`-Fehlercodes, `UploadGroupId`-Unterschiedlichkeit, `IsPaymentIntermediary`-Pflicht, einmalige Verknüpfbarkeit) dokumentiert und deckt sich mit `StatementDraftService` und der MCP-Server-Dokumentation |
| Umgang mit fehlenden Objekten | Keine — alle beschriebenen fachlichen Objekte (`AccountType.CreditCard`, `SplitDraftId`, `IsPaymentIntermediary`, `AssignStatementOverlay`, Fehlercodes) existieren bereits im Code und werden wiederverwendet/dokumentiert, nicht neu erzeugt |

### Scope-Ausschlüsse

Die folgenden Ausschlüsse wurden im Issue #626 (Abschnitt „Entscheidungen (geklärte Punkte)") bereits entschieden und sind daher mit Status `bestätigt` übernommen:

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Keine Codeänderungen (kein Datenmodell, keine Services, keine UI-Komponenten, keine EF-Migrationen, keine resx-Texte) | Feature ist vollständig implementiert; es fehlt nur die Dokumentation — im Issue explizit entschieden | bestätigt |
| 2 | Keine englischsprachigen Hilfetexte | Die Hilfe existiert ausschließlich auf Deutsch und wird nicht übersetzt — im Issue explizit entschieden | bestätigt |
| 3 | Kein Umbau des Hilfe-Systems | Bestehende Struktur `index.md`/`beschreibung.md`/`datenmodell.md`/`business-rules.md`/`ablauf-anwender.md` bleibt unverändert — im Issue explizit entschieden | bestätigt |
| 4 | Keine funktionale Erweiterung des Split-Mechanismus oder des Kontotyps | Nur die Dokumentation des Ist-Verhaltens — im Issue explizit entschieden | bestätigt |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Ablageort der Sparplan-Randnotiz (offene Frage 1) | Kurze Business Rule „Kreditkartenkonten sind nicht mit Sparplänen verknüpfbar" in `Docs/help/konten-und-buchungen/business-rules.md` plus ein Einschränkungs-Bullet in `beschreibung.md`; **kein** Eintrag in `Docs/help/sparplaene/` | Die Regel ist sparplanseitig bereits dokumentiert (`Docs/help/sparplaene/business-rules.md`, „nur Konten vom Typ `Savings` verknüpfbar" inkl. serverseitigem Guard) — ein weiterer Volltext dort wäre Duplikation. Kontoseitig ist `business-rules.md` die naheliegendste Stelle, weil es sich um eine verhaltenswirksame Regel mit Umsetzungs-Verweis (`SavingsPlanCardViewModel`, `SavingsPlanAccountLinkService.AddLinkAsync`) handelt; die Regel verweist für Details auf die Sparplan-Doku |
| Richtung der MCP-Querverweise (offene Frage 2) | Beide Richtungen, minimal: ein Satz Rückverweis in `Docs/help/mcp-server/business-rules.md` (bestehende Regel „Kreditkarten-Abrechnungen buchen nur indirekt") auf die neue ausführliche Beschreibung in `kontoauszuege-und-import/business-rules.md`; die neuen Regeln nennen im Umsetzung-Teil die MCP-Spiegelung (`Err_StatementDraft_CardRequiresParent`, `MCP_*`-Findings) mit Verweis auf `../mcp-server/` | Der Issue verlangt Konsistenz „dort wo sinnvoll Querverweise in beide Richtungen". Die MCP-Doku beschreibt die Regel bereits korrekt, aber knapp — der Rückverweis leitet Leser zur vollständigen UI-seitigen Beschreibung, ohne den MCP-Text umzubauen |
| Erwähnung des Kontotyps in `konten-und-buchungen/business-rules.md` (offene Frage 3) | Ja, aber ausschließlich über die Sparplan-Randnotiz — keine zweite Regel zur indirekten Buchung | Der Issue nennt die Datei in der Ausgangslage, listet sie in den Aufgaben aber nur als optionale Randnotiz. Die Kontotyp-Einordnung gehört nach Konvention in `beschreibung.md`/`datenmodell.md`; eine Regel „nur indirekte Buchung" würde `kontoauszuege-und-import/business-rules.md` duplizieren |
| Gliederung der neuen Split-Regeln in `kontoauszuege-und-import/business-rules.md` | Zwei getrennte Regeln: „Aufteilung (Split) einer Entwurfszeile" (Mechanismus + `SPLIT_*`-Bedingungen) und „Kreditkarten-Abrechnungen buchen nur indirekt" (`CARD_REQUIRES_PARENT` + `CreditCard`-Sonderregeln) | Spiegelt die Gliederung der MCP-Doku und hält das etablierte Schema `Beschreibung`/`Bedingungen`/`Verhalten`/`Umsetzung` je Regel lesbar — eine einzelne Sammelregel würde zwei fachlich unterschiedliche Zuständigkeiten (Verknüpfungsmechanik vs. Kontotyp-Einschränkung) vermischen |

## Programmabläufe

Da keine Laufzeitabläufe implementiert werden, beschreibt dieser Abschnitt die vom Leser durchlaufenen Dokumentationspfade sowie den dokumentierten Anwenderablauf, den die neuen Hilfetexte abbilden.

### Lesefluss „Kreditkartenkonto" (Happy Path der Anforderung)

1. Der Anwender öffnet den Hilfe-Bereich „Konten und Buchungen" → `beschreibung.md` ordnet die drei Kontotypen ein, darunter „Kreditkartenkonto" als Abrechnungskonto einer Kreditkarte (Typ nur bei Neuanlage wählbar, von der Sparplan-Verknüpfung ausgeschlossen).
2. `datenmodell.md` listet am Feld `Account.Type` die `AccountType`-Werte `Giro`, `Savings`, `CreditCard`.
3. Ein Querverweis führt nach `kontoauszuege-und-import/` für die Buchungsregel (nur indirekt als Split).

Beteiligte Dateien: `Docs/help/konten-und-buchungen/beschreibung.md`, `Docs/help/konten-und-buchungen/datenmodell.md`, `Docs/help/konten-und-buchungen/business-rules.md`, `Docs/help/kontoauszuege-und-import/business-rules.md`

### Dokumentierter Anwenderablauf „Aufteilung (Split) zuordnen"

1. Die Eltern-Entwurfszeile (typisch: Abbuchung der Kreditkartenabrechnung auf dem Girokonto) trägt einen Kontakt mit `IsPaymentIntermediary == true` — nur dann steht die Ribbon-Aktion „Aufteilungsaufzug zuordnen" (`Ribbon_AssignStatement`) auf der Zeilenkarte bereit.
2. Die Aktion öffnet das `AssignStatementOverlay` mit Kandidaten (offene Entwürfe ohne Konto-Nicht-`CreditCard`-Zuordnung); der Anwender wählt den Kind-Entwurf (Kartenabrechnung) — `StatementDrafts_SetEntrySplitDraftAsync` setzt `SplitDraftId` auf der Zeile.
3. Die Karte zeigt anschließend „Zugeordneter Betrag" (`SplitSum`) und „Differenz"; bei Differenz meldet die Validierung `SPLIT_AMOUNT_MISMATCH`. Die Ribbon-Aktionen „Kontoauszugzuordnung entfernen" (`Ribbon_UnassignStatement`) und „Zugeordneter Kontoauszug" (`Ribbon_OpenAssignedStatement`) stehen bereit.
4. Beim Buchen des Eltern-Entwurfs bucht `BookSplitDraftGroupAsync` die gesamte `UploadGroupId`-Gruppe des Kind-Entwurfs auf das **Eltern-Konto**; der Eltern-Bankposten erhält Betrag 0, die Kind-Postings Eltern-Referenzen. Der Karten-Entwurf ist nie eigenständig buchbar (`CARD_REQUIRES_PARENT`).

Beteiligte Code-Artefakte (nur dokumentiert, nicht geändert): `StatementDraftService` (`SetEntrySplitDraftAsync`, `ValidateCoreAsync`, `BookSplitDraftGroupAsync`, `GetSplitGroupSumAsync`), `StatementDraftEntry` (`AssignSplitDraft`, `ClearSplitDraft`), `StatementDraftEntryCardViewModel`, `AssignStatementOverlay`, `Contact.IsPaymentIntermediary`

## Neue Klassen

Keine — reine Dokumentationsaufgabe.

## Änderungen an bestehenden Dateien

Es werden ausschließlich Markdown-Dateien geändert. Für jede Datei die geplanten Ergänzungen:

### `Docs/help/konten-und-buchungen/datenmodell.md`

- `Account`-Tabelle, Zeile `Type`: Beschreibung erweitern um die `AccountType`-Werte `Giro` (Giro-/Kontokorrentkonto), `Savings` (Sparkonto) und `CreditCard` (Kreditkarten-Abrechnungskonto — dessen Auszugsentwürfe nur indirekt als Split einer Eltern-Auszugszeile gebucht werden).

### `Docs/help/konten-und-buchungen/beschreibung.md`

- Abschnitt „Funktionsweise": kurzer Absatz zu den Kontotypen — drei Typen, `CreditCard` als Abrechnungskonto einer Kreditkarte; der Typ ist nur bei Neuanlage wählbar; Auszugsentwürfe eines Kreditkartenkontos werden ausschließlich indirekt als Split einer Eltern-Auszugszeile gebucht (Querverweis nach `../kontoauszuege-und-import/`).
- Abschnitt „Beispiele": ein Bullet, z. B. „Ein Kreditkartenkonto wird angelegt; seine Abrechnung wird über die Abbuchungszeile des Girokontos als Aufteilung gebucht."
- Abschnitt „Einschränkungen": Bullet „Kreditkartenkonten sind von der Sparplan-Verknüpfung ausgeschlossen (nur `Savings`-Konten verknüpfbar)" sowie Bullet „Der Kontotyp kann nach der Anlage nicht mehr geändert werden."

### `Docs/help/konten-und-buchungen/business-rules.md`

- Neue Regel „Kreditkartenkonten sind nicht mit Sparplänen verknüpfbar" im etablierten Schema: **Beschreibung** (nur `Savings`-Konten sind verknüpfbar, `CreditCard` und `Giro` ausgeschlossen), **Bedingungen** (Konto gehört dem Benutzer; Kontotyp `!= Savings`), **Verhalten** (UI-Auswahl `LinkableAccounts` filtert auf `Savings`; serverseitig wirft `SavingsPlanAccountLinkService.AddLinkAsync` für Nicht-`Savings`-Konten), **Umsetzung** (`SavingsPlanCardViewModel`, `SavingsPlanAccountLinkService`; Detailverweis auf `../sparplaene/business-rules.md`).

### `Docs/help/kontoauszuege-und-import/datenmodell.md`

- `StatementDraftEntry`-Tabelle: Zeile `SplitDraftId` | `Guid?` | Verweis auf den Split-Entwurf (Kind-Entwurf, z. B. Kreditkartenabrechnung), der indirekt über diese Eltern-Zeile gebucht wird — die Verknüpfung liegt auf der **Zeile**, nicht auf dem Entwurf.
- `StatementDraft`-Tabelle, Zeile `UploadGroupId`: Beschreibung um die Rolle als Grundlage der Split-Gruppenbildung ergänzen (alle Entwürfe derselben `UploadGroupId` bilden die Split-Gruppe).
- Abschnitt „Beziehungen": Bullet „Eine `StatementDraftEntry`-Zeile kann über `SplitDraftId` auf einen anderen `StatementDraft` (Split-Entwurf) verweisen."
- Mermaid-ER-Diagramm: Kante `STATEMENT_DRAFT_ENTRY }o--o| STATEMENT_DRAFT : "Split-Entwurf"` ergänzen.

### `Docs/help/kontoauszuege-und-import/business-rules.md`

- Neue Regel „Aufteilung (Split) einer Entwurfszeile": **Beschreibung** (Eltern-Zeile verweist über `SplitDraftId` auf einen Kind-Entwurf, der indirekt mitgebucht wird). **Bedingungen** (`ContactId` Pflicht; Kontakt muss `IsPaymentIntermediary` sein; `UploadGroupId` von Eltern- und Kind-Entwurf muss unterschiedlich sein; Kind-Entwurf noch nicht verlinkt und `DetectedAccountId` `null` oder `CreditCard`-Konto; einmalige Verknüpfbarkeit). **Verhalten** (Validierungscodes `SPLIT_CYCLE_DETECTED`, `SPLIT_DRAFT_HAS_ACCOUNT` mit `CreditCard`-Ausnahme, `SPLIT_AMOUNT_MISMATCH` — Gruppensumme muss dem Eltern-Betrag entsprechen, `INTERMEDIARY_NO_SPLIT`; Buchung über `BookSplitDraftGroupAsync` auf das Eltern-Konto, Eltern-Bankposten Betrag 0, Kind-Postings mit Eltern-Referenzen; `SplitSum`/`Difference`-Anzeige; Auflösung per Ribbon „Kontoauszugzuordnung entfernen" / `ClearSplitDraft`). **Umsetzung** (`StatementDraftService.SetEntrySplitDraftAsync`/`ValidateCoreAsync`/`BookSplitDraftGroupAsync`/`GetSplitGroupSumAsync`, `StatementDraftEntry.AssignSplitDraft`/`ClearSplitDraft`, `AssignStatementOverlay`, REST `PUT …/entries/{id}/split-draft`; MCP-Spiegelung siehe `../mcp-server/`).
- Neue Regel „Kreditkarten-Abrechnungen buchen nur indirekt": **Beschreibung** (`CreditCard`-Entwürfe sind nie eigenständig buch- oder committbar — nur indirekt als Split einer Eltern-Auszugszeile). **Bedingungen** (`DetectedAccountId` verweist auf `CreditCard`-Konto). **Verhalten** (Validierung meldet `CARD_REQUIRES_PARENT`, solange keine Zeile den Entwurf via `SplitDraftId` referenziert; `CommitAsync` wirft; `BookCoreAsync` lehnt direkte Buchung des Split-Kind-Entwurfs ab; `SetAccountAsync` erlaubt auf einem bereits verlinkten Split-Kind nachträglich nur noch `CreditCard`-Konten). **Umsetzung** (`StatementDraftService`; API-/MCP-Mapping `Err_StatementDraft_CardRequiresParent`, Verweis auf `../mcp-server/business-rules.md`).

### `Docs/help/kontoauszuege-und-import/beschreibung.md`

- Abschnitt „Funktionsweise": das Stichwort „Split" in der Nachbearbeitungsliste zu einem eigenen kurzen Absatz ausbauen — Erklärung des Mechanismus (Eltern-Zeile mit Zahlungsvermittler-Kontakt verweist auf Kind-Entwurf; typischer Fall Kreditkartenabrechnung als Split der Giro-Abbuchung; Zuordnung per Ribbon „Aufteilungsaufzug zuordnen" und `AssignStatementOverlay`; Buchung landet auf dem Eltern-Konto).
- Abschnitt „Beispiele": Bullet „Die Kreditkartenabrechnung wird der Abbuchungszeile des Girokontos als Aufteilung zugeordnet und dadurch indirekt gebucht."
- Abschnitt „Einschränkungen": Bullet — Entwürfe eines Kreditkartenkontos (`CreditCard`) können nicht eigenständig gebucht werden, sondern nur indirekt als Split; die Split-Zuordnung setzt einen als Zahlungsvermittler gekennzeichneten Kontakt auf der Eltern-Zeile voraus.

### `Docs/help/kontoauszuege-und-import/ablauf-anwender.md`

- Neuer Schritt „Aufteilung (Split) zuordnen" zwischen Schritt 2 („Entwurf prüfen") und Schritt 3 (Massenänderung) bzw. als eigener Schritt mit Renummerierung: Voraussetzung Zahlungsvermittler-Kontakt auf der Zeile; Ribbon-Aktion „Aufteilungsaufzug zuordnen" öffnet das Auswahl-Overlay mit geeigneten Kandidaten; nach der Auswahl zeigen „Zugeordneter Betrag" und „Differenz" den Abgleich zum Eltern-Betrag; die Aktionen „Zugeordneter Kontoauszug" (Sprung zum Kind-Entwurf) und „Kontoauszugzuordnung entfernen" stehen anschließend bereit. Hinweis-Block: ohne Zahlungsvermittler-Kontakt erscheint keine Split-Aktion; die Validierung warnt bei abweichender Summe.

### `Docs/help/mcp-server/business-rules.md`

- In der bestehenden Regel „Kreditkarten-Abrechnungen buchen nur indirekt" (ca. Zeile 156) einen Satz Rückverweis ergänzen: Die vollständige Beschreibung des Split-Mechanismus in der Oberfläche steht in `../kontoauszuege-und-import/business-rules.md`. Keine inhaltliche Änderung der Regel selbst — sie ist bereits code-konform.

### `README.md`

- Im Überblick-Bullet „Kontoauszugsverarbeitung" (Zeile 18) einen ergänzenden Halbsatz einfügen: Kreditkarten-Abrechnungskonten (`AccountType` `CreditCard`) werden dabei als Aufteilung (Split) über die Abbuchungszeile des Girokontos indirekt gebucht — Details in der Anwenderdokumentation unter `Docs/help/` (Verweis entsprechend bestehender Links, z. B. `Docs/help/index.md` bzw. direkt auf den Bereich).

## Datenbankmigrationen

Keine.

## Validierungsregeln

Keine — es werden keine Eingaben verarbeitet. Inhaltliche Sicherung erfolgt über die Review-Prüfung: technische Bezeichner (Fehlercodes `CARD_REQUIRES_PARENT`, `SPLIT_DRAFT_HAS_ACCOUNT`, `SPLIT_AMOUNT_MISMATCH`, `SPLIT_CYCLE_DETECTED`, `INTERMEDIARY_NO_SPLIT`, `Err_StatementDraft_CardRequiresParent`; Properties `SplitDraftId`, `UploadGroupId`, `IsPaymentIntermediary`; Methoden- und Ribbon-Namen) im Original und in Backticks; alle Dokumentationsaussagen am Ist-Stand des Codes verifiziert (Quellen: `StatementDraftService.cs`, `StatementDraft.cs`, `SavingsPlanCardViewModel.cs`, `AccountType.cs`).

## Konfigurationsänderungen

Keine.

## Seiteneffekte und Risiken

- **Help-Suchindex:** Der Suchindex wird beim Build automatisch aus `Docs/help` neu generiert (MSBuild-Target `GenerateHelpSearchIndexes` in `FinanceManager.Web.csproj`, Ausgabe nach `$(TargetDir)wwwroot/help` — nicht eingecheckt). Neue Inhalte sind nach dem nächsten Build ohne manuellen Schritt über die Hilfe-Suche auffindbar.
- **Risiko Doku↔Code-Abweichung:** Gemildert durch wörtliche Verwendung der Code-Bezeichner und Umsetzungs-Verweise mit Klassen-/Methodennamen (ermöglicht spätere Auffindbarkeit bei Refactorings).
- **Ribbon-Bezeichner:** Die reale resx-Beschriftung lautet wörtlich „Aufteilungsaufzug zuordnen" (`Ribbon_AssignStatement`, `Pages.de.resx`) — die Hilfe übernimmt den Ist-Text, auch wenn die Formulierung sperrig ist; eine Korrektur des Labels wäre eine Code-/resx-Änderung und damit außerhalb des Scopes.
- **`Docs/help/sparplaene/`:** Bleibt unverändert — die Savings-only-Regel ist dort bereits dokumentiert und wird aus `konten-und-buchungen/` nur referenziert.
- **`kontoauszuege-und-import/ablauf-technisch.md` und `troubleshooting.md`:** Nicht im Scope der Anforderung — `ablauf-technisch.md` nennt `BookSplitDraftGroupAsync` bereits im Postenart-Kontext; eine Erweiterung erfolgt nicht (nur geforderte Dateien werden geändert).

## Umsetzungsreihenfolge

1. **`Docs/help/konten-und-buchungen/datenmodell.md` — `AccountType`-Werte nachpflegen**
   - Voraussetzungen: Keine (Markdown-Edit; Quelle `FinanceManager.Shared/Dtos/Accounts/AccountType.cs` liegt vor).
   - Beschreibung: Zeile `Type` der `Account`-Tabelle um die drei Enum-Werte mit Kurzbedeutung erweitern.

2. **`Docs/help/konten-und-buchungen/beschreibung.md` — Kontotyp einordnen**
   - Voraussetzungen: Keine.
   - Beschreibung: Funktionsweise-Absatz zu Kontotypen inkl. `CreditCard`, Beispiel- und Einschränkungs-Bullets (Sparplan-Ausschluss, Typ nur bei Neuanlage wählbar).

3. **`Docs/help/konten-und-buchungen/business-rules.md` — Sparplan-Ausschluss-Regel**
   - Voraussetzungen: Keine; die verlinkte Regel in `Docs/help/sparplaene/business-rules.md` existiert bereits.
   - Beschreibung: Neue Regel „Kreditkartenkonten sind nicht mit Sparplänen verknüpfbar" im Beschreibung/Bedingungen/Verhalten/Umsetzung-Schema mit Detailverweis auf die Sparplan-Doku.

4. **`Docs/help/kontoauszuege-und-import/datenmodell.md` — `SplitDraftId` nachtragen**
   - Voraussetzungen: Keine (Quelle `FinanceManager.Domain/Statements/StatementDraft.cs` Zeile 395 liegt vor).
   - Beschreibung: `SplitDraftId`-Zeile in der `StatementDraftEntry`-Tabelle, `UploadGroupId`-Beschreibung präzisieren, Beziehungs-Bullet und Mermaid-Kante ergänzen.

5. **`Docs/help/kontoauszuege-und-import/business-rules.md` — zwei neue Regeln**
   - Voraussetzungen: Schritt 4 empfiehlt sich vorher (Regeln referenzieren `SplitDraftId`), ist aber nicht zwingend.
   - Beschreibung: Regel „Aufteilung (Split) einer Entwurfszeile" und Regel „Kreditkarten-Abrechnungen buchen nur indirekt" gemäß dem oben skizzierten Inhalt anlegen.

6. **`Docs/help/kontoauszuege-und-import/beschreibung.md` — Split einordnen**
   - Voraussetzungen: Keine.
   - Beschreibung: Split-Absatz in „Funktionsweise", Beispiel- und Einschränkungs-Bullets ergänzen.

7. **`Docs/help/kontoauszuege-und-import/ablauf-anwender.md` — Anwenderschritt Split**
   - Voraussetzungen: Keine.
   - Beschreibung: Schritt „Aufteilung (Split) zuordnen" einfügen (Ribbon-Aktionen, Overlay, `SplitSum`/Differenz, Hinweise).

8. **`Docs/help/mcp-server/business-rules.md` — Rückverweis**
   - Voraussetzungen: Schritt 5 abgeschlossen, damit das Verweisziel existiert.
   - Beschreibung: Ein Satz Rückverweis in der Regel „Kreditkarten-Abrechnungen buchen nur indirekt" auf `../kontoauszuege-und-import/business-rules.md`.

9. **`README.md` — Feature-Ergänzung**
   - Voraussetzungen: Keine.
   - Beschreibung: Halbsatz zu Kreditkarten-Split im Kontoauszugs-Bullet mit Hilfe-Verweis.

10. **Konsistenzprüfung**
    - Voraussetzungen: Schritte 1–9 abgeschlossen.
    - Beschreibung: Grep-Prüfung aller Fehlercodes/Bezeichner in den geänderten Dateien; alle relativen Markdown-Links auflösbar (existierende Zieldateien); Regelaussagen decken sich wörtlich mit `Docs/help/mcp-server/` und dem Code-Ist-Stand; Rückverweis-Zeile `← [Zurück zur Übersicht](index.md)` und Titelmuster in geänderten Dateien unverletzt.

## Tests

### Neue Tests

Keine — reine Dokumentationsänderung ohne Code-Impact. Es existiert kein Dokumentations-Testharness; `RazorRootAbsolutePathTests` betrifft nur `*.razor`-Dateien.

### Betroffene bestehende Tests

Keine.

### E2E-Tests (primärer Funktionsnachweis)

Es sind keine E2E-Tests erforderlich: Die Anforderung berührt keinen über UI oder Nutzeraktion erreichbaren Laufzeitablauf — geändert werden ausschließlich statische Markdown-Dateien. Der einzige „Benutzerfluss" ist das Lesen der Hilfe, dessen Erreichbarkeit durch das unveränderte, bestehende Hilfe-System (Bereitstellung via `HelpController`, Suchindex-Generierung beim Build) bereits abgedeckt ist; ein E2E-Test auf Textinhalte der Hilfe existiert im Projekt nicht als Muster. Der Funktionsnachweis erfolgt stattdessen über die Akzeptanzszenarien (manuelle Sichtprüfung/Review) und die Konsistenzprüfung (Schritt 10).

Welche bestehenden E2E-Tests müssen angepasst werden?

Keine.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Kontotyp „Kreditkartenkonto" in der Hilfe auffinden (Happy Path) | Anwender will wissen, was der Kontotyp bedeutet und wie er sich verhält | Hilfe-Bereich „Konten und Buchungen" enthält keinerlei `AccountType`-/`CreditCard`-Nennung (Ist-Lücke) | Anwender öffnet `Docs/help/konten-und-buchungen/beschreibung.md` und `datenmodell.md` (in der App über die Hilfe oder im Repo) | Kontotyp mit allen drei `AccountType`-Werten beschrieben; Hinweise „nur bei Neuanlage wählbar", „von Sparplan-Verknüpfung ausgeschlossen" und „Buchung nur indirekt als Split" vorhanden inkl. Querverweis nach `kontoauszuege-und-import/` | Reale Abnahme: Sichtprüfung der geänderten Dateien im Review |
| 2 | Split-Regel und Fehlercodes nachschlagen | Anwender sieht einen Validierungscode (z. B. `CARD_REQUIRES_PARENT`, `SPLIT_AMOUNT_MISMATCH`) oder plant eine Split-Zuordnung | `kontoauszuege-und-import/business-rules.md` enthält keine Split-/Kreditkarten-Regel (Ist-Lücke) | Anwender öffnet die Business Rules des Bereichs | Regeln „Aufteilung (Split) einer Entwurfszeile" und „Kreditkarten-Abrechnungen buchen nur indirekt" erklären alle `SPLIT_*`-Codes, `CARD_REQUIRES_PARENT`, die `UploadGroupId`-Bedingung, `IsPaymentIntermediary`-Pflicht, einmalige Verknüpfbarkeit und die Buchungswirkung auf dem Eltern-Konto | Abgleich der Dokumentationsaussagen mit `StatementDraftService`-Verhalten (Umsetzung-Verweise in den Regeln) im Review |
| 3 | Anleitung „Split zuordnen" befolgen | Anwender möchte eine Kreditkartenabrechnung der Abbuchungszeile des Girokontos zuordnen | `ablauf-anwender.md` enthält keinen Split-Schritt (Ist-Lücke) | Anwender folgt dem neuen Schritt „Aufteilung (Split) zuordnen" | Anleitung beschreibt korrekt: Zahlungsvermittler-Kontakt als Voraussetzung, Ribbon „Aufteilungsaufzug zuordnen" → Auswahl-Overlay → Anzeige „Zugeordneter Betrag"/„Differenz", Auflösung per „Kontoauszugzuordnung entfernen" | Sichtprüfung; Schritte decken sich mit `StatementDraftEntryCardViewModel`/`AssignStatementOverlay` (Ribbon-Sichtbarkeit, Kandidatenfilter) |
| 4 | Konsistenz zwischen UI- und MCP-Dokumentation | Leser vergleicht beide Hilfe-Bereiche | MCP-Doku vollständig, UI-Doku lückenhaft, keine Querverweise | Beide Regeltexte lesen und den gegenseitigen Verweisen folgen | Gleiche Regelaussage in beiden Bereichen; funktionierende relative Markdown-Links in beide Richtungen (`mcp-server/` ↔ `kontoauszuege-und-import/`); Fehlercode-Benennung `Err_StatementDraft_CardRequiresParent` ↔ `CARD_REQUIRES_PARENT` gegeneinander abgegrenzt | Link-Check aller neuen Markdown-Verweise (Zieldateien existieren); Textabgleich im Review |
| 5 | README-Einstieg | Neuer Leser überfliegt die Feature-Liste | `README.md` ohne Kontotyp-/Split-Nennung (Ist-Lücke) | Leser liest den Überblick-Eintrag zur Kontoauszugsverarbeitung | Eintrag nennt Kreditkarten-Abrechnungskonten/indirekte Split-Buchung kurz und verweist auf `Docs/help/` | Sichtprüfung `README.md` im Review |
| 6 | Hilfe-Suche findet neue Inhalte | Anwender sucht in der Anwendung nach „Kreditkarte" oder „Split" | Suchindex aus altem Stand ohne Begriffe | Nach einem Build (`GenerateHelpSearchIndexes`-Target) die Hilfe-Suche nutzen | Neue Inhalte sind über die Suche auffindbar, da der Index beim Build aus `Docs/help` regeneriert wird | Build-Nachweis (`dotnet build` erzeugt Index neu); Sichtprüfung |

## Offene Punkte

Keine — alle drei in `requirement.md` genannten offenen Fragen wurden in diesem Plan mit begründeter Entscheidung beantwortet (siehe Abschnitt „Designentscheidungen"): Ablageort der Sparplan-Randnotiz in `konten-und-buchungen/business-rules.md` (plus Einschränkungs-Bullet in `beschreibung.md`, kein Eintrag in `sparplaene/`), MCP-Querverweise in beide Richtungen, und Kontotyp-Erwähnung in `konten-und-buchungen/business-rules.md` ausschließlich über die Sparplan-Regel.
