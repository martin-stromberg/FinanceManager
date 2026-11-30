# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan lückenhaft

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| 1. `InfoText` am Feld „Bankkontakt" aus `Contact.Description` | `BuildCardRecordsAsync` wertet `Description` aus; `ValidateFieldValue` räumt den Text bei Kontaktwechsel (eigenständig sinnvolle Ergänzung) | `Load_SetsContactInfoText_FromDescription`, `Load_ContactInfoText_ClearedOnPendingChange`; E2E `AccountCard_ShowsEnrichedLayout` | Abgedeckt |
| 2. Symbol am/im Eingabefeld, maximale Feldbreite | `.card-field-wrap` (Leading-Icon + `.card-field-control` mit `flex:1`) in `.card-cell-value`; Zellbreiten 100 %/50 % über bestehende `CardRow`-Breiten | `GenericCardPage_RendersIcon_InsideFieldWrap_NotInLabel`; E2E. Breitenanforderung nur implizit (CSS), keine Assertion | Abgedeckt |
| 3. Feldzuordnung: nur Entwurfs-Eingabefelder, Saldo entfällt | 7 Felder in 5 `CardRow`s (`[name,type]`, `[iban]`, `[contact]`, `[expectation]`, `[security,collection]`); `balanceField` entfällt | `Load_OmitsBalanceField_AndBuildsFiveRows`; E2E-Zellzahl 8→7 | Abgedeckt |
| 4. Kennzahl-Infobox ohne Titel | `TitleResourceKey = string.Empty` + Leer-Guard in `CardInfoBoxes.razor` | `CardInfoBoxes_OmitsTitle_WhenTitleResourceKeyEmpty`, `KeyValueInfoBox_HasEmptyTitle` | Abgedeckt |
| 5. Hauptwert eine Schriftgröße größer | `font-size` 1.25 rem → 1.6 rem in `CardInfoBoxes.razor` | Nur E2E-Sichtprüfung/gesammelte Layout-Assertions — ausreichend, da CSS-Assertion im Browser möglich | Abgedeckt |
| 6. Schlüsselwertpaare dunkel hinterlegt | `.card-infobox-entries` erhält dunklen Block (`--bg-alt`, Radius, Padding) | E2E-Layout-Assertion | Abgedeckt |
| 7. Diagrammtitel mit Symbol im eigenen Panel | `RenderAsPanel` + `TitleIcon` → `.chart-panel` mit `.chart-panel-header` (Icon + größerer Titel); `CardPage` unverändert | `AggregateBarChart_PanelMode_RendersHeaderWithIcon`; E2E | Abgedeckt |
| 8. Zwölf Monate des laufenden Kalenderjahres, Zukunftsmonate = 0, **Januar → Vorjahr** | `LoadSingleSeriesFromSplitAsync`: Referenzjahr = `DateTime.UtcNow.Year`, bei `Month == 1` Vorjahr; 12 Punkte werden immer erzeugt | `AggregateBarChart_SingleSeriesFromSplit_RendersTwelveMonthYearWindow` deckt Jahresfenster/Auffüllung ab; der **Januar→Vorjahr-Zweig** hat nur einen konditionalen Nachweis („falls Zeit injizierbar", sonst manuelle Abnahme) — `AggregateBarChartViewModel` besitzt heute keine Zeit-Seam (kein `DateTime`-Zugriff) | **Lücke** |
| 9. Einzelbalken `SingleSeries`, grün/rot, Verlauf optional | `ChartDataKind.SingleSeriesFromSplit` (Netto `Income + Expense`); Farben `#34d399`/`#f87171`; optionaler Gradient | bUnit + E2E mit negativem Netto-Monat im Seed | Abgedeckt |
| 10. Kein horizontaler Scrollbalken; platzabhängige Monatsreduktion | `.bars-scroll`/`GetBarTrackMinWidth` entfällt; `ThinBarsOnNarrow` + `container-type`/zwei `@container`-Stufen | `Chart_RendersWithoutScrollContainer`; E2E `scrollWidth <= clientWidth` + gedünnte `.bar-cell`-Zahl | Abgedeckt |
| 11. Summenwerte als Panels (Symbol, Titel, Wert, Zusatztext) | `.chart-total` als eigenes Panel unter `.chart-panel`; `TotalIconSymbols` befüllt `IconSymbol`; `InfoText` = Vorjahresvergleich | `AggregateBarChart_SingleSeriesFromSplit_TotalsHaveIconsAndInfoText`; E2E | Abgedeckt |
| 12. Symbol der Symbol-Infobox zentriert | `.card-infobox-symbol` erhält `margin:0 auto` | E2E-Layout-Assertion | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

- [ ] **AK 8 — Januar→Vorjahr-Regel ohne verbindlich geplanten Test:** Der Plan sichert den Zweig nur „falls Zeit injizierbar" ab und fällt sonst auf „Unit-Test + manuelle Abnahme" zurück. `AggregateBarChartViewModel` hat aktuell keinen `DateTime`-Zugriff und damit keine Zeit-Seam — eine injizierbare Zeitquelle (z. B. interne `Func<DateTime>`-/Referenzdatum-Property mit Default `DateTime.UtcNow` oder Parameter an `LoadSingleSeriesFromSplitAsync`) muss im Plan fest verankert werden, damit der Vorjahres-Zweig deterministisch per bUnit/Unit-Test geprüft werden kann.
- [ ] **Geometrische Assertions für die neuen Panel-Flächen fehlen:** Der Plan führt Panels/Container neu ein (`.chart-panel`, `.chart-total`-Karten, `.card-field-wrap`, dunkler `entries`-Block). Geplant ist nur `scrollWidth <= clientWidth` für `.bars-track` — keine BoundingBox-/Containment-Assertions, dass Diagramminhalt, Summen-Panels und Feld-Boxen innerhalb ihrer Container-Grenzen bleiben (insb. mobile Ansicht; deckt zugleich die Breitenanforderung aus AK 2 ab).
- [ ] **`HomeKpiGrid`-Änderung (`ThinBarsOnNarrow = true`, Schritt 8) ohne Testnachweis:** Die KPI-Kacheln sind schmal — die Container-Queries werden dort zwangsläufig Balken ausblenden; das ist eine beabsichtigte, sichtbare Verhaltensänderung auf der Startseite ohne geplante Assertion (weder bUnit noch E2E).

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Designkonforme Bankkarte gesamt (AK 1–7, 9, 11, 12) | `AccountCardUxPlaywrightTests.AccountCard_ShowsEnrichedLayout` (angepasst) + Sichtprüfung Abnahme-Screenshots | Abgedeckt |
| Mobile Ansicht ohne Scrollbalken, Monatsausdünnung (AK 10) | Mobile-Block in `AccountCard_ShowsEnrichedLayout` mit `scrollWidth`-Assertion | Abgedeckt |
| Vorzeichenfärbung grün/rot (AK 9) | Seed-Erweiterung negativer Netto-Monat in `AccountCard_ShowsEnrichedLayout` | Abgedeckt |
| Leerzustand ohne Buchungen (Scope „fehlende Objekte") | `AccountCard_NoPostings_ShowsDefinedEmptyStates` (`.nodata` → zwölf Null-Balken) | Abgedeckt |
| Januar → Vorjahresfenster (AK 8) | Kein E2E möglich (Systemdatum nicht steuerbar); bUnit-Test nur konditional geplant | **Lücke** — verbindlicher automatisierter Nachweis über Zeit-Seam fehlt |
| Regression: andere Karten, Home-KPI | `OtherCards_And_HomePage_UnaffectedByCardRedesign` | Abgedeckt — aber widersprüchlich benannt: Schritt 8 ändert Home-Rendering sichtbar (siehe unten) |
| Kontaktwechsel räumt `InfoText` (Szenario 6) | Kein E2E geplant, nur Unit-Test | Nicht erforderlich mit Begründung: Detail des Pending-ViewModel-Verhaltens; die sichtbare Darstellung des `InfoText` selbst ist über den Enriched-Layout-E2E abgedeckt. Optional in den E2E aufnehmbar. |

## Fehlende oder unvollständige Planbestandteile

- [ ] **Zeit-Seam für den Januar-Zweig ist nicht festgelegt:** Die Entscheidung „injizierbar oder nicht" bleibt der Umsetzung überlassen; ohne Seam ist der Zweig `Month == 1` → Vorjahr nicht automatisiert prüfbar (siehe Testlücke AK 8). Im Plan konkret festzulegen.
- [ ] **Inkonsistenz Home-KPI:** Die E2E-Tabelle deklariert „Home-KPI-Grid unverändert", während Schritt 8 (`ThinBarsOnNarrow = true` auf drei KPI-VMs) das sichtbare Rendering der Startseite bewusst ändert (schmale Kacheln → ausgedünnte Balken). Zielzustand und Assertion des Regressionstests präzisieren bzw. die geänderte Erwartung dokumentieren — der bestehende Test assertiert nur `.kpi-grid`-Sichtbarkeit und würde die Ausdünnung nicht bemerken.
- [ ] **Vorjahresvergleich der Totals: Randfall Summe = 0 undefiniert:** `InfoText` soll die prozentuale Veränderung zum Vorjahr zeigen; der Fall „Vorjahresdaten vorhanden, Summe = 0" (Division durch 0 / unsinnige Prozentanzeige) ist nicht festgelegt. Vorbild im Bestand: `KeyValueInfoBox_ZeroPreviousMonth_HidesPercent`.

## Hinweise

- Die drei dokumentierten Arbeitsannahmen (Januar → komplettes Vorjahr; `SavingsPlanExpectation` bleibt editierbares Feld in eigener Zeile; BIC/IBAN-Zusatzinfo entfällt) sind im Plan konsistent konkretisiert: Referenzjahr-Logik inkl. `FormatYearTitle`-Parameterisierung und fensterbasierten Totals, Zeilenmodell mit eigener Sparplanausführungs-Zeile, kein `InfoText` am IBAN-Feld. Inhaltlich stimmig — lediglich der Testnachweis des Januar-Zweigs fehlt (s. o.).
- Reihenfolge-Detail: Schritt 3 löscht `Card_InfoBox_KeyFigures_Title`, dessen einzige Referenz erst in Schritt 4 entfernt wird — der Plan vermerkt die interne Abhängigkeit selbst; bei sequentieller Abarbeitung beachten.
- Konventionsabweichung: `.card-field-wrap`-Styles sind für `app.css` geplant, während die bestehenden Karten-Styles (`.card-row-cell`, `.card-infobox`, `.card-input`) laut Bestandsaufnahme inline in den Razor-Komponenten liegen — Platzierung gegen die Konvention prüfen.
- `AggregateBarChartTests.AggregateBarChart_MultiSeries_RendersLegendAndTotals` assertiert `.chart-totals .chart-total` und `.total-value` per `QuerySelector` — der neue `.total-body`-Wrapper sollte kompatibel bleiben; verifizieren, ggf. in die betroffenen Tests aufnehmen.
- `LinkedActionsEffectiveValuePlaywrightTests` (Label-Suche via `.card-cell-label`) ist vom Icon-Umzug voraussichtlich unbetroffen, da der Label-Text unverändert bleibt — im Lauf verifizieren.
- `take: 36` reicht für den Vorjahres-Vergleich der Totals (bis zu 25 zurückliegende Monate im Januar-Fall) — Planbegründung ist korrekt.
