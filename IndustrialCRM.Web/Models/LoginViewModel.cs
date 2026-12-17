using System.ComponentModel.DataAnnotations;

namespace IndustrialCRM.Web.Models
{
    public class LoginViewModel
    {
        [Display(Name = "Username")]
        [Required(ErrorMessage = "RequiredField")]
        public string Username { get; set; } = string.Empty;

        [Display(Name = "Password")]
        [Required(ErrorMessage = "RequiredField")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public string? ReturnUrl { get; set; }
    }
}
