using FinanceManager.Application.Aggregates;
using FinanceManager.Application.Portfolio;
using FinanceManager.Application.Postings;
using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Statements;
using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Shared.Dtos.Securities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Data;

namespace FinanceManager.Infrastructure.Postings;

/// <summary>
/// Implementation of posting reversal service that handles creation of reversal postings,
/// validation, and transaction management.
/// </summary>
public sealed class PostingReversalService : IPostingReversalService
{
    private readonly AppDbContext _context;
    private readonly IPostingAggregateService _aggregateService;
    private readonly ILogger<PostingReversalService> _logger;
    private readonly IPortfolioAnalysisReportCacheService? _portfolioCache;
    private readonly IReturnAnalysisService? _returnAnalysisService;

    /// <summary>
    /// Initializes a new instance of the <see cref="PostingReversalService"/> class.
    /// </summary>
    /// <param name="context">Database context.</param>
    /// <param name="aggregateService">Posting aggregate service for updating aggregates.</param>
    /// <param name="logger">Logger instance.</param>
    /// <param name="portfolioCache">
    /// Optional portfolio analysis report cache service. When supplied and the reversal affects a security
    /// posting, the portfolio report cache for the owner is invalidated so the next report request recomputes fresh data.
    /// </param>
    /// <param name="returnAnalysisService">Optional return analysis service used to invalidate security-specific statistic caches after a successful reversal.</param>
    public PostingReversalService(
        AppDbContext context,
        IPostingAggregateService aggregateService,
        ILogger<PostingReversalService> logger,
        IPortfolioAnalysisReportCacheService? portfolioCache = null,
        IReturnAnalysisService? returnAnalysisService = null)
    {
        _context = context;
        _aggregateService = aggregateService;
        _logger = logger;
        _portfolioCache = portfolioCache;
        _returnAnalysisService = returnAnalysisService;
    }

    /// <inheritdoc />
    public async Task<ReversalResultDto> ReversePostingAsync(Guid postingId, Guid userId, CancellationToken ct = default)
    {
        _logger.LogInformation("User {UserId} initiating reversal for posting {PostingId}", userId, postingId);

        // Unit-of-work synchronization for the rollback path: the reversal mutates the shared,
        // scoped DbContext (added reversal postings, modified originals, draft and aggregate
        // rows). A database rollback alone does not undo those in-memory states — a later
        // SaveChangesAsync of the shared scope (e.g. the MCP failure-state save) would persist
        // a partial, unaudited reversal. Every entity tracked before the operation is snapshotted
        // here — state plus original/current values — so the error path can reliably detach/reset
        // everything the operation touched (see ResetUnitOfWorkAfterRollback). The value snapshot
        // is required because a completed first SaveChangesAsync accepts all changes: the mutated
        // reversal markings would otherwise become the new original values of the tracked originals
        // and could no longer be told apart from the pre-operation state. Entries staged by the
        // caller before the operation in state Added (e.g. the MCP audit record) predate this
        // snapshot and stay untouched — the caller owns their discard.
        var preOperationSnapshots = SnapshotTrackedEntities();

        // Ownership check ahead of validation: a consistently resolved owner differing from the caller
        // fails fast here. Existence and ownership deliberately share one failure representation — the
        // normalized PostingReversalTargetNotVerifiableException — because a distinguishable
        // authorization failure would leak the existence of foreign postings. Mixed-owner groups are
        // left to validation and fail closed there with the same normalized outcome.
        var postingForOwner = await _context.Postings.FirstOrDefaultAsync(p => p.Id == postingId, ct);
        if (postingForOwner != null)
        {
            var relatedForOwner = await GetRelatedPostingsAsync(postingId, ct);
            var allForOwner = relatedForOwner.Prepend(postingForOwner).ToList();
            var ownerUserIds = (await ResolveGroupOwnersAsync(allForOwner, ct)).OwnerUserIds;
            if (ownerUserIds.Count == 1 && ownerUserIds.Single() != userId)
            {
                var ownerUserId = ownerUserIds.Single();
                _logger.LogWarning("User {UserId} is not authorized to reverse posting {PostingId} owned by {OwnerUserId}", userId, postingId, ownerUserId);
                throw new PostingReversalTargetNotVerifiableException($"User {userId} is not authorized to reverse posting {postingId}");
            }
        }

        // Pre-transaction validation
        var validation = await CanReverseAsync(postingId, userId, ct);
        if (!validation.IsValid)
        {
            var errorMessage = string.Join("; ", validation.Errors);
            _logger.LogWarning("Reversal validation failed for posting {PostingId}: {Errors}", postingId, errorMessage);
            if (validation.ErrorKinds.Contains(ReversalValidationErrorKind.AlreadyReversed))
            {
                throw new PostingAlreadyReversedException(errorMessage);
            }
            if (validation.ErrorKinds.All(kind => kind is ReversalValidationErrorKind.NotFound
                or ReversalValidationErrorKind.NotAuthorized
                or ReversalValidationErrorKind.OwnerNotResolvable
                or ReversalValidationErrorKind.InconsistentOwners))
            {
                throw new PostingReversalTargetNotVerifiableException(errorMessage);
            }
            throw new InvalidOperationException(errorMessage);
        }

        // Begin transaction with ReadCommitted isolation level. The result is materialized before
        // the commit because the commit is deliberately the final operation of the transactional
        // try block: once it completes successfully, no post-commit work may enter the rollback/reset
        // catch and misclassify the durable reversal as a transaction failure.
        ReversalResultDto result = null!;
        IReadOnlyCollection<Guid> affectedSecurityIds = Array.Empty<Guid>();
        using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try
        {
            // Re-resolve the original posting within the transaction. Note: this is NOT a fresh
            // read with locking semantics — ReadCommitted does not lock rows, and EF Core's identity
            // map returns the same instance already tracked since the pre-transaction validation,
            // so its in-memory state cannot reflect any concurrent change. The checks below are
            // pure defensive assertions guarding logically impossible states; the sole concurrency
            // primitive is the atomic guarded ExecuteUpdateAsync in ClaimOriginalPostingForReversalAsync.
            var original = await _context.Postings
                .FirstOrDefaultAsync(p => p.Id == postingId, ct);

            // Defensive assertion only (see comment above): neither branch is reachable in a
            // consistent validation-then-execute flow within the same tracked context.
            if (original == null || original.ReversedByPostingId.HasValue)
            {
                throw new InvalidOperationException($"Posting {postingId} not found or already reversed");
            }

            // Load all related postings by GroupId
            var relatedPostings = await GetRelatedPostingsAsync(postingId, ct);

            // Defensive assertion only: the same tracked instances validated above cannot have
            // changed within this context — concurrent claims are detected solely by the atomic
            // guarded update in ClaimOriginalPostingForReversalAsync.
            var allPostings = relatedPostings.Prepend(original).ToList();
            affectedSecurityIds = allPostings
                .Where(p => p.Kind == PostingKind.Security && p.SecurityId.HasValue)
                .Select(p => p.SecurityId!.Value)
                .Distinct()
                .ToArray();
            var anyAlreadyReversed = allPostings.Any(p => p.ReversedByPostingId.HasValue);
            if (anyAlreadyReversed)
            {
                throw new InvalidOperationException("Cannot reverse posting: group is partially reversed. All-or-nothing policy enforced.");
            }

            // Create reversal postings. The originals are claimed atomically in deterministic id order before
            // the inserts are saved; a concurrent reversal can therefore win each original row at most once.
            var newGroupId = Guid.NewGuid(); // All reversals share new GroupId
            var reversalPairs = allPostings
                .Select(posting => (Posting: posting, Reversal: CreateReversalPosting(posting, newGroupId)))
                .ToList();

            foreach (var pair in reversalPairs)
            {
                _context.Postings.Add(pair.Reversal);
            }

            foreach (var pair in reversalPairs.OrderBy(p => p.Posting.Id))
            {
                await ClaimOriginalPostingForReversalAsync(pair.Posting, pair.Reversal, userId, ct);
            }

            var reversals = reversalPairs.Select(p => p.Reversal).ToList();
            await _context.SaveChangesAsync(ct);

            // Create StatementDraft based on the bank posting of the group for reconciliation
            var draftSource = ResolveReversalStatementDraftSource(original, allPostings);
            if (draftSource == null)
            {
                throw new InvalidOperationException("Cannot create statement draft for posting without account: the posting group contains no bank posting with an account");
            }
            var statementDraft = await CreateReversalStatementDraftAsync(draftSource, allPostings, userId, ct);

            // Update aggregates (only for reversal postings)
            foreach (var reversal in reversals)
            {
                await _aggregateService.UpsertForPostingAsync(reversal, ct);
            }

            await _context.SaveChangesAsync(ct);

            result = new ReversalResultDto(
                allPostings.Select(p => p.Id).ToList(),
                reversals.Select(r => r.Id).ToList(),
                statementDraft.Id);

            // The portfolio cache is database-backed through the same scoped AppDbContext and is
            // fachlich part of the reversal unit of work. It must therefore be invalidated before
            // the commit: a cache failure or cancellation here rolls back the complete reversal and
            // consistently produces a failure instead of a durable reversal with a failure status.
            if (_portfolioCache != null && allPostings.Any(p => p.Kind == PostingKind.Security))
            {
                await _portfolioCache.InvalidateCacheAsync(userId, ct);
            }

            // Commit deliberately remains the final statement inside the transactional try block.
            await transaction.CommitAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Reversal transaction failed for posting {PostingId}, rolling back", postingId);
            try
            {
                // Never rolled back with the caller's token: it may already be cancelled — exactly
                // this case is produced by the MCP execution timeout — and the database rollback
                // must run to completion regardless of the caller's cancellation state.
                await transaction.RollbackAsync(CancellationToken.None);
            }
            catch (Exception rollbackEx)
            {
                _logger.LogError(rollbackEx, "Rollback of the reversal transaction for posting {PostingId} failed", postingId);
            }
            finally
            {
                // The tracker reset is guaranteed even when the rollback itself fails: pending
                // fachliche mutations of the failed operation must never survive in the shared
                // scoped context, because the engine's failure-state save runs afterwards with a
                // non-cancelled token on the same context.
                ResetUnitOfWorkAfterRollback(preOperationSnapshots);
            }
            throw;
        }

        // The return-analysis cache is memory-backed rather than part of the database unit of work.
        // It is therefore invalidated only after the reversal commit has durably succeeded.
        if (_returnAnalysisService != null)
        {
            foreach (var securityId in affectedSecurityIds)
            {
                await _returnAnalysisService.InvalidateCacheAsync(securityId, userId);
            }
        }

        _logger.LogInformation(
            "Reversal completed: {ReversedCount} postings reversed, {CreatedCount} reversals created by user {UserId}",
            result.ReversedPostingIds.Count,
            result.CreatedReversalIds.Count,
            userId);

        return result;
    }

    /// <summary>
    /// Snapshot of one pre-operation tracked entity: its state plus detached copies of its original
    /// and current values, captured before the reversal mutates anything.
    /// </summary>
    /// <param name="State">The tracked entity state at snapshot time.</param>
    /// <param name="OriginalValues">Detached copy of the original values, or <c>null</c> for entities in state <c>Added</c>.</param>
    /// <param name="CurrentValues">Detached copy of the current values.</param>
    /// <returns>The created snapshot instance.</returns>
    private sealed record EntityStateSnapshot(
        Microsoft.EntityFrameworkCore.EntityState State,
        Microsoft.EntityFrameworkCore.ChangeTracking.PropertyValues? OriginalValues,
        Microsoft.EntityFrameworkCore.ChangeTracking.PropertyValues CurrentValues);

    /// <summary>
    /// Captures the state and values of every entity tracked when the reversal starts. Entities in
    /// state <c>Added</c> carry no original values — they are caller-owned pending inserts whose
    /// reset is deliberately skipped later.
    /// </summary>
    /// <returns>The snapshot map keyed by entity instance.</returns>
    private Dictionary<object, EntityStateSnapshot> SnapshotTrackedEntities()
    {
        var snapshots = new Dictionary<object, EntityStateSnapshot>();
        foreach (var entry in _context.ChangeTracker.Entries())
        {
            var originalValues = entry.State == Microsoft.EntityFrameworkCore.EntityState.Added
                ? null
                : entry.OriginalValues.Clone();
            snapshots[entry.Entity] = new EntityStateSnapshot(entry.State, originalValues, entry.CurrentValues.Clone());
        }
        return snapshots;
    }

    /// <summary>
    /// Synchronizes the change tracker with the rolled-back database state: entities the failed
    /// operation started tracking (reversal postings, the reversal statement draft and its entries,
    /// touched aggregate rows) are detached, and pre-existing entities are restored to the exact
    /// state and values captured before the operation — including after a completed first
    /// <c>SaveChangesAsync</c>, whose accept-all-changes pass would otherwise have turned the
    /// rolled-back reversal markings into the new original values of the tracked originals.
    /// Without this reset the shared scoped context would carry the supposedly rolled-back
    /// mutations as pending changes, and a later <c>SaveChangesAsync</c> of the same scope — outside
    /// any transaction and without the accompanying statement draft, aggregates and audit record —
    /// would persist a partial reversal. Entries that already existed in the snapshot with pending
    /// inserts of their own (e.g. the caller-staged audit record in state Added) are deliberately
    /// not touched: they are the caller's unit-of-work responsibility.
    /// </summary>
    /// <param name="preOperationSnapshots">State and value snapshots captured when the reversal started.</param>
    private void ResetUnitOfWorkAfterRollback(IReadOnlyDictionary<object, EntityStateSnapshot> preOperationSnapshots)
    {
        foreach (var entry in _context.ChangeTracker.Entries().ToList())
        {
            if (!preOperationSnapshots.TryGetValue(entry.Entity, out var snapshot))
            {
                // Tracked first during the failed operation: detaching is always safe —
                // unmodified reference data loses nothing, pending inserts can never leak.
                entry.State = Microsoft.EntityFrameworkCore.EntityState.Detached;
                continue;
            }

            if (snapshot.State is Microsoft.EntityFrameworkCore.EntityState.Added or Microsoft.EntityFrameworkCore.EntityState.Detached)
            {
                // Caller-owned pending insert of the enclosing unit of work (e.g. the staged MCP
                // audit record): its discard is the caller's responsibility — never touched here.
                continue;
            }

            // Restore the pre-operation values first: current values undo the in-memory mutation,
            // original values undo the accept-all-changes corruption of a completed inner save.
            entry.CurrentValues.SetValues(snapshot.CurrentValues);
            if (snapshot.OriginalValues != null)
            {
                entry.OriginalValues.SetValues(snapshot.OriginalValues);
            }
            entry.State = snapshot.State;
        }
    }

    /// <inheritdoc />
    public async Task<ReversalValidationDto> CanReverseAsync(Guid postingId, Guid userId, CancellationToken ct = default)
    {
        // Every failure exit reports exactly one error together with its machine-readable kind;
        // the kind is the stable classification contract, the text is freely rephrasable.
        static ReversalValidationDto Invalid(string error, ReversalValidationErrorKind kind)
            => new(false, new[] { error }) { ErrorKinds = new[] { kind } };

        var posting = await _context.Postings.FirstOrDefaultAsync(p => p.Id == postingId, ct);

        if (posting == null)
        {
            return Invalid($"Posting {postingId} not found", ReversalValidationErrorKind.NotFound);
        }

        // Load the complete group before ownership validation: every resolvable reference of the
        // requested posting and all group members must belong to one and the same owner.
        var relatedPostings = await GetRelatedPostingsAsync(postingId, ct);
        var allPostings = relatedPostings.Prepend(posting).ToList();
        var ownerResolution = await ResolveGroupOwnersAsync(allPostings, ct);
        if (ownerResolution.HasUnresolvableReferences)
        {
            return Invalid($"Cannot determine owner for posting {postingId}: the posting or its posting group references accounts, securities, contacts or savings plans that no longer exist, so the group cannot be verified completely", ReversalValidationErrorKind.OwnerNotResolvable);
        }
        var ownerUserIds = ownerResolution.OwnerUserIds;
        if (ownerUserIds.Count == 0)
        {
            return Invalid($"Cannot determine owner for posting {postingId}: no account, security, contact, savings plan or group bank posting reference found", ReversalValidationErrorKind.OwnerNotResolvable);
        }
        if (ownerUserIds.Count > 1)
        {
            return Invalid($"Cannot reverse posting {postingId}: the posting references or its posting group belong to inconsistent owners", ReversalValidationErrorKind.InconsistentOwners);
        }

        var ownerUserId = ownerUserIds.Single();
        if (ownerUserId != userId)
        {
            return Invalid($"User {userId} is not authorized to reverse posting {postingId}", ReversalValidationErrorKind.NotAuthorized);
        }

        // Check if already reversed
        if (posting.ReversedByPostingId.HasValue)
        {
            return Invalid($"Posting {postingId} has already been reversed by posting {posting.ReversedByPostingId.Value}", ReversalValidationErrorKind.AlreadyReversed);
        }

        // Check if this is itself a reversal
        if (posting.ReversalForPostingId.HasValue)
        {
            return Invalid($"Posting {postingId} is itself a reversal and cannot be reversed", ReversalValidationErrorKind.IsReversal);
        }

        // Check for partially reversed group
        var anyAlreadyReversed = allPostings.Any(p => p.ReversedByPostingId.HasValue);
        if (anyAlreadyReversed)
        {
            return Invalid($"Cannot reverse posting {postingId}: group is partially reversed. All-or-nothing policy enforced.", ReversalValidationErrorKind.PartiallyReversedGroup);
        }

        // Check that a bank posting with an account exists as reversal statement draft source
        var draftSource = ResolveReversalStatementDraftSource(posting, allPostings);
        if (draftSource == null)
        {
            return Invalid($"Cannot reverse posting {postingId}: the posting group contains no bank posting with an account as basis for the reversal", ReversalValidationErrorKind.NoBankDraftSource);
        }

        return new ReversalValidationDto(true, Array.Empty<string>());
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Posting>> GetRelatedPostingsAsync(Guid postingId, CancellationToken ct = default)
    {
        var posting = await _context.Postings.FirstOrDefaultAsync(p => p.Id == postingId, ct);
        if (posting == null)
        {
            return Array.Empty<Posting>();
        }

        // A posting with GroupId == Guid.Empty is ungrouped — no related postings exist
        if (posting.GroupId == Guid.Empty)
        {
            return Array.Empty<Posting>();
        }

        // Get all postings with the same GroupId (excluding the original posting itself)
        var relatedPostings = await _context.Postings
            .Where(p => p.GroupId == posting.GroupId && p.Id != postingId)
            .ToListAsync(ct);

        return relatedPostings;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Posting>> GetPostingGroupAsync(Guid postingId, CancellationToken ct = default)
    {
        var posting = await _context.Postings.FirstOrDefaultAsync(p => p.Id == postingId, ct);
        if (posting == null)
        {
            return Array.Empty<Posting>();
        }

        // A posting with GroupId == Guid.Empty is ungrouped — a single-element group
        if (posting.GroupId == Guid.Empty)
        {
            return new[] { posting };
        }

        return await _context.Postings
            .Where(p => p.GroupId == posting.GroupId)
            .ToListAsync(ct);
    }

    /// <summary>
    /// Marks an original posting as reversed and, for relational providers, claims the database row with an
    /// atomic guarded update. The row-count check is the concurrency primitive: only the transaction that
    /// updates a still-unreversed row may continue. In-memory providers do not support guarded bulk updates;
    /// relational regression tests cover the atomic claim.
    /// </summary>
    /// <param name="posting">The original posting to claim.</param>
    /// <param name="reversal">The reversal posting assigned to the original.</param>
    /// <param name="userId">The user initiating the reversal.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <exception cref="PostingAlreadyReversedException">Thrown when a concurrent reversal already claimed the row.</exception>
    private async Task ClaimOriginalPostingForReversalAsync(Posting posting, Posting reversal, Guid userId, CancellationToken ct)
    {
        posting.SetReversedBy(reversal, userId);

        if (!_context.Database.IsRelational())
        {
            return;
        }

        var claimedRows = await _context.Postings
            .Where(p => p.Id == posting.Id && p.ReversedByPostingId == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.ReversedByPostingId, reversal.Id)
                .SetProperty(p => p.ReversedByUserId, userId)
                .SetProperty(p => p.ReversedAtUtc, posting.ReversedAtUtc)
                .SetProperty(p => p.ModifiedUtc, posting.ModifiedUtc), ct);

        if (claimedRows != 1)
        {
            throw new PostingAlreadyReversedException($"Cannot reverse posting {posting.Id}: it was already reversed by a concurrent operation");
        }
    }

    /// <summary>
    /// Creates a reversal posting with negated amount and same dates/references.
    /// </summary>
    /// <param name="original">The original posting to reverse.</param>
    /// <param name="newGroupId">The new group ID for the reversal posting.</param>
    /// <returns>A new reversal posting.</returns>
    private Posting CreateReversalPosting(Posting original, Guid newGroupId)
    {
        var reversalSourceId = Guid.NewGuid(); // New source for reversal

        var reversal = new Posting(
            sourceId: reversalSourceId,
            kind: original.Kind,
            accountId: original.AccountId,
            contactId: original.ContactId,
            savingsPlanId: original.SavingsPlanId,
            securityId: original.SecurityId,
            bookingDate: original.BookingDate,
            valutaDate: original.ValutaDate,
            amount: -original.Amount, // Negated amount
            subject: original.Subject != null ? $"REVERSAL: {original.Subject}" : "REVERSAL",
            recipientName: original.RecipientName,
            description: original.Description,
            securitySubType: original.SecuritySubType,
            quantity: original.Quantity.HasValue ? -original.Quantity.Value : null // Negated quantity
        );

        reversal.SetGroup(newGroupId);
        reversal.SetReversalFor(original);

        return reversal;
    }

    /// <summary>
    /// Creates a statement draft mirroring the original posting for reconciliation purposes.
    /// The draft entry reflects the original booking (same amount, same subject) and carries
    /// all related assignments (contact, savings plan, security) derived from the posting group.
    /// </summary>
    /// <param name="draftSource">The bank posting of the reversed group whose booking is mirrored (must have an AccountId).</param>
    /// <param name="allPostings">All postings in the reversal group (including contact, savings plan, security postings).</param>
    /// <param name="userId">The user initiating the reversal (becomes draft owner).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The created statement draft with a fully assigned entry.</returns>
    private async Task<StatementDraft> CreateReversalStatementDraftAsync(Posting draftSource, IReadOnlyList<Posting> allPostings, Guid userId, CancellationToken ct)
    {
        if (!draftSource.AccountId.HasValue)
        {
            throw new InvalidOperationException("Cannot create statement draft for posting without account");
        }

        var draft = new StatementDraft(
            ownerUserId: userId,
            originalFileName: $"REVERSAL_{draftSource.Id}",
            accountNumber: null,
            description: draftSource.Subject ?? $"Stornierung {draftSource.Id}");

        draft.SetDetectedAccount(draftSource.AccountId.Value);

        // Add entry mirroring the original bank posting (not the counter-booking)
        var entry = draft.AddEntry(
            bookingDate: draftSource.BookingDate,
            amount: draftSource.Amount,
            subject: draftSource.Subject ?? string.Empty,
            recipientName: draftSource.RecipientName,
            valutaDate: draftSource.ValutaDate,
            currencyCode: null,
            bookingDescription: draftSource.Description,
            isAnnounced: false,
            isCostNeutral: false);

        // Derive contact assignment from related contact postings
        var contactPosting = allPostings.FirstOrDefault(p => p.Kind == PostingKind.Contact && p.ContactId.HasValue);
        if (contactPosting != null)
        {
            entry.AssignContactWithoutAccounting(contactPosting.ContactId!.Value);
        }

        // Derive savings plan assignment from related savings plan postings
        var savingsPlanPosting = allPostings.FirstOrDefault(p => p.Kind == PostingKind.SavingsPlan && p.SavingsPlanId.HasValue);
        if (savingsPlanPosting != null)
        {
            entry.AssignSavingsPlan(savingsPlanPosting.SavingsPlanId!.Value);
        }

        // Derive security assignment from related security postings
        var securityPosting = allPostings.FirstOrDefault(p =>
            p.Kind == PostingKind.Security
            && p.SecurityId.HasValue
            && p.SecuritySubType is SecurityPostingSubType.Buy or SecurityPostingSubType.Sell or SecurityPostingSubType.Dividend);

        if (securityPosting != null)
        {
            var txType = securityPosting.SecuritySubType switch
            {
                SecurityPostingSubType.Buy => SecurityTransactionType.Buy,
                SecurityPostingSubType.Sell => SecurityTransactionType.Sell,
                SecurityPostingSubType.Dividend => SecurityTransactionType.Dividend,
                _ => (SecurityTransactionType?)null
            };

            var feeAmount = allPostings
                .Where(p => p.Kind == PostingKind.Security && p.SecuritySubType == SecurityPostingSubType.Fee)
                .Sum(p => Math.Abs(p.Amount));

            var taxAmount = allPostings
                .Where(p => p.Kind == PostingKind.Security && p.SecuritySubType == SecurityPostingSubType.Tax)
                .Sum(p => Math.Abs(p.Amount));

            entry.SetSecurity(
                securityId: securityPosting.SecurityId!.Value,
                txType: txType,
                quantity: securityPosting.Quantity,
                fee: feeAmount == 0 ? null : feeAmount,
                tax: taxAmount == 0 ? null : taxAmount);
        }

        _context.StatementDrafts.Add(draft);
        await _context.SaveChangesAsync(ct);

        return draft;
    }

    /// <summary>
    /// Result of the fail-closed group owner resolution: the distinct owners of every referenced
    /// target entity plus a flag indicating whether any non-empty reference could not be resolved
    /// to an existing target entity.
    /// </summary>
    /// <param name="OwnerUserIds">The distinct owner user IDs resolvable from the group's references.</param>
    /// <param name="HasUnresolvableReferences">
    /// <c>true</c> when at least one referenced account, security, contact or savings plan does not
    /// exist in the database. Such a group can never be verified completely and must fail closed.
    /// </param>
    /// <returns>The created resolution result.</returns>
    private sealed record OwnerResolution(IReadOnlyCollection<Guid> OwnerUserIds, bool HasUnresolvableReferences);

    /// <summary>
    /// Resolves the distinct owners of every account, security, contact and savings plan referenced
    /// by the complete posting group — fail-closed. Every non-empty reference of every group member
    /// must resolve to an existing target entity; a missing target entity is reported via
    /// <see cref="OwnerResolution.HasUnresolvableReferences"/> instead of being silently skipped,
    /// because a partially verifiable group must never authorize the mutation of all its members.
    /// Existing but archived or inactive entities still yield their owner because the posting
    /// historically belongs to that user. Because the complete group is inspected, a bank posting
    /// of the group naturally participates in this owner set.
    /// </summary>
    /// <param name="postings">The requested posting and all postings of its group.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The resolution result with the distinct owners and the unresolvable-reference flag.</returns>
    private async Task<OwnerResolution> ResolveGroupOwnersAsync(IReadOnlyList<Posting> postings, CancellationToken ct)
    {
        var ownerUserIds = new HashSet<Guid>();
        var hasUnresolvableReferences = false;

        var accountIds = postings.Where(p => p.AccountId.HasValue).Select(p => p.AccountId!.Value).Distinct().ToArray();
        if (accountIds.Length > 0)
        {
            var accountOwners = await _context.Accounts
                .Where(a => accountIds.Contains(a.Id))
                .Select(a => a.OwnerUserId)
                .ToListAsync(ct);
            hasUnresolvableReferences |= accountOwners.Count < accountIds.Length;
            ownerUserIds.UnionWith(accountOwners);
        }

        var securityIds = postings.Where(p => p.SecurityId.HasValue).Select(p => p.SecurityId!.Value).Distinct().ToArray();
        if (securityIds.Length > 0)
        {
            var securityOwners = await _context.Securities
                .Where(s => securityIds.Contains(s.Id))
                .Select(s => s.OwnerUserId)
                .ToListAsync(ct);
            hasUnresolvableReferences |= securityOwners.Count < securityIds.Length;
            ownerUserIds.UnionWith(securityOwners);
        }

        var contactIds = postings.Where(p => p.ContactId.HasValue).Select(p => p.ContactId!.Value).Distinct().ToArray();
        if (contactIds.Length > 0)
        {
            var contactOwners = await _context.Contacts
                .Where(c => contactIds.Contains(c.Id))
                .Select(c => c.OwnerUserId)
                .ToListAsync(ct);
            hasUnresolvableReferences |= contactOwners.Count < contactIds.Length;
            ownerUserIds.UnionWith(contactOwners);
        }

        var savingsPlanIds = postings.Where(p => p.SavingsPlanId.HasValue).Select(p => p.SavingsPlanId!.Value).Distinct().ToArray();
        if (savingsPlanIds.Length > 0)
        {
            var savingsPlanOwners = await _context.SavingsPlans
                .Where(sp => savingsPlanIds.Contains(sp.Id))
                .Select(sp => sp.OwnerUserId)
                .ToListAsync(ct);
            hasUnresolvableReferences |= savingsPlanOwners.Count < savingsPlanIds.Length;
            ownerUserIds.UnionWith(savingsPlanOwners);
        }

        return new OwnerResolution(ownerUserIds, hasUnresolvableReferences);
    }

    /// <summary>
    /// Determines the bank posting with an account within the complete original posting group that serves
    /// as the basis for the reversal statement draft. The requested posting is preferred when it is itself
    /// a bank posting with an account; otherwise the first bank posting with an account in the group is used.
    /// </summary>
    /// <param name="original">The posting the reversal was requested for.</param>
    /// <param name="allPostings">All postings of the original group including the requested posting.</param>
    /// <returns>The bank posting to mirror in the reversal statement draft, or <c>null</c> when the group contains none.</returns>
    private static Posting? ResolveReversalStatementDraftSource(Posting original, IReadOnlyList<Posting> allPostings)
    {
        if (original.Kind == PostingKind.Bank && original.AccountId.HasValue)
        {
            return original;
        }

        return allPostings.FirstOrDefault(p => p.Kind == PostingKind.Bank && p.AccountId.HasValue);
    }
}
