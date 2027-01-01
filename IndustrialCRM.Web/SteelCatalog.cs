using System.Text.Json;
using IndustrialCRM.Domain.Entities;
using IndustrialCRM.Infrastructure.CompetitorScrapers;
using IndustrialCRM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IndustrialCRM.Web;

// Initial product facts from the public Ahan100 tables, without prices or inferred external IDs.
// The first successful fetch links matching products by category, title, mill, unit and specifications.
internal static class SteelCatalog
{
    private sealed record Row(string Slug, string Code, string Title, string Brand, string Unit,
        Dictionary<string, string> Fields);

    public static async Task EnsureAsync(CrmDbContext db)
    {
        var sources = await db.CompetitorSources.Include(s => s.Competitor).ToListAsync();
        var rebar = sources.SingleOrDefault(s => s.Url == Ahan100Scraper.Address);
        if (rebar == null) return;

        var newGroups = new HashSet<string>();
        foreach (var page in Ahan100Catalog.Pages.Where(page => sources.All(s => s.Url != page.Url)))
        {
            db.CompetitorSources.Add(new()
            {
                CompetitorId = rebar.CompetitorId, Url = page.Url, CategorySlug = page.Slug,
                IntervalMinutes = rebar.IntervalMinutes, Enabled = rebar.Enabled
            });
            newGroups.Add(page.Slug);
        }
        if (newGroups.Count == 0 || !rebar.Enabled || !rebar.Competitor.Enabled) return;

        // Never repopulate a deleted product or overwrite a group already managed by the operator.
        var occupied = await db.Products.IgnoreQueryFilters().Select(p => p.CategoryId).Distinct().ToListAsync();
        var categories = db.Categories.Local.Where(c => newGroups.Contains(c.Slug) &&
            c.IsActive && !c.IsDeleted && c.Parent is { IsActive: true, IsDeleted: false } &&
            !occupied.Contains(c.Id)).ToDictionary(c => c.Slug);
        if (categories.Count == 0) return;
        var codes = (await db.Products.IgnoreQueryFilters().Select(p => p.Code).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        using var stream = typeof(SteelCatalog).Assembly.GetManifestResourceStream("SteelCatalog.json")
            ?? throw new InvalidOperationException("Missing initial steel catalog.");
        foreach (var row in JsonSerializer.Deserialize<Row[]>(stream)!)
        {
            if (!categories.TryGetValue(row.Slug, out var category) || !codes.Add(row.Code)) continue;
            db.Products.Add(new()
            {
                Category = category, Code = row.Code, Title = row.Title, Brand = row.Brand, Unit = row.Unit,
                IsActive = true, Attributes = row.Fields.Select((field, order) => new ProductAttribute
                {
                    Name = field.Key, Value = field.Value, SortOrder = order
                }).ToList()
            });
        }
    }
}
