# Planprüfung: Frankfurter-FX `/v1`-Pfadkorrektur

Datum: 2026-12-28. In-process durch den Lifecycle-Agenten mit frischer Lektüre aller drei
Eingaben (vom Anwender angeordnete In-process-Reviews statt Unteragenten).

## unbewiesen

- Verfügbarkeit von `Assert.Skip` in xunit.v3 4.0.4 für das Laufzeit-Opt-in des
  Live-Smoke-Tests — im Plan ausdrücklich als Verifikationsschritt im
  Implementierungsschritt benannt (kompilieren + realer Lauf). Kein Planblocker, da der
  Plan die Verifikation selbst enthält; Fallback bei Nichtverfügbarkeit: frühe Rückkehr
  mit dokumentiertem Kommentar oder trait-basierter Ausschluss — Entscheidung dann im
  Implementierungsergebnis zu belegen.

## kaputt

Keine.

## unbekannt

Keine.

## Ergebnis: **Plan vollständig**

## Prüfung im Einzelnen

**Anforderungsabdeckung (requirement.md → plan.md):**

| Anforderungspunkt | Im Plan abgedeckt? |
|---|---|
| FX-Abrufe gegen reale Frankfurter-API funktionieren wieder | Ja — §2/§3.1, Akzeptanzszenario Happy Path |
| Kritische Prüfung Konfiguration vs. Code-Robustheit, dokumentierte Entscheidung | Ja — §2 mit vier Begründungen und abgelehnter Alternative |
| Robustheit trailing slashes / doppelte v1-Segmente bei Nutzerkonfiguration | Ja — §3.1 Normalisierung inkl. Workaround-Fall (Pflicht), Tests §3.4 |
| Wirkung für bestehende Installationen mit Default-Konfiguration | Ja — §2 Punkt 1, §3.3 appsettings bewusst unverändert (upgrade-freundlich) |
| Regressionstest gegen reale API-Struktur ohne CI-Netzwerkabhängigkeit | Ja — §3.4 opt-in Smoke-Test inkl. korrekter Beobachtung, dass die Integration-Suite in CI ohne Trait-Filter läuft und daher Laufzeit-Skip nötig ist; Begründung der Netzwerk-Abwägung enthalten |
| Migrations-/Upgrade-Problematik, automatisches Nachladen verifizieren und im Fix-Beleg dokumentieren | Ja — inventory §2 verifiziert den Lazy-Fill-/Kein-Negativ-Cache-Mechanismus im Code; Akzeptanzszenario „Wiederaufnahme nach Ausfallzeit"; Dokumentationspflicht in §7 Schritt 6/Abschlussbericht |

**Scope-Klärung:** Verarbeitungseinheit, auslösende Ereignisse, erwartete Wirkung und
Umgang mit fehlenden Objekten sind in requirement.md gefüllt und im Plan übernommen.
Drei Scope-Ausschlüsse tragen Status `bestätigt` mit dokumentierter Begründung aus dem
Auftragstext — nachvollziehbar für diesen vom Anwender eng geführten Schnellkorrektur-Lauf;
die Auftragsformulierung deckt alle drei inhaltlich ab.

**Akzeptanzszenarien:** Vollständiger Happy Path von externem Auslöser (EUR-Bewertungs-
anfrage) bis sichtbarer Wirkung (`valueEur` befüllt) vorhanden; Ausgangszustände mit
fehlenden Objekten (kein gespeicherter Kurs) und Wiederaufnahmeweg benannt;
Konfigurationsvarianten als eigene Szenarien.

**Betriebsvertrag-Pflichten (Stufe 2):** Vier-Kriterien-Bewertung einzeln mit Ja/Nein und
Begründung vorhanden und plausibel. Kettenmatrix für den dienstförmigen Teilaspekt
vollständig (interne Glieder + externe Verantwortungsgrenze). Fehler-Injektionen einzeln
bewertet, nicht anwendbare begründet. Kalenderzeit-Gatter begründet nicht anwendbar.
Sonde: Der opt-in Live-Test als manuell auslösbare Sonde ist für eine rein
request-getriebene Kette ohne unbeaufsichtigten Dauerbetrieb eine vertretbare,
begründete Form; automatischer Kanarien-Intervall entfällt begründet (Kriterium 1: Nein).
Stabilitätsbilanz mit konkreten Fortbestandsnachweisen vorhanden.

**Testvollständigkeit:**
- Kein UI — keine E2E-/Usability-Pflichten, keine geometrischen Assertions.
- Regressionstest-first (rot vor Fix) gemäß `/fix-with-test` verankert — die beiden
  bestehenden URL-Assertions, die das Fehlverhalten aktuell grün zementieren, werden
  ausdrücklich zuerst rot gestellt. Korrekt und notwendig.
- Negative/Edge-Cases: doppelte Versionsegmente, trailing slash, Groß-/Kleinschreibung.
- Bestandsschutz: Gesamtsuite beider Testprojekte + CI-Gate-Profil (format/build) lokal.
- Reale End-to-End-Abnahme: für diese externe Schnittstelle ist der einmalig real
  ausgeführte Live-Smoke-Test die sachgerechte reale Abnahme (kein UI, kein eigener
  Serverbetrieb nötig); in dieser Umgebung durchführbar (Netzwerkzugang bereits durch
  die Live-Gegenprobe der Bestandsaufnahme belegt).

**Strukturvorgaben (AGENTS.md):** Testorte folgen der Ablagekonvention
(`FinanceManager.Tests/Web/…` beim SUT, Integrationstest unter
`FinanceManager.Tests.Integration/ExternalApis/` — neuer Bereichsordner, benannt in
kebab/Plain-Form; zulässig als `<Bereich>`). Keine neuen Abhängigkeiten, keine resx-,
Enum- oder EF-Migrationsberührung. Keine Root-Pfad-/Link-Problematik (kein UI-Markup).

**Keine Lücken festgestellt.**
