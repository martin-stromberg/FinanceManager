# Offene Aufgaben

Erstellt am: 2026-11-29
Abbruchgrund: Maximale Iterationsanzahl erreicht

Die folgenden Aufgaben konnten im automatisierten Zyklus nicht abgeschlossen werden
und müssen manuell oder in einem erneuten Lauf bearbeitet werden.

## Offene Planelemente

Keine — `review.md` trägt den Status `Vollständig umgesetzt`.

## Code-Review-Befunde

- [x] `test-results.md` (Z. 102/111) behauptete fälschlich, kein bUnit-Test für `StandardSymbolPickerPanel.razor` existiere — erledigt durch vollständige Neu-Erstellung von `test-results.md` im Iteration-3-Testlauf (`StandardSymbolPickerPanelTests.cs` mit 3 Tests vorhanden, 100 % Coverage).

## Usability-Befunde

- [ ] Fachjargon im Kontotyp-Feldhinweis (`Card_FieldInfo_AccountType_RuleBound`, `Pages.de.resx` ~Z. 3538, gerendert unter dem Typ-Dropdown in `BankAccountCardViewModel.cs` ~Z. 357/421): „Regelgebundener Typ … Split eines Elterneintrags" ist für Laien nicht verständlich — in Alltagssprache umformulieren (de+en), analog zu den vorbildlichen `Confirmation_AccountTypeChange_*`-Texten mit konkreten Typnamen.
- [ ] Mehrdeutiges Monatslabel in der Kennzahlen-Infobox (`Card_InfoBox_MonthSum_Label` „Buchungen {Monat}", `BankAccountCardViewModel.cs` ~Z. 249–263): Der Wert ist der Netto-Buchungssaldo — Label zu „Buchungssaldo {0}" o. ä. ändern (de+en), konsistent zur Zeile „Buchungssaldo … gg. Vormonat".
- [ ] Symbol-Kontextmenü nicht auffindbar (`CardInfoBoxes.razor` ~Z. 44–55): „Anzeigen"/„Bild hochladen"/„Standardbild wählen" sind nur über einen unbeschrifteten Klick auf das Symbolbild erreichbar — handlungsorientierten Tooltip und/oder sichtbare Affordanz ergänzen (de+en).

## Fehlgeschlagene Tests

Keine — Unit 2790/2790, Integration 202/202, E2E 247/247, reale E2E-Abnahme bestanden, Sichtprüfung aller 11 `s620-*`-Screenshots ohne Defekte.
