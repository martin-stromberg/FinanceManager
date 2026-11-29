# Anforderung – Schritt 3: Hilfeseiten ins Anwendungslayout integrieren (Issue #628)

## Quelle

Issue https://github.com/martin-stromberg/FinanceManager/issues/628: „Integration der Suche in das Layout" (Titel spricht von „Suche", der Text beschreibt aber die Hilfe-Seiten — fachlich: Hilfe-Integration).

## Ausgangslage (aus dem Issue)

Die Hilfeseiten sind losgelöst vom Layout der Anwendung. Ruft der Anwender die Hilfe auf, besteht dort keine Möglichkeit, direkt zur eigentlichen Anwendung zurück zu navigieren.

## Ziel

- Die Hilfeseiten werden in das Anwendungslayout integriert: Die Programmmenüleiste (das reguläre App-Layout mit Menü/Ribbon-Bereich) ist auch auf Hilfeseiten verfügbar.
- Die Hilfe stellt sich als Teil der Anwendung dar; der Anwender kann ohne Browser-Zurück in die Anwendung zurück.

## Nicht-Ziele

- Kein inhaltlicher Umbau der Hilfe-Seiten selbst (Texte/Struktur bleiben).
- Kein neues Hilfe-System — die vorhandene Infrastruktur (`HelpLayout`, `HelpPageView`, `HelpHub`, `HelpController`) wird genutzt/angepasst.

## Akzeptanzkriterien

- Jede Hilfeseite zeigt die Anwendungs-Menüleiste (Menüband bzw. Layout-Chrome) wie normale App-Seiten.
- Navigation von der Hilfe zurück in die Anwendung ist direkt über die Menüleiste möglich (z. B. Hilfe-Link führt zurück bzw. normale Menüeinträge sind erreichbar).
- Die Hilfe-Inhalte bleiben korrekt dargestellt (keine Layout-Brüche, resx-Lokalisierung unverändert).
- E2E-/Abnahme-Nachweis: Screenshot einer Hilfeseite mit sichtbarer Menüleiste.

## Status-Dokumentation

Status der Aufgabe wird im Issue #628 dokumentiert (Bundle-Regel).
