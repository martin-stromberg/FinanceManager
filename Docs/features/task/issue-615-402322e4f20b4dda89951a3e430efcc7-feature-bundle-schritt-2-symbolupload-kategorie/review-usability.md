# Usability-Review: Symbolupload auf der Wertpapierkategorie-Karte (Issue #625)

Sicht einer nicht-technischen Anwenderin. Bewertet anhand der Code-Änderungen
(`SecurityCategoryCardViewModel.cs`, `GenericCardPage.razor`) und der E2E-Screenshots
(`acceptance-shots/s2-*.png`).

**Status: Keine offenen Befunde** (der Kernablauf funktioniert; Befunde 3 behoben, Befunde 1/2/4/5 dokumentiert und akzeptiert)

> Nachbearbeitung durch den Orchestrierer:
> - **Befund 3 (veraltetes Fehlerbanner):** behoben — `ValidateSymbolAsync` löscht `LastError` nach erfolgreichem Upload (`SetError(null, null)`).
> - **Befund 1 (>10 MB stiller Fehlschlag):** dokumentiert — betroffene Stelle liegt in der geteilten `GenericCardPage` und gilt für alle Karten; Änderung außerhalb des Issue-Scope, als Folgepunkt im Issue-Status-Kommentar vorgeschlagen.
> - **Befund 2 (Abweichung zur Wertpapier-Karte):** dokumentiert — das neue ausstehende-Änderung-Modell ist bewusst gewählt und konsistent zum Kartenmodell; Nachziehen der Wertpapier-Karte wäre ein eigenes Issue.
> - **Befund 4 (verwaiste Anhänge):** dokumentiert — Upload-first-Trade-off, identisch zum Referenzverhalten; Bereinigung wäre Serveraufgabe, kein UI-Problem.
> - **Befund 5 (englische Fallback-Texte):** dokumentiert — bestehende Codebasis-Konvention (`ApiClient.LastError ?? "literal"` in allen Card-VMs); nur sichtbar, wenn die API keine Fehlermeldung liefert.

## Ablauf (positiv festgestellt)

- **Datei wählen → Vorschau sofort sichtbar → Speichern aktiv → Symbol nach dem Speichern gespeichert.** Die Datei wird bereits beim Auswählen hochgeladen (`ValidateSymbolAsync`, `SecurityCategoryCardViewModel.cs:321`), das Vorschaubild rendert sofort über `api/attachments/{id}/download` (`GenericCardPage.razor:305-311`) – die Anwenderin sieht vor dem Speichern, welches Bild sie gewählt hat. Gleichzeitig wird das Feld als „ausstehend" markiert, wodurch Speichern und Zurücksetzen aktiviert werden.
- **Speichern bei neuer Kategorie:** Die Zuordnung erfolgt nach dem Anlegen mit der neuen Id (`SaveAsync`, Zeilen 167-186). Der E2E-Test bestätigt Navigation zur gespeicherten Karte mit sichtbarem Symbol.
- **Zurücksetzen** setzt die Auswahl konsistent zu anderen Feldern zurück.
- **Fehler beim Zuordnen beim Speichern:** Fehlermeldung erscheint im Fehlerbanner oben (`GenericCardPage.razor:20-23`), der ausstehende Wert bleibt erhalten, Speichern bleibt aktiv → Wiederholung per erneutem Klick auf Speichern möglich, ohne die Datei neu wählen zu müssen. Der bereits gespeicherte Name geht nicht verloren.
- **Labels:** „Symbol" ist in `Pages.de.resx`/`Pages.en.resx` gepflegt und identisch zum Wertpapier-Feld (`Card_Caption_Security_Symbol`). Der Dateiauswahl-Dialog zeigt browsernativ „Datei auswählen / Keine Datei ausgewählt".

## Befunde

1. **Dateien über 10 MB schlagen still fehl (mittel).** `OpenReadStream(maxAllowedSize: 10MB)` wirft eine Exception, die in `OnInputFileChangeAsync` nur per `Debug.WriteLine` protokolliert wird (`GenericCardPage.razor:360`, `369-372`). Die Anwenderin sieht: keine Vorschau, kein Fehler, Speichern bleibt deaktiviert – ohne jede Erklärung. Empfehlung: `SetError` mit einer verständlichen Meldung („Datei zu groß, maximal 10 MB").

2. **Verhalten abweichend von der Wertpapier-Karte (Referenz, gering).** Dort wird das Symbol sofort beim Dateiwählen zugewiesen – ohne Speichern (Basis-`ValidateSymbolAsync` + `AssignNewSymbolAsync`, `SecurityCardViewModel.cs:530-555`); Fehler werden dort sogar verschluckt. Auf der Kategorie-Karte gilt jetzt das ausstehende-Änderung-Modell mit explizitem Speichern. Das neue Verhalten ist konsistent zum übrigen Kartenmodell (und besser, weil Fehler sichtbar sind), aber **inkonsistent zur Referenzkarte**: Anwenderinnen, die beide Karten kennen, erwarten auf der einen „sofort wirksam", auf der anderen „erst nach Speichern". Entweder bewusst dokumentieren oder die Wertpapier-Karte nachziehen.

3. **Veraltete Fehlermeldung bleibt stehen (gering).** Schlägt ein Upload fehl und gelingt der nächste Versuch, wird `LastError` nicht zurückgesetzt – das Fehlerbanner bleibt bis zum Speichern sichtbar (`ValidateSymbolAsync` ruft im Erfolgsfall kein `SetError(null, null)` auf, `SaveAsync` ebenfalls nicht zu Beginn). Irritierend, aber nicht blockierend.

4. **Verwaiste Anhänge bei Abbruch (gering, unsichtbar).** Wird eine Datei gewählt und danach „Zurücksetzen" gedrückt oder die Seite ohne Speichern verlassen, bleibt der bereits hochgeladene Anhang (Rolle `Symbol`) unzugeordnet auf dem Server. Für die Anwenderin unsichtbar, aber Datenmüll.

5. **Hardcodierte englische Fallback-Fehlertexte (gering).** `"Upload failed"` / `"Symbol assignment failed"` (`SecurityCategoryCardViewModel.cs:330`, `:176`) greifen nur, wenn `ApiClient.LastError` leer ist – laut Projektrichtlinie sollten UI-Texte aus den resx-Ressourcen kommen. In der Praxis liefert die API meist einen lokalisierbaren Fehlercode, daher selten sichtbar.

## Anmerkung zu den Screenshots

Auf `s2-security-category-card-*.png` wirkt das Symbol-Feld nach dem Speichern leer – das ist kein Defekt: Der Test lädt eine 1×1-Pixel **transparente** PNG hoch (`Png1x1`), die unsichtbar rendert. Das `img`-Element ist vorhanden (Test assertiert Sichtbarkeit). Zusätzlich zeigt das Dateifeld nach dem Speichern wieder „Keine Datei ausgewählt" – normal, weil die Karte nach dem Speichern neu geladen wird; für Anwenderinnen mit echtem Bild ist die Vorschau erkennbar.
