using IndustrialCRM.Domain.Entities;

namespace IndustrialCRM.ApplicationContract.Interfaces;

public interface IProductService
{
    Task<IReadOnlyList<ProductPricingRow>> ListPricingAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<Product>> ListAsync(string? category, string? query, string language, CancellationToken cancellationToken);
    Task<IReadOnlyList<CategorySummary>> CategoriesAsync(string language, CancellationToken cancellationToken);
    Task<Category?> FindCategoryAsync(string slug, string language, CancellationToken cancellationToken);
    Task<bool> IsPublishedImageAsync(string url, CancellationToken ct);
    Task<Product?> FindProductAsync(string code, string language, CancellationToken cancellationToken);
}

public sealed record CategorySummary(Category Category, int Count);

public sealed record PriceChange(DateTime ChangedAt, decimal? OldPrice, decimal? NewPrice);

public sealed record ProductPricingRow(
    int Id, bool IsActive,
    string Code, string Title, string Unit, string CategoryTitle, string CategorySlug, string? ParentSlug,
    decimal? Price, DateTime? PriceUpdatedAt, PriceChange? LastChange)
{
    public DateTime? LastChangedAt => LastChange is not null &&
        (PriceUpdatedAt is null || LastChange.ChangedAt > PriceUpdatedAt)
        ? LastChange.ChangedAt : PriceUpdatedAt;

    public decimal? PriceDifference => LastChange is not null && LastChange.ChangedAt == LastChangedAt &&
        LastChange.NewPrice == Price ? Price - LastChange.OldPrice : null;
}
