using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Accounts;
using FinanceManager.Infrastructure.Postings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FinanceManager.Tests.Infrastructure.Postings;

/// <summary>
/// Core-logic acceptance of <see cref="PostingReconciliationService"/> against controlled
/// in-memory data: reversal-pair resolution in all structural variants, the three reversal
/// modes including the contractual sum identities, preliminary disclosure, booking/valuta
/// assignment, the calendar intervals, empty periods, the user-timezone "today" cap and the
/// future-posting disclosure of the balance history.
/// </summary>
public sealed class PostingReconciliationServiceTests
{
    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow)
        {
            _utcNow = utcNow;
        }

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new AppDbContext(options);
    }

    private static PostingReconciliationService CreateService(AppDbContext db, DateTimeOffset? utcNow = null)
        => new(db, new TimeZoneResolver(NullLogger<TimeZoneResolver>.Instance), new FixedTimeProvider(utcNow ?? new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero)));

    private static async Task<(Account Account, Guid OwnerId)> SeedAccountAsync(AppDbContext db)
    {
        var user = new User("user-" + Guid.NewGuid().ToString("N")[..8], "hash");
        db.Users.Add(user);
        var account = new Account(user.Id, FinanceManager.Shared.Dtos.Accounts.AccountType.Giro, "Test", null, Guid.NewGuid());
        db.Accounts.Add(account);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return (account, user.Id);
    }

    private static async Task<(Account Account, Guid OwnerId)> SeedAccountWithTimeZoneAsync(AppDbContext db, string timeZoneId, string userName)
    {
        var user = new User(userName, "hash");
        user.SetTimeZoneId(timeZoneId);
        db.Users.Add(user);
        var account = new Account(user.Id, FinanceManager.Shared.Dtos.Accounts.AccountType.Giro, "Test", null, Guid.NewGuid());
        db.Accounts.Add(account);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return (account, user.Id);
    }

    private static Posting AddPosting(AppDbContext db, Guid accountId, DateTime bookingDate, decimal amount, DateTime? valutaDate = null, bool preliminary = false)
    {
        var posting = new Posting(Guid.NewGuid(), PostingKind.Bank, accountId, null, null, null, bookingDate, amount);
        if (valutaDate.HasValue)
        {
            posting.SetValutaDate(valutaDate.Value);
        }
        if (preliminary)
        {
            posting.SetIsPreliminary(true);
        }
        db.Postings.Add(posting);
        return posting;
    }

    private static void LinkPair(Posting original, Posting reversal, Guid userId)
    {
        original.SetReversedBy(reversal, userId);
        reversal.SetReversalFor(original);
    }

    /// <summary>
    /// A complete pair inside one month vanishes entirely in the default mode; both other modes
    /// keep the raw rows.
    /// </summary>
    [Fact]
    public async Task Aggregate_ShouldEliminateCompletePairInSamePeriod_WhenDefault()
    {
        await using var db = CreateContext();
        var (account, ownerId) = await SeedAccountAsync(db);
        var original = AddPosting(db, account.Id, new DateTime(2026, 1, 10), 250m);
        var reversal = AddPosting(db, account.Id, new DateTime(2026, 1, 12), -250m);
        LinkPair(original, reversal, ownerId);
        AddPosting(db, account.Id, new DateTime(2026, 1, 15), 100m);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateService(db);

        var excluded = await sut.GetAccountAggregationAsync(account.Id, new DateTime(2026, 1, 1), new DateTime(2026, 1, 31),
            PostingAggregationInterval.Month, PostingReversalMode.ExcludeReversalPairs, PostingDateKind.Booking, ownerId, TestContext.Current.CancellationToken);
        Assert.NotNull(excluded);
        Assert.Equal(1, excluded!.Periods[0].Count);
        Assert.Equal(100m, excluded.Periods[0].SumAmount);
        Assert.False(excluded.IncompleteReversalsDetected);

        foreach (var mode in new[] { PostingReversalMode.IncludeAll, PostingReversalMode.Netted })
        {
            var raw = await sut.GetAccountAggregationAsync(account.Id, new DateTime(2026, 1, 1), new DateTime(2026, 1, 31),
                PostingAggregationInterval.Month, mode, PostingDateKind.Booking, ownerId, TestContext.Current.CancellationToken);
            Assert.Equal(3, raw!.Periods[0].Count);
            Assert.Equal(100m, raw.Periods[0].SumAmount);
        }
    }

    /// <summary>
    /// A structurally complete pair whose amounts are not exactly negated is contradictory data:
    /// the canonical semantics still eliminate the pair in the default mode, but the contradiction
    /// raises the warning. In the raw modes both rows stay visible with the same warning.
    /// </summary>
    [Fact]
    public async Task Aggregate_ShouldWarnButStillEliminateAmountAnomalousPair_InEveryMode()
    {
        await using var db = CreateContext();
        var (account, ownerId) = await SeedAccountAsync(db);
        var original = AddPosting(db, account.Id, new DateTime(2026, 1, 10), 100m);
        var reversal = AddPosting(db, account.Id, new DateTime(2026, 1, 12), -90m);
        LinkPair(original, reversal, ownerId);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateService(db);

        foreach (var mode in new[] { PostingReversalMode.ExcludeReversalPairs, PostingReversalMode.IncludeAll, PostingReversalMode.Netted })
        {
            var result = await sut.GetAccountAggregationAsync(account.Id, new DateTime(2026, 1, 1), new DateTime(2026, 1, 31),
                PostingAggregationInterval.Month, mode, PostingDateKind.Booking, ownerId, TestContext.Current.CancellationToken);
            Assert.NotNull(result);
            Assert.True(result!.IncompleteReversalsDetected);
            if (mode == PostingReversalMode.ExcludeReversalPairs)
            {
                Assert.Equal(0, result.Periods[0].Count);
                Assert.Equal(0m, result.Periods[0].SumAmount);
            }
            else
            {
                Assert.Equal(2, result.Periods[0].Count);
                Assert.Equal(10m, result.Periods[0].SumAmount);
            }
        }
    }

    /// <summary>
    /// A complete pair whose halves fall into different months is eliminated on both sides —
    /// the resolution runs over all postings of the account, independent of the queried window.
    /// </summary>
    [Fact]
    public async Task Aggregate_ShouldEliminatePairAcrossPeriodsAndWindowBoundary()
    {
        await using var db = CreateContext();
        var (account, ownerId) = await SeedAccountAsync(db);
        var original = AddPosting(db, account.Id, new DateTime(2025, 12, 20), 500m);
        var reversal = AddPosting(db, account.Id, new DateTime(2026, 1, 5), -500m);
        LinkPair(original, reversal, ownerId);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateService(db);

        // window contains only the reversal half — the pair is still eliminated completely
        var result = await sut.GetAccountAggregationAsync(account.Id, new DateTime(2026, 1, 1), new DateTime(2026, 1, 31),
            PostingAggregationInterval.Month, PostingReversalMode.ExcludeReversalPairs, PostingDateKind.Booking, ownerId, TestContext.Current.CancellationToken);
        Assert.Equal(0, result!.Periods[0].Count);
        Assert.Equal(0m, result.Periods[0].SumAmount);
    }

    /// <summary>
    /// Structural variants of incomplete linkages — one-sided, dangling reference, three-posting
    /// chain — are never guessed: everything stays effective and the warning is raised.
    /// </summary>
    [Fact]
    public async Task Aggregate_ShouldWarnAndKeepEffective_ForEveryIncompleteVariant()
    {
        await using var db = CreateContext();
        var (account, ownerId) = await SeedAccountAsync(db);

        // one-sided: reversal knows the original, the original never confirms
        var oneSidedOriginal = AddPosting(db, account.Id, new DateTime(2026, 1, 3), 10m);
        var oneSidedReversal = AddPosting(db, account.Id, new DateTime(2026, 1, 4), -10m);
        oneSidedReversal.SetReversalFor(oneSidedOriginal);

        // chain of three: two complete-looking links sharing one posting
        var chainA = AddPosting(db, account.Id, new DateTime(2026, 1, 10), 20m);
        var chainB = AddPosting(db, account.Id, new DateTime(2026, 1, 11), -20m);
        var chainC = AddPosting(db, account.Id, new DateTime(2026, 1, 12), 20m);
        chainA.SetReversedBy(chainB, ownerId);
        chainB.SetReversalFor(chainA);
        chainB.SetReversedBy(chainC, ownerId);
        chainC.SetReversalFor(chainB);

        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateService(db);

        var result = await sut.GetAccountAggregationAsync(account.Id, new DateTime(2026, 1, 1), new DateTime(2026, 1, 31),
            PostingAggregationInterval.Month, PostingReversalMode.ExcludeReversalPairs, PostingDateKind.Booking, ownerId, TestContext.Current.CancellationToken);
        Assert.True(result!.IncompleteReversalsDetected);
        // nothing eliminated anywhere: 5 postings effective (one-sided pair net 0, chain gross 20)
        Assert.Equal(5, result.Periods[0].Count);
        Assert.Equal(20m, result.Periods[0].SumAmount);
    }

    /// <summary>
    /// Cent precision over mixed decimal amounts including the preliminary disclosure.
    /// </summary>
    [Fact]
    public async Task Aggregate_ShouldSumCentExact_AndDisclosePreliminary()
    {
        await using var db = CreateContext();
        var (account, ownerId) = await SeedAccountAsync(db);
        AddPosting(db, account.Id, new DateTime(2026, 1, 1), 0.01m);
        AddPosting(db, account.Id, new DateTime(2026, 1, 2), -0.02m);
        AddPosting(db, account.Id, new DateTime(2026, 1, 3), 1000.03m, preliminary: true);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateService(db);

        var result = await sut.GetAccountAggregationAsync(account.Id, new DateTime(2026, 1, 1), new DateTime(2026, 2, 28),
            PostingAggregationInterval.Month, PostingReversalMode.ExcludeReversalPairs, PostingDateKind.Booking, ownerId, TestContext.Current.CancellationToken);
        Assert.Equal(1000.02m, result!.Periods[0].SumAmount);
        Assert.Equal(3, result.Periods[0].Count);
        Assert.Equal(1, result.Periods[0].PreliminaryCount);
        Assert.Equal(1000.03m, result.Periods[0].PreliminarySum);
        // February empty but emitted
        Assert.Equal(0, result.Periods[1].Count);
        Assert.Equal(0m, result.Periods[1].SumAmount);
        Assert.Equal(new DateTime(2026, 2, 1), result.Periods[1].PeriodStart);
    }

    /// <summary>
    /// A replaced preliminary booking is a reversal pair of amount-neutral sides — the pair is
    /// eliminated in the default mode exactly like any other complete pair.
    /// </summary>
    [Fact]
    public async Task Aggregate_ShouldEliminateReplacedPreliminaryPair_WhenComplete()
    {
        await using var db = CreateContext();
        var (account, ownerId) = await SeedAccountAsync(db);
        var preliminary = AddPosting(db, account.Id, new DateTime(2026, 1, 5), 42m, preliminary: true);
        var replacementReversal = AddPosting(db, account.Id, new DateTime(2026, 1, 20), -42m);
        LinkPair(preliminary, replacementReversal, ownerId);
        AddPosting(db, account.Id, new DateTime(2026, 1, 20), 42m); // the final booked posting
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateService(db);

        var result = await sut.GetAccountAggregationAsync(account.Id, new DateTime(2026, 1, 1), new DateTime(2026, 1, 31),
            PostingAggregationInterval.Month, PostingReversalMode.ExcludeReversalPairs, PostingDateKind.Booking, ownerId, TestContext.Current.CancellationToken);
        Assert.Equal(1, result!.Periods[0].Count);
        Assert.Equal(42m, result.Periods[0].SumAmount);
        // the eliminated preliminary half no longer counts into the preliminary disclosure
        Assert.Equal(0, result.Periods[0].PreliminaryCount);
    }

    /// <summary>
    /// Day and year intervals emit their calendar periods including the empty ones.
    /// </summary>
    [Fact]
    public async Task Aggregate_ShouldEmitDayAndYearIntervals()
    {
        await using var db = CreateContext();
        var (account, ownerId) = await SeedAccountAsync(db);
        AddPosting(db, account.Id, new DateTime(2025, 6, 15), 10m);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateService(db);

        var days = await sut.GetAccountAggregationAsync(account.Id, new DateTime(2025, 6, 14), new DateTime(2025, 6, 16),
            PostingAggregationInterval.Day, PostingReversalMode.ExcludeReversalPairs, PostingDateKind.Booking, ownerId, TestContext.Current.CancellationToken);
        Assert.Equal(3, days!.Periods.Count);
        Assert.Equal(0, days.Periods[0].Count);
        Assert.Equal(1, days.Periods[1].Count);
        Assert.Equal(0, days.Periods[2].Count);

        var years = await sut.GetAccountAggregationAsync(account.Id, new DateTime(2024, 1, 1), new DateTime(2026, 12, 31),
            PostingAggregationInterval.Year, PostingReversalMode.ExcludeReversalPairs, PostingDateKind.Booking, ownerId, TestContext.Current.CancellationToken);
        Assert.Equal(3, years!.Periods.Count);
        Assert.Equal(0, years.Periods[0].Count);
        Assert.Equal(1, years.Periods[1].Count);
        Assert.Equal(0, years.Periods[2].Count);
    }

    /// <summary>
    /// Valuta assignment diverges from booking assignment for the same posting.
    /// </summary>
    [Fact]
    public async Task Aggregate_ShouldAssignByValuta_WhenDateKindValuta()
    {
        await using var db = CreateContext();
        var (account, ownerId) = await SeedAccountAsync(db);
        AddPosting(db, account.Id, new DateTime(2026, 1, 31), 77m, valutaDate: new DateTime(2026, 2, 1));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateService(db);

        var valuta = await sut.GetAccountAggregationAsync(account.Id, new DateTime(2026, 1, 1), new DateTime(2026, 2, 28),
            PostingAggregationInterval.Month, PostingReversalMode.ExcludeReversalPairs, PostingDateKind.Valuta, ownerId, TestContext.Current.CancellationToken);
        Assert.Equal(0, valuta!.Periods[0].Count);
        Assert.Equal(77m, valuta.Periods[1].SumAmount);
    }

    /// <summary>
    /// A backup-restored or otherwise historical posting whose valuta date is the system-wide
    /// unset sentinel (<see cref="DateTime.MinValue"/>) follows the established reporting
    /// fallback and appears on its booking date in the valuta view.
    /// </summary>
    [Fact]
    public async Task Aggregate_ShouldUseBookingDate_WhenValutaIsMinValue()
    {
        await using var db = CreateContext();
        var (account, ownerId) = await SeedAccountAsync(db);
        AddPosting(db, account.Id, new DateTime(2026, 1, 10), 123m, valutaDate: DateTime.MinValue);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateService(db);

        var result = await sut.GetAccountAggregationAsync(account.Id, new DateTime(2026, 1, 1), new DateTime(2026, 1, 31),
            PostingAggregationInterval.Month, PostingReversalMode.ExcludeReversalPairs, PostingDateKind.Valuta, ownerId, TestContext.Current.CancellationToken);

        Assert.Equal(1, result!.Periods[0].Count);
        Assert.Equal(123m, result.Periods[0].SumAmount);
    }

    /// <summary>
    /// The same sentinel fallback keeps the balance history internally reconcilable: the posting
    /// is a movement on its booking date and the end balance of that day is exactly explained by
    /// this movement — no phantom balance contribution outside every real period.
    /// </summary>
    [Fact]
    public async Task BalanceHistory_ShouldUseBookingDate_WhenValutaIsMinValue()
    {
        await using var db = CreateContext();
        var (account, ownerId) = await SeedAccountAsync(db);
        AddPosting(db, account.Id, new DateTime(2026, 1, 10), 123m, valutaDate: DateTime.MinValue);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateService(db, new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));

        var result = await sut.GetAccountBalanceHistoryAsync(account.Id, new DateTime(2026, 1, 1), new DateTime(2026, 1, 31),
            PostingAggregationInterval.Month, PostingReversalMode.ExcludeReversalPairs, PostingDateKind.Valuta, ownerId, TestContext.Current.CancellationToken);

        Assert.Equal(1, result!.Periods[0].Count);
        Assert.Equal(123m, result.Periods[0].SumAmount);
        Assert.Equal(123m, result.Periods[0].EndBalance);
        Assert.False(result.FuturePostingsExcluded);
    }

    /// <summary>
    /// Ownership: a foreign or unknown account yields null (the handler maps it to the
    /// leak-free empty response).
    /// </summary>
    [Fact]
    public async Task Aggregate_ShouldReturnNull_WhenNotOwned()
    {
        await using var db = CreateContext();
        var (account, ownerId) = await SeedAccountAsync(db);
        var sut = CreateService(db);

        var foreign = await sut.GetAccountAggregationAsync(account.Id, new DateTime(2026, 1, 1), new DateTime(2026, 1, 31),
            PostingAggregationInterval.Month, PostingReversalMode.ExcludeReversalPairs, PostingDateKind.Booking, Guid.NewGuid(), TestContext.Current.CancellationToken);
        Assert.Null(foreign);

        var unknown = await sut.GetAccountAggregationAsync(Guid.NewGuid(), new DateTime(2026, 1, 1), new DateTime(2026, 1, 31),
            PostingAggregationInterval.Month, PostingReversalMode.ExcludeReversalPairs, PostingDateKind.Booking, ownerId, TestContext.Current.CancellationToken);
        Assert.Null(unknown);
    }

    /// <summary>
    /// Balance history: cent-exact accumulation, carry-over of empty periods and the future
    /// cap — a posting dated after "today" enters neither balances nor movements and is exposed
    /// separately.
    /// </summary>
    [Fact]
    public async Task BalanceHistory_ShouldCapAtToday_AndExposeFuturePostings()
    {
        await using var db = CreateContext();
        var (account, ownerId) = await SeedAccountAsync(db);
        // "today" of the fixed clock is 2026-06-15 UTC
        AddPosting(db, account.Id, new DateTime(2026, 6, 10), 100m);
        AddPosting(db, account.Id, new DateTime(2026, 6, 20), 50m); // after today
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateService(db, new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));

        var result = await sut.GetAccountBalanceHistoryAsync(account.Id, new DateTime(2026, 5, 1), new DateTime(2026, 7, 31),
            PostingAggregationInterval.Month, PostingReversalMode.ExcludeReversalPairs, PostingDateKind.Booking, ownerId, TestContext.Current.CancellationToken);
        Assert.NotNull(result);
        Assert.Equal(new DateTime(2026, 6, 15), result!.AsOfDate);
        Assert.True(result.FuturePostingsExcluded);
        Assert.Equal(1, result.FuturePostingsCount);
        Assert.Equal(50m, result.FuturePostingsSum);

        // May: empty, balance 0 — June: movement capped at today (only the 100), end balance 100
        // July fully after today: no movement, unchanged balance
        Assert.Equal(0m, result.Periods[0].EndBalance);
        Assert.Equal(100m, result.Periods[1].EndBalance);
        Assert.Equal(1, result.Periods[1].Count);
        Assert.Equal(100m, result.Periods[2].EndBalance);
        Assert.Equal(0, result.Periods[2].Count);
    }

    /// <summary>
    /// A reversal dated after "today" must not eliminate its already effective original from the
    /// current balance history. The original remains visible in movement and balance; the future
    /// reversal is disclosed through the future fields. This holds independently of the reversal mode.
    /// </summary>
    [Fact]
    public async Task BalanceHistory_ShouldNotLetFutureReversalEliminatePastOriginal()
    {
        await using var db = CreateContext();
        var (account, ownerId) = await SeedAccountAsync(db);
        var original = AddPosting(db, account.Id, new DateTime(2026, 6, 10), 100m);
        var reversal = AddPosting(db, account.Id, new DateTime(2026, 6, 20), -100m);
        LinkPair(original, reversal, ownerId);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateService(db, new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));

        foreach (var mode in new[] { PostingReversalMode.ExcludeReversalPairs, PostingReversalMode.IncludeAll, PostingReversalMode.Netted })
        {
            var result = await sut.GetAccountBalanceHistoryAsync(account.Id, new DateTime(2026, 5, 1), new DateTime(2026, 7, 31),
                PostingAggregationInterval.Month, mode, PostingDateKind.Booking, ownerId, TestContext.Current.CancellationToken);
            Assert.NotNull(result);
            Assert.False(result!.IncompleteReversalsDetected);
            Assert.Equal(100m, result.Periods[1].EndBalance);
            Assert.Equal(1, result.Periods[1].Count);
            Assert.Equal(100m, result.Periods[1].SumAmount);
            Assert.Equal(100m, result.Periods[2].EndBalance);
            Assert.True(result.FuturePostingsExcluded);
            Assert.Equal(1, result.FuturePostingsCount);
            Assert.Equal(-100m, result.FuturePostingsSum);
        }
    }

    /// <summary>
    /// The today horizon is not a queried-window boundary: when both halves of a pair are already
    /// effective, the pair is still eliminated even if one half lies outside the queried window.
    /// </summary>
    [Fact]
    public async Task BalanceHistory_ShouldEliminatePastPairAcrossWindowBoundary_WhenBothSidesEffective()
    {
        await using var db = CreateContext();
        var (account, ownerId) = await SeedAccountAsync(db);
        var original = AddPosting(db, account.Id, new DateTime(2026, 5, 31), 100m);
        var reversal = AddPosting(db, account.Id, new DateTime(2026, 6, 1), -100m);
        LinkPair(original, reversal, ownerId);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateService(db, new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));

        var result = await sut.GetAccountBalanceHistoryAsync(account.Id, new DateTime(2026, 6, 1), new DateTime(2026, 6, 30),
            PostingAggregationInterval.Month, PostingReversalMode.ExcludeReversalPairs, PostingDateKind.Booking, ownerId, TestContext.Current.CancellationToken);
        Assert.NotNull(result);
        Assert.False(result!.IncompleteReversalsDetected);
        Assert.Equal(0, result.Periods[0].Count);
        Assert.Equal(0m, result.Periods[0].SumAmount);
        Assert.Equal(0m, result.Periods[0].EndBalance);
        Assert.False(result.FuturePostingsExcluded);
    }

    /// <summary>
    /// The horizon rule only protects pairs that straddle it. A complete pair lying completely in
    /// the future still follows the selected mode: the default treats both sides as not effective
    /// in the future disclosure, while the raw modes disclose both future rows.
    /// </summary>
    [Fact]
    public async Task BalanceHistory_ShouldApplyPairSemanticsWithinFutureSide()
    {
        await using var db = CreateContext();
        var (account, ownerId) = await SeedAccountAsync(db);
        var original = AddPosting(db, account.Id, new DateTime(2026, 6, 20), 100m);
        var reversal = AddPosting(db, account.Id, new DateTime(2026, 6, 21), -100m);
        LinkPair(original, reversal, ownerId);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateService(db, new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));

        var excluded = await sut.GetAccountBalanceHistoryAsync(account.Id, new DateTime(2026, 6, 1), new DateTime(2026, 6, 30),
            PostingAggregationInterval.Month, PostingReversalMode.ExcludeReversalPairs, PostingDateKind.Booking, ownerId, TestContext.Current.CancellationToken);
        Assert.False(excluded!.FuturePostingsExcluded);
        Assert.Equal(0, excluded.FuturePostingsCount);
        Assert.Equal(0m, excluded.FuturePostingsSum);

        foreach (var mode in new[] { PostingReversalMode.IncludeAll, PostingReversalMode.Netted })
        {
            var raw = await sut.GetAccountBalanceHistoryAsync(account.Id, new DateTime(2026, 6, 1), new DateTime(2026, 6, 30),
                PostingAggregationInterval.Month, mode, PostingDateKind.Booking, ownerId, TestContext.Current.CancellationToken);
            Assert.True(raw!.FuturePostingsExcluded);
            Assert.Equal(2, raw.FuturePostingsCount);
            Assert.Equal(0m, raw.FuturePostingsSum);
        }
    }

    /// <summary>
    /// Positive-offset boundary: Europe/Berlin is already at June 15 when UTC is still late
    /// June 14. The posting dated June 15 is therefore inside the today cap and enters the balance.
    /// </summary>
    [Fact]
    public async Task BalanceHistory_ShouldUsePositiveOffsetZoneBoundary_ForTodayCap()
    {
        await using var db = CreateContext();
        var (account, ownerId) = await SeedAccountWithTimeZoneAsync(db, "Europe/Berlin", "tz-user-positive");
        AddPosting(db, account.Id, new DateTime(2026, 6, 15), 100m);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var sut = CreateService(db, new DateTimeOffset(2026, 6, 14, 22, 30, 0, TimeSpan.Zero));
        var result = await sut.GetAccountBalanceHistoryAsync(account.Id, new DateTime(2026, 6, 1), new DateTime(2026, 6, 30),
            PostingAggregationInterval.Month, PostingReversalMode.ExcludeReversalPairs, PostingDateKind.Booking, ownerId, TestContext.Current.CancellationToken);
        Assert.Equal(new DateTime(2026, 6, 15), result!.AsOfDate);
        Assert.Equal(100m, result.Periods[0].EndBalance);
        Assert.Equal(1, result.Periods[0].Count);
        Assert.False(result.FuturePostingsExcluded);
        Assert.Equal(0, result.FuturePostingsCount);
    }

    /// <summary>
    /// Negative-offset boundary: America/New_York is still at June 14 when UTC has already
    /// entered June 15. The posting dated June 15 therefore remains future and is only disclosed
    /// through the future fields until the zone itself reaches that calendar day.
    /// </summary>
    [Fact]
    public async Task BalanceHistory_ShouldUseNegativeOffsetZoneBoundary_ForTodayCap()
    {
        await using var db = CreateContext();
        var (account, ownerId) = await SeedAccountWithTimeZoneAsync(db, "America/New_York", "tz-user-negative");
        AddPosting(db, account.Id, new DateTime(2026, 6, 15), 100m);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var sut = CreateService(db, new DateTimeOffset(2026, 6, 15, 1, 30, 0, TimeSpan.Zero));
        var result = await sut.GetAccountBalanceHistoryAsync(account.Id, new DateTime(2026, 6, 1), new DateTime(2026, 6, 30),
            PostingAggregationInterval.Month, PostingReversalMode.ExcludeReversalPairs, PostingDateKind.Booking, ownerId, TestContext.Current.CancellationToken);
        Assert.Equal(new DateTime(2026, 6, 14), result!.AsOfDate);
        Assert.Equal(0m, result.Periods[0].EndBalance);
        Assert.Equal(0, result.Periods[0].Count);
        Assert.True(result.FuturePostingsExcluded);
        Assert.Equal(1, result.FuturePostingsCount);
        Assert.Equal(100m, result.FuturePostingsSum);
    }

    /// <summary>
    /// Sum identity of the contract: for complete pairs the amount sums of
    /// <c>excludeReversalPairs</c> and <c>netted</c> are identical — the difference is purely
    /// the count of contributing postings.
    /// </summary>
    [Fact]
    public async Task Aggregate_ShouldHoldSumIdentity_BetweenExcludeAndNetted()
    {
        await using var db = CreateContext();
        var (account, ownerId) = await SeedAccountAsync(db);
        var original = AddPosting(db, account.Id, new DateTime(2026, 1, 10), 250.55m);
        var reversal = AddPosting(db, account.Id, new DateTime(2026, 2, 3), -250.55m);
        LinkPair(original, reversal, ownerId);
        AddPosting(db, account.Id, new DateTime(2026, 1, 20), 10.01m);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateService(db);

        decimal sumExcluded = 0m;
        decimal sumNetted = 0m;
        foreach (var mode in new[] { PostingReversalMode.ExcludeReversalPairs, PostingReversalMode.Netted })
        {
            var result = await sut.GetAccountAggregationAsync(account.Id, new DateTime(2026, 1, 1), new DateTime(2026, 2, 28),
                PostingAggregationInterval.Month, mode, PostingDateKind.Booking, ownerId, TestContext.Current.CancellationToken);
            var total = result!.Periods.Sum(p => p.SumAmount);
            if (mode == PostingReversalMode.ExcludeReversalPairs)
            {
                sumExcluded = total;
            }
            else
            {
                sumNetted = total;
            }
        }
        Assert.Equal(sumExcluded, sumNetted);
        Assert.Equal(10.01m, sumExcluded);
    }
}
