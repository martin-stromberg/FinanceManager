using System.Diagnostics;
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
/// Shared server-environment fragments of the integrity-monitor E2E fixtures.
/// </summary>
internal static class ReconciliationMonitorEnvironments
{
    /// <summary>
    /// Monitor and watchdog enabled with second-scale intervals, so a divergence is detected and
    /// confirmed within a few seconds instead of the productive hourly cadence. The confirmation
    /// delay of one second stays below the derived pass time limit (two thirds of the tolerance).
    /// </summary>
    public static IReadOnlyDictionary<string, string> ShortIntervalMonitor { get; } = new Dictionary<string, string>
    {
        ["Workers__AccountIntegrityMonitor__Enabled"] = "true",
        ["Workers__AccountIntegrityMonitor__InitialDelaySeconds"] = "1",
        ["Workers__AccountIntegrityMonitor__IntervalSeconds"] = "5",
        ["Workers__AccountIntegrityMonitor__ConfirmationDelaySeconds"] = "1",
        ["Workers__AccountIntegrityMonitor__StallToleranceSeconds"] = "15"
    };

    /// <summary>
    /// Monitor environment of the stall scenario: even shorter intervals and a small stall
    /// tolerance, so the watchdog alarm becomes due within the 30-second budget of the plan.
    /// </summary>
    public static IReadOnlyDictionary<string, string> StallMonitor { get; } = new Dictionary<string, string>
    {
        ["Workers__AccountIntegrityMonitor__Enabled"] = "true",
        ["Workers__AccountIntegrityMonitor__InitialDelaySeconds"] = "1",
        ["Workers__AccountIntegrityMonitor__IntervalSeconds"] = "3",
        ["Workers__AccountIntegrityMonitor__ConfirmationDelaySeconds"] = "1",
        ["Workers__AccountIntegrityMonitor__StallToleranceSeconds"] = "6"
    };

    /// <summary>
    /// Merges additional overrides into one base environment dictionary.
    /// </summary>
    /// <param name="baseEnvironment">Basisumgebung, in die die Überschreibungen übernommen werden.</param>
    /// <remarks>Jedes Überschreibungstupel verwendet <c>Key</c> als Namen der Umgebungsvariable. <![CDATA[<param name="Key">Name der zu überschreibenden Umgebungsvariable.</param>]]></remarks>
    /// <param name="overrides">Zusätzliche Umgebungsvariablen als Schlüssel-Wert-Paare.</param>
    /// <returns>Ein neues Umgebungsverzeichnis mit den angewendeten Überschreibungen.</returns>
    public static IReadOnlyDictionary<string, string> Merge(
        IReadOnlyDictionary<string, string> baseEnvironment,
        params (string Key, string Value)[] overrides)
    {
        var merged = new Dictionary<string, string>(baseEnvironment);
        foreach (var (key, value) in overrides)
        {
            merged[key] = value;
        }
        return merged;
    }
}

/// <summary>
/// Plain legacy-upgrade fixture whose legacy user speaks English in the browser assertions.
/// Used by the integrity-notification scenarios: the first boot reconciles the seeded divergence,
/// afterwards the test injects exactly one controlled divergence and restarts with the monitor enabled.
/// </summary>
public sealed class ReconciliationIntegrityFixture : ReconciliationUpgradeWebAppFixture
{
    /// <inheritdoc />
    private protected override Task CustomizeLegacyDatabaseAsync(
        AppDbContext db,
        LegacyDatabaseBuilder.LegacyDatabaseContent content,
        CancellationToken ct)
    {
        ReconciliationRestartFixtureData.SetLegacyUserEnglish(db, content.UserId);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Legacy-upgrade fixture behind the in-process reverse proxy forwarder, with the integrity monitor
/// enabled at short intervals from the very first boot. Serves the connection-interruption scenario:
/// the browser talks to the proxy exactly like a production client, so the test can interrupt and
/// resume the client-facing connection without touching the backend or the server-side monitor pass.
/// </summary>
public sealed class ReconciliationIntegrityProxyFixture : ReconciliationUpgradeWebAppFixture
{
    private ReverseProxyForwarder? _forwarder;

    /// <summary>Creates the fixture with the short-interval monitor environment.</summary>
    public ReconciliationIntegrityProxyFixture()
        : base(ReconciliationMonitorEnvironments.ShortIntervalMonitor)
    {
    }

    /// <summary>
    /// The in-process forwarder browsers talk to, exposed for controlled interruption and resumption.
    /// </summary>
    /// <value>Den initialisierten Reverse-Proxy-Forwarder der Fixture.</value>
    public ReverseProxyForwarder Proxy => _forwarder ?? throw new InvalidOperationException("The reverse proxy forwarder is not initialized.");

    /// <inheritdoc />
    protected override void ConfigureServerEnvironment(ProcessStartInfo startInfo, string webDll)
    {
        base.ConfigureServerEnvironment(startInfo, webDll);

        // Production topology: TLS terminates at the reverse proxy, the application exposes only a
        // plain-HTTP internal listener as an explicit Kestrel endpoint, exactly like the production
        // deployment behind Caddy.
        startInfo.Environment.Remove("ASPNETCORE_URLS");
        startInfo.Environment.Remove("Kestrel__Endpoints__Https__Url");
        startInfo.Environment.Remove("Api__BaseAddress");
    }

    /// <inheritdoc />
    protected override string GetDirectBaseUrl(int port, int httpPort) => $"http://127.0.0.1:{httpPort}";

    /// <inheritdoc />
    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync().ConfigureAwait(false);
        _forwarder = new ReverseProxyForwarder(new Uri(InternalHttpBaseAddress));
        var publicUrl = await _forwarder.StartAsync();
        SetPublicBaseUrl(publicUrl);
    }

    /// <inheritdoc />
    public override async ValueTask DisposeAsync()
    {
        if (_forwarder is not null)
        {
            await _forwarder.DisposeAsync().ConfigureAwait(false);
            _forwarder = null;
        }

        await base.DisposeAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    private protected override Task CustomizeLegacyDatabaseAsync(
        AppDbContext db,
        LegacyDatabaseBuilder.LegacyDatabaseContent content,
        CancellationToken ct)
    {
        ReconciliationRestartFixtureData.SetLegacyUserEnglish(db, content.UserId);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Legacy-upgrade fixture of the monitor-stall scenario. The background-task runner stays disabled
/// and the monitor runs at very short intervals, so the bootstrap-created open reconciliation run
/// keeps its queue entry forever and every monitor pass defers the owner; after the third consecutive
/// deferral each pass counts as unsuccessful and the watchdog alarm becomes due within seconds
/// (documented trigger of plan line 477, no test code in the product). An active administrator is
/// seeded in the legacy database as the alarm recipient.
/// </summary>
public sealed class ReconciliationMonitorStallFixture : ReconciliationUpgradeWebAppFixture
{
    /// <summary>Username of the seeded administrator.</summary>
    public const string AdminUsername = "stall.admin";

    /// <summary>Common password of the fixture users.</summary>
    public const string Password = "StallAdmin1!";

    /// <summary>Id of the seeded administrator, available once the fixture is initialized.</summary>
    public Guid AdminUserId { get; private set; }

    /// <summary>Creates the fixture with the disabled runner and the short-interval stall monitor.</summary>
    public ReconciliationMonitorStallFixture()
        : base(ReconciliationMonitorEnvironments.Merge(
            ReconciliationMonitorEnvironments.StallMonitor,
            ("BackgroundTasks__Enabled", "false")))
    {
    }

    /// <inheritdoc />
    private protected override async Task CustomizeLegacyDatabaseAsync(
        AppDbContext db,
        LegacyDatabaseBuilder.LegacyDatabaseContent content,
        CancellationToken ct)
    {
        ReconciliationRestartFixtureData.SetLegacyUserEnglish(db, content.UserId);

        var admin = new User(AdminUsername, "placeholder", isAdmin: true)
        {
            Id = Guid.NewGuid(),
            NormalizedUserName = AdminUsername.ToUpperInvariant(),
            SecurityStamp = Guid.NewGuid().ToString("N"),
            ConcurrencyStamp = Guid.NewGuid().ToString("N"),
        };
        admin.SetPasswordHash(new Pbkdf2IdentityPasswordHasher().Hash(Password));
        admin.SetPreferredLanguage("en");
        db.Add(admin);
        db.Add(new Contact(admin.Id, $"Self {AdminUsername}", ContactType.Self, null));
        AdminUserId = admin.Id;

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
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = admin.Id, RoleId = role.Id });
    }
}

/// <summary>
/// Legacy-upgrade fixture for the unreadable-values scenario. Besides the standard divergent account
/// it seeds one account whose aggregate amount is text-corrupt (target computable, the reconciliation
/// corrects it) and one account whose posting amount is text-corrupt (no canonical truth, the account
/// stays unreconciled). Both corruptions are written directly in SQLite after the valid rows were
/// saved, exactly like real-world storage corruption.
/// </summary>
public sealed class ReconciliationUnreadableValuesFixture : ReconciliationUpgradeWebAppFixture
{
    /// <summary>Name of the account with the unreadable aggregate amount.</summary>
    public const string UnreadableAggregateAccountName = "GiroUnreadableAggregate";

    /// <summary>Name of the account with the unreadable posting amount.</summary>
    public const string UnreadablePostingAccountName = "GiroUnreadablePosting";

    /// <summary>Raw corrupt text of the aggregate amount.</summary>
    public const string CorruptAggregateText = "unlesbar";

    /// <summary>Raw corrupt text of the posting amount.</summary>
    public const string CorruptPostingText = "unlesbar";

    /// <summary>Id of the account with the unreadable aggregate amount.</summary>
    public Guid UnreadableAggregateAccountId { get; private set; }

    /// <summary>Id of the account with the unreadable posting amount.</summary>
    public Guid UnreadablePostingAccountId { get; private set; }

    /// <inheritdoc />
    private protected override async Task CustomizeLegacyDatabaseAsync(
        AppDbContext db,
        LegacyDatabaseBuilder.LegacyDatabaseContent content,
        CancellationToken ct)
    {
        ReconciliationRestartFixtureData.SetLegacyUserEnglish(db, content.UserId);

        // Account 1: consistent postings and balance, one aggregate row whose amount becomes
        // text-corrupt. The canonical truth stays computable, so the reconciliation corrects the
        // aggregate evidence instead of giving up on the account.
        var bank1 = new Contact(content.UserId, "Unreadable Bank One", ContactType.Bank, null);
        db.Add(bank1);
        var account1 = new Account(content.UserId, AccountType.Giro, UnreadableAggregateAccountName, null, bank1.Id);
        account1.AdjustBalance(150.00m);
        UnreadableAggregateAccountId = account1.Id;
        db.Add(account1);
        db.Add(new Posting(Guid.NewGuid(), PostingKind.Bank, account1.Id, null, null, null, new DateTime(2024, 1, 10, 0, 0, 0, DateTimeKind.Utc), 150.00m));
        var corruptAggregate = new PostingAggregate(
            PostingKind.Bank,
            account1.Id,
            null,
            null,
            null,
            new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            AggregatePeriod.Month,
            dateKind: AggregateDateKind.Booking);
        corruptAggregate.Add(150.00m);
        db.Add(corruptAggregate);

        // Account 2: one posting whose amount becomes text-corrupt. Without canonical truth the
        // account cannot be reconciled; it must stay unchanged and count as unresolved.
        var bank2 = new Contact(content.UserId, "Unreadable Bank Two", ContactType.Bank, null);
        db.Add(bank2);
        var account2 = new Account(content.UserId, AccountType.Giro, UnreadablePostingAccountName, null, bank2.Id);
        account2.AdjustBalance(75.00m);
        UnreadablePostingAccountId = account2.Id;
        db.Add(account2);
        var corruptPosting = new Posting(
            Guid.NewGuid(),
            PostingKind.Bank,
            account2.Id,
            null,
            null,
            null,
            new DateTime(2024, 1, 10, 0, 0, 0, DateTimeKind.Utc),
            75.00m);
        db.Add(corruptPosting);

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE PostingAggregates SET Amount = {CorruptAggregateText} WHERE Id = {corruptAggregate.Id.ToString().ToUpperInvariant()}",
            ct).ConfigureAwait(false);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE Postings SET Amount = {CorruptPostingText} WHERE Id = {corruptPosting.Id.ToString().ToUpperInvariant()}",
            ct).ConfigureAwait(false);
    }
}
