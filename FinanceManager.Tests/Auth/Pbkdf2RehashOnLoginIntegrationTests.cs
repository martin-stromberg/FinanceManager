using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Auth;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceManager.Tests.Auth;

/// <summary>
/// Integration coverage of the transparent hash migration on login: a real ASP.NET Identity stack
/// (<see cref="UserManager{TUser}"/> with Entity Framework stores and the production
/// <see cref="Pbkdf2IdentityPasswordHasher"/>) over an in-memory database. Proves that
/// <c>UserManager.CheckPasswordAsync</c> - the exact path <c>SignInManager.PasswordSignInAsync</c>
/// uses in <c>UserAuthService.LoginAsync</c> - rehashes and persists an outdated hash with the
/// current iteration count when verification signals <c>SuccessRehashNeeded</c>, and that a second
/// login verifies against the upgraded hash.
/// </summary>
public sealed class Pbkdf2RehashOnLoginIntegrationTests
{
    private const int LegacyIterations = 100_000;

    private static (UserManager<User> userManager, AppDbContext db, ServiceProvider provider) CreateIdentityStack()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddIdentityCore<User>()
            .AddEntityFrameworkStores<AppDbContext>();
        services.AddScoped<IPasswordHasher<User>, Pbkdf2IdentityPasswordHasher>();
        var sp = services.BuildServiceProvider();
        return (sp.GetRequiredService<UserManager<User>>(), sp.GetRequiredService<AppDbContext>(), sp);
    }

    /// <summary>
    /// Builds a stored-hash string in the <c>pbkdf2|iterations|salt|key</c> format with an explicit,
    /// outdated iteration count - mirroring hashes created before the OWASP-driven iteration increase.
    /// </summary>
    /// <param name="password">The plain-text password to derive the key from.</param>
    /// <param name="iterations">The outdated iteration count to embed in the hash.</param>
    /// <returns>A stored-hash string in the <c>pbkdf2|iterations|salt|key</c> format.</returns>
    private static string CreateLegacyHash(string password, int iterations)
    {
        var salt = new byte[16];
        using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
        {
            rng.GetBytes(salt);
        }
        var key = KeyDerivation.Pbkdf2(password, salt, KeyDerivationPrf.HMACSHA256, iterations, 32);
        return $"pbkdf2|{iterations}|{Convert.ToBase64String(salt)}|{Convert.ToBase64String(key)}";
    }

    private static int StoredIterationsOf(string hash) => int.Parse(hash.Split('|')[1]);

    /// <summary>
    /// Full migration happy path: a user whose stored hash still uses the former 100,000 iteration
    /// count logs in with the correct password. Verification succeeds and the persisted hash is
    /// transparently replaced by one with the current iteration count (600,000) - without any manual
    /// migration or password change. A second login verifies against the upgraded hash and triggers
    /// no further rehash.
    /// </summary>
    [Fact]
    public async Task CheckPassword_LegacyHash_RehashesPersistsAndVerifiesSecondLogin()
    {
        var (userManager, db, provider) = CreateIdentityStack();
        using var _ = provider;
        var user = new User("legacyuser", CreateLegacyHash("secret-pw", LegacyIterations), false);
        db.Users.Add(user);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var firstCheck = await userManager.CheckPasswordAsync(user, "secret-pw");
        Assert.True(firstCheck, "legacy hash with correct password must verify");

        db.ChangeTracker.Clear();
        var reloaded = await db.Users.SingleAsync(u => u.Id == user.Id, TestContext.Current.CancellationToken);
        var upgradedIterations = StoredIterationsOf(reloaded.PasswordHash!);
        Assert.True(upgradedIterations >= 600_000,
            $"stored hash should have been rehashed to the current iteration count, found {upgradedIterations}");

        var secondCheck = await userManager.CheckPasswordAsync(reloaded, "secret-pw");
        Assert.True(secondCheck, "second login must verify against the upgraded hash");

        db.ChangeTracker.Clear();
        var afterSecond = await db.Users.SingleAsync(u => u.Id == user.Id, TestContext.Current.CancellationToken);
        Assert.Equal(reloaded.PasswordHash, afterSecond.PasswordHash);
    }

    /// <summary>
    /// Failure invariant of the migration: a wrong password against a legacy hash fails verification
    /// and must leave the stored hash untouched - a failed attempt must never overwrite the hash.
    /// </summary>
    [Fact]
    public async Task CheckPassword_LegacyHash_WrongPassword_KeepsStoredHashUntouched()
    {
        var (userManager, db, provider) = CreateIdentityStack();
        using var _ = provider;
        var legacyHash = CreateLegacyHash("secret-pw", LegacyIterations);
        var user = new User("legacyuser2", legacyHash, false);
        db.Users.Add(user);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var check = await userManager.CheckPasswordAsync(user, "wrong-pw");
        Assert.False(check);

        db.ChangeTracker.Clear();
        var reloaded = await db.Users.SingleAsync(u => u.Id == user.Id, TestContext.Current.CancellationToken);
        Assert.Equal(legacyHash, reloaded.PasswordHash);
    }
}
