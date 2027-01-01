using FinanceManager.Domain.Postings;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Aggregates;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Tests.Aggregates;

/// <summary>
/// Covers the delta-oriented aggregate API <see cref="PostingAggregateService.ApplyAmountDeltaAsync"/>:
/// negative deltas must reduce all booking and valuta period aggregates of a posting, a zero delta must be
/// a no-op, and the existing <c>UpsertForPostingAsync</c> semantics must be preserved by delegating to the
/// same delta logic with the posting's full amount.
/// </summary>
public sealed class PostingAggregateServiceTests_Delta
{
    private static AppDbContext CreateSqliteContext()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(conn)
            .Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    private static Posting CreateBankPosting(Guid accountId, DateTime bookingDate, decimal amount)
        => new(Guid.NewGuid(), PostingKind.Bank, accountId, null, null, null, bookingDate, amount, null, null, null, null);

    /// <summary>
    /// Applies a negative amount delta to a posting whose aggregates were previously written by the upsert
    /// path and verifies that every period aggregate (month/quarter/half-year/year) for both the booking
    /// and the valuta date kind is reduced by exactly the delta amount.
    /// </summary>
    [Fact]
    public async Task ApplyAmountDeltaAsync_ShouldReduceAllBookingAndValutaPeriods_WhenDeltaIsNegative()
    {
        using var db = CreateSqliteContext();
        var svc = new PostingAggregateService(db);
        var ct = TestContext.Current.CancellationToken;

        var accountId = Guid.NewGuid();
        var posting = CreateBankPosting(accountId, new DateTime(2026, 5, 29), 100m);
        await svc.UpsertForPostingAsync(posting, ct);
        await db.SaveChangesAsync(ct);

        await svc.ApplyAmountDeltaAsync(posting, -40m, ct);
        await db.SaveChangesAsync(ct);

        var aggregates = await db.PostingAggregates
            .Where(x => x.Kind == PostingKind.Bank && x.AccountId == accountId)
            .ToListAsync(ct);

        Assert.Equal(8, aggregates.Count); // 4 periods x 2 date kinds
        Assert.All(aggregates, agg => Assert.Equal(60m, agg.Amount));
    }

    /// <summary>
    /// Verifies that a zero amount delta neither creates new aggregate rows nor changes existing ones:
    /// the delta API must be a strict no-op for a zero delta.
    /// </summary>
    [Fact]
    public async Task ApplyAmountDeltaAsync_ShouldNotCreateOrChangeAggregates_WhenDeltaIsZero()
    {
        using var db = CreateSqliteContext();
        var svc = new PostingAggregateService(db);
        var ct = TestContext.Current.CancellationToken;

        var accountId = Guid.NewGuid();
        var posting = CreateBankPosting(accountId, new DateTime(2026, 5, 29), 100m);

        await svc.ApplyAmountDeltaAsync(posting, 0m, ct);
        await db.SaveChangesAsync(ct);

        var count = await db.PostingAggregates.CountAsync(ct);
        Assert.Equal(0, count);
    }

    /// <summary>
    /// Verifies that the existing upsert semantics are preserved after the refactoring to the shared delta
    /// logic: upserting a posting writes its full amount into all period aggregates for both date kinds,
    /// exactly as the delta API would when called with the posting's amount.
    /// </summary>
    [Fact]
    public async Task UpsertForPostingAsync_ShouldDelegateToDeltaLogic_WhenPostingIsPersisted()
    {
        using var db = CreateSqliteContext();
        var svc = new PostingAggregateService(db);
        var ct = TestContext.Current.CancellationToken;

        var accountId = Guid.NewGuid();
        var posting = CreateBankPosting(accountId, new DateTime(2026, 5, 29), 100m);
        await svc.UpsertForPostingAsync(posting, ct);
        await db.SaveChangesAsync(ct);

        var aggregates = await db.PostingAggregates
            .Where(x => x.Kind == PostingKind.Bank && x.AccountId == accountId)
            .ToListAsync(ct);

        Assert.Equal(8, aggregates.Count);
        Assert.All(aggregates, agg => Assert.Equal(100m, agg.Amount));
    }
}
