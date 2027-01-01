using IndustrialCRM.Application.Helpers;
using IndustrialCRM.Application.Services;
using IndustrialCRM.ApplicationContract.Interfaces;

namespace IndustrialCRM.Web.Models;

public sealed class PricingFilter
{
    public string? Tab { get; set; }
    public string? Category { get; set; }
    public string? Mill { get; set; }
    public string? Q { get; set; }
    public int Page { get; set; } = 1;
}

public sealed record PricingOption(string Value, string Label, int Count);

public sealed class PricingViewModel
{
    public const int PageSize = 20;
    public required PricingFilter Filter { get; init; }
    public required IReadOnlyList<PricingOption> Tabs { get; init; }
    public required IReadOnlyList<PricingOption> Categories { get; init; }
    public required IReadOnlyList<PricingOption> Mills { get; init; }
    public required int Total { get; init; }
    public int PageCount => Math.Max(1, (Total + PageSize - 1) / PageSize);
    public required IReadOnlyList<ProductPricingRow> Rows { get; init; }
    public required IReadOnlyDictionary<int, List<CompetitorOffer>> Offers { get; init; }

    public static async Task<PricingViewModel> Load(IProductService products, PricingService pricing,
        PricingFilter filter, CancellationToken ct)
    {
        // Keep the index small. Price history and competitor quotes are loaded only for this page.
        var index = await products.PricingIndexAsync(ct);
        var sections = index.ToLookup(p => CatalogMenu.IsTrading(p.CategorySlug, p.ParentSlug));
        var trading = filter.Tab != "products";
        filter.Tab = trading ? "trading" : "products";
        var section = sections[trading].ToArray();
        var categories = section.GroupBy(p => p.CategorySlug)
            .Select(g => new PricingOption(g.Key, g.First().CategoryTitle, g.Count())).ToList();

        static string MillKey(PricingIndexRow p) => string.IsNullOrWhiteSpace(p.Brand)
            ? "unknown" : "mill-" + TextHelper.Normalize(p.Brand);

        if (!categories.Any(c => c.Value == filter.Category)) filter.Category = null;
        var typed = section.Where(p => string.IsNullOrEmpty(filter.Category) ||
            p.CategorySlug == filter.Category).ToArray();
        var mills = typed.GroupBy(MillKey).Select(g => new PricingOption(g.Key,
                g.Key == "unknown" ? (trading ? "بدون کارخانه" : "بدون برند") : g.First().Brand!.Trim(), g.Count()))
            .OrderBy(m => m.Value == "unknown").ThenBy(m => m.Label).ToList();
        if (!mills.Any(m => m.Value == filter.Mill)) filter.Mill = null;
        var terms = TextHelper.Normalize(filter.Q).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var matches = typed.Where(p => string.IsNullOrEmpty(filter.Mill) || MillKey(p) == filter.Mill)
            .Where(p => {
                if (terms.Length == 0) return true;
                var text = TextHelper.Normalize($"{p.Title} {p.Code} {p.CategoryTitle} {p.Brand} {p.Unit}");
                return terms.All(t => text.Contains(t, StringComparison.Ordinal));
            }).ToList();
        filter.Page = Math.Clamp(filter.Page, 1, Math.Max(1, (matches.Count + PageSize - 1) / PageSize));
        var ids = matches.Skip((filter.Page - 1) * PageSize).Take(PageSize).Select(p => p.Id).ToArray();
        return new PricingViewModel
        {
            Filter = filter, Total = matches.Count, Categories = categories, Mills = mills,
            Tabs = [
                new("trading", "محصولات بازرگانی", sections[true].Count()),
                new("products", "محصولات تولیدی", sections[false].Count())
            ],
            Rows = ids.Length == 0 ? [] : await products.ListPricingAsync(ids, ct),
            Offers = ids.Length == 0 ? new Dictionary<int, List<CompetitorOffer>>() : await pricing.Offers(ct, ids)
        };
    }
}
