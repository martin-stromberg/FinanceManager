← [Zurück zur Übersicht](index.md)

# Kontakte — Business Rules

## Aliaszugriff nur für Kontakt-Eigentümer

**Beschreibung:** Aliasnamen dürfen nur für Kontakte des angemeldeten Benutzers gelesen oder geändert werden.

**Bedingungen:**
- Kontakt existiert.
- Kontakt gehört zum aktuellen Benutzer.

**Verhalten:**
- Wenn Eigentümer passt: Aliasliste verfügbar.
- Sonst: Kein Zugriff auf Aliasdaten.

**Umsetzung:** `ContactService.ListAliases` mit Ownership-Prüfung.

## Kontaktzusammenführung mit Referenzumschreibung

**Beschreibung:** Beim Merge werden abhängige Referenzen auf den Zielkontakt umgebogen.

**Bedingungen:**
- Quell- und Zielkontakt sind gültig und benutzergebunden.

**Verhalten:**
- Zuordnungen werden auf den Zielkontakt übertragen.
- Bei Kontoauszugs-Entwurfszeilen bleibt die Provenienz der Kontaktzuordnung erhalten: Eine vorher manuell geschützte Zuordnung ist auch nach der Übertragung auf den Zielkontakt reklassifikationsgeschützt; eine automatische Zuordnung bleibt automatisch.
- Quellkontakt wird aus aktiver Verwendung entfernt.

**Umsetzung:** `ContactsController` (`/merge`) mit Service-Logik zur Konsolidierung; Entwurfszeilen werden über `AssignContactWithoutAccounting(target.Id, manual)` mit der vorher gelesenen `IsContactManual`-Provenienz umgeschrieben.

## Mehrere passende Kontakte erzeugen keine Importautomatik

**Beschreibung:** Namen und Alias-Muster steuern zwar die automatische Kontakterkennung von Kontoauszügen, dürfen aber keine unbewusste Auswahl unter mehreren gleichermaßen passenden Kontakten erzeugen.

**Bedingungen:**
- Empfänger oder — bei einem eindeutig erkannten Zahlungsvermittler — Verwendungszweck einer Kontoauszugszeile passt zu mehreren distinkten Kontakten oder deren Alias-Mustern.
- Die Zeile trägt keine manuell geschützte Kontaktzuordnung.

**Verhalten:**
- Die Kontoauszugsklassifikation ordnet keinen Kontakt automatisch zu; eine vorhandene nicht manuelle Zuordnung wird entfernt.
- Die automatische Anlage eines bekannten Kontakts wird unterdrückt.
- Die zutreffenden Kontakte werden auf der Karte der Entwurfszeile im leeren Kontakt-Auswahlfeld zur manuellen Auflösung angeboten.
- Derselbe Kontakt zählt auch bei mehreren Trefferquellen nur einmal und erzeugt allein keine Mehrdeutigkeit.

**Umsetzung:** Zentrale Matching-Regeln im Bereich [Kontoauszüge und Import](../kontoauszuege-und-import/business-rules.md) über `ContactMatcher`; die Kontaktverwaltung liefert Namen und Alias-Muster.
