using System.Globalization;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using IndustrialCRM.ApplicationContract.Interfaces;

namespace IndustrialCRM.Infrastructure.CompetitorScrapers;

public sealed class Ahan100Scraper(HttpClient http, Ahan100Page? page = null) : ICompetitorScraper
{
    public const string Address = "https://ahan100.com/rebar/ribbed-rebar/";
    public string Url => page?.Url ?? Address;

    public async Task<IReadOnlyList<SourceQuote>> FetchAsync(CancellationToken token) =>
        Parse(await http.GetStringAsync(Url, token), page);

    private static string Text(HtmlNode? node)
    {
        if (node == null) throw new InvalidDataException("Missing price table field");
        var text = HtmlEntity.DeEntitize(node.InnerText).Replace('\u200c', ' ').Replace('ي','ی').Replace('ك','ک');
        return Regex.Replace(string.Concat(text.Select(c => char.IsDigit(c)
            ? (char)('0' + CharUnicodeInfo.GetDecimalDigitValue(c)) : c)), @"\s+", " ").Trim();
    }

    private static decimal? Amount(HtmlNode cell)
    {
        var value = Text(cell);
        if (value is "-" or "—" || value.Contains("تماس بگیرید") || value == "قیمت نظر خرید") return null;
        if (!Regex.IsMatch(value, @"^(?:[0-9]{1,3}(?:[,٬][0-9]{3})+|[0-9]+)$") ||
            !decimal.TryParse(value.Replace(",", "").Replace("٬", ""), NumberStyles.None,
                CultureInfo.InvariantCulture, out var price) || price <= 0)
            throw new InvalidDataException("Invalid price");
        return price;
    }

    public static IReadOnlyList<SourceQuote> Parse(string html, Ahan100Page? page = null)
    {
        page ??= Ahan100Catalog.Find(Address)!;
        var doc = new HtmlDocument();
        doc.LoadHtml(html);
        var results = new List<SourceQuote>();
        var keys = new HashSet<string>();
        var calendar = new PersianCalendar();
        var tehran = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran");
        var blocks = doc.DocumentNode.SelectNodes("//div[contains(@class,'js-price-row')]")
            ?? throw new InvalidDataException("No mill sections");
        foreach (var block in blocks)
        {
            var heading = Regex.Replace(Text(block.SelectSingleNode(".//h2")), @"^قیمت\s+", "");
            if (page.Slug == "steel-profile" && !heading.Contains("قوطی")) continue;
            var stamp = Text(block.SelectSingleNode(".//span[contains(@class,'price-time')]"));
            var parts = Regex.Match(stamp, @"(\d{1,2}):(\d{2})\s*(\d{4})/(\d{1,2})/(\d{1,2})");
            if (!parts.Success || heading.Length == 0) throw new InvalidDataException("Invalid mill metadata");
            int Part(int n) => int.Parse(parts.Groups[n].Value, CultureInfo.InvariantCulture);
            var published = TimeZoneInfo.ConvertTimeToUtc(
                calendar.ToDateTime(Part(3), Part(4), Part(5), Part(1), Part(2), 0, 0), tehran);
            var vat = block.SelectSingleNode(".//input[@name='price_tax_global']")
                ?? throw new InvalidDataException("Missing VAT setting");
            var table = block.SelectSingleNode(".//table[contains(@class,'product-table')]")
                ?? throw new InvalidDataException("Missing table");
            var heads = table.SelectNodes("./thead/tr/th")?.Select(Text).ToArray()
                ?? throw new InvalidDataException("Missing headings");
            int Column(string text) => Array.FindIndex(heads, h => h.Contains(text, StringComparison.Ordinal));
            var price = Column("قیمت آهن صد");
            var market = Column("قیمت بازار");
            if (price < 1 || !heads[price].Contains("تومان") ||
                (market >= 0 && (!heads[market].Contains("تومان") || market != price - 1)) ||
                (page.Slug == "rebar" && (Column("آنالیز") != 1 || market != 2 || price != 3)))
                throw new InvalidDataException("Price columns changed");
            foreach (var row in table.SelectNodes("./tbody/tr") ?? throw new InvalidDataException("Empty table"))
            {
                var cells = row.SelectNodes("./td");
                var key = row.Id ?? "";
                if (cells == null || cells.Count <= price || !Regex.IsMatch(key, @"^pt\d+p\d+$") || !keys.Add(key))
                    throw new InvalidDataException("Invalid or duplicate external ID");
                var title = Text(cells[0]);
                if (title.Length == 0) throw new InvalidDataException("Empty product name");
                var fields = new Dictionary<string, string>();
                for (var i = 1; i < (market >= 0 ? market : price); i++)
                {
                    var value = Text(cells[i]);
                    if (value is not ("" or "-" or "—") && heads[i].Length > 0)
                        fields.Add(heads[i], value);
                }
                var quote = new SourceQuote(key, title, heading, "", 0, "",
                    Amount(cells[price]), market < 0 ? null : Amount(cells[market]),
                    vat.Attributes["checked"] != null, published);
                if (page.Slug == "rebar")
                {
                    var match = Regex.Match(title, @"^میلگرد\s+(\d{1,2})\s*(.+)$");
                    var grade = Text(cells[1]).ToUpperInvariant();
                    if (!heading.StartsWith("میلگرد ") || !match.Success || !Regex.IsMatch(grade, "^A[234]$"))
                        throw new InvalidDataException("Unexpected rebar specification");
                    results.Add(quote with { Mill = heading["میلگرد ".Length..].Trim(), Alias = match.Groups[2].Value,
                        Size = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture), Grade = grade });
                }
                else results.Add(Describe(page, quote, fields));
            }
        }
        if (results.Count == 0) throw new InvalidDataException("Empty product list");
        return results;
    }

    private static SourceQuote Describe(Ahan100Page page, SourceQuote row, Dictionary<string, string> fields)
    {
        var title = row.Title;
        var heading = row.Mill;
        var mill = fields.GetValueOrDefault("کارخانه") ?? Regex.Replace(heading,
            @"^(?:میلگرد ساده|خاموت|تیرآهن(?: IPE| لانه زنبوری)?|ورق (?:سوله(?: \([^)]+\))?|کرکره رنگی|کرکره|سیاه(?: st37)?|گالوانیزه|رنگی|روغنی|st52(?: فابریک)?|a283)|تسمه(?: فولادی)?|لوله (?:داربست|جدار چاه|اسپیرال|مانیسمان|گاز(?: روکار| توکار)?|گالوانیزه)|پروفیل (?:زد|آبرو|ستونی|گالوانیزه)|نبشی|ناودانی)\s+",
            "", RegexOptions.IgnoreCase);
        mill = Regex.Replace(mill, @"\s+رده \d+$", "").Trim();
        if (page.Slug is "french-profile" or "window-profile" or "door-profile")
            mill = Regex.Match(title, @"ضخامت\s+[\d.]+\s+(.+)$").Groups[1].Value;
        if (page.Slug == "steel-profile")
            mill = Regex.Match(heading, @"ضخامت\s+[\d.]+\s+(.+)$").Groups[1].Value;
        if (page.Slug is "alloy-rebar" or "ladder-rebar" || mill.StartsWith("ضخامت ") || mill.StartsWith("هاش "))
            mill = "";
        var unit = fields.GetValueOrDefault("واحد") ?? (page.Slug == "steel-beam" &&
            (title.Contains("شاخه") || title.Contains("لانه زنبوری")) ? "شاخه" : "کیلوگرم");
        fields.Remove("واحد");
        fields.Remove("کارخانه");
        var size = Regex.Match(title, @"(?:سایز\s+|^میلگرد (?:ساده )?|^تیرآهن (?:IPE )?|^خاموت (?:ساده|مهندسی) )(\d+(?:[./]\d+)?(?: اینچ)?)");
        if (size.Success && !fields.Keys.Any(k => k.StartsWith("سایز")))
            fields.TryAdd("سایز", size.Groups[1].Value);
        var thickness = Regex.Match(title, @"ضخامت\s+(\d+(?:\.\d+)?)");
        if (thickness.Success && !fields.Keys.Any(k => k.StartsWith("ضخامت")))
            fields.TryAdd("ضخامت", thickness.Groups[1].Value);
        var dimensions = Regex.Match(title, @"\d+\*\d+");
        if (dimensions.Success && !fields.Keys.Any(k => k.StartsWith("ابعاد") || k.StartsWith("سایز")))
            fields.TryAdd("ابعاد", dimensions.Value);
        return row with { Mill = mill, Unit = unit, Grade = fields.GetValueOrDefault("آنالیز") ?? "",
            Specifications = fields };
    }
}
