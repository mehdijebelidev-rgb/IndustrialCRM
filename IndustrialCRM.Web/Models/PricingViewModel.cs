using IndustrialCRM.ApplicationContract.Interfaces;

namespace IndustrialCRM.Web.Models;

public sealed record PricingViewModel(
    IReadOnlyList<ProductPricingRow> Products,
    IReadOnlyList<ProductPricingRow> Trading)
{
    public IReadOnlyDictionary<int, List<IndustrialCRM.Application.Services.CompetitorOffer>> Offers { get; init; }
        = new Dictionary<int, List<IndustrialCRM.Application.Services.CompetitorOffer>>();

    public static PricingViewModel FromRows(IEnumerable<ProductPricingRow> rows)
    {
        var trading = CatalogMenu.Trading.Select(item => item.Slug).ToHashSet(StringComparer.OrdinalIgnoreCase);
        trading.Add(CatalogMenu.RebarSlug);
        var groups = rows.ToLookup(row => trading.Contains(row.CategorySlug) ||
            (row.ParentSlug is not null && trading.Contains(row.ParentSlug)));
        return new PricingViewModel(groups[false].ToList(), groups[true].ToList());
    }
}
