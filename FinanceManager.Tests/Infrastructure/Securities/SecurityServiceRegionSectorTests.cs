using FinanceManager.Domain.Securities;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Securities;
using FinanceManager.Infrastructure.Securities.ReturnAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinanceManager.Tests.Infrastructure.Securities;

/// <summary>
/// Tests that <see cref="SecurityService.CreateAsync"/> and <see cref="SecurityService.UpdateAsync"/>
/// correctly persist the <c>Region</c>/<c>Sector</c> fields and return them via <see cref="FinanceManager.Shared.Dtos.Securities.SecurityDto"/>.
/// </summary>
public sealed class SecurityServiceRegionSectorTests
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
    /// CreateAsync persists Region/Sector and returns them in the resulting DTO.
    /// </summary>
    [Fact]
    public async Task CreateAsync_ShouldPersistAndReturnRegionAndSector()
    {
        var (db, sut, ownerUserId) = CreateSut();

        var dto = await sut.CreateAsync(ownerUserId, "Apple", "US0378331005", null, null, "USD", null, CancellationToken.None, region: "Nordamerika", sector: "Technologie");

        Assert.Equal("Nordamerika", dto.Region);
        Assert.Equal("Technologie", dto.Sector);

        var stored = await db.Securities.AsNoTracking().SingleAsync(s => s.Id == dto.Id, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("Nordamerika", stored.Region);
        Assert.Equal("Technologie", stored.Sector);
    }

    /// <summary>
    /// CreateAsync without Region/Sector persists them as null and returns null in the DTO.
    /// </summary>
    [Fact]
    public async Task CreateAsync_ShouldPersistNullRegionAndSector_WhenNotProvided()
    {
        var (db, sut, ownerUserId) = CreateSut();

        var dto = await sut.CreateAsync(ownerUserId, "Apple", "US0378331005", null, null, "USD", null, CancellationToken.None);

        Assert.Null(dto.Region);
        Assert.Null(dto.Sector);
    }

    /// <summary>
    /// UpdateAsync persists changed Region/Sector values and returns them in the resulting DTO.
    /// </summary>
    [Fact]
    public async Task UpdateAsync_ShouldPersistAndReturnUpdatedRegionAndSector()
    {
        var (db, sut, ownerUserId) = CreateSut();
        var created = await sut.CreateAsync(ownerUserId, "Apple", "US0378331005", null, null, "USD", null, CancellationToken.None, region: "Nordamerika", sector: "Technologie");

        var updated = await sut.UpdateAsync(created.Id, ownerUserId, "Apple Inc.", "US0378331005", null, null, "USD", null, CancellationToken.None, region: "Europa", sector: "Pharma");

        Assert.NotNull(updated);
        Assert.Equal("Europa", updated!.Region);
        Assert.Equal("Pharma", updated.Sector);

        var stored = await db.Securities.AsNoTracking().SingleAsync(s => s.Id == created.Id, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("Europa", stored.Region);
        Assert.Equal("Pharma", stored.Sector);
    }

    /// <summary>
    /// UpdateAsync can clear previously set Region/Sector values by passing null.
    /// </summary>
    [Fact]
    public async Task UpdateAsync_ShouldClearRegionAndSector_WhenNullIsPassed()
    {
        var (db, sut, ownerUserId) = CreateSut();
        var created = await sut.CreateAsync(ownerUserId, "Apple", "US0378331005", null, null, "USD", null, CancellationToken.None, region: "Nordamerika", sector: "Technologie");

        var updated = await sut.UpdateAsync(created.Id, ownerUserId, "Apple Inc.", "US0378331005", null, null, "USD", null, CancellationToken.None, region: null, sector: null);

        Assert.NotNull(updated);
        Assert.Null(updated!.Region);
        Assert.Null(updated.Sector);
    }
}
