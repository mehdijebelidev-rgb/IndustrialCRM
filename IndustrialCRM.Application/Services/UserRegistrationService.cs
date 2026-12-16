using IndustrialCRM.ApplicationContract.Interfaces;
using IndustrialCRM.Domain.Entities.User;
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
            LastName = request.LastName.Trim(),
            NationalCode = !request.IsLegalEntity && !string.IsNullOrWhiteSpace(request.NationalCode)
                ? request.NationalCode.Trim()
                : null,
            CompanyName = request.IsLegalEntity && !string.IsNullOrWhiteSpace(request.CompanyName)
                ? request.CompanyName.Trim()
                : null,
            CompanyNationalId = request.IsLegalEntity && !string.IsNullOrWhiteSpace(request.CompanyNationalId)
                ? request.CompanyNationalId.Trim()
                : null,
            EconomicCode = request.IsLegalEntity && !string.IsNullOrWhiteSpace(request.EconomicCode)
                ? request.EconomicCode.Trim()
                : null
        };

        if (request.Addresses is { Count: > 0 })
        {
            var validAddresses = request.Addresses
                .Where(a => !string.IsNullOrWhiteSpace(a.AddressLine))
                .ToList();

            for (var i = 0; i < validAddresses.Count; i++)
            {
                var item = validAddresses[i];
                user.Addresses.Add(new UserAddress
                {
                    Title = string.IsNullOrWhiteSpace(item.Title) ? $"бояс {i + 1}" : item.Title.Trim(),
                    Province = item.Province.Trim(),
                    City = item.City.Trim(),
                    AddressLine = item.AddressLine.Trim(),
                    PostalCode = string.IsNullOrWhiteSpace(item.PostalCode) ? null : item.PostalCode.Trim(),
                    ReceiverName = string.IsNullOrWhiteSpace(item.ReceiverName) ? user.FullName : item.ReceiverName.Trim(),
                    ReceiverPhone = string.IsNullOrWhiteSpace(item.ReceiverPhone) ? null : item.ReceiverPhone.Trim(),
                    IsDefault = i == 0 || item.IsDefault
                });
            }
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
}