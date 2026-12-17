using IndustrialCRM.Domain.Entities;

namespace IndustrialCRM.ApplicationContract.Interfaces;

public interface IProductService
{
    Task<IReadOnlyList<Product>> ListAsync(string? category, string? query, string language, CancellationToken cancellationToken);
    Task<IReadOnlyList<CategorySummary>> CategoriesAsync(string language, CancellationToken cancellationToken);
    Task<Category?> FindCategoryAsync(string slug, string language, CancellationToken cancellationToken);
    Task<Product?> FindProductAsync(string code, string language, CancellationToken cancellationToken);
}

public sealed record CategorySummary(Category Category, int Count);
