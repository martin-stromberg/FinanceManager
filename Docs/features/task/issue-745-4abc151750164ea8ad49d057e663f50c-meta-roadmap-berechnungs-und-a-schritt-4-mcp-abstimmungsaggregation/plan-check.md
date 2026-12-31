# Planprüfung: MCP-Abstimmungsaggregation (Schritt 4, #739)

**Status: Plan vollständig**

Hinweis zur Ausführung: Diese Umgebung kann keine frischen Unteragenten starten (der Orchestrator ist selbst Subagent ohne Subagenten-Werkzeug); die Prüfung wurde direkt mit kritischem Gegenlesen gegen `requirement.md`, #739-Issue-Text inkl. Owner-Kommentaren und `inventory.md` durchgeführt. Diese Abweichung vom frischen-Blick-Prinzip ist dokumentiert und wird durch das spätere unabhängige Code-Review teilkompensiert.

## unbewiesen

- Ob die Interpretation „`netted` ist numerisch identisch zu `includeAll`" der Owner-Intention entspricht, ist nicht durch eine erneute Anwenderantwort belegt — sie folgt zwingend aus der Systemkodierung (negierte Stornobeträge) und der Referenzdefinition Kap. 8; im Abschlussbericht als Vertragsinterpretation zu benennen.

## kaputt

Keine.

## unbekannt

Keine.

## Prüfung einzelner Anforderungen gegen den Plan

| Anforderung (#739 / Schritt-4-Auftrag) | Abdeckung im Plan | Urteil |
|---|---|---|
| `accountId` benutzer-/datensatzscharf | Programmablauf 1/2, Nullperioden ohne Existenzleck | abgedeckt |
| Kalendertage in Benutzerzeitzone | Designentscheidung Periodenzuordnung: naive Kalenderdaten direkt, Zeitzone nur für „heute" — begründet aus dem Datenmodell | abgedeckt, begründet |
| `dateKind` booking/valuta | Validierung + Service-Parameter | abgedeckt |
| Intervalle month/year verbindlich, day mitgeliefert | Enum `Day/Month/Year` | abgedeckt |
| leere Perioden explizit | Programmablauf 4 | abgedeckt |
| kein `kind`-Parameter | Scope-Ausschluss 1 | abgedeckt |
| Felder periodStart/count/sumAmount/preliminaryCount/preliminarySum | Programmablauf 4, Designentscheidungen | abgedeckt |
| ersetzte vorläufige Buchungen folgen Paarlogik | Paarauflösung nach Verknüpfungsstruktur (ZeroAmount-Paar ist vollständig bidirektional verlinkt) | abgedeckt |
| drei Stornomodi im Initialvertrag | Enum + Tests Matrix | abgedeckt |
| `incompleteReversalsDetected` bei unvollständigen/widersprüchlichen Paaren, kein Raten | Paarauflösung Cluster-Regel, alle Modi | abgedeckt |
| Saldenverlauf reine Posting-Summe ab Datenbeginn, kein Eröffnungsfeld | Programmablauf Saldenverlauf, Scope-Ausschluss 2 | abgedeckt |
| zukünftige Buchungen bei Endsaldo „heute" ausgeschlossen/separat | Designentscheidung Saldenverlauf „heute" | abgedeckt |
| keine vorberechneten Pfade bzw. Konsistenznachweis | Rohposting-Aggregation als Designentscheidung — Nachweisfrage entfällt | abgedeckt |
| Scope-Regeln, `(Reports, Lesen)` nicht erforderlich | RequiredScopes der Descriptoren, Integrationstests | abgedeckt |
| kein Informationsleck über Summen/Anzahlen/leere Perioden | Nullperioden-Antwort bei negativem Anker-Urteil — identisch für fremd/fehlend/gefiltert/leer | abgedeckt |
| `fm_postings_query` totalCount/hasMore nach allen Filtern, Filter vor Paging | Count-Methoden + uniformes Anker-Urteil | abgedeckt |
| Testtiefe sicherheitsrelevant | eigene Integrationstestklassen inkl. Record-Scope-Negativfälle | abgedeckt |
| Akzeptanzszenarien mit Happy Path | vorhanden (5 Szenarien) | abgedeckt |
| Betriebsvertrag Stufe/Kettenpflichten | Stufe 3 mit Vier-Kriterien-Einzelbewertung | abgedeckt |

## Geprüfte Risiken

1. **Periodenexplosion bei `day` über lange Zeiträume:** Ein Jahreszeitraum mit `day` ergibt ~365 Perioden — vertretbar; mehrjährige Zeiträume proportional mehr, jedoch ein-seitig kompakt. Kein blockierender Befund.
2. **Uniformitätsannahme des Record-Filters:** gilt nur weil `GetAccountPostingsAsync` auf `Kind == Bank` und genau ein Konto einschränkt — in der Bestandsaufnahme verifiziert (PostingsQueryService.cs Zeilen 222–228) und für die anderen drei Kontexte analog. Integrationstests belegen es zusätzlich.
3. **`from`/`to` als Pflicht:** Der Issue-Text schweigt; Pflicht ist die strengere, unmissverständliche Variante und verletzt keine Domain-Regel. Kein Befund.
4. **plan.md benennt keine geometrischen/UI-E2E-Tests** — korrekt begründet (kein Benutzerfluss; Protokollabnahme über echte `tools/call` ist der vorgeschriebene Ersatz für externe Schnittstellen).

Ergebnis: **Plan vollständig** — keine Lücken gegen die Anforderung gefunden.
