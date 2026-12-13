# Hinweislinks im Kontoauszug berücksichtigen PathBase nicht

## Kontext / Ausgangslage

Bei der Prüfung eines nicht vorläufigen Kontoauszugs kann ein Hinweis erscheinen, dass vorläufige Buchungen für das betroffene Konto beim Buchen des neuen Kontoauszugs storniert werden. Im Hinweis-Panel wird zusätzlich ein Link auf die Liste der betroffenen vorläufigen Buchungen angeboten.

Die Anwendung kann hinter einem Reverse-Proxy unter einem Unterverzeichnis bereitgestellt werden (Beispiel: `https://server/finance`); der Unterpfad wird über `PathBase`/`basePath` konfiguriert.

## Ist-Verhalten

Der Link im Hinweis-Panel berücksichtigt den konfigurierten `PathBase`/`basePath` nicht. Er wird root-absolut ohne den Anwendungsunterpfad ausgegeben und vom Browser gegen die Domain-Wurzel aufgelöst. In einer Installation unter einem Unterverzeichnis funktioniert der Link daher nicht.

Beispiel:

- tatsächlich erzeugter Link: `https://myserver/list/postings/account/115eeb34-ad2f-4423-9838-cf63237c20ae?...`
- erwarteter Link: `https://myserver/finance/list/postings/account/115eeb34-ad2f-4423-9838-cf63237c20ae?...`

## Soll-Verhalten

Der Link enthält den korrekten anwendungsrelativen Pfad einschließlich des konfigurierten Unterpfads und öffnet die zugehörige Buchungsliste zuverlässig:

- Bei Hosting unter `/finance` wird `/finance/list/postings/account/{accountId}` erreicht.
- Bei Hosting ohne Unterpfad bleibt `/list/postings/account/{accountId}` weiterhin funktionsfähig.
- Der vorhandene `back`-Parameter bzw. sonstige Query-Parameter bleiben korrekt erhalten und führen ebenfalls innerhalb der Anwendung.

## Fachlicher Scope

- Der Fehler betrifft ausschließlich die Navigation über den Hinweislink.
- Die fachliche Prüfung und die Stornierung vorläufiger Buchungen selbst sind nicht Teil dieses Fehlers.
- Die Anzeige der Warnung sowie der fachliche Buchungs- und Stornierungsprozess bleiben unverändert.

## Technische Hinweise aus der Anforderung

- Der Hinweis wird aktuell serverseitig mit einem eingebetteten Pfad `/list/postings/account/{accountId}` erzeugt und im Validierungspanel als `href` verwendet.
- Wegen des führenden Schrägstrichs ist dieser Pfad root-absolut und ignoriert `<base href>` bzw. den konfigurierten `PathBase`.
- Für interne Links ist daher eine anwendungsrelative Auflösung bzw. eine strukturierte Übergabe des Linkziels zu prüfen.

## Akzeptanzkriterien

- Der Link im Hinweis-Panel funktioniert bei Hosting mit `PathBase`/Unterpfad und bleibt innerhalb der FinanceManager-Anwendung.
- Das Verhalten bei Hosting ohne Unterpfad ändert sich nicht.
- Die Anzeige der Warnung sowie der fachliche Buchungs- und Stornierungsprozess bleiben unverändert.
- Interne Ziele werden nicht root-absolut ausgegeben; Query-Parameter werden korrekt zusammengesetzt und kodiert.
- Eine geeignete Regressionssicherung verhindert, dass dieser Hinweislink erneut root-absolut erzeugt wird.

## Voraussetzungen / Reproduktion

### Voraussetzungen

- FinanceManager läuft hinter einem Reverse-Proxy unter einem Unterpfad, im Beispiel `/finance`.
- Es existiert ein Bankkonto mit vorläufigen Buchungen.
- Es wird ein weiterer, nicht vorläufiger Kontoauszug für dasselbe Konto geprüft.

### Schritte zur Reproduktion

1. Ein Bankkonto anlegen oder auswählen.
2. Einen Kontoauszug für vorläufige Buchungen des Bankkontos anlegen.
3. Vorläufige Buchungen im erstellten Kontoauszug eintragen.
4. Diesen Kontoauszug mit den vorläufigen Buchungen buchen.
5. Einen weiteren Kontoauszug für reelle Buchungen anlegen oder einlesen.
6. Die Prüfung des Kontoauszugs mit den reellen Buchungen aufrufen.

Ergebnis: Der Hinweistext mit dem Link zu den vorläufigen Buchungen wird angezeigt.

### Umgebung

- OS: Windows
- Browser: Edge
- Bereitstellung: Reverse-Proxy mit Anwendungseinbindung unter einem Unterverzeichnis (Beispiel: `/finance`)
- Betroffene FinanceManager-Version: offen

### Screenshot

Im Hinweis-Panel des Kontoauszugs nach Aufruf der Prüfung ist der betroffene Link sichtbar (Screenshot in der Originalanforderung: `https://github.com/user-attachments/assets/e2b4a37a-bb57-4ea3-9483-3d0fe19fa502`).

## Offene Punkte (explizit in der Anforderung genannt)

- Betroffene Version bzw. Commit-Stand ist nicht angegeben.
- Die genaue Reverse-Proxy-/`PathBase`-Konfiguration ist nicht dokumentiert; das Beispiel verwendet `/finance`.
- Der Titel spricht von „Hinweislinks" im Plural. Zu klären ist, ob neben dem Hinweis auf stornierte vorläufige Buchungen weitere Validierungshinweise betroffen sind oder ob dieser eine Link stellvertretend gemeint ist.
- Das Linkziel ist aktuell die Buchungsliste des Kontos, nicht eine einzelne vorläufige Buchung. Zu klären ist, ob das fachlich so beabsichtigt ist.
- Zu prüfen ist, ob API- oder MCP-Konsumenten den bisherigen Formattyp der Validierungsnachricht auswerten und dadurch Kompatibilitätsanforderungen bestehen.
