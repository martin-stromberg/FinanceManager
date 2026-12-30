using FinanceManager.Application;
using FinanceManager.Application.Accounts;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Setup;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace FinanceManager.Tests.Infrastructure.Setup;

/// <summary>
/// Covers the startup integration of the one-time account reconciliation in the post-migration
/// patcher: bootstrap first, continuation of unfinished runs before the legacy Valuta rebuild check,
/// and the refined rebuild condition for non-bank aggregates.
/// </summary>
public sealed class SchemaPatcherReconciliationTests
{
    private static AppDbContext CreateDb(out SqliteConnection connection)
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    private static BackgroundTaskInfo TaskInfo(BackgroundTaskType type, Guid userId)
        => new(Guid.NewGuid(), type, userId, DateTime.UtcNow, BackgroundTaskStatus.Queued,
            null, null, null, 0, 0, null, null, null, null, null, null, null);

    private static User AddUser(AppDbContext db, string name)
    {
        var user = new User(name, "test-password-hash") { Id = Guid.NewGuid() };
        db.Users.Add(user);
        return user;
    }

    /// <summary>
    /// The durable bootstrap does not depend on the background queue. A minimal host without a
    /// task manager still attempts it, because the next maintenance operation must not inherit a
    /// silently missing baseline.
    /// </summary>
    [Fact]
    public async Task RunPostMigrationPatches_ShouldRunBootstrap_WhenTaskManagerIsMissing()
    {
        await using var db = CreateDb(out var connection);
        await using (connection)
        {
            var baseline = new Mock<IAccountReconciliationBaselineService>();
            baseline.Setup(b => b.EnsureBootstrapAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            var services = new ServiceCollection()
                .AddSingleton(baseline.Object)
                .BuildServiceProvider();

            SchemaPatcher.RunPostMigrationPatches(services, db, NullLogger.Instance);

            baseline.Verify(b => b.EnsureBootstrapAsync(It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    /// <summary>
    /// Open runs are enqueued before the aggregate rebuild decision and completed runs are not
    /// enqueued again. The bootstrap call precedes both queue operations.
    /// </summary>
    [Fact]
    public async Task RunPostMigrationPatches_ShouldEnqueueReconciliationFirst_WhenRebuildIsRequired()
    {
        await using var db = CreateDb(out var connection);
        await using (connection)
        {
            var openUser = AddUser(db, "open-user");
            var completedUser = AddUser(db, "completed-user");
            var openRun = new AccountReconciliationRun(openUser.Id);
            var completedRun = new AccountReconciliationRun(completedUser.Id);
            completedRun.Complete(0, 0, 0, 0);
            db.AccountReconciliationRuns.AddRange(openRun, completedRun);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);

            var calls = new List<string>();
            var baseline = new Mock<IAccountReconciliationBaselineService>();
            baseline.Setup(b => b.EnsureBootstrapAsync(It.IsAny<CancellationToken>()))
                .Callback(() => calls.Add("bootstrap"))
                .Returns(Task.CompletedTask);

            var taskManager = new Mock<IBackgroundTaskManager>();
            taskManager.Setup(t => t.Enqueue(It.IsAny<BackgroundTaskType>(), It.IsAny<Guid>(), It.IsAny<object?>(), It.IsAny<bool>()))
                .Returns((BackgroundTaskType type, Guid userId, object? payload, bool allowDuplicate) =>
                {
                    calls.Add($"{type}:{userId}");
                    return TaskInfo(type, userId);
                });

            var services = new ServiceCollection()
                .AddSingleton(baseline.Object)
                .AddSingleton(taskManager.Object)
                .BuildServiceProvider();

            SchemaPatcher.RunPostMigrationPatches(services, db, NullLogger.Instance);

            var reconciliationCall = $"{BackgroundTaskType.AccountReconciliation}:{openUser.Id}";
            var rebuildCall = $"{BackgroundTaskType.RebuildAggregates}:{openUser.Id}";
            Assert.Equal("bootstrap", calls[0]);
            Assert.Contains(reconciliationCall, calls);
            Assert.Contains(rebuildCall, calls);
            Assert.True(calls.IndexOf(reconciliationCall) < calls.IndexOf(rebuildCall),
                $"Reconciliation must be enqueued before the rebuild. Calls: {string.Join(", ", calls)}");
            Assert.DoesNotContain($"{BackgroundTaskType.AccountReconciliation}:{completedUser.Id}", calls);
        }
    }

    /// <summary>
    /// A bank-only Valuta aggregate does not satisfy the rebuild condition when non-bank postings
    /// exist, because contact, savings-plan and security Valuta aggregates would otherwise never be built.
    /// </summary>
    [Fact]
    public async Task RunPostMigrationPatches_ShouldEnqueueRebuild_WhenOnlyBankValutaAggregatesExist()
    {
        await using var db = CreateDb(out var connection);
        await using (connection)
        {
            var user = AddUser(db, "valuta-user");
            var contact = new Contact(user.Id, "Kontakt", ContactType.Person, null);
            db.Contacts.Add(contact);
            db.PostingAggregates.Add(new PostingAggregate(
                PostingKind.Bank,
                Guid.NewGuid(),
                null,
                null,
                null,
                new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                AggregatePeriod.Month,
                dateKind: AggregateDateKind.Valuta));
            db.Postings.Add(new FinanceManager.Domain.Postings.Posting(
                Guid.NewGuid(),
                PostingKind.Contact,
                null,
                contact.Id,
                null,
                null,
                new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
                12.34m));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);

            var baseline = new Mock<IAccountReconciliationBaselineService>();
            baseline.Setup(b => b.EnsureBootstrapAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            var taskManager = new Mock<IBackgroundTaskManager>();
            taskManager.Setup(t => t.Enqueue(It.IsAny<BackgroundTaskType>(), It.IsAny<Guid>(), It.IsAny<object?>(), It.IsAny<bool>()))
                .Returns((BackgroundTaskType type, Guid userId, object? payload, bool allowDuplicate) => TaskInfo(type, userId));
            var services = new ServiceCollection()
                .AddSingleton(baseline.Object)
                .AddSingleton(taskManager.Object)
                .BuildServiceProvider();

            SchemaPatcher.RunPostMigrationPatches(services, db, NullLogger.Instance);

            taskManager.Verify(t => t.Enqueue(BackgroundTaskType.RebuildAggregates, user.Id, null, false), Times.Once);
        }
    }

    /// <summary>
    /// The inverse boundary of the refined condition: when non-bank Valuta aggregates exist, the
    /// legacy rebuild trigger remains silent.
    /// </summary>
    [Fact]
    public async Task RunPostMigrationPatches_ShouldNotEnqueueRebuild_WhenNonBankValutaAggregatesExist()
    {
        await using var db = CreateDb(out var connection);
        await using (connection)
        {
            var user = AddUser(db, "complete-valuta-user");
            var contact = new Contact(user.Id, "Kontakt", ContactType.Person, null);
            db.Contacts.Add(contact);
            db.PostingAggregates.Add(new PostingAggregate(
                PostingKind.Contact,
                null,
                contact.Id,
                null,
                null,
                new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                AggregatePeriod.Month,
                dateKind: AggregateDateKind.Valuta));
            db.Postings.Add(new FinanceManager.Domain.Postings.Posting(
                Guid.NewGuid(),
                PostingKind.Contact,
                null,
                contact.Id,
                null,
                null,
                new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
                12.34m));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);

            var baseline = new Mock<IAccountReconciliationBaselineService>();
            baseline.Setup(b => b.EnsureBootstrapAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            var taskManager = new Mock<IBackgroundTaskManager>();
            taskManager.Setup(t => t.Enqueue(It.IsAny<BackgroundTaskType>(), It.IsAny<Guid>(), It.IsAny<object?>(), It.IsAny<bool>()))
                .Returns((BackgroundTaskType type, Guid userId, object? payload, bool allowDuplicate) => TaskInfo(type, userId));
            var services = new ServiceCollection()
                .AddSingleton(baseline.Object)
                .AddSingleton(taskManager.Object)
                .BuildServiceProvider();

            SchemaPatcher.RunPostMigrationPatches(services, db, NullLogger.Instance);

            taskManager.Verify(t => t.Enqueue(BackgroundTaskType.RebuildAggregates, It.IsAny<Guid>(), It.IsAny<object?>(), It.IsAny<bool>()), Times.Never);
        }
    }
}
