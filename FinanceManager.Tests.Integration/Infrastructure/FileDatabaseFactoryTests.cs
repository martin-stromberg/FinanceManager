using FinanceManager.Application;
using FinanceManager.Infrastructure;
using FinanceManager.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FinanceManager.Tests.Integration;

/// <summary>
/// Self-tests of the file-backed database mode of <see cref="TestWebApplicationFactory"/>:
/// an external write lock really blocks the host, data and the single bootstrap administrator
/// survive a restart against the same file, the preparation hook runs before the host start in
/// both file modes and every runner mode behaves as documented.
/// </summary>
public sealed class FileDatabaseFactoryTests
{
    private static async Task ExecuteSqlAsync(string databasePath, string sql, CancellationToken ct = default)
    {
        await using var connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task<long> ScalarLongAsync(string databasePath, string sql, CancellationToken ct = default)
    {
        await using var connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return (long)(await command.ExecuteScalarAsync(ct))!;
    }

    private static async Task<bool> WaitUntilAsync(Func<bool> condition, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (condition())
            {
                return true;
            }

            await Task.Delay(100);
        }

        return condition();
    }

    private static async Task WriteProbeThroughHostAsync(TestWebApplicationFactory factory, int id, CancellationToken ct)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.ExecuteSqlRawAsync(
            "CREATE TABLE IF NOT EXISTS write_probe (id INTEGER NOT NULL PRIMARY KEY);", ct);
        await db.Database.ExecuteSqlRawAsync(
            $"INSERT OR REPLACE INTO write_probe (id) VALUES ({id});", ct);
    }

    /// <summary>
    /// Verifies that an externally held SQLite write lock really blocks a write attempt of the
    /// host - proving the host works against the file and not an isolated in-memory database.
    /// </summary>
    /// <returns>The result.</returns>
    [Fact]
    public async Task Host_ShouldBeBlockedByWriteLock_WhenFileDatabaseIsUsed()
    {
        using var databaseFile = new TestDatabaseFile();
        using var factory = new TestWebApplicationFactory { DatabaseFile = databaseFile };
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        // Sanity probe: without a lock the host can write.
        await WriteProbeThroughHostAsync(factory, 1, ct);
        Assert.Equal(1L, await ScalarLongAsync(databaseFile.DatabasePath, "SELECT COUNT(*) FROM write_probe WHERE id = 1", ct));

        Task writeTask;
        var completedWhileLocked = false;
        Exception? writeFailure = null;
        await using (var writeLock = await SqliteWriteLock.AcquireAsync(databaseFile.DatabasePath, ct))
        {
            writeTask = WriteProbeThroughHostAsync(factory, 2, ct);

            // The write must not succeed while the external lock is held - whether the attempt
            // keeps retrying against the busy timeout or fails fast with SQLITE_BUSY, both prove
            // the lock blocks the host. Completion in a faulted state is a blocked write, too.
            completedWhileLocked = await Task.WhenAny(writeTask, Task.Delay(TimeSpan.FromSeconds(2), ct)) == writeTask;
            if (completedWhileLocked && writeTask.IsFaulted)
            {
                writeFailure = writeTask.Exception;
            }

            // Effect-based invariant: the row must not be written while the lock is held.
            Assert.Equal(0L, await ScalarLongAsync(databaseFile.DatabasePath, "SELECT COUNT(*) FROM write_probe WHERE id = 2", ct));
            Assert.True(!completedWhileLocked || writeTask.IsFaulted,
                "The host write succeeded although the external write lock was held.");
        }

        if (completedWhileLocked)
        {
            // The attempt failed fast (SQLITE_BUSY): after the release a fresh write must succeed.
            Assert.IsType<SqliteException>(writeFailure?.InnerException ?? writeFailure);
            await WriteProbeThroughHostAsync(factory, 2, ct);
        }
        else
        {
            // The attempt kept retrying: after the release the blocked write goes through
            // (busy timeout is 30 s).
            var finished = await Task.WhenAny(writeTask, Task.Delay(TimeSpan.FromSeconds(20), ct)) == writeTask;
            Assert.True(finished, "The host write did not complete after the write lock was released.");
            await writeTask;
        }

        Assert.Equal(1L, await ScalarLongAsync(databaseFile.DatabasePath, "SELECT COUNT(*) FROM write_probe WHERE id = 2", ct));
    }

    /// <summary>
    /// Verifies the restart scenario: data written by the first host survives and the second
    /// start with <see cref="TestWebApplicationFactory.UseExistingDatabase"/> neither deletes
    /// nor re-seeds - exactly one bootstrap administrator exists afterwards.
    /// </summary>
    /// <returns>The result.</returns>
    [Fact]
    public async Task Host_ShouldKeepDataAndSingleAdmin_WhenRestartedWithSameFile()
    {
        using var databaseFile = new TestDatabaseFile();
        var ct = TestContext.Current.CancellationToken;

        using (var factory1 = new TestWebApplicationFactory { DatabaseFile = databaseFile })
        {
            using var client1 = factory1.CreateClient();
            await WriteProbeThroughHostAsync(factory1, 42, ct);
            Assert.Equal(1L, await ScalarLongAsync(databaseFile.DatabasePath,
                $"SELECT COUNT(*) FROM AspNetUsers WHERE UserName = '{TestWebApplicationFactory.BootstrapAdminUsername}'", ct));
        }

        Assert.True(databaseFile.Exists, "The database file must survive the disposal of the first host.");

        using (var factory2 = new TestWebApplicationFactory { DatabaseFile = databaseFile, UseExistingDatabase = true })
        {
            using var client2 = factory2.CreateClient();
            var response = await client2.GetAsync("/api/health", ct);
            response.EnsureSuccessStatusCode();
        }

        Assert.Equal(1L, await ScalarLongAsync(databaseFile.DatabasePath, "SELECT COUNT(*) FROM write_probe WHERE id = 42", ct));
        Assert.Equal(1L, await ScalarLongAsync(databaseFile.DatabasePath,
            $"SELECT COUNT(*) FROM AspNetUsers WHERE UserName = '{TestWebApplicationFactory.BootstrapAdminUsername}'", ct));
    }

    /// <summary>
    /// Verifies that the preparation hook runs exactly once with the database file path before
    /// the host starts - in the fresh file mode after migration and seed, and in the existing
    /// database mode directly on the existing file.
    /// </summary>
    /// <param name="useExisting">Whether the existing-database mode is tested.</param>
    /// <returns>The result.</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PrepareDatabase_ShouldRunBeforeHostStart_WhenConfigured(bool useExisting)
    {
        using var databaseFile = new TestDatabaseFile();
        var ct = TestContext.Current.CancellationToken;
        var hookCalls = new List<string>();

        Task Hook(string path)
        {
            hookCalls.Add(path);
            return ExecuteSqlAsync(path, "CREATE TABLE IF NOT EXISTS hook_probe (id INTEGER NOT NULL PRIMARY KEY); INSERT OR REPLACE INTO hook_probe (id) VALUES (7);", ct);
        }

        if (useExisting)
        {
            // Prepare the file with a first host so the existing-database mode finds a migrated file.
            using (var factory1 = new TestWebApplicationFactory { DatabaseFile = databaseFile })
            {
                using var client1 = factory1.CreateClient();
            }

            Assert.True(databaseFile.Exists);
        }

        using (var factory = new TestWebApplicationFactory
        {
            DatabaseFile = databaseFile,
            UseExistingDatabase = useExisting,
            PrepareDatabase = Hook
        })
        {
            using var client = factory.CreateClient();

            // In the fresh file mode the hook runs after migration and seed, so the identity
            // tables must already exist when it executes.
            if (!useExisting)
            {
                Assert.Equal(1L, await ScalarLongAsync(databaseFile.DatabasePath, "SELECT COUNT(*) FROM hook_probe WHERE id = 7", ct));
            }
        }

        Assert.Single(hookCalls);
        Assert.Equal(databaseFile.DatabasePath, hookCalls[0]);
        Assert.Equal(1L, await ScalarLongAsync(databaseFile.DatabasePath, "SELECT COUNT(*) FROM hook_probe WHERE id = 7", ct));
    }

    /// <summary>
    /// Recording executor observing task execution without interference. The production
    /// executor of the same type is removed in the service overrides of the runner-mode test,
    /// because the runner selects the first registered executor of a type.
    /// </summary>
    private sealed class RecordingExecutor : IBackgroundTaskExecutor
    {
        private int _executionCount;

        public BackgroundTaskType Type => BackgroundTaskType.AccountReconciliation;

        public int ExecutionCount => Volatile.Read(ref _executionCount);

        public Task ExecuteAsync(BackgroundTaskContext context, CancellationToken ct)
        {
            Interlocked.Increment(ref _executionCount);
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Verifies every runner mode: Disabled never executes, Automatic executes with the host
    /// start, Manual executes only after <see cref="TestWebApplicationFactory.StartBackgroundTaskRunnerAsync"/>.
    /// </summary>
    /// <param name="mode">The runner mode under test.</param>
    /// <returns>The result.</returns>
    [Theory]
    [InlineData(BackgroundTaskRunnerMode.Disabled)]
    [InlineData(BackgroundTaskRunnerMode.Automatic)]
    [InlineData(BackgroundTaskRunnerMode.Manual)]
    public async Task BackgroundTaskRunner_ShouldFollowMode_WhenConfigured(BackgroundTaskRunnerMode mode)
    {
        using var databaseFile = new TestDatabaseFile();
        var executor = new RecordingExecutor();
        using var factory = new TestWebApplicationFactory
        {
            DatabaseFile = databaseFile,
            RunnerMode = mode,
            ServiceOverrides = services =>
            {
                // the runner picks the first registered executor of a type; the production
                // reconciliation executor must yield to the recording one for this observation
                foreach (var descriptor in services.Where(d =>
                             d.ServiceType == typeof(IBackgroundTaskExecutor)
                             && d.ImplementationType == typeof(FinanceManager.Web.Services.Accounts.AccountReconciliationTaskExecutor)).ToList())
                {
                    services.Remove(descriptor);
                }

                services.AddSingleton<IBackgroundTaskExecutor>(executor);
            }
        };
        using var client = factory.CreateClient();

        var manager = factory.Services.GetRequiredService<IBackgroundTaskManager>();
        manager.Enqueue(BackgroundTaskType.AccountReconciliation, Guid.NewGuid(), allowDuplicate: true);

        switch (mode)
        {
            case BackgroundTaskRunnerMode.Disabled:
                var executedWhenDisabled = await WaitUntilAsync(() => executor.ExecutionCount > 0, TimeSpan.FromSeconds(2));
                Assert.False(executedWhenDisabled, "The runner executed a task although the mode is Disabled.");
                break;

            case BackgroundTaskRunnerMode.Automatic:
                var executedAutomatically = await WaitUntilAsync(() => executor.ExecutionCount > 0, TimeSpan.FromSeconds(10));
                Assert.True(executedAutomatically, "The runner did not execute the task although the mode is Automatic.");
                break;

            case BackgroundTaskRunnerMode.Manual:
                var executedBeforeStart = await WaitUntilAsync(() => executor.ExecutionCount > 0, TimeSpan.FromSeconds(2));
                Assert.False(executedBeforeStart, "The runner executed a task before it was started manually.");

                await factory.StartBackgroundTaskRunnerAsync(TestContext.Current.CancellationToken);
                var executedAfterStart = await WaitUntilAsync(() => executor.ExecutionCount > 0, TimeSpan.FromSeconds(10));
                Assert.True(executedAfterStart, "The runner did not execute the task after the manual start.");
                break;
        }
    }
}
