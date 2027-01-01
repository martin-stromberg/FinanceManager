# Projektplan-Gegenprüfung

## Ergebnis

**Status:** Projektplan lückenhaft

## Abgleich Anforderung ↔ Entwicklungsschritte

| Anforderungspunkt | Abgedeckt durch Schritt(e) | Status |
|--------------------|-----------------------------|--------|
| Einzelissues bleiben fachlich maßgeblich; nur bestätigte Produktentscheidungen werden umgesetzt; keine stillen Zusatzentscheidungen | Vorgehensentscheidungen sowie Schritte 1, 3, 5, 6, 8, 9 und 11 arbeiten die bestätigten Entscheidungen im Wesentlichen widerspruchsfrei ein | Abgedeckt |
| Gemeinsames Lade-/Filterprinzip wirksamer Wertpapiertransaktionen inklusive Abgrenzung zu Geldseite und Abstimmungsmodi; kein Ad-hoc-Filter in #734 | 1, 5 | Abgedeckt |
| Keine neue Parallelimplementierung der Berechnungslogik; #740 nicht erneut implementieren, sondern dessen Ergebnisse verwenden | Vorgehensentscheidungen, 1, 5, 6, 8, 9, 12 | Abgedeckt |
| Verifikationsfähigkeit und keine stille Korrektur finanzrelevanter Daten | 3, 5, 6, 7 | Abgedeckt |
| Scope-Matrix: #735, #734, #741, #737 und #739 vollständig; #742 zunächst nur Vertrag/Serialisierung; #738 nicht implementieren; #740 nur als Bestand berücksichtigen | 2–12 | Abgedeckt |
| #735: Alle wirksamen Buchungsmutationen schreiben Buchungen, `Account.CurrentBalance` und Aggregate atomar konsistent; aktuelle Saldenlogik und Rohsummen-Geldseite; kein Rebuild als Normalvoraussetzung | 2 | Abgedeckt |
| #735: Integritätsmonitor und nicht blockierender, persistent protokollierender Deployment-Reconciliationslauf mit benutzersichtbarer Benachrichtigung über den vorhandenen Mechanismus | 3 | Abgedeckt |
| #735: Regressionsszenarien inklusive 82-facher Massen-Rückabwicklung, Storno-/Neubuchungsketten, Ersetzung vorläufiger Buchungen, Abbrüchen und UI-/MCP-Saldenkonsistenz | 2, 3 | Abgedeckt |
| #734: `openQuantity` ohne Positionsbeitrag vollständiger Storno-Paare und ohne betragsmäßig positive negative Storno-Mengen; gemeinsame Transaktionsauswahl für aktuelle und stichtagsbezogene Berechnung | 1, 5 | Abgedeckt |
| #734: Bestätigte Altbestands-/Restsemantik, getrennte Kompatibilitätsregel historischer Verkaufsvorzeichen und Sichtbarmachung über die bestehende #740-Diagnose | 1, 5 | Abgedeckt |
| #734: UI/API/MCP-Konsistenz, Gegenprüfung abhängiger Verbraucher, Dokumentation zu negativem `openQuantity` und Referenzbestände | 5, 7 | Abgedeckt |
| #740: Erzielte Resolver-, Diagnose-, Netto-Dividenden- und Cache-Ergebnisse als Bestand respektieren und Wechselwirkungen zu #734/#741/#742 berücksichtigen | Vorgehensentscheidungen, 1, 5, 6, 8, 9 | Abgedeckt |
| #741: Alle positionsübergreifenden Berichtswerte in EUR; Wiederverwendung der vorhandenen FX-Infrastruktur und `RatePerEur`-Division ohne Parallelquelle/-cache/-konvention | 6 | Abgedeckt |
| #741: Positions-Snapshots mit Währung/Kurs/Kursdatum, positionsweise Umrechnung aktueller und historischer Werte vor allen Aggregationen und keine Doppeltumrechnung von `Posting.Amount` | 6 | Abgedeckt |
| #741: Bewertung mit letztem Wertpapierkurs und stichtagsbezogenem FX-Kurs; sichtbare Ersatzkurse mit Datum/Quelle/Alter; Positionen ohne Kurs ausnehmen und Bericht als unvollständig markieren | 6 | Abgedeckt |
| #741: Ergebnisqualität positions- oder berichtsweise im DTO/UI ausweisen | 6 nennt die Ausweisung der Ergebnisqualität, aber nicht verbindlich DTO/UI als Ziel | Lücke |
| #741: Manuelle Kurseingabe ohne ungewollte Verfälschung des globalen Referenzdatenpools sowie backup-/restore-fähige Persistenz | 6 | Abgedeckt |
| #741: Explizite Nicht-Ziele — keine konfigurierbare Berichtswährung, keine Fremdwährungskonten, keine vollständige Mehrwährungs-Buchhaltung, keine Live-Kursabfragen und keine zusätzlichen FX-Provider | 6 verbietet nur parallele Kursquellen/Caches/Konventionen; die übrigen Scope-Grenzen werden nicht als Schutz gegen Scope-Creep festgehalten | Lücke |
| #739: Eigenständiger kompakter MCP-Abstimmungsvertrag ohne Abhängigkeit von Report-/Favoritenschicht und ohne Übertragung vollständiger Posting-Objekte oder untrusted Buchungstexte | 4 | Abgedeckt |
| #739: Pflicht-`accountId`, inklusive Kalendertage in Benutzerzeitzone, `dateKind`, Intervalle, leere Perioden, Pflichtfelder je Periode, vorläufige Buchungen und Weglassen von `kind` | 4 | Abgedeckt |
| #739: Alle drei Stornomodi einschließlich periodenübergreifender Paar-Elimination, Rohsumme bei `netted` und Warnhinweis bei unvollständigen/widersprüchlichen Paaren | 4 | Abgedeckt |
| #739: Optionaler Saldenverlauf als reine Posting-Summe ab Datenbeginn ohne neues `openingBalance`-Feld und mit dokumentierter Behandlung zukünftiger Buchungen | 4 | Abgedeckt |
| #739: Berechtigungen und Vollständigkeitsschutz — `(Buchungen, Lesen)`, zusätzlich `(Konten, Lesen)` für Salden, `(Reports, Lesen)` nicht erforderlich; keine Beträge, Zählwerte oder Existenzinformationen aus nicht lesbaren Datensätzen offenbaren | 4 nennt Lescope-Grundlagen und allgemein nicht offenbare Datensätze, aber weder den ausdrücklichen Verzicht auf `(Reports, Lesen)` noch das Verbot aggregierter Informationslecks über Beträge/Zählwerte/Existenz | Lücke |
| #739: Vorberechnete Pfade nur bei nachgewiesener #735-Konsistenz, sonst Aggregation wirksamer Rohpostings oder nachweislich konsistenter Pfad | 4 | Abgedeckt |
| #739: `fm_postings_query` mit `totalCount`/`hasMore` nach allen fachlichen und Record-Level-Filtern, erforderlichenfalls inklusive Korrektur der Filter-vor-Paging-Reihenfolge | 4 | Abgedeckt |
| #739: Keine Schreibprozessänderung, keine generische Query-/Reporting-Engine, kein frei formulierbarer Datenbankzugriff | 4, 10 | Abgedeckt |
| #742: Read-only-Vertrag mit vollständigem Bericht als Default, optionalem `sections`, vollständigen FIFO-Lots ohne Pagination, ohne unbefülltes `Risk` und mit untrusted-data-konformer JSON-Projektion | 8 | Abgedeckt |
| #742: Derselbe Application-/Cache-Pfad wie der REST-Depotbericht, keine eigene Berechnung und keine MCP-spezifische Cachelogik | 8, 9 | Abgedeckt |
| #742: Maschinell rückrechenbare FX-Metadaten sowie `forceRefresh` mit Default `false`, gemeinsamer Neuberechnung, dokumentierten Kosten und sichtbarem Berechnungsstand | 8, 9 | Abgedeckt |
| #742: Ausschließlich `(Reports, Lesen)`, fail-closed bei fehlender Vollsicht sowie dokumentierte Leer-/Nullsemantik | 8, 9 | Abgedeckt |
| #742: Aktivierung erst nach erneuter Owner-Freigabe, nachdem #741 in `staging` verfügbar und die Phase-1-Referenzverifikation erfolgreich oder akzeptiert ist | Inhaltlich in 9 beschrieben, aber die notwendige Abhängigkeit auf Schritt 7 fehlt | Lücke |
| #737: Vollständiger freigegebener Feldumfang in `updateEntry` und Patch-Semantik inklusive explizitem Leeren durch `null` | 11 | Abgedeckt |
| #737: Bestehende Validierungen, ausreichendes Änderungsrecht, Schutz manueller Kontakt-/Security-Zuordnungen, Pipeline-Sperren, kein Überschreibmodus in `complete` und keine Duplikat-Heuristik | 11 | Abgedeckt |
| #738: Keine Implementierung, höchstens dokumentierte Nachverfolgung | 7, 10, 12 | Abgedeckt |
| Übrige explizite Nicht-Ziele: keine erneute Behandlung von #736 und kein weiteres Verfolgen von M-4 | 12 kontrolliert #738/#740/Roadmap/Main, aber #736 und M-4 werden nicht als Scope-Ausschluss festgehalten; die #740-Grenze auf die kompakte Diagnose ist dagegen über die ausdrücklich festgelegte Nutzung der bestehenden kompakten #740-Diagnose abgedeckt | Lücke |
| Keine Aufnahme/Rekonstruktion des externen Roadmap-Dokuments, keine Main-Promotion als Projektaufgabe und keine Korrektur/Rückdatierung realer Depotdaten | 7, 12 | Abgedeckt |
| Steuerungsregeln: Blocker-Abweichung dokumentieren statt still umzuinterpretieren; Checkboxen als Stakeholder-Übersicht; GitHub-Status und fachlicher Stand dürfen auseinanderlaufen | 5, 7, 10, 12 | Abgedeckt |
| Releaseprozess: freigegebene Umsetzungen fließen per PR gegen `staging` ins Pre-Release; Erledigung erst nach PR und erfolgreicher Pre-Release-Generierung; kein Main-Merge | 7, 10, 12 | Abgedeckt |
| Backup-Klärung: keine Backup-Pflicht je Phase; optionaler teststandbezogener Backup-Prozess nur anlassbezogen | Vorgehensentscheidungen, 7, 10, 12 | Abgedeckt |
| Phase-1-Verifikation gegen die Referenzwerte und die nicht versionierten Artefakte `Depotanalyse_2026.xlsx`/`repliziere_bericht.py`, maschinell reproduzierbar und ohne Übernahme ins Repository | 7 | Abgedeckt |
| MCP-Vertrags-, Scope- und Katalogfestlegungen für #739/#742 einschließlich finaler Tool-/Feldnamen, `sections`, Fehlerklassen und Cache-Auskünfte | 4, 8 | Abgedeckt |
| Betrieb/Nachvollziehbarkeit: Cache-Versionierung/Invalidierung muss verhindern, dass nach der FX-Korrektur weiterhin vorberechnete 1:1-Währungswerte des Depotberichts ausgeliefert werden | 8 und 9 verbieten nur eine MCP-spezifische Cachelogik; kein Schritt verlangt eine Versionierung/Invalidierung des bestehenden Depotberichtscaches für die geänderte #741-Berechnung | Lücke |

## Abhängigkeitsprüfung

| Prüfpunkt | Befund |
|-----------|--------|
| Zyklen in Abhängigkeiten | Keine gefunden. Alle ausgewiesenen Abhängigkeiten verweisen auf frühere, existierende Schrittnummern. |
| Reihenfolge konsistent zu inhaltlichen Abhängigkeiten | Nein — Schritt 9 darf die #742-Aktivierung erst vorbereiten bzw. die Owner-Freigabe erst einholen, nachdem #741 in `staging` verfügbar ist und die Phase-1-Referenzverifikation aus Schritt 7 erfolgreich war oder akzeptierte Abweichungen vorliegen. Schritt 9 deklariert aber nur die Abhängigkeiten `6, 8`; die zwingende Abhängigkeit auf Schritt 7 fehlt. Dadurch kann Schritt 9 im Plan zeitlich vor der vorgeschriebenen Phase-1-Verifikation liegen. |

## Verifizierbarkeitsprüfung

| Kriterium / Schritt | Einstufung | Befund |
|---------------------|------------|--------|
| Schritt 1 — vollständige Referenzdefinition und Abgrenzung der Storno-/Geld-/Abstimmungssemantik | Lokal verifizierbar | Dokumenten- und Referenzprüfung ist ohne externe Ressourcen möglich. |
| Schritt 2 — Transaktionalität, Storno-/Neubuchungsketten, Massen-Rückabwicklung, Ersetzung, Abbrüche und UI/API/MCP-Saldenkonsistenz | Lokal verifizierbar | Die Kriterien sind mit kontrollierten automatisierten Testdaten in Integrations-/E2E-Tests nachweisbar. |
| Schritt 3 — Integritätsmonitor, nicht blockierender Lauf, persistente Protokollierung und Benachrichtigungsweg | Lokal verifizierbar | Grundverhalten und kontrollierte Divergenzen sind lokal/testumgebungsnah prüfbar. |
| Schritt 3 — erster realer Deployment-/Pre-Release-Lauf | Externe Verifikation korrekt abgesichert | Der Nachweis ist ausdrücklich auf Verifikationsschritt 7 verlegt; Schritt 7 hängt von Schritt 3 ab und benennt den konkreten Weg über Merge nach `staging`, Pre-Release und Server-/Testsystemzugriff. |
| Schritt 4 — Aggregationsvertrag, Perioden, Stornomodi, vorläufige Buchungen, Saldenverlauf und `totalCount`/`hasMore` | Lokal verifizierbar | Die genannten fachlichen Ergebnisse sind mit kontrollierten Daten automatisiert prüfbar. Die Berechtigungskriterien sind jedoch fachlich unvollständig beschrieben, sodass lokale Tests die fehlende Explizierung zu `(Reports, Lesen)` und aggregierten Informationslecks nicht zuverlässig abdecken. |
| Schritt 5 — kanonische `openQuantity`-Semantik, Inkonsistenzanzeige, Kompatibilitätsregel und UI/API/MCP-Konsistenz | Lokal verifizierbar | Kontrollierte Testdaten und Endpunktvergleiche können diese Kriterien lokal nachweisen. |
| Schritt 5 — produktive Referenzbestände und Gegenprobe ohne Storno | Externe Verifikation korrekt abgesichert | Der Nachweis ist konkret dem Verifikationsschritt 7 zugeordnet; dieser hängt von Schritt 5 ab und nutzt die bereitgestellten Referenzartefakte/Pre-Release-Daten. |
| Schritt 6 — EUR-Umrechnung, Referenzbeispiel 800 EUR, gemischte Portfolios, Staleness, fehlende Kurse und manuelle Kurse | Lokal verifizierbar | Die Rechen- und Sichtbarkeitsanforderungen sind mit kontrollierten Daten und Tests nachweisbar. |
| Schritt 6 — reale EUR-Berichtswerte der Referenzrechnung | Externe Verifikation korrekt abgesichert | Der Nachweis ist konkret dem Verifikationsschritt 7 zugeordnet; dieser hängt von Schritt 6 ab. |
| Schritt 7 — Verifikation gegen den tatsächlich integrierten Pre-Release-Stand und Verknüpfung der PR-Nachweise | Externe Verifikation korrekt abgesichert | Der konkrete Weg über Push, PRs gegen `staging`, Checks/Admin-Merge und Pre-Release-/Testsystemprüfung ist benannt; die dafür nötige Autorisierung ist in `clarifications.md` erteilt. |
| Schritt 7 — Akzeptanz etwaiger Abweichungen | Externe Verifikation korrekt abgesichert | Die benötigte Ressource ist präzise der Anwender selbst; die Bedingung ist klar auf den Abweichungsfall begrenzt. |
| Schritt 7 — Checkboxen und Folgeissue zur FX-/Kurseffekt-Trennung | Externe Verifikation korrekt abgesichert | GitHub-Schreibzugriff ist als Ressource benannt und durch die Anwenderautorisierung abgedeckt. |
| Schritt 8 — nicht veröffentlichter Vertrag, Serialisierung, `Risk`, FIFO-Lots, untrusted data und Nicht-Aufrufbarkeit | Lokal verifizierbar | Schema-, Serialisierungs- und negative Entdeckbarkeitsnachweise sind ohne produktive Aktivierung möglich. |
| Schritt 8 — End-to-end-Entdeckbarkeit und reale MCP-Aufrufbarkeit | Externe Verifikation korrekt abgesichert | Die nicht vor Aktivierung prüfbaren Nachweise sind ausdrücklich in Schritt 9 verschoben; Schritt 9 hängt von Schritt 8 ab. |
| Schritt 9 — erneute Owner-Freigabe und anschließende Aktivierung/Nicht-Aktivierung | Externe Verifikation korrekt abgesichert | Der konkrete Freigabeweg und die benötigte Owner-Entscheidung sind benannt. Die inhaltliche Ablage ist jedoch wegen der fehlenden Abhängigkeit auf Schritt 7 nicht reihenfolgesicher; siehe Abhängigkeitsprüfung. |
| Schritt 9 — aktivierte Variante im Vergleich zum REST-Depotbericht, Berechtigungen, Cacheverhalten und Nicht-Entdeckbarkeit ohne Freigabe | Lokal verifizierbar | Nach erfolgter optionaler Aktivierung sind diese Verhaltensnachweise mit kontrollierten Daten möglich; die reale Entdeckbarkeit ist zusätzlich über den externen MCP-Stand abgedeckt. |
| Schritt 10 — Phase-2-Nachweismatrix, Checkboxen und Integrationsstand | Externe Verifikation korrekt abgesichert | GitHub- und `staging`-Zugriff sowie der konkrete PR-/Admin-Merge-/Pre-Release-Weg sind benannt und autorisiert. |
| Schritt 11 — Feldumfang, Patch-Semantik, Validierung, Berechtigungen, Reklassifizierungsschutz und Pipeline-Sperren | Lokal verifizierbar | Diese Kriterien sind mit kontrollierten Entwurfsdaten automatisierbar. |
| Schritt 12 — Meta-Abschluss, Integration aller freigegebenen Umfänge, Checkboxen, Folgeissues und Main-/Scope-Kontrolle | Externe Verifikation korrekt abgesichert | Die externen GitHub-/Remote-Nachweise benennen konkrete Ressourcen und Wege; lokale Scope-Nachweise ergänzen sie. |

## Fehlende oder unvollständige Punkte

- [ ] Schritt 9: Die zwingende Abhängigkeit auf Schritt 7 fehlt. Die #742-Aktivierung bzw. das Einholen der erneuten Owner-Freigabe ist erst zulässig, nachdem #741 in `staging` verfügbar ist und die Phase-1-Referenzverifikation erfolgreich war oder Abweichungen akzeptiert wurden; aktuell hängt Schritt 9 nur von `6, 8` ab.
- [ ] Schritt 4 / #739: Die Berechtigungs- und Vollständigkeitsschutz-Anforderung ist unvollständig. Der Plan verlangt nicht ausdrücklich, dass `(Reports, Lesen)` nicht erforderlich ist, und übernimmt nicht die präzise Grenze, dass Aggregationen und Metadaten keine Beträge, Zählwerte oder Existenzinformationen aus Datensätzen offenbaren dürfen, die der Zugang nicht lesen darf.
- [ ] Schritt 6 / #741: Die Ergebnisqualität ist nicht verbindlich als Ausweisung im DTO/UI beschrieben. Der Schritt verlangt nur allgemein eine positions- oder berichtsweise Ausweisung und ist damit nicht vollständig an den lifecycle-Prozess übergabefähig.
- [ ] Schritt 6 bzw. Scope-Kontrolle / #741: Die expliziten Nicht-Ziele keine allgemein konfigurierbare Berichtswährung, keine Fremdwährungskonten, keine vollständige Mehrwährungs-Buchhaltung, keine Live-Kursabfragen und keine zusätzlichen FX-Provider sind nicht vollständig als Scope-Grenzen festgehalten. Teilaspekte werden nur indirekt durch das Verbot paralleler Kursquellen abgedeckt.
- [ ] Schritt 12 bzw. Scope-Kontrolle: Die expliziten Nicht-Ziele „keine erneute Behandlung von #736“ und „kein weiteres Verfolgen von M-4 (VISA-Valuta)“ fehlen. Die #740-Grenze auf die kompakte Diagnose ist dagegen durch die verbindliche Nutzung der bestehenden kompakten #740-Diagnose ausreichend abgedeckt.
- [ ] Schritte 6, 8 und 9 / Depotbericht: Es fehlt eine verbindliche Anforderung zur Cache-Versionierung oder -Invalidierung des bestehenden Depotberichtscaches für die geänderte FX-Berechnung. Ohne diesen Nachweis ist nicht abgesichert, dass nach der Korrektur keine veralteten, positionsübergreifend 1:1 summierten Berichtswerte aus dem Cache ausgeliefert werden.

## Hinweise

Die Klärungen aus `clarifications.md` sind inhaltlich weitgehend vollständig eingearbeitet, insbesondere die bestätigte #734-Altbestandssemantik, die Checkbox-Verantwortung des Agenten, die Aufhebung der Backup-Pflicht je Phase, die Nutzung der `_scratchpad`-Referenzartefakte, die fachliche Entblockung von #734/#741, die Autorisierungen, der #735-Benachrichtigungskanal und die Wiederverwendung der #740-Diagnose. Die einzige widerspruchsfrei noch nicht abgesicherte Entscheidung ist die #742-Aktivierungsregel wegen der fehlenden Schritt-7-Abhängigkeit.
