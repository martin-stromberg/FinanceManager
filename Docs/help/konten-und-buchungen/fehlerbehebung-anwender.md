← [Zurück zur Übersicht](index.md)

# Konten und Buchungen — Fehlerbehebung für Anwender

## „Stornieren“ ist vorübergehend nicht verfügbar

**Symptom:** Auf der Karte einer Buchung ist die Aktion „Stornieren“ deaktiviert.

**Ursache:** Es ist noch keine Buchung geladen oder es läuft bereits eine Prüfung beziehungsweise Stornierung. Das ist nur ein vorübergehender Zustand. Bereits stornierte Buchungen und Gegenbuchungen sperren die Aktion dagegen nicht dauerhaft; sie bleiben aktiv und erklären beim Klick den Ablehnungsgrund.

**Lösung:**
1. Einen Moment warten, bis die Karte vollständig geladen ist beziehungsweise der laufende Vorgang abgeschlossen ist.
2. Bleibt die Aktion ungewöhnlich lange gesperrt, die Karte neu laden und den Vorgang danach erneut prüfen.

## Die Buchung oder ein Teil ihrer Gruppe wurde bereits storniert

**Symptom:** Nach „Stornieren“ erscheint sofort eine verständliche Meldung, dass die Buchung bereits storniert wurde, selbst eine Stornobuchung ist beziehungsweise ein Teil der zusammengehörenden Buchungen bereits storniert wurde. Es erscheint keine Bestätigungsabfrage.

**Ursache:** Diese Zustände dürfen nicht erneut storniert werden. Eine Stornierung gilt außerdem immer für die gesamte zusammengehörende Buchungsgruppe; bereits teilweise stornierte Gruppen werden daher vollständig abgelehnt. Die Aktion bleibt bewusst aktiv, damit dieser Grund direkt beim Klick erklärt werden kann.

**Lösung:**
1. In der Postenliste die Spalte „Storno“ prüfen: Ein Häkchen kennzeichnet eine Gegenbuchung, ein waagerechter Strich eine bereits stornierte Originalbuchung.
2. Bei einer bereits stornierten Buchung im Verwendungszweck nach dem Zusatz „REVERSAL“ suchen, um die zugehörige Gegenbuchung zu finden und ihre Wirkung nachzuvollziehen.

## Der Buchung fehlt ein Bankkonto für die Abwicklung

**Symptom:** Nach „Stornieren“ erscheint sofort eine verständliche Meldung, dass die Buchung nicht storniert werden kann, weil ihr kein Bankkonto für die Abwicklung zugeordnet ist. Es erscheint keine Bestätigungsabfrage.

**Ursache:** Die Stornierung erzeugt zur Abstimmung einen Kontoauszugsentwurf auf einer Bankbuchung. Bei Buchungsgruppen ohne Bankbuchung — etwa einer einzeln stehenden Istmeldung eines Sparplans ohne Kontobewegung — fehlt diese Grundlage.

**Lösung:**
1. Prüfen, ob der Vorgang tatsächlich ohne Kontobewegung erzeugt wurde.
2. Die Buchung nicht erneut stornieren; der Bestand wurde nicht verändert.
3. Wenn der Vorgang fachlich korrigiert werden muss, den Administrator oder Betreiber mit dem Zeitpunkt und dem Verwendungszweck der Buchung kontaktieren.

## Konflikt mit einer gleichzeitigen Datenbankänderung

**Symptom:** Nach der bestätigten Stornierung erscheint „Die Aktion stand in Konflikt mit einer gleichzeitigen Datenbankänderung und kann wiederholt werden.“

**Ursache:** Die Datenbank war zum Ausführungszeitpunkt vorübergehend durch eine andere Schreibänderung belegt. Die Stornierung wurde deshalb nicht teilweise ausgeführt, sondern vollständig verworfen. Buchungen, Kontosalden und Auswertungssummen bleiben konsistent unverändert.

**Lösung:**
1. Einen kurzen Moment warten.
2. Die Buchungskarte neu laden und prüfen, ob die Buchung weiterhin nicht storniert ist.
3. Die Stornierung danach erneut ausführen. Tritt dieselbe Konfliktmeldung wiederholt auf, den Vorgang später erneut versuchen oder den Administrator beziehungsweise Betreiber kontaktieren.

> **Wichtig:** Diese wiederholbare Konfliktmeldung ist nicht dasselbe wie „bereits storniert“. „Bereits storniert“ ist eine Endlage; dann darf die Aktion nicht erneut ausgeführt werden.

## Nach der Bestätigung bereits storniert oder gleichzeitig ausgeführt

**Symptom:** Die Stornierung wurde bestätigt, danach besagt die Fehlermeldung aber, dass die Buchung bereits storniert wurde.

**Ursache:** Die Aktion wurde aus mehreren geöffneten Ansichten ausgelöst oder zwei Stornierungen liefen nahezu gleichzeitig. Die erste Klickprüfung war noch erfolgreich; vor der Ausführung hat jedoch bereits eine andere Stornierung gewonnen. Nur eine davon kann erfolgreich sein.

**Lösung:**
1. Die Buchungsliste oder die Buchungskarte neu laden.
2. In der Spalte „Storno“ beziehungsweise im Verwendungszweck mit dem Zusatz „REVERSAL“ prüfen, ob bereits eine Gegenbuchung existiert. Ist das der Fall, ist keine weitere Aktion nötig.

## Buchung nicht gefunden oder nicht eindeutig prüfbar

**Symptom:** Die Stornierung wird mit der allgemeinen Meldung abgelehnt, dass die Buchung derzeit nicht storniert werden kann — ohne konkreten Grund. Bei einem KI-Zugang kann stattdessen einheitlich „nicht gefunden“ gemeldet werden.

**Ursache:** Fehlende, fremde und nicht vollständig verifizierbare Buchungen werden bewusst gleich behandelt. Aus Sicherheitsgründen ist öffentlich nicht unterscheidbar, ob die Buchung nicht existiert, einem anderen Benutzer gehört, nicht von der verwendeten Zugangsberechtigung abgedeckt ist oder ob ihre Buchungsgruppe nicht vollständig geprüft werden konnte. Die konkrete Besitz- oder Integritätsursache wird nur administrativ diagnostiziert. Auch eine vorübergehend gestörte Prüfung kann zur allgemeinen Meldung führen.

**Lösung:**
1. Prüfen, ob die richtige Buchung geöffnet wurde und ob das eigene Benutzerkonto verwendet wird.
2. Die Karte einmal neu laden und es danach erneut versuchen, falls die Buchung nachweislich eigen und noch nicht storniert ist.
3. Bei einem KI-Zugang die Berechtigungen dieses Zugangs prüfen oder den Administrator beziehungsweise Eigentümer des Zugangs kontaktieren.
4. Bleibt die Meldung bestehen, den Administrator oder Betreiber kontaktieren und die angezeigte Buchung sowie den Zeitpunkt der Meldung nennen — die Unterscheidung der Ursache ist administrativ.

**Hinweis für Administratoren:** Fremde Buchungen, nicht vollständig ermittelbare Besitzer und widersprüchliche Besitzer in der Buchungsgruppe sind öffentlich bewusst nicht unterscheidbar und werden gemeinsam mit „nicht gefunden“ beziehungsweise einer allgemeinen Ablehnung normalisiert. In diesem Fall wird nichts geändert; die Aktion sollte nicht wiederholt ausgeführt werden, bevor die Ursache administrativ geklärt ist.

## Die Schaltfläche „Kontoauszug“ fehlt auf der Gegenbuchung

**Symptom:** Nach dem erneuten oder späteren Öffnen einer Stornobuchung ist keine Schaltfläche „Kontoauszug“ in der Gruppe „Verknüpfte Informationen“ sichtbar.

**Ursache:** Die Schaltfläche ist bewusst nur unmittelbar nach der erfolgreichen Stornierung verfügbar — beziehungsweise solange dieselbe gültige Adresse dieser Gegenbuchung erneut geladen wird. Sie ist keine dauerhafte Eigenschaft der Buchung. Beim späteren direkten Öffnen ohne diese Angabe — oder mit einer ungültig veränderten Angabe in der Adresse — wird sie ausgeblendet; das ist kein Fehler und bedeutet nicht, dass der Kontoauszug verloren ist.

**Lösung:**
1. Unmittelbar nach einer Stornierung die Schaltfläche direkt auf der geöffneten Gegenbuchung verwenden.
2. Ist der direkte Übergang bereits verlassen, den offenen Kontoauszug über den Bereich der Kontoauszüge suchen und dort die ursprüngliche Buchung verwerfen oder neu zuordnen und erneut buchen.

## Statistik konnte nicht geladen werden

**Symptom:** In der Kontenübersicht zeigt die Statistik-Kachel „Statistik konnte nicht geladen werden.“ und daneben die Schaltfläche „Erneut laden“.

**Ursache:** Die Summen und Verteilungen konnten nicht vollständig vom Server übernommen werden. Die Kontenliste selbst ist davon nicht automatisch ungültig; interne Serverdetails werden in der Kachel bewusst nicht angezeigt.

**Lösung:**
1. „Erneut laden“ wählen.
2. Bleibt die Meldung bestehen, die Seite neu laden und es später erneut versuchen.
3. Tritt der Fehler wiederholt auf, den Administrator beziehungsweise Betreiber mit Zeitpunkt der Meldung kontaktieren.

## Wann Hilfe nötig ist

Der Administrator oder Betreiber sollte kontaktiert werden, wenn eine vorhandene eigene Buchung trotz passender Bankbuchung nicht storniert werden kann, wenn die einheitliche „nicht gefunden“-Meldung bei einer nachweislich eigenen Buchung bestehen bleibt, wenn unklar ist, ob eine Gegenbuchung bereits entstanden ist oder wenn die Kontostatistik auch nach wiederholtem Laden nicht verfügbar ist. Bei abgelehnten Stornierungen bleibt der Buchungsbestand unverändert.
