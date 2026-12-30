using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Auth;
using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Tests.TestHelpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Legacy-upgrade fixture with a deterministic multi-user account inventory. Besides the builder's
/// deliberately inconsistent primary account it seeds one account with every aggregate deviation kind,
/// one fully consistent account, one user without accounts, another regular user and an administrator.
/// The server starts normally, so the first application start performs the legacy recovery, migration,
/// bootstrap capture and reconciliation exactly as in production.
/// </summary>
public sealed class ReconciliationUpgradeLifecycleFixture : ReconciliationUpgradeWebAppFixture
{
    /// <summary>Username of the seeded user without accounts.</summary>
    public const string EmptyUsername = "empty.user";

    /// <summary>Username of the user whose only account is fully consistent.</summary>
    public const string ConsistentUsername = "consistent.user";

    /// <summary>Username of the independent regular user used for isolation checks.</summary>
    public const string OtherUsername = "other.user";

    /// <summary>Username of the administrator used for isolation checks.</summary>
    public const string AdminUsername = "admin.user";

    /// <summary>Common password of all users seeded by this fixture.</summary>
    public const string Password = "Reconcile1!";

    /// <summary>Name of the account carrying every aggregate deviation kind.</summary>
    public const string MixedAccountName = "GiroMixed";

    /// <summary>Name of the fully consistent account.</summary>
    public const string ConsistentAccountName = "GiroConsistent";

    /// <summary>Name of the other user's private account.</summary>
    public const string OtherAccountName = "OtherPrivateGiro";

    /// <summary>Id of <see cref="EmptyUsername"/>.</summary>
    public Guid EmptyUserId { get; private set; }

    /// <summary>Id of <see cref="ConsistentUsername"/>.</summary>
    public Guid ConsistentUserId { get; private set; }

    /// <summary>Id of <see cref="OtherUsername"/>.</summary>
    public Guid OtherUserId { get; private set; }

    /// <summary>Id of <see cref="AdminUsername"/>.</summary>
    public Guid AdminUserId { get; private set; }

    /// <summary>Id of the mixed-deviation account.</summary>
    public Guid MixedAccountId { get; private set; }

    /// <summary>Id of the fully consistent account.</summary>
    public Guid ConsistentAccountId { get; private set; }

    /// <summary>Id of the consistent-only user's account.</summary>
    public Guid ConsistentOnlyAccountId { get; private set; }

    /// <summary>Id of the other user's private account.</summary>
    public Guid OtherAccountId { get; private set; }

    /// <inheritdoc />
    private protected override async Task CustomizeLegacyDatabaseAsync(
        AppDbContext db,
        LegacyDatabaseBuilder.LegacyDatabaseContent content,
        CancellationToken ct)
    {
        var legacyUser = await db.Users.SingleAsync(u => u.Id == content.UserId, ct).ConfigureAwait(false);
        legacyUser.SetPreferredLanguage("en");

        EmptyUserId = AddUser(db, EmptyUsername, isAdmin: false);
        ConsistentUserId = AddUser(db, ConsistentUsername, isAdmin: false);
        OtherUserId = AddUser(db, OtherUsername, isAdmin: false);
        AdminUserId = AddUser(db, AdminUsername, isAdmin: true);
        await EnsureAdminRoleAsync(db, AdminUserId, ct).ConfigureAwait(false);

        var mixedBank = new Contact(content.UserId, "Mixed Bank", ContactType.Bank, null);
        db.Add(mixedBank);
        var mixed = new Account(content.UserId, AccountType.Giro, MixedAccountName, null, mixedBank.Id);
        mixed.AdjustBalance(130.00m); // already correct: the account isolates aggregate deviations
        MixedAccountId = mixed.Id;
        db.Add(mixed);
        var mixedPostings = new[]
        {
            new Posting(Guid.NewGuid(), PostingKind.Bank, mixed.Id, null, null, null, new DateTime(2024, 1, 10, 0, 0, 0, DateTimeKind.Utc), 100.00m),
            new Posting(Guid.NewGuid(), PostingKind.Bank, mixed.Id, null, null, null, new DateTime(2024, 1, 20, 0, 0, 0, DateTimeKind.Utc), 50.00m),
            new Posting(Guid.NewGuid(), PostingKind.Bank, mixed.Id, null, null, null, new DateTime(2024, 2, 5, 0, 0, 0, DateTimeKind.Utc), -20.00m)
        };
        db.AddRange(mixedPostings);

        AddExpectedAggregates(
            db,
            mixed.Id,
            mixedPostings.Select(p => (p.BookingDate, p.Amount)),
            omitKey: (AggregateDateKind.Booking, AggregatePeriod.Month, new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            wrongKey: (AggregateDateKind.Valuta, AggregatePeriod.Month, new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            wrongReplacementAmount: 111.00m);

        var surplus = new PostingAggregate(
            PostingKind.Bank,
            mixed.Id,
            null,
            null,
            null,
            new DateTime(2024, 3, 1, 0, 0, 0, DateTimeKind.Utc),
            AggregatePeriod.Month,
            dateKind: AggregateDateKind.Booking);
        surplus.Add(5.00m);
        db.Add(surplus);

        var unreadable = new PostingAggregate(
            PostingKind.Bank,
            mixed.Id,
            null,
            null,
            null,
            new DateTime(2024, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            AggregatePeriod.Month,
            dateKind: AggregateDateKind.Booking);
        unreadable.Add(7.00m);
        db.Add(unreadable);

        var consistentBank = new Contact(content.UserId, "Consistent Bank", ContactType.Bank, null);
        db.Add(consistentBank);
        var consistent = new Account(content.UserId, AccountType.Giro, ConsistentAccountName, null, consistentBank.Id);
        consistent.AdjustBalance(50.00m);
        ConsistentAccountId = consistent.Id;
        db.Add(consistent);
        var consistentPostings = new[]
        {
            new Posting(Guid.NewGuid(), PostingKind.Bank, consistent.Id, null, null, null, new DateTime(2024, 1, 8, 0, 0, 0, DateTimeKind.Utc), 80.00m),
            new Posting(Guid.NewGuid(), PostingKind.Bank, consistent.Id, null, null, null, new DateTime(2024, 1, 9, 0, 0, 0, DateTimeKind.Utc), -30.00m)
        };
        db.AddRange(consistentPostings);
        AddExpectedAggregates(db, consistent.Id, consistentPostings.Select(p => (p.BookingDate, p.Amount)));

        var consistentOnlyBank = new Contact(ConsistentUserId, "Consistent-Only Bank", ContactType.Bank, null);
        db.Add(consistentOnlyBank);
        var consistentOnly = new Account(ConsistentUserId, AccountType.Giro, "ConsistentOnly", null, consistentOnlyBank.Id);
        consistentOnly.AdjustBalance(42.00m);
        ConsistentOnlyAccountId = consistentOnly.Id;
        db.Add(consistentOnly);
        var consistentOnlyPostings = new[]
        {
            new Posting(Guid.NewGuid(), PostingKind.Bank, consistentOnly.Id, null, null, null, new DateTime(2024, 1, 12, 0, 0, 0, DateTimeKind.Utc), 40.00m),
            new Posting(Guid.NewGuid(), PostingKind.Bank, consistentOnly.Id, null, null, null, new DateTime(2024, 1, 13, 0, 0, 0, DateTimeKind.Utc), 2.00m)
        };
        db.AddRange(consistentOnlyPostings);
        AddExpectedAggregates(db, consistentOnly.Id, consistentOnlyPostings.Select(p => (p.BookingDate, p.Amount)));

        var otherBank = new Contact(OtherUserId, "Other Bank", ContactType.Bank, null);
        db.Add(otherBank);
        var otherAccount = new Account(OtherUserId, AccountType.Giro, OtherAccountName, null, otherBank.Id);
        otherAccount.AdjustBalance(999.00m);
        OtherAccountId = otherAccount.Id;
        db.Add(otherAccount);
        db.Add(new Posting(Guid.NewGuid(), PostingKind.Bank, otherAccount.Id, null, null, null, new DateTime(2024, 1, 11, 0, 0, 0, DateTimeKind.Utc), 12.50m));

        // Persist the valid aggregate first, then damage exactly its amount representation directly in
        // SQLite. This produces the intentionally corrupt legacy value the reader must evidence as raw text.
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE PostingAggregates SET Amount = {"not-a-number"} WHERE Id = {unreadable.Id.ToString().ToUpperInvariant()}",
            ct).ConfigureAwait(false);
    }

    private static Guid AddUser(AppDbContext db, string username, bool isAdmin)
    {
        var user = new User(username, "placeholder", isAdmin)
        {
            Id = Guid.NewGuid(),
            NormalizedUserName = username.ToUpperInvariant(),
            SecurityStamp = Guid.NewGuid().ToString("N"),
            ConcurrencyStamp = Guid.NewGuid().ToString("N"),
        };
        user.SetPasswordHash(new Pbkdf2IdentityPasswordHasher().Hash(Password));
        user.SetPreferredLanguage("en");
        db.Add(user);
        db.Add(new Contact(user.Id, $"Self {username}", ContactType.Self, null));
        return user.Id;
    }

    private static async Task EnsureAdminRoleAsync(AppDbContext db, Guid userId, CancellationToken ct)
    {
        const string roleName = "Admin";
        var role = await db.Roles.SingleOrDefaultAsync(r => r.Name == roleName, ct).ConfigureAwait(false);
        if (role == null)
        {
            role = new IdentityRole<Guid>
            {
                Id = Guid.NewGuid(),
                Name = roleName,
                NormalizedName = roleName.ToUpperInvariant()
            };
            db.Roles.Add(role);
        }
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = userId, RoleId = role.Id });
    }

    private static void AddExpectedAggregates(
        AppDbContext db,
        Guid accountId,
        IEnumerable<(DateTime BookingDate, decimal Amount)> postings,
        (AggregateDateKind DateKind, AggregatePeriod Period, DateTime PeriodStart)? omitKey = null,
        (AggregateDateKind DateKind, AggregatePeriod Period, DateTime PeriodStart)? wrongKey = null,
        decimal wrongReplacementAmount = 0m)
    {
        var sums = new Dictionary<(AggregateDateKind DateKind, AggregatePeriod Period, DateTime PeriodStart), decimal>();
        foreach (var posting in postings)
        {
            foreach (var dateKind in new[] { AggregateDateKind.Booking, AggregateDateKind.Valuta })
            {
                foreach (var period in new[] { AggregatePeriod.Month, AggregatePeriod.Quarter, AggregatePeriod.HalfYear, AggregatePeriod.Year })
                {
                    var key = (dateKind, period, GetPeriodStart(posting.BookingDate, period));
                    sums.TryGetValue(key, out var amount);
                    sums[key] = amount + posting.Amount;
                }
            }
        }

        foreach (var pair in sums.OrderBy(p => p.Key.DateKind).ThenBy(p => p.Key.Period).ThenBy(p => p.Key.PeriodStart))
        {
            if (pair.Value == 0m || (omitKey.HasValue && pair.Key.Equals(omitKey.Value)))
            {
                continue;
            }

            var amount = wrongKey.HasValue && pair.Key.Equals(wrongKey.Value)
                ? wrongReplacementAmount
                : pair.Value;
            var aggregate = new PostingAggregate(
                PostingKind.Bank,
                accountId,
                null,
                null,
                null,
                pair.Key.PeriodStart,
                pair.Key.Period,
                dateKind: pair.Key.DateKind);
            aggregate.Add(amount);
            db.Add(aggregate);
        }
    }

    private static DateTime GetPeriodStart(DateTime date, AggregatePeriod period)
    {
        var day = date.Date;
        return period switch
        {
            AggregatePeriod.Month => new DateTime(day.Year, day.Month, 1, 0, 0, 0, DateTimeKind.Utc),
            AggregatePeriod.Quarter => new DateTime(day.Year, ((day.Month - 1) / 3) * 3 + 1, 1, 0, 0, 0, DateTimeKind.Utc),
            AggregatePeriod.HalfYear => new DateTime(day.Year, day.Month <= 6 ? 1 : 7, 1, 0, 0, 0, DateTimeKind.Utc),
            AggregatePeriod.Year => new DateTime(day.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            _ => throw new ArgumentOutOfRangeException(nameof(period), period, null)
        };
    }
}
