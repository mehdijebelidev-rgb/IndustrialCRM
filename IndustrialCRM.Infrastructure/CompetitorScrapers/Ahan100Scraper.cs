using System.Globalization;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using IndustrialCRM.ApplicationContract.Interfaces;

namespace IndustrialCRM.Infrastructure.CompetitorScrapers;

public sealed class Ahan100Scraper(HttpClient http) : ICompetitorScraper
{
    public const string Address = "https://ahan100.com/rebar/ribbed-rebar/";
    public string Url => Address;

    public async Task<IReadOnlyList<SourceQuote>> FetchAsync(CancellationToken token) =>
        Parse(await http.GetStringAsync(Address, token));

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
        if (value is "-" or "—" || value.Contains("تماس بگیرید")) return null;
        if (!Regex.IsMatch(value, @"^(?:[0-9]{1,3}(?:[,٬][0-9]{3})+|[0-9]+)$") ||
            !decimal.TryParse(value.Replace(",", "").Replace("٬", ""), NumberStyles.None,
                CultureInfo.InvariantCulture, out var price) || price <= 0)
            throw new InvalidDataException("Invalid price");
        return price;
    }

    public static IReadOnlyList<SourceQuote> Parse(string html)
    {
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
            var millTitle = Text(block.SelectSingleNode(".//h2"));
            if (!millTitle.StartsWith("قیمت میلگرد ", StringComparison.Ordinal))
                throw new InvalidDataException("Unexpected mill");
            var mill = millTitle["قیمت میلگرد ".Length..].Trim();
            var stamp = Text(block.SelectSingleNode(".//span[contains(@class,'price-time')]"));
            var parts = Regex.Match(stamp, @"(\d{1,2}):(\d{2})\s*(\d{4})/(\d{1,2})/(\d{1,2})");
            if (!parts.Success || mill.Length == 0) throw new InvalidDataException("Invalid mill metadata");
            int Part(int n) => int.Parse(parts.Groups[n].Value, CultureInfo.InvariantCulture);
            var published = TimeZoneInfo.ConvertTimeToUtc(
                calendar.ToDateTime(Part(3), Part(4), Part(5), Part(1), Part(2), 0, 0), tehran);
            var vat = block.SelectSingleNode(".//input[@name='price_tax_global']")
                ?? throw new InvalidDataException("Missing VAT setting");
            var table = block.SelectSingleNode(".//table[contains(@class,'product-table')]")
                ?? throw new InvalidDataException("Missing table");
            var heads = table.SelectNodes("./thead/tr/th");
            if (heads is not { Count: >= 4 } || !Text(heads[1]).Contains("آنالیز") ||
                !Text(heads[2]).Contains("قیمت بازار") || !Text(heads[3]).Contains("قیمت آهن صد") ||
                !Text(heads[2]).Contains("تومان") || !Text(heads[3]).Contains("تومان"))
                throw new InvalidDataException("Price columns changed");
            foreach (var row in table.SelectNodes("./tbody/tr") ?? throw new InvalidDataException("Empty table"))
            {
                var cells = row.SelectNodes("./td");
                var key = row.Id ?? "";
                if (cells is not { Count: >= 4 } || !Regex.IsMatch(key, @"^pt\d+p\d+$") || !keys.Add(key))
                    throw new InvalidDataException("Invalid or duplicate external ID");
                var title = Text(cells[0]);
                var match = Regex.Match(title, @"^میلگرد\s+(\d{1,2})\s*(.+)$");
                var grade = Text(cells[1]).ToUpperInvariant();
                if (!match.Success || !Regex.IsMatch(grade, "^A[234]$"))
                    throw new InvalidDataException("Unexpected rebar specification");
                // The data-* amounts differ from the rounded prices displayed to the user.
                results.Add(new(key, title, mill, match.Groups[2].Value,
                    int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture), grade,
                    Amount(cells[3]), Amount(cells[2]), vat.Attributes["checked"] != null, published));
            }
        }
        return results;
    }
}
