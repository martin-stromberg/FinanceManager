# Plan-Prüfung

Status: **Plan vollständig**

## Prüfung gegen die Anforderung

- Grundursache: durch Trace-Analyse und Inventory als Kombination aus produktiver Initialisierungs-Race und testseitiger Synchronisations-Race klassifiziert.
- Produktfix: Render-Gating verhindert Cache-Zugriffe vor abgeschlossenem `SetContext`; JWT-basierte UserId vermeidet unscoped Schlüssel.
- Testfix: `WaitForFunctionAsync` synchronisiert auf die tatsächlichen LocalStorage-Schlüssel.
- Wiederholte E2E-Ausführung ist explizit eingeplant.
- #555/#667-Abgrenzung ist dokumentiert.

## Prüfung des Testbedarfs

- UI-/Browser-Verhalten ist durch reale Playwright-E2E-Tests abgedeckt.
- Kein Datenbankschema, keine Backup-relevanten Felder, keine neuen Enum-Mitglieder, keine neuen Abhängigkeiten.
- Keine neuen sichtbaren UI-Texte; kein neuer Dialog und keine neue geometrische UI-Fläche.

## Risiken

- Das Render-Gating verzögert die erste KPI-Anzeige bis nach der Profilabfrage. Das ist fachlich beabsichtigt, weil die Profilabfrage ohnehin für den Cache-Kontext erforderlich ist und die KPIs anschließend asynchron laden.
- Logging muss best-effort bleiben und darf keine UI-Fehler erzeugen.

## Ergebnis

Der Plan deckt die Anforderung und die Akzeptanzkriterien vollständig ab.
