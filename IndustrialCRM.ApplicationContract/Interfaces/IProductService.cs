using IndustrialCRM.Domain.Entities;

namespace IndustrialCRM.ApplicationContract.Interfaces;

public interface IProductService
{
    Task<IReadOnlyList<Product>> ListAsync(string? category, string? query, CancellationToken cancellationToken);
    Task<IReadOnlyList<CategorySummary>> CategoriesAsync(CancellationToken cancellationToken);
    Task<Category?> FindCategoryAsync(string slug, CancellationToken cancellationToken);
    Task<Product?> FindProductAsync(string code, CancellationToken cancellationToken);
}

public sealed record CategorySummary(string Title, string Slug, int Count);
