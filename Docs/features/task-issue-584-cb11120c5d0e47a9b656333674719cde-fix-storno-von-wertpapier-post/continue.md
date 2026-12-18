# Offene Aufgaben

Erstellt am: 2026-12-17
Abbruchgrund: Maximale Iterationsanzahl erreicht

Die folgenden Aufgaben konnten im automatisierten Zyklus nicht abgeschlossen werden
und müssen manuell oder in einem erneuten Lauf bearbeitet werden.

## Offene Planelemente

Keine.

## Code-Review-Befunde

- [ ] E2E-Synchronisation: Die Stabilitätsprüfung eines DOM-Elements über Elementidentität und ein 400-ms-Quiet-Intervall ist in `ListPageGateway.WaitForStableInteractiveListAsync` und `PostingReversalPlaywrightTests.WaitForPostingCardLoadedAsync` nahezu identisch dupliziert. Die Element-Stabilitätswarte soll einmal zentral in `BlazorServerSync` implementiert und parametrisiert wiederverwendet werden.

## Usability-Befunde

- [ ] Der Dialogtext warnt vor der Mitstornierung „aller Buchungen ihrer Buchungsgruppe“, aber der Begriff „Buchungsgruppe“ kommt sonst nicht in der Oberfläche vor und die Detailkarte zeigt weder Gruppe noch Anzahl betroffener Buchungen. Der Text soll verständlicher formuliert oder die Anzahl über `MessageArgs` ergänzt werden.

## Lizenz-Unstimmigkeiten

Keine.

## Fehlgeschlagene Tests

Keine.
