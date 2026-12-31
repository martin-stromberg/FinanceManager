using FinanceManager.Application.Accounts;
using FinanceManager.Application.Mcp;
using FinanceManager.Application.Postings;
using FinanceManager.Domain.Mcp;
using FinanceManager.Domain.Postings;
using System.Text.Json;

namespace FinanceManager.Web.Mcp.Tools;

/// <summary>
/// Descriptor of the read tool <c>fm_account_balance_history</c>: server-side balance history
/// of one account for the bank-statement comparison (issue #739). The balance is the pure
/// posting sum since data begin — opening balances exist exclusively as postings; there is no
/// opening-balance field. Scopes: (Buchungen, Lesen) plus (Konten, Lesen).
/// </summary>
public sealed class FmAccountBalanceHistoryDescriptor : McpToolDescriptorBase
{
    /// <summary>Tool name.</summary>
    public const string ToolName = "fm_account_balance_history";

    /// <summary>Creates the descriptor.</summary>
    public FmAccountBalanceHistoryDescriptor() : base(
        "{\"type\":\"object\",\"required\":[\"accountId\",\"from\",\"to\"],\"properties\":{\"accountId\":{\"type\":\"string\",\"format\":\"uuid\",\"description\":\"Account whose balance history is computed.\"},\"from\":{\"type\":\"string\",\"format\":\"date\",\"description\":\"Inclusive first calendar day of the range.\"},\"to\":{\"type\":\"string\",\"format\":\"date\",\"description\":\"Inclusive last calendar day of the range.\"},\"interval\":{\"type\":\"string\",\"enum\":[\"day\",\"month\",\"year\"],\"description\":\"Calendar interval of the emitted periods (default 'month').\"},\"dateKind\":{\"type\":\"string\",\"enum\":[\"booking\",\"valuta\"],\"description\":\"Posting date used for range filtering and period assignment (default 'booking'); an unset valuta date (0001-01-01) falls back to the booking date.\"},\"reversalMode\":{\"type\":\"string\",\"enum\":[\"excludeReversalPairs\",\"includeAll\",\"netted\"],\"description\":\"Reversal handling (default 'excludeReversalPairs').\"}},\"additionalProperties\":false}")
    { }

    /// <inheritdoc />
    public override string Name => ToolName;

    /// <inheritdoc />
    public override string Description
        => "Computes the balance history of one account server-side for the bank-statement comparison: per period the movement values (count, sumAmount, preliminaryCount, preliminarySum) plus 'endBalance' as the pure posting sum since data begin (opening balances exist exclusively as postings — there is no opening-balance field). Periods without movement carry the unchanged end balance. dateKind selects the booking or valuta calendar day; an unset valuta date (0001-01-01) falls back to the booking date. Postings dated after 'today' in the user time zone never enter any end balance; inside the queried range they are exposed through 'futurePostingsExcluded'/'futurePostingsCount'/'futurePostingsSum'. Reversal-pair elimination never crosses this today horizon: a future reversal cannot erase an already effective original; pairs lying completely on either side of the horizon follow the same reversal semantics as fm_postings_aggregate. Scopes: (Buchungen, Lesen) plus (Konten, Lesen).";

    /// <inheritdoc />
    public override McpToolSecurityClass SecurityClass => McpToolSecurityClass.Lesend;

    /// <inheritdoc />
    public override IReadOnlyList<McpToolScope> RequiredScopes => new[]
    {
        new McpToolScope(McpDataType.Postings, McpRightKind.Read),
        new McpToolScope(McpDataType.Accounts, McpRightKind.Read)
    };
}

/// <summary>
/// Handler of <c>fm_account_balance_history</c>: adapts <see cref="IPostingReconciliationService"/>.
/// Record-level filters act through the uniform anchor judgment of the account — because the
/// response derives both from postings and from the account record, the anchor must be visible
/// under the (Buchungen, Lesen) rows and under the additional (Konten, Lesen) rows. Accounts not
/// owned or filtered out in either data type yield the leak-free empty response.
/// </summary>
public sealed class FmAccountBalanceHistoryHandler : IMcpToolHandler
{
    private readonly IPostingReconciliationService _reconciliation;
    private readonly IAccountService _accounts;
    private readonly McpRecordScopeFilter _recordFilter;

    /// <summary>Creates the handler.</summary>
    /// <param name="reconciliation">Reconciliation aggregation service.</param>
    /// <param name="accounts">Account service used for record-scope resolution.</param>
    /// <param name="recordFilter">Record-level scope filter.</param>
    public FmAccountBalanceHistoryHandler(
        IPostingReconciliationService reconciliation,
        IAccountService accounts,
        McpRecordScopeFilter recordFilter)
    {
        _reconciliation = reconciliation;
        _accounts = accounts;
        _recordFilter = recordFilter;
    }

    /// <inheritdoc />
    public string ToolName => FmAccountBalanceHistoryDescriptor.ToolName;

    /// <inheritdoc />
    public async Task<object> InvokeAsync(JsonElement arguments, McpToolCallContext context, CancellationToken ct)
    {
        var owner = context.Access.OwnerUserId;
        var accountId = McpToolArguments.RequiredGuid(arguments, "accountId");
        var (from, to, interval, dateKind, reversalMode) = McpReconciliationArguments.Parse(arguments);

        var account = await _accounts.GetAsync(accountId, owner, ct);
        var recordContext = account is null
            ? null
            : new McpRecordContext { AccountId = accountId, AccountTypeValue = (short)account.Type };
        // The tool reads postings and the account itself. Both data types therefore contribute
        // their independent record-level filter verdicts; a visible postings row must never
        // bypass a filtered account row because derived balances would leak the account record.
        var visible = recordContext is not null
            && await _recordFilter.IsVisibleAsync(context.Access, McpDataType.Postings, recordContext, ct)
            && await _recordFilter.IsVisibleAsync(context.Access, McpDataType.Accounts, recordContext, ct);

        PostingBalanceHistoryResult? result = null;
        if (visible)
        {
            result = await _reconciliation.GetAccountBalanceHistoryAsync(accountId, from, to, interval, reversalMode, dateKind, owner, ct);
        }

        // Leak-free empty response for unknown, unowned or filtered accounts.
        var periods = result?.Periods
            ?? PostingCalendarPeriods.Enumerate(from, to, interval)
                .Select(p => new PostingBalancePeriod(p.Start, 0, 0m, 0, 0m, 0m))
                .ToList();

        return new
        {
            accountId,
            from = from.ToString("yyyy-MM-dd"),
            to = to.ToString("yyyy-MM-dd"),
            interval = McpReconciliationArguments.ToContractString(interval),
            dateKind = McpReconciliationArguments.ToContractString(dateKind),
            reversalMode = McpReconciliationArguments.ToContractString(reversalMode),
            incompleteReversalsDetected = result?.IncompleteReversalsDetected ?? false,
            asOfDate = result?.AsOfDate.ToString("yyyy-MM-dd"),
            futurePostingsExcluded = result?.FuturePostingsExcluded ?? false,
            futurePostingsCount = result?.FuturePostingsCount ?? 0,
            futurePostingsSum = result?.FuturePostingsSum ?? 0m,
            periods = periods.Select(p => new
            {
                periodStart = p.PeriodStart.ToString("yyyy-MM-dd"),
                count = p.Count,
                sumAmount = p.SumAmount,
                preliminaryCount = p.PreliminaryCount,
                preliminarySum = p.PreliminarySum,
                endBalance = p.EndBalance
            }).ToList()
        };
    }
}
