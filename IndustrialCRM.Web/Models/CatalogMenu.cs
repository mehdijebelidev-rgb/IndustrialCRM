namespace IndustrialCRM.Web.Models;

public sealed record CatalogMenuItem(string Slug, string TitleKey, string Icon);

public static class CatalogMenu
{
    public const string IronAndSteelSlug = "iron-and-steel";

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
        new("rebar", "Rebar", "rebar"),
        new("steel-beam", "SteelBeam", "beam"),
        new("scaffold-pipe", "ScaffoldPipe", "pipes")
    ];
}
