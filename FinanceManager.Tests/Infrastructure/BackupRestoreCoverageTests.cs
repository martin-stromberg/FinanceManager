using System.Text;
using System.Text.Json;
using FinanceManager.Application.Aggregates;
using FinanceManager.Application.Statements;
using FinanceManager.Domain;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Budget;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Notifications;
using FinanceManager.Domain.Portfolio;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Reports;
using FinanceManager.Domain.Savings;
using FinanceManager.Domain.Securities;
using FinanceManager.Domain.Statements;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Backups;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.Budget;
using FinanceManager.Shared.Dtos.Contacts;
using FinanceManager.Shared.Dtos.SavingsPlans;
using FinanceManager.Shared.Dtos.Statements;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace FinanceManager.Tests.Infrastructure
{
    /// <summary>
    /// Covers backup and restore of the sections that completed the user backup cycle:
    /// <c>StatementImports</c>/<c>StatementEntries</c>, <c>Notifications</c>, <c>AccountShares</c>,
    /// <c>AccountLinkedIbans</c> and <c>PortfolioKpiConfigurations</c>, plus the extended
    /// <c>BudgetRule</c>/<c>Security</c> backup DTOs and the <c>ClearUserDataAsync</c> budget
    /// rule cleanup.
    /// </summary>
    public sealed class BackupRestoreCoverageTests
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

        private static async Task ImportPayloadAsync(AppDbContext db, Guid userId, object data, bool replaceExisting = false)
        {
            var payload = "{\"Type\":\"Backup\",\"Version\":3}\n" + JsonSerializer.Serialize(data);
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload));
            var svc = CreateImportService(db);
            await svc.ImportAsync(userId, stream, replaceExisting, CancellationToken.None);
        }

        /// <summary>
        /// Importing a payload with statement imports and entries restores them with remapped
        /// <c>AccountId</c>/<c>StatementImportId</c>/<c>ContactId</c>/<c>SavingsPlanId</c>/
        /// <c>SecurityTransactionId</c> references while keeping all other fields including
        /// the processing status.
        /// </summary>
        [Fact]
        public async Task ImportAsync_RestoresStatementImportsAndEntries_WithRemappedIds()
        {
            await using var db = CreateDb(out var conn);
            try
            {
                var userId = Guid.NewGuid();
                var oldAccountId = Guid.NewGuid();
                var oldContactId = Guid.NewGuid();
                var oldPlanId = Guid.NewGuid();
                var oldPostingId = Guid.NewGuid();
                var oldImportId = Guid.NewGuid();
                var oldEntryId = Guid.NewGuid();
                var bookingDate = new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Utc);
                var importedAt = new DateTime(2025, 3, 2, 0, 0, 0, DateTimeKind.Utc);

                var data = new
                {
                    Contacts = new[]
                    {
                        new Contact.ContactBackupDto(oldContactId, userId, "Kontakt A", ContactType.Person, null, null, false, null)
                    },
                    Accounts = new[]
                    {
                        new Account.AccountBackupDto(oldAccountId, userId, AccountType.Giro, "Giro", "DE001", 0m, Guid.NewGuid(), null, SavingsPlanExpectation.None, importedAt, null)
                    },
                    SavingsPlans = new[]
                    {
                        new SavingsPlan.SavingsPlanBackupDto(oldPlanId, userId, "Plan", SavingsPlanType.Open, null, null, null, true, importedAt, null, null, null, null, null)
                    },
                    Postings = new[]
                    {
                        new Posting.PostingBackupDto(oldPostingId, Guid.NewGuid(), PostingKind.Bank, oldAccountId, null, null, null, bookingDate, bookingDate, 10m, null, "Subj", null, null, null, null, null, null, null, null, null, null, null, false, null)
                    },
                    StatementImports = new[]
                    {
                        new StatementImport.StatementImportBackupDto(oldImportId, oldAccountId, ImportFormat.Csv, importedAt, "a.csv", 1, importedAt, null)
                    },
                    StatementEntries = new[]
                    {
                        new StatementEntry.StatementEntryBackupDto(oldEntryId, oldImportId, bookingDate, bookingDate, -12.5m, "Subj", "hash1", "Empf", "EUR", "desc", false, false, oldContactId, oldPlanId, oldPostingId, FinanceManager.Domain.StatementEntryStatus.Booked)
                    }
                };

                await ImportPayloadAsync(db, userId, data);

                var account = await db.Accounts.SingleAsync(a => a.Name == "Giro", CancellationToken.None);
                var contact = await db.Contacts.SingleAsync(c => c.Name == "Kontakt A", CancellationToken.None);
                var plan = await db.SavingsPlans.SingleAsync(CancellationToken.None);
                var posting = await db.Postings.SingleAsync(CancellationToken.None);

                var import = await db.StatementImports.SingleAsync(CancellationToken.None);
                Assert.Equal(account.Id, import.AccountId);
                Assert.NotEqual(oldImportId, import.Id);
                Assert.Equal(ImportFormat.Csv, import.Format);
                Assert.Equal("a.csv", import.OriginalFileName);
                Assert.Equal(importedAt, import.ImportedAtUtc);
                Assert.Equal(1, import.TotalEntries);

                var entry = await db.StatementEntries.SingleAsync(CancellationToken.None);
                Assert.Equal(import.Id, entry.StatementImportId);
                Assert.NotEqual(oldEntryId, entry.Id);
                Assert.Equal(bookingDate, entry.BookingDate);
                Assert.Equal(-12.5m, entry.Amount);
                Assert.Equal("Subj", entry.Subject);
                Assert.Equal("hash1", entry.RawHash);
                Assert.Equal(contact.Id, entry.ContactId);
                Assert.Equal(plan.Id, entry.SavingsPlanId);
                Assert.Equal(posting.Id, entry.SecurityTransactionId);
                Assert.Equal(FinanceManager.Domain.StatementEntryStatus.Booked, entry.Status);
            }
            finally
            {
                conn.Dispose();
            }
        }

        /// <summary>
        /// Importing a payload with notifications restores them bound to the importing user -
        /// not globally - while preserving the backup id and all fields.
        /// </summary>
        [Fact]
        public async Task ImportAsync_RestoresNotifications_WithOwnerUserId()
        {
            await using var db = CreateDb(out var conn);
            try
            {
                var userId = Guid.NewGuid();
                var notificationId = Guid.NewGuid();
                var scheduled = new DateTime(2025, 4, 1, 12, 0, 0, DateTimeKind.Utc);
                var created = new DateTime(2025, 3, 1, 12, 0, 0, DateTimeKind.Utc);

                var data = new
                {
                    Notifications = new[]
                    {
                        new Notification.NotificationBackupDto(notificationId, userId, "Titel", "Nachricht", NotificationType.SystemAlert, NotificationTarget.Dashboard, scheduled, true, false, "evt.key", created, null)
                    }
                };

                await ImportPayloadAsync(db, userId, data);

                var notification = await db.Notifications.SingleAsync(CancellationToken.None);
                Assert.Equal(notificationId, notification.Id);
                Assert.Equal(userId, notification.OwnerUserId);
                Assert.Equal("Titel", notification.Title);
                Assert.Equal("Nachricht", notification.Message);
                Assert.Equal(NotificationType.SystemAlert, notification.Type);
                Assert.Equal(NotificationTarget.Dashboard, notification.Target);
                Assert.Equal(scheduled, notification.ScheduledDateUtc);
                Assert.True(notification.IsEnabled);
                Assert.False(notification.IsDismissed);
                Assert.Equal("evt.key", notification.TriggerEventKey);
                Assert.Equal(created, notification.CreatedUtc);
            }
            finally
            {
                conn.Dispose();
            }
        }

        /// <summary>
        /// Importing a payload with an account share remaps the <c>AccountId</c> of the imported
        /// account while keeping the share recipient, role and grant/revoke timestamps.
        /// </summary>
        [Fact]
        public async Task ImportAsync_RestoresAccountShares_RemapsOwnAccount()
        {
            await using var db = CreateDb(out var conn);
            try
            {
                var userId = Guid.NewGuid();
                var shareTargetUserId = Guid.NewGuid();
                var oldAccountId = Guid.NewGuid();
                var granted = new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc);
                var revoked = new DateTime(2025, 2, 10, 0, 0, 0, DateTimeKind.Utc);

                var data = new
                {
                    Accounts = new[]
                    {
                        new Account.AccountBackupDto(oldAccountId, userId, AccountType.Giro, "Giro", null, 0m, Guid.NewGuid(), null, SavingsPlanExpectation.None, granted, null)
                    },
                    AccountShares = new[]
                    {
                        new AccountShare.AccountShareBackupDto(Guid.NewGuid(), oldAccountId, shareTargetUserId, AccountShareRole.Write, granted, revoked)
                    }
                };

                await ImportPayloadAsync(db, userId, data);

                var account = await db.Accounts.SingleAsync(a => a.Name == "Giro", CancellationToken.None);
                var share = await db.AccountShares.SingleAsync(CancellationToken.None);
                Assert.Equal(account.Id, share.AccountId);
                Assert.Equal(shareTargetUserId, share.UserId);
                Assert.Equal(AccountShareRole.Write, share.Role);
                Assert.Equal(granted, share.GrantedUtc);
                Assert.Equal(revoked, share.RevokedUtc);
            }
            finally
            {
                conn.Dispose();
            }
        }

        /// <summary>
        /// Importing a payload with linked IBANs restores the entry of the imported collection
        /// account and skips entries whose account id cannot be remapped.
        /// </summary>
        [Fact]
        public async Task ImportAsync_RestoresAccountLinkedIbans_SkipsUnmapped()
        {
            await using var db = CreateDb(out var conn);
            try
            {
                var userId = Guid.NewGuid();
                var oldAccountId = Guid.NewGuid();

                var data = new
                {
                    Accounts = new[]
                    {
                        new Account.AccountBackupDto(oldAccountId, userId, AccountType.Giro, "Sammel", null, 0m, Guid.NewGuid(), null, SavingsPlanExpectation.None, DateTime.UtcNow, null, true, true)
                    },
                    AccountLinkedIbans = new[]
                    {
                        new AccountLinkedIban.AccountLinkedIbanBackupDto(Guid.NewGuid(), oldAccountId, "DE02120300000000202051"),
                        new AccountLinkedIban.AccountLinkedIbanBackupDto(Guid.NewGuid(), Guid.NewGuid(), "DE02120300000000202052")
                    }
                };

                await ImportPayloadAsync(db, userId, data);

                var account = await db.Accounts.SingleAsync(a => a.Name == "Sammel", CancellationToken.None);
                var iban = await db.AccountLinkedIbans.SingleAsync(CancellationToken.None);
                Assert.Equal(account.Id, iban.AccountId);
                Assert.Equal("DE02120300000000202051", iban.Iban);
            }
            finally
            {
                conn.Dispose();
            }
        }

        /// <summary>
        /// Importing a payload with a portfolio KPI configuration replaces the existing row in
        /// place (upsert), while an import without the section leaves the configuration untouched.
        /// </summary>
        [Fact]
        public async Task ImportAsync_RestoresPortfolioKpiConfiguration_AsUpsert()
        {
            await using var db = CreateDb(out var conn);
            try
            {
                var userId = Guid.NewGuid();
                var updated = new DateTime(2025, 6, 1, 10, 0, 0, DateTimeKind.Utc);
                var created = new DateTime(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc);

                db.PortfolioKpiConfigurations.Add(new PortfolioKpiConfiguration(userId, "[\"old.a\"]", "[\"old.a\"]"));
                await db.SaveChangesAsync(CancellationToken.None);
                db.ChangeTracker.Clear();

                var withSection = new
                {
                    PortfolioKpiConfigurations = new[]
                    {
                        new PortfolioKpiConfiguration.PortfolioKpiConfigurationBackupDto(Guid.NewGuid(), userId, "[\"kpi.a\",\"kpi.b\"]", "[\"kpi.b\",\"kpi.a\"]", updated, created, null)
                    }
                };

                await ImportPayloadAsync(db, userId, withSection);

                var config = await db.PortfolioKpiConfigurations.SingleAsync(CancellationToken.None);
                Assert.Equal(userId, config.OwnerUserId);
                Assert.Equal("[\"kpi.a\",\"kpi.b\"]", config.ActiveTileIds);
                Assert.Equal("[\"kpi.b\",\"kpi.a\"]", config.TileOrder);
                Assert.Equal(updated, config.UpdatedUtc);
                Assert.Equal(created, config.CreatedUtc);

                // Second run without the section must keep the configuration.
                await ImportPayloadAsync(db, userId, new { });

                config = await db.PortfolioKpiConfigurations.SingleAsync(CancellationToken.None);
                Assert.Equal("[\"kpi.a\",\"kpi.b\"]", config.ActiveTileIds);
                Assert.Equal("[\"kpi.b\",\"kpi.a\"]", config.TileOrder);
                Assert.Equal(updated, config.UpdatedUtc);
            }
            finally
            {
                conn.Dispose();
            }
        }

        /// <summary>
        /// A full export/clear/import round trip preserves all six completed sections:
        /// statement imports and entries, notifications, account shares, linked IBANs and the
        /// portfolio KPI configuration, with ids remapped where required.
        /// </summary>
        [Fact]
        public async Task RoundTrip_PreservesNewSections()
        {
            await using var db = CreateDb(out var conn);
            var userId = Guid.NewGuid();
            var otherUserId = Guid.NewGuid();
            var bookingDate = new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Utc);

            var contact = new Contact(userId, "Kontakt A", ContactType.Person, null);
            var account = new Account(userId, AccountType.Giro, "Sammel", "DE001", contact.Id);
            account.SetIsCollectionAccount(true);
            var plan = new SavingsPlan(userId, "Plan", SavingsPlanType.Open, null, null, null);
            var linkedIban = new AccountLinkedIban(account.Id, "DE02120300000000202051");
            var posting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, bookingDate, 10m, "Subj", null, null, null);
            var import = new StatementImport(account.Id, ImportFormat.Csv, "a.csv");
            import.AssignBackupDto(import.ToBackupDto() with { ImportedAtUtc = bookingDate, TotalEntries = 1 });
            var entry = new StatementEntry(import.Id, bookingDate, -12.5m, "Subj", "hash1", "Empf", bookingDate, "EUR", "desc", false, false);
            entry.AssignBackupDto(entry.ToBackupDto() with { ContactId = contact.Id, SavingsPlanId = plan.Id, SecurityTransactionId = posting.Id, Status = FinanceManager.Domain.StatementEntryStatus.Booked });
            var notification = new Notification
            {
                OwnerUserId = userId,
                Title = "Titel",
                Message = "Nachricht",
                Type = NotificationType.SystemAlert,
                Target = NotificationTarget.Dashboard,
                ScheduledDateUtc = bookingDate
            };
            var share = new AccountShare(account.Id, otherUserId, AccountShareRole.Write);
            share.AssignBackupDto(share.ToBackupDto() with { GrantedUtc = bookingDate, RevokedUtc = bookingDate.AddDays(1) });
            var kpiConfig = new PortfolioKpiConfiguration(userId, "[\"kpi.a\",\"kpi.b\"]", "[\"kpi.b\",\"kpi.a\"]");
            var reconciliationRun = new AccountReconciliationRun(userId);
            reconciliationRun.Complete(1, 1, 1, 0);
            var reconciliationEntry = new AccountReconciliationEntry(
                userId,
                reconciliationRun.Id,
                account.Id,
                account.Name,
                8m,
                null,
                10m,
                AccountReconciliationBaselineSource.Existing,
                wrongAggregateCount: 1);
            reconciliationEntry.Complete(2m);
            var reconciliationDetail = new AccountReconciliationAggregateEntry(
                userId,
                reconciliationEntry.Id,
                AggregateDateKind.Booking,
                AggregatePeriod.Month,
                new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Utc),
                AggregateDeviationKind.WrongAmount,
                8m,
                null,
                10m);

            db.Users.Add(new User($"roundtrip-{userId:N}", "test-password-hash") { Id = userId });
            db.Contacts.Add(contact);
            db.Accounts.Add(account);
            db.SavingsPlans.Add(plan);
            db.AccountLinkedIbans.Add(linkedIban);
            db.Postings.Add(posting);
            db.StatementImports.Add(import);
            db.StatementEntries.Add(entry);
            db.Notifications.Add(notification);
            db.AccountShares.Add(share);
            db.PortfolioKpiConfigurations.Add(kpiConfig);
            db.AccountReconciliationRuns.Add(reconciliationRun);
            db.AccountReconciliationEntries.Add(reconciliationEntry);
            db.AccountReconciliationAggregateEntries.Add(reconciliationDetail);
            await db.SaveChangesAsync(CancellationToken.None);

            var expectedImport = import.ToBackupDto();
            var expectedEntry = entry.ToBackupDto();
            var expectedNotification = notification.ToBackupDto();
            var expectedShare = share.ToBackupDto();
            var expectedConfig = kpiConfig.ToBackupDto();
            var expectedReconciliationRun = reconciliationRun.ToBackupDto();
            var expectedReconciliationEntry = reconciliationEntry.ToBackupDto();
            var expectedReconciliationDetail = reconciliationDetail.ToBackupDto();
            db.ChangeTracker.Clear();

            var temp = Path.Combine(Path.GetTempPath(), "fmtests", Guid.NewGuid().ToString());
            try
            {
                var svc = CreateBackupService(db, temp);
                var ndjson = await ReadBackupNdjsonAsync(db, svc, userId, temp);
                db.ChangeTracker.Clear();

                using var stream = new MemoryStream(Encoding.UTF8.GetBytes(ndjson));
                var importer = CreateImportService(db);
                await importer.ImportAsync(userId, stream, replaceExisting: true, CancellationToken.None);
                db.ChangeTracker.Clear();

                var newAccount = await db.Accounts.SingleAsync(a => a.Name == "Sammel", CancellationToken.None);
                var newContact = await db.Contacts.SingleAsync(c => c.Name == "Kontakt A", CancellationToken.None);
                var newPlan = await db.SavingsPlans.SingleAsync(CancellationToken.None);
                var newPosting = await db.Postings.SingleAsync(p => p.Subject == "Subj", CancellationToken.None);

                var newLinkedIban = await db.AccountLinkedIbans.SingleAsync(CancellationToken.None);
                Assert.Equal(newAccount.Id, newLinkedIban.AccountId);
                Assert.Equal(linkedIban.Iban, newLinkedIban.Iban);

                var newImport = await db.StatementImports.SingleAsync(CancellationToken.None);
                Assert.NotEqual(expectedImport.Id, newImport.Id);
                Assert.Equal(newAccount.Id, newImport.AccountId);
                Assert.Equal(expectedImport.Format, newImport.Format);
                Assert.Equal(expectedImport.OriginalFileName, newImport.OriginalFileName);
                Assert.Equal(expectedImport.ImportedAtUtc, newImport.ImportedAtUtc);
                Assert.Equal(expectedImport.TotalEntries, newImport.TotalEntries);

                var newEntry = await db.StatementEntries.SingleAsync(CancellationToken.None);
                Assert.NotEqual(expectedEntry.Id, newEntry.Id);
                Assert.Equal(newImport.Id, newEntry.StatementImportId);
                Assert.Equal(expectedEntry.BookingDate, newEntry.BookingDate);
                Assert.Equal(expectedEntry.Amount, newEntry.Amount);
                Assert.Equal(expectedEntry.Subject, newEntry.Subject);
                Assert.Equal(expectedEntry.RawHash, newEntry.RawHash);
                Assert.Equal(expectedEntry.RecipientName, newEntry.RecipientName);
                Assert.Equal(expectedEntry.CurrencyCode, newEntry.CurrencyCode);
                Assert.Equal(newContact.Id, newEntry.ContactId);
                Assert.Equal(newPlan.Id, newEntry.SavingsPlanId);
                Assert.Equal(newPosting.Id, newEntry.SecurityTransactionId);
                Assert.Equal(expectedEntry.Status, newEntry.Status);

                var newNotification = await db.Notifications.SingleAsync(CancellationToken.None);
                Assert.Equal(expectedNotification.Id, newNotification.Id);
                Assert.Equal(userId, newNotification.OwnerUserId);
                Assert.Equal(expectedNotification.Title, newNotification.Title);
                Assert.Equal(expectedNotification.Message, newNotification.Message);
                Assert.Equal(expectedNotification.Type, newNotification.Type);
                Assert.Equal(expectedNotification.Target, newNotification.Target);
                Assert.Equal(expectedNotification.ScheduledDateUtc, newNotification.ScheduledDateUtc);
                Assert.Equal(expectedNotification.IsEnabled, newNotification.IsEnabled);
                Assert.Equal(expectedNotification.IsDismissed, newNotification.IsDismissed);
                Assert.Equal(expectedNotification.TriggerEventKey, newNotification.TriggerEventKey);

                var newShare = await db.AccountShares.SingleAsync(CancellationToken.None);
                Assert.Equal(newAccount.Id, newShare.AccountId);
                Assert.Equal(expectedShare.UserId, newShare.UserId);
                Assert.Equal(expectedShare.Role, newShare.Role);
                Assert.Equal(expectedShare.GrantedUtc, newShare.GrantedUtc);
                Assert.Equal(expectedShare.RevokedUtc, newShare.RevokedUtc);

                var newConfig = await db.PortfolioKpiConfigurations.SingleAsync(CancellationToken.None);
                Assert.Equal(userId, newConfig.OwnerUserId);
                Assert.Equal(expectedConfig.ActiveTileIds, newConfig.ActiveTileIds);
                Assert.Equal(expectedConfig.TileOrder, newConfig.TileOrder);
                Assert.Equal(expectedConfig.UpdatedUtc, newConfig.UpdatedUtc);

                var newReconciliationRun = await db.AccountReconciliationRuns.SingleAsync(CancellationToken.None);
                Assert.Equal(expectedReconciliationRun.Id, newReconciliationRun.Id);
                Assert.Equal(userId, newReconciliationRun.OwnerUserId);
                Assert.Equal(expectedReconciliationRun.Status, newReconciliationRun.Status);
                Assert.Equal(expectedReconciliationRun.AccountCount, newReconciliationRun.AccountCount);
                Assert.Equal(expectedReconciliationRun.BalanceDeviationCount, newReconciliationRun.BalanceDeviationCount);
                Assert.Equal(expectedReconciliationRun.AggregateDeviationCount, newReconciliationRun.AggregateDeviationCount);

                var newReconciliationEntry = await db.AccountReconciliationEntries.SingleAsync(CancellationToken.None);
                Assert.Equal(expectedReconciliationEntry.Id, newReconciliationEntry.Id);
                Assert.Equal(newReconciliationRun.Id, newReconciliationEntry.RunId);
                Assert.Equal(newAccount.Id, newReconciliationEntry.AccountId);
                Assert.Equal(expectedReconciliationEntry.AccountName, newReconciliationEntry.AccountName);
                Assert.Equal(expectedReconciliationEntry.PreviousBalance, newReconciliationEntry.PreviousBalance);
                Assert.Equal(expectedReconciliationEntry.NewBalance, newReconciliationEntry.NewBalance);
                Assert.Equal(expectedReconciliationEntry.Status, newReconciliationEntry.Status);
                Assert.Equal(expectedReconciliationEntry.AppliedBalanceDelta, newReconciliationEntry.AppliedBalanceDelta);

                var newReconciliationDetail = await db.AccountReconciliationAggregateEntries.SingleAsync(CancellationToken.None);
                Assert.Equal(expectedReconciliationDetail.Id, newReconciliationDetail.Id);
                Assert.Equal(newReconciliationEntry.Id, newReconciliationDetail.EntryId);
                Assert.Equal(expectedReconciliationDetail.DateKind, newReconciliationDetail.DateKind);
                Assert.Equal(expectedReconciliationDetail.Period, newReconciliationDetail.Period);
                Assert.Equal(expectedReconciliationDetail.PeriodStart, newReconciliationDetail.PeriodStart);
                Assert.Equal(expectedReconciliationDetail.Kind, newReconciliationDetail.Kind);
                Assert.Equal(expectedReconciliationDetail.PreviousAmount, newReconciliationDetail.PreviousAmount);
                Assert.Equal(expectedReconciliationDetail.NewAmount, newReconciliationDetail.NewAmount);
            }
            finally
            {
                try { Directory.Delete(temp, true); } catch { /* best effort cleanup */ }
                conn.Dispose();
            }
        }

        /// <summary>
        /// A budget rule's purpose pattern and its regex flag survive the export/clear/import
        /// round trip.
        /// </summary>
        [Fact]
        public async Task BudgetRule_PurposePattern_SurvivesBackupRestore()
        {
            await using var db = CreateDb(out var conn);
            var userId = Guid.NewGuid();

            var category = new BudgetCategory(userId, "Arbeit");
            var rule = new BudgetRule(userId, null, category.Id, 500m, BudgetIntervalType.Monthly, new DateOnly(2025, 1, 1), null, null, "^Gehalt.*", true);
            db.BudgetCategories.Add(category);
            db.BudgetRules.Add(rule);
            await db.SaveChangesAsync(CancellationToken.None);
            db.ChangeTracker.Clear();

            var temp = Path.Combine(Path.GetTempPath(), "fmtests", Guid.NewGuid().ToString());
            try
            {
                var svc = CreateBackupService(db, temp);
                var ndjson = await ReadBackupNdjsonAsync(db, svc, userId, temp);
                db.ChangeTracker.Clear();

                using var stream = new MemoryStream(Encoding.UTF8.GetBytes(ndjson));
                var importer = CreateImportService(db);
                await importer.ImportAsync(userId, stream, replaceExisting: true, CancellationToken.None);

                var restored = await db.BudgetRules.SingleAsync(CancellationToken.None);
                Assert.Equal("^Gehalt.*", restored.PurposePattern);
                Assert.True(restored.PurposePatternIsRegex);
                Assert.Equal(await db.BudgetCategories.Select(c => c.Id).SingleAsync(CancellationToken.None), restored.BudgetCategoryId);
            }
            finally
            {
                try { Directory.Delete(temp, true); } catch { /* best effort cleanup */ }
                conn.Dispose();
            }
        }

        /// <summary>
        /// A security's price error fields (including the original error timestamp) and the
        /// notified golden cross / trend reversal flags survive the export/clear/import round trip.
        /// </summary>
        [Fact]
        public async Task Security_ErrorAndNotifiedFields_SurviveBackupRestore()
        {
            await using var db = CreateDb(out var conn);
            var userId = Guid.NewGuid();

            var security = new Security(userId, "ACME", "ACMEID", null, null, "EUR", null);
            security.SetPriceError("provider failed");
            security.SetGoldenCrossNotifiedPhase(GoldenCrossPhase.Approaching);
            security.SetTrendReversalNotifiedStatus(TrendStatus.ReversalLikely);
            db.Securities.Add(security);
            await db.SaveChangesAsync(CancellationToken.None);
            var expectedSinceUtc = security.PriceErrorSinceUtc;
            db.ChangeTracker.Clear();

            var temp = Path.Combine(Path.GetTempPath(), "fmtests", Guid.NewGuid().ToString());
            try
            {
                var svc = CreateBackupService(db, temp);
                var ndjson = await ReadBackupNdjsonAsync(db, svc, userId, temp);
                db.ChangeTracker.Clear();

                using var stream = new MemoryStream(Encoding.UTF8.GetBytes(ndjson));
                var importer = CreateImportService(db);
                await importer.ImportAsync(userId, stream, replaceExisting: true, CancellationToken.None);

                var restored = await db.Securities.SingleAsync(CancellationToken.None);
                Assert.True(restored.HasPriceError);
                Assert.Equal("provider failed", restored.PriceErrorMessage);
                Assert.Equal(expectedSinceUtc, restored.PriceErrorSinceUtc);
                Assert.Equal(GoldenCrossPhase.Approaching, restored.GoldenCrossNotifiedPhase);
                Assert.Equal(TrendStatus.ReversalLikely, restored.TrendReversalNotifiedStatus);
            }
            finally
            {
                try { Directory.Delete(temp, true); } catch { /* best effort cleanup */ }
                conn.Dispose();
            }
        }

        /// <summary>
        /// <c>ClearUserDataAsync</c> removes budget rules that are bound only to a budget
        /// category - previously they survived the clear and were duplicated on re-import.
        /// </summary>
        [Fact]
        public async Task ClearUserDataAsync_RemovesCategoryBoundBudgetRules()
        {
            await using var db = CreateDb(out var conn);
            try
            {
                var userId = Guid.NewGuid();

                var category = new BudgetCategory(userId, "Arbeit");
                var rule = new BudgetRule(userId, null, category.Id, 500m, BudgetIntervalType.Monthly, new DateOnly(2025, 1, 1));
                db.BudgetCategories.Add(category);
                db.BudgetRules.Add(rule);
                await db.SaveChangesAsync(CancellationToken.None);
                db.ChangeTracker.Clear();

                await db.ClearUserDataAsync(userId, (step, count) => { }, CancellationToken.None);

                Assert.Equal(0, (await db.BudgetRules.CountAsync(CancellationToken.None)));
            }
            finally
            {
                conn.Dispose();
            }
        }

        /// <summary>
        /// A report favorite's four free text filter lists survive the export/clear/import
        /// round trip: the JSON columns are exported via <c>ToBackupDto</c> and re-applied
        /// via <c>AssignBackupDto</c> during import.
        /// </summary>
        [Fact]
        public async Task ReportFavorite_TextFilters_SurviveBackupRestore()
        {
            await using var db = CreateDb(out var conn);
            var userId = Guid.NewGuid();

            var favorite = new ReportFavorite(userId, "TextFilter-Fav", PostingKind.Bank, false, ReportInterval.Month, false, false, false, true, true);
            favorite.SetFilters(null, null, null, null, null, null, null, null, null,
                bankTextFilters: new[] { "Miete", "Tankstelle" },
                contactTextFilters: new[] { "Amazon" },
                savingsPlanTextFilters: new[] { "Sparen" },
                securityTextFilters: new[] { "Dividende" });
            db.ReportFavorites.Add(favorite);
            await db.SaveChangesAsync(CancellationToken.None);
            var expectedDto = favorite.ToBackupDto();
            db.ChangeTracker.Clear();

            var temp = Path.Combine(Path.GetTempPath(), "fmtests", Guid.NewGuid().ToString());
            try
            {
                var svc = CreateBackupService(db, temp);
                var ndjson = await ReadBackupNdjsonAsync(db, svc, userId, temp);
                db.ChangeTracker.Clear();

                using var stream = new MemoryStream(Encoding.UTF8.GetBytes(ndjson));
                var importer = CreateImportService(db);
                await importer.ImportAsync(userId, stream, replaceExisting: true, CancellationToken.None);

                var restored = await db.ReportFavorites.SingleAsync(CancellationToken.None);
                Assert.Equal("TextFilter-Fav", restored.Name);
                Assert.Equal(expectedDto.BankTextFiltersJson, restored.BankTextFiltersJson);
                Assert.Equal(expectedDto.ContactTextFiltersJson, restored.ContactTextFiltersJson);
                Assert.Equal(expectedDto.SavingsPlanTextFiltersJson, restored.SavingsPlanTextFiltersJson);
                Assert.Equal(expectedDto.SecurityTextFiltersJson, restored.SecurityTextFiltersJson);
                var restoredFilters = restored.GetFilters();
                Assert.Equivalent(new[] { "Miete", "Tankstelle" }, restoredFilters.BankTextFilters, strict: true);
                Assert.Equivalent(new[] { "Amazon" }, restoredFilters.ContactTextFilters, strict: true);
                Assert.Equivalent(new[] { "Sparen" }, restoredFilters.SavingsPlanTextFilters, strict: true);
                Assert.Equivalent(new[] { "Dividende" }, restoredFilters.SecurityTextFilters, strict: true);
            }
            finally
            {
                try { Directory.Delete(temp, true); } catch { /* best effort cleanup */ }
                conn.Dispose();
            }
        }

        /// <summary>
        /// A version-3 payload whose <c>ReportFavorites</c> entries were written before the
        /// text filter columns existed (the four <c>*TextFiltersJson</c> properties are
        /// absent) still imports cleanly and leaves all text filters unset.
        /// </summary>
        [Fact]
        public async Task ImportAsync_OldBackupWithoutTextFilterFields_StillWorks()
        {
            await using var db = CreateDb(out var conn);
            try
            {
                var userId = Guid.NewGuid();
                using var doc = JsonDocument.Parse("""
                {
                    "ReportFavorites": [
                    {
                        "Id": "11111111-1111-1111-1111-111111111111",
                        "OwnerUserId": "22222222-2222-2222-2222-222222222222",
                        "Name": "Alt-Favorit",
                        "PostingKind": 0,
                        "IncludeCategory": false,
                        "Interval": 0,
                        "Take": 24,
                        "ComparePrevious": false,
                        "CompareYear": false,
                        "CompareProjection": false,
                        "ShowChart": true,
                        "Expandable": true,
                        "PostingKindsCsv": null,
                        "AccountIdsCsv": null,
                        "ContactIdsCsv": null,
                        "SavingsPlanIdsCsv": null,
                        "SecurityIdsCsv": null,
                        "ContactCategoryIdsCsv": null,
                        "SavingsPlanCategoryIdsCsv": null,
                        "SecurityCategoryIdsCsv": null,
                        "SecuritySubTypesCsv": null,
                        "IncludeDividendRelated": null,
                        "UseValutaDate": false,
                        "SavingsPlanPostingSource": 0
                    }]
                }
                """);

                await ImportPayloadAsync(db, userId, doc.RootElement);

                var restored = await db.ReportFavorites.SingleAsync(CancellationToken.None);
                Assert.Equal("Alt-Favorit", restored.Name);
                Assert.Equal(userId, restored.OwnerUserId);
                Assert.Null(restored.BankTextFiltersJson);
                Assert.Null(restored.ContactTextFiltersJson);
                Assert.Null(restored.SavingsPlanTextFiltersJson);
                Assert.Null(restored.SecurityTextFiltersJson);
            }
            finally
            {
                conn.Dispose();
            }
        }

        /// <summary>
        /// A version-3 payload created before the new sections existed (none of the six blocks
        /// present) still imports cleanly.
        /// </summary>
        [Fact]
        public async Task ImportAsync_OldBackupWithoutNewSections_StillWorks()
        {
            await using var db = CreateDb(out var conn);
            try
            {
                var userId = Guid.NewGuid();
                var data = new
                {
                    Accounts = new[]
                    {
                        new Account.AccountBackupDto(Guid.NewGuid(), userId, AccountType.Giro, "Giro", null, 0m, Guid.NewGuid(), null, SavingsPlanExpectation.None, DateTime.UtcNow, null)
                    }
                };

                await ImportPayloadAsync(db, userId, data);

                Assert.Equal(1, (await db.Accounts.CountAsync(CancellationToken.None)));
                Assert.Equal(0, (await db.StatementImports.CountAsync(CancellationToken.None)));
                Assert.Equal(0, (await db.Notifications.CountAsync(CancellationToken.None)));
                Assert.Equal(0, (await db.AccountShares.CountAsync(CancellationToken.None)));
                Assert.Equal(0, (await db.AccountLinkedIbans.CountAsync(CancellationToken.None)));
                Assert.Equal(0, (await db.PortfolioKpiConfigurations.CountAsync(CancellationToken.None)));
            }
            finally
            {
                conn.Dispose();
            }
        }

        /// <summary>
        /// Importing a payload with posting rules restores them on the remapped account while
        /// entries whose account cannot be remapped and duplicate (AccountId, Field, Pattern)
        /// rows are skipped.
        /// </summary>
        [Fact]
        public async Task ImportAsync_RestoresAccountPostingRules_SkipsUnmappedAndDuplicates()
        {
            await using var db = CreateDb(out var conn);
            try
            {
                var userId = Guid.NewGuid();
                var oldAccountId = Guid.NewGuid();

                var data = new
                {
                    Accounts = new[]
                    {
                        new Account.AccountBackupDto(oldAccountId, userId, AccountType.Giro, "Giro", null, 0m, Guid.NewGuid(), null, SavingsPlanExpectation.None, DateTime.UtcNow, null)
                    },
                    AccountPostingRules = new[]
                    {
                        new AccountPostingRule.AccountPostingRuleBackupDto(Guid.NewGuid(), oldAccountId, PostingRuleField.Subject, "Zins", BankPostingType.Interest, 2),
                        // Unmappable account -> skipped.
                        new AccountPostingRule.AccountPostingRuleBackupDto(Guid.NewGuid(), Guid.NewGuid(), PostingRuleField.Subject, "Bonus", BankPostingType.Inflow, 0),
                        // Duplicate of the first rule -> skipped.
                        new AccountPostingRule.AccountPostingRuleBackupDto(Guid.NewGuid(), oldAccountId, PostingRuleField.Subject, "Zins", BankPostingType.Tax, 5)
                    }
                };

                await ImportPayloadAsync(db, userId, data);

                var account = await db.Accounts.SingleAsync(a => a.Name == "Giro", CancellationToken.None);
                var rule = await db.AccountPostingRules.SingleAsync(CancellationToken.None);
                Assert.Equal(account.Id, rule.AccountId);
                Assert.Equal(PostingRuleField.Subject, rule.Field);
                Assert.Equal("Zins", rule.Pattern);
                Assert.Equal(BankPostingType.Interest, rule.PostingType);
                Assert.Equal(2, rule.OrderIndex);
            }
            finally
            {
                conn.Dispose();
            }
        }

        /// <summary>
        /// A version-3 payload created before the posting type existed still imports cleanly:
        /// the missing <c>AccountPostingRules</c> section yields an empty list and postings as
        /// well as draft entries without posting-type fields derive their type from the amount
        /// sign with the manual flag reset.
        /// </summary>
        [Fact]
        public async Task ImportAsync_OldBackupWithoutPostingTypeFields_StillWorks()
        {
            await using var db = CreateDb(out var conn);
            try
            {
                var userId = Guid.NewGuid();
                var oldAccountId = Guid.NewGuid();
                var oldContactId = Guid.NewGuid();
                var oldDraftId = Guid.NewGuid();

                var data = new
                {
                    Accounts = new[]
                    {
                        new Account.AccountBackupDto(oldAccountId, userId, AccountType.Giro, "Giro", null, 0m, Guid.NewGuid(), null, SavingsPlanExpectation.None, DateTime.UtcNow, null)
                    },
                    Contacts = new[]
                    {
                        new Contact.ContactBackupDto(oldContactId, userId, "Kontakt A", ContactType.Person, null, null, false, null)
                    },
                    Postings = new[]
                    {
                        // JSON shape of a backup written before PostingType existed (no PostingType member).
                        new
                        {
                            Id = Guid.NewGuid(),
                            SourceId = Guid.NewGuid(),
                            Kind = PostingKind.Bank,
                            AccountId = (Guid?)oldAccountId,
                            ContactId = (Guid?)null,
                            SavingsPlanId = (Guid?)null,
                            SecurityId = (Guid?)null,
                            BookingDate = DateTime.UtcNow,
                            ValutaDate = DateTime.UtcNow,
                            Amount = -25.5m,
                            OriginalAmount = (decimal?)null,
                            Subject = "Altbuchung",
                            RecipientName = (string?)null,
                            Description = (string?)null,
                            SecuritySubType = (SecurityPostingSubType?)null,
                            Quantity = (decimal?)null,
                            GroupId = (Guid?)null,
                            ParentId = (Guid?)null,
                            LinkedPostingId = (Guid?)null,
                            ReversedByPostingId = (Guid?)null,
                            ReversalForPostingId = (Guid?)null,
                            ReversedByUserId = (Guid?)null,
                            ReversedAtUtc = (DateTime?)null,
                            IsPreliminary = false,
                            SavingsPlanSubType = (SavingsPlanPostingSubType?)null
                        },
                        // Non-bank posting without a PostingType member: must stay Unspecified
                        // (the migration backfill only classified bank postings by amount sign).
                        new
                        {
                            Id = Guid.NewGuid(),
                            SourceId = Guid.NewGuid(),
                            Kind = PostingKind.Contact,
                            AccountId = (Guid?)null,
                            ContactId = (Guid?)oldContactId,
                            SavingsPlanId = (Guid?)null,
                            SecurityId = (Guid?)null,
                            BookingDate = DateTime.UtcNow,
                            ValutaDate = DateTime.UtcNow,
                            Amount = -25.5m,
                            OriginalAmount = (decimal?)null,
                            Subject = "Kontaktbuchung",
                            RecipientName = (string?)null,
                            Description = (string?)null,
                            SecuritySubType = (SecurityPostingSubType?)null,
                            Quantity = (decimal?)null,
                            GroupId = (Guid?)null,
                            ParentId = (Guid?)null,
                            LinkedPostingId = (Guid?)null,
                            ReversedByPostingId = (Guid?)null,
                            ReversalForPostingId = (Guid?)null,
                            ReversedByUserId = (Guid?)null,
                            ReversedAtUtc = (DateTime?)null,
                            IsPreliminary = false,
                            SavingsPlanSubType = (SavingsPlanPostingSubType?)null
                        }
                    },
                    StatementDrafts = new[]
                    {
                        new
                        {
                            Id = oldDraftId,
                            OwnerUserId = userId,
                            OriginalFileName = "alt.csv",
                            AccountName = (string?)null,
                            Description = (string?)null,
                            DetectedAccountId = (Guid?)oldAccountId,
                            Status = StatementDraftStatus.Draft,
                            UploadGroupId = (Guid?)null,
                            CreatedUtc = DateTime.UtcNow,
                            ModifiedUtc = (DateTime?)null,
                            Entries = Array.Empty<object>(),
                            IsPreliminary = false
                        }
                    },
                    StatementDraftEntries = new[]
                    {
                        // No PostingType/IsPostingTypeManual members -> defaults/sign fallback expected.
                        new
                        {
                            Id = Guid.NewGuid(),
                            DraftId = oldDraftId,
                            CreatedUtc = DateTime.UtcNow,
                            ModifiedUtc = (DateTime?)null,
                            BookingDate = DateTime.Today,
                            ValutaDate = (DateTime?)null,
                            Amount = 12m,
                            Subject = "Zinsgutschrift",
                            RecipientName = (string?)null,
                            CurrencyCode = "EUR",
                            BookingDescription = (string?)null,
                            IsAnnounced = false,
                            IsCostNeutral = false,
                            Status = StatementDraftEntryStatus.Open,
                            ContactId = (Guid?)null,
                            SavingsPlanId = (Guid?)null,
                            ArchiveSavingsPlanOnBooking = false,
                            SplitDraftId = (Guid?)null,
                            SecurityId = (Guid?)null,
                            SecurityTransactionType = (SecurityTransactionType?)null,
                            SecurityQuantity = (decimal?)null,
                            SecurityFeeAmount = (decimal?)null,
                            SecurityTaxAmount = (decimal?)null
                        }
                    }
                };

                await ImportPayloadAsync(db, userId, data);

                Assert.Equal(0, (await db.AccountPostingRules.CountAsync(CancellationToken.None)));

                var posting = await db.Postings.SingleAsync(p => p.Kind == PostingKind.Bank, CancellationToken.None);
                Assert.Equal(BankPostingType.Outflow, posting.PostingType);

                var contactPosting = await db.Postings.SingleAsync(p => p.Kind == PostingKind.Contact, CancellationToken.None);
                Assert.Equal(BankPostingType.Unspecified, contactPosting.PostingType);

                var entry = await db.StatementDraftEntries.SingleAsync(CancellationToken.None);
                Assert.Equal(BankPostingType.Inflow, entry.PostingType);
                Assert.False(entry.IsPostingTypeManual);
            }
            finally
            {
                conn.Dispose();
            }
        }

        /// <summary>
        /// Full export/import round-trip: an account posting rule survives as a new entity on the
        /// remapped account, and the posting type of bank postings and draft entries (including
        /// the manual flag) is preserved.
        /// </summary>
        [Fact]
        public async Task BackupRestore_PostingTypesAndAccountPostingRules_RoundTrip()
        {
            await using var db = CreateDb(out var conn);
            try
            {
                var userId = Guid.NewGuid();
                var user = new FinanceManager.Domain.Users.User("u", "h", true);
                FinanceManager.Tests.TestHelpers.TestEntityHelper.SetEntityId(user, userId);
                db.Users.Add(user);

                var bank = new Contact(userId, "Bank", ContactType.Bank, null, null);
                db.Contacts.Add(bank);
                await db.SaveChangesAsync(CancellationToken.None);

                var account = new Account(userId, AccountType.Giro, "Giro", "DE123", bank.Id);
                db.Accounts.Add(account);
                var rule = new AccountPostingRule(account.Id, PostingRuleField.Subject, "Zins", BankPostingType.Interest, 4);
                db.AccountPostingRules.Add(rule);
                var posting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, DateTime.Today, -42m, "Kapitalertragssteuer", null, null, null);
                posting.SetPostingType(BankPostingType.Tax);
                db.Postings.Add(posting);

                var draft = new StatementDraft(userId, "file.csv", "DE123", null);
                var entry = draft.AddEntry(DateTime.Today, 12m, "Zinsgutschrift", "Bank", DateTime.Today, "EUR", "Gutschrift", false);
                entry.SetPostingType(BankPostingType.Interest, manual: true);
                db.StatementDrafts.Add(draft);
                await db.SaveChangesAsync(CancellationToken.None);
                db.ChangeTracker.Clear();

                var temp = Path.Combine(Path.GetTempPath(), "fmtests", Guid.NewGuid().ToString());
                try
                {
                    var svc = CreateBackupService(db, temp);
                    var ndjson = await ReadBackupNdjsonAsync(db, svc, userId, temp);
                    db.ChangeTracker.Clear();

                    using var stream = new MemoryStream(Encoding.UTF8.GetBytes(ndjson));
                    var importer = CreateImportService(db);
                    await importer.ImportAsync(userId, stream, replaceExisting: true, CancellationToken.None);
                    db.ChangeTracker.Clear();

                    var newAccount = await db.Accounts.SingleAsync(a => a.Name == "Giro", CancellationToken.None);
                    var newRule = await db.AccountPostingRules.SingleAsync(CancellationToken.None);
                    Assert.Equal(newAccount.Id, newRule.AccountId);
                    Assert.Equal(PostingRuleField.Subject, newRule.Field);
                    Assert.Equal("Zins", newRule.Pattern);
                    Assert.Equal(BankPostingType.Interest, newRule.PostingType);
                    Assert.Equal(4, newRule.OrderIndex);

                    var newPosting = await db.Postings.SingleAsync(p => p.Subject == "Kapitalertragssteuer", CancellationToken.None);
                    Assert.Equal(BankPostingType.Tax, newPosting.PostingType);

                    var newEntry = await db.StatementDraftEntries.SingleAsync(CancellationToken.None);
                    Assert.Equal(BankPostingType.Interest, newEntry.PostingType);
                    Assert.True(newEntry.IsPostingTypeManual);
                }
                finally
                {
                    if (Directory.Exists(temp))
                    {
                        Directory.Delete(temp, true);
                    }
                }
            }
            finally
            {
                conn.Dispose();
            }
        }

        /// <summary>
        /// Full export/import round-trip (replaceExisting): the manual contact provenance flag of a draft
        /// entry survives the backup cycle with the contact id remapped — covering both the v3 construction
        /// path and the aggregate apply path via AssignBackupDto.
        /// </summary>
        [Fact]
        public async Task BackupRestore_ContactManualFlag_RoundTrip()
        {
            await using var db = CreateDb(out var conn);
            try
            {
                var userId = Guid.NewGuid();
                var user = new FinanceManager.Domain.Users.User("u", "h", true);
                FinanceManager.Tests.TestHelpers.TestEntityHelper.SetEntityId(user, userId);
                db.Users.Add(user);

                var contact = new Contact(userId, "Kontakt A", ContactType.Person, null, null);
                db.Contacts.Add(contact);
                await db.SaveChangesAsync(CancellationToken.None);

                var draft = new StatementDraft(userId, "file.csv", null, null);
                var entry = draft.AddEntry(DateTime.Today, 12m, "Zahlung", "Kontakt A", DateTime.Today, "EUR", "Buchung", false);
                entry.AssignContactWithoutAccounting(contact.Id, manual: true);
                db.StatementDrafts.Add(draft);
                await db.SaveChangesAsync(CancellationToken.None);
                db.ChangeTracker.Clear();

                var temp = Path.Combine(Path.GetTempPath(), "fmtests", Guid.NewGuid().ToString());
                try
                {
                    var svc = CreateBackupService(db, temp);
                    var ndjson = await ReadBackupNdjsonAsync(db, svc, userId, temp);
                    db.ChangeTracker.Clear();

                    using var stream = new MemoryStream(Encoding.UTF8.GetBytes(ndjson));
                    var importer = CreateImportService(db);
                    await importer.ImportAsync(userId, stream, replaceExisting: true, CancellationToken.None);
                    db.ChangeTracker.Clear();

                    var newEntry = await db.StatementDraftEntries.SingleAsync(CancellationToken.None);
                    Assert.True(newEntry.IsContactManual);
                    Assert.NotNull(newEntry.ContactId);
                    // contact reference was remapped onto the re-created contact
                    var newContact = await db.Contacts.SingleAsync(c => c.Name == "Kontakt A", CancellationToken.None);
                    Assert.Equal(newContact.Id, newEntry.ContactId);
                }
                finally
                {
                    if (Directory.Exists(temp))
                    {
                        Directory.Delete(temp, true);
                    }
                }
            }
            finally
            {
                conn.Dispose();
            }
        }

        /// <summary>
        /// An old backup payload without the IsContactManual member stays readable and imports the flag with
        /// its default value false.
        /// </summary>
        [Fact]
        public async Task BackupImport_OldPayloadWithoutContactManual_DefaultsFalse()
        {
            await using var db = CreateDb(out var conn);
            try
            {
                var userId = Guid.NewGuid();
                var oldContactId = Guid.NewGuid();
                var oldDraftId = Guid.NewGuid();

                var data = new
                {
                    Contacts = new[]
                    {
                        new Contact.ContactBackupDto(oldContactId, userId, "Kontakt A", ContactType.Person, null, null, false, null)
                    },
                    StatementDrafts = new[]
                    {
                        new
                        {
                            Id = oldDraftId,
                            OwnerUserId = userId,
                            OriginalFileName = "alt.csv",
                            AccountName = (string?)null,
                            Description = (string?)null,
                            DetectedAccountId = (Guid?)null,
                            Status = StatementDraftStatus.Draft,
                            UploadGroupId = (Guid?)null,
                            CreatedUtc = DateTime.UtcNow,
                            ModifiedUtc = (DateTime?)null,
                            Entries = Array.Empty<object>(),
                            IsPreliminary = false
                        }
                    },
                    StatementDraftEntries = new[]
                    {
                        // No IsContactManual member -> default false expected.
                        new
                        {
                            Id = Guid.NewGuid(),
                            DraftId = oldDraftId,
                            CreatedUtc = DateTime.UtcNow,
                            ModifiedUtc = (DateTime?)null,
                            BookingDate = DateTime.Today,
                            ValutaDate = (DateTime?)null,
                            Amount = 12m,
                            Subject = "Zahlung",
                            RecipientName = (string?)null,
                            CurrencyCode = "EUR",
                            BookingDescription = (string?)null,
                            IsAnnounced = false,
                            IsCostNeutral = false,
                            Status = StatementDraftEntryStatus.Open,
                            ContactId = (Guid?)oldContactId,
                            SavingsPlanId = (Guid?)null,
                            ArchiveSavingsPlanOnBooking = false,
                            SplitDraftId = (Guid?)null,
                            SecurityId = (Guid?)null,
                            SecurityTransactionType = (SecurityTransactionType?)null,
                            SecurityQuantity = (decimal?)null,
                            SecurityFeeAmount = (decimal?)null,
                            SecurityTaxAmount = (decimal?)null
                        }
                    }
                };

                await ImportPayloadAsync(db, userId, data);

                var entry = await db.StatementDraftEntries.SingleAsync(CancellationToken.None);
                Assert.NotNull(entry.ContactId);
                Assert.False(entry.IsContactManual);
            }
            finally
            {
                conn.Dispose();
            }
        }
    }
}
