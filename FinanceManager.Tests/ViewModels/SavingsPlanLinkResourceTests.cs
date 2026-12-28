using FinanceManager.Web.Services;
using System.Globalization;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Pins the resource contract for savings-plan account-linking errors.
/// </summary>
public sealed class SavingsPlanLinkResourceTests
{
    private static void WithCulture(string cultureName, Action<PagesStringLocalizer> check)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = cultureName.Length == 0
                ? CultureInfo.InvariantCulture
                : new CultureInfo(cultureName);
            check(new PagesStringLocalizer());
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    /// <summary>
    /// The server-side <c>Err_Invalid_savingsPlanId</c> code resolves in the neutral, German and
    /// English resource sets to the same user-facing text as the canonical <c>Err_Invalid_id</c> key.
    /// </summary>
    /// <param name="cultureName">The UI culture in which the resource is resolved; empty means invariant.</param>
    /// <param name="expectedText">The expected localized text.</param>
    [Theory]
    [InlineData("", "The savings plan no longer exists.")]
    [InlineData("de", "Der Sparplan ist nicht mehr vorhanden.")]
    [InlineData("en", "The savings plan no longer exists.")]
    public void InvalidSavingsPlanIdResource_MatchesInvalidIdText(string cultureName, string expectedText)
    {
        WithCulture(cultureName, localizer =>
        {
            var entry = localizer["Err_Invalid_savingsPlanId"];
            var canonical = localizer["Err_Invalid_id"];

            Assert.False(entry.ResourceNotFound, $"[{cultureName}] missing Err_Invalid_savingsPlanId");
            Assert.False(canonical.ResourceNotFound, $"[{cultureName}] missing Err_Invalid_id");
            Assert.Equal(expectedText, entry.Value);
            Assert.Equal(canonical.Value, entry.Value);
        });
    }
}
