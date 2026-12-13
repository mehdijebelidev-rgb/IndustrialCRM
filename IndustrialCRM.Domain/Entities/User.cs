namespace IndustrialCRM.Domain.Entities;

public sealed class User
{
    public Guid Id { get; init; }

    public required string DisplayName { get; set; }
}
