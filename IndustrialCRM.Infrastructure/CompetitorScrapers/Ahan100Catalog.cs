namespace IndustrialCRM.Infrastructure.CompetitorScrapers;

public sealed record Ahan100Page(string Slug, string Title, string Path)
{
    public string Url => "https://ahan100.com/" + Path;
}

public static class Ahan100Catalog
{
    // Use one canonical page per table. The beam index also covers mills omitted from IPE.
    // The profile index is needed only for hollow sections without a separate page.
    public static readonly IReadOnlyList<Ahan100Page> Pages =
    [
        new("rebar", "میلگرد آجدار", "rebar/ribbed-rebar/"),
        new("simple-rebar", "میلگرد ساده", "rebar/simple-rebar/"),
        new("alloy-rebar", "میلگرد آلیاژی", "rebar/alloy-rebar/"),
        new("ladder-rebar", "میلگرد بستر", "rebar/ladder-rebar/"),
        new("stirrup-rebar", "خاموت", "rebar/stirrup-rebar/"),
        new("steel-beam", "تیرآهن", "beam/"),
        new("black-sheet", "ورق سیاه", "steel-sheet/black-sheet/"),
        new("galvanized-sheet", "ورق گالوانیزه", "steel-sheet/galvanized-sheet/"),
        new("colored-sheet", "ورق رنگی", "steel-sheet/steel-color-sheet/"),
        new("shed-sheet", "ورق سوله", "steel-sheet/shed-steel-sheet/"),
        new("corrugated-sheet", "ورق کرکره", "steel-sheet/galvanize-shutter-sheet/"),
        new("colored-shutter-sheet", "ورق کرکره رنگی", "steel-sheet/colored-shutter-sheet/"),
        new("oiled-sheet", "ورق روغنی", "steel-sheet/oiled-sheet/"),
        new("st52-sheet", "ورق ST52", "steel-sheet/alloy-steel-sheet/st52-sheet/"),
        new("a283-sheet", "ورق A283", "steel-sheet/alloy-steel-sheet/a283-sheet/"),
        new("steel-strip", "تسمه آهنی", "steel-sheet/steel-flat-bar/"),
        new("scaffold-pipe", "لوله داربستی", "pipe/scaffold-pipe/"),
        new("well-casing-pipe", "لوله جدار چاه", "pipe/well-casing-pipe/"),
        new("spiral-pipe", "لوله اسپیرال", "pipe/spiral-pipe/"),
        new("manisman-pipe", "لوله مانیسمان", "pipe/manisman-pipe/"),
        new("gas-pipe", "لوله گاز", "pipe/gas-pipe/"),
        new("galvanized-pipe", "لوله گالوانیزه", "pipe/galvanized-pipe/"),
        new("steel-profile", "قوطی و پروفیل", "profile/"),
        new("z-profile", "پروفیل زد", "profile/z-profile/"),
        new("gutter-profile", "پروفیل آبرو", "profile/abro-profile/"),
        new("column-profile", "پروفیل ستونی", "profile/column-profile/"),
        new("galvanized-profile", "پروفیل گالوانیزه", "profile/galvanized-profile/"),
        new("french-profile", "چهارچوب فرانسوی", "profile/doorwindow-profile/french-steel-profile/"),
        new("window-profile", "پروفیل سپری", "profile/doorwindow-profile/window-profile/"),
        new("door-profile", "پروفیل لنگه دری", "profile/doorwindow-profile/door-profile/"),
        new("angle", "نبشی", "corner/"),
        new("channel", "ناودانی", "stud/"),
    ];

    public static Ahan100Page? Find(string url) => Pages.FirstOrDefault(page => page.Url == url);
}
