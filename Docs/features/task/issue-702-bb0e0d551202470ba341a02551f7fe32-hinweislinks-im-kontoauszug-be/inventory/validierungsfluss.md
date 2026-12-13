# Validierungsfluss: PRELIMINARY_POSTINGS_WILL_BE_REVERSED

## 1. Erzeugung (serverseitig)

`FinanceManager.Infrastructure/Statements/StatementDraftService.cs` in `ValidateAsync` (Kontext Zeilen 2312–2319):

```csharp
if (!draft.IsPreliminary && draft.DetectedAccountId.HasValue)
{
    var hasPreliminary = await _db.Postings.AsNoTracking().AnyAsync(p => p.AccountId == draft.DetectedAccountId.Value && p.Kind == PostingKind.Bank && p.IsPreliminary && !p.ReversedByPostingId.HasValue, ct);
    if (hasPreliminary)
    {
        messages.Add(new("PRELIMINARY_POSTINGS_WILL_BE_REVERSED", "Warning", $"Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED|/list/postings/account/{draft.DetectedAccountId.Value}", draft.Id, null, "accounts", draft.DetectedAccountId.Value));
    }
}
```

Fakten:

- Bedingung: nicht-vorläufiger Entwurf + erkanntes Konto + mindestens eine vorläufige, noch nicht stornierte Bankbuchung.
- `EntryId` ist `null` → allgemeine (draft-bezogene) Nachricht; nur solche rendert das Panel als Linkliste.
- Das `Message`-Feld ist **kein** lokalisierter Text, sondern ein Übersetzungsschlüssel mit Pipe-Parametern: `Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED|/list/postings/account/{guid}`.
- Das Pipe-Segment 2 trägt den Pfad **mit führendem Slash** — root-absolut.
- Gleichzeitig werden `RelatedRecordKind="accounts"` und `RelatedRecordId=accountId` mitgegeben.
- Vergleich mit anderen Nachrichten im selben Codeblock: `SAVINGSPLAN_DUE` (Zeile 2309) nutzt Pipe-Segmente nur für Fachdaten (`plan.Name`, `effectiveDue:d`); kein weiterer Validierungshinweis enthält einen Pfad (repoweite Suche nach `"Validation_…|/` ohne weitere Treffer).

## 2. DTO und Transport

`FinanceManager.Shared/Dtos/Statements/DraftValidationMessageDto.cs:14-21`:

```csharp
public sealed record DraftValidationMessageDto(
    string Code, string Severity, string Message, Guid DraftId, Guid? EntryId,
    string? RelatedRecordKind = null, Guid? RelatedRecordId = null);
```

- `Message`: dokumentiert als „Localized/user-readable message" — tatsächlich aber Pipe-codierter Schlüssel.
- `RelatedRecordKind`: dokumentiert als „card route kind of a related record (for example savings-plans)" — die **Karten**-Route, nicht die Listen-Route.
- `DraftValidationResultDto` (`FinanceManager.Shared/Dtos/Statements/DraftValidationResultDto.cs:10`): `record DraftValidationResultDto(Guid DraftId, bool IsValid, IReadOnlyList<DraftValidationMessageDto> Messages)` plus `BudgetImpact`-Eigenschaft.

Transportweg:

- REST: `StatementDraftsController.cs` (`POST …/validate` um Zeile 879–895) → JSON.
- Interner Client: `FinanceManager.Shared/ApiClient.StatementDrafts.cs:466-484` (`StatementDrafts_ValidateAsync`, `…_ValidateEntryAsync`) und `IApiClient.cs:1330-1336`.
- Service-Vertrag: `FinanceManager.Application/Statements/IStatementDraftService.cs:283` (`ValidateAsync`).
- Auch im Buchungsergebnis eingebettet: `BookingResult.cs:13` und `StatementDraftBookingResultDto.cs:16` tragen `DraftValidationResultDto Validation`.

## 3. UI-Einbettung und Lokalisierung

Aufrufkette in der UI:

- `StatementDraftCardViewModel.cs` (~Zeile 490–515): `ValidateAsync` ruft `ApiClient.StatementDrafts_ValidateAsync`, speichert `LastValidationResult`, propagiert Entry-Nachrichten an `StatementDraftEntriesListViewModel.ApplyValidationMessages` und öffnet das `ValidationResultPanel` als Embedded Panel (`EmbeddedPanelSpec`, Position `AfterRibbon`). Ein zweiter Einbettungspunkt um Zeile 602 (Buchungslauf mit Warnungen).
- Lokalisierung des Pipe-Formats an **vier** Stellen (alle implementieren dasselbe `Key|param1|param2`-Parsing mit `DateTime.TryParse`-Heuristik):
  1. `ValidationResultPanel.razor:106-158` (`GetLocalizedMessage`)
  2. `StatementDraftEntriesListViewModel.cs` ab Zeile 802
  3. `QuickEditTable.razor:161`
  4. `BudgetImpactValidationPanel.razor:67` bzw. `BudgetImpactSummaryPanel.razor:67` (für Budget-Impact-Nachrichten)
- resx-Einträge `Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED` (je Zeile ~2850):
  - `Pages.de.resx`: „Vorläufige Buchungen für dieses Konto werden beim Buchen storniert."
  - `Pages.en.resx` / `Pages.resx`: englische/neutrale Variante (vorhanden).
  - Der Text enthält **keinen** `{0}`-Platzhalter — der Pfad-Parameter wird bei der Anzeige verworfen, er dient ausschließlich dem Linkaufbau.

## 4. Linkerzeugung im ValidationResultPanel

`FinanceManager.Web/Components/Shared/ValidationResultPanel.razor`:

- Zeile 24: nur Nachrichten mit `EntryId is null` werden gelistet.
- Zeile 33: `<a class="validation-result-related-link" href="@relatedRecordUrl">` — `href` aus dynamisch gebauter Variable.
- `BuildRelatedRecordUrl` (Zeile 78–104), zwei Wege:

**Weg A — Pipe-Pfad (der fehlerhafte Spezialfall), Zeile 83–90:**

```csharp
if (message.Message.StartsWith("Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED", ...) && message.Message.Contains('|'))
{
    var parts = message.Message.Split('|');
    if (parts.Length > 1 && !string.IsNullOrWhiteSpace(parts[1]) && parts[1].StartsWith("/"))
    {
        return $"{parts[1].Trim()}?back={Uri.EscapeDataString(currentUrl)}";
    }
}
```

- Verlangt explizit `StartsWith("/")` — koppelt das Panel an das root-absolute Serverformat.
- Hängt `?back=` an. `currentUrl` = `NavigationManager.ToBaseRelativePath(NavigationManager.Uri)` (Zeile 80) — liefert den Pfad **ohne** führenden Slash und ohne PathBase-Präfix (vgl. `MainLayout.razor:233-234`). Der back-Parameter ist damit selbst korrekt; das Ziel vor dem `?` ist das Problem.
- Query-Zusammensetzung: einfache Stringverkettung mit festem `?` — bei einem Ziel mit eigener Query wäre das fehlerhaft; aktuell hat das Ziel keine.

**Weg B — generischer RelatedRecord-Pfad, Zeile 92–103:**

```csharp
return $"card/{kind}/{message.RelatedRecordId}?back={Uri.EscapeDataString(currentUrl)}";
```

- **Relativ** (kein führender Slash) → korrekt unter PathBase, vom bUnit-Test `GeneralMessage_WithRelatedRecord_RendersCardLink` gepinnt (`card/savings-plans/{id}?back=…`).
- Erzeugt aber eine **Karten**-Route (`card/accounts/{id}`), nicht die Buchungsliste (`list/postings/account/{id}`) — fachlich anderes Ziel.
- Für die PRELIMINARY-Nachricht greift Weg B nicht, weil Weg A vorher returnt.

Verbrauch des `back`-Parameters (Kontext für die Korrektheit der Query): `CardPage.razor:98/116`, `ListPage.razor:101`, `BudgetReport.razor:22` als `[SupplyParameterFromQuery]`; Zurück-Navigation nutzt die relativen Pfade (z. B. `CardPage.razor:268/281`, `GenericCardPage.razor:773` — allesamt ohne führenden Slash).

## 5. API-/MCP-Konsumenten des Formats

| Konsument | Stelle | Verwendung |
|---|---|---|
| REST-API | `StatementDraftsController.cs` ~879–895 | Liefert `DraftValidationResultDto` als JSON; externe Clients sehen den rohen Pipe-String in `message`. |
| Interner ApiClient | `FinanceManager.Shared/ApiClient.StatementDrafts.cs:466-484` | Typsicher deserialisiert, Format unverändert. |
| MCP `fm_statement_draft_validate` | `FinanceManager.Web/Mcp/Tools/FmStatementDraftValidateTool.cs` (Handler, Ausgabe um Zeile 275–293) | Gibt `message` roh im `untrusted_data`-Wrapper aus; Beschreibungstext weist ausdrücklich darauf hin, dass Nachrichten „system-generated" sind und Datensatzfragmente enthalten können. `RelatedRecordKind`/`RelatedRecordId` werden als eigene Felder des `Finding`-Records (Zeile 309) mit ausgegeben. |
| MCP `fm_statement_draft_prepare_booking` | `FinanceManager.Web/Mcp/Tools/FmStatementDraftPrepareBookingTool.cs` ~100–180 | Wertet nur `Severity`/`EntryId` aus (Error-/Warning-Zählung, Blocker), parst **keine** Pipe-Segmente; reicht `validation.Messages` aber als Daten weiter. |
| UI-Lokalisierer | 4 Stellen, s. o. | Parsen `Key|params` — erwarten das Format. |
| Buchungs-Pipeline | `BookingResult.Validation` | Gleiche DTO-Struktur beim Buchungslauf. |

Konsequenz für Kompatibilität: Das Pipe-Format in `Message` ist ein de-facto-Vertrag gegenüber REST- und MCP-Konsumenten. Der Pfad `/list/postings/account/…` ist ein **UI-internes** Navigationsziel, das über diesen Vertrag nach außen sichtbar ist. Eine strukturierte Übergabe des Linkziels (z. B. neue DTO-Felder) müsste additive Kompatibilität beachten; `DraftValidationMessageDto` ist ein positionaler Record — neue Parameter bräuchten Default-Werte (analog zur Backup-Regel in `AGENT.md` ist das bei Records mit Defaults deserialisierungsfreundlich).

## 6. Verwandte Beobachtung

`BudgetImpactValidationPanel`/`BudgetImpactSummaryPanel` parsen ebenfalls Pipe-Nachrichten, erzeugen aber keine Links — für diese Fehlerklasse irrelevant, bei einer Formatänderung des Pipe-Vertrags aber mitzudenken.
