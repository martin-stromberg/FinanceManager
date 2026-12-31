using FinanceManager.Application.Accounts;
using FinanceManager.Application.Mcp;
using FinanceManager.Application.Postings;
using FinanceManager.Domain.Mcp;
using FinanceManager.Domain.Postings;
using System.Text.Json;

namespace FinanceManager.Web.Mcp.Tools;

/// <summary>
/// Descriptor of the read tool <c>fm_postings_aggregate</c>: server-side reconciliation
/// aggregation of the bank postings of one account into calendar periods (issue #739).
/// Scope: (Buchungen, Lesen) — no report scope.
/// </summary>
public sealed class FmPostingsAggregateDescriptor : McpToolDescriptorBase
{
    /// <summary>Tool name.</summary>
    public const string ToolName = "fm_postings_aggregate";

    /// <summary>Creates the descriptor.</summary>
    public FmPostingsAggregateDescriptor() : base(
        "{\"type\":\"object\",\"required\":[\"accountId\",\"from\",\"to\"],\"properties\":{\"accountId\":{\"type\":\"string\",\"format\":\"uuid\",\"description\":\"Account whose bank postings are aggregated.\"},\"from\":{\"type\":\"string\",\"format\":\"date\",\"description\":\"Inclusive first calendar day of the range.\"},\"to\":{\"type\":\"string\",\"format\":\"date\",\"description\":\"Inclusive last calendar day of the range.\"},\"interval\":{\"type\":\"string\",\"enum\":[\"day\",\"month\",\"year\"],\"description\":\"Calendar interval of the emitted periods (default 'month').\"},\"dateKind\":{\"type\":\"string\",\"enum\":[\"booking\",\"valuta\"],\"description\":\"Posting date used for range filtering and period assignment (default 'booking'); an unset valuta date (0001-01-01) falls back to the booking date.\"},\"reversalMode\":{\"type\":\"string\",\"enum\":[\"excludeReversalPairs\",\"includeAll\",\"netted\"],\"description\":\"Reversal handling (default 'excludeReversalPairs').\"}},\"additionalProperties\":false}")
    { }

    /// <inheritdoc />
    public override string Name => ToolName;

    /// <inheritdoc />
    public override string Description
        => "Aggregates the raw bank postings of one account server-side into calendar periods for the reconciliation against an external bank truth: per period count, sumAmount, preliminaryCount and preliminarySum; every calendar period of the range is emitted, empty ones with count=0/sumAmount=0. dateKind selects the booking or valuta calendar day; an unset valuta date (0001-01-01) falls back to the booking date. reversalMode 'excludeReversalPairs' (default) eliminates complete strictly bidirectional reversal pairs even across period boundaries, 'includeAll' is unfiltered, 'netted' is the raw sum without pair resolution. Incomplete reversal linkages are never guessed: they stay effective and raise 'incompleteReversalsDetected'. A complete pair whose amounts are not exactly negated is still eliminated by structure in the default mode but raises the same warning in every mode. No posting objects or posting texts are transferred. Scope: (Buchungen, Lesen).";

    /// <inheritdoc />
    public override McpToolSecurityClass SecurityClass => McpToolSecurityClass.Lesend;

    /// <inheritdoc />
    public override IReadOnlyList<McpToolScope> RequiredScopes => new[]
    {
        new McpToolScope(McpDataType.Postings, McpRightKind.Read)
    };
}

/// <summary>
/// Handler of <c>fm_postings_aggregate</c>: adapts <see cref="IPostingReconciliationService"/>.
/// Record-level filters act through the uniform anchor judgment of the account (berechtigungsmodell.md §6):
/// one verdict over the account type decides the whole response. Accounts not owned or filtered
/// out yield the leak-free empty response — same shape with zeroed periods, no existence signal.
/// </summary>
public sealed class FmPostingsAggregateHandler : IMcpToolHandler
{
    private readonly IPostingReconciliationService _reconciliation;
    private readonly IAccountService _accounts;
    private readonly McpRecordScopeFilter _recordFilter;

    /// <summary>Creates the handler.</summary>
    /// <param name="reconciliation">Reconciliation aggregation service.</param>
    /// <param name="accounts">Account service used for record-scope resolution.</param>
    /// <param name="recordFilter">Record-level scope filter.</param>
    public FmPostingsAggregateHandler(
        IPostingReconciliationService reconciliation,
        IAccountService accounts,
        McpRecordScopeFilter recordFilter)
    {
        _reconciliation = reconciliation;
        _accounts = accounts;
        _recordFilter = recordFilter;
    }

    /// <inheritdoc />
    public string ToolName => FmPostingsAggregateDescriptor.ToolName;

    /// <inheritdoc />
    public async Task<object> InvokeAsync(JsonElement arguments, McpToolCallContext context, CancellationToken ct)
    {
        var owner = context.Access.OwnerUserId;
        var accountId = McpToolArguments.RequiredGuid(arguments, "accountId");
        var (from, to, interval, dateKind, reversalMode) = McpReconciliationArguments.Parse(arguments);

        var account = await _accounts.GetAsync(accountId, owner, ct);
        var visible = account is not null && await _recordFilter.IsVisibleAsync(
            context.Access, McpDataType.Postings,
            new McpRecordContext { AccountId = accountId, AccountTypeValue = (short)account.Type }, ct);

        PostingAggregationResult? result = null;
        if (visible)
        {
            result = await _reconciliation.GetAccountAggregationAsync(accountId, from, to, interval, reversalMode, dateKind, owner, ct);
        }

        // Leak-free empty response for unknown, unowned or filtered accounts: identical shape
        // with zeroed periods — the response must not leak existence information.
        var periods = result?.Periods
            ?? PostingCalendarPeriods.Enumerate(from, to, interval)
                .Select(p => new PostingPeriodAggregate(p.Start, 0, 0m, 0, 0m))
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
            periods = periods.Select(p => new
            {
                periodStart = p.PeriodStart.ToString("yyyy-MM-dd"),
                count = p.Count,
                sumAmount = p.SumAmount,
                preliminaryCount = p.PreliminaryCount,
                preliminarySum = p.PreliminarySum
            }).ToList()
        };
    }
}

/// <summary>
/// Shared argument parsing of the reconciliation tools <c>fm_postings_aggregate</c> and
/// <c>fm_account_balance_history</c>: identical parameter names, defaults and validation.
/// </summary>
internal static class McpReconciliationArguments
{
    /// <summary>
    /// Parses the shared reconciliation arguments. <c>from</c>/<c>to</c> are required
    /// inclusive calendar days; posting dates in this system are naive bank calendar days, so the
    /// day component is compared directly without a time-zone shift (the user time zone is only
    /// relevant for "today" of the balance history, which the service resolves).
    /// </summary>
    /// <param name="arguments">Tool arguments.</param>
    /// <returns>The parsed arguments.</returns>
    /// <exception cref="McpToolException">Invalid or missing arguments.</exception>
    public static ParsedReconciliationArguments Parse(JsonElement arguments)
    {
        var from = RequiredDate(arguments, "from");
        var to = RequiredDate(arguments, "to");
        if (to < from)
        {
            throw new McpToolException("Err_Mcp_InvalidArguments", "Argument 'to' must not be before 'from'.");
        }
        var interval = ParseInterval(McpToolArguments.OptionalString(arguments, "interval", 20));
        var dateKind = ParseDateKind(McpToolArguments.OptionalString(arguments, "dateKind", 20));
        var reversalMode = ParseReversalMode(McpToolArguments.OptionalString(arguments, "reversalMode", 40));
        return new ParsedReconciliationArguments(from, to, interval, dateKind, reversalMode);
    }

    /// <summary>Contract string of the interval enum.</summary>
    /// <param name="interval">Interval.</param>
    /// <returns>Camel-case contract value.</returns>
    public static string ToContractString(PostingAggregationInterval interval) => interval switch
    {
        PostingAggregationInterval.Day => "day",
        PostingAggregationInterval.Year => "year",
        _ => "month"
    };

    /// <summary>Contract string of the date-kind enum.</summary>
    /// <param name="dateKind">Date kind.</param>
    /// <returns>Camel-case contract value.</returns>
    public static string ToContractString(PostingDateKind dateKind) => dateKind == PostingDateKind.Valuta ? "valuta" : "booking";

    /// <summary>Contract string of the reversal-mode enum.</summary>
    /// <param name="reversalMode">Reversal mode.</param>
    /// <returns>Camel-case contract value.</returns>
    public static string ToContractString(PostingReversalMode reversalMode) => reversalMode switch
    {
        PostingReversalMode.IncludeAll => "includeAll",
        PostingReversalMode.Netted => "netted",
        _ => "excludeReversalPairs"
    };

    private static DateTime RequiredDate(JsonElement arguments, string name)
    {
        var value = McpToolArguments.OptionalDateTime(arguments, name);
        if (!value.HasValue)
        {
            throw new McpToolException("Err_Mcp_InvalidArguments", $"Argument '{name}' is required (ISO-8601 calendar day).");
        }
        return value.Value.Date;
    }

    private static PostingAggregationInterval ParseInterval(string? value) => value switch
    {
        null => PostingAggregationInterval.Month,
        "month" => PostingAggregationInterval.Month,
        "year" => PostingAggregationInterval.Year,
        "day" => PostingAggregationInterval.Day,
        _ => throw new McpToolException("Err_Mcp_InvalidArguments", "Argument 'interval' must be one of 'day', 'month', 'year'.")
    };

    private static PostingDateKind ParseDateKind(string? value) => value switch
    {
        null => PostingDateKind.Booking,
        "booking" => PostingDateKind.Booking,
        "valuta" => PostingDateKind.Valuta,
        _ => throw new McpToolException("Err_Mcp_InvalidArguments", "Argument 'dateKind' must be one of 'booking', 'valuta'.")
    };

    private static PostingReversalMode ParseReversalMode(string? value) => value switch
    {
        null => PostingReversalMode.ExcludeReversalPairs,
        "excludeReversalPairs" => PostingReversalMode.ExcludeReversalPairs,
        "includeAll" => PostingReversalMode.IncludeAll,
        // 'netted' is the raw sum without pair resolution. In this system reversal postings already
        // carry the negated amount of their original (PostingReversalService), so the raw sum is
        // numerically identical to 'includeAll' — the mode difference is contractual intent only.
        "netted" => PostingReversalMode.Netted,
        _ => throw new McpToolException("Err_Mcp_InvalidArguments", "Argument 'reversalMode' must be one of 'excludeReversalPairs', 'includeAll', 'netted'.")
    };
}

/// <summary>
/// Parsed shared arguments of the reconciliation tools. Positional record — callers may use
/// tuple-style deconstruction.
/// </summary>
/// <param name="From">First inclusive calendar day of the queried range.</param>
/// <param name="To">Last inclusive calendar day of the queried range.</param>
/// <param name="Interval">Calendar interval of the period grid.</param>
/// <param name="DateKind">Posting date used for range filtering and period assignment.</param>
/// <param name="ReversalMode">Reversal handling mode.</param>
/// <returns>The result.</returns>
internal sealed record ParsedReconciliationArguments(DateTime From, DateTime To, PostingAggregationInterval Interval, PostingDateKind DateKind, PostingReversalMode ReversalMode);
