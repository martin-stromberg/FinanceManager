# Usability-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs + FinanceManager.Web/Components/Shared/CardInfoBoxes.razor (Kennzahlen-Infobox)

- **Erreichbarkeit** — Die Infobox „Kennzahlen" (`BuildInfoBoxes`, Zeilen 212–258) zeigt den aktuellen Saldo als große Zahl (`MainValue`) ohne jede Beschriftung. Eine nicht-technische Anwenderin sieht unter dem Titel „Kennzahlen" nur einen nackten Betrag — dass es sich um den Kontostand handelt, ist nicht angeschrieben und muss aus dem gleichlautenden Wert im Stammdatenpanel erschlossen werden. Direkt darunter steht zusätzlich „+X € gg. Vormonat", sodass die große Zahl auch als Monatsergebnis missverstanden werden kann.

  Empfehlung: Hauptwert eine kurze Zeile darüber/darunter beschriften (z. B. „Aktueller Saldo" / „Current balance") oder den Saldo als beschrifteten Eintrag in die Schlüsselwertliste aufnehmen.

### FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs (Kennzahlen-Infobox, Vormonatsvergleich)

- **Erreichbarkeit** — Der Infotext „{0} gg. Vormonat" (`Card_InfoBox_ChangeVsPreviousMonth`, `BuildInfoBoxes` Zeilen 221–234) vergleicht die Netto-Buchungssumme des laufenden Monats mit der des Vormonats — nicht den Saldo. Weil der Text unmittelbar unter dem (unbeschrifteten) Saldo-Hauptwert steht, liest sich die Angabe für eine Laien-Nutzerin wie „Saldo gg. Vormonat", was fachlich falsch wäre. Die Vergleichsgröße ist nicht benannt.

  Empfehlung: Vergleichsobjekt im Text benennen, z. B. „Buchungssaldo {0} gg. Vormonat" / „Net bookings {0} vs. previous month", oder den Vergleichstext an die „Buchungen"-Einträge binden.

### FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs (Kennzahlen-Infobox, Leerzustand)

- **Erreichbarkeit** — Schlägt der Aufruf des Split-Aggregat-Endpunkts fehl (`split == null`, `BuildInfoBoxes` Zeilen 125–133/205), zeigt der Eintrag „Buchungen {laufender Monat}" trotzdem „0,00 €" an, während der Vormonat korrekt „–" (`\u2013`) zeigt. „0,00 €" ist eine Faktenaussage („keine Buchungen"), obwohl die Daten schlicht nicht geladen werden konnten — die Anwenderin kann fehlende Daten von echten Nullbuchungen nicht unterscheiden.

  Empfehlung: Bei `split == null` auch für den laufenden Monat „–" ausgeben (analog zum Vormonat), damit der Leerzustand konsistent und nicht irreführend ist.

### FinanceManager.Web/Components/Shared/CardInfoBoxes.razor (Symbol-Kontextmenü)

- **Erreichbarkeit** — Der Menüeintrag „Bild hochladen" (Zeilen 69–73) ist ein `<label>` mit verstecktem `InputFile`, kein `<button>` wie die beiden anderen Einträge („Anzeigen", „Standardbild wählen"). Ein Label ist nicht tastaturfokussierbar und kann per Enter/Leertaste nicht ausgelöst werden — Anwenderinnen, die ausschließlich mit der Tastatur arbeiten, erreichen den Upload nicht; die Aktion wirkt im Menü zwar identisch, ist aber nur per Maus bedienbar.

  Empfehlung: Den Eintrag als `<button>` rendern und den Klick an das `InputFile` weiterreichen (z. B. über `for`-Attribut auf ein sichtbar gestyltes Input-Element oder JS-Klick-Forwarding), damit alle drei Menüpunkte gleich bedienbar sind.

### FinanceManager.Web/Resources/Pages.de.resx / Pages.en.resx (Sicherheitsabfrage Kontotyp-Wechsel)

- **Erreichbarkeit** — Die Sicherheitsabfrage beim Kontotyp-Wechsel (`Confirmation_AccountTypeChange_ToRuleBound_Message` / `_FromRuleBound_Message`) spricht von einem „regelgebundenen Typ", ohne den konkret gewählten Kontotyp zu benennen. Eine Anwenderin, die im Dropdown „Kreditkartenkonto" ausgewählt hat, muss selbst herleiten, dass damit genau dieser Typ gemeint ist; „regelgebunden" ist zudem Fachjargon ohne Erklärung. Der Folgesatz beschreibt die Regel zwar, bleibt aber technisch („Split eines Elterneintrags").

  Empfehlung: Quell- und Zieltyp im Dialogtext konkret benennen (z. B. „Der Kontotyp wird zu „Kreditkartenkonto" geändert") und „regelgebunden" durch eine Alltagsformulierung ersetzen (z. B. „Dieser Kontotyp hat besondere Buchungsregeln").

## Geprüfte Interaktionen

Liste der aus der Anforderung geprüften Benutzerinteraktionen:
- Aufruf der Kontodetailseite (Stammdatenpanel mit Zeilenstruktur/Icons, Infoboxen rechts, Monatsdiagramm darunter) → unauffällig
- Felder im Stammdatenpanel ändern (Name, IBAN, Bankkontakt per Namenssuche, Sparplan-Erwartung, Checkboxen) → unauffällig
- Kontotyp per Dropdown mit Klartext-Optionen (Girokonto/Sparkonto/Kreditkartenkonto) wechseln → unauffällig
- Sicherheitsabfrage vor dem Speichern bei Wechsel von/zu regelgebundenem Typ (beide Richtungen, Abbruch erhält Eingaben) → Befund vorhanden (Dialogwortlaut, siehe oben); Funktion selbst OK
- Klick auf Symbolbild/Platzhalter öffnet Kontextmenü → unauffällig
- Menüpunkt „Anzeigen" öffnet Vorschau-Overlay → unauffällig
- Menüpunkt „Bild hochladen" (Upload, Fehlerfeedback per Fehlerbanner „Das Symbolbild konnte nicht hochgeladen werden.") → Befund vorhanden (Tastatur-Erreichbarkeit des Menüeintrags)
- Menüpunkt „Standardbild wählen" öffnet Auswahl-Overlay mit benannten Symbolen (Bank, Kreditkarte, Sparschwein, Geldbörse, Münzen, Tresor) → unauffällig
- Mouse-Over auf Diagrammbalken zeigt Langtext mit Einzelwerten (Einnahmen/Ausgaben) → unauffällig
- Legende und Summenwerte „Jahressumme Einnahmen/Ausgaben {Jahr}" unter dem Diagramm → unauffällig
- Feste Monatszeitleiste ohne Intervall-Auswahl → unauffällig
- Platzhalter ohne Symbol („Kein Bild gewählt", generisches Bildsymbol) → unauffällig
- Symbol-Infobox bei Neuanlage ausgeblendet → unauffällig
- Leerzustände bei fehlenden Monatsdaten („Keine Vergleichsdaten", „–" beim Vormonat) → Befund vorhanden (laufender Monat zeigt 0,00 € bei Ladefehler)
- Speichern/Zurücksetzen/Löschen über Ribbon → unauffällig

## Geprüfte Dateien

Liste aller geprüften UI-Dateien:
- `FinanceManager.Web/Components/Pages/CardPage.razor`
- `FinanceManager.Web/Components/Pages/GenericCardPage.razor`
- `FinanceManager.Web/Components/Shared/CardInfoBoxes.razor`
- `FinanceManager.Web/Components/Shared/SymbolPreviewPanel.razor`
- `FinanceManager.Web/Components/Shared/StandardSymbolPickerPanel.razor`
- `FinanceManager.Web/Components/Shared/AggregateBarChart.razor`
- `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs`
- `FinanceManager.Web/ViewModels/Common/BaseCardViewModel.cs`
- `FinanceManager.Web/ViewModels/Common/AggregateBarChartViewModel.cs`
- `FinanceManager.Web/ViewModels/Common/ListRendering.cs`
- `FinanceManager.Web/ViewModels/Common/CardInfoBox.cs`
- `FinanceManager.Web/ViewModels/Common/ChartContract.cs`
- `FinanceManager.Web/Resources/Pages.resx`, `Pages.de.resx`, `Pages.en.resx`
- `FinanceManager.Shared/StandardSymbolCatalog.cs`, `StandardSymbolEntry.cs`
- `FinanceManager.Shared/Dtos/Accounts/RuleBoundAccountTypes.cs`, `AccountType.cs`
- `FinanceManager.Shared/Dtos/Common/AggregateSplitSeriesDto.cs`
