using IndustrialCRM.Web.Models;
using Microsoft.AspNetCore.Localization;

namespace IndustrialCRM.Web.Localization;

public static class CustomerCulture
{
    public const string Default = "fa-IR";
    public const string English = "en-US";

    public static IReadOnlyDictionary<string, string> Supported { get; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [Default] = "فارسی",
            [English] = "English"
        };

    public static void Configure(RequestLocalizationOptions options)
    {
        var cultures = Supported.Keys.ToArray();
        options.SetDefaultCulture(Default)
            .AddSupportedCultures(cultures)
            .AddSupportedUICultures(cultures);
        options.ApplyCurrentCultureToResponseHeaders = true;
        options.RequestCultureProviders =
        [
            new CustomRequestCultureProvider(context => context.User.IsInRole(AppRoles.Administrator)
                ? Task.FromResult<ProviderCultureResult?>(new ProviderCultureResult(Default))
                : Task.FromResult<ProviderCultureResult?>(null)),
            new CookieRequestCultureProvider()
        ];
    }
}
