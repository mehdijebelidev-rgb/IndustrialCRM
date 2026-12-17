using System.ComponentModel.DataAnnotations;
using IndustrialCRM.Web.Localization;
using Microsoft.Extensions.Localization;

namespace IndustrialCRM.Web.Models;

public enum CustomerAccountType
{
    Individual = 1,
    Legal = 2
}

public class RegisterViewModel : IValidatableObject
{
    [Display(Name = "CustomerType")]
    [Required(ErrorMessage = "RequiredField")]
    public CustomerAccountType CustomerType { get; set; } = CustomerAccountType.Individual;

    [Display(Name = "FirstName")]
    [Required(ErrorMessage = "RequiredField")]
    [MaxLength(100, ErrorMessage = "MaxLength")]
    public string FirstName { get; set; } = string.Empty;

    [Display(Name = "LastName")]
    [Required(ErrorMessage = "RequiredField")]
    [MaxLength(100, ErrorMessage = "MaxLength")]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "Username")]
    [Required(ErrorMessage = "RequiredField")]
    [MaxLength(100, ErrorMessage = "MaxLength")]
    public string Username { get; set; } = string.Empty;

    [Display(Name = "Password")]
    [Required(ErrorMessage = "RequiredField")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "ConfirmPassword")]
    [Required(ErrorMessage = "RequiredField")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "PasswordsDoNotMatch")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Display(Name = "NationalCode")]
    [MaxLength(10, ErrorMessage = "MaxLength")]
    public string? NationalCode { get; set; }

    [Display(Name = "CompanyName")]
    [MaxLength(200, ErrorMessage = "MaxLength")]
    public string? CompanyName { get; set; }

    [Display(Name = "CompanyNationalId")]
    [MaxLength(20, ErrorMessage = "MaxLength")]
    public string? CompanyNationalId { get; set; }

    [Display(Name = "EconomicCode")]
    [MaxLength(20, ErrorMessage = "MaxLength")]
    public string? EconomicCode { get; set; }

    public List<RegisterAddressItemViewModel> Addresses { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CustomerType != CustomerAccountType.Legal)
            yield break;

        var text = validationContext.GetRequiredService<IStringLocalizer<CustomerText>>();
        if (string.IsNullOrWhiteSpace(CompanyName))
            yield return new ValidationResult(text["CompanyNameRequired"], [nameof(CompanyName)]);

        if (string.IsNullOrWhiteSpace(CompanyNationalId))
            yield return new ValidationResult(text["CompanyIdRequired"], [nameof(CompanyNationalId)]);
    }
}

public class RegisterAddressItemViewModel
{
    public string? Title { get; set; }
    public string? Province { get; set; }
    public string? City { get; set; }

    [Display(Name = "StreetAddress")]
    [Required(ErrorMessage = "RequiredField")]
    public string AddressLine { get; set; } = string.Empty;

    public string? PostalCode { get; set; }
    public string? ReceiverName { get; set; }
    public string? ReceiverPhone { get; set; }
    public bool IsDefault { get; set; }
}
