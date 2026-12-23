namespace IndustrialCRM.Web.Models;

public sealed record CatalogMenuItem(string Slug, string TitleKey, string Icon);

public static class CatalogMenu
{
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
        new("iron-and-steel", "IronAndSteel", "beam"),
        new("cement", "Cement", "cement"),
        new("stone", "Stone", "stone")
    ];
}
