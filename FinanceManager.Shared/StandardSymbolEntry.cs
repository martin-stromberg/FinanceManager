namespace FinanceManager.Shared;

/// <summary>
/// A single entry of the <see cref="StandardSymbolCatalog"/>: a fixed identifier mapped to a
/// static asset file shipped with the application and a resource key for its localized title.
/// </summary>
/// <param name="Id">Fixed catalog identifier. This id may be stored as a symbol attachment id on entities and is resolved to the static asset by the attachment download endpoint.</param>
/// <param name="Key">Stable symbolic key of the entry (for diagnostics).</param>
/// <param name="AssetPath">Path of the asset relative to the web root (<c>wwwroot</c>), e.g. <c>icons/symbols/bank.svg</c>.</param>
/// <param name="TitleResourceKey">Resource key used to resolve the localized display title.</param>
/// <returns>The result.</returns>
public sealed record StandardSymbolEntry(Guid Id, string Key, string AssetPath, string TitleResourceKey);
