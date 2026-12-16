namespace IndustrialCRM.ApplicationContract.Interfaces;

public sealed record UserRegistrationRequest(
    string Username,
    string FirstName,
    string LastName,
    string Password,
    bool IsLegalEntity,
    string? NationalCode,
    string? CompanyName,
    string? CompanyNationalId,
    string? EconomicCode,
    IReadOnlyList<UserAddressRegistrationItem> Addresses);

public sealed record UserAddressRegistrationItem(
    string Title,
    string Province,
    string City,
    string AddressLine,
    string? PostalCode,
    string? ReceiverName,
    string? ReceiverPhone,
    bool IsDefault);

public interface IUserRegistrationService
{
    Task<Microsoft.AspNetCore.Identity.IdentityResult> RegisterAsync(
        UserRegistrationRequest request,
        CancellationToken cancellationToken);
}