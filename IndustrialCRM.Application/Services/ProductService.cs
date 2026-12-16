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

    public async Task<IReadOnlyList<Product>> ListAsync(string? category, string? query, CancellationToken cancellationToken)
    {
        var products = Products.Include(product => product.Category).AsQueryable();
        if (category is not null)
            products = products.Where(product => product.Category.Slug == category || product.Category.Parent!.Slug == category);

        var terms = TextHelper.Normalize(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (terms.Length == 0)
            return await products.OrderBy(product => product.Code).ToListAsync(cancellationToken);

        var candidates = await products.Include(product => product.Attributes)
            .OrderBy(product => product.Code).ToListAsync(cancellationToken);
        return candidates.Where(product =>
        {
            var searchable = TextHelper.Normalize(string.Join(" ", product.Code, product.Title, product.TitleEn,
                product.Brand, product.Description, product.SearchText,
                string.Join(" ", product.Attributes.Where(attribute => !attribute.IsDeleted)
                    .Select(attribute => $"{attribute.Name} {attribute.Value}"))));
            return terms.All(term => searchable.Contains(term, StringComparison.Ordinal));
        }).ToList();
    }

    public async Task<IReadOnlyList<CategorySummary>> CategoriesAsync(CancellationToken cancellationToken) =>
        await Categories.Where(category => category.ParentId == null)
            .OrderBy(category => category.SortOrder).ThenBy(category => category.Title)
            .Select(category => new CategorySummary(category.Title, category.Slug, Products.Count(product =>
                product.CategoryId == category.Id || product.Category.ParentId == category.Id)))
            .ToListAsync(cancellationToken);

    public Task<Category?> FindCategoryAsync(string slug, CancellationToken cancellationToken) =>
        Categories.SingleOrDefaultAsync(category => category.Slug == slug, cancellationToken);

    public Task<Product?> FindProductAsync(string code, CancellationToken cancellationToken) =>
        Products.Include(product => product.Category)
            .Include(product => product.Attributes.Where(attribute => !attribute.IsDeleted).OrderBy(attribute => attribute.SortOrder))
            .SingleOrDefaultAsync(product => product.Code == code, cancellationToken);
}
