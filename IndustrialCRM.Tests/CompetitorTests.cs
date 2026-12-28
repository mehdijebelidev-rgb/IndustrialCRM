using IndustrialCRM.Application.Services;
using IndustrialCRM.ApplicationContract.Interfaces;
using IndustrialCRM.Domain.Entities;
using IndustrialCRM.Infrastructure.CompetitorScrapers;
using IndustrialCRM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndustrialCRM.Tests;

public sealed class CompetitorTests
{
    private const string Sample = """
        <div class="js-price-row"><h2>قیمت میلگرد سیرجان حدید جنوب</h2>
        <span class="price-time">۱۷:۵۸ ۱۴۰۵/۱۰/۰۴</span><input name="price_tax_global" type="checkbox">
        <table class="product-table"><thead><tr><th>نام</th><th>آنالیز</th>
        <th>قیمت بازار (تومان)</th><th>قیمت آهن صد (تومان)</th></tr></thead>
        <tbody>
        <tr id="pt1208p1199"><td>میلگرد ۸ سیرجان حدید</td><td>A2</td>
        <td>118,900</td><td><div data-price="130670">118,800</div></td></tr>
        <tr id="pt1208p1200"><td>میلگرد ۱۰ سیرجان حدید</td><td>A2</td>
        <td>-</td><td>تماس بگیرید</td></tr>
        </tbody></table></div>
        """;

    [Fact]
    public void ReadsVisiblePricesAndLocalTime()
    {
        var rows = Ahan100Scraper.Parse(Sample);
        Assert.Equal(118800m, rows[0].Price);
        Assert.Equal(118900m, rows[0].Market);
        Assert.Equal(new DateTime(2026, 12, 25, 14, 28, 0, DateTimeKind.Utc), rows[0].PublishedUtc);
        Assert.False(rows[0].IncludesVat);
        Assert.Null(rows[1].Price);
        Assert.Null(rows[1].Market);
        Assert.Throws<InvalidDataException>(() => Ahan100Scraper.Parse(Sample.Replace("pt1208p1199", "pt1208p1200")));
        Assert.Throws<InvalidDataException>(() => Ahan100Scraper.Parse(Sample.Replace("تومان", "ریال")));
    }

    private static Product Rebar(string code, string grade = "A2") => new()
    {
        Code = code, Title = "میلگرد", Category = new() { Slug = "rebar", Title = "میلگرد" },
        Brand = "سیرجان حدید", Unit = "کیلوگرم",
        Attributes = [new() { Name = "سایز", Value = "۸" }, new() { Name = "آنالیز", Value = grade },
            new() { Name = "نوع", Value = "آجدار" }]
    };

    [Fact]
    public void GradeOrExtraVariantPreventsAutomaticLink()
    {
        var item = new CompetitorProduct { Mill = "سیرجان حدید جنوب", Alias = "سیرجان حدید", Size = 8, Grade = "A2" };
        Assert.False(RebarMatching.Compatible(item, Rebar("X", "A3"), false));
        var product = Rebar("Y");
        Assert.True(RebarMatching.Compatible(item, product, true));
        product.Attributes.Add(new() { Name = "طول", Value = "12" });
        Assert.False(RebarMatching.Compatible(item, product, true));
    }

    [Fact]
    public async Task NewMillIsPublishedOnceAndTracksSourceWithoutChangingSales()
    {
        await using var db = await Database();
        var reader = new Reader();
        reader.Row = reader.Row with { Mill = "کارخانه دوم", Alias = "کارخانه دوم" };
        await Sync(db, reader);
        var product = await db.Products.SingleAsync(p => p.Code == "RB-1-" + reader.Row.Key);
        Assert.True(product.IsActive);
        product.Price = 125000m;
        await db.SaveChangesAsync();
        reader.Row = reader.Row with { Price = 119000m };
        await Sync(db, reader);
        var link = await db.ProductCompetitorMaps.Include(m => m.Product).SingleAsync();
        Assert.Equal(product.Id, link.ProductId);
        Assert.Equal(125000m, link.Product.Price);
        var row = Assert.Single(await new PricingService(db).RebarPrices([link.Product], default));
        Assert.Equal(119000m, row.Ahan100?.Price);
        Assert.Equal(2, await db.Products.CountAsync());
        reader.Row = reader.Row with { Price = null, Market = null };
        await Sync(db, reader);
        Assert.Null(Assert.Single(await new PricingService(db).RebarPrices([link.Product], default)).Ahan100?.Price);
        await db.Products.Where(p => p.Id == product.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, false));
        await Sync(db, reader);
        Assert.False((await db.Products.SingleAsync(p => p.Id == product.Id)).IsActive);
    }

    private sealed class Reader : ICompetitorScraper
    {
        public string Url => Ahan100Scraper.Address;
        public SourceQuote Row { get; set; } = Ahan100Scraper.Parse(Sample)[0] with { PublishedUtc = DateTime.UtcNow };
        public bool Fail { get; set; }
        public Task<IReadOnlyList<SourceQuote>> FetchAsync(CancellationToken token) =>
            Fail ? throw new HttpRequestException() : Task.FromResult<IReadOnlyList<SourceQuote>>([Row]);
    }

    private static async Task<CrmDbContext> Database()
    {
        var db = new CrmDbContext(new DbContextOptionsBuilder<CrmDbContext>().UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync();
        await db.Database.MigrateAsync();
        db.Products.Add(Rebar("X"));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return db;
    }

    private static async Task Sync(CrmDbContext db, Reader reader)
    {
        db.ChangeTracker.Clear();
        await db.CompetitorSources.ExecuteUpdateAsync(s => s.SetProperty(x => x.LastAttemptUtc, DateTime.UtcNow.AddHours(-1)));
        var service = new CompetitorSync(db, [reader], new MappingService(db), NullLogger<CompetitorSync>.Instance);
        await service.Run(1, false, default);
        db.ChangeTracker.Clear();
    }

    [Fact]
    public async Task RepeatedSyncKeepsOneQuoteAndQuarantinesChangedIdentity()
    {
        await using var db = await Database();
        var reader = new Reader();
        await Sync(db, reader);
        await Sync(db, reader);
        Assert.Single(await db.CompetitorPriceHistory.ToListAsync());
        Assert.True((await db.ProductCompetitorMaps.SingleAsync()).Automatic);
        Assert.Null((await db.Products.SingleAsync()).Price);
        Assert.False((await new PricingService(db).Offers(default)).Single().Value.Single().Comparable);
        reader.Fail = true;
        await Sync(db, reader);
        Assert.NotNull((await new PricingService(db).Offers(default)).Single().Value.Single().Warning);
        reader.Fail = false;
        reader.Row = reader.Row with { Grade = "A3" };
        await Sync(db, reader);
        Assert.Empty(await new PricingService(db).Offers(default));
        Assert.True((await db.CompetitorProducts.SingleAsync()).NeedsReview);
    }

    [Fact]
    public async Task AmbiguousMatchAndChangedInternalProductAreNotShown()
    {
        await using var db = await Database();
        var other = Rebar("Y");
        other.Category = await db.Categories.SingleAsync();
        db.Products.Add(other);
        await db.SaveChangesAsync();
        await Sync(db, new Reader());
        Assert.Empty(await db.ProductCompetitorMaps.ToListAsync());
        var item = await db.CompetitorProducts.SingleAsync();
        await new MappingService(db).Change(item.Id, RebarMatching.Identity(item), "link", "X", true, "admin", default);
        Assert.True((await new PricingService(db).Offers(default)).Single().Value.Single().Comparable);
        await db.Products.ExecuteUpdateAsync(s => s.SetProperty(x => x.Brand, "کارخانه دیگر"));
        Assert.Empty(await new PricingService(db).Offers(default));
    }

    [Fact]
    public async Task RebarTableUsesPublishedCatalogPricesAndSeparateMarketQuotes()
    {
        await using var db = await Database();
        var product = await db.Products.Include(p => p.Category).SingleAsync();
        product.Category.Parent = new() { Slug = "iron-and-steel", Title = "آهن و فولاد" };
        product.Price = 122000m;
        db.Products.AddRange(
            new Product { Code = "INACTIVE", Category = product.Category, IsActive = false, Price = 1 },
            new Product { Code = "DELETED", Category = product.Category, IsDeleted = true, Price = 2 });
        await db.SaveChangesAsync();
        await Sync(db, new Reader());
        var item = await db.CompetitorProducts.SingleAsync();
        await new MappingService(db).Change(item.Id, RebarMatching.Identity(item), "link", "X", true, "admin", default);

        var catalog = new ProductService(db);
        var pricing = new PricingService(db);
        var products = await catalog.ListAsync("iron-and-steel", null, "fa-IR", default);
        var row = Assert.Single(await pricing.RebarPrices(products, default));
        Assert.Equal("X", row.Product.Code);
        Assert.Equal(8, row.Size);
        Assert.Equal("A2", row.Grade);
        Assert.Equal(122000m, row.Product.Price);
        Assert.Equal(118900m, row.MarketPrice);

        await db.CompetitorSources.ExecuteUpdateAsync(s => s.SetProperty(x => x.Enabled, false));
        await db.Products.ExecuteUpdateAsync(p => p.SetProperty(x => x.Price, (decimal?)null));
        products = await catalog.ListAsync("iron-and-steel", null, "fa-IR", default);
        row = Assert.Single(await pricing.RebarPrices(products, default));
        Assert.Null(row.MarketPrice);
        Assert.Null(row.Product.Price);

        await db.Products.ExecuteUpdateAsync(p => p.SetProperty(x => x.IsActive, false));
        products = await catalog.ListAsync("iron-and-steel", null, "fa-IR", default);
        Assert.Empty(await pricing.RebarPrices(products, default));
    }

    [Fact]
    public async Task StaleOrInvalidEditsCannotOverwriteSalePrice()
    {
        await using var db = await Database();
        var id = await db.Products.Select(p => p.Id).SingleAsync();
        var service = new PricingService(db);
        await service.Save([new(id, 0, "۱۲۲٬۰۰۰", false)], "admin", default);
        await service.Save([new(id, 0, "1", false)], "admin", default);
        var p = await db.Products.SingleAsync();
        await service.Save([new(id, p.PriceUpdatedAt!.Value.Ticks, "-3", false)], "admin", default);
        db.ChangeTracker.Clear();
        Assert.Equal(122000m, (await db.Products.SingleAsync()).Price);
        Assert.Single(await db.ProductPriceHistory.ToListAsync());
    }
}
