using FinanceManager.Application.Accounts;
using FinanceManager.Application.Contacts;
using FinanceManager.Application.Mcp;
using FinanceManager.Application.Savings;
using FinanceManager.Application.Securities;
using FinanceManager.Domain.Mcp;
using FinanceManager.Shared.Dtos.Postings;
using System.Text.Json;
using IPostingsQueryService = FinanceManager.Application.Postings.IPostingsQueryService;

namespace FinanceManager.Web.Mcp.Tools;

/// <summary>
/// Descriptor of the read tool <c>fm_postings_query</c> (T02): posting query per context
/// (account, contact, savings plan or security) with period and full-text filter.
/// Scope: (Buchungen, Lesen).
/// </summary>
public sealed class FmPostingsQueryDescriptor : McpToolDescriptorBase
{
    /// <summary>Tool name.</summary>
    public const string ToolName = "fm_postings_query";

    /// <summary>Creates the descriptor.</summary>
    public FmPostingsQueryDescriptor() : base(
        "{\"type\":\"object\",\"properties\":{\"accountId\":{\"type\":\"string\",\"format\":\"uuid\",\"description\":\"Bank-posting context (exactly one context id required).\"},\"contactId\":{\"type\":\"string\",\"format\":\"uuid\",\"description\":\"Contact-posting context.\"},\"savingsPlanId\":{\"type\":\"string\",\"format\":\"uuid\",\"description\":\"Savings-plan-posting context.\"},\"securityId\":{\"type\":\"string\",\"format\":\"uuid\",\"description\":\"Security-posting context.\"},\"q\":{\"type\":\"string\",\"description\":\"Optional search text (not supported in the securityId context).\"},\"from\":{\"type\":\"string\",\"format\":\"date\",\"description\":\"Inclusive start date (UTC).\"},\"to\":{\"type\":\"string\",\"format\":\"date\",\"description\":\"Inclusive end date (UTC).\"},\"skip\":{\"type\":\"integer\",\"minimum\":0},\"take\":{\"type\":\"integer\",\"minimum\":1,\"maximum\":200}},\"additionalProperties\":false}")
    { }

    /// <inheritdoc />
    public override string Name => ToolName;

    /// <inheritdoc />
    public override string Description
        => "Queries postings of one context (account | contact | savings plan | security) with period and text filters. In the savings-plan context each posting carries 'informal' (true for funding postings of an account-linked plan — they document the funding source but never count into the plan's accumulated/expected amounts) and 'savingsPlanSubType' ('ActualReport' marks an actual-balance correction, 'Istmeldung'). Scope: (Buchungen, Lesen).";

    /// <inheritdoc />
    public override McpToolSecurityClass SecurityClass => McpToolSecurityClass.Lesend;

    /// <inheritdoc />
    public override IReadOnlyList<McpToolScope> RequiredScopes => new[]
    {
        new McpToolScope(McpDataType.Postings, McpRightKind.Read)
    };
}

/// <summary>
/// Handler of <c>fm_postings_query</c>: adapts the context queries of
/// <see cref="IPostingsQueryService"/>. Exactly one context id is required; anchors not
/// owned by the access owner yield an empty list (404 semantics). Posting text fields are
/// untrusted content and are emitted inside the marked <c>untrusted_data</c> wrapper.
/// Record-level filters act through the uniform anchor judgment of the queried context
/// (berechtigungsmodell.md §6, reconciliation contract #739): one verdict over the context
/// anchor — account type, contact category, savings-plan category or security category —
/// decides the whole response instead of a row-wise post-filtering after the paging.
/// The response carries the completeness metadata <c>totalCount</c> and <c>hasMore</c>;
/// the count runs on the identical SQL filter as the page.
/// </summary>
public sealed class FmPostingsQueryHandler : IMcpToolHandler
{
    private readonly IPostingsQueryService _postings;
    private readonly IAccountService _accounts;
    private readonly IContactService _contacts;
    private readonly ISavingsPlanService _savingsPlans;
    private readonly ISecurityService _securities;
    private readonly McpRecordScopeFilter _recordFilter;

    /// <summary>Creates the handler.</summary>
    /// <param name="postings">Query service for context postings.</param>
    /// <param name="accounts">Account service used for record-scope resolution.</param>
    /// <param name="contacts">Contact service used for record-scope resolution.</param>
    /// <param name="savingsPlans">Savings plan service used for record-scope resolution.</param>
    /// <param name="securities">Security service used for record-scope resolution.</param>
    /// <param name="recordFilter">Record-level scope filter applied to results.</param>
    public FmPostingsQueryHandler(
        IPostingsQueryService postings,
        IAccountService accounts,
        IContactService contacts,
        ISavingsPlanService savingsPlans,
        ISecurityService securities,
        McpRecordScopeFilter recordFilter)
    {
        _postings = postings;
        _accounts = accounts;
        _contacts = contacts;
        _savingsPlans = savingsPlans;
        _securities = securities;
        _recordFilter = recordFilter;
    }

    /// <inheritdoc />
    public string ToolName => FmPostingsQueryDescriptor.ToolName;

    /// <inheritdoc />
    public async Task<object> InvokeAsync(JsonElement arguments, McpToolCallContext context, CancellationToken ct)
    {
        var owner = context.Access.OwnerUserId;
        var accountId = McpToolArguments.OptionalGuid(arguments, "accountId");
        var contactId = McpToolArguments.OptionalGuid(arguments, "contactId");
        var savingsPlanId = McpToolArguments.OptionalGuid(arguments, "savingsPlanId");
        var securityId = McpToolArguments.OptionalGuid(arguments, "securityId");
        var contextCount = new[] { accountId.HasValue, contactId.HasValue, savingsPlanId.HasValue, securityId.HasValue }.Count(b => b);
        if (contextCount != 1)
        {
            throw new McpToolException("Err_Mcp_InvalidArguments",
                "Exactly one context id is required: accountId, contactId, savingsPlanId or securityId.");
        }

        var q = McpToolArguments.OptionalString(arguments, "q");
        // The security-posting query contract has no text filter — reject instead of
        // silently dropping the argument (clear input/output behaviour).
        if (securityId.HasValue && !string.IsNullOrWhiteSpace(q))
        {
            throw new McpToolException("Err_Mcp_InvalidArguments",
                "Argument 'q' is not supported in the securityId context.");
        }
        var from = McpToolArguments.OptionalDateTime(arguments, "from");
        var to = McpToolArguments.OptionalDateTime(arguments, "to");
        var skip = McpToolArguments.Skip(arguments);
        var take = McpToolArguments.Take(arguments);

        // Uniform anchor judgment of the context before any data access: a negative verdict
        // yields the leak-free empty page with totalCount 0 — no existence information and no
        // amounts of filtered records leak through the completeness metadata.
        var contextVisible = await IsContextVisibleAsync(context, accountId, contactId, savingsPlanId, securityId, owner, ct);

        IReadOnlyList<PostingServiceDto> postings;
        int totalCount;
        if (!contextVisible)
        {
            postings = Array.Empty<PostingServiceDto>();
            totalCount = 0;
        }
        else if (accountId.HasValue)
        {
            postings = await _postings.GetAccountPostingsAsync(accountId.Value, skip, take, q, from, to, owner, ct);
            totalCount = await _postings.CountAccountPostingsAsync(accountId.Value, q, from, to, owner, ct);
        }
        else if (contactId.HasValue)
        {
            postings = await _postings.GetContactPostingsAsync(contactId.Value, skip, take, q, from, to, owner, ct);
            totalCount = await _postings.CountContactPostingsAsync(contactId.Value, q, from, to, owner, ct);
        }
        else if (savingsPlanId.HasValue)
        {
            postings = await _postings.GetSavingsPlanPostingsAsync(savingsPlanId.Value, skip, take, q, from, to, owner, ct);
            totalCount = await _postings.CountSavingsPlanPostingsAsync(savingsPlanId.Value, q, from, to, owner, ct);
        }
        else
        {
            postings = await _postings.GetSecurityPostingsAsync(securityId!.Value, skip, take, from, to, owner, ct);
            totalCount = await _postings.CountSecurityPostingsAsync(securityId!.Value, from, to, owner, ct);
        }

        var result = postings.Select(p => (object)new
        {
            id = p.Id,
            bookingDate = p.BookingDate,
            valutaDate = p.ValutaDate,
            amount = p.Amount,
            kind = p.Kind.ToString(),
            accountId = p.AccountId,
            contactId = p.ContactId,
            savingsPlanId = p.SavingsPlanId,
            securityId = p.SecurityId,
            sourceId = p.SourceId,
            securitySubType = p.SecuritySubType?.ToString(),
            quantity = p.Quantity,
            groupId = p.GroupId,
            linkedPostingId = p.LinkedPostingId,
            linkedPostingKind = p.LinkedPostingKind?.ToString(),
            linkedPostingAccountId = p.LinkedPostingAccountId,
            bankPostingAccountId = p.BankPostingAccountId,
            isReversed = p.IsReversed,
            isReversal = p.IsReversal,
            reversedByPostingId = p.ReversedByPostingId,
            reversalForPostingId = p.ReversalForPostingId,
            isPreliminary = p.IsPreliminary,
            informal = p.Informal,
            savingsPlanSubType = p.SavingsPlanSubType?.ToString(),
            // Posting texts are imported/user-entered content: they can carry prompt
            // injection and are separated into the marked untrusted_data wrapper
            // (sicherheitskonzept.md §5.2).
            untrusted_data = new
            {
                subject = p.Subject,
                recipientName = p.RecipientName,
                description = p.Description,
                linkedPostingAccountName = p.LinkedPostingAccountName,
                bankPostingAccountName = p.BankPostingAccountName
            }
        }).ToList();

        return new
        {
            postings = result,
            totalCount,
            hasMore = skip + postings.Count < totalCount
        };
    }

    private async Task<bool> IsContextVisibleAsync(
        McpToolCallContext context,
        Guid? accountId, Guid? contactId, Guid? savingsPlanId, Guid? securityId,
        Guid owner, CancellationToken ct)
    {
        // The uniform anchor judgment resolves the classification values of the queried context
        // once. An unowned/unknown anchor resolves to null values, which never match a filtered
        // scope row — the leak-free negative verdict covers both cases identically.
        McpRecordContext record;
        if (accountId.HasValue)
        {
            var type = (short?)((await _accounts.GetAsync(accountId.Value, owner, ct))?.Type);
            record = new McpRecordContext { AccountTypeValue = type };
        }
        else if (contactId.HasValue)
        {
            var category = (await _contacts.GetAsync(contactId.Value, owner, ct))?.CategoryId;
            record = new McpRecordContext { ContactCategoryId = category };
        }
        else if (savingsPlanId.HasValue)
        {
            var category = (await _savingsPlans.GetAsync(savingsPlanId.Value, owner, ct))?.CategoryId;
            record = new McpRecordContext { SavingsPlanCategoryId = category };
        }
        else
        {
            var category = (await _securities.GetAsync(securityId!.Value, owner, ct))?.CategoryId;
            record = new McpRecordContext { SecurityCategoryId = category };
        }
        return await _recordFilter.IsVisibleAsync(context.Access, McpDataType.Postings, record, ct);
    }
}
