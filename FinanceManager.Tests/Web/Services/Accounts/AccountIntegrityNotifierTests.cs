using FinanceManager.Application.Accounts;
using FinanceManager.Web;
using FinanceManager.Web.Services.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FinanceManager.Tests.Web.Services.Accounts;

/// <summary>
/// Covers <see cref="AccountIntegrityNotifier"/>: one notification per diverging account keyed
/// by account and fingerprint, the 24-hour repetition rule of an unchanged finding with an
/// in-place reused row, the immediate report of a changed finding, and the unreadable-value
/// variant that never reports zero.
/// </summary>
public sealed class AccountIntegrityNotifierTests : IDisposable
{
    private readonly AccountIntegrityTestHarness.TestDbContextFactory _factory;
    private readonly string _dir;
    private readonly AccountIntegrityTestHarness.RecordingLocalizer<Pages> _localizer = new();
    private readonly AccountIntegrityTestHarness.InstantTimeProvider _timeProvider = new();

    /// <summary>
    /// Initializes a migrated file-based SQLite database per test.
    /// </summary>
    public AccountIntegrityNotifierTests()
    {
        (_factory, _, _dir) = AccountIntegrityTestHarness.CreateFileDatabase();
    }

    /// <inheritdoc />
    public void Dispose() => AccountIntegrityTestHarness.Cleanup(_dir);

    private AccountIntegrityNotifier CreateNotifier()
        => new(_factory, _localizer, _timeProvider, NullLogger<AccountIntegrityNotifier>.Instance);

    private static AccountIntegrityFinding Finding(Guid accountId, string fingerprint, decimal? difference = 5m, int periods = 0)
        => new(accountId, "Girokonto", difference, periods, fingerprint);

    /// <summary>
    /// An unchanged finding is reported once and then suppressed for 24 hours; after the
    /// interval the existing row is reactivated in place instead of duplicated.
    /// </summary>
    [Fact]
    public async Task NotifyAsync_ShouldRespectRepeatInterval_WhenFindingIsUnchanged()
    {
        var user = await AccountIntegrityTestHarness.AddUserAsync(_factory, "owner");
        var accountId = Guid.NewGuid();
        var finding = Finding(accountId, "fp-1");
        var sut = CreateNotifier();

        Assert.Equal(1, await sut.NotifyAsync(user.Id, new[] { finding }, TestContext.Current.CancellationToken));

        // unchanged finding within 24 hours: suppressed
        _timeProvider.Advance(TimeSpan.FromHours(12));
        Assert.Equal(0, await sut.NotifyAsync(user.Id, new[] { finding }, TestContext.Current.CancellationToken));

        // after 24 hours the same finding is reported again — in place, without a duplicate
        _timeProvider.Advance(TimeSpan.FromHours(12).Add(TimeSpan.FromMinutes(1)));
        Assert.Equal(1, await sut.NotifyAsync(user.Id, new[] { finding }, TestContext.Current.CancellationToken));

        using var db = _factory.CreateDbContext();
        var rows = await db.Notifications.Where(n => n.OwnerUserId == user.Id).ToListAsync(TestContext.Current.CancellationToken);
        var row = Assert.Single(rows);
        Assert.Equal($"account-integrity:{accountId}:fp-1", row.TriggerEventKey);
        Assert.False(row.IsDismissed);
    }

    /// <summary>
    /// A dismissed notification of an unchanged finding stays quiet within 24 hours and returns
    /// after the interval — the repeat rule keys on the row timestamp, not the dismissal.
    /// </summary>
    [Fact]
    public async Task NotifyAsync_ShouldReactivateRow_WhenRepeatIntervalElapsed()
    {
        var user = await AccountIntegrityTestHarness.AddUserAsync(_factory, "owner");
        var accountId = Guid.NewGuid();
        var finding = Finding(accountId, "fp-1");
        var sut = CreateNotifier();

        await sut.NotifyAsync(user.Id, new[] { finding }, TestContext.Current.CancellationToken);
        using (var db = _factory.CreateDbContext())
        {
            var row = await db.Notifications.SingleAsync(n => n.OwnerUserId == user.Id, TestContext.Current.CancellationToken);
            row.IsDismissed = true;
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        _timeProvider.Advance(TimeSpan.FromHours(25));
        Assert.Equal(1, await sut.NotifyAsync(user.Id, new[] { finding }, TestContext.Current.CancellationToken));

        using (var db = _factory.CreateDbContext())
        {
            var row = await db.Notifications.SingleAsync(n => n.OwnerUserId == user.Id, TestContext.Current.CancellationToken);
            Assert.False(row.IsDismissed);
            Assert.True(row.IsEnabled);
        }
    }

    /// <summary>
    /// A changed finding has a different fingerprint and therefore a different key: it is
    /// reported immediately, even within 24 hours of the previous finding.
    /// </summary>
    [Fact]
    public async Task NotifyAsync_ShouldNotifyImmediately_WhenFindingChanged()
    {
        var user = await AccountIntegrityTestHarness.AddUserAsync(_factory, "owner");
        var accountId = Guid.NewGuid();
        var sut = CreateNotifier();

        await sut.NotifyAsync(user.Id, new[] { Finding(accountId, "fp-1") }, TestContext.Current.CancellationToken);
        _timeProvider.Advance(TimeSpan.FromMinutes(30));
        Assert.Equal(1, await sut.NotifyAsync(user.Id, new[] { Finding(accountId, "fp-2", difference: 7m) }, TestContext.Current.CancellationToken));

        using var db = _factory.CreateDbContext();
        Assert.Equal(2, await db.Notifications.CountAsync(n => n.OwnerUserId == user.Id, TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// The finding message carries the account name, the balance difference and the number of
    /// diverging period values; an unreadable value uses the unreadable variant instead of zero.
    /// </summary>
    [Fact]
    public async Task NotifyAsync_ShouldComposeContent_WhenFindingsDiffer()
    {
        var user = await AccountIntegrityTestHarness.AddUserAsync(_factory, "owner", preferredLanguage: "en");
        var sut = CreateNotifier();

        await sut.NotifyAsync(user.Id, new[]
        {
            Finding(Guid.NewGuid(), "fp-1", difference: 12.5m, periods: 2),
            Finding(Guid.NewGuid(), "fp-2", difference: null, periods: 1)
        }, TestContext.Current.CancellationToken);

        using var db = _factory.CreateDbContext();
        var rows = await db.Notifications.Where(n => n.OwnerUserId == user.Id).OrderBy(n => n.TriggerEventKey).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(2, rows.Count);
        var readable = rows.Single(r => r.TriggerEventKey!.EndsWith("fp-1"));
        Assert.Contains("AccountIntegrity_Finding_Message", readable.Message);
        Assert.Contains("Girokonto", readable.Message);
        Assert.Contains("12.5", readable.Message);
        Assert.Contains("2", readable.Message);
        var unreadable = rows.Single(r => r.TriggerEventKey!.EndsWith("fp-2"));
        Assert.Contains("AccountIntegrity_Finding_UnreadableMessage", unreadable.Message);
        Assert.DoesNotContain("AccountIntegrity_Finding_Message|", unreadable.Message);
    }

    /// <summary>
    /// Notifications of one user never leak into another user's rows, and the text is formatted
    /// in the recipient's preferred language.
    /// </summary>
    [Fact]
    public async Task NotifyAsync_ShouldTargetOnlyOwner_WhenUsersDiffer()
    {
        var owner = await AccountIntegrityTestHarness.AddUserAsync(_factory, "owner", preferredLanguage: "en");
        var other = await AccountIntegrityTestHarness.AddUserAsync(_factory, "other");
        var sut = CreateNotifier();

        _localizer.Cultures.Clear();
        await sut.NotifyAsync(owner.Id, new[] { Finding(Guid.NewGuid(), "fp-1") }, TestContext.Current.CancellationToken);

        using var db = _factory.CreateDbContext();
        Assert.Equal(1, await db.Notifications.CountAsync(n => n.OwnerUserId == owner.Id, TestContext.Current.CancellationToken));
        Assert.Equal(0, await db.Notifications.CountAsync(n => n.OwnerUserId == other.Id, TestContext.Current.CancellationToken));
        Assert.Contains("en", _localizer.Cultures);
    }
}
