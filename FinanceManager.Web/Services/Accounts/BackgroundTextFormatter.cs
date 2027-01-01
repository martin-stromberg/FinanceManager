using System.Globalization;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Web.Services.Accounts;

/// <summary>
/// Formats background notification texts in the preferred language of the notified user.
/// Background services have no request culture, so the culture is set explicitly for the
/// duration of the formatting and restored afterwards. When the user has no preferred
/// language, German is used as the application default. Amounts and dates formatted inside
/// the same scope follow the same culture.
/// </summary>
internal static class BackgroundTextFormatter
{
    /// <summary>
    /// Formats the localized string of the given key in the user's preferred language.
    /// </summary>
    /// <param name="localizer">The Pages string localizer.</param>
    /// <param name="preferredLanguage">Preferred language of the user, or null for German.</param>
    /// <param name="key">Resource key.</param>
    /// <param name="args">Format arguments.</param>
    /// <returns>The formatted text.</returns>
    internal static string Format(IStringLocalizer<Pages> localizer, string? preferredLanguage, string key, params object[] args)
    {
        var originalUi = CultureInfo.CurrentUICulture;
        var original = CultureInfo.CurrentCulture;
        try
        {
            var cultureName = string.IsNullOrWhiteSpace(preferredLanguage) ? "de" : preferredLanguage;
            try
            {
                var culture = CultureInfo.GetCultureInfo(cultureName);
                CultureInfo.CurrentUICulture = culture;
                CultureInfo.CurrentCulture = culture;
            }
            catch (CultureNotFoundException)
            {
                // keep the default culture
            }
            // the argument indexer of the localizer performs the placeholder formatting
            // in the current culture, which is the user's culture inside this scope
            return args.Length == 0
                ? localizer[key].Value
                : localizer[key, args].Value;
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalUi;
            CultureInfo.CurrentCulture = original;
        }
    }
}
