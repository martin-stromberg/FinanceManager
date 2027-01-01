← [Zurück zur Übersicht](index.md)

# Kontenintegrität — Fehlerbehebung für Anwender

## „Kontenabgleich unterbrochen“

**Symptom:** Auf der Startseite erscheint der Hinweis „Kontenabgleich unterbrochen“ — der einmalige Abgleich wurde beendet, bevor alle Konten verarbeitet waren.

**Ursache:** Die Anwendung wurde während des Abgleichs beendet, etwa durch einen Neustart des Servers oder das Schließen des Programms. Das ist kein Datenverlust: Bereits verarbeitete Konten bleiben verarbeitet, und keine Buchung geht verloren.

**Lösung:**
1. Nichts unternehmen — beim nächsten Anwendungsstart wird der Abgleich automatisch fortgesetzt; bereits protokollierte Konten werden nicht erneut verarbeitet.
2. Nach dem nächsten Start einige Minuten warten und die Startseite auf den Hinweis „Kontenabgleich abgeschlossen“ prüfen.

## „Kontenabgleich fehlgeschlagen“

**Symptom:** Der Hinweis „Kontenabgleich fehlgeschlagen“ erscheint, gegebenenfalls mit einem technischen Fehlercode oder dem Hinweis auf nicht abgleichbare Konten.

**Ursache:** Ein technischer Fehler — etwa eine dauerhaft gesperrte oder beschädigte Datenbankdatei oder ein unlesbarer gespeicherter Wert — hat den Abschluss verhindert. Bereits berichtigte Konten bleiben berichtigt; der Fehler bedeutet nicht, dass Daten verloren sind.

**Lösung:**
1. Die Anwendung neu starten — der Abgleich wird automatisch erneut angestoßen und setzt dort fort, wo er aufgehört hat.
2. Nennt der Hinweis einen Ausweg zur Wiederherstellung: Eine Sicherungsdatei aus der Zeit vor dem Fehler wiederherstellen (Einstellungen → Abschnitt „Sicherung“). Die Wiederherstellung ersetzt die unlesbaren gespeicherten Werte, und der Abgleich wird danach erneut ausgeführt.
3. Bleibt der Fehler auch nach einem Neustart bestehen, den genannten Fehlercode notieren und den Support kontaktieren.

## Warnung „Eine Wiederherstellung wurde unterbrochen“

**Symptom:** Der Abschlusshinweis des Abgleichs oder das Abgleichsprotokoll enthält den Warnhinweis, dass eine Wiederherstellung unterbrochen wurde und möglicherweise unvollständig ist.

**Ursache:** Eine Wiederherstellung aus einer Sicherungsdatei wurde mitten im Vorgang beendet — etwa durch einen Neustart. Der Abgleich hat die verbliebenen Werte zwar nachweisbar abgeglichen, kann aber keine fehlenden Buchungen ergänzen.

**Lösung:**
1. Die Konten und Buchungen auf Vollständigkeit prüfen.
2. Die Wiederherstellung in den Einstellungen im Abschnitt „Sicherung“ erneut ausführen — sie kann beliebig wiederholt werden.

## „Kontenintegrität abweichend“ — wiederholt

**Symptom:** Der Hinweis „Kontenintegrität abweichend“ erscheint für dasselbe Konto erneut, etwa am nächsten Tag.

**Ursache:** Dieselbe Abweichung besteht weiterhin — der Monitor wiederholt einen unveränderten Befund frühestens nach 24 Stunden, damit er nicht untergeht. Ein geänderter Befund wird dagegen sofort erneut gemeldet. Der Monitor selbst behebt die Abweichung nicht.

**Lösung:**
1. Über „Öffnen“ das Konto aufrufen und den Kontostand gegen die Buchungen prüfen.
2. Prüfen, ob parallel ein Neuaufbau der Auswertungsdaten, eine Wiederherstellung oder ein größerer Import läuft oder lief — dann kann sich der Befund nach deren Abschluss von selbst erledigen.
3. Besteht die Abweichung ohne erkennbaren Grund fort, eine aktuelle Sicherung erstellen und den Support mit Angabe von Konto und Abweichungshöhe kontaktieren.

## „Integritätsmonitor gestört“ (nur Administratoren)

**Symptom:** Administratoren erhalten den Hinweis „Integritätsmonitor gestört“ mit dem Zeitpunkt der letzten erfolgreichen Prüfung.

**Ursache:** Der Monitor hat seit mehr als etwa 75 Minuten keine erfolgreiche Prüfung abgeschlossen. Das kann an einem ausgefallenen oder blockierten Hintergrunddienst der Anwendung liegen — die eigentlichen Finanzdaten sind davon nicht betroffen, aber die Frühwarnung ist derzeit nicht aktiv.

**Lösung:**
1. Die Anwendung neu starten; etwa zwei Minuten nach dem Start läuft die erste Prüfung.
2. Einige Zeit warten und prüfen, ob weitere Störungshinweise ausbleiben — der nächste erfolgreiche Prüflauf beendet den Ausfall automatisch.
3. Kehrt der Hinweis wieder, die Serverprotokolle prüfen und den Betreiber der Installation oder den Support einbeziehen.

## Einzelne Werte im Protokoll stehen auf „nicht lesbar“ oder „nicht abgleichbar“

**Symptom:** Im Abgleichsprotokoll erscheinen einzelne Werte als „nicht lesbar“ oder ein Konto als „nicht abgleichbar“.

**Ursache:** „Nicht lesbar“ bedeutet, dass ein gespeicherter Wert beschädigt war; er wurde durch den aus den Buchungen berechneten Wert ersetzt. „Nicht abgleichbar“ bedeutet, dass eine Buchung des Kontos nicht gelesen werden konnte — dieses Konto wurde aus Sicherheitsgründen nicht verändert.

**Lösung:**
1. Bei „nicht lesbar“ ist keine Aktion erforderlich — der Wert wurde bereits berichtigt und der Vorgang ist im Protokoll nachvollziehbar.
2. Bei „nicht abgleichbar“ eine Sicherungsdatei aus der Zeit vor dem Fehler wiederherstellen (Einstellungen → Abschnitt „Sicherung“); danach wird der Abgleich für dieses Konto erneut ausgeführt.
