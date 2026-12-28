using System.Data.Common;
using FinanceManager.Application.Attachments;
using FinanceManager.Application.Mcp;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Attachments;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Mcp;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Statements;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Aggregates;
using FinanceManager.Infrastructure.Mcp;
using FinanceManager.Infrastructure.Statements;
using FinanceManager.Infrastructure.Statements.Files;
using FinanceManager.Shared.Dtos.Attachments;
using FinanceManager.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Relational regression tests for the interaction between the durable draft booking guard and
/// caller-staged audit records in the shared booking unit of work.
/// </summary>
public sealed class StatementDraftBookingTests_AuditAtomicity
{
    private sealed class StubStatementFileFactory : IStatementFileFactory
    {
        public IStatementFile? Load(string fileName, byte[] fileBytes) => null;
    }

    private sealed record SeedData(Guid OwnerUserId, Guid AccountId, Guid ContactId, Guid DraftId, Guid EntryId);

    private sealed class TestAppDbContextFactory(bool failGuardDeletes = false) : IDbContextFactory<AppDbContext>
    {
        private readonly bool _failGuardDeletes = failGuardDeletes;

        public string ConnectionString { get; init; } = string.Empty;

        public AppDbContext CreateDbContext()
        {
            var builder = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(ConnectionString);
            if (_failGuardDeletes)
            {
                builder.AddInterceptors(new ThrowOnGuardDeleteInterceptor());
            }
            return new AppDbContext(builder.Options);
        }

        public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(CreateDbContext());
    }

    private sealed class ThrowOnGuardDeleteInterceptor : DbCommandInterceptor
    {
        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("StatementDraftBookingGuards", StringComparison.OrdinalIgnoreCase)
                && command.CommandText.Contains("DELETE", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Controlled guard release failure.");
            }
            return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    /// <summary>
    /// Ensures that a caller-staged audit entry is not persisted when draft validation fails before the first business write.
    /// </summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Fact]
    public async Task BookAsync_ShouldNotPersistStagedAudit_WhenValidationFails()
    {
        var ct = TestContext.Current.CancellationToken;
        var connectionString = CreateConnectionString(out var databasePath);
        try
        {
            var seed = await InitializeAndSeedAsync(connectionString, markEntryAccounted: false, ct);
            await using var db = CreateDbContext(connectionString);
            var staged = await StageDraftBookedAuditAsync(db, seed, ct);
            var factory = new TestAppDbContextFactory { ConnectionString = connectionString };
            var sut = CreateService(db, factory);

            var result = await sut.BookAsync(seed.DraftId, seed.EntryId, seed.OwnerUserId, forceWarnings: false, ct);

            Assert.False(result.Success);
            DiscardStagedAudit(db, staged);
            await using var verifyDb = CreateDbContext(connectionString);
            Assert.Equal(0, await CountDraftBookedAuditEntriesAsync(verifyDb, seed, ct));
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
        }
    }

    /// <summary>
    /// Ensures that a caller-staged audit entry rolls back with the business data when the controlled booking fails inside the transaction.
    /// </summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Fact]
    public async Task BookAsync_ShouldNotPersistStagedAudit_WhenBookingRollsBack()
    {
        var ct = TestContext.Current.CancellationToken;
        var connectionString = CreateConnectionString(out var databasePath);
        try
        {
            var seed = await InitializeAndSeedAsync(connectionString, markEntryAccounted: true, ct);
            await using var db = CreateDbContext(connectionString);
            var staged = await StageDraftBookedAuditAsync(db, seed, ct);
            var factory = new TestAppDbContextFactory { ConnectionString = connectionString };
            var sut = CreateService(db, factory, CreateFailingAttachmentService());
            var caught = await Record.ExceptionAsync(
                () => sut.BookAsync(seed.DraftId, seed.EntryId, seed.OwnerUserId, forceWarnings: false, ct));
            DiscardStagedAudit(db, staged);

            Assert.IsType<InvalidOperationException>(caught);
            await using var verifyDb = CreateDbContext(connectionString);
            Assert.Equal(0, await CountDraftBookedAuditEntriesAsync(verifyDb, seed, ct));
            Assert.Equal(0, await verifyDb.Postings.CountAsync(p => p.AccountId == seed.AccountId && p.Subject == "AuditAtomicity", ct));
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
        }
    }

    /// <summary>
    /// Ensures that a controlled guard-release failure after the commit does not replace the successful booking result or undo the committed booking.
    /// </summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Fact]
    public async Task BookAsync_ShouldKeepCommittedBookingResult_WhenGuardReleaseFails()
    {
        var ct = TestContext.Current.CancellationToken;
        var connectionString = CreateConnectionString(out var databasePath);
        try
        {
            var seed = await InitializeAndSeedAsync(connectionString, markEntryAccounted: true, ct);
            await using var db = CreateDbContext(connectionString);
            await StageDraftBookedAuditAsync(db, seed, ct);
            var factory = new TestAppDbContextFactory(failGuardDeletes: true) { ConnectionString = connectionString };
            var sut = CreateService(db, factory);

            var result = await sut.BookAsync(seed.DraftId, seed.EntryId, seed.OwnerUserId, forceWarnings: false, ct);

            Assert.True(result.Success);
            await using var verifyDb = CreateDbContext(connectionString);
            Assert.Equal(1, await CountDraftBookedAuditEntriesAsync(verifyDb, seed, ct));
            Assert.Equal(1, await verifyDb.Postings.CountAsync(p => p.AccountId == seed.AccountId && p.Subject == "AuditAtomicity", ct));
            Assert.Equal(1, await verifyDb.StatementDraftBookingGuards.CountAsync(g => g.OwnerUserId == seed.OwnerUserId && g.DraftId == seed.DraftId, ct));
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
        }
    }

    private static StatementDraftService CreateService(
        AppDbContext db,
        IDbContextFactory<AppDbContext> dbContextFactory,
        IAttachmentService? attachmentService = null)
    {
        return new StatementDraftService(
            db,
            new PostingAggregateService(db),
            new StubAccountService(),
            new StubStatementFileFactory(),
            readers: null,
            logger: NullLogger<StatementDraftService>.Instance,
            attachments: attachmentService,
            dbContextFactory: dbContextFactory);
    }

    private static IAttachmentService CreateFailingAttachmentService()
    {
        var attachments = new Mock<IAttachmentService>();
        attachments.Setup(a => a.ListAsync(
                It.IsAny<Guid>(),
                It.IsAny<AttachmentEntityKind>(),
                It.IsAny<Guid>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Guid?>(),
                It.IsAny<bool?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<AttachmentDto>());
        attachments.Setup(a => a.ReassignAsync(
                It.IsAny<AttachmentEntityKind>(),
                It.IsAny<Guid>(),
                It.IsAny<AttachmentEntityKind>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Controlled attachment reassign failure."));
        return attachments.Object;
    }

    private static string CreateConnectionString(out string databasePath)
    {
        databasePath = Path.Combine(Path.GetTempPath(), $"fm-audit-atomicity-{Guid.NewGuid():N}.db");
        return $"Data Source={databasePath};Pooling=False";
    }

    private static AppDbContext CreateDbContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connectionString)
            .Options;
        return new AppDbContext(options);
    }

    private static async Task<SeedData> InitializeAndSeedAsync(string connectionString, bool markEntryAccounted, CancellationToken ct)
    {
        await using var db = CreateDbContext(connectionString);
        await db.Database.EnsureCreatedAsync(ct);
        var owner = new User("auditatomicity", "pw", true);
        db.Users.Add(owner);
        await db.SaveChangesAsync(ct);
        var bankContact = new Contact(owner.Id, "Bank", ContactType.Bank, null);
        var receiver = new Contact(owner.Id, "Receiver", ContactType.Person, null);
        var self = new Contact(owner.Id, "Self", ContactType.Self, null);
        db.Contacts.AddRange(bankContact, receiver, self);
        await db.SaveChangesAsync(ct);
        var account = new Account(owner.Id, AccountType.Giro, "Giro", null, bankContact.Id);
        db.Accounts.Add(account);
        await db.SaveChangesAsync(ct);
        var draft = new StatementDraft(owner.Id, "audit.csv", "", "");
        draft.SetDetectedAccount(account.Id);
        var bookingDate = new DateTime(2025, 1, 3);
        var entry = draft.AddEntry(bookingDate, 42m, "AuditAtomicity", "Receiver", bookingDate, "EUR", null, false);
        db.Entry(entry).State = EntityState.Added;
        if (markEntryAccounted)
        {
            entry.MarkAccounted(receiver.Id);
        }
        db.StatementDrafts.Add(draft);
        db.Entry(entry).State = EntityState.Added;
        await db.SaveChangesAsync(ct);
        return new SeedData(owner.Id, account.Id, receiver.Id, draft.Id, entry.Id);
    }

    private static async Task<McpAuditEntry> StageDraftBookedAuditAsync(AppDbContext db, SeedData seed, CancellationToken ct)
    {
        var writer = new McpAuditWriter(db, NullLogger<McpAuditWriter>.Instance);
        var staged = await writer.StageAsync(new McpAuditWriteRequest(
            McpAuditCategory.DataChange,
            "DraftBooked",
            "Success",
            OwnerUserId: seed.OwnerUserId,
            ToolName: "fm_statement_draft_book",
            CatalogVersion: "katalog-v5",
            Context: "McpEndpoint",
            CorrelationId: Guid.NewGuid(),
            AffectedCount: 1,
            PayloadJson: "{\"draftId\":\"" + seed.DraftId + "\"}",
            Changes: new[]
            {
                new McpAuditFieldChange("StatementDraft", seed.DraftId, "Status", "Draft", "Booked")
            }), ct);
        Assert.NotNull(staged);
        return staged;
    }

    private static void DiscardStagedAudit(AppDbContext db, McpAuditEntry staged)
    {
        foreach (var change in staged.Changes.ToList())
        {
            db.Entry(change).State = EntityState.Detached;
        }
        db.Entry(staged).State = EntityState.Detached;
    }

    private static async Task<int> CountDraftBookedAuditEntriesAsync(AppDbContext db, SeedData seed, CancellationToken ct)
    {
        return await db.McpAuditEntries.CountAsync(
            e => e.OwnerUserId == seed.OwnerUserId && e.EventType == "DraftBooked" && e.ToolName == "fm_statement_draft_book",
            ct);
    }

    private static void DeleteDatabaseFiles(string databasePath)
    {
        foreach (var path in new[] { databasePath, databasePath + "-wal", databasePath + "-shm" })
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
