# Übersetzte Anforderung

Designabnahme-Korrektur zur Bankkonto-Detailansicht (Issue #620, PR #633). Die in der ersten Runde umgesetzte Anreicherung der Kartenansicht (generisches Stammdatenpanel mit Zeilenmodell, typisierte System-Infoboxen, Multi-Value-Diagramm) bleibt bestehen; diese Runde korrigiert die Abweichungen der Umsetzung vom Designentwurf und konkretisiert die zuvor offen gebliebenen Punkte.

### Fachliche Zusammenfassung

Die Bankkonto-Detailansicht wird an den Designentwurf angeglichen: Feld-Symbole wandern vom Feldlabel in das Eingabefeld, der Bankkontakt erhält seinen ergänzenden Text, das Stammdatenpanel enthält nur die im Entwurf als Eingabefeld gezeigten Informationen, und die Kennzahl-Infobox erscheint ohne Titel mit größerem Hauptwert und dunkel hinterlegten Schlüsselwertpaaren. Das Diagramm zeigt die monatliche Kontobewegung aller zwölf Monate des aktuellen Jahres mit den bisherigen vorzeichengefärbten Einzelbalken (grün/rot, Farbverlauf erlaubt); Titel mit Diagrammsymbol liegt innerhalb des Diagramm-Panels und die beiden Summenwerte werden als eigenständige Panels hervorgehoben. Das Symbol der Symbol-Infobox wird zentriert.

### Fachlicher Scope

- **Verarbeitungseinheit:** Die Darstellung einer einzelnen Bankkonto-Detailkarte (`card/accounts/{id}`) — bestehend aus Stammdatenpanel, System-Infoboxen (Kennzahl, Symbol) und dem Kontobewegungsdiagramm inklusive Summenwerten. Es wird ausschließlich die Präsentation korrigiert; Fachlogik (Speichern, Kontotyp-Wechsel mit Sicherheitsabfrage, Symbol-Kontextmenü, Server-Aggregate) bleibt unverändert.
- **Auslösende Ereignisse:** Anzeige der Bankkonto-Detailkarte im Browser (Desktop und mobile Ansicht). Keine neue Nutzeraktion, kein neuer Systemtrigger.
- **Erwartete Wirkung:** Die gerenderte Karte entspricht dem Designentwurf in Feldzuordnung, Symbolposition, Infobox-Darstellung und Diagramm-/Summen-Präsentation; der Anwender sieht die monatliche Kontobewegung des laufenden Kalenderjahres ohne horizontalen Scrollbalken.
- **Umgang mit fehlenden Objekten:** Kein Bankkontakt bzw. Bankkontakt ohne `Description` → kein ergänzender Text am Feld. Konto ohne Buchungen in einem Monat → Balkenwert 0, Monat bleibt sichtbar. Zukünftige Monate des laufenden Jahres → Balkenwert 0. Fehlende Split-/Aggregatdaten → bisherige definierte Leerzustände (Kennzahl-Box „–", `nodata`-Chart) gelten weiter.
- **Scope-Ausschlüsse:**
  - Der Diagrammtyp `MultiSeries` (Einnahmen-/Ausgaben-Gegenüberstellung wie im Entwurf) bleibt als definierter Typ bestehen, wird aber **nicht** auf der Bankkontokarte verwendet — keine Umsetzung der Entwurfs-Balkendarstellung in dieser Runde.
  - Entwurfsinhalte ohne Datenquelle werden nicht neu eingeführt: BIC/BLZ, Filiale/Ansprechpartner-Angaben, „SEPA Instant fähig"-Badge, Anzahl verknüpfter Sparpläne sowie alternative Kennzahl-Schlüsselwerte (Verfügbarer Betrag, Dispositionskredit, Vormerkposten). Die vereinbarten Schlüsselwertpaare „Buchungen im Monat"/„Buchungen im Vormonat" bleiben.
  - Keine neuen persistierten Felder, keine API-Vertragsänderung mit neuem Response-Schema, keine Konfigurierbarkeit.
  - Übrige Detailansichten (Kontakte, Sparpläne, Wertpapiere usw.) werden nicht gesondert angepasst; sie profitieren lediglich über die generische Infrastruktur.

### Verbindliche Anforderungsliste

1. **Ergänzender Text Bankkontakt:** Das Feld „Bankkontakt" (`Card_Caption_Account_Contact`) zeigt als `InfoText` die Beschreibung (`Contact.Description`) des verknüpften Kontakts, sofern vorhanden.
2. **Symbolposition am Eingabefeld:** Das Feld-Symbol (`CardField.Icon`) steht nicht vor dem Feldlabel, sondern am/anfangs des Eingabefeldes — es wirkt als Teil des Eingabefeldes, der beschreibbare Bereich beginnt daneben. Das Eingabefeld nimmt die maximale verfügbare Breite ein: bei einattributigen `CardRow`s die Panelbreite abzüglich Margin, bei zweiattributigen Zeilen die halbe Breite.
3. **Feldzuordnung Stammdatenpanel/Infoboxen:** Das Stammdatenpanel enthält genau die Informationen, die der Entwurf als Eingabefeld zeigt (Kontobezeichnung, Kontotyp, IBAN, Bankkontakt, Sparplanausführung, Flags Wertpapierabwicklung/Sammelkonto). Der aktuelle Saldo ist kein Stammdatenfeld — er wird ausschließlich in der Kennzahl-Infobox dargestellt; das bestehende `Card_Caption_Account_Balance`-Feld entfällt aus den Panel-Zeilen.
4. **Kennzahl-Infobox ohne Titel:** Die Box zeigt keinen Titel („Kennzahlen" entfällt); der Inhalt (Hauptwert-Label, Wert, Infotext, Schlüsselwertpaare) trägt die Bedeutung allein. Ein leerer `TitleResourceKey` darf keinen Titel rendern.
5. **Hauptwert-Schriftgröße:** Der aktuelle Saldo (`KeyValueInfoBox.MainValue`) wird eine Schriftgröße größer dargestellt als bisher.
6. **Schlüsselwertpaare mit schwarzem Hintergrund:** Die Eintragsliste (`KeyValueInfoBox.Entries`) erhält einen schwarzen/dunkel hinterlegten Block wie im Entwurf.
7. **Diagrammtitel im Panel:** Der Titel des Diagramms liegt innerhalb des Diagramm-Panels, trägt ein kleines Diagrammsymbol und darf größer sein als bisher. Das Diagramm liegt in einem eigenen Panel.
8. **Diagrammdaten Bankkonto:** Das Diagramm zeigt die monatliche Kontobewegung (Netto-Buchungssumme) des Kontos für alle zwölf Monate des aktuellen Kalenderjahres. Noch zukünftige Monate werden mit Wert 0 gezeigt. Befindet sich das aktuelle Datum im Januar, werden die zwölf Monate des Vorjahres gezeigt.
9. **Balkendarstellung:** Pro Monat ein einzelner Balken wie bisher (Diagrammtyp `SingleSeries`): positives Ergebnis grün, negatives Ergebnis rot, optional mit Farbverlauf. Der Multi-Value-Typ mit Legende bleibt im Vertrag erhalten, ist für diese Ansicht aber nicht erforderlich.
10. **Mobile Darstellung ohne Scrollbalken:** Das Diagramm erzeugt keinen horizontalen Scrollbalken; in der mobilen Ansicht dürfen platzabhängig Monate (Balken, nicht nur Achsenlabels) wegfallen.
11. **Summenwerte als Panels:** Die beiden Summenwerte („Jahressumme Einnahmen", „Jahressumme Ausgaben") werden als hervorstechende Panels nach Entwurf dargestellt — je mit Symbol, Titel, Wert und Zusatztext (`ChartTotalItem.IconSymbol`/`InfoText` befüllen und panel-artig rendern).
12. **Symbol zentriert:** Das Symbol der Symbol-Infobox (`SymbolInfoBox`, 64-px-Schaltfläche) wird mittig in seinem Panel angezeigt.

### Betroffene Klassen und Komponenten

- **UI-Markup/Styling:**
  - `FinanceManager.Web/Components/Pages/GenericCardPage.razor` — Icon aus dem Label-Bereich (`card-cell-label`) in das Eingabefeld (`RenderEditableField`/`card-cell-value`); Breitenverhalten der Zellen.
  - `FinanceManager.Web/Components/Shared/CardInfoBoxes.razor` — optionaler Titel, größerer `MainValue`, dunkler Hintergrund der Eintragsliste, zentriertes Symbol.
  - `FinanceManager.Web/Components/Shared/AggregateBarChart.razor` — Panel-Container mit Titel + Diagrammsymbol, Summenwerte als Panels, Wegfall des horizontalen Scrollbalkens (`GetBarTrackMinWidth`/`.bars-scroll`), responsives Weglassen von Monaten, Farbverlauf der Einzelbalken.
  - `FinanceManager.Web/wwwroot/css/app.AggregateBarChart.css` sowie ggf. Karten-Styles — Panel-/Icon-/Infobox-Styles.
  - `FinanceManager.Web/Components/Pages/CardPage.razor` — Einbettung des Diagramm-Panels.
- **ViewModels/Verträge:**
  - `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs` — `BuildCardRecordsAsync` (Bankkontakt-`InfoText` aus `Contact.Description`, `balanceField` entfernen, Zeilenmodell prüfen), `BuildInfoBoxes` (Titel leer), `ChartViewModel` (SingleSeries, Jahresfenster, Totals).
  - `FinanceManager.Web/ViewModels/Common/AggregateBarChartViewModel.cs` — Laden der zwölf Monate des aktuellen Jahres (fehlende Monate = 0), Januar→Vorjahr-Regel, Totals auch ohne MultiSeries, optional `TitleIcon`/Panel-Schalter.
  - `FinanceManager.Web/ViewModels/Common/CardInfoBox.cs` — Titel optional dokumentiert.
  - `FinanceManager.Web/ViewModels/Common/ChartContract.cs` — `ChartTotalItem` ggf. erweitern (Icon/InfoText bereits vorhanden).
- **Server (bedingt):** `PostingsController`/`IPostingTimeSeriesService` — falls die zwölf-Monats-Jahresreihe serverseitig vervollständigt werden soll statt clientseitig aufgefüllt (Umsetzungsdetail, vorzugsweise clientseitig aus vorhandenen Monatsaggregaten).
- **Ressourcen:** `FinanceManager.Web/Resources/Pages.resx`, `Pages.de.resx`, `Pages.en.resx` — neue Texte (z. B. Summen-Zusatztexte, Diagrammtitel), veraltete Keys (z. B. `Card_InfoBox_KeyFigures_Title`) bereinigen.
- **Tests:** `AccountDetailViewModelTests`, `GenericCardPageRowsTests`, `CardInfoBoxesTests`, `AggregateBarChartTests`, `AccountCardUxPlaywrightTests` (Sichtprüfung der Abnahme-Screenshots, Mobile-Ausschnitt ohne Scrollbalken).

### Implementierungsansatz

- **Stammdatenpanel:** `CardField.Icon` wird im `RenderEditableField`-Fragment als Leading-Icon des Eingabefelds gerendert (Icon-Bereich + Eingabe in einer optisch zusammenhängenden Feldfläche); die Label-Zeile zeigt nur noch den Titel. Für nicht editierbare Felder gilt dieselbe Icon-Platzierung am Wert. `BankAccountCardViewModel` liefert den Bankkontakt-`InfoText` aus `ContactDto.Description` und entfernt das Saldo-Feld aus `Rows`/`Fields` (der Saldo bleibt über die Kennzahl-Box sichtbar).
- **Infoboxen:** `CardInfoBoxes.razor` rendert den Titel nur bei nicht-leerem `TitleResourceKey`; `MainValue` erhält die nächstgrößere Schriftstufe, `Entries` einen dunkel hinterlegten Container; die Symbol-Box zentriert den Inhalt.
- **Diagramm:** `BankAccountCardViewModel.ChartViewModel` stellt auf `ChartDataKind.SingleSeries` um und liefert alle zwölf Monats-Zeitpunkte des aktuellen Kalenderjahres (fehlende/zukünftige Monate mit `Amount = 0`, `ShortLabel` = Monatsname); im Januar wird das Vorjahr adressiert. `AggregateBarChart.razor` erhält einen Panel-Header (Diagrammsymbol + Titel), rendert `Totals` als Karten-Panels mit Icon/Titel/Wert/Zusatztext und entfernt die Scroll-Mindestbreite zugunsten platzabhängiger Monatsreduktion. Die Split-Aggregate-Daten (`AggregateSplitSeriesDto` mit `YearToDateIncome`/`YearToDateExpense` und Monats-Punkten) können als Datenquelle für Balken-Nettowerte und Summen weiterverwendet werden — die Umbau-Entscheidung (SingleSeries-Endpunkt vs. Split-Response im Single-Rendering) obliegt der Umsetzungsplanung.
- **Generizität wahren:** Alle Änderungen erfolgen über die generischen Verträge (`CardField`, `CardRow`, `CardInfoBox`, `ChartContract`/`AggregateBarChartViewModel`); das Seiten-Markup enthält weiterhin keine entitätsspezifischen Sonderfälle. Rückwärtskompatibilität für Flat-Layout-Karten (`Rows == null`), `HomeKpiGrid`-Diagramme und übrige Card-ViewModels sicherstellen.
- **Projektregeln:** Neue UI-Texte in `Pages.resx`/`Pages.de.resx`/`Pages.en.resx` (de + en), Icons aus `icons/sprite.svg`, keine root-absoluten `href`/`src`-Literale (Guard-Test `RazorRootAbsolutePathTests`), neue Enum-Mitglieder in `EnumCoverageTests` nachziehen.

### Konfiguration

Keine. Die Darstellung ist fest im Vertrag verdrahtet; Balkenfarben bleiben über `PositiveColor`/`NegativeColor` des `AggregateBarChartViewModel` steuerbar.

### Offene Fragen

1. **Januar-Regel:** „Im Januar wird das Vorjahr gezeigt" wird so interpretiert, dass bei einem Kalenderdatum im Januar das Diagramm die zwölf Monate des Vorjahres zeigt (das laufende Jahr hätte elf Nullmonate). Bestätigung empfohlen — Alternative wäre, dass lediglich der Januar-Datenpunkt das Vorjahr adressiert.
2. **Sparplanausführungs-Zeile:** Der Entwurf zeigt „Verknüpfte Sparplanausführung" als hervorgehobene Infozeile („3 aktive Sparpläne verknüpft / Monatlich: 750,00 € …"), nicht als Enum-Eingabefeld. Soll `SavingsPlanExpectation` weiterhin editierbar bleiben (Annahme: ja, als Eingabefeld dieser Zeile) und die Entwurfs-Inhalte ohne Datenquelle entfallen?
3. **IBAN-Zusatzinfo:** Der Entwurf zeigt unter der IBAN eine BIC-Zeile; `Account`/`AccountDto` haben kein BIC-Feld. Annahme: entfällt, das IBAN-Feld erhält keinen ergänzenden Text.
4. **Monatsreduktion mobil:** Welche Monate fallen zuerst weg (z. B. älteste oder gleichmäßiges Ausdünnen) und bis zu welcher Mindestanzahl — Detail der Umsetzung, sofern keine Kundenvorgabe folgt.
5. **Totals-Datenquelle:** Die Jahressummen stammen aus `AggregateSplitSeriesDto`; bei Umstellung des Diagramms auf den SingleSeries-Endpunkt müssen die Summen weiterhin geladen werden (Split-Endpunkt parallel oder Summen in der Jahresreihe mitliefern) — Umsetzungsdetail für die Planung.
