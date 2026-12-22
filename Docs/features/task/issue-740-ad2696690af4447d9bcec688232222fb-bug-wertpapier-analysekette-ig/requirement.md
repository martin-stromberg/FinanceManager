# Anforderung: Storno-Semantik in der Wertpapier-Analysekette (Issue #740)

## Anforderungstyp

Fehlerbericht

- **Beobachtetes Fehlverhalten:** Die Wertpapier-Analyse (Portfoliobericht über `PortfolioAnalysisReportService`, Einzelwertpapier-Renditeanalyse, FIFO-Lotbildung, Bestandsermittlung, Cashflow-/Dietz-Berechnung) berücksichtigt Storno-Beziehungen zwischen Wertpapierbuchungen nicht einheitlich. Auslöser ist jeder Bericht über einen Datenbestand, der mindestens einen Kauf oder eine Dividende mit anschließendem Storno (`ReversedByPostingId` / `ReversalForPostingId`) enthält. Konkret:
  - `PortfolioAnalysisReportService.LoadPositionsAsync` lädt Buchungen ohne Storno-Filter und reduziert sie auf `SecurityTransaction`, das keine Storno-Information trägt. Nachgelagerte Berechnungen können Paare nicht mehr erkennen.
  - Stornierte Kauf-Originale verbleiben als FIFO-Lots; der Storno (Quantity <= 0) wird in `FifoCostBasisCalculator` übersprungen und baut den Lot nicht ab. `SecurityValuationHelper.SharesHeldOnDate` neutralisiert nur signbasiert.
  - `ExternalCashflowInPeriod` zählt Typ `Buy`/`Fee` mit `Math.Abs(amount)` als Zufluss; Storno-Rückerstattungen (Typ `Buy`, positiver Betrag) erscheinen als zusätzliche Einzahlungen.
  - Ergebnis: Phantompositionen (iShs MSCI EM 79,03 Stück statt validiert 61,30584; iShares STOXX Europe 600 169,90 statt 168,12989; Xtrackers MSCI World 60 Stück aus zwei stornierten Lots Januar 2025), verzerrte Netto-Einzahlungen, investiertes Kapital, unrealisierte/realisierte Gewinne, Struktur-Prozente, Top-10, Dietz- und Jahresrenditen (z. B. Orion-Kette: Einzahlungen 2025 um 863,49 zu hoch; ausgewiesene Jahresrendite 2025 −9,78 % **ohne** die Orion-Korrekturkette, also im bereits fehlerhaften Berichtszustand vor der Korrektur, und −11,68 % **mit** ihr, also durch die fachlich richtige Korrektur verschlechtert).
  - Anmerkung zur Jahresrendite 2025 (berichtigt am 2026-12-22, die Werte waren vertauscht zugeordnet): Keiner der beiden Werte ist ein exakter Sollwert für Regressionstests. Auch −9,78 % enthält noch zwei weitere verzerrende Alt-Ketten vom Januar 2025.
  - Die Einzelwertpapier-Renditeanalyse besitzt kein gemeinsames, validiertes Lade-/Filterprinzip mit dem Portfoliobericht.
- **Erwartetes Verhalten:** Stornierte Originale und Storno-Buchungen vollständig konsistenter Paare werden an der Lade-/Filtergrenze eliminiert, bevor FIFO, Bestand, Cashflow, Dividenden, Gebühren, Steuern und Rendite berechnet werden. Portfoliobericht und Einzelwertpapieranalyse verwenden dasselbe Transaktionsuniversum. Unvollständige oder inkonsistente Storno-Reste werden aus der Berechnung ausgeschlossen und in einer kompakten Diagnose sichtbar gemacht. Keine Position entsteht allein aus stornierten Lots.

## Implementierungssperre

**Noch keine Implementierung beginnen.** Die Umsetzung erfolgt erst nach ausdrücklicher Bestätigung durch den Anwender. Dieser Hinweis ist verbindlich für alle folgenden Lifecycle-Schritte (Planung, Implementierung, Tests, Commit).

## Fachliche Zusammenfassung

Die Wertpapier-Analysekette erhält eine zentrale, einheitliche Storno-Semantik am Lade-/Filterpunkt der Wertpapierbuchungen. Vollständig konsistente Storno-Paare (stornierte Original-Buchung und exakt entgegengesetzte Storno-Buchung) werden eliminiert; inkonsistente Reste werden als Dateninkonsistenz diagnostisch ausgewiesen. Zusätzlich wird die Dividenden-Cashflow-Kachel auf Netto-Dividenden umgestellt und der Bericht um eine kompakte Storno-/Dateninkonsistenz-Diagnose ergänzt. Persistierte, fehlerhaft berechnete Portfolioberichte werden über Cache-Invalidierung oder Versionierung ungültig gemacht.

## Fachlicher Scope

- **Verarbeitungseinheit:** Wertpapierbuchung (`SecurityTransaction`-Quelle eines Postings) mit ihrem Storno-Bezug; ein **Storno-Paar** besteht aus einem stornierten Original und seiner exakt entgegengesetzten Storno-Buchung (gleicher `SecuritySubType`, negierte Quantity bzw. negierter Betrag). Jede Buchung einer Gruppe, auch Gebühr und Steuer, bildet mit ihrem Gegenstück ein eigenes Paar; die Gruppe dient nur der Vollständigkeitsprüfung.
- **Auslösende Ereignisse:**
  - Nutzeraktion: Aufruf des Portfolio-Depotberichts und der Einzelwertpapier-Renditeanalyse (inkl. Anzeige der Dividenden-Cashflow-Kachel).
  - Cache-Zugriff: Auslieferung eines persistierten Portfolioberichts (nach Invalidierung wird neu berechnet).
  - Storno-Erzeugung ist Ursache der Datenlage, aber nicht Gegenstand der Änderung. Es gibt zwei Erzeuger: den Storno-Service (`PostingReversalService`, exakt negierte Gegenbuchung) und das automatische Ersetzen vorläufiger Buchungen beim Buchen eines echten Auszugs (`StatementDraftService.Preliminary.cs`, Originalbetrag 0, Originalmenge erhalten, Gegenbuchung ohne Menge).
- **Erwartete Wirkung:**
  - Bestände, FIFO-Lots, investiertes Kapital, realisierte/unrealisierte Gewinne, externe Cashflows, Dietz- und Jahres-/Monatsrenditen sind frei von Storno-Paaren.
  - Dividenden-Cashflow-Kachel „Dividenden (dieses Jahr)" zeigt Netto-Dividenden (Dividend abzüglich zugehöriger bzw. im Zeitraum erfasster Tax-Posten) und ist eindeutig beschriftet.
  - Kompakte Diagnose: zeigt Anzahl/Art eliminierter konsistenter Storno-Paare sowie unvollständige/inkonsistente Reste als Dateninkonsistenz (Darstellung als Sammelwarnung oder Diagnosebereich ist Implementierungsdetail).
  - Portfoliobericht und Einzelwertpapieranalyse liefern für denselben Datenbestand identische Bestände, FIFO-Lots, investiertes Kapital, Cashflow-Beträge, realisierte Gewinne und Netto-Dividenden. Die Periodenrenditen selbst sind davon ausgenommen: Der Bericht gewichtet Cashflows pauschal mit 0,5, die Einzelanalyse taggenau mit Kurssimulation; diese methodische Abweichung ist nicht Gegenstand dieses Issues (siehe `plan.md`, Scope-Ausschluss 6).
- **Umgang mit fehlenden Objekten:**
  - Fehlende Gegenmarkierung eines Storno-Paars (Original ohne Storno oder Storno ohne Original): nicht als konsistentes Paar zählen, sondern aus der Berechnung ausschließen und als inkonsistenten Rest melden (entschieden am 2026-12-22). Ist ein Storno nur einseitig oder gar nicht verknüpft, gehört auch das unmarkierte Original zum Rest: Es wird samt Gebühren und Steuern seiner Gruppe ausgeschlossen und zusammen mit dem Storno gemeldet (entschieden am 2026-12-22). Zuordnungsregel für unverknüpfte Stornos: `plan.md`, Abschnitt „Storno-Regel anwenden".
  - Durch einen echten Auszug ersetzte vorläufige Buchung: regulärer Vorgang, keine Dateninkonsistenz. Sie zählt als konsistentes Paar, wenn das Original als vorläufig markiert ist, beide Beträge exakt 0 sind und die Gegenbuchung keine Menge hat (entschieden am 2026-12-22).
  - Fehlender Storno-Gruppenposten (Gebühr/Steuer ohne Gegenstück in einer stornierten Gruppe): ausschließen und als inkonsistenten Rest melden.
  - Persistierte Portfolio-Berichtscaches mit altem Berechnungsstand: **verwerfen** (Invalidierung oder Versionierung).
  - Keine Erzeugung oder Korrektur von Buchungen im Produktivbestand.
- **Scope-Ausschlüsse:**
  - Keine Korrektur oder Rückdatierung realer Depotdaten im Produktivbestand.
  - Die Datenruine Xtrackers Januar 2025 wird nicht bereinigt. Sind ihre Storno-Paare inkonsistent, wird dies diagnostisch sichtbar gemacht; sie bekommt in keinem Fall eine Phantomposition.
  - Kein vollständiger Audit-Report aller Storno-Geschäftsvorfälle.
  - Keine Änderung der buchhalterischen Storno-Erzeugung, außer sie wird zur Erfüllung der Analyseanforderungen zwingend benötigt (dann gesondert zu begründen).
  - Keine Implementierung vor ausdrücklicher Bestätigung durch den Anwender.

## Betroffene Klassen und Komponenten

Voraussichtlich betroffen (aus Codeabgleich, Pfade relativ zum Repository-Root, Projektstruktur `FinanceManager.<Name>/`):

- **Infrastructure**
  - `FinanceManager.Infrastructure\Portfolio\PortfolioAnalysisReportService.cs` (`LoadPositionsAsync`, Storno-Filter, Cache-Versionierung)
  - `FinanceManager.Infrastructure\Securities\ReturnAnalysis\ReturnAnalysisService.cs` (Einzelwertpapier-Renditeanalyse; gemeinsames Lade-/Filterprinzip)
- **Application**
  - `FinanceManager.Application\Securities\ReturnAnalysis\FifoCostBasisCalculator.cs` (Storno-Elimination vor FIFO; Lotabbau bei Verkauf nach Storno)
  - `FinanceManager.Application\Securities\ReturnAnalysis\SecurityValuationHelper.cs` (`SharesHeldOnDate`, Bestand)
  - Cashflow-/Dietz-Logik (`ExternalCashflowInPeriod` sowie Netto-Dividenden-Berechnung) – genaue Datei noch zu ermitteln
- **Neu zu erstellen (vorläufig)**
  - Gemeinsames internes Lade-/Filterprinzip für Wertpapieranalysen (z. B. Storno-Auflösung zu einem Transaktionsuniversum mit Diagnoseergebnis); Name und Ablage gemäß AGENTS.md-Konvention (`FinanceManager.Application/Securities/…`, Services `<Name>Service`, Interfaces `I<Name>.cs`) festzulegen.
  - Diagnose-Ergebnistyp (Anzahl eliminierter Paare, inkonsistente Reste mit Grund).
- **Domain / Shared**
  - Ggf. Erweiterung eines Ergebnistyps um Storno-Diagnose; ViewModel/Razor-Darstellung der Diagnose und der umbenannten Dividenden-Kachel (`Web/…`, Resources `*.de.resx`/`*.en.resx` für neue Texte).
- **Tests**
  - `FinanceManager.Tests\Securities\FifoCostBasisCalculatorTests.cs`
  - `FinanceManager.Tests\Securities\ReturnAnalysisServiceTests.cs`
  - `FinanceManager.Tests\Portfolio\PortfolioAnalysisReportServiceTests.cs`
  - `FinanceManager.Tests\Portfolio\PortfolioAnalysisReportServiceTests_DepotDevelopment.cs`
  - Neue Storno-Regressionstests (Kauf+Storno+Neubuchung-Äquivalenz, Dividende+Storno, gruppenverknüpfte Gebühr/Steuer, Verkauf nach Storno, inkonsistente Reste mit Diagnose, Produktivfälle STOXX 08/2026, MSCI EM 06/2026, Xtrackers 2021–2025)
  - Cache-Invalidierungs-/Versionierungstest
  - Hinweis: Testablage gemäß Konvention `FinanceManager.Tests/<Quellprojektkurzname>/<Quell-Unterpfad>/<Typ>Tests.cs`.

## Implementierungsansatz

- **Zentrale Elimination am Lade-/Filterpunkt:** `LoadPositionsAsync` und die Lade-Logik der Einzelwertpapier-Renditeanalyse laden Wertpapierbuchungen mit Storno-Bezug (`ReversedByPostingId`, `ReversalForPostingId`, Typ, Subtyp, Betrag, Quantity, Gruppenbezug) und übergeben ein bereinigtes Transaktionsuniversum plus Diagnoseergebnis. Alle nachgelagerten Berechnungen (FIFO, Bestand, Cashflow, Dietz, Dividenden, Gebühren, Steuern) arbeiten ausschließlich auf diesem Universum; keine signbasierte Einzelkorrektur mehr in verteilten Rechenpfaden.
- **Paarerkennung:** Vollständiges Paar = Original mit gesetztem `ReversedByPostingId` und Storno mit gesetztem `ReversalForPostingId`, die gegenseitig aufeinander verweisen, identischer `SecuritySubType`, exakt negierte Quantity und exakt negierter Betrag. Gebühren und Steuern werden nach denselben Kriterien als eigene Paare eliminiert, nicht über die Gruppenreferenz: Original und Storno haben verschiedene `GroupId`. Die `GroupId` deckt nur Gebühren/Steuern ohne Gegenstück auf. Für ersetzte vorläufige Buchungen gilt zusätzlich ein eigenes, enges Kriterium (`plan.md`, Abschnitt „Designentscheidungen"); die Hauptregel bleibt ohne Toleranz.
- **Neue Klasse vs. Erweiterung:** Gemeinsames Lade-/Filterprinzip als neue Application-Klasse mit Interface (Begründung: mehrere Analysepfade, Single Responsibility, Vermeidung von Copy-Paste). `SecurityTransaction`-Vertrag um Storno-Information erweitern oder bereinigtes Universum statt Roh-Vertrag übergeben (Entscheidung in Planung).
- **Abhängigkeiten:** Berührt dieselbe Berechnungsschicht wie #734 (`openQuantity`-Divergenz; #736 wurde als Duplikat davon geschlossen) und #735 (Aggregatposten). #740 wird unabhängig davon zuerst umgesetzt (entschieden am 2026-12-22). Cache-Schlüssel/Version des Portfolioberichts muss angepasst werden (siehe AGENTS.md, Abschnitt Performance: Cache-Invalidierung bei Schreiboperationen).
- **Backup:** Keine neuen persistierten Felder vorgesehen; falls doch, gelten die Backup-Regeln aus AGENTS.md.
- **Event-/Hook-Relevanz:** keine; reine Berechnungs- und Darstellungsänderung.

## Konfiguration

Keine Konfiguration gefordert. Eliminierung und Diagnose sind immer aktiv. Netto-Dividenden-Umstellung ist fest (kein Schalter). Sollte eine Konfigurierbarkeit gewünscht sein, wäre eine Anwendungseinstellung (global) ausreichend – nicht gefordert.

## Qualitätsziele und Akzeptanzkriterien

- Ein stornierter Kauf erzeugt keinen FIFO-Lot, keine Bestandsmenge, kein investiertes Kapital und keinen externen Cashflow; die Storno-Buchung erzeugt ebenfalls keinen Eigenbeitrag.
- Ein nach dem Storno neu gebuchter Kauf wird FIFO- und renditeseitig exakt so behandelt, als hätte die ursprüngliche Buchung nie existiert.
- Äquivalenz „fehlerhafte Buchung + Storno + Neubuchung ≡ nur Neubuchung" gilt für den Gesamtbericht und für die Einzelwertpapier-Renditeanalyse (FIFO-Lots, investiertes Kapital, externer Cashflow, realisierte/unrealisierte Gewinne, Jahres-/Monatsrenditen).
- Verkäufe nach einem Storno konsumieren nur Lots nicht stornierter Käufe; realisierte Gewinne entsprechen der korrigierten Lotfolge.
- Gruppenbezogene Gebühren und Steuern stornierter Geschäftsvorfälle erzeugen weder `StandaloneFeeTotal` noch Dividenden-/Steuerbeiträge.
- Stornierte Dividenden verändern weder Brutto- noch Netto-Dividenden.
- Die Kachel „Dividenden (dieses Jahr)" zeigt Netto-Dividenden und ist eindeutig beschriftet.
- Portfoliobericht und Einzelwertpapieranalyse liefern für denselben Datenbestand konsistente Bestände, FIFO-Lots, investiertes Kapital, Cashflow-Beträge, realisierte Gewinne und Netto-Dividenden. Die Periodenrenditen selbst sind davon ausgenommen (unterschiedliche, methodisch begründete Gewichtungsverfahren; siehe `plan.md`, Scope-Ausschluss 6).
- Keine Phantomposition aus vollständig stornierten Lots; „aktive Menge 0, FIFO-Menge > 0" wird diagnostisch sichtbar, nicht als Position dargestellt.
- Die Diagnose unterscheidet mindestens zwischen eliminierten konsistenten Storno-Paaren und inkonsistenten/unvollständigen Resten. Regulär ersetzte vorläufige Buchungen lösen keine Warnung aus.
- Persistierte, falsch berechnete Portfolioberichte werden invalidiert oder durch Versionierung fachlich ungültig.
- Architekturregel: Die neuen Artefakte folgen AGENTS.md (Ablage, Namensgebung, `@rendermode InteractiveServer` bei Razor-Änderungen, neue UI-Texte nur über `.resx` de/en, keine Root-absoluten Links).

## Konkrete Testfälle

Produktionsnahe Sollwerte (Orientierung für reproduzierbare Tests):

- **STOXX 08/2026:** vollständige Korrekturkette; Soll-Bestand **168,12989** Stück.
- **MSCI EM 06/2026:** vollständige Korrekturkette; Soll-Bestand **61,30584** Stück.
- **Xtrackers 2021–2025:** komplette Verkaufs-/Stornoketten; aktiver Soll-Bestand exakt **0**; keine Phantomposition. Die Position erscheint nicht im Bericht. Sind Storno-Paare inkonsistent, wird dies diagnostisch sichtbar; sind alle Paare vollständig konsistent, entfällt die Diagnose und die Paare zählen nur in der Anzahl eliminierter Paare.

Generische Tests:

- Kauf + Storno + Neubuchung inkl. Berichtsäquivalenz (Gesamtbericht und Einzelwertpapieranalyse)
- Dividende + Storno (Brutto/Netto unverändert durch stornierte Dividende)
- Gruppenverknüpfte Gebühr im Storno-Verbund (kein `StandaloneFeeTotal`-Beitrag)
- Gruppenverknüpfte Steuer im Dividenden-Storno-Verbund (kein Steuerbeitrag)
- Verkauf nach einem stornierten Kauf (konsumiert nur nicht stornierte Lots)
- Unvollständige/inkonsistente Storno-Reste (fehlende Gegenmarkierung in beiden Richtungen, unverknüpfter Kauf mit negativer Menge, abweichender Betrag/Vorzeichen) mit Diagnoseausgabe und ohne Phantomposition
- Durch einen echten Auszug ersetzte vorläufige Wertpapierbuchung (Bestand nur aus der echten Buchung, keine Warnung)
- Cache: alter Berechnungsstand wird nicht mehr ausgeliefert

## Offene Fragen

Geklärte Fragen wurden entfernt; die Entscheidungen stehen in `plan.md` (Abschnitte „Designentscheidungen", „Scope-Ausschlüsse", „Seiteneffekte und Risiken"): Behandlung inkonsistenter Reste (ausschließen und melden), Original bei einseitig oder nicht verknüpftem Storno (ebenfalls ausschließen und mit dem Storno melden), ersetzte vorläufige Buchungen (konsistentes Paar über eigenes Kriterium), Netto-Dividenden-Zuordnung (Jahr, alle Steuern), Paartoleranz (exakt), Cache-Strategie (Versionierung `"8"`), Diagnose-Darstellung (Hinweisbereich), Umfang der Netto-Dividenden-Umstellung (Kachel), Abhängigkeit zu #734/#735 (unabhängig umsetzbar; #736 ist Duplikat von #734). Die Zuständigkeit für die Xtrackers-Datenkorrektur blockiert dieses Issue nicht: Die Korrektur ist ausgeschlossen, und alle Tests verwenden eigene Daten.

1. **Freigabe der Implementierung:** Ausdrückliche Bestätigung durch den Anwender steht aus (Implementierungssperre). Quelle der Anforderung ist die interne Replikation vom 21.12.2026 (Anforderung M-7).
