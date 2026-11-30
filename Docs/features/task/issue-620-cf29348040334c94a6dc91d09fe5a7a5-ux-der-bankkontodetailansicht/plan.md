# Umsetzungsplan: UX der Bankkontodetailansicht — Designabnahme-Korrektur (Issue #620, Runde 2)

## Übersicht

Die Bankkonto-Detailkarte (`card/accounts/{id}`) wird an den abgenommenen Designentwurf angeglichen: Feld-Symbole wandern vom Label in die Eingabefeld-Box, der Bankkontakt erhält einen Zusatztext aus `Contact.Description`, das Saldo-Feld entfällt aus dem Stammdatenpanel, die Kennzahl-Infobox wird titellos mit größerem Hauptwert und dunkel hinterlegten Schlüsselwertpaaren gerendert, das Kontobewegungsdiagramm zeigt die zwölf Monate des Kalenderjahres als vorzeichengefärbte Einzelbalken in einem eigenen Panel mit Titel-Icon, und die zwei Jahressummen werden als eigenständige Panels dargestellt. Betroffen sind ausschließlich Präsentationsschicht und generische Darstellungsverträge (`CardField`, `CardInfoBox`, `ChartContract`, `AggregateBarChartViewModel`); Fachlogik, Server-Endpunkte und Persistenz bleiben unverändert.

## Scope-Klärung

Verbindliche fachliche Abgrenzung vor der Umsetzung — übernommen bzw. konkretisiert aus dem Abschnitt `Fachlicher Scope` der `requirement.md`:

|| Feld | Festlegung |
||------|------------|
|| Verarbeitungseinheit | Die Darstellung einer einzelnen Bankkonto-Detailkarte — Stammdatenpanel, System-Infoboxen (Kennzahl, Symbol) und Kontobewegungsdiagramm inklusive Summenwerte. Es wird nur die Präsentation korrigiert; Speichern, Kontotyp-Wechsel mit Sicherheitsabfrage, Symbol-Kontextmenü und Server-Aggregate bleiben unverändert. |
|| Auslösende Ereignisse | Anzeige der Bankkonto-Detailkarte im Browser (Desktop und mobile Ansicht). Keine neue Nutzeraktion, kein neuer Systemtrigger. |
|| Erwartete Wirkung | Die gerenderte Karte entspricht dem Designentwurf in Feldzuordnung, Symbolposition, Infobox-Darstellung und Diagramm-/Summen-Präsentation; der Anwender sieht die monatliche Kontobewegung des laufenden Kalenderjahres ohne horizontalen Scrollbalken. |
|| Umgang mit fehlenden Objekten | Kein Bankkontakt bzw. Bankkontakt ohne `Description` → kein Zusatztext am Feld. Konto ohne Buchungen in einem Monat → Balkenwert 0, Monat bleibt sichtbar (alle 12 Monate werden gerendert, `nodata` nur bei Ladefehler/`null`-Response). Zukünftige Monate → Balkenwert 0. Fehlende Split-Daten → bestehende Leerzustände (Kennzahl-Box „–", `nodata`-Chart) gelten weiter. |

### Scope-Ausschlüsse

Jede Einschränkung gegenüber einer naheliegenden Nutzererwartung ist hier als bewusster Ausschluss mit Begründung und Status zu führen.

|| # | Einschränkung / Ausschluss | Begründung | Status |
||---|----------------------------|------------|--------|
|| 1 | Der Diagrammtyp `MultiSeries` (Entwurfs-Gegenüberstellung Einnahmen/Ausgaben) wird **nicht** auf der Bankkontokarte verwendet. | Expliziter Scope-Ausschluss der Designabnahme; der Typ bleibt im Vertrag für andere Verbraucher erhalten. | bestätigt (vorgegeben durch requirement.md) |
|| 2 | Entwurfsinhalte ohne Datenquelle werden nicht eingeführt: BIC/BLZ, Filiale/Ansprechpartner, „SEPA Instant fähig"-Badge, Anzahl verknüpfter Sparpläne, alternative Kennzahlen (Verfügbarer Betrag, Dispositionskredit, Vormerkposten), dritte Summen-Kachel „Ø Monatsüberschuss". | Kein Datenfeld im Domain-/DTO-Modell; vereinbarte Schlüsselwerte bleiben „Buchungssaldo aktueller Monat"/„Buchungssaldo Vormonat". | bestätigt (vorgegeben durch requirement.md) |
|| 3 | Keine neuen persistierten Felder, keine API-Vertragsänderung mit neuem Response-Schema, keine Konfigurierbarkeit. | Präsentationskorrektur; der bestehende Split-Endpunkt liefert alle benötigten Daten. | bestätigt (vorgegeben durch requirement.md) |
|| 4 | Übrige Detailansichten (Kontakte, Sparpläne, Wertpapiere) werden nicht gesondert angepasst. | Sie profitieren nur über die generische Infrastruktur; keine eigenen Korrekturen. | bestätigt (vorgegeben durch requirement.md) |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Diagramm-Datenquelle Bankkonto | Bestehender Endpunkt `api/accounts/{id}/aggregates/split` (`AggregateSplitSeriesDto`) bleibt Datenquelle; neuer `ChartDataKind.SingleSeriesFromSplit` deserialisiert die Split-Response und rendert einen Netto-Balken je Monat plus `Totals`. | Split-Response enthält Monats-Income/Expense (Balken-Netto) **und** die Basis für die Summenwerte in einem Dokument; der `aggregates`-SingleSeries-Endpunkt liefert keine Jahressummen — ein zweiter paralleler Abruf oder ein neuer Endpunkt wäre nötig (Scope-Ausschluss: keine API-Vertragsänderung). |
| `ChartDataKind` vs. separates Lade-Flag | Neues Enum-Mitglied `SingleSeriesFromSplit` koppelt — wie `MultiSeries` bereits — Response-Shape und Render-Modus. | `DataKind` entscheidet heute bereits über Deserialisierung (Split-DTO vs. Punktliste) **und** Darstellung; ein dritter Wert folgt exakt diesem Muster. Pflicht-Folgeänderung: `EnumCoverageTests`. |
| Jahresfenster (12 Monate, Januar→Vorjahr) | Clientseitig im `AggregateBarChartViewModel.LoadSingleSeriesFromSplitAsync`: Referenzdatum aus der neuen Zeit-Seam `UtcNowProvider` (Default `() => DateTime.UtcNow`); Referenzjahr = `now.Year`, bei `now.Month == 1` Vorjahr; zwölf `TimeSeriesPoint`s Jan–Dez werden immer erzeugt, fehlende `dto.Points` mit `Amount = 0` aufgefüllt. | Kein Server-Umbau nötig; der Split-Endpunkt liefert mit `take: 36` alle benötigten Monate inkl. Vorjahr. UTC-Basis folgt `PostingTimeSeriesService` (`DateTime.UtcNow`, `BookingDate`-Gruppierung). |
| Zeit-Seam für den Januar→Vorjahr-Zweig | Neue Property `UtcNowProvider` (`Func<DateTime>`, Default `() => DateTime.UtcNow`) auf `AggregateBarChartViewModel`; `LoadSingleSeriesFromSplitAsync` liest das Referenzdatum ausschließlich über `UtcNowProvider()`. | Das VM besitzt heute keinen `DateTime`-Zugriff; ohne Seam ist der Januar-Zweig nicht deterministisch testbar (Systemdatum nicht steuerbar, auch nicht in E2E). Gewählt ist eine setzbare VM-Property statt eines Parameters an `LoadSingleSeriesFromSplitAsync`: `LoadAsync(period)` ist der öffentliche Einstieg (`OnParametersSetAsync` ruft parameterlos über `_period` auf) — ein Methodenparameter liefe nicht durch den produktiven Pfad und würde nur Tests bedienen. |
| Summenwerte (`Totals`) | Werden aus den zwölf Fenster-Punkten summiert (Σ Income / Σ Expense), **nicht** aus `YearToDateIncome`/`YearToDateExpense`; Jahres-Platzhalter `{0}` der Titel = Referenzjahr. | Im Januar zeigt das Diagramm das Vorjahr — `dto.Year`/YTD-Summen beziehen sich auf das laufende Jahr und wären dort inkonsistent. |
| `ChartTotalItem.InfoText`-Inhalt | Prozentuale Veränderung der Summe gg. dem vorangegangenen Kalenderjahr (`Σ` der zwölf Vorfenster-Monate aus denselben `dto.Points`, seitenbezogen: Einnahmen-Vergleich am Einnahmen-Total, Ausgaben-Vergleich am Ausgaben-Total); `null` — und damit kein `.total-info`-Element — wenn keine Vorjahrespunkte vorliegen **oder** die jeweilige Vorjahressumme `0` ist (kein Prozentwert auf Basis 0, Spiegel des Bestandsmusters `KeyValueInfoBox_ZeroPreviousMonth_HidesPercent`). | Entspricht dem Entwurfs-„Zusatztext" und dem etablierten Muster `Card_InfoBox_ChangeVsPreviousMonth`; ohne neuen Endpunkt berechenbar (`take: 36` reicht für den Vorjahres-Vergleich). Der Null-Summen-Fall ist damit verbindlich definiert: Division durch 0 würde einen unsinnigen/unendlichen Prozentwert erzeugen. |
| Icon im Eingabefeld | Generischer Wrapper `.card-field-wrap` um `RenderEditableField(f)` in `.card-cell-value`: Flex-Container (Feld-Box mit `--bg-alt`-Hintergrund, Rahmen, Icon links, Kontrollelement `flex:1`). **Styling als Regelblock in `app.css`** (kein neues Stylesheet, kein `<link>`-Eintrag). Gilt für editierbare **und** nicht editierbare Felder sowie alle Editor-Arten. | Ein Wrapper statt Umbau jedes Einzel-Editors in `RenderEditableField`; Label zeigt nur noch Text. Reine Inline-Styles scheiden aus: Der Look „Icon als Teil des Eingabefelds" erfordert einen Descendant-Reset des enthaltenen `input`/`select` (eigenen Rahmen/Hintergrund aus `theme.Dark.css` entfernen, Fokus-Ring auf die Box verlegen) — nicht per `style`-Attribut ausdrückbar. `app.css` enthält bereits `.card-*`-Selektoren für genau solche Fälle (`card-view-responsive`, `card-embedded-list`); die Platzierung dort verletzt die Inline-Style-Konvention der *Zellen*-Styles daher nicht — sie gilt nur für das, was Inline-Styles ausdrücken können. |
| Monatsreduktion ohne Scrollbalken | `.bars-scroll`/`GetBarTrackMinWidth` entfällt komplett; `.thin-bars`-Opt-in (`AggregateBarChartViewModel.ThinBarsOnNarrow`) aktiviert `container-type: inline-size` auf `.chart` plus zwei `@container`-Stufen, die per `:nth-child`-Selektoren Balkenzellen (`.bar-cell`) und deren Labels (`.lbl`) gleichermaßen ausblenden: < 30 rem jede zweite Position außer der letzten, < 18 rem alles außer jeder dritten und der letzten. | Reine CSS-Lösung ohne JS-Interop; Ausdünnung erhält die Jahresabdeckung (Jan bleibt sichtbar, Dez als `:last-child` immer); identische Indexfilterung in `.bar-row.pos`/`.bar-row.neg`/`.labels-row` hält Balken und Labels ausgerichtet. Ohne Opt-in (andere Karten außer Home-KPIs) ändert sich nichts am Punktebestand. |
| `HomeKpiGrid`-Diagramme | Alle drei `AggregateBarChartViewModel`-Instanzen in `HomeKpiGrid.razor` (Konten, Sparpläne, Wertpapier-Dividenden) erhalten `ThinBarsOnNarrow = true`. Die Regression wird **beabsichtigt sichtbar geändert**: KPI-Balken werden auf schmalen Kacheln ausgedünnt statt horizontal zu scrollen; der E2E-Regressionstest assertiert Grid-Rendering plus `scrollWidth <= clientWidth` je KPI-Chart. | Der globale Wegfall von `.bars-scroll`/Mindestbreite trifft die KPI-Kacheln zwangsläufig: Das Dividenden-Chart lädt unbegrenzt (`take: null` → alle Quartale, bisher Scroll-Strecke), ohne Mitigation würden viele Punkte auf Kachelbreite gequetscht. Ausdünnen ist die sichtbar bessere Alternative zum bisherigen Scrollen auf der Startseite — bewusste, dokumentierte Verhaltensänderung (Seiteneffekte + E2E-Assertion). |
| Summen-Panels Platzierung | `.chart-totals` liegt **unterhalb** des Diagramm-Panels (außerhalb `.chart-panel`, innerhalb `.aggregate-chart-wrapper`); jeder `.chart-total` wird zur eigenen Karte (Rahmen, `--panel-bg`, Radius, Icon + gestapelte Titel/Wert/Zusatztext-Spalte). | Entwurf: „eigenständige Panels unter dem Diagramm" — nicht verschachtelt im Diagramm-Panel. Die Card-Optik gilt generisch für alle `Totals` (aktuell nur die Bankkarte produziert Totals). |
| Zeilenaufbau Stammdatenpanel | Fünf `CardRow`s: `[Kontobezeichnung + Kontotyp]`, `[IBAN]`, `[Bankkontakt]`, `[Sparplanausführung]`, `[Wertpapierabwicklung + Sammelkonto]` (7 Felder). | Entwurfsgetreu: Name/Typ zweispaltig, IBAN/Bankkontakt/Sparplanausführung je eigene breite Feld-Box, Flags als Checkbox-Paar. `CardField.InfoText` des Kontakts erscheint in der Zelle unter dem Wert (bestehender `.card-cell-info`-Mechanismus). |
| `ChartTotalItem.IconSymbol`-Befüllung | Neue VM-Property `TotalIconSymbols` (`IReadOnlyList<string?>`, Default leer) — Bankkonto setzt `["download", "upload"]` (Einnahmen = eingehend, Ausgaben = ausgehend); `LoadMultiSeriesAsync` und `LoadSingleSeriesFromSplitAsync` nutzen sie gleichermaßen. | Generischer Vertrag statt hartkodierter Icons; andere Verbraucher bleiben ohne Icons unverändert. |
| Veralteter resx-Key | `Card_InfoBox_KeyFigures_Title` wird aus allen drei `Pages*.resx` entfernt (einzige Referenz entfällt); `Card_Caption_Account_Balance` bleibt bestehen (nur Referenz im VM entfällt). | Bereinigung laut Anforderung, aber keine überstürzte Löschung eines ggf. später wiederverwendeten Feld-Keys. |

## Programmabläufe

### Anzeige der Bankkonto-Detailkarte

1. `CardPage` initialisiert `BankAccountCardViewModel`; `LoadAsync(id)` lädt `AccountDto`, `LinkedIbans`, Kontierungsregeln und `AggregateSplitSeriesDto` (Fehler → `split = null`).
2. `BuildInfoBoxes(account, split)` baut die `KeyValueInfoBox` **ohne** `TitleResourceKey` (leer → kein `<h5>`-Titel) mit Saldo als `MainValue`, Vormonats-Delta als `InfoText` und den zwei `InfoBoxEntry`-Monatssummen; danach die `SymbolInfoBox` (Bestandskonto) unverändert.
3. `BuildCardRecordsAsync(account)` lädt den Bankkontakt via `Contacts_GetAsync`, wertet jetzt `Name` **und** `Description` aus, und baut sieben `CardField`s in fünf `CardRow`s (ohne `balanceField`).
4. `CardPage` rendert `GenericCardPage` (Zeilenlayout), `CardInfoBoxes` (Seitenspalte) und `AggregateBarChart` mit `ChartViewModel`.
5. `GenericCardPage` rendert je Feldzelle Label (nur Text), `.card-field-wrap` mit `svg.card-field-icon` + Editor/Wert und ggf. `.card-cell-info` (`InfoText`).

Beteiligte Klassen/Komponenten: `BankAccountCardViewModel`, `CardPage.razor`, `GenericCardPage.razor`, `CardInfoBoxes.razor`, `AggregateBarChart.razor`

### Laden des Jahres-Kontobewegungsdiagramms

1. `AggregateBarChart.OnParametersSetAsync` ruft `ViewModel.LoadAsync("Month")` (Intervall-Selektor bleibt verborgen).
2. `LoadAsync` fordert `api/accounts/{id}/aggregates/split?period=Month&take=36` an; bei `DataKind == SingleSeriesFromSplit` → `LoadSingleSeriesFromSplitAsync`.
3. `LoadSingleSeriesFromSplitAsync` deserialisiert `AggregateSplitSeriesDto`; Referenzdatum = `UtcNowProvider()` (Default `DateTime.UtcNow`), Referenzjahr = `now.Year`, bei `now.Month == 1` = Vorjahr; zwölf `TimeSeriesPoint`s werden erzeugt: `Amount = Income + Expense` des jeweiligen Monats (0 ohne Punkt), `Amounts = null`, `ShortLabel` = abgekürzter Monatsname (Januar mit Jahressuffix ` yy`), `LongText` = Tooltip „datum: Einnahmen x · Ausgaben y".
4. `Legend` bleibt `null`; `Totals` = zwei `ChartTotalItem`s: Titel aus `TotalTitleResourceKeys` mit `{0}` = Referenzjahr, `Value` = Fenstersumme, `ValueTone` Positive/Negative, `IconSymbol` aus `TotalIconSymbols`, `InfoText` = Vorjahresvergleich oder `null` (bei fehlenden Vorjahrespunkten oder Vorjahressumme `0` der jeweiligen Seite).
5. `AggregateBarChart` rendert im Panel-Modus Header (Icon + Titel), zwölf Balken (positiv grün, negativ rot, optionaler Farbverlauf) — keine Legende — und darunter die zwei Summen-Panels.

Beteiligte Klassen/Komponenten: `AggregateBarChartViewModel`, `AggregateBarChart.razor`, `PostingsController` (unverändert), `IPostingTimeSeriesService` (unverändert)

### Verhalten bei schmalem Viewport

1. `.chart` erhält bei `ThinBarsOnNarrow` `container-type: inline-size`; die Breite des Diagramm-Panels bestimmt die sichtbare Monatszahl — ohne horizontalen Scrollbalken (`.bars-scroll` und `min-width` entfallen).
2. Unter 30 rem Containerbreite blenden `@container`-Regeln jede zweite `.bar-cell`-Position (außer `:last-child`) und die korrespondierenden `.lbl`-Zellen aus → sieben Monate sichtbar.
3. Unter 18 rem bleiben jede dritte Position plus die letzte → vier Monate sichtbar.
4. Desktop: alle zwölf Monate.

Beteiligte Klassen/Komponenten: `AggregateBarChart.razor`, `app.AggregateBarChart.css`

### Kontakt-`InfoText` bei Pending-Änderungen

1. `ValidateFieldValue` reagiert zusätzlich auf `Card_Caption_Account_Contact`: Ändert der Anwender den ausgewählten Bankkontakt, wird `field.InfoText` auf `null` gesetzt — die Beschreibung des ursprünglich geladenen Kontakts darf nicht unter einem neu gewählten Namen stehen bleiben.
2. Nach Speichern/Neuladen baut `BuildCardRecordsAsync` den `InfoText` aus der `Description` des (neuen) Kontakts wieder auf.

Beteiligte Klassen/Komponenten: `BankAccountCardViewModel`, `GenericCardPage.razor`

## Neue Klassen

Keine neuen Klassen. Einziges neues Vertragsmitglied: `ChartDataKind.SingleSeriesFromSplit` (Enum-Erweiterung).

## Änderungen an bestehenden Klassen

### `ChartDataKind` (Enum, `FinanceManager.Web/ViewModels/Common/ChartContract.cs`)

- **Neues Mitglied:** `SingleSeriesFromSplit` — deserialisiert eine `AggregateSplitSeriesDto`-Response, füllt das Kalenderjahr-Fenster (Januar→Vorjahr) auf zwölf Monatspunkte auf, rendert Einzel-Nettobalken (`Amount`, keine `Amounts`) plus `Totals` ohne Legende.

### `AggregateBarChartViewModel` (ViewModel, `FinanceManager.Web/ViewModels/Common/AggregateBarChartViewModel.cs`)

- **Neue Eigenschaft:** `TitleIcon` (`string?`, Default `null`) — Sprite-Symbol-Id im Panel-Header.
- **Neue Eigenschaft:** `RenderAsPanel` (`bool`, Default `false`) — Komponente umschließt den Inhalt mit `.chart-panel` inkl. Titelzeile (Icon + Titel).
- **Neue Eigenschaft:** `ThinBarsOnNarrow` (`bool`, Default `false`) — aktiviert die Container-Query-Monatsausdünnung (Wrapper-Klasse `thin-bars`).
- **Neue Eigenschaft:** `TotalIconSymbols` (`IReadOnlyList<string?>`, Default leer) — Icon-Ids je `Totals`-Index.
- **Neue Eigenschaft:** `UtcNowProvider` (`Func<DateTime>`, Default `() => DateTime.UtcNow`) — Zeit-Seam; wird nur von `LoadSingleSeriesFromSplitAsync` zur Referenzjahr-Bestimmung gelesen (deterministischer Unit-/bUnit-Nachweis des Januar→Vorjahr-Zweigs; produktiv bleibt der Default).
- **Neue Methode:** `LoadSingleSeriesFromSplitAsync(HttpResponseMessage)` — Mapping Split-DTO → 12-Monats-Jahresfenster + Totals (siehe Programmablauf; Referenzdatum via `UtcNowProvider()`).
- **Geänderte Methode:** `LoadAsync(string)` — zusätzlicher Zweig `DataKind == ChartDataKind.SingleSeriesFromSplit` → `LoadSingleSeriesFromSplitAsync`.
- **Geänderte Methode:** `LoadMultiSeriesAsync(HttpResponseMessage)` — `ChartTotalItem.IconSymbol` wird aus `TotalIconSymbols` befüllt (statt hart `null`); übrige Logik unverändert.
- **Geänderte Methode:** `FormatYearTitle` — erhält das anzuzeigende Jahr als Parameter (Referenzjahr statt `dto.Year` im neuen Modus; `MultiSeries` reicht weiter `dto.Year`).

### `BankAccountCardViewModel` (ViewModel, `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs`)

- **Geänderte Eigenschaft:** `ChartViewModel` — `DataKind = ChartDataKind.SingleSeriesFromSplit`, `RenderAsPanel = true`, `TitleIcon = "chart"`, `ThinBarsOnNarrow = true`, `TotalIconSymbols = ["download", "upload"]`, `PositiveColor`/`NegativeColor` auf Grün/Rot (`#34d399`/`#f87171`, deckungsgleich mit `--success`/`--danger`); `take: 36` und `HideIntervalSelector = true` bleiben.
- **Geänderte Methode:** `BuildInfoBoxes` — `keyFigures.TitleResourceKey = string.Empty` (titellos).
- **Geänderte Methode:** `BuildCardRecordsAsync` — `ContactDto.Description` wird als `infoText` des `contactField` gelesen (nur `Name` und `Description` auswerten); `balanceField` entfällt; `fields` = 7 Einträge; `rows` neu: `[nameField, typeField]`, `[ibanField]`, `[contactField]`, `[expectationField]`, `[securityField, collectionField]`.
- **Geänderte Methode:** `ValidateFieldValue` — bei Änderung des Feldes `Card_Caption_Account_Contact` wird `field.InfoText` auf `null` gesetzt.

### `GenericCardPage` (Komponente, `FinanceManager.Web/Components/Pages/GenericCardPage.razor`)

- **Geändertes Markup (Rows-Layout, Z. 42–55):** `.card-cell-label` rendert nur noch den Label-`<span>`; `.card-cell-value` umschließt `RenderEditableField(f)` mit `.card-field-wrap` (immer), in dem bei gesetztem `f.Icon` ein `svg.card-field-icon` (`icons/sprite.svg#…`, relativ — kein root-absolutes Literal, Guard-Test `RazorRootAbsolutePathTests`) vor dem `div.card-field-control` steht.
- **Styling:** `.card-field-wrap`/`.card-field-control` als neuer Regelblock in `app.css` (Flex-Box, `--bg-alt`-Hintergrund, Rahmen, `flex:1` des Kontrollelements; Descendant-Reset `.card-field-wrap .card-input`/`.card-field-wrap select` auf transparenten Rahmen, Fokus-Ring am Wrapper via `:focus-within`) — Begründung siehe Designentscheidung.
- Flat-Layout (`Rows == null`) und `Hint`-Zeilen bleiben unverändert.

### `CardInfoBoxes` (Komponente, `FinanceManager.Web/Components/Shared/CardInfoBoxes.razor`)

- **Geändertes Markup:** `<h5 class="card-infobox-title">` nur bei nicht-leerem `box.TitleResourceKey` (Leer-Guard); `.card-infobox-main` `font-size:1.25rem` → `1.6rem`; `.card-infobox-entries` erhält dunklen Block (`background:var(--bg-alt)`, `border-radius:6px`, `padding:.5rem .6rem`); `.card-infobox-symbol` erhält `margin:0 auto` (zentriert bei `width:fit-content`, Menü-/Badge-Ankerung unverändert).

### `AggregateBarChart` (Komponente, `FinanceManager.Web/Components/Shared/AggregateBarChart.razor`)

- **Geändertes Markup:** Wrapper-Klassen erweitert um `panel` (`ViewModel.RenderAsPanel`) und `thin-bars` (`ViewModel.ThinBarsOnNarrow`); im Panel-Modus umschließt `<div class="chart-panel">` den Inhalt und ein `.chart-panel-header` rendert `svg`-Icon (`icons/sprite.svg#{TitleIcon}`) + `<h4 class="chart-title">` (größer); Titel bleibt im Nicht-Panel-Modus wie bisher.
- **Geändertes Markup:** `.bars-scroll`-Div und `min-width` an `.bars-track` entfallen (`.bars-track` direkt unter `.chart`); `GetBarTrackMinWidth` wird entfernt.
- **Geändertes Markup:** `.chart-total` rendert Icon + `<div class="total-body">` mit gestapelten `.total-title`/`.total-value`/`.total-info` (Panel-Optik per CSS); `.chart-totals` liegt unterhalb `.chart-panel`.
- Unverändert: `ShouldShowLabel`, `FormatLabel`, `BuildTooltip`, `BuildAria(Series)`, `SeriesColorStyle`, Skeleton/`nodata`-Zustände.

### `CardInfoBox` (Basisklasse, `FinanceManager.Web/ViewModels/Common/CardInfoBox.cs`)

- **Geänderte Dokumentation:** `TitleResourceKey` — leerer Wert = kein Titel-Rendering (XML-Doku präzisieren).

### `CardField` (Datenmodellklasse, `FinanceManager.Web/ViewModels/Common/ListRendering.cs`)

- **Geänderte Dokumentation:** `Icon` — Sprite-Symbol wird innerhalb der Eingabefeld-Box (Leading-Icon) statt neben dem Label gerendert.

### `HomeKpiGrid` (Komponente, `FinanceManager.Web/Components/Shared/HomeKpiGrid.razor`)

- **Geänderte VM-Erzeugung:** die drei `AggregateBarChartViewModel`-Instanzen erhalten `ThinBarsOnNarrow = true`, damit KPI-Diagramme mit vielen Punkten (z. B. Dividenden ohne `take`) auf schmalen Kacheln ausdünnen statt zu quetschen — beabsichtigte sichtbare Änderung der Startseite (E2E-Assertion `scrollWidth <= clientWidth` im erweiterten Regressionstest).

### `CardPage` (Komponente, `FinanceManager.Web/Components/Pages/CardPage.razor`)

- Keine Änderung erforderlich: Das Diagramm-Panel wird von `AggregateBarChart` selbst gerendert (`RenderAsPanel`); der bestehende Margin-Container (Z. 79–84) bleibt.

## Datenbankmigrationen

Keine.

## Validierungsregeln

Keine — die Korrektur ändert keine Eingaben; bestehende Pflichtfeld- und Wertprüfungen bleiben unverändert.

## Konfigurationsänderungen

Keine.

## Seiteneffekte und Risiken

- **Home-KPI-Diagramme:** Der globale Wegfall von `.bars-scroll`/Mindestbreite betrifft auch die drei `HomeKpiGrid`-Diagramme — das Dividenden-Chart lädt ohne `take`-Begrenzung und würde ohne Mitigation gequetscht statt gescrollt. Mitigation im Plan: `ThinBarsOnNarrow = true` auf den drei VMs (generisches Opt-in, keine Entitätssonderlogik). **Bewusste sichtbare Änderung der Startseite:** Balkenausdünnung ersetzt den bisherigen Scrollbalken — der Regressionstest `OtherCards_And_HomePage_UnaffectedByCardRedesign` wird entsprechend erweitert (s. Tests), nicht unverändert belassen. Titel/Panel bleiben aus (`RenderAsPanel = false` Default).
- **MultiSeries-Verbraucher:** `LoadMultiSeriesAsync` erhält Icon-Befüllung aus `TotalIconSymbols` (Default leer → unverändertes Verhalten); das `.chart-total`-Restyling (Panel-Optik mit `.total-body`-Wrapper) würde auch künftige MultiSeries-Totals betreffen — rein optisch und generisch gewollt. Kompatibilitätsprüfung: `AggregateBarChart_MultiSeries_RendersLegendAndTotals` assertiert `.chart-totals .chart-total` und `.total-value` — der neue `.total-body`-Wrapper muss diese Selektoren erhalten (Verifikation im Lauf, ggf. Testanpassung).
- **Übrige Karten:** Das `.card-field-wrap`-Icon-Layout wirkt nur im Rows-Layout; aktuell baut ausschließlich `BankAccountCardViewModel` `CardRow`s und `Icon`-Felder — keine sichtbare Änderung für andere Karten. Flat-Layout bleibt vollständig unverändert (kein Icon-Rendering, wie bisher).
- **`ChartDataKind`-Erweiterung:** `EnumCoverageTests.ChartDataKind_Values` muss das neue Mitglied assertieren, sonst bricht der Test (Projektregel).
- **resx-Bereinigung:** Entfernen von `Card_InfoBox_KeyFigures_Title` erst nach Entfernen der einzigen Referenz in `BankAccountCardViewModel`.
- **Leerzustand ohne Buchungen:** Mit dem Jahresfenster rendert die Bankkarte immer zwölf Punkte — der `nodata`-Chart erscheint nur noch bei Ladefehler/`null`-Response; der bestehende E2E-Leerzustands-Test muss entsprechend auf „zwölf Null-Balken" umgestellt werden.
- **`take: 36`-Reichweite:** Die Vorjahres-Vergleichssumme der Totals benötigt bis zu 24 zurückliegende Monate mit Buchungen — im `take`-Fenster enthalten; ältere Daten bleiben ohne Vergleich (`InfoText = null`), akzeptabler definierter Zustand.

## Umsetzungsreihenfolge

1. **`ChartDataKind.SingleSeriesFromSplit` + `EnumCoverageTests`**
   - Voraussetzungen: keine.
   - Beschreibung: Enum-Mitglied in `ChartContract.cs` ergänzen (XML-Doku: Split-Response → Einzel-Nettobalken + Totals, Jahresfenster); `EnumCoverageTests.ChartDataKind_Values` um das Mitglied erweitern.

2. **`AggregateBarChartViewModel`: neue Properties + `LoadSingleSeriesFromSplitAsync`**
   - Voraussetzungen: Schritt 1; bestehende DTOs `AggregateSplitSeriesDto`/`AggregateSplitPointDto`; bestehende `Localizer`-/`ResolveTitle`-/`FormatYearTitle`-Helfer.
   - Beschreibung: Properties `TitleIcon`, `RenderAsPanel`, `ThinBarsOnNarrow`, `TotalIconSymbols`, `UtcNowProvider` (Zeit-Seam, Default `() => DateTime.UtcNow`) und ggf. `TotalInfoResourceKey` (Default `Chart_Total_Info_VsPriorYear`) ergänzen; `LoadAsync`-Zweig; `LoadSingleSeriesFromSplitAsync` (Referenzdatum via `UtcNowProvider()`, Referenzjahr-Regel inkl. Januar→Vorjahr, Auffüllung auf 12 Punkte, `ShortLabel`/`LongText`, Totals aus Fenstersummen mit Icon/Tone, `InfoText`-Vorjahresvergleich inkl. Null-Regel bei fehlender Vorjahreszeile oder Vorjahressumme `0`); `LoadMultiSeriesAsync` befüllt `IconSymbol` aus `TotalIconSymbols`.

3. **resx: `Chart_Total_Info_VsPriorYear` neu**
   - Voraussetzungen: keine.
   - Beschreibung: In `Pages.resx`, `Pages.de.resx`, `Pages.en.resx` den Format-Key `Chart_Total_Info_VsPriorYear` („{0} gg. Vorjahr" / „{0} vs. previous year") ergänzen. (Der veraltete Key `Card_InfoBox_KeyFigures_Title` wird erst in Schritt 4 gelöscht — nach Entfernen seiner einzigen Referenz.)

4. **`BankAccountCardViewModel`: ChartViewModel, InfoBoxes, Zeilenmodell, ValidateFieldValue + resx-Bereinigung**
   - Voraussetzungen: Schritte 1–3.
   - Beschreibung: `ChartViewModel` auf `SingleSeriesFromSplit` + Panel/Thinning/Icon/Farben/TotalIconSymbols umstellen; `BuildInfoBoxes` ohne Titel (entfernt die einzige Referenz auf `Card_InfoBox_KeyFigures_Title`); `BuildCardRecordsAsync` mit `Description`-`InfoText`, ohne `balanceField`, neue 5-Zeilen-Struktur; `ValidateFieldValue` räumt Kontakt-`InfoText` bei Wechsel; anschließend `Card_InfoBox_KeyFigures_Title` aus allen drei `Pages*.resx` löschen.

5. **`GenericCardPage.razor`: Icon in die Feld-Box**
   - Voraussetzungen: keine (unabhängig von VM-Änderungen).
   - Beschreibung: `.card-cell-label` ohne Icon; `.card-cell-value` mit `.card-field-wrap` (Icon-svg + `.card-field-control` um `RenderEditableField`).

6. **CSS: `.card-field-wrap` in `app.css`; Panel/Totals/Scroll-Wechsel/Container-Queries in `app.AggregateBarChart.css`; Farbverlauf in `theme.Dark.AggregateBarChart.css`**
   - Voraussetzungen: Schritt 5 für `.card-field-wrap`-Selektoren; Schritt 7-Markup für Chart-Klassen (parallel entwickelbar).
   - Beschreibung: `.card-field-wrap`/`.card-field-control` + Descendant-Reset der enthaltenen `input`/`select`/Checkbox (Rahmen/Hintergrund entfernen, Fokus via `:focus-within` am Wrapper); `.chart-panel`/`.chart-panel-header`/größerer `.chart-title`; `.chart-totals .chart-total` als Karten (Icon + gestapelte `.total-body`-Spalte); `.bars-scroll`-Regeln und `min-width` entfernen; `.thin-bars`-Container-Queries; subtiler `linear-gradient` auf `.bar-pos`/`.bar-neg` (erlaubt, nicht verpflichtend).

7. **`CardInfoBoxes.razor` + `AggregateBarChart.razor`: Renderer-Anpassungen**
   - Voraussetzungen: Schritt 2 (VM-Properties) für Panel/Thinning-Flags.
   - Beschreibung: Titel-Guard, größerer `MainValue`, dunkler `Entries`-Block, zentriertes Symbol; Chart-Panel-Header mit `TitleIcon`, `.chart-total`-Panel-Markup, Entfernung `.bars-scroll`/`GetBarTrackMinWidth`, `thin-bars`-Klasse.

8. **`HomeKpiGrid.razor`: `ThinBarsOnNarrow = true` auf den drei Chart-VMs**
   - Voraussetzungen: Schritte 2, 6, 7.
   - Beschreibung: Opt-in-Flag bei den drei KPI-Chart-ViewModels setzen.

9. **Unit-/Komponententests anpassen und ergänzen**
   - Voraussetzungen: Schritte 1–8.
   - Beschreibung: siehe Abschnitt „Tests".

10. **E2E-Tests anpassen und ergänzen**
    - Voraussetzungen: Schritte 1–8.
    - Beschreibung: siehe Abschnitt „E2E-Tests"; Sichtprüfung der Abnahme-Screenshots (`CaptureAsync`-Artefakte) im Anschluss.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `AggregateBarChart_SingleSeriesFromSplit_RendersTwelveMonthYearWindow` | `AggregateBarChartTests` | Fake-Split-Response → zwölf `.bar-cell`s Jan–Dez, fehlende Monate als Null-Balken, keine `.chart-legend`, `ShortLabel` Monatsnamen (Januar mit Jahressuffix) |
| `AggregateBarChart_SingleSeriesFromSplit_JanuaryShowsPreviousYear` | `AggregateBarChartTests` | `UtcNowProvider = () => new DateTime(2026,1,15,…,Utc)` + Split-Response mit Vorjahrespunkten → zwölf Balken des **Vorjahres** (PeriodStart.Year 2025), Summen-Titel tragen das Vorjahr; verbindlicher automatisierter Nachweis des Januar→Vorjahr-Zweigs über die Zeit-Seam |
| `AggregateBarChart_SingleSeriesFromSplit_TotalsHaveIconsAndInfoText` | `AggregateBarChartTests` | `Totals` = Fenster-Summen mit `ValueTone`-Klassen, `TotalIconSymbols`-Icons, `InfoText`-Vorjahresvergleich (`null`, wenn keine Vorjahrespunkte) |
| `AggregateBarChart_SingleSeriesFromSplit_ZeroPriorYearSum_HidesInfoText` | `AggregateBarChartTests` | Split-Response mit Vorjahrespunkten, deren seitenbezogene Summe `0` ist → `.total-info` fehlt am betreffenden `.chart-total` (Spiegel von `KeyValueInfoBox_ZeroPreviousMonth_HidesPercent`; kein Prozentwert auf Basis 0) |
| `AggregateBarChart_PanelMode_RendersHeaderWithIcon` | `AggregateBarChartTests` | `RenderAsPanel` + `TitleIcon` → `.chart-panel` + `.chart-panel-header` mit `icons/sprite.svg#chart`-`use` |
| `Chart_RendersWithoutScrollContainer` | `AggregateBarChartTests_MobileScroll` (umbenannt/ersetzt `Chart_RendersScrollableBarTrack_WhenManyBarsExist`) | Kein `.bars-scroll`, `.bars-track` ohne `min-width`-Style; `thin-bars`-Klasse bei `ThinBarsOnNarrow` |
| `CardInfoBoxes_OmitsTitle_WhenTitleResourceKeyEmpty` | `CardInfoBoxesTests` | `KeyValueInfoBox` mit leerem `TitleResourceKey` → kein `h5.card-infobox-title`, Rest unverändert |
| `Load_OmitsBalanceField_AndBuildsFiveRows` | `AccountDetailViewModelTests` | Kein Feld `Card_Caption_Account_Balance` in `CardRecord.Fields`; 7 Felder in 5 Rows; Feldreihenfolge Name/Typ, IBAN, Kontakt, Sparplan, Flags |
| `Load_SetsContactInfoText_FromDescription` | `AccountDetailViewModelTests` | `Contacts_GetAsync` mit `Description` → `contactField.InfoText == Description`; ohne `Description` → `null` |
| `Load_ContactInfoText_ClearedOnPendingChange` | `AccountDetailViewModelTests` | `ValidateFieldValue` auf Kontaktfeld mit neuem Wert → `InfoText == null` |
| `ChartViewModel_UsesSingleSeriesFromSplitWithPanel` | `AccountDetailViewModelTests` | `vm.ChartViewModel.DataKind == SingleSeriesFromSplit`, `RenderAsPanel`, `ThinBarsOnNarrow`, `TitleIcon`, Grün/Rot-Farben, `TotalIconSymbols` |
| `KeyValueInfoBox_HasEmptyTitle` | `AccountDetailViewModelTests` | `keyFigures.TitleResourceKey` leer |
| `GenericCardPage_RendersIcon_InsideFieldWrap_NotInLabel` | `GenericCardPageRowsTests` (ersetzt `GenericCardPage_RendersRows_WithIconsAndInfoText` bzw. ergänzt) | `svg.card-field-icon` in `.card-field-wrap` vor dem Editor; `.card-cell-label` enthält kein `svg` |
| `ChartDataKind_Values` (erweitert) | `EnumCoverageTests` | Mitgliedsliste enthält `SingleSeriesFromSplit` |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `GenericCardPageRowsTests.GenericCardPage_RendersRows_WithIconsAndInfoText` | Icon wandert aus `.card-cell-label` in `.card-field-wrap` — Selektoren/Assertions anpassen |
| `AggregateBarChartTests_MobileScroll.Chart_RendersScrollableBarTrack_WhenManyBarsExist` | Scroll-Mechanismus entfällt — Test wird zum No-Scroll-/Thinning-Test umgebaut |
| `AggregateBarChartTests.AggregateBarChart_MultiSeries_RendersLegendAndTotals` | Neues `.total-body`-Wrapper-Markup im `.chart-total` — die Selektoren `.chart-totals .chart-total`/`.total-value` müssen weiterhin auflösen; Verifikation im Lauf, ggf. Assertion an Wrapper-Struktur anpassen |
| `AccountDetailViewModelTests.Load_ShouldBuildRowsAndInfoBoxes` | Assertions bleiben grundsätzlich gültig (1–2 Felder/Zeile, Icons vorhanden); zusätzliche Absicherung der neuen Zeilenstruktur/kein Balance-Feld |
| `AccountCardUxPlaywrightTests.AccountCard_ShowsEnrichedLayout` | 7 statt 8 Zellen; Icon-Position; keine `.chart-legend`; Totals als Panels; Panel-Header; mobile Assertion ohne Scrollbalken mit gedünnten Monaten; neue BoundingBox-/Containment-Assertions (s. E2E-Tabelle) |
| `AccountCardUxPlaywrightTests.AccountCard_New_NoInfoBoxes_SavesType` | 7 Zellen; `Nth`-Indizes (Typ `Nth(2)`→`Nth(1)`, Kontakt `Nth(4)`→`Nth(3)`) |
| `AccountCardUxPlaywrightTests.AccountCard_TypeChangeToCreditCard_ConfirmsAndPersists`, `..._Cancel_SkipsSave`, `..._TypeChangeToSavings_NoConfirmation` | Typ-Select `Nth(2)` → `Nth(1)` |
| `AccountCardUxPlaywrightTests.AccountCard_NoPostings_ShowsDefinedEmptyStates` | Jahresfenster rendert zwölf Null-Balken statt `.nodata`; `.bar`-Anzahl ≠ 0 — Assertion auf Höhe-0-Balken/Labels umstellen |
| `AccountCardUxPlaywrightTests.OtherCards_And_HomePage_UnaffectedByCardRedesign` | Home-Block erweitern: KPI-Grid rendert **und** je KPI-Chart `scrollWidth <= clientWidth` (kein Overflow) — deckt die beabsichtigte `ThinBarsOnNarrow`-Änderung ab (Balken dürfen ausgedünnt sein, Überlauf ist verboten); „unverändert" bezieht sich auf Struktur/Daten, nicht auf die Balkenanzahl |
| `LinkedActionsEffectiveValuePlaywrightTests` | Label-Suche via `.card-cell-label` — Label-Text bleibt unverändert, Icon-Umzug voraussichtlich ohne Wirkung; im Lauf verifizieren |
| `CollectionAccountPlaywrightTests` (create flow) | Kontakt `Nth(4)`→`Nth(3)`, Sammelkonto-Checkbox `Nth(7)`→`Nth(6)` |

### E2E-Tests (primärer Funktionsnachweis)

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | Bankkarte zeigt designkonformes Gesamtbild: Icon in der Feld-Box, Kontakt-Zusatztext, titellose Kennzahl-Box mit großem Saldo + dunklem Eintragsblock, zentriertes Symbol, Diagramm-Panel mit Titel-Icon, 12 Monatsbalken grün/rot, zwei Summen-Panels mit Icon/Wert/Zusatztext — inkl. **geometrischer Containment-Assertions** (BoundingBox, Muster wie `dialogBox`/`gridBox` im selben Test bzw. `AccountPostingRulesPlaywrightTests` Z. 190–191): `.bars-track` liegt vollständig in `.chart-panel`, jede `.chart-total`-Karte liegt innerhalb `.aggregate-chart-wrapper`, jede `.card-field-wrap` liegt innerhalb ihrer `td.card-row-cell` | `AccountCardUxPlaywrightTests.AccountCard_ShowsEnrichedLayout` (angepasst) | Anforderungen 1–7, 9, 11, 12 (+Breitenanforderung aus AK 2) | Rendertes Layout, Farben, Panel-Struktur und Containment sind nur im Browser verifizierbar |
| Pflicht | Mobile Ansicht (≈480 px): kein horizontaler Scrollbalken am Diagramm; Monatsbalken gedünnt (sichtbare `.bar-cell` < 12); geometrische Assertion `scrollWidth <= clientWidth` des `.bars-track` **plus dieselben BoundingBox-Containment-Assertions** (`.bars-track` in `.chart-panel`, `.chart-total`-Karten im Wrapper, `.card-field-wrap` in `td.card-row-cell`) bei schmalem Viewport | `AccountCardUxPlaywrightTests.AccountCard_ShowsEnrichedLayout` (Mobile-Block, angepasst) | Anforderung 10 | Container-Queries/Overflow/Containment nur im echten Layout messbar |
| Pflicht | Netto-negative Monate erzeugen rote Balken, positive grüne | `AccountCardUxPlaywrightTests.AccountCard_ShowsEnrichedLayout` (Seed erweitert: ein Monat mit Netto < 0) | Anforderung 9 | Vorzeichenfärbung nur im Browser prüfbar |
| Pflicht | Leerzustand: Konto ohne Buchungen zeigt zwölf Null-Balken + definierte Kennzahl-Leerzustände, kein `.nodata` bei erfolgreicher Response | `AccountCardUxPlaywrightTests.AccountCard_NoPostings_ShowsDefinedEmptyStates` (angepasst) | Scope „Umgang mit fehlenden Objekten" | Sichtbarer Leerzustand |
| — | Januar-Fenster: bei Datum im Januar zeigt das Diagramm Vorjahres-Monate und Summen-Titel das Vorjahr | **Kein E2E** — verbindlicher automatisierter Nachweis per bUnit `AggregateBarChart_SingleSeriesFromSplit_JanuaryShowsPreviousYear` über `UtcNowProvider` | Anforderung 8 | E2E technisch nicht möglich: Systemdatum der realen App-Instanz ist nicht steuerbar; die VM-Zeit-Seam macht den Zweig deterministisch bUnit-testbar — kein UI-Verhalten, das ein Browser-Beweis erforderte (gleiche Render-Pfade wie das normale Jahresfenster) |
| Pflicht | Regression: andere Karten (Kontakt) unverändert; Home-KPI-Grid rendert und jeder KPI-Chart ohne horizontalen Überlauf (`scrollWidth <= clientWidth`) — beabsichtigte Ausdünnung durch `ThinBarsOnNarrow` ist zulässig, kein `.bars-scroll` mehr vorhanden | `AccountCardUxPlaywrightTests.OtherCards_And_HomePage_UnaffectedByCardRedesign` (angepasst) | Scope-Ausschluss 4; Seiteneffekt Home (dokumentierte Änderung) | Generische Infrastruktur darf bestehende Ansichten nicht brechen; der geänderte Home-Ist-Zustand wird CI-erzwungen statt stillschweigend toleriert |

Welche bestehenden E2E-Tests müssen angepasst werden?

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `AccountCardUxPlaywrightTests.AccountCard_ShowsEnrichedLayout` | Feldzahl 8→7, Icon-Position, Legende entfällt, Totals-/Panel-Markup, Mobile-Scroll-Assertions, neue BoundingBox-Containment-Assertions (`.bars-track`⊆`.chart-panel`, `.chart-total`⊆`.aggregate-chart-wrapper`, `.card-field-wrap`⊆`td.card-row-cell`) |
| `AccountCardUxPlaywrightTests.OtherCards_And_HomePage_UnaffectedByCardRedesign` | Home-Block: neue Assertions KPI-Grid-Rendering + `scrollWidth <= clientWidth` je KPI-Chart (dokumentierte `ThinBarsOnNarrow`-Änderung) |
| `AccountCardUxPlaywrightTests.AccountCard_New_NoInfoBoxes_SavesType` | Zellzahl und `Nth`-Indizes |
| `AccountCardUxPlaywrightTests` (drei Typwechsel-Tests) | `Nth(2)` → `Nth(1)` für das Typ-Select |
| `AccountCardUxPlaywrightTests.AccountCard_NoPostings_ShowsDefinedEmptyStates` | `.nodata`-Assertion → zwölf Null-Balken |
| `CollectionAccountPlaywrightTests` (Konto anlegen) | `Nth`-Indizes Kontakt/Sammelkonto |

## Akzeptanzszenarien

|| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|||---|----------|----------|------------------|----------|-------------------|----------|
|| 1 | Designkonforme Bankkarte (Happy Path) | Nutzer öffnet `card/accounts/{id}` im Desktop-Browser | Bestehendes Konto mit Bankkontakt (inkl. `Description`) und Buchungen in mehreren Monaten des laufenden Jahres | `LoadAsync` → InfoBoxes + Zeilenmodell → Chart lädt Split-Daten → 12-Monats-Fenster | Stammdatenpanel mit sieben Feldern (Icon in der Feld-Box, kein Saldo-Feld, Kontakt-Zusatztext); titellose Kennzahl-Box (großer Saldo, dunkler Eintragsblock); zentriertes Symbol; Diagramm-Panel mit Icon-Titel und zwölf Jan–Dez-Balken (grün/rot); zwei Summen-Panels mit Icon, Wert und Vorjahres-Zusatztext; kein Scrollbalken | E2E `AccountCard_ShowsEnrichedLayout` + Sichtprüfung Abnahme-Screenshots |
|| 2 | Januar → Vorjahresfenster | Anzeige der Karte, Systemdatum im Januar | Konto mit Buchungen im Vorjahr | Lauf lädt Split-Daten; `UtcNowProvider()` liefert Januar-Datum → Referenzjahr = Vorjahr | Zwölf Vorjahres-Monate; Summen-Titel und Zusatztext beziehen sich auf das Vorjahr; laufendes Jahr nicht sichtbar | bUnit-Test `AggregateBarChart_SingleSeriesFromSplit_JanuaryShowsPreviousYear` (verbindlich über `UtcNowProvider` — das Systemdatum ist in keiner Testumgebung steuerbar, die Seam ist fester Planbestandteil) |
|| 3 | Mobile Ansicht ohne Scrollbalken | Anzeige der Karte bei ~480 px Viewport | Wie Szenario 1 | Container-Queries dünnen die Monate aus | Kein horizontaler Scrollbalken; weniger als zwölf Balkenzellen sichtbar (z. B. sieben), Dez als letzter Monat bleibt; Labels/Balken bleiben ausgerichtet | E2E Mobile-Block mit `scrollWidth`-Assertion |
|| 4 | Konto ohne Buchungen | Anzeige der Karte | Konto ohne Postings; Split-Response erfolgreich mit leeren `Points` | Jahresfenster wird mit Nullwerten gefüllt | Zwölf Null-Balken mit Monatslabels; Kennzahl-Box „–"-Einträge; Summen-Panels mit 0,00; kein `.nodata` | E2E `AccountCard_NoPostings_ShowsDefinedEmptyStates` |
|| 5 | Bankkontakt ohne Beschreibung | Anzeige der Karte | Bankkontakt ohne `Description` | `BuildCardRecordsAsync` findet keine Beschreibung | Kein Zusatztext unter dem Kontaktfeld | Unit-Test `Load_SetsContactInfoText_FromDescription` (Fall `null`) |
|| 6 | Kontaktwechsel ohne Speichern | Nutzer wählt anderen Bankkontakt im Lookup | Geladenes Konto mit `InfoText` | `ValidateFieldValue` am Kontaktfeld | Alter Beschreibungstext verschwindet sofort (kein falscher Zusatztext unter neuem Namen); nach Speichern/Reload neue Beschreibung | Unit-Test `Load_ContactInfoText_ClearedOnPendingChange` |
|| 7 | Startseite mit KPI-Diagrammen (Seiteneffekt) | Nutzer öffnet `/` | KPI-Kacheln mit Chart-Daten; schmale Kachelbreiten | `HomeKpiGrid` erzeugt die Chart-VMs mit `ThinBarsOnNarrow` | KPI-Diagramme rendern ohne horizontalen Überlauf; Balken dürfen auf schmalen Kacheln ausgedünnt sein (beabsichtigte sichtbare Änderung statt bisherigem Scrollen) | E2E `OtherCards_And_HomePage_UnaffectedByCardRedesign` (erweiterter Home-Block) |

## Offene Punkte

|| # | Offener Punkt | Empfohlener Vorschlag |
||---|---------------|----------------------|
|| 1 | Januar-Regel: Zeigt das Diagramm im Januar die zwölf Monate des Vorjahres (geplant), oder soll nur der Januar-Datenpunkt das Vorjahr adressieren? | Umsetzung gemäß Anforderung 8: Bei Kalenderdatum im Januar zeigt das Diagramm das komplette Vorjahr — ein laufendes Jahr mit elf Nullmonaten wäre für den Anwender wertlos. Bestätigung empfohlen. |
|| 2 | Sparplanausführung: Entwurf zeigt eine hervorgehobene Infozeile („3 aktive Sparpläne verknüpft / Monatlich: 750,00 €"), kein Enum-Eingabefeld. | Annahme (wie requirement.md): `SavingsPlanExpectation` bleibt als editierbares Feld in eigener Zeile; Entwurfsinhalte ohne Datenquelle entfallen. Bestätigung empfohlen. |
|| 3 | IBAN-Zusatzinfo: Entwurf zeigt BIC-Zeile + „SEPA Instant fähig"-Badge; `Account`/`AccountDto` haben kein BIC-Feld. | Annahme (wie requirement.md): entfällt komplett — kein `InfoText` am IBAN-Feld. Bestätigung empfohlen. |
