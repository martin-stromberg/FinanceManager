# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan lückenhaft

## Abgleich Akzeptanzkriterien

Die Akzeptanzkriterien stammen aus `requirement.md` (Erwartete Wirkung, Scope-Ausschlüsse, Implementierungsansatz) und dem Issue #641 („Erwartetes Verhalten“, „Lösungsvorschlag“). Die mit dem Anwender am 2026-12-05 geklärten Punkte (mobile Statuszeile nur bei `Open`, Dämpfung mobil, Ausschlüsse 1–3) gelten als erledigt und zählen nicht als Lücke.

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| AK1: Die Desktop-Spalte „Status“ der Eintragstabelle zeigt für alle vier Werte (`Open`, `Announced`, `Accounted`, `AlreadyBooked`) den lokalisierten Text (de: „Offen“, „Angekündigt“, „Kontiert“, „Bereits gebucht“) statt des Enum-Namens. | Normale Tabellenansicht: Umsetzungsschritt 2. Die Zelle in `BuildRecords()` (Zeile 615) wird auf `BuildStatusText(i.Status, L)` umgestellt. **Nicht abgedeckt ist der Quick-Edit-Modus derselben Desktop-Tabelle.** `QuickEditTable.razor` Zeile 486 rendert die Spalte „Status“ selbst mit `@item.Status.ToString()`. Der Plan behauptet unter „Seiteneffekte und Risiken“ das Gegenteil („Der Quick-Edit rendert den Status nicht selbst … nicht betroffen“). | ViewModel-Theory `DesktopStatusCell_ShowsLocalizedText_ForEveryStatus` mit Map-Localizer, dazu der Wächtertest `DesktopStatusCell_CoversAllEnumMembers`. Es gibt keinen E2E-Test. Für den Quick-Edit-Pfad gibt es gar keinen Test. | Lücke |
| AK2: In der englischen Oberfläche zeigt die Desktop-Spalte „Open“, „Announced“, „Accounted“, „Already booked“ (laut `requirement.md` ausdrücklich „en: z. B. Already booked“). | Gleiche Umsetzung wie AK1. Die Ressourcenwerte in `Pages.en.resx` sind verifiziert. | Akzeptanzszenario 2 nennt nur „Abgedeckt über denselben Mechanismus“, die Sichtprüfung ist „optional“. Kein geplanter Test prüft einen englischen Wert. Die Theory nutzt nur eine deutsche Map. | Lücke |
| AK3: Die gedämpfte Darstellung (`Muted`) bei `AlreadyBooked` bleibt in der Desktop-Spalte erhalten. | Schritt 2: `Muted: isMuted` bleibt unverändert. | `DesktopStatusCell_AlreadyBooked_StaysMuted` (ViewModel). Es gibt keinen E2E-Nachweis der sichtbaren Dämpfung (`muted-row`). | Abgedeckt (Unit). Die E2E-Lücke steht bei AK1. |
| AK4: Die mobile Kartenansicht ist geprüft, und die Entscheidung ist umgesetzt (Statuszeile weiter nur bei `Open`, lokalisiert). | Scope-Ausschluss 1 (bestätigt 2026-12-05). Am Produktivcode ändert sich nichts. | `MobileStatusRow_Open_ShowsLocalizedText`, `MobileStatusRow_NotShown_ForNonOpenStatus` | Abgedeckt |
| AK5: Ein Regressionstest prüft für alle vier Statuswerte, dass die Desktop-Zelle den lokalisierten Text statt des Enum-Namens enthält. Die Kultur ist explizit festgelegt. | Schritt 1: neue Testklasse `StatementDraftEntriesListStatusTextTests`. | Theory und Wächtertest. Die „Kultur“ ist über den deutschen Map-Localizer festgelegt. Die echten `Pages*.resx`-Werte werden dabei nicht geprüft. | Abgedeckt für den Pfad `BuildRecords`. Für Quick-Edit und Englisch siehe AK1/AK2. |
| AK6 (Nicht-Anforderung): Statuswerte, ihre Ermittlung, Persistenz und Sortierung bleiben unverändert. | Scope-Ausschluss 2 (bestätigt). Unter „Seiteneffekte“ steht: Die Sortierung in `LoadPageAsync` hängt nicht am Zelltext. | Kein eigener Test. Es gibt keine Codeänderung an diesen Stellen, die bestehende Unit-Suite bleibt grün (Schritt 3). | Abgedeckt |
| AK7 (Nicht-Anforderung): Keine Änderung an Postenart, anderen Spalten, Ressourcenschlüsseln, Eintragskarte oder Export. | Scope-Ausschluss 3 (bestätigt). Die Ressourcen sind verifiziert, es sind keine neuen Schlüssel nötig. | Bestehende Postenart-Tests bleiben unverändert. Die Unit-Suite läuft (Schritt 3). | Abgedeckt |
| AK8 (vom Plan festgelegt): Fehlt eine Ressource, wird der Enum-Name angezeigt, ohne Fehler. | Wiederverwendung von `EnumDisplayTexts.GetText` (Fallback). | `DesktopStatusCell_FallsBackToEnumName_WhenResourceMissing` | Abgedeckt |
| AK9 (naheliegende Nutzererwartung, abgeleitet aus AK1 und Issue: „Desktop- und Mobilansicht sollen sich konsistent verhalten“): Die Spalte „Status“ der Eintragstabelle bleibt lokalisiert, wenn der Anwender auf dem Desktop in den Quick-Edit-Modus wechselt. | Fehlt. Der Plan stellt den Quick-Edit-Modus faktisch falsch als „nicht betroffen“ dar. Es gibt weder einen Umsetzungsschritt noch einen Scope-Ausschluss mit Begründung und Status. | Keiner | Lücke |

## Fehlende oder unvollständige Testanforderungen

- [ ] **E2E-Test Desktop-Statusspalte, Deutsch (AK1, AK3, Akzeptanzszenario 1):** Ein Playwright-Test (z. B. `FinanceManager.Tests.E2E/Tests/StatementDrafts/StatementDraftEntriesStatusColumnE2ETests.cs`) mit `CreateSessionAsync(new() { Locale = "de-DE" })` auf einem Desktop-Viewport.
  - **Setup:** Ein Entwurf mit Einträgen in den Status `Open`, `Accounted`, `Announced` und `AlreadyBooked`. Er wird über `/api/statement-drafts/preliminary` und `/entries/batch-update` mit dem Feld `Status` angelegt, nach dem Muster von `CreateQuickEditDraftWithPersistedRowsAsync` in `StatementDraftQuickEditValueTakeoverE2ETests`. Gibt es für `Announced` keinen Setup-Weg über die API, ist zu begründen, warum der Wert fehlt.
  - **Aktion:** Die Detailansicht des Entwurfs öffnen.
  - **Erwartung:** Die Zellen der Spalte „Status“ zeigen „Offen“, „Kontiert“, „Angekündigt“ und „Bereits gebucht“. Weder `AlreadyBooked` noch `Accounted` noch `Announced` noch `Open` kommt als Zelltext vor. Die Zeile „Bereits gebucht“ trägt `muted-row`.
  - **Zusätzlicher Nutzen:** Nur dieser Test prüft die echten `Pages.de.resx`-Werte und den Render-Pfad `GenericListPage`. Die geplanten ViewModel-Tests prüfen beides nicht.
- [ ] **Englische Variante (AK2, Akzeptanzszenario 2):** Ein konkreter Nachweis, dass `AlreadyBooked` als „Already booked“ erscheint. Dafür kann die E2E-Theory zusätzlich mit `Locale = "en-US"` laufen (Vorbild: `AccountsOverviewStatisticsPlaywrightTests`). Mindestens ist ein ViewModel-Testfall mit englischer Map nötig. „Abgedeckt über denselben Mechanismus“ ist kein Testnachweis.
- [ ] **Quick-Edit-Statusspalte (AK9):** Wird der Quick-Edit-Pfad in den Scope aufgenommen, braucht es zwei Tests:
  - einen E2E-Test: Quick-Edit in der Detailansicht aktivieren, dann zeigt die Spalte „Status“ für einen `AlreadyBooked`-Eintrag „Bereits gebucht“ statt `AlreadyBooked`;
  - einen ViewModel-Test für den dafür genutzten Accessor (z. B. `GetStatusText(StatementDraftEntryItem)` analog zu `GetPostingTypeText`) über alle vier Werte.

  Wird der Pfad ausgeschlossen, entfällt diese Testanforderung. Die Begründung ist dann im Plan zu dokumentieren (siehe Planbestandteile).
- [ ] **Testlauf der neuen E2E-Tests:** Umsetzungsschritt 3 sieht nur die Unit-Suite vor. Er muss einen gezielten Lauf der neuen E2E-Testklasse vorsehen, z. B. per Filter auf die Klasse. Die volle E2E-Suite hatte laut Bestandsaufnahme keinen abgeschlossenen Lauf (`e2e-run1` ohne Exit-Code).

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Kontoauszug-Detailansicht auf dem Desktop öffnen und die Spalte „Status“ lesen (Deutsch, alle vier Werte; AK1, Szenario 1). Das ist genau der Reproduktionsweg aus Issue #641. | Keiner. Der Plan begründet den Verzicht mit „kein neuer Benutzerfluss“ und „Änderung liegt vollständig im ViewModel, `GenericListPage` gibt `cell.Text` unverändert aus“. Das Akzeptanzkriterium ist aber nur über die UI beobachtbar. Die Annahme „ein Render-Pfad“ ist widerlegt, denn `QuickEditTable.razor` (Zeile 486) rendert dieselbe Spalte am ViewModel-Record vorbei. Die Sichtprüfung in Schritt 10 ist manuell und ersetzt keinen geplanten E2E-Test. | Lücke |
| Desktop-Statusspalte in Englisch (AK2, Szenario 2) | Keiner | Lücke |
| Gedämpfte Darstellung der Zeile „Bereits gebucht“ (AK3) | Keiner. Sie kann im E2E-Test zu AK1 mitgeprüft werden (`muted-row`). | Lücke (im E2E-Test zu AK1 zu ergänzen) |
| Quick-Edit-Modus der Eintragstabelle, Spalte „Status“ (AK9) | Keiner | Lücke (bzw. nach dokumentiertem und bestätigtem Scope-Ausschluss: nicht erforderlich) |
| Mobile Karte: Statuszeile nur bei „Offen“ (AK4, Szenario 3) | Keiner | Nicht erforderlich. Das Verhalten bleibt unverändert, der Scope-Ausschluss 1 ist bestätigt, und die neuen ViewModel-Tests sichern es ab. |
| Fehlende Ressource, Fallback auf den Enum-Namen (AK8, Szenario 4) | Keiner | Nicht erforderlich. Der Fall ist über die UI nicht auslösbar, der ViewModel-Test deckt ihn ab. |
| Leerer Entwurf (Szenario 5) | Keiner | Nicht erforderlich. Das Verhalten bleibt unverändert, und es entstehen keine Statuszellen. |
| Reihenfolge der Einträge (AK6) | Keiner | Nicht erforderlich. Es gibt keine Codeänderung an der Sortierung. Die Reihenfolge kann optional im E2E-Test zu AK1 mitgeprüft werden. |

## Fehlende oder unvollständige Planbestandteile

- [ ] **Quick-Edit-Statusspalte entscheiden und Risikoabschnitt korrigieren (AK9):** `FinanceManager.Web/Shared/QuickEdit/QuickEditTable.razor` Zeile 486 rendert `<span>@item.Status.ToString()</span>`. Das ist derselbe Fehler in der zweiten Desktop-Darstellung der Eintragstabelle (`GenericCardPage.razor` Zeile 113–116 schaltet bei `IsQuickEditActive` auf `QuickEditTable` um). Die Spalte trägt dieselbe Überschrift `List_Th_Status`. Die Postenart-Spalte daneben ist dort schon lokalisiert (`vm.GetPostingTypeText(item)`). Nach dem geplanten Fix sieht der Anwender in der Normalansicht „Bereits gebucht“ und nach dem Wechsel in den Quick-Edit-Modus wieder `AlreadyBooked`. Die Aussage im Plan „Der Quick-Edit rendert den Status nicht selbst … nicht betroffen“ ist falsch. Der Plan muss eine der beiden Varianten festlegen:
  - **Aufnahme in den Scope:** z. B. einen öffentlichen Accessor `GetStatusText(StatementDraftEntryItem)` analog zu `GetPostingTypeText` in `StatementDraftEntriesListViewModel` anlegen und ihn in `QuickEditTable.razor` Zeile 486 nutzen. Dazu gehören ein Schritt in der Umsetzungsreihenfolge, Einträge unter „Änderungen an bestehenden Klassen“, ein Ablauf unter „Programmabläufe“ und ein Akzeptanzszenario „Quick-Edit aktiv“.
  - **Scope-Ausschluss:** mit fachlicher Begründung und Status `offen`. Die Einschränkung widerspricht der naheliegenden Nutzererwartung, deshalb muss der Anwender sie bestätigen. Der Anwender hat die bisherigen Ausschlüsse unter der falschen Annahme bestätigt, Quick-Edit sei nicht betroffen.
- [ ] **E2E-Begründung überarbeiten und E2E-Schritt aufnehmen:** Die Begründung im Abschnitt „E2E-Tests“ trägt nicht. Sie erklärt nicht, warum die Anforderung keinen Benutzerfluss berührt, denn das einzige Akzeptanzkriterium ist eine sichtbare Wirkung im Fluss „Detailansicht öffnen“. Sie stützt sich außerdem auf die widerlegte Annahme eines einzigen Render-Pfads. Der Plan muss die E2E-Tests aus „Fehlende oder unvollständige Testanforderungen“ in die Tabelle „E2E-Tests“ aufnehmen, mit Priorität, Testklasse, Akzeptanzkriterium und Begründung. In der Umsetzungsreihenfolge braucht es einen Schritt zum Anlegen und einen zum gezielten Ausführen. Die Infrastruktur ist vorhanden: Locale-Option in `PlaywrightWebAppFixture`, Entwurfsanlage und Status-Setzen per API in `StatementDraftQuickEditValueTakeoverE2ETests`.
- [ ] **Akzeptanzszenario 2 (Englisch) mit konkretem Nachweis versehen:** Die Spalte „Nachweis“ muss einen benannten Test nennen statt „derselbe Mechanismus“ und „Sichtprüfung optional“.

## Hinweise

- **Erfüllte Prüfpunkte:**
  - Die `Scope-Klärung` ist vollständig (Verarbeitungseinheit, auslösende Ereignisse, erwartete Wirkung, Umgang mit fehlenden Objekten inklusive fehlender Ressource und leerem Entwurf).
  - Alle drei Scope-Ausschlüsse haben eine Begründung und den Status „bestätigt (2026-12-05)“.
  - Die `Akzeptanzszenarien` enthalten einen vollständigen Happy Path (Szenario 1) mit Ausgangszustand.
  - Die Querschnittsliste ist korrekt als „nicht zutreffend“ markiert, `inventory/querschnitt.md` existiert nicht.
  - Datenmigrationen, Validierungen und Konfiguration sind nicht betroffen.
  - Asynchrone Prozesse, Berechtigungs- und Sichtbarkeitsregeln sind nicht berührt. Dafür sind keine eigenen Tests nötig.
- **Bestehende Tests:** Die Aussage „keine betroffenen bestehenden Tests“ ist für den Pfad `BuildRecords` plausibel. `StatementDraftsViewModelTests` Zeile 462 (`Assert.DoesNotContain("AlreadyBooked", MobileTexts(...))`) bleibt gültig. Für `QuickEditTable` gibt es keine bUnit- oder E2E-Assertion auf den Statustext, eine Aufnahme in den Scope bricht also keinen bestehenden Test.
- **Sortierung:** Scope-Ausschluss 2 spricht von einer Reihenfolge „nach dem Enum-Wert“. Tatsächlich ordnet `LoadPageAsync` (Zeile 520) nach einem eigenen Rang: `AlreadyBooked` = 2, `Announced` = 1, alle anderen = 0. Die Beschreibung in Akzeptanzszenario 1 („offene und kontierte zuerst, dann angekündigte, dann bereits gebuchte“) ist korrekt. Die Kernaussage, dass die Sortierung nicht am Zelltext hängt, bleibt richtig. Bei der Nachplanung kann die Formulierung im Ausschluss angeglichen werden.
- **Map-Localizer:** Die geplanten ViewModel-Tests prüfen gegen handgepflegte Map-Werte und nicht gegen die echten `Pages*.resx`. Tippfehler oder fehlende Schlüssel in den Ressourcendateien fallen damit nur im E2E-Test oder bei der Sichtprüfung auf. Das ist ein weiterer Grund für den E2E-Test.
- **`EnumCoverageTests`:** Das Issue weist darauf hin, die Tests „ggf. zu prüfen/ergänzen“. Da keine Enum-Mitglieder neu hinzukommen, greift die `AGENT.md`-Regel nicht. Der geplante Wächtertest `DesktopStatusCell_CoversAllEnumMembers` erkennt künftige Enum-Werte ohne Testfall. Das ist ausreichend, hier liegt keine Lücke.
