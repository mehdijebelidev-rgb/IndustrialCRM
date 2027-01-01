using IndustrialCRM.Application.Helpers;
using IndustrialCRM.ApplicationContract.Interfaces;
using IndustrialCRM.Domain.Entities;
using IndustrialCRM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IndustrialCRM.Application.Services;

public sealed class ProductService(CrmDbContext db) : IProductService
{
    private IQueryable<Category> Categories => db.Categories.AsNoTracking()
        .Where(category => category.IsActive && !category.IsDeleted &&
            (category.Parent == null || (category.Parent.IsActive && !category.Parent.IsDeleted)));

    private IQueryable<Product> Products => db.Products.AsNoTracking()
        .Where(product => product.IsActive && !product.IsDeleted &&
            Categories.Any(category => category.Id == product.CategoryId));

    private IOrderedQueryable<Product> Priceable => db.Products.AsNoTracking()
            .Where(product => !product.IsDeleted && !product.Category.IsDeleted &&
                (product.Category.Parent == null || !product.Category.Parent.IsDeleted))
            .OrderBy(product => product.Category.SortOrder)
            .ThenBy(product => product.Category.Title)
            .ThenBy(product => product.Brand)
            .ThenBy(product => product.Title)
            .ThenBy(product => product.Code);

    public async Task<IReadOnlyList<PricingIndexRow>> PricingIndexAsync(CancellationToken cancellationToken) =>
        await Priceable.Select(p => new PricingIndexRow(p.Id, p.Category.Slug, p.Category.Title,
            p.Category.Parent == null ? null : p.Category.Parent.Slug, p.Brand, p.Title, p.Code, p.Unit))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ProductPricingRow>> ListPricingAsync(int[] ids, CancellationToken cancellationToken) =>
        await Priceable.Where(p => ids.Contains(p.Id))
            .Select(product => new ProductPricingRow(
                product.Id, product.IsActive, product.Code, product.Title, product.Unit, product.Category.Title, product.Category.Slug,
                product.Category.Parent == null ? null : product.Category.Parent.Slug,
                product.Price, product.PriceUpdatedAt,
                product.PriceHistory
                    .Where(change => !change.IsDeleted && change.NewPrice != change.OldPrice)
                    .OrderByDescending(change => change.ChangedAt)
                    .ThenByDescending(change => change.Id)
                    .Select(change => new PriceChange(change.ChangedAt, change.OldPrice, change.NewPrice))
                    .FirstOrDefault(), product.Brand))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Product>> ListAsync(
        string? category, string? query, string language, CancellationToken cancellationToken)
    {
        var products = Products.Include(product => product.Category).ThenInclude(category => category.Parent)
            .Include(product => product.Category)
            .ThenInclude(category => category.Translations.Where(row => row.Language == language))
            .AsSplitQuery();
        if (category is not null)
            products = products.Where(product => product.Category.Slug == category || product.Category.Parent!.Slug == category);

        var terms = TextHelper.Normalize(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (terms.Length == 0)
            return await products.Include(product => product.Translations.Where(row => row.Language == language))
                .OrderBy(product => product.Code).ToListAsync(cancellationToken);

        var candidates = await products
            .Include(product => product.Translations)
            .Include(product => product.Attributes.Where(attribute => !attribute.IsDeleted))
                .ThenInclude(attribute => attribute.Translations)
            .OrderBy(product => product.Code).ToListAsync(cancellationToken);
        return candidates.Where(product =>
        {
            var translatedProducts = product.Translations.Select(row => $"{row.Title} {row.Description}");
            var attributes = product.Attributes.SelectMany(attribute => attribute.Translations
                .Select(row => $"{row.Name} {row.Value}").Prepend($"{attribute.Name} {attribute.Value}"));
            var searchable = TextHelper.Normalize(string.Join(" ", product.Code, product.Title, product.TitleEn,
                product.Brand, product.Description, product.SearchText,
                string.Join(" ", translatedProducts), string.Join(" ", attributes)));
            return terms.All(term => searchable.Contains(term, StringComparison.Ordinal));
        }).ToList();
    }

    public async Task<IReadOnlyList<CategorySummary>> CategoriesAsync(string language, CancellationToken cancellationToken) =>
        await Categories.Include(category => category.Translations.Where(row => row.Language == language))
            .Where(category => category.ParentId == null)
            .OrderBy(category => category.SortOrder).ThenBy(category => category.Title)
            .Select(category => new CategorySummary(category, Products.Count(product =>
                product.CategoryId == category.Id || product.Category.ParentId == category.Id)))
            .ToListAsync(cancellationToken);

    public Task<Category?> FindCategoryAsync(string slug, string language, CancellationToken cancellationToken) =>
        Categories.Include(category => category.Parent)
            .Include(category => category.Translations.Where(row => row.Language == language))
            .SingleOrDefaultAsync(category => category.Slug == slug, cancellationToken);

    public Task<bool> IsPublishedImageAsync(string url, CancellationToken ct) =>
        Products.AnyAsync(product => product.ImageUrl == url, ct);

    public Task<Product?> FindProductAsync(string code, string language, CancellationToken cancellationToken) =>
        Products.Include(product => product.Category)
            .ThenInclude(category => category.Translations.Where(row => row.Language == language))
            .Include(product => product.Translations.Where(row => row.Language == language))
            .Include(product => product.Attributes.Where(attribute => !attribute.IsDeleted).OrderBy(attribute => attribute.SortOrder))
                .ThenInclude(attribute => attribute.Translations.Where(row => row.Language == language))
            .AsSplitQuery()
            .SingleOrDefaultAsync(product => product.Code == code, cancellationToken);
}
