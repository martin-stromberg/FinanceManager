using System.Text;
using System.Text.Json;
using FinanceManager.Application.Aggregates;
using FinanceManager.Application.Statements;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Backups;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace FinanceManager.Tests.Infrastructure;

/// <summary>
/// Covers backup/restore of posting-to-posting references: reversal links, split-parent links
/// and self-transfer links must follow the newly imported posting ids.
/// </summary>
public sealed class PostingReferenceBackupRestoreTests
{
    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";
        public string ApplicationName { get; set; } = "FinanceManager.Tests";
        public string ContentRootPath { get; set; } = string.Empty;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }

    private static AppDbContext CreateDb(out SqliteConnection conn)
    {
        conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    private static BackupService CreateBackupService(AppDbContext db, string tempDir)
    {
        var backupsDir = Path.Combine(tempDir, "backups");
        Directory.CreateDirectory(backupsDir);
        var env = new TestHostEnvironment { ContentRootPath = tempDir };
        var services = new ServiceCollection().BuildServiceProvider();
        return new BackupService(db, env, NullLogger<BackupService>.Instance, services);
    }

    private static global::SetupImportService CreateImportService(AppDbContext db)
    {
        var aggregateMock = new Mock<IPostingAggregateService>();
        aggregateMock
            .Setup(x => x.RebuildForUserAsync(It.IsAny<Guid>(), It.IsAny<Action<int, int>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var statementDraftMock = new Mock<IStatementDraftService>();
        return new global::SetupImportService(db, statementDraftMock.Object, aggregateMock.Object, NullLogger<global::SetupImportService>.Instance);
    }

    private static async Task<string> ReadBackupNdjsonAsync(AppDbContext db, BackupService svc, Guid userId, string tempDir)
    {
        var dto = await svc.CreateAsync(userId, ct: CancellationToken.None);
        var rec = db.Backups.Single(b => b.Id == dto.Id);
        var full = Path.Combine(tempDir, "backups", userId.ToString("N"), rec.StoragePath);
        using var fs = File.OpenRead(full);
        using var zip = new System.IO.Compression.ZipArchive(fs, System.IO.Compression.ZipArchiveMode.Read, leaveOpen: false);
        var entry = zip.Entries[0];
        using var es = entry.Open();
        using var ms = new MemoryStream();
        es.CopyTo(ms);
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    /// <summary>A full backup/restore round trip of a reversed posting group keeps reversal, parent and transfer links attached to the remapped postings.</summary>
    [Fact]
    public async Task RoundTrip_ReversedPostingGroup_RemapsPostingReferences()
    {
        // Arrange
        await using var db = CreateDb(out var conn);
        var userId = Guid.NewGuid();
        var bookingDate = new DateTime(2025, 5, 1, 0, 0, 0, DateTimeKind.Utc);
        var contact = new Contact(userId, "Kontakt A", ContactType.Person, null);
        var account = new Account(userId, AccountType.Giro, "Giro", "DE001", contact.Id);

        var parentGroupId = Guid.NewGuid();
        var parentBank = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, bookingDate, -200m, "Parent Bank", null, null, null);
        parentBank.SetGroup(parentGroupId);
        var parentContact = new Posting(Guid.NewGuid(), PostingKind.Contact, null, contact.Id, null, null, bookingDate, -200m, "Parent Contact", null, null, null);
        parentContact.SetGroup(parentGroupId);

        var originalGroupId = Guid.NewGuid();
        var reversalGroupId = Guid.NewGuid();
        var originalBank = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, bookingDate.AddDays(1), -100m, "Child Bank", null, null, null);
        originalBank.SetGroup(originalGroupId);
        originalBank.SetParent(parentBank.Id);
        var originalContact = new Posting(Guid.NewGuid(), PostingKind.Contact, null, contact.Id, null, null, bookingDate.AddDays(1), -100m, "Child Contact", null, null, null);
        originalContact.SetGroup(originalGroupId);
        originalContact.SetParent(parentContact.Id);

        var reversalBank = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, bookingDate.AddDays(1), 100m, "REVERSAL: Child Bank", null, null, null);
        reversalBank.SetGroup(reversalGroupId);
        reversalBank.SetReversalFor(originalBank);
        var reversalContact = new Posting(Guid.NewGuid(), PostingKind.Contact, null, contact.Id, null, null, bookingDate.AddDays(1), 100m, "REVERSAL: Child Contact", null, null, null);
        reversalContact.SetGroup(reversalGroupId);
        reversalContact.SetReversalFor(originalContact);
        originalBank.SetReversedBy(reversalBank, userId);
        originalContact.SetReversedBy(reversalContact, userId);

        var transferOut = new Posting(Guid.NewGuid(), PostingKind.Contact, null, contact.Id, null, null, bookingDate.AddDays(2), -50m, "Transfer", null, null, null);
        var transferIn = new Posting(Guid.NewGuid(), PostingKind.Contact, null, contact.Id, null, null, bookingDate.AddDays(2), 50m, "Transfer", null, null, null);
        transferOut.SetLinkedPosting(transferIn.Id);
        transferIn.SetLinkedPosting(transferOut.Id);

        db.Contacts.Add(contact);
        db.Accounts.Add(account);
        db.Postings.AddRange(parentBank, parentContact, originalBank, originalContact, reversalBank, reversalContact, transferOut, transferIn);
        await db.SaveChangesAsync(CancellationToken.None);

        var backupIds = new
        {
            ParentBank = parentBank.Id,
            ParentContact = parentContact.Id,
            OriginalBank = originalBank.Id,
            OriginalContact = originalContact.Id,
            ReversalBank = reversalBank.Id,
            ReversalContact = reversalContact.Id,
            TransferOut = transferOut.Id,
            TransferIn = transferIn.Id,
            OriginalGroupId = originalGroupId,
            ReversalGroupId = reversalGroupId
        };
        db.ChangeTracker.Clear();

        var temp = Path.Combine(Path.GetTempPath(), "fmtests", Guid.NewGuid().ToString());
        try
        {
            var backupService = CreateBackupService(db, temp);
            var ndjson = await ReadBackupNdjsonAsync(db, backupService, userId, temp);
            db.ChangeTracker.Clear();

            // Act
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(ndjson));
            var importer = CreateImportService(db);
            await importer.ImportAsync(userId, stream, replaceExisting: true, CancellationToken.None);
            db.ChangeTracker.Clear();

            // Assert
            var restoredParentBank = await db.Postings.SingleAsync(p => p.Subject == "Parent Bank", CancellationToken.None);
            var restoredParentContact = await db.Postings.SingleAsync(p => p.Subject == "Parent Contact", CancellationToken.None);
            var restoredOriginalBank = await db.Postings.SingleAsync(p => p.Subject == "Child Bank", CancellationToken.None);
            var restoredOriginalContact = await db.Postings.SingleAsync(p => p.Subject == "Child Contact", CancellationToken.None);
            var restoredReversalBank = await db.Postings.SingleAsync(p => p.Subject == "REVERSAL: Child Bank", CancellationToken.None);
            var restoredReversalContact = await db.Postings.SingleAsync(p => p.Subject == "REVERSAL: Child Contact", CancellationToken.None);
            var restoredTransfers = await db.Postings.Where(p => p.Subject == "Transfer").OrderBy(p => p.Amount).ToListAsync(CancellationToken.None);
            var restoredTransferIn = restoredTransfers.Single(p => p.Amount > 0m);
            var restoredTransferOut = restoredTransfers.Single(p => p.Amount < 0m);

            Assert.NotEqual(backupIds.OriginalBank, restoredOriginalBank.Id);
            Assert.NotEqual(backupIds.ReversalBank, restoredReversalBank.Id);
            Assert.Equal(restoredReversalBank.Id, restoredOriginalBank.ReversedByPostingId);
            Assert.Equal(restoredOriginalBank.Id, restoredReversalBank.ReversalForPostingId);
            Assert.Equal(restoredReversalContact.Id, restoredOriginalContact.ReversedByPostingId);
            Assert.Equal(restoredOriginalContact.Id, restoredReversalContact.ReversalForPostingId);

            Assert.Equal(restoredParentBank.Id, restoredOriginalBank.ParentId);
            Assert.Equal(restoredParentContact.Id, restoredOriginalContact.ParentId);
            Assert.Equal(restoredTransferIn.Id, restoredTransferOut.LinkedPostingId);
            Assert.Equal(restoredTransferOut.Id, restoredTransferIn.LinkedPostingId);

            Assert.Equal(restoredOriginalBank.GroupId, restoredOriginalContact.GroupId);
            Assert.Equal(restoredReversalBank.GroupId, restoredReversalContact.GroupId);
            Assert.NotEqual(restoredOriginalBank.GroupId, restoredReversalBank.GroupId);
            Assert.NotEqual(backupIds.OriginalGroupId, restoredOriginalBank.GroupId);
            Assert.NotEqual(backupIds.ReversalGroupId, restoredReversalBank.GroupId);
        }
        finally
        {
            try { Directory.Delete(temp, true); } catch { /* best effort cleanup */ }
            conn.Dispose();
        }
    }

    /// <summary>Posting references that cannot be resolved inside the imported backup are cleared instead of pointing at foreign or non-existent ids.</summary>
    [Fact]
    public async Task ImportAsync_UnresolvablePostingReferences_AreCleared()
    {
        // Arrange
        await using var db = CreateDb(out var conn);
        try
        {
            var userId = Guid.NewGuid();
            var contactId = Guid.NewGuid();
            var missingPostingId = Guid.NewGuid();

            Posting.PostingBackupDto CreatePosting(Guid? reversedBy, Guid? reversalFor, Guid? parent, Guid? linked)
                => new(Guid.NewGuid(), Guid.NewGuid(), PostingKind.Contact, null, contactId, null, null,
                    new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc),
                    100m, null, "Posting", null, null, null, null, null, parent, linked, reversedBy, reversalFor, null, null, false, null, null);

            var data = new
            {
                Contacts = new[]
                {
                    new Contact.ContactBackupDto(contactId, userId, "Kontakt A", ContactType.Person, null, null, false, null)
                },
                Postings = new[]
                {
                    CreatePosting(missingPostingId, null, null, null),
                    CreatePosting(null, missingPostingId, null, null),
                    CreatePosting(null, null, missingPostingId, null),
                    CreatePosting(null, null, null, missingPostingId)
                }
            };
            var payload = "{\"Type\":\"Backup\",\"Version\":3}\n" + JsonSerializer.Serialize(data);
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload));
            var importer = CreateImportService(db);

            // Act
            await importer.ImportAsync(userId, stream, replaceExisting: false, CancellationToken.None);

            // Assert
            var postings = await db.Postings.ToListAsync(CancellationToken.None);
            Assert.Equal(4, postings.Count);
            Assert.All(postings, p =>
            {
                Assert.Null(p.ReversedByPostingId);
                Assert.Null(p.ReversalForPostingId);
                Assert.Null(p.ParentId);
                Assert.Null(p.LinkedPostingId);
            });
        }
        finally
        {
            conn.Dispose();
        }
    }

    /// <summary>A full backup/restore round trip of a statement-entry-backed posting remaps the posting's
    /// SourceId to the newly imported statement entry — the backup entry id must not survive, otherwise the
    /// restored posting would reference a non-existent statement entry row.</summary>
    [Fact]
    public async Task RoundTrip_StatementEntryBackedPosting_RemapsSourceIdToRestoredEntry()
    {
        // Arrange
        await using var db = CreateDb(out var conn);
        var userId = Guid.NewGuid();
        var bookingDate = new DateTime(2025, 5, 1, 0, 0, 0, DateTimeKind.Utc);
        var contact = new Contact(userId, "Bankkontakt", ContactType.Person, null);
        var account = new Account(userId, AccountType.Giro, "Giro", "DE001", contact.Id);
        var import = new FinanceManager.Domain.Statements.StatementImport(account.Id, FinanceManager.Shared.Dtos.Statements.ImportFormat.Csv, "kontoauszug.csv");
        var entry = new FinanceManager.Domain.Statements.StatementEntry(import.Id, bookingDate, -42.17m, "Miete", "raw-hash-1", "Vermieter", bookingDate, "EUR", "Beschreibung", false, false);
        // Bank postings created from statement entries carry the entry id as their SourceId.
        var posting = new Posting(entry.Id, PostingKind.Bank, account.Id, null, null, null, bookingDate, -42.17m, "Miete", "Vermieter", null, null);
        posting.SetGroup(Guid.NewGuid());

        db.Contacts.Add(contact);
        db.Accounts.Add(account);
        db.StatementImports.Add(import);
        db.StatementEntries.Add(entry);
        db.Postings.Add(posting);
        await db.SaveChangesAsync(CancellationToken.None);
        var backupEntryId = entry.Id;
        var backupPostingId = posting.Id;
        db.ChangeTracker.Clear();

        var temp = Path.Combine(Path.GetTempPath(), "fmtests", Guid.NewGuid().ToString());
        try
        {
            var backupService = CreateBackupService(db, temp);
            var ndjson = await ReadBackupNdjsonAsync(db, backupService, userId, temp);
            db.ChangeTracker.Clear();

            // Act
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(ndjson));
            var importer = CreateImportService(db);
            await importer.ImportAsync(userId, stream, replaceExisting: true, CancellationToken.None);
            db.ChangeTracker.Clear();

            // Assert
            var restoredEntry = await db.StatementEntries.SingleAsync(e => e.RawHash == "raw-hash-1", CancellationToken.None);
            var restoredPosting = await db.Postings.SingleAsync(p => p.Subject == "Miete", CancellationToken.None);
            Assert.NotEqual(backupEntryId, restoredEntry.Id);
            Assert.NotEqual(backupPostingId, restoredPosting.Id);
            Assert.Equal(restoredEntry.Id, restoredPosting.SourceId);
        }
        finally
        {
            try { Directory.Delete(temp, true); } catch { /* best effort cleanup */ }
            conn.Dispose();
        }
    }

    /// <summary>Merge import of a backup whose statement entry already exists in the importing user's
    /// own data (duplicate RawHash): the skipped backup entry is mapped onto the fachlich identical
    /// existing entry, so the posting SourceId keeps its statement-entry reference instead of being
    /// reset to a non-referential id.</summary>
    [Fact]
    public async Task ImportAsync_MergeImportWithOwnDuplicateRawHash_RemapsSourceIdToExistingEntry()
    {
        // Arrange
        await using var db = CreateDb(out var conn);
        try
        {
            var userId = Guid.NewGuid();
            var bookingDate = new DateTime(2025, 5, 1, 0, 0, 0, DateTimeKind.Utc);

            // Pre-seed an entry with the same RawHash so the backup entry is skipped during import.
            var seedContact = new Contact(userId, "Bank", ContactType.Person, null);
            var seedAccount = new Account(userId, AccountType.Giro, "Giro", "DE002", seedContact.Id);
            var seedImport = new FinanceManager.Domain.Statements.StatementImport(seedAccount.Id, FinanceManager.Shared.Dtos.Statements.ImportFormat.Csv, "vorhanden.csv");
            var seedEntry = new FinanceManager.Domain.Statements.StatementEntry(seedImport.Id, bookingDate, -42.17m, "Miete", "dup-hash", "Vermieter", bookingDate, "EUR", null, false, false);
            db.Contacts.Add(seedContact);
            db.Accounts.Add(seedAccount);
            db.StatementImports.Add(seedImport);
            db.StatementEntries.Add(seedEntry);
            await db.SaveChangesAsync(CancellationToken.None);

            var backupAccountId = Guid.NewGuid();
            var backupBankContactId = Guid.NewGuid();
            var backupImportId = Guid.NewGuid();
            var backupEntryId = Guid.NewGuid();
            var backupPostingId = Guid.NewGuid();
            var data = new
            {
                Contacts = new[]
                {
                    new Contact.ContactBackupDto(backupBankContactId, userId, "Bank", ContactType.Person, null, null, false, null)
                },
                Accounts = new[]
                {
                    new Account.AccountBackupDto(backupAccountId, userId, AccountType.Giro, "Giro Backup", "DE003", 0m, backupBankContactId, null, FinanceManager.Shared.Dtos.Accounts.SavingsPlanExpectation.None, bookingDate, null)
                },
                StatementImports = new[]
                {
                    new FinanceManager.Domain.Statements.StatementImport.StatementImportBackupDto(backupImportId, backupAccountId, FinanceManager.Shared.Dtos.Statements.ImportFormat.Csv, bookingDate, "backup.csv", 1, bookingDate, null)
                },
                StatementEntries = new[]
                {
                    new FinanceManager.Domain.Statements.StatementEntry.StatementEntryBackupDto(backupEntryId, backupImportId, bookingDate, bookingDate, -42.17m, "Miete", "dup-hash", "Vermieter", "EUR", null, false, false, null, null, null, FinanceManager.Domain.StatementEntryStatus.Booked)
                },
                Postings = new[]
                {
                    new Posting.PostingBackupDto(backupPostingId, backupEntryId, PostingKind.Bank, backupAccountId, null, null, null,
                        bookingDate, bookingDate, -42.17m, null, "Miete", "Vermieter", null, null, null, Guid.NewGuid(), null, null, null, null, null, null)
                }
            };
            var payload = "{\"Type\":\"Backup\",\"Version\":3}\n" + JsonSerializer.Serialize(data);
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload));
            var importer = CreateImportService(db);

            // Act
            await importer.ImportAsync(userId, stream, replaceExisting: false, CancellationToken.None);

            // Assert: exactly one entry exists (the pre-seeded one) — the backup entry was skipped.
            Assert.Equal(1, await db.StatementEntries.CountAsync(CancellationToken.None));
            var importedPosting = await db.Postings.SingleAsync(p => p.Subject == "Miete", CancellationToken.None);
            Assert.NotEqual(backupEntryId, importedPosting.SourceId);
            // The merge target is the existing own entry: the statement reference survives the merge import.
            Assert.Equal(seedEntry.Id, importedPosting.SourceId);
        }
        finally
        {
            conn.Dispose();
        }
    }

    /// <summary>A duplicate RawHash naming an entry of a different user must never be merged: the
    /// reference stays unresolvable and is reset to a non-referential id — no cross-tenant linkage.</summary>
    [Fact]
    public async Task ImportAsync_DuplicateRawHashOwnedByForeignUser_DoesNotMapToForeignEntry()
    {
        // Arrange
        await using var db = CreateDb(out var conn);
        try
        {
            var userId = Guid.NewGuid();
            var foreignUserId = Guid.NewGuid();
            var bookingDate = new DateTime(2025, 5, 1, 0, 0, 0, DateTimeKind.Utc);

            // Pre-seed an entry owned by a different user with the same RawHash.
            var seedContact = new Contact(foreignUserId, "Bank", ContactType.Person, null);
            var seedAccount = new Account(foreignUserId, AccountType.Giro, "Giro", "DE002", seedContact.Id);
            var seedImport = new FinanceManager.Domain.Statements.StatementImport(seedAccount.Id, FinanceManager.Shared.Dtos.Statements.ImportFormat.Csv, "vorhanden.csv");
            var seedEntry = new FinanceManager.Domain.Statements.StatementEntry(seedImport.Id, bookingDate, -42.17m, "Miete", "dup-hash-foreign", "Vermieter", bookingDate, "EUR", null, false, false);
            db.Contacts.Add(seedContact);
            db.Accounts.Add(seedAccount);
            db.StatementImports.Add(seedImport);
            db.StatementEntries.Add(seedEntry);
            await db.SaveChangesAsync(CancellationToken.None);

            var backupAccountId = Guid.NewGuid();
            var backupBankContactId = Guid.NewGuid();
            var backupImportId = Guid.NewGuid();
            var backupEntryId = Guid.NewGuid();
            var backupPostingId = Guid.NewGuid();
            var data = new
            {
                Contacts = new[]
                {
                    new Contact.ContactBackupDto(backupBankContactId, userId, "Bank", ContactType.Person, null, null, false, null)
                },
                Accounts = new[]
                {
                    new Account.AccountBackupDto(backupAccountId, userId, AccountType.Giro, "Giro Backup", "DE003", 0m, backupBankContactId, null, FinanceManager.Shared.Dtos.Accounts.SavingsPlanExpectation.None, bookingDate, null)
                },
                StatementImports = new[]
                {
                    new FinanceManager.Domain.Statements.StatementImport.StatementImportBackupDto(backupImportId, backupAccountId, FinanceManager.Shared.Dtos.Statements.ImportFormat.Csv, bookingDate, "backup.csv", 1, bookingDate, null)
                },
                StatementEntries = new[]
                {
                    new FinanceManager.Domain.Statements.StatementEntry.StatementEntryBackupDto(backupEntryId, backupImportId, bookingDate, bookingDate, -42.17m, "Miete", "dup-hash-foreign", "Vermieter", "EUR", null, false, false, null, null, null, FinanceManager.Domain.StatementEntryStatus.Booked)
                },
                Postings = new[]
                {
                    new Posting.PostingBackupDto(backupPostingId, backupEntryId, PostingKind.Bank, backupAccountId, null, null, null,
                        bookingDate, bookingDate, -42.17m, null, "Miete", "Vermieter", null, null, null, Guid.NewGuid(), null, null, null, null, null, null)
                }
            };
            var payload = "{\"Type\":\"Backup\",\"Version\":3}\n" + JsonSerializer.Serialize(data);
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload));
            var importer = CreateImportService(db);

            // Act
            await importer.ImportAsync(userId, stream, replaceExisting: false, CancellationToken.None);

            // Assert: the backup entry was skipped and the reference must not be merged onto the foreign entry.
            Assert.Equal(1, await db.StatementEntries.CountAsync(CancellationToken.None));
            var importedPosting = await db.Postings.SingleAsync(p => p.Subject == "Miete", CancellationToken.None);
            Assert.NotEqual(backupEntryId, importedPosting.SourceId);
            Assert.NotEqual(seedEntry.Id, importedPosting.SourceId);
            // The remapped value is a non-referential id: no statement entry carries it.
            Assert.False(await db.StatementEntries.AnyAsync(e => e.Id == importedPosting.SourceId, CancellationToken.None));
        }
        finally
        {
            conn.Dispose();
        }
    }

    /// <summary>A full backup/restore round trip of a posting booked from a statement draft entry remaps
    /// the posting's SourceId to the newly imported draft entry — productively the verbuchen-path stores
    /// the StatementDraftEntry id as the posting source, so the reference must follow the restored entry
    /// exactly like statement-entry-backed postings.</summary>
    [Fact]
    public async Task RoundTrip_DraftEntryBackedPosting_RemapsSourceIdToRestoredDraftEntry()
    {
        // Arrange
        await using var db = CreateDb(out var conn);
        var userId = Guid.NewGuid();
        var bookingDate = new DateTime(2025, 5, 1, 0, 0, 0, DateTimeKind.Utc);
        var contact = new Contact(userId, "Bankkontakt", ContactType.Person, null);
        var account = new Account(userId, AccountType.Giro, "Giro", "DE001", contact.Id);
        var draft = new FinanceManager.Domain.Statements.StatementDraft(userId, "kontoauszug.pdf", "DE001", null);
        var entry = draft.AddEntry(bookingDate, -42.17m, "Miete", "Vermieter", bookingDate, "EUR", "Beschreibung", false);
        // Bank postings booked from a statement draft entry carry the draft entry id as their SourceId.
        var posting = new Posting(entry.Id, PostingKind.Bank, account.Id, null, null, null, bookingDate, -42.17m, "Miete", "Vermieter", null, null);
        posting.SetGroup(Guid.NewGuid());

        db.Contacts.Add(contact);
        db.Accounts.Add(account);
        db.StatementDrafts.Add(draft);
        db.Postings.Add(posting);
        await db.SaveChangesAsync(CancellationToken.None);
        var backupEntryId = entry.Id;
        var backupPostingId = posting.Id;
        db.ChangeTracker.Clear();

        var temp = Path.Combine(Path.GetTempPath(), "fmtests", Guid.NewGuid().ToString());
        try
        {
            var backupService = CreateBackupService(db, temp);
            var ndjson = await ReadBackupNdjsonAsync(db, backupService, userId, temp);
            db.ChangeTracker.Clear();

            // Act
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(ndjson));
            var importer = CreateImportService(db);
            await importer.ImportAsync(userId, stream, replaceExisting: true, CancellationToken.None);
            db.ChangeTracker.Clear();

            // Assert
            var restoredEntry = await db.StatementDraftEntries.SingleAsync(CancellationToken.None);
            var restoredPosting = await db.Postings.SingleAsync(p => p.Subject == "Miete", CancellationToken.None);
            Assert.NotEqual(backupEntryId, restoredEntry.Id);
            Assert.NotEqual(backupPostingId, restoredPosting.Id);
            Assert.Equal(restoredEntry.Id, restoredPosting.SourceId);
        }
        finally
        {
            try { Directory.Delete(temp, true); } catch { /* best effort cleanup */ }
            conn.Dispose();
        }
    }

    /// <summary>A posting whose SourceId names a backup statement draft entry that could not be imported
    /// (here: the owning draft is missing from the backup, so the entry is skipped) must not keep the
    /// dangling backup id — the reference is reset to a fresh non-referential id.</summary>
    [Fact]
    public async Task ImportAsync_DraftEntrySourceNotImported_ResetsSourceIdToNonReferentialId()
    {
        // Arrange
        await using var db = CreateDb(out var conn);
        try
        {
            var userId = Guid.NewGuid();
            var bookingDate = new DateTime(2025, 5, 1, 0, 0, 0, DateTimeKind.Utc);
            var backupAccountId = Guid.NewGuid();
            var backupBankContactId = Guid.NewGuid();
            var missingDraftId = Guid.NewGuid();
            var backupDraftEntryId = Guid.NewGuid();
            var backupPostingId = Guid.NewGuid();
            var data = new
            {
                Contacts = new[]
                {
                    new Contact.ContactBackupDto(backupBankContactId, userId, "Bank", ContactType.Person, null, null, false, null)
                },
                Accounts = new[]
                {
                    new Account.AccountBackupDto(backupAccountId, userId, AccountType.Giro, "Giro Backup", "DE003", 0m, backupBankContactId, null, FinanceManager.Shared.Dtos.Accounts.SavingsPlanExpectation.None, bookingDate, null)
                },
                StatementDraftEntries = new[]
                {
                    new FinanceManager.Domain.Statements.StatementDraftEntry.StatementDraftEntryBackupDto(
                        backupDraftEntryId, missingDraftId, bookingDate, null, bookingDate, bookingDate, -42.17m, "Miete", "Vermieter", "EUR", null,
                        false, false, FinanceManager.Shared.Dtos.Statements.StatementDraftEntryStatus.AlreadyBooked, null, null, false, null, null, null, null, null, null)
                },
                Postings = new[]
                {
                    new Posting.PostingBackupDto(backupPostingId, backupDraftEntryId, PostingKind.Bank, backupAccountId, null, null, null,
                        bookingDate, bookingDate, -42.17m, null, "Miete", "Vermieter", null, null, null, Guid.NewGuid(), null, null, null, null, null, null)
                }
            };
            var payload = "{\"Type\":\"Backup\",\"Version\":3}\n" + JsonSerializer.Serialize(data);
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload));
            var importer = CreateImportService(db);

            // Act
            await importer.ImportAsync(userId, stream, replaceExisting: false, CancellationToken.None);

            // Assert: the entry could not be imported (its draft is missing), so no draft entry exists.
            Assert.Equal(0, await db.StatementDraftEntries.CountAsync(CancellationToken.None));
            var importedPosting = await db.Postings.SingleAsync(p => p.Subject == "Miete", CancellationToken.None);
            Assert.NotEqual(backupDraftEntryId, importedPosting.SourceId);
            // The remapped value is a non-referential id: neither a draft entry nor a statement entry carries it.
            Assert.False(await db.StatementDraftEntries.AnyAsync(e => e.Id == importedPosting.SourceId, CancellationToken.None));
            Assert.False(await db.StatementEntries.AnyAsync(e => e.Id == importedPosting.SourceId, CancellationToken.None));
        }
        finally
        {
            conn.Dispose();
        }
    }
}
