# Usability-Review

## Ergebnis

**Status:** Keine Befunde

## Befunde

Keine.

## Geprüfte Interaktionen

Liste der aus der Anforderung geprüften Benutzerinteraktionen:

- **Ribbon-Aktion „Stornieren" (`Ribbon_Reverse`) in der Posting-Detailkarte auslösen** → unauffällig. Die Aktion ist in der Ribbon-Gruppe „Aktionen" sichtbar und verständlich beschriftet (de: „Stornieren", en: „Reverse", Icon `undo`). Bereits stornierte Buchungen bzw. Storno-Buchungen deaktivieren die Aktion (`IsReversed`/`IsReversal`), sodass eine unmögliche Stornierung gar nicht erst angeboten wird.
- **Bestätigungsdialog vor der Stornierung sehen und verstehen** → unauffällig. `ReverseAsync()` ruft vor jedem API-Aufruf `IConfirmationService.ConfirmAsync` mit `ConfirmationSeverity.Warning` auf. Der Dialog (`ConfirmDialog.razor`) ist modal (vollflächiger, abdunkelnder Layer mit `backdrop-filter`, `role="dialog"`, `aria-modal`), lokalisiert in de/en über neue resx-Keys (`Confirmation_ReversePosting_Title`/`_Message`). Der deutsche Text („Die Buchung und alle Buchungen ihrer Buchungsgruppe werden storniert. … Dieser Vorgang kann nicht rückgängig gemacht werden. Fortfahren?") beschreibt Tragweite und Irreversibilität für Laien nachvollziehbar; der Begriff „Buchungsgruppe" ist leicht technisch, für die Entscheidung aber nicht vorausgesetzt — die Warnung „es können weitere zusammenhängende Buchungen betroffen sein" kommt auch ohne Datenmodellkenntnis an.
- **Stornierung bestätigen** → unauffällig. Primärbutton „Bestätigen" (`Btn_Confirm`) löst `SetResult(true)` aus; danach erfolgen API-Aufruf und die bisherige Navigation zur erzeugten Storno-Buchung. Handler ist vollständig verdrahtet: Die ViewModels werden per `ActivatorUtilities.CreateInstance(Services, …)` aus demselben Scoped-`IServiceProvider` erzeugt, in dem `IConfirmationService` als Scoped-Service registriert ist (`HttpClientExtensions.cs:158`) — Dialog-Host und ViewModel teilen daher dieselbe Service-Instanz, der Dialog erscheint tatsächlich.
- **Stornierung abbrechen** → unauffällig. Drei gleichwertige, sichere Abbruchwege: Button „Abbrechen", X-Schließen-Button (`Btn_Close`) und Klick auf den abgedunkelten Hintergrund — alle führen zu `Cancel()`/`SetResult(false)`, `ReverseAsync` endet ohne API-Aufruf und ohne Zustandsänderung. Der initiale Fokus liegt bewusst auf „Abbrechen" (sicherer Default bei destruktiver Aktion, kein versehentliches Bestätigen per Enter).
- **Deaktivierte Benutzeroption „Bestätigungsdialoge anzeigen"** → unauffällig. `ConfirmationService` liest `ShowConfirmations` lazy über das Benutzerprofil, cached pro Scope und liefert bei deaktivierter Option sofort `true` — Ablauf dann identisch zum bisherigen Verhalten ohne Dialog, kein Browser-`confirm()`. Bei nicht lesbarer Option gilt der sichere Fallback „Dialog anzeigen".
- **Erreichbarkeit des Dialogs im Layout** → unauffällig. Die Verlagerung des `ConfirmationDialogHost` aus `.card-page-content` heraus (`CardPage.razor`) behebt ein reales Sichtbarkeitsproblem: Das `backdrop-filter` des Panels hätte den `position:fixed`-Dimmer auf die Panel-Fläche begrenzt; nun überdeckt der Layer den gesamten Viewport, Klicks außerhalb des Panels brechen korrekt ab.

Anmerkungen ohne Befund-Charakter (Maßstab ist die Kundenanforderung, die all das nicht verlangt): Der Bestätigen-Button ist generisch („Bestätigen") statt aktionsspezifisch („Stornieren") — durch Titel „Stornierung bestätigen" und erläuternden Text ist der Kontext dennoch eindeutig, und `ConfirmDialog` folgt damit dem einheitlichen Muster aller bestehenden Bestätigungsdialoge. Eine Escape-Tastenbedienung zum Abbrechen existiert nicht; Tastaturnutzende erreichen den vorfokussierten „Abbrechen"-Button jedoch unmittelbar per Enter/Leertaste.

## Geprüfte Dateien

Liste aller geprüften UI-Dateien (Diff `git diff 60e093e2`, UI-relevante Dateien sowie die zur Beurteilung der Aktionswirksamkeit herangezogenen Dialog-Infrastruktur-Dateien):

- `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`
- `FinanceManager.Web/Components/Pages/CardPage.razor`
- `FinanceManager.Web/Resources/Pages.de.resx`
- `FinanceManager.Web/Resources/Pages.en.resx`
- `FinanceManager.Web/Resources/Pages.resx`
- `FinanceManager.Web/Components/Shared/ConfirmDialog.razor` (Kontext, unverändert)
- `FinanceManager.Web/Components/Shared/ConfirmationDialogHost.razor` (Kontext, unverändert)
- `FinanceManager.Web/Services/ConfirmationService.cs` (Kontext, unverändert)
- `FinanceManager.Web/wwwroot/css/app.css` / `theme.Dark.css` (Dialog-Darstellung, Kontext)

Nicht UI-relevant und daher nicht geprüft: `AGENT.md`, Test- und E2E-Dateien, Dokumentationsdateien.
