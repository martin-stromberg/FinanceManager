# Anforderung — UX der Bankkontodetailansicht verbessern (Issue #620)

## Fachliche Zusammenfassung

Die generische Detailansicht (`CardPage.razor` / `GenericCardPage.razor`) wird um ein reicheres, vollständig viewmodel-gesteuertes Darstellungsmodell erweitert: ein „Stammdatenpanel" mit ein- und zweiattributigen Zeilen, Icons und Zusatztexten, typisierte System-Infoboxen („Kennzahl", „Symbol") sowie einen erweiterten Diagrammvertrag (Mehrfachwerte pro Zeitpunkt, Legende, Kurz-/Langtexte, Summenwerte, feste Monatszeitleiste). Erste Ausprägung ist `BankAccountCardViewModel`; alle anderen Card-ViewModels und das `HomeKpiGrid` müssen auf der bestehenden Infrastruktur unverändert weiterlaufen. Zusätzlich wird `AccountType` bei Bestandskonten änderbar — inklusive Sicherheitsabfrage beim Wechsel von/zu einem „regelgebundenen" Typ (aktuell `CreditCard`) und der bislang fehlenden serverseitigen Durchreichung des Typs beim Update.

## Fachlicher Scope

- **Verarbeitungseinheit:** Die Detailansicht („card"-Seite) einer einzelnen Entität — konkret zunächst ein Bankkonto (`card/accounts/{id}`, `BankAccountCardViewModel`). Die generische Infrastruktur (Panel-Modell, Infobox-Typen, Diagrammvertrag) gehört zum Scope, befüllt wird sie vorerst nur vom Bankkonto-ViewModel.
- **Auslösende Ereignisse:**
  - Anzeige: Aufruf der Kontodetailseite (lädt Stammdatenpanel, Infoboxen, Diagramm).
  - Bearbeitung: Ändern von Feldern im Stammdatenpanel, insbesondere Wechsel des `AccountType` bei einem Bestandskonto — bei Wechsel von/zu einem regelgebundenen Typ Sicherheitsabfrage vor dem Speichern.
  - Interaktion: Klick auf das Symbolbild in der Infobox „Symbol" öffnet ein Kontextmenü („Anzeigen", „Bild hochladen", „Standardbild wählen").
  - Mouse-Over auf einen Diagrammbalken zeigt den Langtext mit den Einzelwerten.
- **Erwartete Wirkung:**
  - Die Kontodetailseite zeigt Stammdatenpanel, Infobox „Kennzahl" (aktueller Saldo, Veränderung zum Vormonat, Buchungssummen laufender/Vormonat), Infobox „Symbol" (Bild/Platzhalter + Kontextmenü) und ein Monatsdiagramm mit den Summenwerten „Jahressumme Einnahmen" und „Jahressumme Ausgaben".
  - Ein `AccountType`-Wechsel an einem Bestandskonto wird persistiert; bei Beteiligung eines regelgebundenen Typs erscheint vorher eine fallbezogene Sicherheitsabfrage.
  - Alle übrigen Card-Seiten und die `HomeKpiGrid`-Diagramme verhalten sich unverändert (Rückwärtskompatibilität des Darstellungsvertrags).
- **Umgang mit fehlenden Objekten:**
  - Kein Symbol gesetzt → Platzhalterbild anzeigen, das signalisiert, dass kein Bild gewählt ist (kein Objekt erzeugen, Auswahl erst auf Nutzeraktion).
  - Fehlende Monatsdaten (kein Vormonat, keine Buchungen) → Infobox-/Diagrammwerte müssen definierte Leerzustände liefern (genaue Berechnungsvorschrift offen, s. Offene Fragen).
  - Neuanlage (`Id == Guid.Empty`): Symbol-Upload ist bislang nicht erlaubt (`IsSymbolUploadAllowed() => Id != Guid.Empty`) — das Verhalten der Symbol-Infobox im Neuanlage-Dialog ist zu definieren (Annahme: Box wird bei Neuanlage ausgeblendet oder deaktiviert dargestellt).
- **Scope-Ausschlüsse:**
  - Keine Umgestaltung der übrigen Detailseiten (Kontakte, Sparpläne, Wertpapiere, Auszugsentwürfe usw.) — sie nutzen weiterhin das bisherige Modell; die neuen Modelle bleiben für sie leer/bzw. rückwärtskompatibel.
  - Im Designentwurf sichtbare, nicht in der Anforderungsliste genannte Angaben (z. B. „Verfügbarer Betrag", „Dispositionskredit", „Monatsüberschuss") sind Beispiele und werden nicht umgesetzt.
  - Die Intervall-Auswahl entfällt am Konto-Diagramm (feste Monatszeitleiste); das `HomeKpiGrid` bleibt unberührt.
  - Mobile Ansicht: keine eigene Gestaltung — Panels und Stammdatenfelder werden wie bisher untereinander gelistet.
  - Keine Konfigurierbarkeit des Layouts durch den Benutzer (Panel-/Zeilenstruktur kommt ausschließlich vom ViewModel).

## Betroffene Klassen und Komponenten

**UI / Darstellungsvertrag (FinanceManager.Web):**
- `ViewModels/Common/ListRendering.cs` — `CardRecord`, `CardField`, `CardFieldKind`: Erweiterung um Zeilenstruktur (1/2 Attribute je Zeile), optionales Feld-Icon und Zusatzinformation (`Hint` existiert bereits als volldbreite Zeile — Wiederverwendung oder neues Feld zu prüfen); neue Enum-Mitglieder in `EnumCoverageTests` ergänzen.
- `Components/Pages/GenericCardPage.razor` — Rendern der Zeilenstruktur, Icons und Zusatztexte generisch (keine entitätsspezifischen Sonderfälle).
- `ViewModels/Common/BaseCardViewModel.cs` — neue, optionale Member für Infobox-Liste und erweiterten Diagrammvertrag; `CardRecord`, `EmbeddedList`, `ChartViewModel` (`AggregateBarChartViewModel`), `ISymbolAssignableCard`-Fluss (`ValidateSymbolAsync`/`AssignNewSymbolAsync`) bleiben kompatibel.
- `Components/Pages/CardPage.razor` — generisches Rendern der Infoboxen neben dem Stammdatenpanel sowie des erweiterten Diagramms; sonstige Sonderfälle (`BankAccountCardViewModel`-Casts) bleiben unverändert.
- Neue Modelltypen (neu anzulegen, z. B. unter `ViewModels/Common/`): Zeilenmodell des Stammdatenpanels, getypte System-Infoboxen (Kennzahl-Modell mit Titel/Hauptwert/Infotext/Farben/Schlüsselwertpaaren; Symbol-Modell), erweiterter Diagrammvertrag (Mehrfachwerte je `TimeSeriesPoint`, Legende/Farbreihenfolge, Kurztext Achsenbeschriftung, Langtext Mouse-Over, Summenwerte mit Titel/Symbol/Wert/Wertfarbe/Zusatztext, Diagrammtyp-Diskriminator).
- `Components/Shared/AggregateBarChart.razor` + `ViewModels/Common/AggregateBarChartViewModel.cs` — Erweiterung oder Ableitung: Mehrfachwerte, Legende, Tooltips, Summenwerte, feste Monatszeitleiste ohne Intervall-Selektor; Bestandsverhalten (`HideIntervalSelector`, `InitialPeriod`, `take`, `maxYearsBack`) für `HomeKpiGrid` und übrige Card-ViewModels beibehalten.
- `Components/Shared/HomeKpiGrid.razor` — keine fachliche Änderung, aber Regressionsschutz (instanziiert `AggregateBarChartViewModel` direkt).
- `Services/IConfirmationService` + `ConfirmationDialogHost` — Wiederverwendung für die Typwechsel-Sicherheitsabfrage (`ConfirmationRequest` mit fallbezogenem Text, `ConfirmationSeverity`).
- `Resources/Pages.resx`, `Pages.de.resx`, `Pages.en.resx` — neue Texte (Panel-/Infobox-Titel, Kontextmenü-Optionen, Sicherheitsabfrage-Texte, Summenwert-Titel); Icons aus `icons/sprite.svg`, relative Pfade (PathBase-Regel beachten).

**Bankkonto-ViewModel:**
- `ViewModels/Accounts/BankAccountCardViewModel.cs` — `Card_Caption_Account_Type` auch bei Bestandskonto editierbar (`editable` heute `a.Id == Guid.Empty`), Zeilenstruktur des Stammdatenpanels liefern, Kennzahl- und Symbol-Infobox befüllen, Diagrammdaten inkl. Summenwerte bereitstellen, Sicherheitsabfrage beim Typwechsel.

**Server (Application/Infrastructure/Web):**
- `Application/Accounts/IAccountService.cs` + `Infrastructure/Accounts/AccountService.cs` — `UpdateAsync` erhält den Kontotyp (Domain-Methode `Account.SetType(AccountType)` existiert bereits); ggf. serverseitige Absicherung des Typwechsels (offen).
- `Controllers/AccountsController.cs` — `UpdateAsync` reicht `req.Type` durch (wird aktuell ignoriert).
- `Controllers/PostingsController.cs` / `Application/Reports/IPostingTimeSeriesService.cs` / `Infrastructure/Reports/PostingTimeSeriesService.cs` / `Shared/Dtos/Common/AggregatePointDto.cs` — Datenbasis für Monatssummen; für Kennzahl (Vormonats-Veränderung, Buchungssummen laufender/Vormonat) und Diagramm-Mehrfachwerte/Jahressummen ggf. neue Endpunkte oder erweiterte DTOs.
- `Mcp/Tools/FmAccountsManageTool.cs` — Tool-Schema beschreibt den Typ aktuell explizit als unveränderbar („the type cannot be changed afterwards"); beim Freigeben des Typwechsels anzupassen bzw. abzusichern.
- `StatementDraftService` (Validate/Book) und MCP-Tools — Referenzimplementierung der `CreditCard`-Regel (Auszugsentwürfe nur als Split eines Giro-Elterneintrags); Quelle für den Wortlaut der Sicherheitsabfrage.
- Anhangsinfrastruktur (`AttachmentRole.Symbol`, `api/attachments/{id}/download`, `SetAccountSymbolAsync`/`ClearAccountSymbolAsync`) — Wiederverwendung für Upload/Anzeige; Herkunft der Standardsymbole offen.

**Tests (FinanceManager.Tests):**
- `Common/EnumCoverageTests.cs` — neue Enum-Mitglieder (Panel-/Infobox-/Diagrammtypen).
- bUnit-Komponententests für neues Panel-/Infobox-/Diagramm-Rendering; ViewModel-Tests für `BankAccountCardViewModel` (Typwechsel-Abfragelogik, Kennzahlberechnung); Service-/Controller-Tests für `UpdateAsync` mit Typ; Backup/Restore-Tests nur falls neue persistente Felder entstehen (`AccountBackupDto` enthält `Type` und `SymbolAttachmentId` bereits).

## Implementierungsansatz

- **Panel-Modell:** `CardRecord` um eine zeilenbasierte Struktur erweitern (Zeile = 1 oder 2 `CardField`s) bzw. neues Panel-Modell danebenlegen; bestehende `Fields`-Liste weiter ausliefern, damit alle übrigen ViewModels unverändert rendern (Rückwärtskompatibilität). `CardField` erhält optionales Icon und Zusatztext (Wiederverwendung/Abgrenzung zu `Hint` klären).
- **Infoboxen:** typisierte, geschlossene Modelltypen (z. B. `KeyValueInfoBox`, `SymbolInfoBox`) als optionale Liste am `BaseCardViewModel`; `CardPage.razor` rendert sie generisch nach Typ — kein entitätsspezifisches Markup. Symbol-Infobox nutzt den bestehenden `ISymbolAssignableCard`-Upload-Fluss und `api/attachments/{id}/download`; Kontextmenü und Platzhalter neu.
- **Diagramm:** Erweiterung des Diagrammvertrags am ViewModel (Mehrfachwerte + Legende mit identischer Reihenfolge, Kurz-/Langtext je Zeitpunkt, Summenwerte, fester Monatszeitraum). Umsetzung als Erweiterung von `AggregateBarChartViewModel`/`AggregateBarChart` oder als neuer Diagrammtyp — die `HomeKpiGrid`-Instanzen und Bestands-Charts (Kontakte, Sparpläne, Wertpapiere) dürfen nicht brechen. Datenquelle: bestehender `api/accounts/{id}/aggregates`-Endpunkt (`IPostingTimeSeriesService`, Monatssummen aus `PostingAggregates`) oder neuer Endpunkt, falls Mehrfachwerte/Jahressummen serverseitig geliefert werden.
- **Kontotyp-Wechsel:** Feld editierbar schalten; `AccountUpdateRequest.Type` bereits im DTO vorhanden — in `IAccountService.UpdateAsync`/`AccountService`/`AccountsController` durchreichen (`Account.SetType` existiert). Sicherheitsabfrage im ViewModel vor `SavePendingAsync` über `IConfirmationService.ConfirmAsync`, nur wenn Quell- oder Zieltyp regelgebunden ist (Annahme: Menge = `{ CreditCard }`, zentral definierbar halten). Ob zusätzlich eine serverseitige Regel greift und was mit offenen Auszugsentwürfen passiert, ist offen (s. unten). MCP-Tool-Schema (`FmAccountsManageTool`) ist anzupassen, sobald der Typ änderbar wird.
- **Kennzahlberechnung (Bankkonto):** Hauptwert = `Account.CurrentBalance`; Infotext = Veränderung zum Vormonat (aus Monatssummen der Postings bzw. Saldenverlauf ableitbar — Randfälle offen); Schlüsselwertpaare = Buchungssummen laufender Kalendermonat / Vormonat (aus `IPostingTimeSeriesService`, `AggregatePeriod.Month`).
- **Ressourcen/Conventions:** alle neuen Texte in `Pages.resx`/`Pages.de.resx`/`Pages.en.resx`; Icons relativ aus `icons/sprite.svg`; keine root-absoluten `href`/`src`-Literale (`RazorRootAbsolutePathTests`); neue Enum-Mitglieder in `EnumCoverageTests`; persistierte Felder nur falls nötig — dann `AccountBackupDto` + `SetupImportService` gemäß AGENT.md erweitern.

## Konfiguration

Keine benutzer- oder anwendungsseitige Konfiguration gefordert. Als interne „Konfiguration" ist lediglich die Menge der regelgebundenen Kontotypen zu hinterlegen (Annahme: statische Definition, z. B. am `AccountType`/`AccountService`, aktuell nur `CreditCard`), damit UI-Abfrage und etwaige serverseitige Validierung dieselbe Quelle nutzen.

## Offene Fragen

1. **Regelgebundene Kontotypen:** Gilt nur `CreditCard`? Wo wird die Menge definiert (Domain-Attribut, Service-Liste), damit sie zukünftig erweiterbar bleibt?
2. **Typwechsel serverseitig:** Reicht die UI-Bestätigung oder soll `IAccountService.UpdateAsync` bzw. `FmAccountsManageTool` den Wechsel regelbehaftet validieren (API/MCP umgehen die UI; das MCP-Schema deklariert den Typ derzeit explizit als unveränderbar)? Was passiert mit vorhandenen offenen Auszugsentwürfen und bereits gebuchten Posten beim Wechsel (z. B. Giro→CreditCard: eigenständig gebuchte Posten bleiben bestehen — nur künftige Entwürfe sind split-pflichtig? CreditCard→Giro: bestehende Split-Verknüpfungen bleiben bestehen?)?
3. **Infobox „Kennzahl":** Wie ist „Veränderung zum Vormonat" definiert — Differenz des Saldos zum Vormonatsende (müsste aus laufendem Saldo + Monatssummen rückgerechnet werden, da keine Saldenhistorie existiert) oder Summe der laufenden Monatsbuchungen? Randfälle: kein Vormonat, Vormonatssaldo 0 (Division), Prozent-Rundung. Bedeuten „Buchungen im Monat" Betragssummen (Annahme) oder die Anzahl der Posten?
4. **Infobox „Symbol":** Was macht „Anzeigen" (vergrößerte Vorschau/Overlay)? Woher kommen die Standardsymbole — eingebetteter Katalog (`sprite.svg`/statische Assets) oder Anhangspeicher (ein benutzerübergreifender Pool müsste laut AGENT.md in Entität und `Docs/` dokumentiert werden)? Ersetzt die Box das bisherige `Card_Caption_Account_Symbol`-Stammdatenfeld oder ergänzt sie es? Verhalten bei Neuanlage, wo `IsSymbolUploadAllowed()` `false` liefert?
5. **Diagramm:** Werden Mehrfachwerte pro Zeitpunkt gestapelt oder gruppiert? Wie viele Monate zeigt die feste Zeitleiste (bisher `take=36`)? Beziehen sich „Jahressumme Einnahmen/Ausgaben" auf das laufende Kalenderjahr oder den sichtbaren Zeitraum? Liefert der Server die Mehrfachwerte (neuer/erweiterter Endpoint) oder aggregiert der Client aus den bestehenden Monatssummen?
6. **Designentwurf:** Welche Bildinhalte sind konkret nicht relevant? Gilt die Anordnung „Stammdaten links, Infoboxen rechts, Diagramm darunter" als verbindlich (Annahme: ja, entsprechend der Panel-Beschreibung)?
