using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FinanceManager.Application.Aggregates;
using FinanceManager.Application.Setup;
using FinanceManager.Application.Statements;
using FinanceManager.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace FinanceManager.Tests.Infrastructure
{
    /// <summary>
    /// Covers <c>SetupImportService.ImportAsync</c>, the initial-setup counterpart to <c>BackupService</c>'s restore
    /// path used to seed a fresh installation from a previously exported backup's NDJSON payload.
    /// </summary>
    public sealed class SetupImportServiceTests
    {
        /// <summary>
        /// Verifies that importing a backup payload restores both category-direct and purpose-direct budget rules
        /// (<c>BudgetCategoryId</c> vs. <c>BudgetPurposeId</c> set) - a setup import that only handled one of the two
        /// rule shapes would silently lose part of the user's budget configuration when moving to a new instance.
        /// </summary>
        [Fact]
        public async Task ImportAsync_RestoresBudgetRulesForPurposeAndCategory()
        {
            // Arrange
            var conn = new SqliteConnection("DataSource=:memory:");
            conn.Open();
            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
            await using var db = new AppDbContext(options);
            db.Database.EnsureCreated();

            var userId = Guid.NewGuid();
            var categoryId = Guid.NewGuid();
            var purposeId = Guid.NewGuid();

            var data = new
            {
                BudgetCategories = new[]
                {
                    new { Id = categoryId, Name = "Arbeit" }
                },
                BudgetPurposes = new[]
                {
                    new { Id = purposeId, Name = "Gehalt", SourceType = 0, SourceId = Guid.NewGuid() }
                },
                BudgetRules = new[]
                {
                    new
                    {
                        Id = Guid.NewGuid(),
                        BudgetCategoryId = (Guid?)categoryId,
                        BudgetPurposeId = (Guid?)null,
                        Amount = 5000m,
                        Interval = 0,
                        CustomIntervalMonths = (int?)null,
                        StartDate = new DateOnly(2026, 1, 1),
                        EndDate = (DateOnly?)null
                    },
                    new
                    {
                        Id = Guid.NewGuid(),
                        BudgetCategoryId = (Guid?)null,
                        BudgetPurposeId = (Guid?)purposeId,
                        Amount = 5000m,
                        Interval = 0,
                        CustomIntervalMonths = (int?)null,
                        StartDate = new DateOnly(2026, 1, 1),
                        EndDate = (DateOnly?)null
                    }
                }
            };

            var dataJson = JsonSerializer.Serialize(data, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            var meta = "{\"Type\":\"Backup\",\"Version\":3}";
            var fullJson = meta + "\n" + dataJson;

            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(fullJson));

            var statementDraftMock = new Mock<IStatementDraftService>();
            var aggregateMock = new Mock<IPostingAggregateService>();
            aggregateMock
                .Setup(x => x.RebuildForUserAsync(It.IsAny<Guid>(), It.IsAny<Action<int, int>>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var svc = new global::SetupImportService(
                db,
                statementDraftMock.Object,
                aggregateMock.Object,
                NullLogger<global::SetupImportService>.Instance);

            // Act
            await svc.ImportAsync(userId, stream, replaceExisting: false, CancellationToken.None);

            // Assert
            var rules = db.BudgetRules.ToList();
            Assert.Equal(2, (rules).Count());
            Assert.Single(rules, r => r.BudgetCategoryId.HasValue);
            Assert.Single(rules, r => r.BudgetPurposeId.HasValue);
        }

        /// <summary>
        /// Verifies that importing a budget rule payload carrying <c>PurposePattern</c> and
        /// <c>PurposePatternIsRegex</c> restores both fields - previously the DTO fields were
        /// silently dropped on restore.
        /// </summary>
        [Fact]
        public async Task ImportAsync_RestoresBudgetRulePattern()
        {
            // Arrange
            var conn = new SqliteConnection("DataSource=:memory:");
            conn.Open();
            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
            await using var db = new AppDbContext(options);
            db.Database.EnsureCreated();

            var userId = Guid.NewGuid();
            var categoryId = Guid.NewGuid();

            var data = new
            {
                BudgetCategories = new[]
                {
                    new { Id = categoryId, Name = "Arbeit" }
                },
                BudgetRules = new[]
                {
                    new
                    {
                        Id = Guid.NewGuid(),
                        BudgetCategoryId = (Guid?)categoryId,
                        BudgetPurposeId = (Guid?)null,
                        Amount = 5000m,
                        Interval = 0,
                        CustomIntervalMonths = (int?)null,
                        StartDate = new DateOnly(2026, 1, 1),
                        EndDate = (DateOnly?)null,
                        PurposePattern = (string?)"^Gehalt.*",
                        PurposePatternIsRegex = true
                    }
                }
            };

            var dataJson = JsonSerializer.Serialize(data, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            var meta = "{\"Type\":\"Backup\",\"Version\":3}";
            var fullJson = meta + "\n" + dataJson;

            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(fullJson));

            var statementDraftMock = new Mock<IStatementDraftService>();
            var aggregateMock = new Mock<IPostingAggregateService>();
            aggregateMock
                .Setup(x => x.RebuildForUserAsync(It.IsAny<Guid>(), It.IsAny<Action<int, int>>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var svc = new global::SetupImportService(
                db,
                statementDraftMock.Object,
                aggregateMock.Object,
                NullLogger<global::SetupImportService>.Instance);

            // Act
            await svc.ImportAsync(userId, stream, replaceExisting: false, CancellationToken.None);

            // Assert
            var rule = db.BudgetRules.Single();
            Assert.Equal("^Gehalt.*", rule.PurposePattern);
            Assert.True(rule.PurposePatternIsRegex);
        }

        /// <summary>
        /// Verifies that a backup posting whose four target references (<c>AccountId</c>, <c>ContactId</c>,
        /// <c>SavingsPlanId</c>, <c>SecurityId</c>) cannot be remapped - because the referenced entities are
        /// not part of the backup - is skipped instead of being imported as an orphaned row: the import
        /// completes successfully and <c>db.Postings</c> stays empty.
        /// </summary>
        [Fact]
        public async Task ImportAsync_SkipsPosting_WhenAllRemappedReferencesAreNull()
        {
            // Arrange
            var conn = new SqliteConnection("DataSource=:memory:");
            conn.Open();
            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
            await using var db = new AppDbContext(options);
            db.Database.EnsureCreated();

            var userId = Guid.NewGuid();

            var data = new
            {
                Postings = new[]
                {
                    new
                    {
                        Id = Guid.NewGuid(),
                        SourceId = Guid.NewGuid(),
                        Kind = 0,
                        AccountId = (Guid?)Guid.NewGuid(),
                        ContactId = (Guid?)null,
                        SavingsPlanId = (Guid?)null,
                        SecurityId = (Guid?)null,
                        BookingDate = new DateTime(2025, 1, 15),
                        ValutaDate = new DateTime(2025, 1, 15),
                        Amount = 100m,
                        OriginalAmount = (decimal?)null,
                        Subject = (string?)null,
                        RecipientName = (string?)null,
                        Description = (string?)null,
                        SecuritySubType = (int?)null,
                        Quantity = (decimal?)null,
                        GroupId = (Guid?)null,
                        ParentId = (Guid?)null,
                        LinkedPostingId = (Guid?)null,
                        ReversedByPostingId = (Guid?)null,
                        ReversalForPostingId = (Guid?)null,
                        ReversedByUserId = (Guid?)null,
                        ReversedAtUtc = (DateTime?)null,
                        IsPreliminary = false,
                        SavingsPlanSubType = (int?)null
                    }
                }
            };

            var dataJson = JsonSerializer.Serialize(data, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            var meta = "{\"Type\":\"Backup\",\"Version\":3}";
            var fullJson = meta + "\n" + dataJson;

            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(fullJson));

            var statementDraftMock = new Mock<IStatementDraftService>();
            var aggregateMock = new Mock<IPostingAggregateService>();
            aggregateMock
                .Setup(x => x.RebuildForUserAsync(It.IsAny<Guid>(), It.IsAny<Action<int, int>>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var svc = new global::SetupImportService(
                db,
                statementDraftMock.Object,
                aggregateMock.Object,
                NullLogger<global::SetupImportService>.Instance);

            // Act
            await svc.ImportAsync(userId, stream, replaceExisting: false, CancellationToken.None);

            // Assert
            Assert.Empty(db.Postings);
        }

        /// <summary>
        /// Verifies that entity references stored in a report favorite's filter lists
        /// (<c>ContactIdsCsv</c>, <c>AccountIdsCsv</c>, ...) are remapped to the ids of the newly
        /// imported entities: imported entities always receive fresh ids, so keeping the backup
        /// ids would leave the favorite filtering on non-existent rows (empty selection, "No data").
        /// Filter ids without a counterpart in the backup are dropped.
        /// </summary>
        [Fact]
        public async Task ImportAsync_RemapsReportFavoriteFilterEntityIds()
        {
            // Arrange
            var conn = new SqliteConnection("DataSource=:memory:");
            conn.Open();
            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
            await using var db = new AppDbContext(options);
            db.Database.EnsureCreated();

            var userId = Guid.NewGuid();
            var contactId = Guid.NewGuid();
            var staleId = Guid.NewGuid();

            var data = new
            {
                Contacts = new[]
                {
                    new
                    {
                        Id = contactId,
                        OwnerUserId = Guid.NewGuid(),
                        Name = "Alice",
                        Type = 2,
                        CategoryId = (Guid?)null,
                        Description = (string?)null,
                        IsPaymentIntermediary = false,
                        SymbolAttachmentId = (Guid?)null
                    }
                },
                ReportFavorites = new[]
                {
                    new
                    {
                        Id = Guid.NewGuid(),
                        OwnerUserId = Guid.NewGuid(),
                        Name = "Kontaktbericht",
                        PostingKind = 1,
                        IncludeCategory = false,
                        Interval = 0,
                        Take = 24,
                        ComparePrevious = false,
                        CompareYear = false,
                        CompareProjection = false,
                        ShowChart = true,
                        Expandable = true,
                        PostingKindsCsv = (string?)null,
                        AccountIdsCsv = (string?)null,
                        ContactIdsCsv = $"{contactId},{staleId}",
                        SavingsPlanIdsCsv = (string?)null,
                        SecurityIdsCsv = (string?)null,
                        ContactCategoryIdsCsv = (string?)null,
                        SavingsPlanCategoryIdsCsv = (string?)null,
                        SecurityCategoryIdsCsv = (string?)null,
                        SecuritySubTypesCsv = (string?)null,
                        IncludeDividendRelated = (bool?)null,
                        UseValutaDate = false
                    }
                }
            };

            var dataJson = JsonSerializer.Serialize(data, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            var meta = "{\"Type\":\"Backup\",\"Version\":3}";
            var fullJson = meta + "\n" + dataJson;

            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(fullJson));

            var statementDraftMock = new Mock<IStatementDraftService>();
            var aggregateMock = new Mock<IPostingAggregateService>();
            aggregateMock
                .Setup(x => x.RebuildForUserAsync(It.IsAny<Guid>(), It.IsAny<Action<int, int>>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var svc = new global::SetupImportService(
                db,
                statementDraftMock.Object,
                aggregateMock.Object,
                NullLogger<global::SetupImportService>.Instance);

            // Act
            await svc.ImportAsync(userId, stream, replaceExisting: false, CancellationToken.None);

            // Assert
            var contact = db.Contacts.Single();
            Assert.NotEqual(contactId, contact.Id);
            var fav = db.ReportFavorites.Single();
            Assert.Equivalent(new[] { contact.Id }, fav.GetFilters().ContactIds, strict: true);
        }

        /// <summary>
        /// Verifies that posting <c>GroupId</c> values are remapped per import just like every entity id:
        /// group members of the same backup group keep sharing one fresh group id, but the fresh id
        /// differs from the backup id, and two independent imports of the same backup never form a
        /// shared posting group. Without the remapping, identical backups imported by different users
        /// would form cross-tenant posting groups, and a group is always reversed as a whole.
        /// </summary>
        [Fact]
        public async Task ImportAsync_RemapsPostingGroupIdsPerImport()
        {
            // Arrange
            var conn = new SqliteConnection("DataSource=:memory:");
            conn.Open();
            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
            await using var db = new AppDbContext(options);
            db.Database.EnsureCreated();

            var contactId = Guid.NewGuid();
            var backupGroupId = Guid.NewGuid();

            object BuildPayload() => new
            {
                Contacts = new[]
                {
                    new
                    {
                        Id = contactId,
                        OwnerUserId = Guid.NewGuid(),
                        Name = "Alice",
                        Type = 2,
                        CategoryId = (Guid?)null,
                        Description = (string?)null,
                        IsPaymentIntermediary = false,
                        SymbolAttachmentId = (Guid?)null
                    }
                },
                Postings = new[]
                {
                    new
                    {
                        Id = Guid.NewGuid(),
                        SourceId = Guid.NewGuid(),
                        Kind = 1,
                        AccountId = (Guid?)null,
                        ContactId = (Guid?)contactId,
                        SavingsPlanId = (Guid?)null,
                        SecurityId = (Guid?)null,
                        BookingDate = new DateTime(2025, 1, 15),
                        ValutaDate = new DateTime(2025, 1, 15),
                        Amount = 100m,
                        OriginalAmount = (decimal?)null,
                        Subject = (string?)"A",
                        RecipientName = (string?)null,
                        Description = (string?)null,
                        SecuritySubType = (int?)null,
                        Quantity = (decimal?)null,
                        GroupId = (Guid?)backupGroupId,
                        ParentId = (Guid?)null,
                        LinkedPostingId = (Guid?)null,
                        ReversedByPostingId = (Guid?)null,
                        ReversalForPostingId = (Guid?)null,
                        ReversedByUserId = (Guid?)null,
                        ReversedAtUtc = (DateTime?)null,
                        IsPreliminary = false,
                        SavingsPlanSubType = (int?)null
                    },
                    new
                    {
                        Id = Guid.NewGuid(),
                        SourceId = Guid.NewGuid(),
                        Kind = 1,
                        AccountId = (Guid?)null,
                        ContactId = (Guid?)contactId,
                        SavingsPlanId = (Guid?)null,
                        SecurityId = (Guid?)null,
                        BookingDate = new DateTime(2025, 1, 15),
                        ValutaDate = new DateTime(2025, 1, 15),
                        Amount = -100m,
                        OriginalAmount = (decimal?)null,
                        Subject = (string?)"B",
                        RecipientName = (string?)null,
                        Description = (string?)null,
                        SecuritySubType = (int?)null,
                        Quantity = (decimal?)null,
                        GroupId = (Guid?)backupGroupId,
                        ParentId = (Guid?)null,
                        LinkedPostingId = (Guid?)null,
                        ReversedByPostingId = (Guid?)null,
                        ReversalForPostingId = (Guid?)null,
                        ReversedByUserId = (Guid?)null,
                        ReversedAtUtc = (DateTime?)null,
                        IsPreliminary = false,
                        SavingsPlanSubType = (int?)null
                    }
                }
            };

            async Task ImportOnceAsync(Guid userId)
            {
                var dataJson = JsonSerializer.Serialize(BuildPayload(), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                var fullJson = "{\"Type\":\"Backup\",\"Version\":3}" + "\n" + dataJson;
                using var stream = new MemoryStream(Encoding.UTF8.GetBytes(fullJson));
                var statementDraftMock = new Mock<IStatementDraftService>();
                var aggregateMock = new Mock<IPostingAggregateService>();
                aggregateMock
                    .Setup(x => x.RebuildForUserAsync(It.IsAny<Guid>(), It.IsAny<Action<int, int>>(), It.IsAny<CancellationToken>()))
                    .Returns(Task.CompletedTask);
                var svc = new global::SetupImportService(
                    db,
                    statementDraftMock.Object,
                    aggregateMock.Object,
                    NullLogger<global::SetupImportService>.Instance);
                await svc.ImportAsync(userId, stream, replaceExisting: false, CancellationToken.None);
            }

            // Act – two users import the identical backup
            var firstUserId = Guid.NewGuid();
            var secondUserId = Guid.NewGuid();
            await ImportOnceAsync(firstUserId);
            await ImportOnceAsync(secondUserId);

            // Assert
            var postings = db.Postings.ToList();
            Assert.Equal(4, postings.Count);
            // each import forms exactly one group of two members — two imports never share a group
            var groups = postings.GroupBy(p => p.GroupId).ToList();
            Assert.Equal(2, groups.Count);
            Assert.All(groups, g => Assert.Equal(2, g.Count()));
            // the fresh group ids never equal the backup group id
            Assert.All(groups, g => Assert.NotEqual(backupGroupId, g.Key));
        }

        /// <summary>
        /// Manual FX rates and the reconciliation protocol form additional main import steps. Replacing
        /// imports report 45 main steps including clearing; merging imports report 44 because clearing is absent.
        /// </summary>
        /// <param name="replaceExisting">Gibt an, ob der Import vorhandene Daten ersetzt.</param>
        /// <param name="expectedTotal">Erwartete Gesamtzahl der gemeldeten Importschritte.</param>
        [Theory]
        [InlineData(true, 45)]
        [InlineData(false, 44)]
        public async Task ImportAsync_ShouldReportProtocolStepInTotal(bool replaceExisting, int expectedTotal)
        {
            var conn = new SqliteConnection("DataSource=:memory:");
            conn.Open();
            await using (conn)
            {
                var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
                await using var db = new AppDbContext(options);
                db.Database.EnsureCreated();

                var aggregateMock = new Mock<IPostingAggregateService>();
                aggregateMock
                    .Setup(x => x.RebuildForUserAsync(It.IsAny<Guid>(), It.IsAny<Action<int, int>>(), It.IsAny<CancellationToken>()))
                    .Returns(Task.CompletedTask);
                var svc = new global::SetupImportService(
                    db,
                    new Mock<IStatementDraftService>().Object,
                    aggregateMock.Object,
                    NullLogger<global::SetupImportService>.Instance);
                var totals = new List<int>();
                svc.ProgressChanged += (_, progress) => totals.Add(progress.Total);

                var payload = "{\"Type\":\"Backup\",\"Version\":3}\n{}";
                using var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload));
                await svc.ImportAsync(Guid.NewGuid(), stream, replaceExisting, CancellationToken.None);

                Assert.NotEmpty(totals);
                Assert.All(totals, total => Assert.Equal(expectedTotal, total));
            }
        }
    }
}
