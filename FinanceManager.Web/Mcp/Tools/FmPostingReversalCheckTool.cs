using FinanceManager.Application.Mcp;
using FinanceManager.Application.Postings;
using FinanceManager.Domain.Mcp;
using FinanceManager.Shared.Dtos.Postings;
using System.Text.Json;

namespace FinanceManager.Web.Mcp.Tools;

/// <summary>
/// Descriptor of the read tool <c>fm_posting_reversal_check</c> (T30): checks whether a
/// posting can be reversed and shows the affected group (same GroupId) — the decision
/// template for a later approval-gated reversal. Scope: (Buchungen, Lesen).
/// </summary>
public sealed class FmPostingReversalCheckDescriptor : McpToolDescriptorBase
{
    /// <summary>Tool name.</summary>
    public const string ToolName = "fm_posting_reversal_check";

    /// <summary>Creates the descriptor.</summary>
    public FmPostingReversalCheckDescriptor() : base(
        "{\"type\":\"object\",\"properties\":{\"postingId\":{\"type\":\"string\",\"format\":\"uuid\",\"description\":\"Posting whose reversibility is checked (required).\"}},\"required\":[\"postingId\"],\"additionalProperties\":false}")
    { }

    /// <inheritdoc />
    public override string Name => ToolName;

    /// <inheritdoc />
    public override string Description
        => "Checks posting reversibility and lists the affected posting group (decision template for a reversal). Scope: (Buchungen, Lesen).";

    /// <inheritdoc />
    public override McpToolSecurityClass SecurityClass => McpToolSecurityClass.Lesend;

    /// <inheritdoc />
    public override IReadOnlyList<McpToolScope> RequiredScopes => new[]
    {
        new McpToolScope(McpDataType.Postings, McpRightKind.Read)
    };
}

/// <summary>
/// Handler of <c>fm_posting_reversal_check</c>: adapts
/// <see cref="IPostingReversalService.CanReverseAsync"/> and
/// <see cref="IPostingReversalService.GetPostingGroupAsync"/>. Postings that do not exist,
/// do not belong to the access owner or are not covered by the record-level read scope are
/// normalized to <c>found: false</c> — the service's distinct "not found"/"not authorized"
/// reasons are deliberately collapsed so no existence information leaks (404 semantics).
/// The target posting itself is checked record-sharp with (Buchungen, Lesen) before any
/// existence or validation detail is emitted; group members are checked with the same
/// fully resolved record contexts. The fachliche validation runs only when the complete
/// group is readable; a single filtered or undecidable member collapses the whole answer to
/// <c>found: false</c> — indistinguishable from a missing or foreign target and consistent
/// with the <c>Err_TargetGone</c> classification of <c>fm_posting_reverse</c>. Posting
/// texts of the related group are untrusted content (<c>untrusted_data</c>).
/// </summary>
public sealed class FmPostingReversalCheckHandler : IMcpToolHandler
{
    private readonly IPostingReversalService _reversals;
    private readonly McpPostingRecordScopeGuard _recordGuard;

    /// <summary>Creates the handler.</summary>
    /// <param name="reversals">The posting reversal service.</param>
    /// <param name="recordGuard">Record-level scope guard resolving posting record contexts.</param>
    public FmPostingReversalCheckHandler(
        IPostingReversalService reversals,
        McpPostingRecordScopeGuard recordGuard)
    {
        _reversals = reversals;
        _recordGuard = recordGuard;
    }

    /// <inheritdoc />
    public string ToolName => FmPostingReversalCheckDescriptor.ToolName;

    /// <inheritdoc />
    public async Task<object> InvokeAsync(JsonElement arguments, McpToolCallContext context, CancellationToken ct)
    {
        var owner = context.Access.OwnerUserId;
        var postingId = McpToolArguments.RequiredGuid(arguments, "postingId");
        var access = context.Access.Access
            ?? throw new McpToolException("Err_Mcp_Unauthorized", "No MCP access context.");

        // Record-level read check of the target posting itself: a filtered-out or
        // undecidable target must behave exactly like a missing posting — already the
        // found/canReverse distinction would leak existence and state information.
        var group = await _reversals.GetPostingGroupAsync(postingId, ct);
        var target = group.FirstOrDefault(p => p.Id == postingId);
        if (target is null)
        {
            return NotFoundResult(postingId);
        }
        var targetVerdict = await _recordGuard.CheckPostingAsync(access, McpRightKind.Read, target, owner, ct);
        if (targetVerdict != McpAccessVerdict.Allowed)
        {
            return NotFoundResult(postingId);
        }

        var relatedOut = new List<object>(group.Count);
        foreach (var p in group)
        {
            if (p.Id == postingId)
            {
                continue;
            }
            // Full record-level check (stages 0–3) with the fully resolved record context:
            // a single member that is filtered out or not decidable as visible collapses the
            // whole answer to the same normalized not-found form as a missing or foreign target.
            // Any distinguishable answer (found: true with reduced details) would leak that the
            // target exists and that the group contains hidden members — consistent with the
            // Err_TargetGone classification of fm_posting_reverse.
            var verdict = await _recordGuard.CheckPostingAsync(access, McpRightKind.Read, p, owner, ct);
            if (verdict != McpAccessVerdict.Allowed)
            {
                return NotFoundResult(postingId);
            }
            relatedOut.Add(new
            {
                id = p.Id,
                kind = p.Kind.ToString(),
                bookingDate = p.BookingDate,
                valutaDate = p.ValutaDate,
                amount = p.Amount,
                isReversed = p.ReversedByPostingId.HasValue,
                isReversal = p.ReversalForPostingId.HasValue,
                untrusted_data = new
                {
                    subject = p.Subject,
                    recipientName = p.RecipientName
                }
            });
        }

        // Fachliche validation is deliberately reached only after every member of the complete
        // group passed the record-level read check. Otherwise a filtered bank or already reversed
        // member could indirectly control IsValid, NoBankDraftSource, PartiallyReversedGroup or
        // another distinguishable validation detail.
        var validation = await _reversals.CanReverseAsync(postingId, owner, ct);

        // Normalize the existence outcomes by their machine-readable kinds: missing and
        // foreign postings are collapsed, and fail-closed owner resolution outcomes must
        // never confirm the existence of a group whose ownership cannot be verified.
        var inaccessible = validation.ErrorKinds.Any(kind =>
            kind is ReversalValidationErrorKind.NotFound
                or ReversalValidationErrorKind.NotAuthorized
                or ReversalValidationErrorKind.OwnerNotResolvable
                or ReversalValidationErrorKind.InconsistentOwners);
        if (inaccessible)
        {
            return NotFoundResult(postingId);
        }

        return new
        {
            postingId,
            found = true,
            canReverse = validation.IsValid,
            errors = validation.Errors,
            relatedPostings = relatedOut
        };
    }

    private static object NotFoundResult(Guid postingId)
        => new
        {
            postingId,
            found = false,
            canReverse = false,
            errors = Array.Empty<string>(),
            relatedPostings = Array.Empty<object>()
        };
}
