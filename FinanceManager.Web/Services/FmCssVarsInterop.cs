using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace FinanceManager.Web.Services;

/// <summary>
/// Central JS interop wrapper for the whitelisted CSSOM bridge <c>fm-css-vars.js</c> (Issue #672).
/// Components call <see cref="ApplyAsync"/> after rendering so continuous dynamic values exposed
/// through registered <c>data-fm-*</c> attributes are written as validated <c>--fm-*</c> custom
/// properties. This service is the only supported way for components to reach the bridge; it never
/// accepts arbitrary property names, values or CSS text.
/// </summary>
public interface IFmCssVarsInterop
{
    /// <summary>
    /// Applies the bridge to the subtree of the given root element: every element carrying a
    /// registered <c>data-fm-*</c> attribute gets the matching custom property set or - when the
    /// attribute is missing or invalid - removed. Idempotent; safe to call after every render.
    /// </summary>
    /// <param name="root">The root element whose subtree is scanned.</param>
    /// <param name="ct">Cancellation token.</param>
    ValueTask ApplyAsync(ElementReference root, CancellationToken ct = default);

    /// <summary>
    /// Removes every bridge-managed custom property inside the subtree of the given root element.
    /// Intended for disposal paths; idempotent.
    /// </summary>
    /// <param name="root">The root element whose subtree is cleaned.</param>
    /// <param name="ct">Cancellation token.</param>
    ValueTask ClearAsync(ElementReference root, CancellationToken ct = default);
}

/// <summary>
/// Default implementation of <see cref="IFmCssVarsInterop"/> backed by <see cref="IJSRuntime"/>.
/// Interop failures caused by circuit teardown (<see cref="JSDisconnectedException"/>) or by calls
/// during prerendering / after disconnect (<see cref="InvalidOperationException"/> with the known
/// JavaScript-interop-not-available messages) are ignored deliberately: the bridge only enhances
/// already rendered markup, so a lost application is visually harmless and retried on the next
/// render. All other exceptions propagate.
/// </summary>
public sealed class FmCssVarsInterop : IFmCssVarsInterop
{
    private const string ApplyIdentifier = "fmCssVars.apply";
    private const string ClearIdentifier = "fmCssVars.clear";

    private readonly IJSRuntime _js;

    /// <summary>
    /// Initializes a new instance of <see cref="FmCssVarsInterop"/>.
    /// </summary>
    /// <param name="js">The JS runtime.</param>
    public FmCssVarsInterop(IJSRuntime js)
    {
        _js = js ?? throw new ArgumentNullException(nameof(js));
    }

    /// <inheritdoc />
    public async ValueTask ApplyAsync(ElementReference root, CancellationToken ct = default)
    {
        await InvokeSafeAsync(ApplyIdentifier, root, ct).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask ClearAsync(ElementReference root, CancellationToken ct = default)
    {
        await InvokeSafeAsync(ClearIdentifier, root, ct).ConfigureAwait(false);
    }

    private async ValueTask InvokeSafeAsync(string identifier, ElementReference root, CancellationToken ct)
    {
        try
        {
            await _js.InvokeVoidAsync(identifier, ct, root).ConfigureAwait(false);
        }
        catch (JSDisconnectedException)
        {
            // Circuit is gone; the next render on a live circuit re-applies the bridge.
        }
        catch (InvalidOperationException ex) when (IsInteropUnavailable(ex))
        {
            // Prerendering or circuit teardown: JavaScript interop is temporarily or permanently
            // unavailable. The custom properties only enhance the rendered data attributes, so
            // skipping the call is safe and idempotent.
        }
    }

    private static bool IsInteropUnavailable(InvalidOperationException ex)
    {
        var message = ex.Message ?? string.Empty;
        return message.Contains("JavaScript interop calls cannot be issued", StringComparison.Ordinal)
            || message.Contains("prerendering", StringComparison.OrdinalIgnoreCase);
    }
}
