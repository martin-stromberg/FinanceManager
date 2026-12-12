using FinanceManager.Web.Services;
using Microsoft.AspNetCore.Components;

namespace FinanceManager.Tests.TestHelpers;

/// <summary>
/// No-op <see cref="IFmCssVarsInterop"/> for bUnit component tests (Issue #672): the CSSOM
/// bridge only enhances rendered markup with custom properties, which bUnit cannot evaluate,
/// so component tests register this fake instead of the JS-backed implementation.
/// </summary>
public sealed class NoOpFmCssVarsInterop : IFmCssVarsInterop
{
    /// <summary>Number of <see cref="ApplyAsync"/> calls observed.</summary>
    public int ApplyCalls { get; private set; }

    /// <inheritdoc />
    public ValueTask ApplyAsync(ElementReference root, CancellationToken ct = default)
    {
        ApplyCalls++;
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask ClearAsync(ElementReference root, CancellationToken ct = default)
    {
        return ValueTask.CompletedTask;
    }
}
