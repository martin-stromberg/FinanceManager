← [Zurück zur Übersicht](index.md)

# Konten und Buchungen — Fehlerbehebung für Anwender

## „Stornieren“ ist nicht verfügbar

**Symptom:** Auf der Karte einer Buchung ist die Aktion „Stornieren“ deaktiviert.

**Ursache:** Die Buchung wurde bereits storniert oder ist selbst eine Gegenbuchung. Beide Zustände dürfen nicht erneut storniert werden.

**Lösung:**
1. In der Postenliste die Spalte „Storno“ prüfen: Ein Häkchen kennzeichnet eine Gegenbuchung, ein waagerechter Strich eine bereits stornierte Originalbuchung.
2. Bei einer bereits stornierten Buchung im Verwendungszweck nach dem Zusatz „REVERSAL“ suchen, um die zugehörige Gegenbuchung zu finden und ihre Wirkung nachzuvollziehen.

## Die Buchungsgruppe enthält keine Bankbuchung

**Symptom:** Nach „Stornieren“ erscheint eine Fehlermeldung mit dem Hinweis, dass die Buchungsgruppe keine Bankbuchung mit Konto als Grundlage enthält.

**Ursache:** Die Stornierung erzeugt zur Abstimmung einen Kontoauszugsentwurf auf einer Bankbuchung. Bei Buchungsgruppen ohne Bankbuchung — etwa einer einzeln stehenden Istmeldung eines Sparplans ohne Kontobewegung — fehlt diese Grundlage.

**Lösung:**
1. Prüfen, ob der Vorgang tatsächlich ohne Kontobewegung erzeugt wurde.
2. Die Buchung nicht erneut stornieren; der Bestand wurde nicht verändert.
3. Wenn der Vorgang fachlich korrigiert werden muss, den Administrator oder Betreiber mit dem Zeitpunkt und dem Verwendungszweck der Buchung kontaktieren.

## Bereits storniert oder gleichzeitig mehrfach ausgeführt

**Symptom:** Die Fehlermeldung besagt, dass die Buchung bereits storniert wurde.

**Ursache:** Die Aktion wurde wiederholt ausgelöst oder zwei Stornierungen liefen nahezu gleichzeitig. Nur eine davon kann erfolgreich sein.

**Lösung:**
1. Die Buchungsliste oder die Buchungskarte neu laden.
2. In der Spalte „Storno“ beziehungsweise im Verwendungszweck mit dem Zusatz „REVERSAL“ prüfen, ob bereits eine Gegenbuchung existiert. Ist das der Fall, ist keine weitere Aktion nötig.

## Buchung nicht gefunden oder nicht eindeutig prüfbar

**Symptom:** Die Stornierung wird mit einer allgemeinen Meldung abgelehnt, die besagt, dass die Buchung nicht gefunden wurde beziehungsweise nicht storniert werden kann — ohne konkreten Grund. Bei einem KI-Zugang (MCP) lautet die Antwort einheitlich „nicht gefunden“ (`found: false` beziehungsweise die entsprechende Fehlermeldung).

**Ursache:** Fehlende, fremde und nicht vollständig verifizierbare Buchungen werden bewusst gleich behandelt. Aus Sicherheitsgründen ist öffentlich nicht unterscheidbar, ob die Buchung nicht existiert, einem anderen Benutzer gehört, nicht von der verwendeten Zugangsberechtigung abgedeckt ist oder ob ihre Buchungsgruppe nicht vollständig geprüft werden konnte. Die konkrete Besitz- oder Integritätsursache wird nur serverseitig beziehungsweise administrativ diagnostiziert.

**Lösung:**
1. Prüfen, ob die richtige Buchung geöffnet wurde und ob das eigene Benutzerkonto verwendet wird.
2. Bei einem KI-Zugang die Berechtigungen dieses Zugangs prüfen oder den Administrator beziehungsweise Eigentümer des Zugangs kontaktieren.
3. Bleibt die Meldung bestehen, den Administrator oder Betreiber kontaktieren und die angezeigte Buchung sowie den Zeitpunkt der Meldung nennen — die Unterscheidung der Ursache ist administrativ.

**Hinweis für Administratoren:** Die internen Diagnosezustände `NotAuthorized` (fremde Buchung), `OwnerNotResolvable` (Besitzer nicht vollständig ermittelbar) und `InconsistentOwners` (widersprüchliche Besitzer in der Buchungsgruppe) sind in der öffentlichen API und im MCP-Zugang bewusst nicht unterscheidbar und werden gemeinsam mit „nicht gefunden“ normalisiert. In diesem Fall wird nichts geändert; die Aktion sollte nicht wiederholt ausgeführt werden, bevor die Ursache serverseitig geklärt ist.

## Wann Hilfe nötig ist

Der Administrator oder Betreiber sollte kontaktiert werden, wenn eine vorhandene eigene Buchung trotz passender Bankbuchung nicht storniert werden kann, wenn die einheitliche „nicht gefunden“-Meldung bei einer nachweislich eigenen Buchung bestehen bleibt oder wenn unklar ist, ob eine Gegenbuchung bereits entstanden ist. Bei abgelehnten Stornierungen bleibt der Buchungsbestand unverändert.
