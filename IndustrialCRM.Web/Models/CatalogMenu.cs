using IndustrialCRM.Domain.Entities;
using IndustrialCRM.Web.Localization;

namespace IndustrialCRM.Web.Models;

public sealed record CatalogMenuItem(string Slug, string TitleKey, string Icon);

public static class CatalogMenu
{
    public const string IronAndSteelSlug = "iron-and-steel";
    public const string RebarSlug = "rebar";

    public static bool IsTrading(string slug, string? parent) =>
        SteelGroups.Any(t => t.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase)) ||
        string.Equals(parent, RebarSlug, StringComparison.OrdinalIgnoreCase) ||
        Trading.Any(t => t.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase) ||
                         t.Slug.Equals(parent, StringComparison.OrdinalIgnoreCase));

    public static string FindRebarSlug(IEnumerable<Product> products, string localizedTitle)
    {
        var groups = products.Select(p => p.Category).DistinctBy(c => c.Slug).ToArray();
        return groups.Any(c => c.Slug == RebarSlug) ? RebarSlug
            : groups.FirstOrDefault(c => c.Title.Trim() == "میلگرد" || c.DisplayTitle() == localizedTitle)?.Slug ?? RebarSlug;
    }

    public static IReadOnlyList<CatalogMenuItem> Products { get; } =
    [
        new("steam-boilers", "SteamBoiler", "steam"),
        new("hot-water-boilers", "HotWaterBoiler", "thermometer"),
        new("thermal-oil-boilers", "ThermalOilBoiler", "flame"),
        new("water-softeners", "WaterSoftener", "water"),
        new("sand-filters", "SandFilter", "filter"),
        new("storage-tanks", "StorageTanks", "tank")
    ];

    public static IReadOnlyList<CatalogMenuItem> Trading { get; } =
    [
        new(IronAndSteelSlug, "IronAndSteel", "beam"),
        new("cement", "Cement", "cement"),
        new("stone", "Stone", "stone")
    ];

    public static IReadOnlyList<CatalogMenuItem> SteelGroups { get; } =
    [
        new("black-sheet", "BlackSheet", "coil"),
        new("shed-sheet", "ShedSheet", "plate"),
        new("corrugated-sheet", "CorrugatedSheet", "corrugated"),
        new("oiled-sheet", "OiledSheet", "roll"),
        new("steel-strip", "SteelStrip", "strip"),
        new("z-profile", "ZProfile", "z-profile"),
        new(RebarSlug, "Rebar", "rebar"),
        new("steel-beam", "SteelBeam", "beam"),
        new("scaffold-pipe", "ScaffoldPipe", "pipes")
    ];
}
