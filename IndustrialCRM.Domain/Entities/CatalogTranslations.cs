namespace IndustrialCRM.Domain.Entities;

public sealed class CategoryTranslation
{
    public int CategoryId { get; set; }
    public string Language { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
}

public sealed class ProductTranslation
{
    public int ProductId { get; set; }
    public string Language { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Unit { get; set; }
}

public sealed class ProductAttributeTranslation
{
    public int ProductAttributeId { get; set; }
    public string Language { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string? Value { get; set; }
}
