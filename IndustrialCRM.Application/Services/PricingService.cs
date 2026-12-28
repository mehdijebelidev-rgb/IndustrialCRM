using System.Globalization;
using IndustrialCRM.Application.Helpers;
using IndustrialCRM.Domain.Entities;
using IndustrialCRM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IndustrialCRM.Application.Services;

public sealed record CompetitorOffer(string Name, string Url, string Title, CompetitorPriceHistory Quote,
    DateTime CheckedUtc, string? Warning, bool Comparable);

public sealed record PriceInput(int Id, long Version, string Amount, bool Publish);
public sealed record RebarPriceRow(Product Product, int? Size, string? Grade, decimal? MarketPrice)
{
    public CompetitorPriceHistory? Ahan100 { get; init; }
    public string? SizeLabel { get; init; } = Size?.ToString(CultureInfo.InvariantCulture);
}

public sealed class PricingService(CrmDbContext db)
{
    public async Task<IReadOnlyList<RebarPriceRow>> RebarPrices(IReadOnlyList<Product> products, CancellationToken ct)
    {
        if (products.Count == 0) return [];

        var ids = products.Select(p => p.Id).ToArray();
        var attributes = (await db.ProductAttributes
            .Where(a => ids.Contains(a.ProductId) && !a.IsDeleted)
            .OrderBy(a => a.SortOrder).ThenBy(a => a.Id)
            .Select(a => new { a.ProductId, a.Name, a.Value }).ToListAsync(ct))
            .ToLookup(a => a.ProductId);
        var offers = await Offers(ct, ids);
        var now = DateTime.UtcNow;
        return products.Select(product =>
        {
            var fields = attributes[product.Id];
            var size = fields.FirstOrDefault(a => TextHelper.Normalize(a.Name) is "سایز" or "قطر" or "size" or "ابعاد" or "ضخامت" or "thickness" or "dimensions")?.Value;
            var grade = fields.FirstOrDefault(a => TextHelper.Normalize(a.Name) is "آنالیز" or "گرید" or "grade")?.Value;
            var sources = offers.GetValueOrDefault(product.Id);
            var ahan = sources?.FirstOrDefault(o =>
                o.Url.StartsWith(IndustrialCRM.Infrastructure.CompetitorScrapers.Ahan100Scraper.Address + "#", StringComparison.Ordinal) &&
                o.CheckedUtc >= now.AddMinutes(-2 * o.Quote.CompetitorProduct.Source.IntervalMinutes) &&
                o.CheckedUtc == o.Quote.CompetitorProduct.Source.LastSuccessUtc &&
                o.Quote.PublishedUtc <= now.AddMinutes(5) && RebarMatching.Kg(product.Unit) && RebarMatching.Kg(o.Quote.Unit));
            var market = sources?
                .Where(o => o.Comparable && o.Quote.MarketPrice.HasValue)
                .OrderByDescending(o => o.Quote.PublishedUtc).FirstOrDefault()?.Quote.MarketPrice;
            return new RebarPriceRow(product, int.TryParse(TextHelper.Normalize(size), out var n) ? n : null, grade?.Trim(), market)
            {
                Ahan100 = ahan?.Quote, SizeLabel = size?.Trim()
            };
        }).OrderBy(row => row.Size ?? int.MaxValue).ThenBy(row => row.Product.Brand).ThenBy(row => row.Product.Code).ToList();
    }

    public async Task<Dictionary<int, List<CompetitorOffer>>> Offers(CancellationToken ct, int[]? productIds = null)
    {
        var query = db.CompetitorProducts.AsNoTrackingWithIdentityResolution()
            .Where(i => i.Map != null && !i.Ignored && !i.NeedsReview && i.Source.Enabled && i.Source.Competitor.Enabled);
        if (productIds != null)
            query = query.Where(i => productIds.Contains(i.Map!.ProductId));
        var items = await query
            .Include(i => i.Source).ThenInclude(s => s.Competitor)
            .Include(i => i.Map!).ThenInclude(m => m.Product).ThenInclude(p => p.Category)
            .Include(i => i.Map!).ThenInclude(m => m.Product).ThenInclude(p => p.Attributes)
            .Include(i => i.Quotes.OrderByDescending(q => q.Id).Take(1))
            .AsSplitQuery().ToListAsync(ct);
        var now = DateTime.UtcNow;
        return items.Where(i => RebarMatching.Valid(i) && i.Quotes.Count != 0)
            .GroupBy(i => i.Map!.ProductId).ToDictionary(g => g.Key, g => g.Select(i =>
            {
                var source = i.Source;
                var q = i.Quotes.Single();
                var warning = i.LastSeenUtc != source.LastSuccessUtc ? "در آخرین دریافت دیده نشد" :
                    source.LastAttemptUtc > source.LastSuccessUtc ? "خطای دریافت" :
                    i.LastSeenUtc < now.AddMinutes(-2 * source.IntervalMinutes) ? "دریافت قدیمی" :
                    q.PublishedUtc < now.AddHours(-24) ? "اعلام بیش از ۲۴ ساعت پیش" :
                    q.PublishedUtc > now.AddMinutes(5) ? "زمان اعلام نامعتبر" : null;
                return new CompetitorOffer(source.Competitor.Name, source.Url + "#" + i.ExternalKey,
                    $"{i.Title} {i.Grade}", q, i.LastSeenUtc, warning,
                    warning == null && q.Price.HasValue && i.Map!.TermsConfirmed &&
                    RebarMatching.Kg(i.Map.Product.Unit) && RebarMatching.Kg(q.Unit));
            }).OrderByDescending(o => o.Comparable).ThenBy(o => o.Quote.Price).ToList());
    }

    public static bool TryAmount(string? raw, out decimal amount)
    {
        var input = string.Concat((raw ?? "").Trim().Select(c => char.IsDigit(c)
            ? (char)('0' + CharUnicodeInfo.GetDecimalDigitValue(c)) : c)).Replace('٫', '.').Replace('٬', ',');
        amount = 0;
        return System.Text.RegularExpressions.Regex.IsMatch(input, @"^(?:[0-9]{1,3}(?:,[0-9]{3})+|[0-9]+)(?:\.[0-9]{1,2})?$") &&
            decimal.TryParse(input.Replace(",", ""), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out amount) && amount > 0 && amount <= 9999999999999999m;
    }

    public async Task<string> Save(List<PriceInput> changes, string actor, CancellationToken ct)
    {
        var ids = changes.Select(c => c.Id).Distinct().ToArray();
        if (changes.Count == 0 || ids.Length != changes.Count) return "ردیف‌های انتخاب‌شده معتبر نیستند.";
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var products = await db.Products.Where(p => ids.Contains(p.Id) && !p.IsDeleted && !p.Category.IsDeleted &&
            (p.Category.Parent == null || !p.Category.Parent.IsDeleted)).ToDictionaryAsync(p => p.Id, ct);
        var now = DateTime.UtcNow;
        var count = 0;
        foreach (var change in changes)
        {
            if (!products.TryGetValue(change.Id, out var p) || (p.PriceUpdatedAt?.Ticks ?? 0) != change.Version)
                return "اطلاعات یکی از کالاها تغییر کرده است. قیمت‌ها ذخیره نشدند. دوباره بررسی کنید.";
            if (!TryAmount(change.Amount, out var amount))
                return $"قیمت {p.Code} معتبر نیست. هیچ تغییری ذخیره نشد.";
            if (change.Publish) p.IsActive = true;
            if (p.Price == amount) continue;
            db.ProductPriceHistory.Add(new()
            {
                ProductId = p.Id, OldPrice = p.Price, NewPrice = amount, ChangedAt = now, ChangedBy = actor
            });
            p.Price = amount;
            p.PriceUpdatedAt = now;
            count++;
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return $"تغییرات ذخیره شد. تعداد قیمت‌های تغییرکرده {count}";
    }
}
