using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Securities;
using FinanceManager.Infrastructure.Securities.ReturnAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinanceManager.Tests.Infrastructure.Securities;

/// <summary>
/// Tests that <see cref="SecurityService.UnarchiveAsync"/> reactivates an archived
/// security owner-scoped and returns <see langword="false"/> for the no-op cases
/// (already active, not found / foreign owner) — mirroring the
/// <see cref="SecurityService.ArchiveAsync"/> contract.
/// </summary>
public sealed class SecurityServiceUnarchiveTests
{
    private static (AppDbContext db, SecurityService sut, Guid ownerUserId) CreateSut()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        var db = new AppDbContext(options);
        var owner = new User("owner", "hash", true);
        db.Users.Add(owner);
        db.SaveChanges();

        return (db, new SecurityService(db, new EffectiveSecurityTransactionService(db, NullLogger<EffectiveSecurityTransactionService>.Instance)), owner.Id);
    }

    /// <summary>
    /// An archived security is reactivated: <c>true</c> result, persisted
    /// <c>IsActive=true</c> and <c>ArchivedUtc=null</c>.
    /// </summary>
    [Fact]
    public async Task UnarchiveAsync_ShouldReactivate_WhenArchived()
    {
        var (db, sut, ownerUserId) = CreateSut();
        var created = await sut.CreateAsync(ownerUserId, "Apple", "US0378331005", null, null, "USD", null, CancellationToken.None);
        Assert.True((await sut.ArchiveAsync(created.Id, ownerUserId, CancellationToken.None)));

        var result = await sut.UnarchiveAsync(created.Id, ownerUserId, CancellationToken.None);

        Assert.True(result);
        var stored = await db.Securities.AsNoTracking().SingleAsync(s => s.Id == created.Id, cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(stored.IsActive);
        Assert.Null(stored.ArchivedUtc);
    }

    /// <summary>
    /// Unarchiving an already active security is a no-op returning <see langword="false"/>.
    /// </summary>
    [Fact]
    public async Task UnarchiveAsync_ShouldReturnFalse_WhenAlreadyActive()
    {
        var (_, sut, ownerUserId) = CreateSut();
        var created = await sut.CreateAsync(ownerUserId, "Apple", "US0378331005", null, null, "USD", null, CancellationToken.None);

        var result = await sut.UnarchiveAsync(created.Id, ownerUserId, CancellationToken.None);

        Assert.False(result);
    }

    /// <summary>
    /// A foreign owner's archived security is invisible to the caller — same
    /// <see langword="false"/> not-found contract as <see cref="SecurityService.ArchiveAsync"/>.
    /// </summary>
    [Fact]
    public async Task UnarchiveAsync_ShouldReturnFalse_WhenForeignOwned()
    {
        var (db, sut, ownerUserId) = CreateSut();
        var foreignOwner = new User("other", "hash", true);
        db.Users.Add(foreignOwner);
        db.SaveChanges();
        var created = await sut.CreateAsync(foreignOwner.Id, "Apple", "US0378331005", null, null, "USD", null, CancellationToken.None);
        Assert.True((await sut.ArchiveAsync(created.Id, foreignOwner.Id, CancellationToken.None)));

        var result = await sut.UnarchiveAsync(created.Id, ownerUserId, CancellationToken.None);

        Assert.False(result);
        var stored = await db.Securities.AsNoTracking().SingleAsync(s => s.Id == created.Id, cancellationToken: TestContext.Current.CancellationToken);
        Assert.False(stored.IsActive);
        Assert.NotNull(stored.ArchivedUtc);
    }
}
