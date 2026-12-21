# Bestandsaufnahme: Kreditkarten-Auszugzuordnung

Analysiert wurden Kandidatenanzeige, Split-Zuordnung und erneute Buchungsprüfung für die Anforderung in `requirement.md`. Keine Produktivdateien oder Tests wurden geändert.

## Zusammenfassung

- `StatementDraftEntryCardViewModel.GetRibbonRegisterDefinition` schließt mit `DetectedAccountId == null` den Kreditkartenkandidaten aus.
- Der verwendete Listenendpunkt begrenzt serverseitig auf drei Ergebnisse, obwohl das ViewModel `take: 200` übergibt.
- Assign/Speichern enthält bereits die CreditCard-Ausnahme; ebenso die Split-Validierung. Diese Validierung ist jedoch an den Zahlungspartner-Typ gekoppelt.
- Der dedizierte Kandidatenvertrag fehlt in `IStatementDraftService`, `IApiClient`, Controller und Client.
- Test-Ausgangszustand: Sandbox-Läufe aller drei Suites scheitern vor Teststart an NuGet.Config-Zugriff. Der genehmigte Unit-Lauf außerhalb der Sandbox bestand: 3600 erfolgreich, 0 fehlgeschlagen, 0 übersprungen (Exit 0). Details siehe [Tests](inventory/tests.md).

## Details

- [Datenmodell und Enum](inventory/models.md)
- [Logik und Verträge](inventory/logic.md)
- [Tests und Voraussetzungen](inventory/tests.md)

Es wird keine projektweite Konvention geändert. Strukturregeln für neue Tests gelten; Bestandsausnahme E3 betrifft vorhandene ViewModel-/Statement-Tests, E1/E5 den vorhandenen Overlay-/Ressourcenbestand.

