# Repoweite Querschnittsliste außerhalb `FinanceManager.Web`

Scan-Muster wie im Produktivscan (`(?<![\w-])style\s*=` case-insensitive plus `<style\b`), ausgeweitet auf `FinanceManager.Tests`, `FinanceManager.Tests.E2E` und `scripts` (ohne `bin/`, `obj/`, `node_modules`). Ergebnis: **10 ratchetähnliche Treffer, davon keiner produktives App-Markup**.

## Trefferliste

| Datei | `style=`-Treffer | `<style>`-Treffer | Klassifikation |
|---|---:|---:|---|
| `FinanceManager.Tests/Web/Security/CspInlineArtifactGuardTests.cs` | 1 | 3 | **Testcode**: der Guard-Test enthält die Verletzungsmuster selbst als Strings (Self-Test der Regexen) |
| `FinanceManager.Tests.E2E/Helpers/InitializationVisibilityProbe.cs` | 1 | 0 | **Testcode**: E2E-Diagnose-Hilfsstring |
| `FinanceManager.Tests.E2E/Tests/Navigation/LoadingBarPlaywrightTests.cs` | 1 | 0 | **Testcode**: Assertion auf das aktuelle Inline-Style der LoadingBar (Erwartungsstring) |
| `scripts/stitch/rework-proposals.py` | 7 | 2 | **Tooling**: Design-Prototyping-Werkzeug, generiert Vorschlags-/Bewertungs-HTML mit eingebettetem `<style>`-Block; nicht produktiv |

Weitere Fundstellen ohne `style=`-Muster, aber relevant:

- `scripts/screenshots/fm-verify-iter5.js` (Zeilen 91, 133): `.style.maxWidth`-CSSOM-Zugriffe, reines Verifikations-/Diagnosewerkzeug.

## Bewertung des Scopes

- Keine Inline-Styles in anderen Produktivprojekten (`FinanceManager.Application`, `FinanceManager.Domain`, `FinanceManager.Infrastructure`, `FinanceManager.Shared`) — diese enthalten kein HTML-/Razor-Markup.
- Die Testcode-Treffer sind absichtliche Muster-/Erwartungsstrings; sie dürfen nicht „bereinigt“ werden, ohne die Tests selbst anzupassen. Bei der LoadingBar-Migration ist insbesondere `LoadingBarPlaywrightTests.cs` zu aktualisieren.
- `rework-proposals.py` erzeugt standalone HTML zur Design-Bewertung — CSP-irrelevant, da nicht unter App-CSP ausgeliefert.
