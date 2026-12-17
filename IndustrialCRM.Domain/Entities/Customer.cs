using IndustrialCRM.Domain.Entities.Base;
using IndustrialCRM.Domain.Enums;
using UserAccount = IndustrialCRM.Domain.Entities.User.User;

namespace IndustrialCRM.Domain.Entities;

public sealed class Customer : BaseEntity
{
    public CustomerType Type { get; set; } = CustomerType.Individual;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? NationalCode { get; set; }
    public string? CompanyName { get; set; }
    public string? CompanyNationalId { get; set; }
    public string? EconomicCode { get; set; }

    public ICollection<UserAccount> Users { get; set; } = [];
    public ICollection<CustomerAddress> Addresses { get; set; } = [];
}
