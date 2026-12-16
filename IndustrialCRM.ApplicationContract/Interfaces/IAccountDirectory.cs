namespace IndustrialCRM.ApplicationContract.Interfaces;

public interface IAccountDirectory
{
    Task<IReadOnlyList<AccountRow>> ListAsync(bool customersOnly, CancellationToken cancellationToken);
}

public sealed record AccountRow(string Username, string FullName, bool IsActive, IReadOnlyList<string> Roles);
