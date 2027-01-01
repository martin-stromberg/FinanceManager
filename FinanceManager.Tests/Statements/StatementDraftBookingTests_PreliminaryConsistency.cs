using FinanceManager.Application.Aggregates;
using FinanceManager.Application.Attachments;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Attachments;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Statements;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Aggregates;
using FinanceManager.Infrastructure.Statements;
using FinanceManager.Infrastructure.Statements.Files;
using FinanceManager.Shared.Dtos.Attachments;
using FinanceManager.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// SQLite regression tests for the replacement of preliminary postings by real statement bookings.
/// The assertions compare the durable account balance, bank posting raw sum and bank aggregate sums
/// after the productive booking path, without rebuilding any aggregate.
/// </summary>
public sealed class StatementDraftBookingTests_PreliminaryConsistency
{
    private sealed class StubStatementFileFactory : IStatementFileFactory
    {
        public IStatementFile? Load(string fileName, byte[] fileBytes) => null;
    }

    private sealed class ControlledFailingPostingAggregateService : IPostingAggregateService
    {
        private readonly PostingAggregateService _inner;

        public ControlledFailingPostingAggregateService(AppDbContext db)
        {
            _inner = new PostingAggregateService(db);
        }

        public bool FailEnabled { get; set; }

        public Task UpsertForPostingAsync(Posting posting, CancellationToken ct)
        {
            if (FailEnabled && posting.Kind == PostingKind.Bank && string.Equals(posting.Subject, "Final", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Controlled aggregate failure during final booking after preliminary replacement.");
            }
            return _inner.UpsertForPostingAsync(posting, ct);
        }

        public Task ApplyAmountDeltaAsync(Posting posting, decimal amountDelta, CancellationToken ct)
            => _inner.ApplyAmountDeltaAsync(posting, amountDelta, ct);

        public Task RebuildForUserAsync(Guid userId, Action<int, int> progressCallback, CancellationToken ct)
            => _inner.RebuildForUserAsync(userId, progressCallback, ct);
    }

    private sealed class TransactionStartGateInterceptor : DbTransactionInterceptor
    {
        private readonly TaskCompletionSource<bool> _bothTransactionStartsObserved;
        private readonly TaskCompletionSource<bool> _release;
        private AppDbContext? _firstBookingContext;
        private AppDbContext? _secondBookingContext;
        private int _transactionStartCount;

        public TransactionStartGateInterceptor(
            TaskCompletionSource<bool> bothTransactionStartsObserved,
            TaskCompletionSource<bool> release)
        {
            _bothTransactionStartsObserved = bothTransactionStartsObserved;
            _release = release;
        }

        public void ObserveBookingContexts(AppDbContext firstBookingContext, AppDbContext secondBookingContext)
        {
            _firstBookingContext = firstBookingContext;
            _secondBookingContext = secondBookingContext;
        }

        public override async ValueTask<InterceptionResult<System.Data.Common.DbTransaction>> TransactionStartingAsync(
            System.Data.Common.DbConnection connection,
            TransactionStartingEventData eventData,
            InterceptionResult<System.Data.Common.DbTransaction> result,
            CancellationToken cancellationToken = default)
        {
            // Guard rows are written through short-lived sibling contexts that inherit the same options.
            // Only the two service contexts themselves represent the coordinated booking transaction starts;
            // counting the guard save transactions would make the race test pass for the wrong reason.
            if (!ReferenceEquals(eventData.Context, _firstBookingContext)
                && !ReferenceEquals(eventData.Context, _secondBookingContext))
            {
                return await base.TransactionStartingAsync(connection, eventData, result, cancellationToken);
            }

            var startNumber = Interlocked.Increment(ref _transactionStartCount);
            if (startNumber == 2)
            {
                _bothTransactionStartsObserved.TrySetResult(true);
            }
            if (startNumber <= 2)
            {
                await _release.Task.WaitAsync(cancellationToken);
            }

            return await base.TransactionStartingAsync(connection, eventData, result, cancellationToken);
        }
    }

    private sealed class ZeroRowPreliminaryClaimInterceptor : DbCommandInterceptor
    {
        public override InterceptionResult<int> NonQueryExecuting(
            System.Data.Common.DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result)
        {
            ForceZeroRowsForPreliminaryClaim(command);
            return base.NonQueryExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            System.Data.Common.DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            ForceZeroRowsForPreliminaryClaim(command);
            return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }

        private static void ForceZeroRowsForPreliminaryClaim(System.Data.Common.DbCommand command)
        {
            if (command.CommandText.Contains("UPDATE", StringComparison.OrdinalIgnoreCase)
                && command.CommandText.Contains("ReversedByPostingId", StringComparison.Ordinal))
            {
                command.CommandText += " AND 1 = 0";
            }
        }
    }

    private static SqliteConnection CreateOpenConnection()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        return conn;
    }

    private static AppDbContext CreateDbContext(SqliteConnection conn, IInterceptor? interceptor = null)
    {
        var builder = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(conn);
        if (interceptor != null)
        {
            builder.AddInterceptors(interceptor);
        }
        var db = new AppDbContext(builder.Options);
        db.Database.EnsureCreated();
        return db;
    }

    private static AppDbContext CreateDbContext(string connectionString, IInterceptor? interceptor = null)
    {
        var builder = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connectionString);
        if (interceptor != null)
        {
            builder.AddInterceptors(interceptor);
        }
        return new AppDbContext(builder.Options);
    }

    private static StatementDraftService CreateService(AppDbContext db, IPostingAggregateService aggregateService, IAttachmentService? attachmentService = null)
    {
        return new StatementDraftService(
            db,
            aggregateService,
            new StubAccountService(),
            new StubStatementFileFactory(),
            null,
            NullLogger<StatementDraftService>.Instance,
            attachmentService);
    }

    private static IAttachmentService CreateHoldingAttachmentService(
        TaskCompletionSource<bool> bookingReachedLateStage,
        TaskCompletionSource<bool> releaseBooking)
    {
        var attachments = new Mock<IAttachmentService>();
        attachments.Setup(a => a.ListAsync(
                It.IsAny<Guid>(),
                It.IsAny<AttachmentEntityKind>(),
                It.IsAny<Guid>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Guid?>(),
                It.IsAny<bool?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(() => WaitForReleaseAsync(bookingReachedLateStage, releaseBooking));
        return attachments.Object;
    }

    private static async Task<IReadOnlyList<AttachmentDto>> WaitForReleaseAsync(
        TaskCompletionSource<bool> bookingReachedLateStage,
        TaskCompletionSource<bool> releaseBooking)
    {
        bookingReachedLateStage.TrySetResult(true);
        await releaseBooking.Task;
        return Array.Empty<AttachmentDto>();
    }

    private static async Task<Guid> SeedOwnerAsync(AppDbContext db, CancellationToken ct)
    {
        var ownerUser = new FinanceManager.Domain.Users.User("owner", "hash", true);
        db.Users.Add(ownerUser);
        await db.SaveChangesAsync(ct);
        db.Contacts.Add(new Contact(ownerUser.Id, "Ich", ContactType.Self, null, null));
        await db.SaveChangesAsync(ct);
        return ownerUser.Id;
    }

    private static async Task<(Account account, Contact bank)> AddAccountAsync(AppDbContext db, Guid owner, CancellationToken ct)
    {
        var bank = new Contact(owner, "Bank", ContactType.Bank, null, null);
        db.Contacts.Add(bank);
        await db.SaveChangesAsync(ct);
        var account = new Account(owner, AccountType.Giro, "Testkonto", "DE00", bank.Id);
        db.Accounts.Add(account);
        await db.SaveChangesAsync(ct);
        return (account, bank);
    }

    private static async Task<StatementDraft> CreateDraftAsync(AppDbContext db, Guid owner, Guid accountId, bool preliminary, CancellationToken ct)
    {
        var draft = new StatementDraft(owner, "file.csv", "", "");
        draft.SetDetectedAccount(accountId);
        if (preliminary)
        {
            draft.MarkAsPreliminary();
        }
        db.StatementDrafts.Add(draft);
        await db.SaveChangesAsync(ct);
        return draft;
    }

    private static async Task<StatementDraftEntry> AddAccountedEntryAsync(
        AppDbContext db,
        StatementDraft draft,
        Contact contact,
        decimal amount,
        string subject,
        CancellationToken ct)
    {
        var bookingDate = new DateTime(2026, 6, 15);
        var entry = draft.AddEntry(bookingDate, amount, subject, contact.Name, bookingDate, "EUR", null, false);
        db.Entry(entry).State = EntityState.Added;
        entry.MarkAccounted(contact.Id);
        await db.SaveChangesAsync(ct);
        return entry;
    }

    private static void AssertBankAggregatesEqualAmount(IReadOnlyCollection<PostingAggregate> aggregates, decimal expectedAmount)
    {
        Assert.NotEmpty(aggregates);
        var sumsByPeriodAndDateKind = aggregates
            .GroupBy(a => new { a.Period, a.DateKind })
            .Select(g => g.Sum(a => a.Amount))
            .ToList();
        Assert.Equal(8, sumsByPeriodAndDateKind.Count);
        Assert.All(sumsByPeriodAndDateKind, sum => Assert.Equal(expectedAmount, sum));
    }

    /// <summary>
    /// A real statement booking replaces a preliminary posting instead of adding a second amount:
    /// balance, raw bank posting sum and every bank period/date-kind aggregate end at the final amount exactly once.
    /// </summary>
    [Fact]
    public async Task BookAsync_ShouldNetOriginalAndFinalAmountExactlyOnce_WhenReplacingPreliminaryPosting()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var conn = CreateOpenConnection();
        await using var db = CreateDbContext(conn);
        var owner = await SeedOwnerAsync(db, ct);
        var (account, _) = await AddAccountAsync(db, owner, ct);
        var sut = CreateService(db, new PostingAggregateService(db));
        const decimal finalAmount = -80m;

        var shop = new Contact(owner, "Shop GmbH", ContactType.Organization, null, null, false);
        db.Contacts.Add(shop);
        await db.SaveChangesAsync(ct);

        var preliminaryDraft = await CreateDraftAsync(db, owner, account.Id, preliminary: true, ct);
        var preliminaryEntry = await AddAccountedEntryAsync(db, preliminaryDraft, shop, finalAmount, "Preliminary", ct);
        var preliminaryResult = await sut.BookAsync(preliminaryDraft.Id, preliminaryEntry.Id, owner, false, ct);
        Assert.True(preliminaryResult.Success);

        var realDraft = await CreateDraftAsync(db, owner, account.Id, preliminary: false, ct);
        var realEntry = await AddAccountedEntryAsync(db, realDraft, shop, finalAmount, "Final", ct);
        var realResult = await sut.BookAsync(realDraft.Id, realEntry.Id, owner, true, ct);
        Assert.True(realResult.Success);

        db.ChangeTracker.Clear();

        var persistedAccount = await db.Accounts.AsNoTracking().SingleAsync(a => a.Id == account.Id, ct);
        Assert.Equal(finalAmount, persistedAccount.CurrentBalance);

        var originalPostings = await db.Postings.AsNoTracking()
            .Where(p => p.SourceId == preliminaryEntry.Id)
            .ToListAsync(ct);
        Assert.NotEmpty(originalPostings);
        Assert.All(originalPostings, p =>
        {
            Assert.True(p.IsReversed);
            Assert.Equal(0m, p.Amount);
            Assert.Equal(finalAmount, p.OriginalAmount);
        });

        var bankPostings = await db.Postings.AsNoTracking()
            .Where(p => p.Kind == PostingKind.Bank && p.AccountId == account.Id)
            .ToListAsync(ct);
        Assert.Equal(finalAmount, bankPostings.Sum(p => p.Amount));
        var replacementMarkers = bankPostings.Where(p => p.IsReversal).ToList();
        Assert.NotEmpty(replacementMarkers);
        Assert.All(replacementMarkers, p => Assert.Equal(0m, p.Amount));

        var bankAggregates = await db.PostingAggregates.AsNoTracking()
            .Where(a => a.Kind == PostingKind.Bank && a.AccountId == account.Id)
            .ToListAsync(ct);
        AssertBankAggregatesEqualAmount(bankAggregates, finalAmount);
    }

    /// <summary>
    /// When the aggregate update fails during replacement, the durable state must remain the state before
    /// the real booking: the preliminary amount, account balance and aggregates survive unchanged and no
    /// zeroed original, reversal marker or final partial posting leaks through the later guard cleanup save.
    /// </summary>
    [Fact]
    public async Task BookAsync_ShouldRollBackOriginalBalanceAndAggregates_WhenPreliminaryReplacementFails()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var conn = CreateOpenConnection();
        Guid owner;
        Guid accountId;
        Guid preliminaryEntryId;
        Guid realDraftId;
        Guid realEntryId;
        const decimal preliminaryAmount = -80m;

        await using (var setupDb = CreateDbContext(conn))
        {
            owner = await SeedOwnerAsync(setupDb, ct);
            var (account, _) = await AddAccountAsync(setupDb, owner, ct);
            accountId = account.Id;
            var setupSut = CreateService(setupDb, new PostingAggregateService(setupDb));

            var shop = new Contact(owner, "Shop GmbH", ContactType.Organization, null, null, false);
            setupDb.Contacts.Add(shop);
            await setupDb.SaveChangesAsync(ct);

            var preliminaryDraft = await CreateDraftAsync(setupDb, owner, accountId, preliminary: true, ct);
            var preliminaryEntry = await AddAccountedEntryAsync(setupDb, preliminaryDraft, shop, preliminaryAmount, "Preliminary", ct);
            preliminaryEntryId = preliminaryEntry.Id;
            var preliminaryResult = await setupSut.BookAsync(preliminaryDraft.Id, preliminaryEntry.Id, owner, false, ct);
            Assert.True(preliminaryResult.Success);

            var realDraft = await CreateDraftAsync(setupDb, owner, accountId, preliminary: false, ct);
            var realEntry = await AddAccountedEntryAsync(setupDb, realDraft, shop, preliminaryAmount, "Final", ct);
            realDraftId = realDraft.Id;
            realEntryId = realEntry.Id;
        }

        await using (var realDb = CreateDbContext(conn))
        {
            var failingAggregates = new ControlledFailingPostingAggregateService(realDb)
            {
                FailEnabled = true
            };
            var realSut = CreateService(realDb, failingAggregates);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => realSut.BookAsync(realDraftId, realEntryId, owner, true, ct));
        }

        await using var verifyDb = CreateDbContext(conn);
        var persistedAccount = await verifyDb.Accounts.AsNoTracking().SingleAsync(a => a.Id == accountId, ct);
        Assert.Equal(preliminaryAmount, persistedAccount.CurrentBalance);

        var originalPostings = await verifyDb.Postings.AsNoTracking()
            .Where(p => p.SourceId == preliminaryEntryId)
            .ToListAsync(ct);
        Assert.NotEmpty(originalPostings);
        Assert.All(originalPostings, p =>
        {
            Assert.False(p.IsReversed);
            Assert.Equal(preliminaryAmount, p.Amount);
            Assert.Null(p.OriginalAmount);
        });

        var allPostings = await verifyDb.Postings.AsNoTracking().ToListAsync(ct);
        Assert.DoesNotContain(allPostings, p => p.IsReversal);
        Assert.DoesNotContain(allPostings, p => p.SourceId == realEntryId);

        var bankAggregates = await verifyDb.PostingAggregates.AsNoTracking()
            .Where(a => a.Kind == PostingKind.Bank && a.AccountId == accountId)
            .ToListAsync(ct);
        AssertBankAggregatesEqualAmount(bankAggregates, preliminaryAmount);
    }

    /// <summary>
    /// A zero-row atomic claim is the same outcome as losing the claim to a concurrent booking: the booking must be
    /// classified retryable and must not leave a reversal marker, final posting or changed preliminary original behind.
    /// </summary>
    [Fact]
    public async Task BookAsync_ShouldReturnRetryableInProgressWithoutPartialState_WhenPreliminaryClaimIsLost()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var conn = CreateOpenConnection();
        Guid owner;
        Guid accountId;
        Guid preliminaryEntryId;
        Guid realDraftId;
        Guid realEntryId;
        const decimal preliminaryAmount = -80m;

        await using (var setupDb = CreateDbContext(conn))
        {
            owner = await SeedOwnerAsync(setupDb, ct);
            var (account, _) = await AddAccountAsync(setupDb, owner, ct);
            accountId = account.Id;
            var setupSut = CreateService(setupDb, new PostingAggregateService(setupDb));

            var shop = new Contact(owner, "Shop GmbH", ContactType.Organization, null, null, false);
            setupDb.Contacts.Add(shop);
            await setupDb.SaveChangesAsync(ct);

            var preliminaryDraft = await CreateDraftAsync(setupDb, owner, accountId, preliminary: true, ct);
            var preliminaryEntry = await AddAccountedEntryAsync(setupDb, preliminaryDraft, shop, preliminaryAmount, "Preliminary", ct);
            preliminaryEntryId = preliminaryEntry.Id;
            var preliminaryResult = await setupSut.BookAsync(preliminaryDraft.Id, preliminaryEntry.Id, owner, false, ct);
            Assert.True(preliminaryResult.Success);

            var realDraft = await CreateDraftAsync(setupDb, owner, accountId, preliminary: false, ct);
            var realEntry = await AddAccountedEntryAsync(setupDb, realDraft, shop, preliminaryAmount, "Final", ct);
            realDraftId = realDraft.Id;
            realEntryId = realEntry.Id;
        }

        await using (var realDb = CreateDbContext(conn, new ZeroRowPreliminaryClaimInterceptor()))
        {
            var realSut = CreateService(realDb, new PostingAggregateService(realDb));
            var result = await realSut.BookAsync(realDraftId, realEntryId, owner, true, ct);

            Assert.False(result.Success);
            Assert.Equal("BOOKING_IN_PROGRESS", result.ErrorCode);
            Assert.True(result.Retryable);

            // The failed booking may leave caller-owned tracked state, but none of its own staged reversal
            // markers or postings. A later save of the same scoped context must therefore remain a no-op for
            // the rolled-back replacement.
            await realDb.SaveChangesAsync(ct);
        }

        await using var verifyDb = CreateDbContext(conn);
        var persistedAccount = await verifyDb.Accounts.AsNoTracking().SingleAsync(a => a.Id == accountId, ct);
        Assert.Equal(preliminaryAmount, persistedAccount.CurrentBalance);

        var originalPostings = await verifyDb.Postings.AsNoTracking()
            .Where(p => p.SourceId == preliminaryEntryId)
            .ToListAsync(ct);
        Assert.NotEmpty(originalPostings);
        Assert.All(originalPostings, p =>
        {
            Assert.False(p.IsReversed);
            Assert.Equal(preliminaryAmount, p.Amount);
            Assert.Null(p.OriginalAmount);
        });

        var allPostings = await verifyDb.Postings.AsNoTracking().ToListAsync(ct);
        Assert.DoesNotContain(allPostings, p => p.IsReversal);
        Assert.DoesNotContain(allPostings, p => p.SourceId == realEntryId);
        var bankAggregates = await verifyDb.PostingAggregates.AsNoTracking()
            .Where(a => a.Kind == PostingKind.Bank && a.AccountId == accountId)
            .ToListAsync(ct);
        AssertBankAggregatesEqualAmount(bankAggregates, preliminaryAmount);
    }

    /// <summary>
    /// SQLite serializes overlapping booking transactions through its database lock. This coordinated two-context
    /// regression documents that lock outcome for two final drafts of one account: the loser must receive the
    /// fachliche retryable concurrency result instead of a raw SQLite locking error, only one run may apply the
    /// preliminary compensation, and the durable balance and aggregates must still contain the final amount exactly once.
    /// The atomic replacement claim itself is covered separately by the zero-row claim regression above.
    /// </summary>
    [Fact]
    public async Task BookAsync_ShouldReturnRetryableInProgressWithoutDoubleCompensation_WhenTwoFinalDraftsCompete()
    {
        var ct = TestContext.Current.CancellationToken;
        var databasePath = Path.Combine(Path.GetTempPath(), $"fm-preliminary-race-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={databasePath};Pooling=False;Default Timeout=1";
        try
        {
            Guid owner;
            Guid accountId;
            Guid preliminaryEntryId;
            Guid firstFinalDraftId;
            Guid firstFinalEntryId;
            Guid secondFinalDraftId;
            Guid secondFinalEntryId;
            const decimal amount = -80m;

            await using (var setupDb = CreateDbContext(connectionString))
            {
                await setupDb.Database.EnsureCreatedAsync(ct);
                owner = await SeedOwnerAsync(setupDb, ct);
                var (account, _) = await AddAccountAsync(setupDb, owner, ct);
                accountId = account.Id;
                var setupSut = CreateService(setupDb, new PostingAggregateService(setupDb));

                var shop = new Contact(owner, "Shop GmbH", ContactType.Organization, null, null, false);
                setupDb.Contacts.Add(shop);
                await setupDb.SaveChangesAsync(ct);

                var preliminaryDraft = await CreateDraftAsync(setupDb, owner, accountId, preliminary: true, ct);
                var preliminaryEntry = await AddAccountedEntryAsync(setupDb, preliminaryDraft, shop, amount, "Preliminary", ct);
                preliminaryEntryId = preliminaryEntry.Id;
                var preliminaryResult = await setupSut.BookAsync(preliminaryDraft.Id, preliminaryEntry.Id, owner, false, ct);
                Assert.True(preliminaryResult.Success);

                var firstFinalDraft = await CreateDraftAsync(setupDb, owner, accountId, preliminary: false, ct);
                var firstFinalEntry = await AddAccountedEntryAsync(setupDb, firstFinalDraft, shop, amount, "Final A", ct);
                firstFinalDraftId = firstFinalDraft.Id;
                firstFinalEntryId = firstFinalEntry.Id;

                var secondFinalDraft = await CreateDraftAsync(setupDb, owner, accountId, preliminary: false, ct);
                var secondFinalEntry = await AddAccountedEntryAsync(setupDb, secondFinalDraft, shop, amount, "Final B", ct);
                secondFinalDraftId = secondFinalDraft.Id;
                secondFinalEntryId = secondFinalEntry.Id;
            }

            var bookingReachedLateStage = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var releaseBooking = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            await using var firstDb = CreateDbContext(connectionString);
            await using var secondDb = CreateDbContext(connectionString);
            var firstAttachments = CreateHoldingAttachmentService(bookingReachedLateStage, releaseBooking);
            var firstSut = CreateService(firstDb, new PostingAggregateService(firstDb), firstAttachments);
            var secondSut = CreateService(secondDb, new PostingAggregateService(secondDb));

            var firstTask = firstSut.BookAsync(firstFinalDraftId, firstFinalEntryId, owner, true, CancellationToken.None);
            var lateStageSignal = await Task.WhenAny(bookingReachedLateStage.Task, Task.Delay(TimeSpan.FromSeconds(10), ct));
            Assert.Same(bookingReachedLateStage.Task, lateStageSignal);

            var secondTask = secondSut.BookAsync(secondFinalDraftId, secondFinalEntryId, owner, true, CancellationToken.None);
            BookingResult secondResult;
            try
            {
                secondResult = await secondTask;
            }
            finally
            {
                releaseBooking.TrySetResult(true);
            }

            var firstResult = await firstTask;
            Assert.True(firstResult.Success);
            Assert.False(secondResult.Success);
            Assert.Equal("BOOKING_IN_PROGRESS", secondResult.ErrorCode);
            Assert.True(secondResult.Retryable);

            await using var verifyDb = CreateDbContext(connectionString);
            var postings = await verifyDb.Postings.AsNoTracking()
                .Where(p => p.AccountId == accountId || p.ContactId != null)
                .ToListAsync(ct);
            var preliminaryBankPosting = postings.Single(p => p.SourceId == preliminaryEntryId && p.Kind == PostingKind.Bank);
            var reversalMarkers = postings
                .Where(p => p.ReversalForPostingId == preliminaryBankPosting.Id)
                .ToList();
            var finalBankPostingCount = postings.Count(p =>
                (p.SourceId == firstFinalEntryId || p.SourceId == secondFinalEntryId) && p.Kind == PostingKind.Bank);
            var persistedAccount = await verifyDb.Accounts.AsNoTracking().SingleAsync(a => a.Id == accountId, ct);
            var bankPostings = postings.Where(p => p.Kind == PostingKind.Bank && p.AccountId == accountId).ToList();
            var bankAggregates = await verifyDb.PostingAggregates.AsNoTracking()
                .Where(a => a.Kind == PostingKind.Bank && a.AccountId == accountId)
                .ToListAsync(ct);

            Assert.Single(reversalMarkers);
            Assert.Equal(1, finalBankPostingCount);
            Assert.Equal(amount, persistedAccount.CurrentBalance);
            Assert.Equal(amount, bankPostings.Sum(p => p.Amount));
            AssertBankAggregatesEqualAmount(bankAggregates, amount);
        }
        finally
        {
            foreach (var path in new[] { databasePath, databasePath + "-wal", databasePath + "-shm" })
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }
    }

    /// <summary>
    /// Both draft-specific guards can be acquired before an external SQLite writer blocks the booking
    /// transaction begins. Reaching <c>BeginTransactionAsync</c> proves guard acquisition, so a transaction
    /// start gate holds both flows immediately before their <c>BEGIN IMMEDIATE</c> commands. The test then
    /// takes a real write lock and only afterwards releases both flows into the blocked transaction race.
    /// </summary>
    [Fact]
    public async Task BookAsync_ShouldReturnRetryableInProgress_WhenBothGuardsAreAcquiredAndTransactionBeginIsLocked()
    {
        var ct = TestContext.Current.CancellationToken;
        var databasePath = Path.Combine(Path.GetTempPath(), $"fm-booking-begin-lock-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={databasePath};Pooling=False;Default Timeout=1";
        try
        {
            Guid owner;
            Guid accountId;
            Guid preliminaryEntryId;
            Guid firstFinalDraftId;
            Guid firstFinalEntryId;
            Guid secondFinalDraftId;
            Guid secondFinalEntryId;
            const decimal amount = -80m;

            await using (var setupDb = CreateDbContext(connectionString))
            {
                await setupDb.Database.EnsureCreatedAsync(ct);
                owner = await SeedOwnerAsync(setupDb, ct);
                var (account, _) = await AddAccountAsync(setupDb, owner, ct);
                accountId = account.Id;
                var setupSut = CreateService(setupDb, new PostingAggregateService(setupDb));

                var shop = new Contact(owner, "Shop GmbH", ContactType.Organization, null, null, false);
                setupDb.Contacts.Add(shop);
                await setupDb.SaveChangesAsync(ct);

                var preliminaryDraft = await CreateDraftAsync(setupDb, owner, accountId, preliminary: true, ct);
                var preliminaryEntry = await AddAccountedEntryAsync(setupDb, preliminaryDraft, shop, amount, "Preliminary", ct);
                preliminaryEntryId = preliminaryEntry.Id;
                var preliminaryResult = await setupSut.BookAsync(preliminaryDraft.Id, preliminaryEntry.Id, owner, false, ct);
                Assert.True(preliminaryResult.Success);

                var firstFinalDraft = await CreateDraftAsync(setupDb, owner, accountId, preliminary: false, ct);
                var firstFinalEntry = await AddAccountedEntryAsync(setupDb, firstFinalDraft, shop, amount, "Final A", ct);
                firstFinalDraftId = firstFinalDraft.Id;
                firstFinalEntryId = firstFinalEntry.Id;

                var secondFinalDraft = await CreateDraftAsync(setupDb, owner, accountId, preliminary: false, ct);
                var secondFinalEntry = await AddAccountedEntryAsync(setupDb, secondFinalDraft, shop, amount, "Final B", ct);
                secondFinalDraftId = secondFinalDraft.Id;
                secondFinalEntryId = secondFinalEntry.Id;
            }

            var bothBookingTransactionStarts = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var releaseTransactionStarts = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var gate = new TransactionStartGateInterceptor(bothBookingTransactionStarts, releaseTransactionStarts);
            await using var firstDb = CreateDbContext(connectionString, gate);
            await using var secondDb = CreateDbContext(connectionString, gate);
            gate.ObserveBookingContexts(firstDb, secondDb);
            var firstSut = CreateService(firstDb, new PostingAggregateService(firstDb));
            var secondSut = CreateService(secondDb, new PostingAggregateService(secondDb));

            var firstTask = firstSut.BookAsync(firstFinalDraftId, firstFinalEntryId, owner, true, CancellationToken.None);
            var secondTask = secondSut.BookAsync(secondFinalDraftId, secondFinalEntryId, owner, true, CancellationToken.None);
            try
            {
                var guardSignal = await Task.WhenAny(bothBookingTransactionStarts.Task, Task.Delay(TimeSpan.FromSeconds(10), ct));
                Assert.Same(bothBookingTransactionStarts.Task, guardSignal);

                await using (await SqliteWriteLock.AcquireAsync(databasePath, ct))
                {
                    releaseTransactionStarts.TrySetResult(true);
                    var results = await Task.WhenAll(firstTask, secondTask);

                    Assert.All(results, result =>
                    {
                        Assert.False(result.Success);
                        Assert.Equal("BOOKING_IN_PROGRESS", result.ErrorCode);
                        Assert.True(result.Retryable);
                    });
                }
            }
            finally
            {
                releaseTransactionStarts.TrySetResult(true);
            }

            await using var verifyDb = CreateDbContext(connectionString);
            var postings = await verifyDb.Postings.AsNoTracking().ToListAsync(ct);
            var preliminaryBankPosting = postings.Single(p => p.SourceId == preliminaryEntryId && p.Kind == PostingKind.Bank);
            Assert.Equal(0, postings.Count(p => p.ReversalForPostingId == preliminaryBankPosting.Id));
            Assert.Equal(0, postings.Count(p =>
                (p.SourceId == firstFinalEntryId || p.SourceId == secondFinalEntryId) && p.Kind == PostingKind.Bank));
            var persistedAccount = await verifyDb.Accounts.AsNoTracking().SingleAsync(a => a.Id == accountId, ct);
            Assert.Equal(amount, persistedAccount.CurrentBalance);
            var bankAggregates = await verifyDb.PostingAggregates.AsNoTracking()
                .Where(a => a.Kind == PostingKind.Bank && a.AccountId == accountId)
                .ToListAsync(ct);
            AssertBankAggregatesEqualAmount(bankAggregates, amount);
        }
        finally
        {
            foreach (var path in new[] { databasePath, databasePath + "-wal", databasePath + "-shm" })
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }
    }


    /// <summary>
    /// A SQLITE_BUSY failure at the commit boundary is simulated because a second writer cannot take the
    /// SQLite lock after this transaction's <c>BEGIN IMMEDIATE</c> already owns it. The provider-shaped
    /// failure still exercises the productive rollback, tracker restore and retry classification path.
    /// </summary>
    [Fact]
    public async Task BookAsync_ShouldReturnRetryableInProgress_WhenCommitEncountersLockContention()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var conn = CreateOpenConnection();
        Guid owner;
        Guid accountId;
        Guid preliminaryEntryId;
        Guid realDraftId;
        Guid realEntryId;
        const decimal amount = -80m;

        await using (var setupDb = CreateDbContext(conn))
        {
            owner = await SeedOwnerAsync(setupDb, ct);
            var (account, _) = await AddAccountAsync(setupDb, owner, ct);
            accountId = account.Id;
            var setupSut = CreateService(setupDb, new PostingAggregateService(setupDb));

            var shop = new Contact(owner, "Shop GmbH", ContactType.Organization, null, null, false);
            setupDb.Contacts.Add(shop);
            await setupDb.SaveChangesAsync(ct);

            var preliminaryDraft = await CreateDraftAsync(setupDb, owner, accountId, preliminary: true, ct);
            var preliminaryEntry = await AddAccountedEntryAsync(setupDb, preliminaryDraft, shop, amount, "Preliminary", ct);
            preliminaryEntryId = preliminaryEntry.Id;
            var preliminaryResult = await setupSut.BookAsync(preliminaryDraft.Id, preliminaryEntry.Id, owner, false, ct);
            Assert.True(preliminaryResult.Success);

            var realDraft = await CreateDraftAsync(setupDb, owner, accountId, preliminary: false, ct);
            var realEntry = await AddAccountedEntryAsync(setupDb, realDraft, shop, amount, "Final", ct);
            realDraftId = realDraft.Id;
            realEntryId = realEntry.Id;
        }

        var commitInterceptor = new SimulatedSqliteBusyCommitInterceptor(commitNumberToFail: 1);
        await using var realDb = CreateDbContext(conn, commitInterceptor);
        var realSut = CreateService(realDb, new PostingAggregateService(realDb));

        var firstResult = await realSut.BookAsync(realDraftId, realEntryId, owner, true, ct);

        Assert.True(commitInterceptor.Fired);
        Assert.False(firstResult.Success);
        Assert.Equal("BOOKING_IN_PROGRESS", firstResult.ErrorCode);
        Assert.True(firstResult.Retryable);
        Assert.Equal(0, await realDb.Postings.CountAsync(p => p.SourceId == realEntryId, ct));

        var retryResult = await realSut.BookAsync(realDraftId, realEntryId, owner, true, ct);
        Assert.True(retryResult.Success);

        realDb.ChangeTracker.Clear();
        var persistedAccount = await realDb.Accounts.AsNoTracking().SingleAsync(a => a.Id == accountId, ct);
        Assert.Equal(amount, persistedAccount.CurrentBalance);
        var preliminaryPostings = await realDb.Postings.AsNoTracking()
            .Where(p => p.SourceId == preliminaryEntryId)
            .ToListAsync(ct);
        Assert.All(preliminaryPostings, p => Assert.Equal(0m, p.Amount));
        var finalBankPostingCount = await realDb.Postings.CountAsync(p => p.SourceId == realEntryId && p.Kind == PostingKind.Bank, ct);
        Assert.Equal(1, finalBankPostingCount);
        var bankAggregates = await realDb.PostingAggregates.AsNoTracking()
            .Where(a => a.Kind == PostingKind.Bank && a.AccountId == accountId)
            .ToListAsync(ct);
        AssertBankAggregatesEqualAmount(bankAggregates, amount);
    }


}
