namespace IndustrialCRM.Domain.Entities;

public sealed class Role
{
    public Guid Id { get; init; }

    public required string Name { get; set; }
}
