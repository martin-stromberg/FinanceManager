# Inventar: Bestehende Dokumentation und möglicher Entscheidungsort

## 1. Bestehende sicherheitsrelevante Dokumentation

| Datei | Aktueller Inhalt | CSP-Bezug | Lücke für Issue #653 |
|---|---|---|---|
| `Docs/help/systemverwaltung-und-setup/business-rules.md` | Business Rules für Betrieb/Security | Zeilen 104-112 beschreiben, dass jeder Request den Header-Block durchläuft, die globalen Header aus `SecurityHeadersPolicy`, die Hilfe-Ersetzung und den bewussten Verzicht auf `upgrade-insecure-requests` | beschreibt den Ist-Zustand nur allgemein; kein Entscheidungsrecord zu `'unsafe-inline'`, kein Restrisiko, kein Neubewertungstermin |
| `Docs/help/systemverwaltung-und-setup/sicherheit-help.md` | Hilfe-Markdown-Sicherheit | Zeilen 49-63 dokumentieren die restriktive Hilfe-CSP ohne Inline-Skripte/-Styles; Zeilen 65-75 beschreiben SHA-256-Manifest | betrifft nur Hilfe-Surface; keine Aussage zur normalen interaktiven Blazor-Surface |
| `Docs/maintenance/mstools-web-blazor-integration.md` | Einbindung und Updateprozess des LoadingBar-Pakets | Zeilen 64-74 beschreiben Rendering von `<LoadingBar />`; Zeilen 96-117 den Paket-Updateprozess | beschreibt nicht, dass die Komponente derzeit ein `<style>`-Element und ein `style`-Attribut rendert; für CSP-Umbau zu ergänzen, falls Paket geändert wird |
| `Docs/maintenance/dependency-upgrade-process.md` | Dependency-/Upgrade-Prozess | kein direkter CSP-Bezug | möglicher Ort für wiederkehrende Neubewertung, aber nicht als eigentlicher Security-Decision-Record etabliert |
| `Docs/maintenance/help-content-publishing.md` | Help-Publishing-Prozess | indirekt über Hilfe-Integrität | nicht relevant für globale CSP |

## 2. Beobachteter Dokumentationszustand

- Es existiert aktuell **kein Security-Decision-Record** unter `Docs/maintenance/`; das Verzeichnis enthält nur `dependency-upgrade-process.md`, `help-content-publishing.md` und `mstools-web-blazor-integration.md`.
- `business-rules.md` ist bereits der benutzer-/betreiberseitige Ort für verbindliche Security-/Betriebsregeln und erwähnt die CSP. Er eignet sich für eine kurze verbindliche Betriebsregel, aber nicht allein für eine tiefgehende technische Risikoabwägung.
- `sicherheit-help.md` ist ein gutes Vorbild: Die Hilfe-CSP wird dort mit konkretem Policy-Text und Begründung dokumentiert.
- Für ein Restrisiko verlangt die Anforderung Direktive, technischen Grund, Angriffsszenario, Mitigationen, Verantwortlichkeit und Neubewertungsdatum/-intervall. Diese Struktur ist in den vorhandenen Dokumenten nicht vorgegeben.

## 3. Bewertung möglicher Zielorte

| Variante | Vorteile | Nachteile | Inventar-Einordnung |
|---|---|---|---|
| Nur `business-rules.md` erweitern | bereits verbindlicher Betriebs-/Regelort; wird von Betreuer:innen gefunden | technische Entscheidung und Review-Zyklus würden in einer Business-Rule untergehen | ausreichend für kurze Regel, nicht ideal als alleiniger Decision Record |
| Neuer Record unter `Docs/maintenance/`, z. B. `security-csp-inline-decision.md` | technisch wartungsnah; klarer Ort für Risiko, Mitigationen, Neubewertung und Paket-/Framework-Abhängigkeiten | muss neu etabliert und aus Betriebsdoku verlinkt werden | fachlich am besten geeignet |
| `sicherheit-help.md` erweitern | dort steht bereits CSP-Text | vermischt Hilfe-Surface mit normaler Blazor-Surface; Scope-Trennung leidet | nicht empfohlen |
| README/Projektdoku | hohe Sichtbarkeit | nicht etablierter Betriebs-/Decision-Ort | nicht empfohlen |

Naheliegende Zielstruktur für die spätere Umsetzung: ein neuer Maintenance-Decision-Record plus ein kurzer Verweis bzw. eine aktualisierte Regel in `business-rules.md`. Diese Festlegung ist hier nur Inventarbewertung, noch keine Implementierungsentscheidung.

## 4. Mindestinhalt eines späteren Entscheidungsrecords

Unabhängig vom Zielort muss die spätere Dokumentation mindestens festhalten:

1. finale Direktiven für `script-src` und `style-src`,
2. ob `'unsafe-inline'` vollständig entfällt oder welche gezielte Ausnahme bleibt,
3. bei Nonce: Erzeugung, Zufälligkeit, Lebensdauer pro Response, Reexecution-Verhalten,
4. bei Hash: exakter Hash-Ableitungsprozess und Auswirkungen von Static-Asset-Fingerprints,
5. Restrisiko mit konkretem Angriffsszenario, falls Inline-Ausnahmen bleiben,
6. Mitigationen (Output-Encoding, Sanitization, Hilfe-Manifest, Auth-/CSRF-Grenzen, Tests),
7. Verantwortlichkeit und Neubewertungsintervall; die Review-Empfehlung nennt halbjährlich,
8. betroffene externe Abhängigkeit `msTools.Web.Blazor` und deren Update-/Ersatzstand,
9. Browser-/E2E-Nachweis der finalen Policy,
10. unveränderte Ausnahmen: Hilfe-CSP bleibt streng, `upgrade-insecure-requests` bleibt bewusst abwesend.

## 5. Bestehende Dokumentationsrisiken

- Die Screenshot-Werkzeug-Kommentare zur Importmap sind nicht mehr eindeutig aktuell, weil `App.razor` selbst `<ImportMap />` rendert und dynamische Importe mit `./js/profile.js` erfolgen. Wenn diese Werkzeuge im Zielbild weiterverwendet werden, sollten ihre Kommentare/Mechanik korrigiert werden.
- `mstools-web-blazor-integration.md` müsste nach einem Paket-Fix die neue Rendering-Form dokumentieren; sonst entsteht ein erneuter Drift zwischen Paketbeschreibung und CSP-Realität.
