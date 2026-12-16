using System.ComponentModel.DataAnnotations;

namespace IndustrialCRM.Web.Models;

public enum CustomerAccountType
{
    [Display(Name = "مشتری حقیقی")]
    Individual = 1,

    [Display(Name = "مشتری حقوقی (شرکت / سازمان)")]
    Legal = 2
}

public class RegisterViewModel : IValidatableObject
{
    [Display(Name = "نوع مشتری")]
    [Required(ErrorMessage = "انتخاب نوع مشتری الزامی است.")]
    public CustomerAccountType CustomerType { get; set; } = CustomerAccountType.Individual;

    [Display(Name = "نام")]
    [Required(ErrorMessage = "وارد کردن نام الزامی است.")]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Display(Name = "نام خانوادگی")]
    [Required(ErrorMessage = "وارد کردن نام خانوادگی الزامی است.")]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "نام کاربری")]
    [Required(ErrorMessage = "وارد کردن نام کاربری الزامی است.")]
    [MaxLength(100)]
    public string Username { get; set; } = string.Empty;

    [Display(Name = "رمز عبور")]
    [Required(ErrorMessage = "وارد کردن رمز عبور الزامی است.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "تکرار رمز عبور")]
    [Required(ErrorMessage = "تکرار رمز عبور الزامی است.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "رمز عبور و تکرار آن یکسان نیستند.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    // اطلاعات مشتری حقیقی
    [Display(Name = "کد ملی")]
    [MaxLength(10)]
    public string? NationalCode { get; set; }

    // اطلاعات مشتری حقوقی
    [Display(Name = "نام شرکت / سازمان")]
    [MaxLength(200)]
    public string? CompanyName { get; set; }

    [Display(Name = "شناسه ملی / کد ثبت شرکت")]
    [MaxLength(20)]
    public string? CompanyNationalId { get; set; }

    [Display(Name = "کد اقتصادی")]
    [MaxLength(20)]
    public string? EconomicCode { get; set; }

    // لیست آدرس‌های اختیاری
    public List<RegisterAddressItemViewModel> Addresses { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CustomerType == CustomerAccountType.Legal)
        {
            if (string.IsNullOrWhiteSpace(CompanyName))
                yield return new ValidationResult("برای مشتری حقوقی، وارد کردن نام شرکت الزامی است.", [nameof(CompanyName)]);

            if (string.IsNullOrWhiteSpace(CompanyNationalId))
                yield return new ValidationResult("برای مشتری حقوقی، وارد کردن شناسه ملی / کد ثبت شرکت الزامی است.", [nameof(CompanyNationalId)]);
        }
    }
}

public class RegisterAddressItemViewModel
{
    public string Title { get; set; } = string.Empty;
    public string Province { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string AddressLine { get; set; } = string.Empty;
    public string? PostalCode { get; set; }
    public string? ReceiverName { get; set; }
    public string? ReceiverPhone { get; set; }
    public bool IsDefault { get; set; }
}