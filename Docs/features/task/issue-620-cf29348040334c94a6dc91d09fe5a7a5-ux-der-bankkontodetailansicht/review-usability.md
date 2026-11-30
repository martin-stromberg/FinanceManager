# Usability-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### BankAccountCardViewModel.cs / Pages.*.resx (Kontodetailseite — Stammdatenfeld „Kontotyp")

- **Erreichbarkeit** — Wählt die Anwenderin im Kontotyp-Dropdown „Kreditkartenkonto", erscheint unter dem Feld der Hinweis `Card_FieldInfo_AccountType_RuleBound`: „Regelgebundener Typ: Auszugsentwürfe sind nur als Split eines Elterneintrags eines Girokontos buchbar" (Pages.de.resx:3538). „Regelgebundener Typ", „Split" und „Elterneintrag" sind interner Fachjargon — eine nicht-technische Anwenderin kann daraus nicht ableiten, was das für ihr Konto bedeutet und warum später eine Sicherheitsabfrage kommt. Die eigentliche Sicherheitsabfrage beim Speichern ist dagegen vorbildlich formuliert (konkrete Typnamen, Alltagssprache).

  Empfehlung: Den Hinweistext an der bereits verständlichen Dialogformulierung ausrichten, z. B. „Hinweis: Auszugsentwürfe dieses Kontos können nur gemeinsam mit einem übergeordneten Auszugseintrag eines Girokontos gebucht werden." — ohne die Begriffe „regelgebunden"/„Split".

### BankAccountCardViewModel.cs / Pages.*.resx (Kennzahlen-Infobox — Monatseinträge)

- **Erreichbarkeit** — Die Schlüsselwertpaare der Kennzahlen-Box tragen die Beschriftung `Card_InfoBox_MonthSum_Label` „Buchungen {Monat}" (Pages.de.resx:3532), angezeigt wird aber der **Netto**-Buchungssaldo (Einnahmen minus Ausgaben, `BankAccountCardViewModel.cs:251-262`). „Buchungen November: 1.234,56 €" liest sich für eine Laiin eher als Anzahl der Buchungen oder als Gesamtsumme aller Buchungsbeträge — nicht als Saldo. Zudem ist die Begrifflichkeit inkonsistent zur Delta-Zeile direkt darüber, die denselben Wert „Buchungssaldo … gg. Vormonat" nennt (`Card_InfoBox_ChangeVsPreviousMonth`).

  Empfehlung: Label vereinheitlichen/präzisieren, z. B. „Buchungssaldo {0}" — dann deckt sich der Eintrag begrifflich mit der Vergleichszeile.

### CardInfoBoxes.razor (Symbol-Infobox — Kontextmenü)

- **Erreichbarkeit** — Der einzige Zugang zu „Anzeigen", „Bild hochladen" und „Standardbild wählen" ist ein unbeschrifteter Klick auf das 64-px-Symbolbild (CardInfoBoxes.razor:44-55). Weder das Bild noch der Tooltip signalisieren eine Aktion: Das `title`-Attribut zeigt nur „Symbol" bzw. „Kein Bild gewählt" — eine Anwenderin, die das Kontobild ändern möchte, hat keinen visuellen Hinweis (kein Menü-Indikator, kein „Bearbeiten"-Icon, kein Handlungs-Tooltip), dass hinter dem Bild ein Menü steckt. Die Funktionen existieren, sind aber nur durch Zufall oder Vorwissen auffindbar.

  Empfehlung: Tooltip handlungsorientiert formulieren (z. B. „Symbol anzeigen oder ändern" / „Kein Bild — Klicken zum Auswählen") und/oder eine kleine sichtbare Affordanz ergänzen (Caret-/Stift-Icon in der Ecke des Bildbuttons).

## Geprüfte Interaktionen

Liste der aus der Anforderung geprüften Benutzerinteraktionen:
- Kontodetailseite aufrufen → Stammdatenpanel (zeilenbasiert, Icons, Zusatztexte), Infoboxen und Diagramm laden → unauffällig
- Kennzahlen-Infobox lesen: „Aktueller Saldo" mit Label und Währungsformat, Vergleichsgröße „Buchungssaldo {±Wert} (+x,x %) gg. Vormonat", Leerzustände „–" und „Keine Vergleichsdaten" → Monatslabel Befund (s. oben)
- Symbolbild anklicken → Kontextmenü mit „Anzeigen"/„Bild hochladen"/„Standardbild wählen" → Menü-Auffindbarkeit Befund (s. oben)
- „Bild hochladen": Dateiauswahl über flächendeckendes `InputFile` (Maus, Touch und Tastatur erreichbar); Fehler (zu große Datei, Serverablehnung, Zuordnungsfehler) werden als lokalisierte Fehlermeldung im Fehlerbanner angezeigt (`Err_Symbol_UploadFailed` / `Err_Symbol_AssignFailed`) → unauffällig
- „Anzeigen" → vergrößerte Vorschau im Overlay mit Schließen-Schaltfläche; nur bei gesetztem Symbol angeboten → unauffällig
- „Standardbild wählen" → Auswahlgrid mit sechs benannten, lokalisierten Standardsymbolen (Bank, Kreditkarte, Sparschwein, Geldbörse, Münzen, Tresor) → unauffällig
- Kein Symbol gesetzt → Platzhalter-Sprite mit Tooltip „Kein Bild gewählt"; Neuanlage blendet die Symbol-Box vollständig aus → unauffällig
- Kontotyp bei Bestandskonto ändern: Dropdown mit lokalisierten Typnamen (Girokonto/Sparkonto/Kreditkartenkonto), keine internen Kennungen; Sicherheitsabfrage beim Wechsel von/zu Kreditkartenkonto mit konkreten Typnamen und richtungsabhängigem Text; Abbruch belässt die ungespeicherten Werte → Dialog unauffällig, Feldhinweis Befund (s. oben)
- Diagramm: Legende „Einnahmen"/„Ausgaben" mit Farbfeldern, Mouse-Over-Tooltips mit Einzelwerten je Serie, Jahressummen mit Jahreszahl, fester Monatszeitraum ohne Intervallwahl, „Keine Daten"-Leerzustand → unauffällig
- Sichtbare Aktionen prüfen (Speichern mit Bestätigung, Ribbon-Aktionen, Menüeinträge, Overlay-Flüsse) — alle Handler verdrahtet, Blockaden erklärt → unauffällig
- Übrige Card-Seiten und HomeKpiGrid: `InfoBoxes`/`Rows`/`DataKind` sind opt-in bzw. standardmäßig leer — keine sichtbare Veränderung → unauffällig

## Geprüfte Dateien

Liste aller geprüften UI-Dateien:
- `FinanceManager.Web/Components/Pages/CardPage.razor`
- `FinanceManager.Web/Components/Pages/GenericCardPage.razor`
- `FinanceManager.Web/Components/Shared/CardInfoBoxes.razor`
- `FinanceManager.Web/Components/Shared/SymbolPreviewPanel.razor`
- `FinanceManager.Web/Components/Shared/StandardSymbolPickerPanel.razor`
- `FinanceManager.Web/Components/Shared/AggregateBarChart.razor`
- `FinanceManager.Web/Components/Shared/ConfirmDialog.razor`
- `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs`
- `FinanceManager.Web/ViewModels/Common/CardInfoBox.cs`
- `FinanceManager.Web/ViewModels/Common/ChartContract.cs`
- `FinanceManager.Web/ViewModels/Common/AggregateBarChartViewModel.cs`
- `FinanceManager.Web/ViewModels/Common/BaseCardViewModel.cs`
- `FinanceManager.Web/ViewModels/Common/ListRendering.cs`
- `FinanceManager.Web/Services/ConfirmationRequest.cs`
- `FinanceManager.Web/Resources/Pages.resx`, `Pages.de.resx`, `Pages.en.resx`
- `FinanceManager.Web/wwwroot/css/app.AggregateBarChart.css`
- `FinanceManager.Shared/StandardSymbolCatalog.cs`, `StandardSymbolEntry.cs`
- `FinanceManager.Shared/Dtos/Accounts/RuleBoundAccountTypes.cs`
- `FinanceManager.Shared/Dtos/Common/AggregateSplitPointDto.cs`, `AggregateSplitSeriesDto.cs`
- `FinanceManager.Web/Controllers/PostingsController.cs`, `AccountsController.cs`, `AttachmentsController.cs`
- `FinanceManager.Infrastructure/Reports/PostingTimeSeriesService.cs`
