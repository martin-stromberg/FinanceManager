using System.Globalization;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Tests.Web.Services.Accounts;

/// <summary>
/// Shared harness pieces of the account reconciliation/integrity background service tests:
/// a file-based SQLite context factory, a recording pass-through localizer that captures the
/// UI culture active at lookup time, and a time provider whose timers fire immediately so
/// configured delays become no-ops while the clock remains manually controllable.
/// </summary>
internal static class AccountIntegrityTestHarness
{
    /// <summary>
    /// Context factory over a shared file-based SQLite database, mirroring the productive
    /// short-lived-context pattern.
    /// </summary>
    /// <param name="connectionString">SQLite-Verbindungszeichenfolge der Testdatenbank.</param>
    /// <value>Kontextfabrik für die gemeinsame dateibasierte Testdatenbank.</value>
    internal sealed class TestDbContextFactory(string connectionString) : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext()
            => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connectionString).Options);

        public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(CreateDbContext());
    }

    /// <summary>
    /// Creates a migrated file-based database in a unique temporary directory.
    /// </summary>
    /// <remarks>Die erste Tupelkomponente <c>Factory</c> ist die Kontextfabrik der Testdatenbank. <![CDATA[<param name="Factory">Kontextfabrik der erzeugten Testdatenbank.</param>]]></remarks>
    /// <remarks>Die Tupelkomponente <c>Path</c> enthält den Pfad der Testdatenbankdatei. <![CDATA[<param name="Path">Pfad der erzeugten Testdatenbankdatei.</param>]]></remarks>
    internal static (TestDbContextFactory Factory, string Path, string Directory) CreateFileDatabase()
    {
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "fm-integrity-tests", Guid.NewGuid().ToString());
        System.IO.Directory.CreateDirectory(dir);
        var path = System.IO.Path.Combine(dir, "test.db");
        var factory = new TestDbContextFactory($"Data Source={path}");
        using var db = factory.CreateDbContext();
        db.Database.Migrate();
        return (factory, path, dir);
    }

    /// <summary>
    /// Best-effort cleanup of the temporary database directory.
    /// </summary>
    /// <param name="dir">Zu bereinigendes temporäres Verzeichnis.</param>
    internal static void Cleanup(string dir)
    {
        try
        {
            SqliteConnection.ClearAllPools();
            System.IO.Directory.Delete(dir, true);
        }
        catch { }
    }

    /// <summary>
    /// Pass-through localizer that formats arguments into the key string (making placeholders
    /// visible to assertions) and records the UI culture active at every lookup, so tests can
    /// prove that background texts are formatted in the notified user's language.
    /// </summary>
    internal sealed class RecordingLocalizer<T> : IStringLocalizer<T>
    {
        public List<string?> Cultures { get; } = new();

        public LocalizedString this[string name]
        {
            get
            {
                Cultures.Add(CultureInfo.CurrentUICulture.Name);
                return new LocalizedString(name, name);
            }
        }

        public LocalizedString this[string name, params object[] arguments]
        {
            get
            {
                Cultures.Add(CultureInfo.CurrentUICulture.Name);
                return new LocalizedString(name, name + "|" + string.Join(",", arguments.Select(a => a?.ToString())));
            }
        }

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Enumerable.Empty<LocalizedString>();
    }

    /// <summary>
    /// Manually controllable time provider. Created timers fire immediately, so the monitor's
    /// configured delays do not slow down tests; the UTC clock itself only advances explicitly.
    /// </summary>
    internal sealed class InstantTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan span) => _utcNow += span;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
            => new InstantTimer(callback, state);

        private sealed class InstantTimer : ITimer
        {
            public InstantTimer(TimerCallback callback, object? state)
            {
                callback(state);
            }

            public bool Change(TimeSpan dueTime, TimeSpan period) => false;

            public void Dispose() { }

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    /// <summary>
    /// Adds a user entity with the given properties to the database.
    /// </summary>
    /// <param name="factory">Kontextfabrik der Testdatenbank.</param>
    /// <param name="name">Name des anzulegenden Kontos beziehungsweise Benutzers.</param>
    /// <param name="isAdmin">Gibt an, ob der Benutzer Administratorrechte erhält.</param>
    /// <param name="preferredLanguage">Bevorzugte Sprache des Benutzers.</param>
    /// <param name="active">Gibt an, ob der Benutzer aktiv geschaltet wird.</param>
    /// <returns>Die neu persistierte Benutzerentität.</returns>
    internal static async Task<User> AddUserAsync(TestDbContextFactory factory, string name, bool isAdmin = false, string? preferredLanguage = null, bool active = true)
    {
        using var db = factory.CreateDbContext();
        var user = new User(name, "hash", isAdmin);
        if (preferredLanguage != null)
        {
            user.SetPreferredLanguage(preferredLanguage);
        }
        if (!active)
        {
            user.Deactivate();
        }
        db.Users.Add(user);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return user;
    }
}
