# Anforderung

## Original

> Leider ging unsere Sitzung verloren. Es gibt einen PR gegen staging. In den Repos msTools.Updater und msTools.Web.Blazor laufen gerade pre-release-actions oder sind eventuell schon durch. Die neuen Versionen unterstützen nun .NET 11. Nutze sie bitte und bring das in den aktuellen PR rein.

## Strukturierte Anforderung

Im offenen PR #692 (`staging` ← `task/issue-655-…`) sind die fertigen .NET-11-fähigen Vorabreleases der internen msTools-Pakete zu berücksichtigen:

- `msTools.Updater`: auf die aktuelle Vorabversion mit `net11.0`-Target anheben und als vendored lokale NuGet-Quelle aktualisieren.
- `msTools.Web.Blazor`: Verfügbarkeit und Kompatibilität der aktuellen Vorabversion prüfen und im Projekt verwenden, soweit das mit den bestehenden Projektentscheidungen vereinbar ist.
- Die Änderung soll in denselben PR gegen `staging` gelangen.
- Restore, Build und relevante Tests müssen erfolgreich bleiben.
- Paket-Herkunft und Prüfsumme sind nach dem projekteigenen Prozess für vendored Dependencies nachzuweisen.

## Verbindlicher fachlicher Kontext

- Der Branch migriert FinanceManager bereits auf `net11.0` (Issue #655).
- `msTools.Web.Blazor` wurde im Zuge der CSP-`style-src`-Härtung bewusst aus der produktiven Nutzung entfernt und durch eine lokale, CSP-kompatible LoadingBar ersetzt (`Docs/maintenance/mstools-web-blazor-integration.md`). Eine Wieder-Einbindung ohne CSP-kompatible Komponentenänderung wäre ein Rückschritt.
