using System.Text;
using System.Text.Json;
using FinanceManager.Application.Aggregates;
using FinanceManager.Application.Statements;
using FinanceManager.Domain.Securities;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Backups;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FinanceManager.Tests.Infrastructure;

/// <summary>
/// Covers backup and restore of user-owned manual FX rates: optional export section,
/// user-scoped restore, separation from the global reference pool and readability of old backups.
/// </summary>
public sealed class ManualCurrencyExchangeRateBackupRestoreTests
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
        var env = new TestHostEnvironment { ContentRootPath = tempDir };
        var services = new ServiceCollection().BuildServiceProvider();
        return new BackupService(db, env, NullLogger<BackupService>.Instance, services);
    }

    private static SetupImportService CreateImportService(AppDbContext db)
    {
        var aggregateMock = new Mock<IPostingAggregateService>();
        aggregateMock
            .Setup(x => x.RebuildForUserAsync(It.IsAny<Guid>(), It.IsAny<Action<int, int>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var statementDraftMock = new Mock<IStatementDraftService>();
        return new SetupImportService(db, statementDraftMock.Object, aggregateMock.Object, NullLogger<SetupImportService>.Instance);
    }

    private static async Task<string> ReadBackupNdjsonAsync(AppDbContext db, BackupService svc, Guid userId, string tempDir)
    {
        var dto = await svc.CreateAsync(userId, ct: CancellationToken.None);
        var rec = db.Backups.Single(b => b.Id == dto.Id);
        var full = Path.Combine(tempDir, "backups", userId.ToString("N"), rec.StoragePath);
        using var fs = File.OpenRead(full);
        using var zip = new System.IO.Compression.ZipArchive(fs, System.IO.Compression.ZipArchiveMode.Read, leaveOpen: false);
        using var es = zip.Entries[0].Open();
        using var ms = new MemoryStream();
        es.CopyTo(ms);
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    /// <summary>
    /// Export of a full backup contains the optional manual-rate section for the backup owner only.
    /// </summary>
    [Fact]
    public async Task CreateAsync_Backup_ContainsManualCurrencyExchangeRatesSection()
    {
        await using var db = CreateDb(out var conn);
        var userId = Guid.NewGuid();
        db.ManualCurrencyExchangeRates.Add(new ManualCurrencyExchangeRate(userId, "USD", new DateTime(2026, 12, 20), 1.20m));
        db.ManualCurrencyExchangeRates.Add(new ManualCurrencyExchangeRate(Guid.NewGuid(), "GBP", new DateTime(2026, 12, 20), 0.80m));
        await db.SaveChangesAsync(CancellationToken.None);

        var temp = Path.Combine(Path.GetTempPath(), "fmtests", Guid.NewGuid().ToString());
        try
        {
            var svc = CreateBackupService(db, temp);
            var ndjson = await ReadBackupNdjsonAsync(db, svc, userId, temp);

            Assert.Contains("\"ManualCurrencyExchangeRates\"", ndjson);
            Assert.Contains("USD", ndjson);
            Assert.DoesNotContain("GBP", ndjson);
        }
        finally
        {
            try { Directory.Delete(temp, true); } catch { }
            conn.Dispose();
        }
    }

    /// <summary>
    /// Import restores manual rates for the importing user while leaving the global reference pool untouched.
    /// </summary>
    [Fact]
    public async Task ImportAsync_RestoresManualRates_WithoutTouchingGlobalPool()
    {
        await using var db = CreateDb(out var conn);
        var userId = Guid.NewGuid();
        db.CurrencyExchangeRates.Add(new CurrencyExchangeRate("USD", new DateTime(2026, 12, 20), 1.10m, "Frankfurter"));
        await db.SaveChangesAsync(CancellationToken.None);
        var createdUtc = new DateTime(2026, 12, 20, 8, 0, 0, DateTimeKind.Utc);
        var data = new
        {
            ManualCurrencyExchangeRates = new[]
            {
                new ManualCurrencyExchangeRate.ManualCurrencyExchangeRateBackupDto(Guid.NewGuid(), Guid.NewGuid(), "usd", new DateTime(2026, 12, 20), 1.20m, createdUtc)
            }
        };
        var payload = "{\"Type\":\"Backup\",\"Version\":3}\n" + JsonSerializer.Serialize(data);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload));

        var svc = CreateImportService(db);
        await svc.ImportAsync(userId, stream, replaceExisting: false, CancellationToken.None);

        var restored = Assert.Single(db.ManualCurrencyExchangeRates);
        Assert.Equal(userId, restored.OwnerUserId);
        Assert.Equal("USD", restored.CurrencyCode);
        Assert.Equal(1.20m, restored.RatePerEur);
        var globalRate = Assert.Single(db.CurrencyExchangeRates);
        Assert.Equal(1.10m, globalRate.RatePerEur);
        conn.Dispose();
    }

    /// <summary>
    /// Import deduplicates repeated owner/currency/date rows inside one backup (last correction wins)
    /// and skips rows violating the manual-rate invariants instead of corrupting the user-owned table.
    /// </summary>
    [Fact]
    public async Task ImportAsync_DuplicateAndInvalidManualRates_DedupesAndSkipsInvalidRows()
    {
        await using var db = CreateDb(out var conn);
        var userId = Guid.NewGuid();
        var createdUtc = new DateTime(2026, 12, 20, 8, 0, 0, DateTimeKind.Utc);
        var date = new DateTime(2026, 12, 20);
        var data = new
        {
            ManualCurrencyExchangeRates = new[]
            {
                new ManualCurrencyExchangeRate.ManualCurrencyExchangeRateBackupDto(Guid.NewGuid(), Guid.NewGuid(), "usd", date, 1.20m, createdUtc),
                new ManualCurrencyExchangeRate.ManualCurrencyExchangeRateBackupDto(Guid.NewGuid(), Guid.NewGuid(), "USD", date, 1.30m, createdUtc),
                new ManualCurrencyExchangeRate.ManualCurrencyExchangeRateBackupDto(Guid.NewGuid(), Guid.NewGuid(), "EUR", date, 1.00m, createdUtc),
                new ManualCurrencyExchangeRate.ManualCurrencyExchangeRateBackupDto(Guid.NewGuid(), Guid.NewGuid(), "USDD", date, 1.00m, createdUtc),
                new ManualCurrencyExchangeRate.ManualCurrencyExchangeRateBackupDto(Guid.NewGuid(), Guid.NewGuid(), "GBP", DateTime.Today.AddDays(1), 0.80m, createdUtc)
            }
        };
        var payload = "{\"Type\":\"Backup\",\"Version\":3}\n" + JsonSerializer.Serialize(data);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload));

        var svc = CreateImportService(db);
        await svc.ImportAsync(userId, stream, replaceExisting: false, CancellationToken.None);

        var restored = Assert.Single(db.ManualCurrencyExchangeRates);
        Assert.Equal("USD", restored.CurrencyCode);
        Assert.Equal(1.30m, restored.RatePerEur);
        conn.Dispose();
    }


    /// <summary>
    /// A replacing import clears previously stored manual rates together with the user's other financial data
    /// before optional backup sections are restored.
    /// </summary>
    [Fact]
    public async Task ImportAsync_ReplaceExisting_ClearsPreviousManualRates()
    {
        await using var db = CreateDb(out var conn);
        var userId = Guid.NewGuid();
        db.ManualCurrencyExchangeRates.Add(new ManualCurrencyExchangeRate(userId, "USD", new DateTime(2026, 12, 20), 1.20m));
        await db.SaveChangesAsync(CancellationToken.None);
        var payload = "{\"Type\":\"Backup\",\"Version\":3}\n{}";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload));

        var svc = CreateImportService(db);
        await svc.ImportAsync(userId, stream, replaceExisting: true, CancellationToken.None);

        Assert.Equal(0, await db.ManualCurrencyExchangeRates.CountAsync(CancellationToken.None));
        conn.Dispose();
    }

    /// <summary>
    /// A backup created before manual FX rates existed still imports cleanly.
    /// </summary>
    [Fact]
    public async Task ImportAsync_PayloadWithoutManualRateSection_StillWorks()
    {
        await using var db = CreateDb(out var conn);
        var userId = Guid.NewGuid();
        var data = new { Accounts = Array.Empty<object>() };
        var payload = "{\"Type\":\"Backup\",\"Version\":3}\n" + JsonSerializer.Serialize(data);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload));

        var svc = CreateImportService(db);
        await svc.ImportAsync(userId, stream, replaceExisting: false, CancellationToken.None);

        Assert.Equal(0, await db.ManualCurrencyExchangeRates.CountAsync(CancellationToken.None));
        conn.Dispose();
    }
}
