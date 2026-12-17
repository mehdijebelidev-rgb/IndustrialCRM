using System.Globalization;
using IndustrialCRM.Domain.Entities;

namespace IndustrialCRM.Web.Localization;

public static class CatalogText
{
    public static string Language => CultureInfo.CurrentUICulture.Name;

    public static string DisplayTitle(this Category category) =>
        NonBlank(category.Translations.FirstOrDefault(row => row.Language == Language)?.Title)
        ?? LegacyTitle(category.Title, category.TitleEn);

    public static string DisplayTitle(this Product product) =>
        NonBlank(product.Translations.FirstOrDefault(row => row.Language == Language)?.Title)
        ?? LegacyTitle(product.Title, product.TitleEn);

    public static string? DisplayDescription(this Product product) =>
        NonBlank(product.Translations.FirstOrDefault(row => row.Language == Language)?.Description) ?? product.Description;

    public static string DisplayUnit(this Product product) =>
        NonBlank(product.Translations.FirstOrDefault(row => row.Language == Language)?.Unit) ?? product.Unit;

    public static string DisplayName(this ProductAttribute attribute) =>
        NonBlank(attribute.Translations.FirstOrDefault(row => row.Language == Language)?.Name) ?? attribute.Name;

    public static string DisplayValue(this ProductAttribute attribute) =>
        NonBlank(attribute.Translations.FirstOrDefault(row => row.Language == Language)?.Value) ?? attribute.Value;

    private static string? NonBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    private static string LegacyTitle(string title, string? englishTitle) =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en" && !string.IsNullOrWhiteSpace(englishTitle)
            ? englishTitle
            : title;
}
