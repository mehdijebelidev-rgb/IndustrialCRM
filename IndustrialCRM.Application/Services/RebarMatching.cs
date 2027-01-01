using System.Globalization;
using System.Text.Json;
using IndustrialCRM.Domain.Entities;
using IndustrialCRM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IndustrialCRM.Application.Services;

public static class RebarMatching
{
    private static string Normal(string? value) => string.Concat((value ?? "").Trim().ToUpperInvariant()
        .Replace('ي', 'ی').Replace('ك', 'ک').Where(c => !char.IsWhiteSpace(c) && c != '\u200c')
        .Select(c => char.IsDigit(c) ? (char)('0' + CharUnicodeInfo.GetDecimalDigitValue(c)) : c));

    public static bool KnownMill(CompetitorProduct item, string? brand) =>
        !string.IsNullOrWhiteSpace(brand) &&
        (Normal(brand) == Normal(item.Mill) || Normal(brand) == Normal(item.Alias));

    public static bool Kg(string unit) => Normal(unit) is "کیلوگرم" or "KG" or "کیلو";

    public static bool SameUnit(string a, string b) =>
        Normal(a) == Normal(b) || (Kg(a) && Kg(b));

    public static Dictionary<string, string> Fields(CompetitorProduct item) =>
        JsonSerializer.Deserialize<Dictionary<string, string>>(item.Specifications!)!;

    public static string Signature(Product p) => JsonSerializer.Serialize(new
    {
        p.Code, p.CategoryId, p.Title, p.Brand, p.Unit,
        Attributes = p.Attributes.Where(a => !a.IsDeleted).OrderBy(a => a.Id).Select(a => new { a.Name, a.Value })
    });

    public static string Identity(CompetitorProduct item) =>
        $"{item.ExternalKey}|{item.Mill}|{item.Title}|{item.Size}|{item.Grade}|{item.Unit}|{item.Specifications}";

    // Unknown specifications require human review. Never override a known conflict.
    public static bool Compatible(CompetitorProduct item, Product p, bool exact, bool includeDeleted = false)
    {
        if (item.Specifications != null)
        {
            if ((!includeDeleted && p.IsDeleted) || p.Category.IsDeleted || item.Source?.CategorySlug != p.Category.Slug ||
                !SameUnit(item.Unit, p.Unit) || Normal(item.Mill) != Normal(p.Brand) ||
                (exact && Normal(item.Title) != Normal(p.Title))) return false;
            var specs = Fields(item);
            var attrs = p.Attributes.Where(a => !a.IsDeleted).ToList();
            return (!exact || attrs.Count == specs.Count) && specs.All(field =>
                attrs.Any(a => Normal(a.Name) == Normal(field.Key) && Normal(a.Value) == Normal(field.Value)));
        }
        if (p.IsDeleted || p.Category.IsDeleted || (p.Category.Slug != "rebar" && p.Category.Title.Trim() != "میلگرد"))
            return false;
        if (exact && (!KnownMill(item, p.Brand) || !Kg(p.Unit))) return false;
        var fields = p.Attributes.Where(x => !x.IsDeleted).ToArray();
        bool Check(string expected, params string[] names)
        {
            var values = fields.Where(x => names.Contains(Normal(x.Name))).Select(x => Normal(x.Value)).ToArray();
            return values.Length == 0 ? !exact : values.All(v => v == expected);
        }
        if (!Check(item.Size.ToString(CultureInfo.InvariantCulture), "سایز", "قطر", "SIZE") ||
            !Check(item.Grade, "آنالیز", "گرید", "GRADE") || !Check("آجدار", "نوع", "TYPE"))
            return false;
        // A length, packaging or other extra variant is not disclosed by this feed.
        return !exact || fields.All(x => Normal(x.Name) is "سایز" or "قطر" or "SIZE" or
            "آنالیز" or "گرید" or "GRADE" or "نوع" or "TYPE");
    }

    public static bool Suggested(CompetitorProduct item, Product product) =>
        item.Specifications != null ? Compatible(item, product, true) : Compatible(item, product, false) &&
        KnownMill(item, product.Brand) &&
        (product.Attributes.Any(a => !a.IsDeleted && Normal(a.Name) is "سایز" or "قطر" or "SIZE") ||
         Normal(product.Title).Contains(item.Size.ToString(CultureInfo.InvariantCulture)));

    public static ProductCompetitorMap Link(CompetitorProduct item, Product p, string actor, bool terms, bool automatic)
    {
        var link = item.Map ??= new ProductCompetitorMap { CompetitorProduct = item };
        link.Product = p;
        link.ProductId = p.Id;
        link.ProductSignature = Signature(p);
        link.Automatic = automatic;
        link.TermsConfirmed = terms;
        link.ApprovedBy = actor;
        link.ApprovedUtc = DateTime.UtcNow;
        item.NeedsReview = item.Ignored = false;
        return link;
    }

    public static bool Valid(CompetitorProduct item) => !item.Ignored && !item.NeedsReview &&
        item.Map is { } map && Compatible(item, map.Product, false) &&
        map.ProductSignature == Signature(map.Product);
}

public sealed class MappingService(CrmDbContext db)
{
    public Task<List<Product>> Catalog(CancellationToken ct, string slug = "rebar") =>
        db.Products.Include(x => x.Category).Include(x => x.Attributes)
            .Where(x => !x.IsDeleted && !x.Category.IsDeleted &&
                (x.Category.Slug == slug || (slug == "rebar" && x.Category.Title == "میلگرد")))
            .OrderBy(x => x.Code).ToListAsync(ct);

    private static string CodeFor(CompetitorProduct item) => item.Specifications == null
        ? $"RB-{item.SourceId}-{item.ExternalKey}" : $"AH-{item.SourceId}-{item.ExternalKey.ToUpperInvariant()}";

    private static Product NewProduct(CompetitorProduct item, Category category, bool active)
    {
        if (item.Specifications != null)
            return new Product
            {
                Code = CodeFor(item), Title = item.Title, Brand = item.Mill, Unit = item.Unit,
                Category = category, IsActive = active,
                Attributes = RebarMatching.Fields(item).Select((pair, index) => new IndustrialCRM.Domain.Entities.ProductAttribute
                {
                    Name = pair.Key, Value = pair.Value, SortOrder = index
                }).ToList()
            };
        return new Product
        {
            Code = CodeFor(item), Title = $"میلگرد آجدار {item.Size} {item.Mill} {item.Grade}",
            Brand = item.Mill, Unit = "کیلوگرم", Category = category, IsActive = active,
            Attributes =
            [
                new() { Name = "سایز", Value = item.Size.ToString(CultureInfo.InvariantCulture) },
                new() { Name = "آنالیز", Value = item.Grade },
                new() { Name = "نوع", Value = "آجدار" }
            ]
        };
    }

    // Run inside the same transaction as the quote import. Never restore ignored or deleted entries.
    public async Task<int> ImportAhan100(List<CompetitorProduct> items, CancellationToken ct)
    {
        var pending = items.Where(i => !i.Ignored && !i.NeedsReview && i.Map == null).ToList();
        if (pending.Count == 0) return 0;
        var slug = pending[0].Source.CategorySlug;
        var category = await db.Categories.Include(c => c.Parent).SingleOrDefaultAsync(c => c.Slug == slug, ct);
        if (category == null || category.IsDeleted || category.Parent?.IsDeleted == true) return 0;
        var catalog = await Catalog(ct, slug);
        var deleted = slug == "rebar" ? new List<Product>() : await db.Products.IgnoreQueryFilters()
            .Include(p => p.Category).Include(p => p.Attributes)
            .Where(p => p.IsDeleted && p.CategoryId == category.Id).ToListAsync(ct);
        var codes = (await db.Products.IgnoreQueryFilters().Select(p => p.Code).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var added = new List<(CompetitorProduct Item, Product Product)>();
        foreach (var item in pending)
        {
            if (!codes.Add(CodeFor(item)) || catalog.Any(p => RebarMatching.Compatible(item, p, true)) ||
                deleted.Any(p => RebarMatching.Compatible(item, p, true, includeDeleted: true)))
            {
                if (item.Specifications != null) item.NeedsReview = true;
                continue;
            }
            if (item.Specifications != null && added.Any(pair => RebarMatching.Compatible(item, pair.Product, true)))
            {
                item.NeedsReview = true;
                continue;
            }
            var product = NewProduct(item, category, true);
            db.Products.Add(product);
            added.Add((item, product));
        }
        // IDs and attribute order are part of the stored mapping signature.
        await db.SaveChangesAsync(ct);
        foreach (var (item, product) in added)
            RebarMatching.Link(item, product, "system", false, true);
        return added.Count;
    }

    public async Task<int> AutoMatch(List<CompetitorProduct> items, CancellationToken ct)
    {
        if (items.Count == 0 || items.All(i => i.Map != null || i.Ignored || i.NeedsReview)) return 0;
        var slug = items[0].Source.CategorySlug;
        var catalog = await Catalog(ct, slug);
        var count = 0;
        var sourceId = items[0].SourceId;
        var linked = (await db.ProductCompetitorMaps.Where(m => m.CompetitorProduct.SourceId == sourceId)
            .Select(m => m.ProductId).ToListAsync(ct)).ToHashSet();
        foreach (var item in items.Where(i => !i.Ignored && !i.NeedsReview && i.Map == null))
        {
            var matches = catalog.Where(p => RebarMatching.Compatible(item, p, true)).Take(2).ToList();
            if (matches.Count != 1 || items.Count(other => RebarMatching.Compatible(other, matches[0], true)) != 1 ||
                !linked.Add(matches[0].Id)) continue;
            RebarMatching.Link(item, matches[0], "system", false, true);
            count++;
        }
        return count;
    }

    public async Task<string> Change(int id, string identity, string action, string? code,
        bool terms, string actor, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var item = await db.CompetitorProducts.Include(i => i.Map).Include(i => i.Source)
            .SingleOrDefaultAsync(i => i.Id == id, ct);
        if (item == null || RebarMatching.Identity(item) != identity)
            return "مشخصات ردیف تغییر کرده است. دوباره بررسی کنید.";
        if (action is "ignore" or "unlink" or "restore")
        {
            if (item.Map != null) db.ProductCompetitorMaps.Remove(item.Map);
            item.Ignored = action == "ignore";
            item.NeedsReview = true;
        }
        else
        {
            if (item.Ignored || item.LastSeenUtc != item.Source.LastSuccessUtc)
                return "این ردیف در فهرست فعلی فعال نیست.";
            var slug = item.Source.CategorySlug;
            var catalog = await Catalog(ct, slug);
            Product product;
            if (action == "create")
            {
                if (item.Map != null || catalog.Any(p => RebarMatching.Compatible(item, p, true)))
                    return "محصول مشابه موجود است. اتصال را بررسی کنید.";
                var key = CodeFor(item);
                if (await db.Products.AnyAsync(p => p.Code == key, ct))
                    return "کد محصول قبلاً ثبت شده است.";
                var category = await db.Categories.FirstOrDefaultAsync(c => c.Slug == slug, ct);
                if (category == null && slug != "rebar") return "گروه کالا یافت نشد.";
                if (category == null)
                {
                    var parent = await db.Categories.FirstOrDefaultAsync(c => c.Slug == "iron-and-steel", ct)
                        ?? new Category { Title = "آهن و فولاد", Slug = "iron-and-steel" };
                    if (parent.IsDeleted) return "دسته آهن و فولاد حذف شده است.";
                    category = new Category { Title = "میلگرد", Slug = "rebar", Parent = parent };
                }
                if (category.IsDeleted) return "گروه کالا حذف شده است.";
                product = NewProduct(item, category, false);
                db.Products.Add(product);
                await db.SaveChangesAsync(ct);
            }
            else if (action == "link")
            {
                var selected = catalog.SingleOrDefault(p => p.Code == code?.Trim());
                if (selected == null || !RebarMatching.Compatible(item, selected, false))
                    return "گروه، مشخصات و واحد کالای انتخابی را بررسی کنید.";
                if (!RebarMatching.KnownMill(item, selected.Brand))
                {
                    var mills = await db.CompetitorProducts.AsNoTracking().Where(i => i.SourceId == item.SourceId)
                        .Select(i => new { i.Mill, i.Alias }).Distinct().ToListAsync(ct);
                    if (mills.Any(m => RebarMatching.KnownMill(new() { Mill = m.Mill, Alias = m.Alias }, selected.Brand)))
                        return "کارخانهٔ این کالا با ردیف انتخابی متفاوت است.";
                }
                if (await db.ProductCompetitorMaps.AnyAsync(m => m.ProductId == selected.Id &&
                    m.CompetitorProduct.SourceId == item.SourceId && m.CompetitorProductId != id, ct))
                    return "این کالا به ردیف دیگری از همین منبع متصل است.";
                product = selected;
            }
            else return "عملیات نامعتبر است.";
            RebarMatching.Link(item, product, actor, terms && RebarMatching.SameUnit(product.Unit, item.Unit), false);
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return action == "create" ? "کالای غیرفعال و بدون قیمت ساخته و متصل شد." : "تغییر ثبت شد.";
    }
}
