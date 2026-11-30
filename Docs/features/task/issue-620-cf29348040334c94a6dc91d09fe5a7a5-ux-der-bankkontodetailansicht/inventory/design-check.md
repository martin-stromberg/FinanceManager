# Abgleich Designvorlage ↔ Ist-Stand

Designquelle: `issue.md` Zeile 22 — `https://github.com/user-attachments/assets/d9512503-d57a-4a7e-aa80-4ff5c3892f20` (2560×3264 px, erneut geladen und geprüft). Verbindlich bleibt die Anforderungsliste in `requirement.md`; die Datei dokumentiert den Ist-Stand gegen Entwurf und Anforderung.

## Was der Entwurf zeigt (relevante Elemente)

- **Stammdatenpanel** „Kontodetails & Stammdaten": Feld-Symbole stehen **innerhalb** der dunkel hinterlegten Eingabefeld-Boxen (links am Feldrand), nicht vor dem Label. Zeilen: Kontobezeichnung + Kontotyp (zweispaltig), IBAN & BIC (eine breite Feld-Box mit Symbol, BIC-Zeile und „SEPA Instant fähig"-Badge), Bankkontakt (Feld-Box mit Symbol und zwei ergänzenden Textzeilen), „Verknüpfte Sparplanausführung" (hervorgehobene Infozeile), „Flags & Kontoeigenschaften" (zwei Checkbox-Boxen mit Untertext).
- **Kennzahl-Box** rechts oben: ohne Titelzeile „Kennzahlen" — nur die Caption „AKTUELLER SALDO" klein oben, darunter ein **deutlich größerer** Hauptwert, darunter der Delta-Text; die Schlüsselwertpaare sitzen in einem **schwarz/dunkel hinterlegten Block** am Boxende.
- **Symbol-Box**: Titel „Konto-Symbol" + Erläuterung; Symbolauswahl **mittig** in der Box.
- **Diagramm-Panel** darunter: Titel mit kleinem Balkendiagramm-Icon **innerhalb** des Panels („Monatliches Ergebnisdiagramm (Cashflow & Saldenentwicklung)"), Legende, zwölf Monatsbalken Jan–Dez, kein Scrollbalken.
- **Summen-Panels** unter dem Diagramm: je ein eigenes hervorgehobenes Panel mit Icon, Titel, großem Wert und Zusatztext (Entwurf zeigt drei Kacheln; verbindlich sind die zwei Werte „Jahressumme Einnahmen"/„Jahressumme Ausgaben").

## Abgleich je Anforderung

| # | Anforderung | Ist-Stand | Bewertung |
|---|-------------|-----------|-----------|
| 1 | `InfoText` am Feld „Bankkontakt" aus `Contact.Description` | `BuildCardRecordsAsync` lädt nur `c.Name` (`BankAccountCardViewModel.cs` Z. 331–344); `contactField` bekommt kein `infoText` (Z. 360) | **Offen** — `ContactDto.Description` existiert (Feld vorhanden) |
| 2 | Icon im/am Eingabefeld, volle Feldbreite | `f.Icon` steht in `.card-cell-label` **vor** dem Label (`GenericCardPage.razor` Z. 43–49); Feldzelle 50 %/100 % via `width` am `<td>` | **Offen** — Icon muss aus dem Label-Bereich in das Eingabefeld (`RenderEditableField`/`.card-cell-value`) |
| 3 | Stammdatenpanel nur Eingabefelder; Saldo-Feld entfällt | `balanceField` (`Card_Caption_Account_Balance`, nicht editierbar) ist Feld 4 in Zeile 2 neben `typeField` (Z. 359, 368, 374) | **Offen** — Saldo bleibt in der Kennzahl-Box; `resx`-Key `Card_Caption_Account_Balance` bleibt vorerst in allen drei resx vorhanden |
| 4 | Kennzahl-Box ohne Titel | `keyFigures.TitleResourceKey = "Card_InfoBox_KeyFigures_Title"` (Z. 217); `CardInfoBoxes.razor` rendert `<h5>` **immer** (Z. 14) | **Offen** — Renderer braucht Leer-Guard; resx-Key `Card_InfoBox_KeyFigures_Title` wird dann veraltet |
| 5 | Hauptwert größer | `font-size:1.25rem` in `CardInfoBoxes.razor` Z. 24 | **Offen** — nächste Schriftstufe erforderlich |
| 6 | Schlüsselwertpaare dunkel hinterlegt | `.card-infobox-entries` `<ul>` ohne Hintergrund (Z. 32–41) | **Offen** — CSS/Styling fehlt |
| 7 | Diagrammtitel mit Icon im eigenen Panel | Titel `<h4 class="chart-title">` außerhalb `.chart`, ohne Icon (`AggregateBarChart.razor` Z. 6–9); `CardPage.razor` bettet das Chart in `<div style="margin-top:1.25rem">` ohne Panel (Z. 79–84) | **Offen** — Panel-Header mit Diagrammsymbol fehlt |
| 8 | 12 Monate des laufenden Kalenderjahres, Zukunftsmonate = 0, Januar → Vorjahr | `ChartViewModel` lädt `aggregates/split?take=36` → die letzten 36 **vorhandenen** Monate; keine Jahresfenster-/Auffüll-Logik in VM oder Service | **Offen** — `AggregateBarChartViewModel` hat keinen Jahresfenster-Modus; `PostingTimeSeriesService.GetMonthlySplitAsync` liefert nur existierende Monate |
| 9 | Ein Balken je Monat (`SingleSeries`), grün/rot, Verlauf optional | Aktuell `DataKind = MultiSeries` → zwei gegenläufige Balken je Monat; Farben VM-Defaults `#2d6cdf`/`#c94` (blau/orange), kein Verlauf | **Offen** — Umstellung auf `SingleSeries` + Netto-Wert `Income+Expense`; `PositiveColor`/`NegativeColor` auf Grün/Rot setzbar |
| 10 | Kein horizontaler Scrollbalken; platzabhängiges Weglassen von Monaten | `.bars-scroll` `overflow-x:auto` + `GetBarTrackMinWidth` (min. 260 px bzw. 28 px/Punkt) erzwingt Scrollen (`AggregateBarChart.razor` Z. 62–64/192–196, CSS Z. 60–67); Test `AggregateBarChartTests_MobileScroll` sichert genau dieses Verhalten | **Offen** — bestehender Test `Chart_RendersScrollableBarTrack_WhenManyBarsExist` wird dann obsolet/anzupassen |
| 11 | Summen als Panels (Icon, Titel, Wert, Zusatztext) | `.chart-totals` rendert inline-flex-Zeile; `ChartTotalItem.IconSymbol`/`InfoText` existieren im Vertrag, werden in `LoadMultiSeriesAsync` aber mit `null` befüllt (Z. 281–283) | **Offen** — Markup/CSS unterstützt Icon+InfoText bereits; Panel-Styling und Befüllung fehlen |
| 12 | Symbol der Symbol-Box zentriert | `.card-infobox-symbol` mit `width:fit-content`, hängt links (Z. 46) | **Offen** — Zentrierung im Panel fehlt |

## Bewusste Abweichungen vom Entwurf (bereits abgesichert — bleiben so)

- Diagrammtyp `MultiSeries` (gegenläufige Einnahmen/Ausgaben-Balken wie im Entwurf) bleibt im Vertrag, wird aber auf der Kontokarte **nicht** genutzt (Scope-Ausschluss).
- Entwurfsinhalte ohne Datenquelle werden nicht eingeführt: BIC/BLZ, Filiale/Ansprechpartner, „SEPA Instant fähig"-Badge, Anzahl verknüpfter Sparpläne, alternative Kennzahlen (Verfügbarer Betrag, Dispositionskredit, Vormerkposten) und die dritte Summen-Kachel „Ø Monatsüberschuss".
- Symbol-Box zeigt genau ein Symbol mit Kontextmenü statt der Entwurfs-Auswahlreihe.
- Kontotyp-Wechsel-Logik, Speicherfluss, Server-Aggregate bleiben unverändert (Fachlogik außerhalb der Korrekturrunde).

## Bereits vorhandene Bausteine, die die Anforderung stützen

- `CardField.InfoText` wird bereits generisch in `.card-cell-info` unter dem Feldwert gerendert (für den Kontakt-Zusatztext direkt nutzbar).
- `ChartTotalItem.IconSymbol`/`InfoText` und das `.chart-total`-Markup mit `ToneClass` sind im Renderer vorgesehen.
- `InfoValueTone` + `--success`/`--danger`-Variablen für grün/rote Werte; `--panel-bg`/`--border` für Panel-Optik.
- `AggregateSplitSeriesDto.Points` liefert `Income`/`Expense` je Monat — Netto-Balkenwerte (`Income + Expense`) und Jahressummen (`YearToDateIncome`/`YearToDateExpense`) sind damit ohne neuen Endpunkt ableitbar; `dto.Year` ist das Bezugsjahr.
- `SymbolInfoBox` rendert unabhängig vom Titel; `CardInfoBoxes` iteriert generisch über `box.Kind`.
