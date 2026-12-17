using IndustrialCRM.ApplicationContract.Interfaces;
using IndustrialCRM.Domain.Entities;
using IndustrialCRM.Domain.Entities.User;
using IndustrialCRM.Domain.Enums;
using IndustrialCRM.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace IndustrialCRM.Application.Services;

public sealed class UserRegistrationService(CrmDbContext db, UserManager<User> users, RoleManager<Role> roles)
    : IUserRegistrationService
{
    public async Task<IdentityResult> RegisterAsync(UserRegistrationRequest request, CancellationToken cancellationToken)
    {
        const string customerRole = AccountDirectory.CustomerRole;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var user = new User
        {
            UserName = request.Username.Trim(),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim()
        };

        // Add the customer through the account so Identity saves both in the same transaction.
        var customer = new Customer
        {
            FirstName = user.FirstName,
            LastName = user.LastName,
            CreatedAt = user.CreatedAtUtc,
            Type = request.IsLegalEntity ? CustomerType.Company : CustomerType.Individual,
            NationalCode = !request.IsLegalEntity ? TrimOptional(request.NationalCode) : null,
            CompanyName = request.IsLegalEntity ? TrimOptional(request.CompanyName) : null,
            CompanyNationalId = request.IsLegalEntity ? TrimOptional(request.CompanyNationalId) : null,
            EconomicCode = request.IsLegalEntity ? TrimOptional(request.EconomicCode) : null
        };
        user.Customer = customer;

        var validAddresses = request.Addresses.Where(item => !string.IsNullOrWhiteSpace(item.AddressLine));
        foreach (var item in validAddresses)
        {
            customer.Addresses.Add(new CustomerAddress
            {
                Title = TrimOptional(item.Title) ?? $"آدرس {customer.Addresses.Count + 1}",
                Province = item.Province.Trim(),
                City = item.City.Trim(),
                AddressLine = item.AddressLine.Trim(),
                PostalCode = TrimOptional(item.PostalCode),
                ReceiverName = TrimOptional(item.ReceiverName) ?? user.FullName,
                ReceiverPhone = TrimOptional(item.ReceiverPhone),
                IsDefault = customer.Addresses.Count == 0 || item.IsDefault
            });
        }

        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            return result;

        if (!await roles.RoleExistsAsync(customerRole))
        {
            result = await roles.CreateAsync(new Role { Name = customerRole, DisplayName = customerRole, IsSystem = true });
            if (!result.Succeeded)
                return result;
        }

        result = await users.AddToRoleAsync(user, customerRole);
        if (result.Succeeded)
            await transaction.CommitAsync(cancellationToken);

        return result;
    }

    private static string? TrimOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
