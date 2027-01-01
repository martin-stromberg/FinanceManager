using FinanceManager.Application.Aggregates;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Aggregates;
using FinanceManager.Infrastructure.Postings;
using FinanceManager.Infrastructure.Statements;
using FinanceManager.Infrastructure.Statements.Files;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinanceManager.Tests.Infrastructure.Postings;

/// <summary>
/// Relational SQLite regression tests proving that posting reversal keeps the raw bank posting sum,
/// the persisted account balance and the incrementally maintained posting aggregates consistent without
/// any aggregate rebuild.
/// </summary>
public sealed class PostingReversalServiceTests_BalanceConsistency
{
    private static readonly Guid OwnerId = new("11111111-0000-0000-0000-000000000001");

    /// <summary>
    /// A reversal of a production-equivalently seeded bank posting must apply the inverted posting amount
    /// to the account balance in the same committed unit as the reversal postings and aggregates.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldAdjustCurrentBalanceByInvertedAmount_WhenBankPostingIsReversed()
    {
        var dbPath = CreateDatabasePath("single");
        var connectionString = CreateConnectionString(dbPath);
        var ct = TestContext.Current.CancellationToken;
        try
        {
            var options = CreateOptions(connectionString);
            Guid accountId;
            Guid postingId;
            const decimal amount = 123.45m;
            var bookingDate = new DateTime(2026, 1, 10);

            await using (var seedDb = new AppDbContext(options))
            {
                await InitializeDatabaseAsync(seedDb, ct);
                var seeded = await SeedProductionEquivalentBankPostingsAsync(seedDb, new[] { amount }, bookingDate, ct);
                accountId = seeded.Account.Id;
                postingId = seeded.Postings.Single().Id;
            }

            await using (var serviceDb = new AppDbContext(options))
            {
                var service = CreateService(serviceDb);
                await service.ReversePostingAsync(postingId, OwnerId, ct);
            }

            await using var verifyDb = new AppDbContext(options);
            var rawBankSum = await SumBankPostingsAsync(verifyDb, accountId, ct);
            var balance = await GetBalanceAsync(verifyDb, accountId, ct);
            var aggregates = await GetBankAggregatesAsync(verifyDb, accountId, ct);

            Assert.Equal(0m, rawBankSum);
            Assert.Equal(0m, balance);
            Assert.Equal(8, aggregates.Count);
            Assert.All(aggregates, aggregate => Assert.Equal(0m, aggregate.Amount));
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    /// <summary>
    /// Eighty-two independent bank postings of 2026-05-29 reversed one at a time through the existing
    /// single-reversal operation must leave a zero raw bank sum, zero account balance and zero aggregates.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldLeaveZeroBalanceAndAggregates_WhenEightyTwoPostingsAreReversedIndividually()
    {
        var dbPath = CreateDatabasePath("eighty-two");
        var connectionString = CreateConnectionString(dbPath);
        var ct = TestContext.Current.CancellationToken;
        try
        {
            var options = CreateOptions(connectionString);
            var bookingDate = new DateTime(2026, 5, 29);
            var amounts = Enumerable.Range(0, 82)
                .Select(index => (index % 2 == 0 ? 1m : -1m) * (11.17m + index * 0.29m))
                .ToArray();
            var initialSum = amounts.Sum();
            Assert.NotEqual(0m, initialSum);

            Guid accountId;
            List<Guid> postingIds;
            await using (var seedDb = new AppDbContext(options))
            {
                await InitializeDatabaseAsync(seedDb, ct);
                var seeded = await SeedProductionEquivalentBankPostingsAsync(seedDb, amounts, bookingDate, ct);
                accountId = seeded.Account.Id;
                postingIds = seeded.Postings.Select(p => p.Id).ToList();

                Assert.Equal(initialSum, seeded.Account.CurrentBalance);
                Assert.Equal(8, seedDb.PostingAggregates.Local.Count);
                Assert.All(seedDb.PostingAggregates.Local, aggregate => Assert.Equal(initialSum, aggregate.Amount));
            }

            await using (var serviceDb = new AppDbContext(options))
            {
                var service = CreateService(serviceDb);
                foreach (var postingId in postingIds)
                {
                    await service.ReversePostingAsync(postingId, OwnerId, ct);
                }
            }

            await using var verifyDb = new AppDbContext(options);
            var rawBankSum = await SumBankPostingsAsync(verifyDb, accountId, ct);
            var balance = await GetBalanceAsync(verifyDb, accountId, ct);
            var aggregates = await GetBankAggregatesAsync(verifyDb, accountId, ct);
            var reversalCount = await verifyDb.Postings.CountAsync(p => p.ReversalForPostingId != null, ct);

            Assert.Equal(82, reversalCount);
            Assert.Equal(0m, rawBankSum);
            Assert.Equal(0m, balance);
            Assert.Equal(8, aggregates.Count);
            Assert.All(aggregates, aggregate => Assert.Equal(0m, aggregate.Amount));
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    /// <summary>
    /// When aggregate maintenance mutates state and then fails, the reversal transaction and the following
    /// save on the same service context must persist no reversal postings, markings, draft, balance delta
    /// or aggregate delta.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldRollBackPostingsBalanceAndAggregates_WhenAggregateMaintenanceFails()
    {
        var dbPath = CreateDatabasePath("aggregate-failure");
        var connectionString = CreateConnectionString(dbPath);
        var ct = TestContext.Current.CancellationToken;
        try
        {
            var options = CreateOptions(connectionString);
            const decimal amount = 100m;
            var bookingDate = new DateTime(2026, 1, 10);
            Guid accountId;
            Guid postingId;

            await using (var seedDb = new AppDbContext(options))
            {
                await InitializeDatabaseAsync(seedDb, ct);
                var seeded = await SeedProductionEquivalentBankPostingsAsync(seedDb, new[] { amount }, bookingDate, ct);
                accountId = seeded.Account.Id;
                postingId = seeded.Postings.Single().Id;
            }

            var failingAggregates = new ApplyThenFailPostingAggregateService();
            await using (var serviceDb = new AppDbContext(options))
            {
                failingAggregates.Inner = new PostingAggregateService(serviceDb);
                var service = new PostingReversalService(
                    serviceDb,
                    failingAggregates,
                    NullLogger<PostingReversalService>.Instance);

                var failure = await Record.ExceptionAsync(() => service.ReversePostingAsync(postingId, OwnerId, ct));
                Assert.NotNull(failure);
                Assert.True(failingAggregates.UpsertCalled, "The controlled failure must occur after aggregate maintenance ran.");

                await serviceDb.SaveChangesAsync(CancellationToken.None);
            }

            await using var verifyDb = new AppDbContext(options);
            var reversalCount = await verifyDb.Postings.CountAsync(p => p.ReversalForPostingId != null, ct);
            Assert.Equal(0, reversalCount);

            var original = await verifyDb.Postings.AsNoTracking().FirstAsync(p => p.Id == postingId, ct);
            Assert.Null(original.ReversedByPostingId);
            Assert.Null(original.ReversedByUserId);
            Assert.Null(original.ReversedAtUtc);

            var draftCount = await verifyDb.StatementDrafts.CountAsync(d => d.OriginalFileName.StartsWith("Storno"), ct);
            Assert.Equal(0, draftCount);

            var rawBankSum = await SumBankPostingsAsync(verifyDb, accountId, ct);
            var balance = await GetBalanceAsync(verifyDb, accountId, ct);
            var aggregates = await GetBankAggregatesAsync(verifyDb, accountId, ct);

            Assert.Equal(amount, rawBankSum);
            Assert.Equal(amount, balance);
            Assert.Equal(8, aggregates.Count);
            Assert.All(aggregates, aggregate => Assert.Equal(amount, aggregate.Amount));
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    /// <summary>
    /// Two consecutive reversal-and-corrected-rebooking cycles through the productive reversal and draft-booking
    /// services must leave the raw bank sum, account balance and incremental bank aggregates at the final
    /// corrected amount without any aggregate rebuild.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldMatchRawBankSumWithoutRebuild_WhenReversalChainIsRebooked()
    {
        var dbPath = CreateDatabasePath("reversal-chain");
        var connectionString = CreateConnectionString(dbPath);
        var ct = TestContext.Current.CancellationToken;
        try
        {
            var options = CreateOptions(connectionString);
            const decimal initialAmount = 100m;
            var bookingDate = new DateTime(2026, 1, 10);
            Guid accountId;
            Guid initialPostingId;
            Guid shopContactId;

            await using (var seedDb = new AppDbContext(options))
            {
                await InitializeDatabaseAsync(seedDb, ct);
                var seeded = await SeedProductionEquivalentBankPostingsAsync(seedDb, new[] { initialAmount }, bookingDate, ct);
                var contacts = await SeedOwnerAndContactsAsync(seedDb, ct);
                seeded.Account.SetBankContact(contacts.Bank.Id);
                await seedDb.SaveChangesAsync(ct);

                accountId = seeded.Account.Id;
                initialPostingId = seeded.Postings.Single().Id;
                shopContactId = contacts.Shop.Id;
            }

            await using (var initialVerifyDb = new AppDbContext(options))
            {
                await AssertBankConsistencyAsync(initialVerifyDb, accountId, initialAmount, ct);
            }

            async Task<Guid> BookReversalDraftAsync(Guid draftId, decimal correctedAmount)
            {
                await using var bookingDb = new AppDbContext(options);
                var bookingService = CreateStatementDraftService(bookingDb);
                var entry = await bookingDb.StatementDraftEntries.AsNoTracking()
                    .SingleAsync(e => e.DraftId == draftId, ct);

                var updatedEntry = await bookingService.UpdateEntryCoreAsync(
                    draftId,
                    entry.Id,
                    OwnerId,
                    bookingDate,
                    bookingDate,
                    correctedAmount,
                    entry.Subject,
                    entry.RecipientName,
                    entry.CurrencyCode,
                    entry.BookingDescription,
                    ct);
                Assert.NotNull(updatedEntry);

                var assignedDraft = await bookingService.SetEntryContactAsync(draftId, entry.Id, shopContactId, OwnerId, ct);
                Assert.NotNull(assignedDraft);

                var bookingResult = await bookingService.BookAsync(draftId, entry.Id, OwnerId, false, ct);
                Assert.True(
                    bookingResult.Success,
                    $"Booking failed: {string.Join("; ", bookingResult.Validation.Messages.Select(m => $"{m.Code}: {m.Message}"))}");
                return entry.Id;
            }

            ReversalResultDto firstReversal;
            await using (var serviceDb = new AppDbContext(options))
            {
                var service = CreateService(serviceDb);
                firstReversal = await service.ReversePostingAsync(initialPostingId, OwnerId, ct);
            }

            await using (var firstReversalVerifyDb = new AppDbContext(options))
            {
                await AssertBankConsistencyAsync(firstReversalVerifyDb, accountId, 0m, ct);
            }

            var firstRebookedEntryId = await BookReversalDraftAsync(firstReversal.StatementDraftId, 120m);
            await using (var firstRebookingVerifyDb = new AppDbContext(options))
            {
                await AssertBankConsistencyAsync(firstRebookingVerifyDb, accountId, 120m, ct);
            }

            Guid firstRebookedPostingId;
            await using (var postingQueryDb = new AppDbContext(options))
            {
                firstRebookedPostingId = await postingQueryDb.Postings
                    .Where(p => p.Kind == PostingKind.Bank && p.AccountId == accountId && p.SourceId == firstRebookedEntryId)
                    .Select(p => p.Id)
                    .SingleAsync(ct);
            }

            ReversalResultDto secondReversal;
            await using (var serviceDb = new AppDbContext(options))
            {
                var service = CreateService(serviceDb);
                secondReversal = await service.ReversePostingAsync(firstRebookedPostingId, OwnerId, ct);
            }

            await using (var secondReversalVerifyDb = new AppDbContext(options))
            {
                await AssertBankConsistencyAsync(secondReversalVerifyDb, accountId, 0m, ct);
            }

            await BookReversalDraftAsync(secondReversal.StatementDraftId, 80m);
            await using var finalVerifyDb = new AppDbContext(options);
            await AssertBankConsistencyAsync(finalVerifyDb, accountId, 80m, ct);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    private static PostingReversalService CreateService(AppDbContext db)
        => new(db, new PostingAggregateService(db), NullLogger<PostingReversalService>.Instance);

    private static StatementDraftService CreateStatementDraftService(AppDbContext db)
        => new(
            db,
            new PostingAggregateService(db),
            new StubAccountService(),
            new StubStatementFileFactory(),
            readers: null,
            logger: NullLogger<StatementDraftService>.Instance,
            attachments: null);

    private static async Task<(Contact Self, Contact Bank, Contact Shop)> SeedOwnerAndContactsAsync(AppDbContext db, CancellationToken ct)
    {
        var owner = new FinanceManager.Domain.Users.User("balance-consistency-owner", "hash", true);
        owner.Id = OwnerId;
        var self = new Contact(OwnerId, "Ich", ContactType.Self, null, null);
        var bank = new Contact(OwnerId, "Bank", ContactType.Bank, null, null);
        var shop = new Contact(OwnerId, "Shop GmbH", ContactType.Organization, null, null, false);

        db.Users.Add(owner);
        db.Contacts.AddRange(self, bank, shop);
        await db.SaveChangesAsync(ct);
        return (self, bank, shop);
    }

    private static async Task AssertBankConsistencyAsync(AppDbContext db, Guid accountId, decimal expectedAmount, CancellationToken ct)
    {
        var rawBankSum = await SumBankPostingsAsync(db, accountId, ct);
        var balance = await GetBalanceAsync(db, accountId, ct);
        var aggregates = await GetBankAggregatesAsync(db, accountId, ct);

        Assert.Equal(expectedAmount, rawBankSum);
        Assert.Equal(expectedAmount, balance);
        Assert.Equal(8, aggregates.Count);
        Assert.All(aggregates, aggregate => Assert.Equal(expectedAmount, aggregate.Amount));
    }

    private static DbContextOptions<AppDbContext> CreateOptions(string connectionString)
        => new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connectionString)
            .Options;

    private static string CreateDatabasePath(string testName)
        => Path.Combine(Path.GetTempPath(), $"posting-reversal-balance-{testName}-{Guid.NewGuid():N}.db");

    private static string CreateConnectionString(string dbPath)
        => $"Data Source={dbPath};Pooling=False";

    private static async Task InitializeDatabaseAsync(AppDbContext db, CancellationToken ct)
    {
        await db.Database.EnsureCreatedAsync(ct);
        await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", ct);
    }

    private static async Task<(Account Account, List<Posting> Postings)> SeedProductionEquivalentBankPostingsAsync(
        AppDbContext db,
        IReadOnlyCollection<decimal> amounts,
        DateTime bookingDate,
        CancellationToken ct)
    {
        var account = new Account(OwnerId, AccountType.Giro, "Balance Consistency Account", null, Guid.NewGuid());
        db.Accounts.Add(account);

        var aggregateService = new PostingAggregateService(db);
        var postings = new List<Posting>();
        foreach (var amount in amounts)
        {
            var posting = new Posting(
                sourceId: Guid.NewGuid(),
                kind: PostingKind.Bank,
                accountId: account.Id,
                contactId: null,
                savingsPlanId: null,
                securityId: null,
                bookingDate: bookingDate,
                amount: amount,
                subject: "Production equivalent seed",
                recipientName: "Seed recipient",
                description: null,
                securitySubType: null);
            posting.SetGroup(Guid.NewGuid());
            db.Postings.Add(posting);
            postings.Add(posting);

            account.AdjustBalance(amount);
            await aggregateService.UpsertForPostingAsync(posting, ct);
        }

        await db.SaveChangesAsync(ct);
        return (account, postings);
    }

    private static async Task<decimal> SumBankPostingsAsync(AppDbContext db, Guid accountId, CancellationToken ct)
        => await db.Postings
            .Where(p => p.Kind == PostingKind.Bank && p.AccountId == accountId)
            .SumAsync(p => p.Amount, ct);

    private static async Task<decimal> GetBalanceAsync(AppDbContext db, Guid accountId, CancellationToken ct)
        => await db.Accounts
            .Where(a => a.Id == accountId)
            .Select(a => a.CurrentBalance)
            .SingleAsync(ct);

    private static async Task<List<PostingAggregate>> GetBankAggregatesAsync(AppDbContext db, Guid accountId, CancellationToken ct)
        => await db.PostingAggregates
            .AsNoTracking()
            .Where(a => a.Kind == PostingKind.Bank && a.AccountId == accountId)
            .OrderBy(a => a.DateKind)
            .ThenBy(a => a.Period)
            .ToListAsync(ct);

    private static void DeleteDatabaseFiles(string dbPath)
    {
        foreach (var path in new[] { dbPath, $"{dbPath}-wal", $"{dbPath}-shm" })
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private sealed class StubStatementFileFactory : IStatementFileFactory
    {
        public IStatementFile? Load(string fileName, byte[] fileBytes) => null;
    }

    private sealed class ApplyThenFailPostingAggregateService : IPostingAggregateService
    {
        public IPostingAggregateService? Inner { get; set; }

        public bool UpsertCalled { get; private set; }

        public async Task UpsertForPostingAsync(Posting posting, CancellationToken ct)
        {
            UpsertCalled = true;
            if (Inner == null)
            {
                throw new InvalidOperationException("Test double is not initialized.");
            }

            await Inner.UpsertForPostingAsync(posting, ct);
            throw new InvalidOperationException("Controlled aggregate failure after applying the aggregate delta.");
        }

        public Task ApplyAmountDeltaAsync(Posting posting, decimal amountDelta, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            throw new NotSupportedException();
        }

        public Task RebuildForUserAsync(Guid userId, Action<int, int> progressCallback, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            throw new NotSupportedException();
        }
    }
}
