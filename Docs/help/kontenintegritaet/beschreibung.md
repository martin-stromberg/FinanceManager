← [Zurück zur Übersicht](index.md)

# Kontenintegrität — Beschreibung

## Zweck

Die Anwendung führt für jedes Bankkonto neben den einzelnen Buchungen auch vorberechnete Summen und den aktuellen Kontostand. Damit sich der Anwender jederzeit auf diese Werte verlassen kann, überwacht die Anwendung ihre Übereinstimmung selbsttätig — als Frühwarnsystem für den Fall, dass gespeicherte Werte und Buchungen einmal auseinanderlaufen sollten. Zwei Hintergrundfunktionen arbeiten dabei zusammen:

- Der **einmalige Kontenabgleich** läuft ein einziges Mal nach der Einführung dieser Programmversion im Hintergrund. Er prüft jedes Konto des Bestands, berichtigt gegebenenfalls abweichende Kontostände und vorberechnete Summen auf den aus den Buchungen berechneten Wert und legt für jedes Konto einen nachlesbaren Protokolleintrag an.
- Der **Integritätsmonitor** prüft danach dauerhaft — erstmals wenige Minuten nach dem Anwendungsstart und anschließend etwa stündlich —, ob Kontostände und vorberechnete Summen weiterhin zu den Buchungen passen. Er meldet Abweichungen, verändert aber niemals Daten.

## Funktionsweise

### Der einmalige Kontenabgleich nach dem Update

Beim ersten Start der Anwendung nach dem Update wird der Abgleich automatisch vorbereitet und im Hintergrund ausgeführt. Der Start der Anwendung wird dadurch **nicht verzögert** — der Anwender kann sofort weiterarbeiten, während der Abgleich Konto für Konto prüft. Für jedes Konto wird zuerst der bisherige Stand gesichert und erst danach eine etwaige Berichtigung vorgenommen. Der Abgleich:

- vergleicht den gespeicherten Kontostand mit der Summe aller Buchungen des Kontos,
- berichtigt den Kontostand auf den berechneten Wert, falls er abweicht,
- berichtigt vorberechnete Summenwerte (Periodenwerte), die von den Buchungen abweichen,
- protokolliert für jedes Konto den alten Wert, den neuen Wert und die Differenz — auch dann, wenn keine Abweichung gefunden wurde.

Wird die Anwendung während des Abgleichs beendet oder der Vorgang durch einen technischen Fehler unterbrochen, wird er beim nächsten Anwendungsstart automatisch fortgesetzt. Bereits abgearbeitete Konten werden nicht erneut verarbeitet.

Nach Abschluss erscheint auf der Startseite der Hinweis **„Kontenabgleich abgeschlossen“**. Er nennt die Anzahl geprüfter Konten sowie die Anzahl berichtigter Kontostände und Periodenwerte — keine Beträge und keine Kontonamen. Über die Schaltfläche **„Öffnen“** gelangt der Anwender direkt zum Abgleichsprotokoll.

### Das Abgleichsprotokoll

Das Abgleichsprotokoll ist eine reine Leseansicht und über die Kontenübersicht erreichbar: Im Menüband der Kontenliste steht in der Gruppe „Verknüpfte Informationen“ die Aktion **„Abgleichsprotokoll“**. Die Liste zeigt je Konto:

- den Kontonamen,
- den alten Kontostand (vor dem Abgleich),
- den neuen Kontostand (nach dem Abgleich),
- die Differenz,
- die Anzahl berichtigter Periodenwerte,
- Status und Zeitpunkt.

Konten mit Abweichungen stehen dabei oben. Eine Zusammenfassung über der Liste nennt den Laufstatus und die Gesamtanzahlen und weist darauf hin, dass die gezeigten Werte zum Zeitpunkt der Erfassung gelten — spätere Buchungen verändern das Protokoll nicht mehr. Ein Klick auf eine Zeile öffnet die Detailansicht mit den berichtigten Periodenwerten dieses Kontos. War nichts zu berichtigen, steht dort „Keine Periodenwerte berichtigt“. Wurde für den Benutzer kein Abgleich benötigt (etwa bei einem nach dem Update neu angelegten Benutzerkonto), erklärt die Ansicht das ausdrücklich.

Einzelne Werte können im Protokoll als **„nicht lesbar“** oder **„nicht abgleichbar“** erscheinen: „nicht lesbar“ bedeutet, dass ein gespeicherter Wert beschädigt war und durch den berechneten Wert ersetzt wurde; „nicht abgleichbar“ bedeutet, dass eine Buchung des Kontos nicht gelesen werden konnte und das Konto deshalb unverändert blieb — in diesem Fall empfiehlt die Anwendung die Wiederherstellung einer Sicherungsdatei (Einstellungen → Abschnitt „Sicherung“).

Das Protokoll bleibt dauerhaft erhalten, ist Bestandteil der Datensicherung und wird bei einer Wiederherstellung nicht gelöscht. Es ist ausschließlich für den Kontobesitzer sichtbar — auch Administratoren haben keinen Einblick in Beträge und Kontonamen anderer Benutzer.

### Der Integritätsmonitor

Nach Abschluss des Abgleichs übernimmt der Integritätsmonitor die laufende Überwachung. Er vergleicht im Hintergrund regelmäßig für jedes Konto den gespeicherten Kontostand und die vorberechneten Summen mit den tatsächlichen Buchungen. Seine wichtigste Eigenschaft: **Er meldet nur, er verändert nichts.** Ohne Befund bleibt er vollständig unsichtbar — es gibt keine regelmäßigen „Alles in Ordnung“-Meldungen.

Findet der Monitor eine Abweichung, erscheint auf der Startseite des Kontobesitzers der Hinweis **„Kontenintegrität abweichend“** mit dem Kontonamen, der Höhe der Abweichung und der Anzahl abweichender Periodenwerte. Über „Öffnen“ gelangt der Anwender direkt zum betroffenen Konto. Damit ein einmal erkannter Fehler nicht untergeht, wiederholt sich der Hinweis frühestens nach 24 Stunden; ändert sich der Befund, erscheint sofort ein neuer Hinweis.

### Störung des Monitors (nur für Administratoren)

Die Anwendung überwacht den Monitor selbst: Bleibt eine erfolgreiche Prüfung ungewöhnlich lange aus (mehr als etwa 75 Minuten), erhalten aktive Administratoren den Hinweis **„Integritätsmonitor gestört“** mit der Aufforderung, den Betrieb der Anwendung zu prüfen. Dieser Hinweis enthält bewusst keine Finanzdaten — weder Kontonamen noch Beträge oder Benutzerbezüge.

## Was der Anwender tun muss — und was nicht

- **Einrichtung:** keine. Abgleich und Monitor arbeiten vollautomatisch und lassen sich nicht ein- oder ausschalten.
- **Während des Abgleichs:** normal weiterarbeiten. Buchungen, Importe und Sicherungen sind weiterhin möglich; die Anwendung ordnet sie dem Abgleich automatisch unter.
- **Bei Hinweisen:** die Hinweise ernst nehmen, aber nicht in Hektik verfallen — siehe [Ablauf für Anwender](ablauf-anwender.md) und [Fehlerbehebung](fehlerbehebung-anwender.md).

## Einschränkungen

- Der Integritätsmonitor ist reine Frühwarnung: Er korrigiert keine Daten und startet keinerlei Reparatur. Die Berichtigung von Abweichungen obliegt dem Anwender (in der Regel über die Wiederherstellung einer Sicherung oder eine Kontaktaufnahme mit dem Support).
- Der einmalige Abgleich ist nicht wiederholbar und nicht abschaltbar. Ein nachträglich neu angelegtes Konto oder ein neuer Benutzer durchläuft ihn nicht — diese Konten werden direkt vom Monitor überwacht.
- Die Benachrichtigungen erscheinen ausschließlich in der Anwendung auf der Startseite; es gibt keinen E-Mail- oder Push-Versand.
- Beträge und Kontonamen erscheinen nur in Hinweisen an den jeweiligen Kontobesitzer und im Abgleichsprotokoll des Besitzers.
