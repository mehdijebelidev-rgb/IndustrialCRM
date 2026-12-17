using IndustrialCRM.ApplicationContract.Interfaces;
using IndustrialCRM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IndustrialCRM.Application.Services;

public sealed class AccountDirectory(CrmDbContext db) : IAccountDirectory
{
    public const string CustomerRole = "Customer";

    public async Task<IReadOnlyList<AccountRow>> ListAsync(bool customersOnly, CancellationToken cancellationToken)
    {
        var accounts = db.Users.AsNoTracking().Where(user => !user.IsDeleted);
        if (customersOnly)
            accounts = accounts.Where(user => user.CustomerId != null &&
                user.UserRoles.Any(link => link.Role.Name == CustomerRole));

        return await accounts.OrderBy(user => user.UserName)
            .Select(user => new AccountRow(user.UserName!, user.FirstName + " " + user.LastName,
                user.IsActive, user.UserRoles.Select(link => link.Role.DisplayName).ToList()))
            .ToListAsync(cancellationToken);
    }
}
