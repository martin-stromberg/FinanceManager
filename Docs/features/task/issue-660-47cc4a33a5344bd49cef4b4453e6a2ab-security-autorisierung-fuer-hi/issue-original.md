Dieses Ereignis wurde durch eine Assignee-Zuweisung auf das überwachte Konto ausgelöst.

## Befund

Die Hilfeinhalte sind derzeit mutmaßlich anonym abrufbar: `HelpController` (`api/help`) trägt weder auf Controller- noch auf Endpoint-Ebene ein `[Authorize]`, und es ist keine Fallback-Policy mit `RequireAuthenticatedUser` konfiguriert. Die Inhalte sind statische Produktdokumentation und werden bereits integritäts- sowie sanitizing-geprüft ausgeliefert; ob ihre öffentliche Erreichbarkeit fachlich gewollt ist, ist jedoch nicht eindeutig als Sicherheitsentscheidung dokumentiert.

Zusätzlich existiert bei Attachments ein bewusst anonymer Downloadpfad: `GET api/attachments/{id}/download` ist mit `[AllowAnonymous]` versehen, obwohl der `AttachmentsController` insgesamt JWT-Authentifizierung verlangt. Der Endpoint prüft anschließend selbst:

- authentifizierte Benutzer erhalten nur eigene Attachments über den normalen Owner-Filter;
- anonyme Aufrufe benötigen ein Download-Token;
- GUIDs des `StandardSymbolCatalog` werden vorher auf statische, nicht benutzerbezogene Symbol-Assets unter `wwwroot` aufgelöst und sind bewusst öffentlich (bereits als globaler Datenpool in `Docs/development.md` dokumentiert).

Das Download-Token wird über den authentifizierten Endpoint `POST api/attachments/{id}/download-token` erzeugt. Es ist ein zustandsloses, per ASP.NET Core Data Protection geschütztes Token mit Attachment-ID, Owner-ID und Ablaufzeit. `validSeconds` wird auf 10 bis 3600 Sekunden begrenzt (Standard: 60). Das Token ist dadurch manipulationsgeschützt und zeitlich befristet, aber nicht einmalig und nicht aktiv widerrufbar; nach dem Löschen des Attachments schlägt der Download dennoch fehl, weil der Datensatz erneut geladen wird. Im aktuellen Repository wurde kein interner Aufrufer von `Attachments_CreateDownloadTokenAsync` gefunden — mögliche externe oder historische Nutzungen sind daher zu klären.

## Ziel

Für Hilfe- und Attachment-Endpunkte ist eine explizite Autorisierungsentscheidung getroffen worden (siehe Abschnitt „Fachliche Entscheidungen“). Sie soll nun dokumentiert, umgesetzt und durch Tests abgesichert werden. Dabei sind drei Fälle sauber zu trennen:

1. statische Hilfeinhalte (`api/help`),
2. benutzerbezogene Attachments,
3. öffentliche Standardsymbol-Assets des `StandardSymbolCatalog`.

Die Umsetzung soll unbeabsichtigte Informationspreisgabe verhindern, ohne die ausdrücklich freigegebene öffentliche Bereitstellung statischer Hilfe- oder Symbolinhalte unnötig zu brechen.

## Fachliche Entscheidungen

Die zuvor offenen Punkte wurden wie folgt beantwortet:

- [x] **Hilfe:** Hilfeinhalte dürfen ohne Benutzeranmeldung eingesehen werden. Die öffentliche Bereitstellung der statischen Produktdokumentation ist fachlich gewünscht.
- [x] **Token-Downloads:** Der Attachment-Download wird vollständig auf authentifizierte Downloads reduziert; anonyme tokenbasierte Downloads entfallen.
- [x] **Lebensdauer:** Die Standard-Lebensdauer von 60 Sekunden und die Obergrenze von 1 Stunde werden bestätigt.
- [x] **Widerruf/Mehrfachnutzung:** Ein zustandsloser, mehrfach nutzbarer Token bis zum Ablauf ist akzeptabel; ein zusätzliches Widerrufskonzept ist nicht erforderlich.
- [x] **Benutzerstatus:** Ein bestehender Download-Token muss bei Passwortänderung, Security-Stamp-Wechsel, Deaktivierung oder Löschung des Benutzers nicht ungültig werden.
- [x] **Standardsymbole:** Der bereits dokumentierte öffentliche `StandardSymbolCatalog` darf weiterhin ohne Authentifizierung ausgeliefert werden, weil ausschließlich statische, nicht benutzerbezogene Assets betroffen sind.

## Empfohlene Umsetzung

- [ ] Die getroffenen Entscheidungen zu allen drei Fällen in `Docs/development.md` oder einer verlinkten Sicherheits-/Betriebsdokumentation festhalten — inklusive Begründung, Schutzumfang und bewusst akzeptierten Restrisiken.
- [ ] **Hilfe öffentlich:** Die Entscheidung dokumentieren und idealerweise durch explizites `[AllowAnonymous]` sowie einen Attribut-/Zugriffstest sichtbar machen.
- [ ] **Attachment-Downloads ausschließlich authentifiziert:** Token-Erzeugung und anonymen Token-Zweig entfernen; API-Client, Dokumentation und Tests entsprechend bereinigen. Die bestätigten Token-Eigenschaften müssen nicht erweitert oder neu konzipiert werden, weil der anonyme Token-Pfad entfällt.
- [ ] Der öffentliche Standardsymbol-Pfad bleibt bestehen und wird von benutzerbezogenen Attachments klar abgegrenzt bzw. dokumentiert.
- [ ] Tests für erlaubte und verweigerte Zugriffe ergänzen bzw. anpassen. Mindestens abdecken: Hilfe anonym/authentifiziert; Attachment ohne Authentifizierung; authentifizierte Owner-/Fremdzugriffe; gelöschtes Attachment; öffentliches Standardsymbol; Entfernung bzw. Nichtverfügbarkeit des früheren anonymen Token-Zweigs.
- [ ] Die exakten Verweigerungsantworten festlegen und testen (z. B. bewusstes 404 zur Vermeidung von Informationslecks oder Challenge/401/403 durch Authentifizierung), statt sie implizit vom aktuellen Implementierungsdetail abhängen zu lassen.

## Akzeptanzkriterien

- [ ] Für Hilfeinhalte ist dokumentiert und nachvollziehbar begründet, dass sie anonym abrufbar bleiben; Implementierung und Tests entsprechen dieser Entscheidung.
- [ ] Benutzerbezogene Attachments sind ausschließlich nach erfolgreicher Authentifizierung und unter Einhaltung der Owner-Grenzen abrufbar; anonyme tokenbasierte Downloads sind entfernt.
- [ ] Endpoint, API-Client und Dokumentation für Download-Token sind konsistent bereinigt; normale authentifizierte Downloads funktionieren weiterhin.
- [ ] Der `StandardSymbolCatalog` ist von benutzerbezogenen Attachments klar abgegrenzt; seine öffentliche Exposition ist bestätigt dokumentiert.
- [ ] Unbeabsichtigte Informationspreisgabe ist ausgeschlossen: Kein benutzerbezogenes Attachment ist ohne erfolgreiche Authentifizierung abrufbar.
- [ ] Die gewählten Antwortcodes für erlaubte und verweigerte Zugriffe sind dokumentiert und durch Tests abgesichert.

## Review-Einordnung

Priorität: **niedrig**  
Aufwand: **XS**, sofern nur dokumentiert und attributiert wird; **S–M**, falls der anonyme Token-Download entfernt oder widerrufbar neu konzipiert wird  
Empfehlung: **S-6**

## Kontext

Befund aus dem Architektur- & Sicherheitsreview 2026-12 (#635, PR #648). Detailherleitung und Evidenz: `Docs/maintenance/architecture-security-review-2026-12.md` (insbesondere B-6 und Empfehlung S-6). Falls der Review-PR beim Bearbeitungszeitpunkt noch nicht gemergt ist, ist die Datei im Branch von PR #648 zu lesen.


<!-- softwareschmiede:action:7f4ddc84-0e32-4f72-a8f7-63e2aa2635c1 -->