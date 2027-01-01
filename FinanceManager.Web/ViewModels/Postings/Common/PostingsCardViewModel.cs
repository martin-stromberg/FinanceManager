using FinanceManager.Shared;
using Microsoft.Extensions.Localization;
using FinanceManager.Domain.Attachments;

namespace FinanceManager.Web.ViewModels.Postings.Common;


/// <summary>
/// View model for a posting card. Responsible for loading a single posting by id and exposing card fields and ribbon actions.
/// </summary>
[FinanceManager.Web.ViewModels.Common.CardRoute("postings")]
public sealed class PostingsCardViewModel : BaseCardViewModel<(string Key, string Value)>
{
    /// <summary>
    /// Initializes a new instance of <see cref="PostingsCardViewModel"/>.
    /// </summary>
    /// <param name="sp">Service provider used to resolve required services such as the API client and localizer.</param>
    public PostingsCardViewModel(IServiceProvider sp) : base(sp) { }

    private int _reverseInProgress;

    /// <summary>
    /// Identifier of the currently loaded posting.
    /// </summary>
    public Guid Id { get; private set; }

    /// <summary>
    /// The loaded posting DTO or <c>null</c> when no posting is loaded.
    /// </summary>
    public PostingServiceDto? Posting { get; private set; }

    /// <summary>
    /// Identifier of the statement draft created by the reversal that produced this posting.
    /// Set by the card page from the validated <c>statementDraft</c> query parameter; controls
    /// the visibility of the linked <c>OpenStatementDraft</c> ribbon action.
    /// </summary>
    public Guid? ReversalStatementDraftId { get; set; }

    /// <summary>
    /// Title shown in the card header; falls back to the base title when no posting is loaded.
    /// </summary>
    public override string Title => Posting?.Subject ?? base.Title;

    /// <summary>
    /// Configure the view model with an identifier prior to initialization.
    /// </summary>
    /// <param name="id">Posting identifier to configure.</param>
    public void Configure(Guid id) => Id = id;

    /// <summary>
    /// Loads posting data for the specified identifier and builds the card record used by the UI.
    /// When <paramref name="id"/> is <see cref="Guid.Empty"/> an empty record is prepared.
    /// </summary>
    /// <param name="id">Identifier of the posting to load.</param>
    /// <returns>A task that completes when loading and record preparation has finished.</returns>
    /// <exception cref="OperationCanceledException">May be thrown if the ambient cancellation token is triggered by callers of underlying API calls (not directly used here).</exception>
    public override async Task LoadAsync(Guid id)
    {
        Id = id;
        Loading = true; SetError(null, null); RaiseStateChanged();
        try
        {
            if (id == Guid.Empty)
            {
                Posting = null;
                CardRecord = new CardRecord(new List<CardField>());
                return;
            }

            var api = ServiceProvider.GetRequiredService<IApiClient>();
            Posting = await api.Postings_GetByIdAsync(id);
            if (Posting == null)
            {
                SetError(api.LastErrorCode ?? "Error_PostingNotFound", api.LastError ?? string.Empty);
                CardRecord = new CardRecord(new List<CardField>());
                return;
            }

            CardRecord = await BuildCardRecordsAsync(Posting);
        }
        catch (Exception ex)
        {
            SetError(ApiClient.LastErrorCode ?? "Error_Unhandled", ApiClient.LastError ?? ex.Message);
            CardRecord = new CardRecord(new List<CardField>());
        }
        finally
        {
            Loading = false; RaiseStateChanged();
        }
    }

    /// <summary>
    /// Builds the <see cref="CardRecord"/> representing the posting for rendering in the card UI.
    /// </summary>
    /// <param name="p">Posting DTO to build the record from.</param>
    /// <returns>A task that resolves to the constructed <see cref="CardRecord"/>.</returns>
    private Task<CardRecord> BuildCardRecordsAsync(PostingServiceDto p)
    {
        var fields = new List<CardField>
        {
            new CardField("Card_Caption_Posting_Date", CardFieldKind.Text, text: p.BookingDate.ToString("d")),
            new CardField("Card_Caption_Posting_Valuta", CardFieldKind.Text, text: p.ValutaDate.ToString("d")),
            new CardField("Card_Caption_Posting_Amount", CardFieldKind.Currency, amount: p.Amount),
            new CardField("Card_Caption_Posting_Kind", CardFieldKind.Text, text: (p.Kind == PostingKind.Security && p.SecuritySubType.HasValue) ? $"Security-{p.SecuritySubType}" : p.Kind.ToString()),
            new CardField("Card_Caption_Posting_Recipient", CardFieldKind.Text, text: p.RecipientName ?? string.Empty),
            new CardField("Card_Caption_Posting_Subject", CardFieldKind.Text, text: p.Subject ?? string.Empty),
            new CardField("Card_Caption_Posting_Description", CardFieldKind.Text, text: p.Description ?? string.Empty)
        };

        // Markings: informal funding postings of account-linked savings plans and
        // actual-balance reports ("Istmeldung") get a visible flag on the detail card.
        if (p.Informal)
        {
            fields.Add(new CardField("Card_Caption_Posting_Informal", CardFieldKind.Boolean, boolValue: true));
        }
        if (p.IsReversal)
        {
            fields.Add(new CardField("Card_Caption_Posting_IsReversal", CardFieldKind.Boolean, boolValue: true));
        }
        if (p.IsReversed)
        {
            fields.Add(new CardField("Card_Caption_Posting_IsReversed", CardFieldKind.Boolean, boolValue: true));
        }
        if (p.SavingsPlanSubType.HasValue)
        {
            fields.Add(new CardField("Card_Caption_Posting_SavingsPlanSubType", CardFieldKind.Text,
                text: p.SavingsPlanSubType.Value.ToString(), lookupType: "Enum:SavingsPlanPostingSubType"));
        }

        var record = ApplyEnumTranslations(new CardRecord(fields, p));
        return Task.FromResult(record);
    }

    /// <summary>
    /// Returns ribbon register definitions used by the posting card UI including navigation and linked actions.
    /// </summary>
    /// <param name="localizer">Localizer used to resolve UI labels.</param>
    /// <returns>A list of <see cref="UiRibbonRegister"/> instances or <c>null</c> when none are provided.</returns>
    protected override IReadOnlyList<UiRibbonRegister>? GetRibbonRegisterDefinition(IStringLocalizer localizer)
    {
        var kindLower = Posting?.Kind.ToString().ToLowerInvariant() switch
        {
            "bank" => $"account/{Posting.AccountId}",
            "contact" => $"contact/{Posting.ContactId}",
            "savingsplan" => $"savings-plan/{Posting.SavingsPlanId}",
            "security" => $"security/{Posting.SecurityId}",
            _ => Posting?.Kind.ToString().ToLowerInvariant()
        };
        var nav = new UiRibbonTab(localizer["Ribbon_Group_Navigation"].Value, new List<UiRibbonAction>
        {
            new UiRibbonAction("Back", localizer["Ribbon_Back"].Value, "<svg><use href='icons/sprite.svg#back'/></svg>", UiRibbonItemSize.Large, false, null, () => { RaiseUiActionRequested("Back", kindLower); return Task.CompletedTask; }) { MobileShortcut = true }
        });

        var linked = new UiRibbonTab(localizer["Ribbon_Group_Linked"].Value, new List<UiRibbonAction>
        {
            new UiRibbonAction("OpenAccount", localizer["Ribbon_OpenAccount"].Value, "<svg><use href='icons/sprite.svg#external'/></svg>", UiRibbonItemSize.Small, Posting?.AccountId == null, null, () => { RequestOpenLinkedCard("accounts", Posting?.AccountId); return Task.CompletedTask; }),
            new UiRibbonAction("OpenContact", localizer["Ribbon_OpenContact"].Value, "<svg><use href='icons/sprite.svg#external'/></svg>", UiRibbonItemSize.Small, Posting?.ContactId == null, null, () => { RequestOpenLinkedCard("contacts", Posting?.ContactId); return Task.CompletedTask; }),
            new UiRibbonAction("OpenSavingsPlan", localizer["Ribbon_OpenSavingsPlan"].Value, "<svg><use href='icons/sprite.svg#external'/></svg>", UiRibbonItemSize.Small, Posting?.SavingsPlanId == null, null, () => { RequestOpenLinkedCard("savings-plans", Posting?.SavingsPlanId); return Task.CompletedTask; }),
            new UiRibbonAction("OpenSecurity", localizer["Ribbon_OpenSecurity"].Value, "<svg><use href='icons/sprite.svg#external'/></svg>", UiRibbonItemSize.Small, Posting?.SecurityId == null, null, () => { RequestOpenLinkedCard("securities", Posting?.SecurityId); return Task.CompletedTask; }),
            new UiRibbonAction("OpenStatementDraft", localizer["Ribbon_OpenStatementDraft"].Value, "<svg><use href='icons/sprite.svg#external'/></svg>", UiRibbonItemSize.Small, false, null, () => { RequestOpenLinkedCard("statement-drafts", ReversalStatementDraftId); return Task.CompletedTask; }) { Hidden = ReversalStatementDraftId == null },
            new UiRibbonAction("OpenAttachments", localizer["Ribbon_Attachments"].Value, "<svg><use href='icons/sprite.svg#attachment'/></svg>", UiRibbonItemSize.Small, Posting == null, null, () => { RequestOpenAttachments(AttachmentEntityKind.Posting, Id); return Task.CompletedTask; })
        });

        var reverseInProgress = _reverseInProgress != 0;
        // The Reverse action stays visible and active in every permanent business state (already
        // reversed, reversal posting, not reversible): the click-time validation delivers the
        // understandable reason instead of a tooltip-only permanent blockage. Disabled remains
        // exclusively for the transient states — no posting loaded yet (or failed to load) and a
        // validation/reversal run already in progress.
        var actionsDisabled = Posting == null || reverseInProgress;
        string? reverseTooltip = null;
        if (reverseInProgress)
        {
            reverseTooltip = localizer["Ribbon_Reverse_Tooltip_InProgress"].Value;
        }
        else if (Posting == null && Loading)
        {
            reverseTooltip = localizer["Ribbon_Reverse_Tooltip_Loading"].Value;
        }
        var actions = new UiRibbonTab(localizer["Ribbon_Group_Actions"].Value, new List<UiRibbonAction>
        {
            new UiRibbonAction("Reverse", localizer["Ribbon_Reverse"].Value, "<svg><use href='icons/sprite.svg#undo'/></svg>", UiRibbonItemSize.Large, actionsDisabled, reverseTooltip, async () =>
            {
                await ReverseAsync();
            })
        });
        return new List<UiRibbonRegister> { new UiRibbonRegister(UiRibbonRegisterKind.Actions, new List<UiRibbonTab> { nav, actions, linked }) };
    }

    // Postings do not support symbol assignment via the card UI; provide no-op implementations for abstract hooks
    /// <summary>
    /// Indicates whether symbol uploads are allowed for postings. Returns <c>false</c> as postings do not support symbols via the UI.
    /// </summary>
    /// <returns><c>false</c>.</returns>
    protected override bool IsSymbolUploadAllowed() => false;

    /// <summary>
    /// Returns the attachment parent kind and id for symbol uploads. For postings symbol assignment is not supported and a default value is returned.
    /// </summary>
    /// <returns>A tuple containing the <see cref="AttachmentEntityKind.Posting"/> and an empty Guid as parent id.</returns>
    protected override SymbolParentRef GetSymbolParent()
        => new(AttachmentEntityKind.Posting, Guid.Empty);

    /// <summary>
    /// No-op symbol assignment implementation for postings. Postings do not support symbol assignment via the card UI.
    /// </summary>
    /// <param name="attachmentId">Attachment id to assign or <c>null</c> to clear; ignored for postings.</param>
    /// <returns>A completed task.</returns>
    protected override Task AssignNewSymbolAsync(Guid? attachmentId) => Task.CompletedTask;

    /// <summary>
    /// Validates an uploaded symbol for the posting. Postings do not accept symbols and this returns <c>null</c>.
    /// </summary>
    /// <param name="stream">Stream containing uploaded file data.</param>
    /// <param name="fileName">Original file name.</param>
    /// <param name="contentType">MIME type of the uploaded file.</param>
    /// <returns>A task that resolves to <c>null</c> because postings do not support symbols.</returns>
    public override Task<Guid?> ValidateSymbolAsync(System.IO.Stream stream, string fileName, string contentType)
        => Task.FromResult<Guid?>(null);

    /// <summary>
    /// Reloads the current posting by reloading the card for the current <see cref="Id"/>.
    /// </summary>
    /// <returns>A task that completes when reload has finished.</returns>
    public override Task ReloadAsync()
        => LoadAsync(Id);

    /// <summary>
    /// Maps the first machine-readable validation error kind of a negative validation result to the
    /// resource key of its understandable localized feedback. The four business-meaningful kinds get
    /// kind-specific keys; ownership/existence kinds, unclassified or unknown values and the
    /// <c>null</c> result fall back to the generic key.
    /// </summary>
    /// <param name="validation">The negative validation result, or <c>null</c> for an unusable response.</param>
    /// <returns>The resource key to resolve through the localizer.</returns>
    private static string MapReversalValidationErrorKey(ReversalValidationDto? validation)
    {
        var kind = validation?.ErrorKinds?.FirstOrDefault();
        return kind switch
        {
            ReversalValidationErrorKind.AlreadyReversed => "Error_ReverseNotPossible_AlreadyReversed",
            ReversalValidationErrorKind.IsReversal => "Error_ReverseNotPossible_IsReversal",
            ReversalValidationErrorKind.PartiallyReversedGroup => "Error_ReverseNotPossible_PartiallyReversedGroup",
            ReversalValidationErrorKind.NoBankDraftSource => "Error_ReverseNotPossible_NoBankDraftSource",
            _ => "Error_ReverseNotPossible_Generic"
        };
    }

    /// <summary>
    /// Validates the click-time reversibility of the current posting for the UI flow. A positive
    /// validation result is returned unchanged; a negative or unusable result produces the
    /// immediate localized card feedback and is returned as <c>null</c> so the caller stops before
    /// any confirmation. Transport, cancellation and JSON failures degrade to the generic feedback;
    /// the auth specialization is never swallowed because the login redirect mechanism relies on it.
    /// </summary>
    /// <param name="api">The API client used for the click-time reversal validation.</param>
    /// <returns>The positive validation result, or <c>null</c> when the reversal must not continue.</returns>
    private async Task<ReversalValidationDto?> ValidateReversalForUiAsync(IApiClient api)
    {
        ReversalValidationDto? validation;
        try
        {
            validation = await api.Postings_ValidateReversalAsync(Id);
        }
        catch (FinanceManager.Shared.ApiAuthenticationRequiredException)
        {
            // Never swallow the auth specialization: the login redirect mechanism relies on it.
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            validation = null;
        }
        if (validation?.IsValid == true)
        {
            return validation;
        }
        var key = MapReversalValidationErrorKey(validation);
        // No non-localized fallback text: the resource-key lookup in SetError resolves the
        // localized feedback; never surface the raw server error text or an exception message here.
        SetError(key, string.Empty);
        return null;
    }

    /// <summary>
    /// Executes the confirmed reversal: calls the reverse API, navigates to the created reversal
    /// posting carrying the statement draft created by the reversal as a query parameter, or
    /// reloads the card when no reversal id was returned.
    /// </summary>
    /// <param name="api">The API client used to execute the confirmed reversal.</param>
    private async Task ExecuteConfirmedReverseAsync(IApiClient api)
    {
        Loading = true; SetError(null, null); RaiseStateChanged();
        try
        {
            var result = await api.Postings_ReverseAsync(Id);
            if (result == null)
            {
                SetError(api.LastErrorCode ?? "Error_ReverseNotPossible_Generic", api.LastError ?? string.Empty);
                return;
            }
            // Navigate to the first created reversal posting, carrying the statement draft
            // created by the reversal as a query parameter so the new card can link to it.
            var reversalId = result.CreatedReversalIds.FirstOrDefault();
            if (reversalId != Guid.Empty)
            {
                RaiseUiActionRequested("NavigateToPosting", $"{reversalId}?statementDraft={result.StatementDraftId}");
            }
            else
            {
                await ReloadAsync();
            }
        }
        catch (Exception ex)
        {
            SetError("Error_Unhandled", api.LastError ?? ex.Message);
        }
        finally
        {
            Loading = false; RaiseStateChanged();
        }
    }

    /// <summary>
    /// Reverses the current posting by calling the API and navigates to the created reversal posting on success.
    /// Before any confirmation the click-time validation decides reversibility: a negative or unusable
    /// result produces an immediate localized card feedback without dialog and without a reverse call.
    /// </summary>
    private async Task ReverseAsync()
    {
        if (Posting == null) return;
        if (Interlocked.CompareExchange(ref _reverseInProgress, 1, 0) != 0) return;
        // Disable the ribbon action immediately: with disabled confirmations the confirmation
        // service resolves asynchronously, so without this refresh the action would stay seemingly
        // active (but inert) until the API call flips Loading. The guard already covers the
        // validation wait window, so a retrigger ends inertly instead of double-validating.
        RaiseStateChanged();
        try
        {
            var api = ServiceProvider.GetRequiredService<IApiClient>();
            var validation = await ValidateReversalForUiAsync(api);
            if (validation == null) return;

            var confirmed = await ConfirmationService.ConfirmAsync(new FinanceManager.Web.Services.ConfirmationRequest(
                TitleResourceKey: "Confirmation_ReversePosting_Title",
                MessageResourceKey: "Confirmation_ReversePosting_Message",
                ContextId: $"ReversePosting:{Id}",
                Severity: FinanceManager.Web.Services.ConfirmationSeverity.Warning));
            if (!confirmed) return;
            await ExecuteConfirmedReverseAsync(api);
        }
        finally
        {
            Interlocked.Exchange(ref _reverseInProgress, 0);
            // The ribbon's Reverse disabled state depends on the in-progress guard; the guard can
            // outlive the last Loading-triggered state change (error paths raise Loading=false while
            // the guard is still held), so the release must refresh the ribbon explicitly.
            RaiseStateChanged();
        }
    }
}
