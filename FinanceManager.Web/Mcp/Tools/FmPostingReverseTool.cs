using FinanceManager.Application.Exceptions;
using FinanceManager.Application.Mcp;
using FinanceManager.Application.Postings;
using FinanceManager.Domain.Mcp;
using FinanceManager.Shared.Dtos.Postings;
using System.Text.Json;

namespace FinanceManager.Web.Mcp.Tools;

/// <summary>
/// Descriptor of the approval-bound tool <c>fm_posting_reverse</c> (T31): reverses a posting
/// by creating counter-postings across the whole posting group — always via the persistent
/// approval queue, never synchronously. Scope: (Buchungen, Löschung), normalized as reversal.
/// </summary>
public sealed class FmPostingReverseDescriptor : McpToolDescriptorBase
{
    /// <summary>Tool name.</summary>
    public const string ToolName = "fm_posting_reverse";

    /// <summary>Creates the descriptor.</summary>
    public FmPostingReverseDescriptor() : base(
        "{\"type\":\"object\",\"properties\":{\"postingId\":{\"type\":\"string\",\"format\":\"uuid\",\"description\":\"Posting to reverse (required); the whole group is counter-booked.\"},\"reasonText\":{\"type\":\"string\",\"description\":\"Optional client reason text (untrusted, stored as audit field).\"},\"idempotencyKey\":{\"type\":\"string\",\"description\":\"Client deduplication key for the approval request.\"}},\"required\":[\"postingId\"],\"additionalProperties\":false}")
    { }

    /// <inheritdoc />
    public override string Name => ToolName;

    /// <inheritdoc />
    public override string Description
        => "Reverses a posting: creates counter-postings and links reversal references, transactionally across the whole posting group (check reversibility first via fm_posting_reversal_check). Always requires approval: the synchronous answer is the approval request id, the outcome is reported via fm_task_status. Scope: (Buchungen, Löschung) normalized as reversal.";

    /// <inheritdoc />
    public override McpToolSecurityClass SecurityClass => McpToolSecurityClass.Genehmigungspflichtig;

    /// <inheritdoc />
    public override IReadOnlyList<McpToolScope> RequiredScopes => new[]
    {
        new McpToolScope(McpDataType.Postings, McpRightKind.Delete)
    };
}

/// <summary>
/// Handler of <c>fm_posting_reverse</c> (F-1003): runs <see cref="IPostingReversalService.CanReverseAsync"/>
/// in both phases — the request creation (<see cref="IMcpEnqueueValidator"/> hook, invoked
/// by the dispatcher before the queue entry is persisted, plus the interactive fallback
/// path) and, normatively, the queue execution — so a posting whose situation changed
/// between approval and execution fails classified
/// (<c>Err_AlreadyReversed</c>/<c>Err_ValidationFailed</c>) instead of a double reversal.
/// Missing/foreign postings collapse to <c>Err_TargetGone</c> (404 semantics). The reversal
/// itself uses the regular <see cref="IPostingReversalService.ReversePostingAsync"/> path
/// and commits atomically with its staged <c>DataChange</c> record (F-0301); the client
/// reason text is kept as untrusted audit-field content only. Retryable database writer
/// contention is classified as <c>Err_ConcurrencyConflict</c> after rollback and audit discard.
/// </summary>
public sealed class FmPostingReverseHandler : IMcpToolHandler, IMcpEnqueueValidator
{
    private const string EntityType = "Posting";

    private readonly IPostingReversalService _reversals;
    private readonly IMcpAuditWriter _auditWriter;
    private readonly McpPostingRecordScopeGuard _recordGuard;

    /// <summary>Creates the handler.</summary>
    /// <param name="reversals">The posting reversal service.</param>
    /// <param name="auditWriter">The audit writer for the staged data-change record.</param>
    /// <param name="recordGuard">Record-level scope guard resolving posting record contexts.</param>
    public FmPostingReverseHandler(IPostingReversalService reversals, IMcpAuditWriter auditWriter, McpPostingRecordScopeGuard recordGuard)
    {
        _reversals = reversals;
        _auditWriter = auditWriter;
        _recordGuard = recordGuard;
    }

    /// <inheritdoc />
    public string ToolName => FmPostingReverseDescriptor.ToolName;

    /// <inheritdoc />
    /// <remarks>
    /// Enqueue-time pre-check (F-1003): the dispatcher calls this hook before persisting the
    /// queue entry, so a request on an already reversed or vanished posting is rejected
    /// classified (<c>Err_AlreadyReversed</c>/<c>Err_TargetGone</c>) at creation instead of
    /// failing only after approval at execution. The record-level delete-scope gate runs
    /// strictly before the fachliche validation: a filtered or undecidable record suppresses
    /// every validation class (<c>Err_AlreadyReversed</c>/<c>Err_ValidationFailed</c>) and
    /// collapses to <c>Err_TargetGone</c> — otherwise existence and state of filtered records
    /// would leak through the distinguishable validation outcome.
    /// </remarks>
    public async Task ValidateRequestAsync(JsonElement arguments, McpToolCallContext context, CancellationToken ct)
    {
        var owner = context.Access.OwnerUserId;
        var postingId = McpToolArguments.RequiredGuid(arguments, "postingId");
        await RequireDeleteScopeAsync(postingId, context, owner, ct);
        var validation = await _reversals.CanReverseAsync(postingId, owner, ct);
        if (!validation.IsValid)
        {
            ThrowClassified(validation);
        }
    }

    /// <inheritdoc />
    public async Task<object> InvokeAsync(JsonElement arguments, McpToolCallContext context, CancellationToken ct)
    {
        var owner = context.Access.OwnerUserId;
        var postingId = McpToolArguments.RequiredGuid(arguments, "postingId");
        var reasonText = McpToolArguments.OptionalString(arguments, "reasonText", 500);

        // Record-level delete-scope gate before any fachliche validation (same suppression rule
        // as the enqueue-time hook): a filtered or undecidable record must never reveal existence
        // or state through a distinguishable validation class.
        await RequireDeleteScopeAsync(postingId, context, owner, ct);

        // CanReverseAsync pre-check (F-1003): also runs at queue execution — a changed
        // situation fails classified (the enqueue-time hook alone is not atomic).
        var validation = await _reversals.CanReverseAsync(postingId, owner, ct);
        if (!validation.IsValid)
        {
            ThrowClassified(validation);
        }

        if (context.Mode != McpToolExecutionMode.ApprovedExecution)
        {
            return new
            {
                requiresApproval = true,
                code = "Err_Mcp_ApprovalRequired",
                operation = "reverse",
                effect = "Reverses the posting: counter-postings are created for the whole " +
                    "posting group and reversal references are linked. The reversal is final.",
                parameters = new { postingId, reasonText },
                message = "Reversing a posting is final and requires owner approval."
            };
        }

        var staged = await McpWriteAudit.StageDataChangeAsync(
            _auditWriter, context, "PostingReversed", ToolName,
            new List<McpAuditFieldChange>
            {
                new(EntityType, postingId, "Reversed", null, reasonText)
            }, 1,
            JsonSerializer.Serialize(new { operation = "reverse", postingId, reason = reasonText }), ct);
        FinanceManager.Shared.Dtos.Postings.ReversalResultDto result;
        try
        {
            result = await _reversals.ReversePostingAsync(postingId, owner, ct);
        }
        catch (DatabaseConcurrencyConflictException)
        {
            // Transient writer contention after the unit-of-work rollback: discard the staged audit
            // row and expose a stable, explicitly retryable execution failure.
            McpWriteAudit.DiscardStaged(context, staged);
            throw new McpToolException("Err_ConcurrencyConflict",
                "The posting reversal conflicted with concurrent database work. Retry the request.",
                retryable: true);
        }
        catch (PostingReversalTargetNotVerifiableException)
        {
            // Ownership or existence could not be verified at execution time (race against a change
            // between approval and execution): discard staged audit data and classify the failure as
            // a vanished target instead of leaking an unclassified error.
            McpWriteAudit.DiscardStaged(context, staged);
            throw new McpToolException("Err_TargetGone", "The posting no longer exists.");
        }
        catch (PostingAlreadyReversedException ex)
        {
            // The posting was claimed by a concurrent reversal between validation and execution
            // (or was already reversed): the same fachliche Bedingung the validation classifies as
            // Err_AlreadyReversed, surfaced type-safely — the error code must not depend on the
            // detection time.
            McpWriteAudit.DiscardStaged(context, staged);
            throw new McpToolException("Err_AlreadyReversed", $"The posting was already reversed: {ex.Message}");
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            McpWriteAudit.DiscardStaged(context, staged);
            throw new McpToolException("Err_ValidationFailed", ex.Message);
        }
        catch
        {
            McpWriteAudit.DiscardStaged(context, staged);
            throw;
        }
        return new
        {
            operation = "reverse",
            applied = true,
            postingId,
            reversedPostingIds = result.ReversedPostingIds,
            createdReversalIds = result.CreatedReversalIds,
            statementDraftId = result.StatementDraftId
        };
    }

    /// <summary>
    /// Record-level delete-scope gate of the reversal (berechtigungsmodell.md §6): the requested
    /// posting and every member of its group — the reversal always mutates the whole group — must
    /// be allowed for <see cref="McpRightKind.Delete"/> with fully resolved record contexts. The
    /// check runs before the enqueue and again before the approved execution because scope filters
    /// are monotonically restrictive and must apply at every execution. A negative or undecidable
    /// verdict on any member forbids the operation and is classified exactly like a missing target
    /// (<c>Err_TargetGone</c>) — a distinguishable scope error would leak the existence of the
    /// filtered records.
    /// </summary>
    /// <param name="postingId">The posting whose reversal is requested.</param>
    /// <param name="context">The MCP tool call context carrying the access context.</param>
    /// <param name="owner">The user executing the reversal.</param>
    /// <param name="ct">Cancellation token.</param>
    private async Task RequireDeleteScopeAsync(Guid postingId, McpToolCallContext context, Guid owner, CancellationToken ct)
    {
        var access = context.Access.Access
            ?? throw new McpToolException("Err_Mcp_Unauthorized", "No MCP access context.");
        var group = await _reversals.GetPostingGroupAsync(postingId, ct);
        if (group.Count == 0)
        {
            throw new McpToolException("Err_TargetGone", "The posting no longer exists.");
        }
        foreach (var posting in group)
        {
            var verdict = await _recordGuard.CheckPostingAsync(access, McpRightKind.Delete, posting, owner, ct);
            if (verdict != McpAccessVerdict.Allowed)
            {
                throw new McpToolException("Err_TargetGone", "The posting no longer exists.");
            }
        }
    }

    /// <summary>
    /// Maps the validation outcome to the classified failure reason (§6.2). The classification is
    /// driven exclusively by the machine-readable <see cref="ReversalValidationErrorKind"/> values —
    /// never by substrings of the human-readable error texts, which may be rephrased freely.
    /// </summary>
    /// <param name="validation">The failed validation outcome to classify.</param>
    private static void ThrowClassified(ReversalValidationDto validation)
    {
        var joined = string.Join("; ", validation.Errors);
        var kinds = validation.ErrorKinds;
        // Missing, foreign and fail-closed owner-resolution outcomes collapse to the same
        // vanished-target answer: ownership of the group cannot be verified, so no existence
        // or integrity detail may leak (consistent with FmPostingReversalCheckHandler).
        if (kinds.Contains(ReversalValidationErrorKind.NotFound)
            || kinds.Contains(ReversalValidationErrorKind.NotAuthorized)
            || kinds.Contains(ReversalValidationErrorKind.OwnerNotResolvable)
            || kinds.Contains(ReversalValidationErrorKind.InconsistentOwners))
        {
            throw new McpToolException("Err_TargetGone", "The posting no longer exists.");
        }
        if (kinds.Contains(ReversalValidationErrorKind.AlreadyReversed))
        {
            throw new McpToolException("Err_AlreadyReversed",
                $"The posting was already reversed: {joined}");
        }
        throw new McpToolException("Err_ValidationFailed",
            $"The posting cannot be reversed: {joined}");
    }
}
