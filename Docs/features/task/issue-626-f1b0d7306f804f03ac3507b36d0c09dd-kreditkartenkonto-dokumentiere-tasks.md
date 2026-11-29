# Tasks: Kreditkartenkonto dokumentieren (Issue #626)

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Dokumentation Konten | `AccountType`-Werte (`Giro`, `Savings`, `CreditCard`) in `Docs/help/konten-und-buchungen/datenmodell.md` am Feld `Account.Type` ergänzen | Offen | — |
| 2 | Dokumentation Konten | Kontotyp „Kreditkartenkonto" in `Docs/help/konten-und-buchungen/beschreibung.md` einordnen (Funktionsweise-Absatz, Beispiel- und Einschränkungs-Bullets) | Offen | — |
| 3 | Dokumentation Konten | Regel „Kreditkartenkonten sind nicht mit Sparplänen verknüpfbar" in `Docs/help/konten-und-buchungen/business-rules.md` anlegen (mit Verweis auf `sparplaene/business-rules.md`) | Offen | — |
| 4 | Dokumentation Import | `SplitDraftId` in `Docs/help/kontoauszuege-und-import/datenmodell.md` nachtragen (Entry-Tabellenzeile, `UploadGroupId`-Beschreibung, Beziehungs-Bullet, Mermaid-Kante) | Offen | — |
| 5 | Dokumentation Import | Regel „Aufteilung (Split) einer Entwurfszeile" in `Docs/help/kontoauszuege-und-import/business-rules.md` anlegen (`SPLIT_*`-Codes, Rahmenbedingungen, Buchungswirkung) | Offen | — |
| 6 | Dokumentation Import | Regel „Kreditkarten-Abrechnungen buchen nur indirekt" in `Docs/help/kontoauszuege-und-import/business-rules.md` anlegen (`CARD_REQUIRES_PARENT`, `CommitAsync`/`BookCoreAsync`/`SetAccountAsync`-Regeln) | Offen | — |
| 7 | Dokumentation Import | Split-Absatz, Beispiel und Einschränkung in `Docs/help/kontoauszuege-und-import/beschreibung.md` ergänzen | Offen | — |
| 8 | Dokumentation Import | Anwenderschritt „Aufteilung (Split) zuordnen" in `Docs/help/kontoauszuege-und-import/ablauf-anwender.md` einfügen | Offen | — |
| 9 | Dokumentation MCP | Rückverweis auf `kontoauszuege-und-import/business-rules.md` in `Docs/help/mcp-server/business-rules.md` (Regel „Kreditkarten-Abrechnungen buchen nur indirekt") ergänzen | Offen | — |
| 10 | Dokumentation README | Halbsatz zu Kreditkarten-Split im Kontoauszugs-Bullet der `README.md` mit Hilfe-Verweis ergänzen | Offen | — |
| 11 | Qualitätssicherung | Konsistenzprüfung: Fehlercodes/Bezeichner gegen Code prüfen, relative Markdown-Links auflösbar, Abgleich mit `Docs/help/mcp-server/`, Dateikonventionen (Rückverweis, Titelmuster) intakt | Offen | — |
