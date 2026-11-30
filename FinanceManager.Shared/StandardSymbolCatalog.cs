using System.Linq;

namespace FinanceManager.Shared;

/// <summary>
/// Embedded, cross-user catalog of standard symbols. The catalog is a global, user-independent
/// pool of static assets shipped under <c>wwwroot/icons/symbols/</c>: selecting an entry stores
/// the fixed catalog <see cref="Guid"/> directly as the entity's <c>SymbolAttachmentId</c>;
/// the attachment download endpoint resolves catalog ids to the static file, so every existing
/// render path (<c>api/attachments/{id}/download</c>) works unchanged and no attachment copies
/// are created. Because the pool is shared across users it is documented here and in
/// <c>Docs/development.md</c> (global data pool rule).
/// </summary>
public static class StandardSymbolCatalog
{
    /// <summary>
    /// All catalog entries in display order.
    /// </summary>
    public static readonly IReadOnlyList<StandardSymbolEntry> Entries = new[]
    {
        new StandardSymbolEntry(new Guid("8f2c1a4e-7b3d-4e5f-9a6b-0c1d2e3f4a5b"), "bank", "icons/symbols/bank.svg", "StandardSymbol_Bank"),
        new StandardSymbolEntry(new Guid("0a1b2c3d-4e5f-4a6b-8c7d-9e0f1a2b3c4d"), "creditcard", "icons/symbols/creditcard.svg", "StandardSymbol_CreditCard"),
        new StandardSymbolEntry(new Guid("5d4c3b2a-1f0e-4d5c-9b8a-7f6e5d4c3b2a"), "piggybank", "icons/symbols/piggybank.svg", "StandardSymbol_PiggyBank"),
        new StandardSymbolEntry(new Guid("9e8d7c6b-5a4f-4e3d-2c1b-0a9f8e7d6c5b"), "wallet", "icons/symbols/wallet.svg", "StandardSymbol_Wallet"),
        new StandardSymbolEntry(new Guid("3b4c5d6e-7f8a-4b9c-0d1e-2f3a4b5c6d7e"), "coins", "icons/symbols/coins.svg", "StandardSymbol_Coins"),
        new StandardSymbolEntry(new Guid("6f5e4d3c-2b1a-4f0e-9d8c-7b6a5f4e3d2c"), "safe", "icons/symbols/safe.svg", "StandardSymbol_Safe")
    };

    /// <summary>
    /// Resolves a catalog entry by its fixed identifier.
    /// </summary>
    /// <param name="id">Identifier to look up.</param>
    /// <param name="entry">The resolved entry when found.</param>
    /// <returns><c>true</c> when <paramref name="id"/> belongs to the catalog; otherwise <c>false</c>.</returns>
    public static bool TryGetEntry(Guid id, out StandardSymbolEntry? entry)
    {
        entry = Entries.FirstOrDefault(e => e.Id == id);
        return entry != null;
    }
}
