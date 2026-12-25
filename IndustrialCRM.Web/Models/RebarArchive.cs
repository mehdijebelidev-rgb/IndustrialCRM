namespace IndustrialCRM.Web.Models;

// Dated public quotes only. These are never written to the CRM's product or price history tables.
public sealed record RebarArchive(string MillKey, int Size, string Grade, int MarketPrice, int AhanPrice)
{
    public const string Source = "https://ahan100.com/rebar/ribbed-rebar/";
    public static DateOnly PublishedOn { get; } = new(2026, 12, 24);
    public static IReadOnlyList<RebarArchive> Rows { get; } =
    [
        new("ZagrosSteel", 10, "A3", 114_500, 114_400),
        new("ZagrosSteel", 12, "A3", 113_600, 113_500),
        new("ZagrosSteel", 14, "A3", 108_000, 107_600),
        new("ZagrosSteel", 16, "A3", 108_000, 107_600),
        new("ZagrosSteel", 18, "A3", 108_000, 107_600),
        new("ZagrosSteel", 20, "A3", 108_000, 107_600),
        new("ZagrosSteel", 22, "A3", 108_000, 107_600),
        new("ZagrosSteel", 25, "A3", 108_000, 107_600),
        new("ZagrosSteel", 28, "A3", 109_600, 109_000),
        new("ZagrosSteel", 32, "A3", 108_900, 108_600),
        new("HasanRood", 8, "A2", 118_200, 118_100),
        new("HasanRood", 10, "A2", 115_500, 115_400),
        new("HasanRood", 12, "A2", 110_500, 110_400),
        new("HasanRood", 12, "A3", 110_500, 110_400),
        new("HasanRood", 14, "A3", 108_700, 108_500),
        new("HasanRood", 16, "A3", 108_700, 108_500),
        new("HasanRood", 18, "A3", 108_700, 108_500),
        new("HasanRood", 20, "A3", 108_700, 108_500),
        new("EsfahanSteel", 12, "A3", 128_400, 128_300),
        new("EsfahanSteel", 14, "A3", 123_300, 121_000),
        new("EsfahanSteel", 16, "A3", 116_100, 114_400),
        new("EsfahanSteel", 18, "A3", 112_500, 110_800),
        new("EsfahanSteel", 20, "A3", 113_700, 112_600),
        new("EsfahanSteel", 22, "A3", 112_000, 110_800),
        new("EsfahanSteel", 25, "A3", 110_000, 109_900),
        new("EsfahanSteel", 28, "A3", 116_000, 114_600),
        new("EsfahanSteel", 32, "A3", 110_900, 110_800)
    ];
}
