# Blocker-Harmonisierung #740 / #734 / #741

Stand: 2026-12-31. Diese Dokumentation harmonisiert nachvollziehbar die Abweichung zwischen fachlichem und formalem GitHub-Zustand — ohne #740 erneut zu implementieren und ohne die Blocker-Beziehungen anzufassen.

## Ausgangslage (selbst geprüft)

- Issue #740 ist auf GitHub formal **offen** (`gh issue list` 2026-12-31: `740 OPEN bug: Wertpapier-Analysekette ignoriert Stornos`). Seine Blockerwirkung auf #734 und #741 besteht damit formal fort.
- Fachlich ist #740 dagegen **erledigt und in `staging` integriert**: Die Checkbox in #745 trägt bereits „#740 — ERLEDIGT ✅ (laut Anwender 22.12.2026; der GitHub-Status des Issues kann wegen des Release-Prozesses davon abweichen)".
- Ursache der Divergenz ist der vereinbarte Release-Prozess (Issue #745, Abschnitt „Release-Prozess"): Einzelissues schließen erst bei der Promotion nach `main`; Korrekturen werden zuvor als Pre-Release über `staging` bereitgestellt. Die Closing-Keywords der Projekt-Commits wirken erst im Default-Branch. Der formale GitHub-Zustand ist damit kein Fachlichkeitsmangel, sondern eine prozessbedingte, erwartete und erklärte Asymmetrie.

## Fachliche Entblockung von #734

- Issue #734 trägt im Body die Implementierungsfreigabe mit dem Vermerk „Seit Erledigung von #740 entblockt" (selbst gelesen, gh issue view 734).
- Der Anwender hat die fachliche Entblockung am 2026-12-26 ausdrücklich bestätigt (Projektplan, Zeile „#740-Blockerlage"): #734 und #741 werden fachlich als entblockt behandelt, obwohl die GitHub-Blocker formal offen sind; eine manuelle Änderung der Blocker-Beziehungen oder ein vorzeitiger Issue-Abschluss erfolgt nicht durch den Agenten.
- Die Schritt-5-Umsetzung hat diese Entblockung in `test-results.md` des Schritt-5-Featurebelegs (Abschnitt „Entblockungsdokumentation #734", Zeile 143–145) festgehalten: fachliche Ursache im gemeinsamen Transaktionspfad beseitigt, Entblockung dokumentiert, formale Blocker unverändert.

## Fachliche Entblockung von #741

- #741 hängt an derselben #740-Blockerbeziehung und wurde mit derselben Anwenderbestätigung vom 2026-12-26 fachlich entblockt; die Schritt-6-Umsetzung erfolgte auf dieser Grundlage und ist abgenommen („Anforderung erfüllt — externe Verifikation ausstehend", integration.md 2026-12-31).

## Harmonisierte Lesart

| Issue | Fachlicher Zustand | Formaler GitHub-Zustand | Erklärung |
|---|---|---|---|
| #740 | erledigt, in `staging` integriert (Checkbox #745 gesetzt) | offen, Blockerwirkung formal aktiv | Release-Prozess: Issue-Schließung erst bei Main-Promotion; keine erneute Implementierung erfolgt oder geplant |
| #734 | fachlich entblockt seit 2026-12-26, umgesetzt in Schritt 5, externe Verifikation in diesem Schritt | offen, formal durch #740 blockiert | Entblockung durch Anwender bestätigt; Blocker-Beziehungen bewusst unverändert |
| #741 | fachlich entblockt seit 2026-12-26, umgesetzt in Schritt 6, externe Verifikation in diesem Schritt | offen, formal durch #740 blockiert | wie #734 |

Diese Lesart ist mit den verbindlichen Projektartefakten konsistent (project-plan.md „#740-Blockerlage", acceptance-schritt-5.md, Schritt-5/6-Featurebelege). Sie erhebt nicht den Anspruch, den GitHub-Zustand zu verändern; die formale Schließung bleibt dem Main-Promotionsprozess des Anwenders vorbehalten.
