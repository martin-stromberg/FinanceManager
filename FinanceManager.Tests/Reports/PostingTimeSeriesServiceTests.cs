using FinanceManager.Domain.Accounts; // Account
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Savings; // SavingsPlan
using FinanceManager.Domain.Securities; // Security
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Reports;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Tests.Reports;

/// <summary>
/// Covers <see cref="PostingTimeSeriesService.GetAsync"/>, which reads a chronological series of precomputed
/// <see cref="PostingAggregate"/> rows for one entity (account/contact/savings plan/security): ownership
/// enforcement, chronological ordering, the <c>take</c> limit, and correct filtering to only the requested
/// posting kind and entity id (excluding aggregates for other entities of the same kind).
/// </summary>
public sealed class PostingTimeSeriesServiceTests
{
    private static AppDbContext CreateDb()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    /// <summary>
    /// Requesting the time series for an account owned by a different user must return null rather than the
    /// other user's data - the ownership check is enforced at the entity level, not just at the query's caller.
    /// </summary>
    [Fact]
    public async Task GetAsync_ReturnsNull_WhenNotOwned()
    {
        using var db = CreateDb();
        var userA = new FinanceManager.Domain.Users.User("u1", "pw", false);
        var userB = new FinanceManager.Domain.Users.User("u2", "pw", false);
        db.Users.AddRange(userA, userB);
        var acc = new Account(userB.Id, AccountType.Giro, "Fremd", null, Guid.NewGuid());
        db.Accounts.Add(acc);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var svc = new PostingTimeSeriesService(db);
        var res = await svc.GetAsync(userA.Id, PostingKind.Bank, acc.Id, AggregatePeriod.Month, 12, null, CancellationToken.None);
        Assert.Null(res);
    }

    /// <summary>
    /// Aggregates are persisted in insertion order (February added before January here); the service must still
    /// return the resulting series in chronological ascending order by period start, so callers never need to
    /// re-sort it themselves.
    /// </summary>
    [Fact]
    public async Task GetAsync_ReturnsOrderedAscending()
    {
        using var db = CreateDb();
        var user = new FinanceManager.Domain.Users.User("u1", "pw", false);
        db.Users.Add(user);
        var bankContact = new FinanceManager.Domain.Contacts.Contact(user.Id, "Bank", ContactType.Bank, null, null);
        db.Contacts.Add(bankContact);
        var acc = new Account(user.Id, AccountType.Giro, "Konto", null, bankContact.Id);
        db.Accounts.Add(acc);
        var a2 = new PostingAggregate(PostingKind.Bank, acc.Id, null, null, null, new DateTime(2024, 2, 1), AggregatePeriod.Month);
        a2.Add(50m);
        var a1 = new PostingAggregate(PostingKind.Bank, acc.Id, null, null, null, new DateTime(2024, 1, 1), AggregatePeriod.Month);
        a1.Add(20m);
        db.PostingAggregates.AddRange(a2, a1);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var svc = new PostingTimeSeriesService(db);
        var res = await svc.GetAsync(user.Id, PostingKind.Bank, acc.Id, AggregatePeriod.Month, 10, null, CancellationToken.None);
        Assert.NotNull(res);
        var starts = res!.Select(r => r.PeriodStart).ToArray();
        Assert.Equal(new[] { new DateTime(2024, 1, 1), new DateTime(2024, 2, 1) }, starts);
    }

    /// <summary>
    /// With 40 months of aggregates available but a <c>take</c> of 12, the service must return exactly 12
    /// entries rather than the full history - the time series is meant for recent-trend charts, not a full dump.
    /// </summary>
    [Fact]
    public async Task GetAsync_RespectsTake_Defaults()
    {
        using var db = CreateDb();
        var user = new FinanceManager.Domain.Users.User("u1", "pw", false);
        db.Users.Add(user);
        var bankContact = new FinanceManager.Domain.Contacts.Contact(user.Id, "Bank", ContactType.Bank, null, null);
        db.Contacts.Add(bankContact);
        var acc = new Account(user.Id, AccountType.Giro, "Konto", null, bankContact.Id);
        db.Accounts.Add(acc);
        for (int m = 0; m < 40; m++)
        {
            var dt = new DateTime(2021, 1, 1).AddMonths(m);
            var agg = new PostingAggregate(PostingKind.Bank, acc.Id, null, null, null, new DateTime(dt.Year, dt.Month, 1), AggregatePeriod.Month);
            agg.Add(m + 1);
            db.PostingAggregates.Add(agg);
        }
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var svc = new PostingTimeSeriesService(db);
        var res = await svc.GetAsync(user.Id, PostingKind.Bank, acc.Id, AggregatePeriod.Month, 12, null, CancellationToken.None);
        Assert.NotNull(res);
        Assert.Equal(12, res!.Count);
    }

    /// <summary>
    /// For every supported posting kind (Bank, Contact, SavingsPlan, Security), the series for one specific
    /// entity must include only that entity's own aggregate rows and exclude "noise" aggregates that share the
    /// same kind and period but belong to a different entity - verifying the query filters by kind AND entity id
    /// together, not by kind alone.
    /// </summary>
    [Fact]
    public async Task GetAsync_ShouldReturnOnlyAggregatesOfRequestedKindAndEntity()
    {
        using var db = CreateDb();
        var user = new FinanceManager.Domain.Users.User("owner", "pw", false);
        db.Users.Add(user);
        // Contacts
        var bankContact = new FinanceManager.Domain.Contacts.Contact(user.Id, "Bank", ContactType.Bank, null, null);
        var personA = new FinanceManager.Domain.Contacts.Contact(user.Id, "Alice", ContactType.Person, null, null);
        var personB = new FinanceManager.Domain.Contacts.Contact(user.Id, "Bob", ContactType.Person, null, null);
        db.Contacts.AddRange(bankContact, personA, personB);
        // Account + second account
        var acc1 = new Account(user.Id, AccountType.Giro, "Account1", null, bankContact.Id);
        var acc2 = new Account(user.Id, AccountType.Giro, "Account2", null, bankContact.Id);
        db.Accounts.AddRange(acc1, acc2);
        // Savings plans
        var plan1 = new SavingsPlan(user.Id, "PlanA", SavingsPlanType.OneTime, 1000m, DateTime.Today.AddMonths(6), null);
        var plan2 = new SavingsPlan(user.Id, "PlanB", SavingsPlanType.OneTime, 500m, DateTime.Today.AddMonths(3), null);
        db.SavingsPlans.AddRange(plan1, plan2);
        // Securities
        var sec1 = new Security(user.Id, "SecA", "IDA", null, null, "EUR", null);
        var sec2 = new Security(user.Id, "SecB", "IDB", null, null, "EUR", null);
        db.Securities.AddRange(sec1, sec2);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Helper to create two months + one noise aggregate for each kind/entity
        void AddAgg(PostingKind kind, Guid? accountId, Guid? contactId, Guid? savingsPlanId, Guid? securityId, decimal baseAmount)
        {
            var aJan = new PostingAggregate(kind, accountId, contactId, savingsPlanId, securityId, new DateTime(2024, 1, 1), AggregatePeriod.Month); aJan.Add(baseAmount);
            var aFeb = new PostingAggregate(kind, accountId, contactId, savingsPlanId, securityId, new DateTime(2024, 2, 1), AggregatePeriod.Month); aFeb.Add(baseAmount + 10);
            // noise (different entity id)
            Guid? nAcc = accountId.HasValue ? (accountId == acc1.Id ? acc2.Id : acc1.Id) : null;
            Guid? nContact = contactId.HasValue ? (contactId == personA.Id ? personB.Id : personA.Id) : null;
            Guid? nPlan = savingsPlanId.HasValue ? (savingsPlanId == plan1.Id ? plan2.Id : plan1.Id) : null;
            Guid? nSec = securityId.HasValue ? (securityId == sec1.Id ? sec2.Id : sec1.Id) : null;
            var noise = new PostingAggregate(kind, nAcc, nContact, nPlan, nSec, new DateTime(2024, 1, 1), AggregatePeriod.Month); noise.Add(999m);
            db.PostingAggregates.AddRange(aJan, aFeb, noise);
        }

        AddAgg(PostingKind.Bank, acc1.Id, null, null, null, 100m);
        AddAgg(PostingKind.Contact, null, personA.Id, null, null, 200m);
        AddAgg(PostingKind.SavingsPlan, null, null, plan1.Id, null, 300m);
        AddAgg(PostingKind.Security, null, null, null, sec1.Id, 400m);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var svc = new PostingTimeSeriesService(db);
        var bankSeries = await svc.GetAsync(user.Id, PostingKind.Bank, acc1.Id, AggregatePeriod.Month, 10, null, CancellationToken.None);
        var contactSeries = await svc.GetAsync(user.Id, PostingKind.Contact, personA.Id, AggregatePeriod.Month, 10, null, CancellationToken.None);
        var planSeries = await svc.GetAsync(user.Id, PostingKind.SavingsPlan, plan1.Id, AggregatePeriod.Month, 10, null, CancellationToken.None);
        var securitySeries = await svc.GetAsync(user.Id, PostingKind.Security, sec1.Id, AggregatePeriod.Month, 10, null, CancellationToken.None);

        Assert.NotNull(bankSeries);
        Assert.Equal(2, bankSeries!.Count);
        Assert.All(bankSeries, p => Assert.True(p.Amount < 999m));

        Assert.NotNull(contactSeries);
        Assert.Equal(2, contactSeries!.Count);
        Assert.All(contactSeries, p => Assert.True(p.Amount < 999m));

        Assert.NotNull(planSeries);
        Assert.Equal(2, planSeries!.Count);
        Assert.All(planSeries, p => Assert.True(p.Amount < 999m));

        Assert.NotNull(securitySeries);
        Assert.Equal(2, securitySeries!.Count);
        Assert.All(securitySeries, p => Assert.True(p.Amount < 999m));

        Assert.Equal(100m + 110m, bankSeries.Select(p => p.Amount).Sum());
        Assert.Equal(200m + 210m, contactSeries.Select(p => p.Amount).Sum());
        Assert.Equal(300m + 310m, planSeries.Select(p => p.Amount).Sum());
        Assert.Equal(400m + 410m, securitySeries.Select(p => p.Amount).Sum());
    }

    /// <summary>
    /// <see cref="PostingTimeSeriesService.GetMonthlySplitAsync"/> must group postings by UTC booking-date
    /// month, split the sums by amount sign (Income ≥ 0, Expense ≤ 0), return points ascending, and supply
    /// current/previous calendar month plus year-to-date sums in the same response.
    /// </summary>
    [Fact]
    public async Task GetMonthlySplitAsync_ShouldSplitBySign_AndComputeMonthAndYtd()
    {
        using var db = CreateDb();
        var user = new FinanceManager.Domain.Users.User("u1", "pw", false);
        db.Users.Add(user);
        var bankContact = new FinanceManager.Domain.Contacts.Contact(user.Id, "Bank", ContactType.Bank, null, null);
        db.Contacts.Add(bankContact);
        var acc = new Account(user.Id, AccountType.Giro, "Konto", null, bankContact.Id);
        var other = new Account(user.Id, AccountType.Giro, "Andere", null, bankContact.Id);
        db.Accounts.AddRange(acc, other);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var prevMonthStart = monthStart.AddMonths(-1);
        var olderStart = monthStart.AddMonths(-3);

        var seeded = new List<(DateTime Date, decimal Amount)>();
        void AddPosting(Guid accountId, DateTime date, decimal amount)
        {
            db.Postings.Add(new Posting(Guid.NewGuid(), PostingKind.Bank, accountId, null, null, null, date, amount));
            seeded.Add((date, amount));
        }

        // Current-month seeds use 'now' itself: monthStart.AddDays(n) would be future-dated on
        // the first days of a month, and future postings are excluded from the summaries.
        AddPosting(acc.Id, now, 100m);
        AddPosting(acc.Id, now, 20m);
        AddPosting(acc.Id, now, -30m);
        AddPosting(acc.Id, prevMonthStart.AddDays(1), 50m);
        AddPosting(acc.Id, prevMonthStart.AddDays(2), -80m);
        AddPosting(acc.Id, olderStart.AddDays(1), 10m);
        AddPosting(acc.Id, olderStart.AddDays(2), -5m);
        // noise: other account of same owner + non-bank posting on the same account id space
        db.Postings.Add(new Posting(Guid.NewGuid(), PostingKind.Bank, other.Id, null, null, null, monthStart.AddDays(1), 999m));
        db.Postings.Add(new Posting(Guid.NewGuid(), PostingKind.Contact, null, bankContact.Id, null, null, monthStart.AddDays(1), 777m));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var svc = new PostingTimeSeriesService(db);
        var res = await svc.GetMonthlySplitAsync(user.Id, PostingKind.Bank, acc.Id, 36, null, TestContext.Current.CancellationToken);

        Assert.NotNull(res);
        // Points: chronological, sign-split per month
        Assert.Equal(new[] { olderStart, prevMonthStart, monthStart }, res!.Points.Select(p => p.PeriodStart).ToArray());
        var older = res.Points[0];
        Assert.Equal(10m, older.Income);
        Assert.Equal(-5m, older.Expense);
        var prev = res.Points[1];
        Assert.Equal(50m, prev.Income);
        Assert.Equal(-80m, prev.Expense);
        var cur = res.Points[2];
        Assert.Equal(120m, cur.Income);
        Assert.Equal(-30m, cur.Expense);

        // Month summaries
        Assert.Equal(120m, res.CurrentMonthIncome);
        Assert.Equal(-30m, res.CurrentMonthExpense);
        Assert.Equal(50m, res.PreviousMonthIncome);
        Assert.Equal(-80m, res.PreviousMonthExpense);

        // YTD: only postings of the current calendar year
        var yearStart = new DateTime(now.Year, 1, 1);
        var ytdIncome = seeded.Where(s => s.Date >= yearStart && s.Amount > 0).Sum(s => s.Amount);
        var ytdExpense = seeded.Where(s => s.Date >= yearStart && s.Amount < 0).Sum(s => s.Amount);
        Assert.Equal(ytdIncome, res.YearToDateIncome);
        Assert.Equal(ytdExpense, res.YearToDateExpense);
        Assert.Equal(now.Year, res.Year);
    }

    /// <summary>
    /// Without any postings in the previous calendar month, <c>PreviousMonth*</c> must be
    /// <c>null</c> — the null semantics drive the defined "no comparison data" state of the UI.
    /// </summary>
    [Fact]
    public async Task GetMonthlySplitAsync_ShouldReturnNullPreviousMonth_WhenNoData()
    {
        using var db = CreateDb();
        var user = new FinanceManager.Domain.Users.User("u1", "pw", false);
        db.Users.Add(user);
        var bankContact = new FinanceManager.Domain.Contacts.Contact(user.Id, "Bank", ContactType.Bank, null, null);
        db.Contacts.Add(bankContact);
        var acc = new Account(user.Id, AccountType.Giro, "Konto", null, bankContact.Id);
        db.Accounts.Add(acc);
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        // Current-month seed uses 'now' itself: monthStart.AddDays(1) would be future-dated on
        // the first of a month, and future postings are excluded from the summaries.
        db.Postings.Add(new Posting(Guid.NewGuid(), PostingKind.Bank, acc.Id, null, null, null, now, 42m));
        db.Postings.Add(new Posting(Guid.NewGuid(), PostingKind.Bank, acc.Id, null, null, null, monthStart.AddMonths(-4), 7m));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var svc = new PostingTimeSeriesService(db);
        var res = await svc.GetMonthlySplitAsync(user.Id, PostingKind.Bank, acc.Id, 36, null, TestContext.Current.CancellationToken);

        Assert.NotNull(res);
        Assert.Null(res!.PreviousMonthIncome);
        Assert.Null(res.PreviousMonthExpense);
        Assert.Equal(42m, res.CurrentMonthIncome);
    }

    /// <summary>
    /// The ownership check must reject the split series for an entity owned by a different user.
    /// </summary>
    [Fact]
    public async Task GetMonthlySplitAsync_ShouldReturnNull_WhenForeignOwned()
    {
        using var db = CreateDb();
        var userA = new FinanceManager.Domain.Users.User("u1", "pw", false);
        var userB = new FinanceManager.Domain.Users.User("u2", "pw", false);
        db.Users.AddRange(userA, userB);
        var acc = new Account(userB.Id, AccountType.Giro, "Fremd", null, Guid.NewGuid());
        db.Accounts.Add(acc);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var svc = new PostingTimeSeriesService(db);
        var res = await svc.GetMonthlySplitAsync(userA.Id, PostingKind.Bank, acc.Id, 36, null, TestContext.Current.CancellationToken);

        Assert.Null(res);
    }

    /// <summary>
    /// A posting booked in the future (e.g. a planned posting dated ahead within the same year)
    /// must not inflate the current-month or year-to-date summaries — the window is bounded at
    /// 'now'. It still appears in the monthly point series, which is not time-bounded.
    /// </summary>
    [Fact]
    public async Task GetMonthlySplitAsync_ShouldExcludeFuturePostings_FromSummaries()
    {
        using var db = CreateDb();
        var user = new FinanceManager.Domain.Users.User("u1", "pw", false);
        db.Users.Add(user);
        var bankContact = new FinanceManager.Domain.Contacts.Contact(user.Id, "Bank", ContactType.Bank, null, null);
        db.Contacts.Add(bankContact);
        var acc = new Account(user.Id, AccountType.Giro, "Konto", null, bankContact.Id);
        db.Accounts.Add(acc);
        var now = DateTime.UtcNow;
        // Past/current-month postings — 'now' always lands in the current month and year.
        db.Postings.Add(new Posting(Guid.NewGuid(), PostingKind.Bank, acc.Id, null, null, null, now, 40m));
        db.Postings.Add(new Posting(Guid.NewGuid(), PostingKind.Bank, acc.Id, null, null, null, now, -10m));
        // Future posting in the next month: excluded by the 'now' bound and the year filter.
        // AddMonths keeps it in a different calendar month on every run date (a fixed +3 days
        // offset lands in the same month early in the month).
        var future = now.AddMonths(1);
        db.Postings.Add(new Posting(Guid.NewGuid(), PostingKind.Bank, acc.Id, null, null, null, future, 500m));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var svc = new PostingTimeSeriesService(db);
        var res = await svc.GetMonthlySplitAsync(user.Id, PostingKind.Bank, acc.Id, 36, null, TestContext.Current.CancellationToken);

        Assert.NotNull(res);
        Assert.Equal(40m, res!.CurrentMonthIncome);
        Assert.Equal(-10m, res.CurrentMonthExpense);
        Assert.Equal(40m, res.YearToDateIncome);
        Assert.Equal(-10m, res.YearToDateExpense);
        var futureMonth = new DateTime(future.Year, future.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        Assert.Contains(res.Points, p => p.PeriodStart == futureMonth && p.Income == 500m);
    }
}
