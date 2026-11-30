# Usability-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### CardInfoBoxes.razor (Symbol-Infobox, Kontextmenü „Bild hochladen" / „Standardbild wählen")

- **Wirkungslose Aktion** — Scheitert der Bild-Upload oder die Standardbild-Zuordnung, passiert aus Anwendersicht schlicht nichts: Das Menü schließt sich, das Symbol bleibt unverändert, und es erscheint keine Fehlermeldung oder sonstige Rückmeldung. Konkrete Pfade: `OnSymbolFileAsync` fängt alle Fehler (z. B. Datei > 10 MB via `OpenReadStream(maxAllowedSize: 10MB)`) und schreibt nur ins Debug-Log; `BankAccountCardViewModel.OnUploadAsync` ruft `ValidateSymbolAsync` auf, das `null` zurückgibt, ohne den Rückgabewert auszuwerten (Dateityp-/Serverablehnung, Netzwerkfehler); `AssignNewSymbolAsync` fängt Fehler von `SetAccountSymbolAsync` ebenfalls still ab. Eine nicht-technische Anwenderin, die z. B. ein zu großes oder ungeeignetes Bild wählt, sieht einfach kein Ergebnis und kann die Blockade nicht einordnen.

  Empfehlung: Fehlschlag über die vorhandene Fehleranzeige melden (`Provider.SetError(...)` bzw. `ApiClient.LastError` auswerten — das Fehlerbanner in `GenericCardPage.razor` ist bereits verdrahtet), alternativ kurzen Hinweis im Symbol-Kontextmenü anzeigen; den Rückgabewert von `ValidateSymbolAsync` auswerten und bei `null` eine Meldung setzen.

### CardInfoBoxes.razor (Symbol-Kontextmenü)

- **Erreichbarkeit** — Das Kontextmenü schließt nicht bei Klick außerhalb. Der Schließmechanismus hängt an `@onfocusout` auf dem `.symbol-menu`-Div; der auslösende Symbol-Button liegt jedoch als Geschwisterelement außerhalb dieses Divs. Öffnet die Anwenderin das Menü und klickt danach an beliebiger anderer Stelle der Seite, ohne zuvor einen Menüeintrag zu fokussieren, feuert kein `focusout` im Menü — das Menü bleibt dauerhaft sichtbar, bis der Symbol-Button erneut angeklickt oder ein Eintrag gewählt wird. Bricht die Anwenderin den Dateidialog nach „Bild hochladen" ab, bleibt das Menü ebenfalls offen (Schließen erst über Fokuswechsel).

  Empfehlung: Transparenten Backdrop/Click-Catcher hinter dem Menü einfügen (Klick darauf schließt), `focusout` auf das umfassende `.card-infobox-symbol`-Element legen oder einen JS-Outside-Click-Handler verwenden — analog zu den vorhandenen Lookup-Overlays in `GenericCardPage.razor`.

### GenericCardPage.razor / BankAccountCardViewModel.cs (Feld „Kontotyp")

- **Erreichbarkeit** — Der Zusatztext „Regelgebundener Typ: Auszugsentwürfe sind nur als Split eines Elterneintrags eines Girokontos buchbar" (`Card_FieldInfo_AccountType_RuleBound`) erscheint nicht, sobald die Anwenderin im Dropdown „Kreditkartenkonto" auswählt. `InfoText` wird nur in `BuildCardRecordsAsync` gesetzt, das bei Enum-Wechsel nicht erneut läuft — die Erklärung erscheint erst nach dem Speichern bzw. bei bereits gespeichertem regelgebundenem Typ. Der `effectiveType`-Mechanismus (inkl. Pending-Wert) ist offensichtlich genau dafür gedacht, greift aber nicht. Die Konsequenz wird zwar durch die Sicherheitsabfrage beim Speichern erklärt, doch die Anwenderin erhält beim Auswählen selbst keinen Hinweis, dass dieser Typ Sonderregeln hat.

  Empfehlung: Bei `OnEnumChanged` auf dem Typ-Feld den Record neu aufbauen (bzw. `InfoText` des Felds anhand des effektiven Typs aktualisieren), damit der Hinweis sofort bei der Auswahl sichtbar ist.

### BankAccountCardViewModel.cs (Infobox „Kennzahlen")

- **Erreichbarkeit** — Die „Veränderung zum Vormonat" wird als nackter Wert unter dem Saldo ausgegeben, z. B. „+123,45 € (+5,0 %)" — ohne Angabe der Vergleichsbasis. Eine Laiin kann nicht erkennen, wogegen dieser Betrag verglichen wird (Vormonat? Kontostand? Buchungssumme?). Die Anforderung verlangt ausdrücklich die Veränderung zum Vormonat als Infotext.

  Empfehlung: Vergleichsbasis in den Text aufnehmen, z. B. resx-Schlüssel `Card_InfoBox_ChangeVsPreviousMonth` = „{0} gg. Vormonat" / „{0} vs. previous month".

## Geprüfte Interaktionen

- Kontodetailseite aufrufen → Stammdatenpanel (Zeilenstruktur, Icons, Zusatztexte), Infoboxen „Kennzahlen"/„Symbol", Monatsdiagramm laden → unauffällig
- Stammdatenfelder ändern, insbesondere Kontotyp-Dropdown → lokalisierte Klartext-Werte (Girokonto/Sparkonto/Kreditkartenkonto), keine internen Kennungen → unauffällig
- Speichern mit Typwechsel zu/von regelgebundenem Typ → fallbezogene Sicherheitsabfrage mit erklärter Konsequenz (de+en), `ConfirmRuleBoundTypeChange` wird durchgereicht, serverseitige 400-Absicherung → unauffällig; Abbruch lässt Änderungen ungespeichert (Zurücksetzen möglich) → unauffällig
- Klick auf Symbolbild → Kontextmenü öffnet sich mit „Anzeigen" (nur bei gesetztem Bild), „Bild hochladen", „Standardbild wählen" → Befund (kein Außenklick-Schließen)
- „Anzeigen" → Overlay-Vorschau in voller Größe mit Schließen-Button → unauffällig
- „Bild hochladen" → Dateidialog, Upload, sofortige Zuordnung und Aktualisierung → Erfolgsfall unauffällig; Fehlerfall Befund (stille Wirkungslosigkeit)
- „Standardbild wählen" → Overlay mit visuellem Katalog (6 Symbole mit lokalisierten Namen, keine Kennungseingabe) → unauffällig; Fehlerfall ebenfalls still (Teil des Upload-Befunds)
- Fehlendes Symbol → Platzhalter-Icon (Sprite `image`) + Tooltip „Kein Bild gewählt" → unauffällig
- Neuanlage (`Id == Guid.Empty`) → Symbol-Infobox wird ausgeblendet (keine tote Upload-Aktion) → unauffällig
- Diagramm → Legende „Einnahmen/Ausgaben" mit Farbskalen, Mouse-Over-Langtext mit Einzelwerten, Jahressummen-Zeile, Intervall-Selektor ausgeblendet → unauffällig
- Kennzahlenbox → Saldo (rot bei negativ), Monatssummen „Buchungen {Monat}" für laufenden/Vormonat mit „–" als Leerzustand → Befund (Delta ohne Vergleichsbasis)
- Hinweis „Regelgebundener Typ" am Kontotyp-Feld → Befund (erscheint erst nach Speichern)
- Übrige Card-Seiten/HomeKpiGrid → `Rows == null` → unverändertes Legacy-Layout, `InfoBoxes` leer → keine Seitenspalte → unauffällig

## Geprüfte Dateien

- `FinanceManager.Web/Components/Pages/CardPage.razor`
- `FinanceManager.Web/Components/Pages/GenericCardPage.razor`
- `FinanceManager.Web/Components/Shared/CardInfoBoxes.razor`
- `FinanceManager.Web/Components/Shared/SymbolPreviewPanel.razor`
- `FinanceManager.Web/Components/Shared/StandardSymbolPickerPanel.razor`
- `FinanceManager.Web/Components/Shared/AggregateBarChart.razor`
- `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs`
- `FinanceManager.Web/ViewModels/Common/CardInfoBox.cs`
- `FinanceManager.Web/ViewModels/Common/ChartContract.cs`
- `FinanceManager.Web/ViewModels/Common/AggregateBarChartViewModel.cs`
- `FinanceManager.Web/ViewModels/Common/ListRendering.cs`
- `FinanceManager.Web/ViewModels/Common/BaseCardViewModel.cs`
- `FinanceManager.Web/Resources/Pages.resx`, `Pages.de.resx`, `Pages.en.resx`
- `FinanceManager.Shared/StandardSymbolCatalog.cs`
