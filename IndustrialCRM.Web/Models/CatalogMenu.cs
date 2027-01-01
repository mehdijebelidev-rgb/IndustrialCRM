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
        new(RebarSlug, "Rebar", "rebar"),
        new("simple-rebar", "SimpleRebar", "rebar"),
        new("alloy-rebar", "AlloyRebar", "rebar"),
        new("ladder-rebar", "LadderRebar", "rebar"),
        new("stirrup-rebar", "StirrupRebar", "rebar"),
        new("steel-beam", "SteelBeam", "beam"),
        new("black-sheet", "BlackSheet", "coil"),
        new("galvanized-sheet", "GalvanizedSheet", "roll"),
        new("colored-sheet", "ColoredSheet", "roll"),
        new("shed-sheet", "ShedSheet", "plate"),
        new("corrugated-sheet", "CorrugatedSheet", "corrugated"),
        new("colored-shutter-sheet", "ColoredShutterSheet", "corrugated"),
        new("oiled-sheet", "OiledSheet", "roll"),
        new("st52-sheet", "St52Sheet", "plate"),
        new("a283-sheet", "A283Sheet", "plate"),
        new("steel-strip", "SteelStrip", "strip"),
        new("scaffold-pipe", "ScaffoldPipe", "pipes"),
        new("well-casing-pipe", "WellCasingPipe", "pipes"),
        new("spiral-pipe", "SpiralPipe", "pipes"),
        new("manisman-pipe", "SeamlessPipe", "pipes"),
        new("gas-pipe", "GasPipe", "pipes"),
        new("galvanized-pipe", "GalvanizedPipe", "pipes"),
        new("steel-profile", "SteelProfile", "z-profile"),
        new("z-profile", "ZProfile", "z-profile"),
        new("gutter-profile", "GutterProfile", "z-profile"),
        new("column-profile", "ColumnProfile", "z-profile"),
        new("galvanized-profile", "GalvanizedProfile", "z-profile"),
        new("french-profile", "FrenchProfile", "z-profile"),
        new("window-profile", "WindowProfile", "z-profile"),
        new("door-profile", "DoorProfile", "z-profile"),
        new("angle", "SteelAngle", "beam"),
        new("channel", "SteelChannel", "beam"),
    ];
}
