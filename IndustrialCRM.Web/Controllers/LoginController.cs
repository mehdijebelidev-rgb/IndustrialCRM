using IndustrialCRM.ApplicationContract.Interfaces;
using IndustrialCRM.Domain.Entities.User;
using IndustrialCRM.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IndustrialCRM.Web.Controllers;

public class LoginController(SignInManager<User> signInManager, UserManager<User> users,
    IUserRegistrationService registration) : Controller
{
    [HttpGet]
    public IActionResult Index(string? returnUrl = null) =>
        View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await users.FindByNameAsync(model.Username.Trim());
        if (user is null || !user.IsActive || user.IsDeleted ||
            !(await signInManager.PasswordSignInAsync(user, model.Password, false, lockoutOnFailure: true)).Succeeded)
        {
            ModelState.AddModelError(string.Empty, "نام کاربری یا رمز عبور اشتباه است.");
            return View(model);
        }

        return Url.IsLocalUrl(model.ReturnUrl)
            ? LocalRedirect(model.ReturnUrl)
            : RedirectToAction(nameof(HomeController.Index), "Home");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register() =>
        User.Identity?.IsAuthenticated == true
            ? RedirectToAction(nameof(HomeController.Index), "Home")
            : View(new RegisterViewModel());

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction(nameof(HomeController.Index), "Home");

        if (!ModelState.IsValid)
            return View(model);

        var request = new UserRegistrationRequest(
            Username: model.Username,
            FirstName: model.FirstName,
            LastName: model.LastName,
            Password: model.Password,
            IsLegalEntity: model.CustomerType == CustomerAccountType.Legal,
            NationalCode: model.NationalCode,
            CompanyName: model.CompanyName,
            CompanyNationalId: model.CompanyNationalId,
            EconomicCode: model.EconomicCode,
            Addresses: model.Addresses
                .Select(a => new UserAddressRegistrationItem(
                    a.Title, a.Province, a.City, a.AddressLine,
                    a.PostalCode, a.ReceiverName, a.ReceiverPhone, a.IsDefault))
                .ToList());

        var result = await registration.RegisterAsync(request, cancellationToken);

        if (result.Succeeded)
        {
            TempData["RegistrationSucceeded"] = true;
            return RedirectToAction(nameof(Index));
        }

        foreach (var error in result.Errors)
        {
            var (field, message) = error.Code switch
            {
                nameof(IdentityErrorDescriber.DuplicateUserName) =>
                    (nameof(model.Username), "این نام کاربری قبلاً ثبت شده است."),
                nameof(IdentityErrorDescriber.InvalidUserName) =>
                    (nameof(model.Username), "نام کاربری فقط می‌تواند شامل حروف انگلیسی، اعداد انگلیسی و نشانه‌های -._@+ باشد."),
                nameof(IdentityErrorDescriber.PasswordTooShort) =>
                    (nameof(model.Password), $"رمز عبور باید حداقل {users.Options.Password.RequiredLength} کاراکتر باشد."),
                nameof(IdentityErrorDescriber.PasswordRequiresUpper) =>
                    (nameof(model.Password), "رمز عبور باید حداقل یک حرف بزرگ انگلیسی داشته باشد."),
                nameof(IdentityErrorDescriber.PasswordRequiresLower) =>
                    (nameof(model.Password), "رمز عبور باید حداقل یک حرف کوچک انگلیسی داشته باشد."),
                nameof(IdentityErrorDescriber.PasswordRequiresDigit) =>
                    (nameof(model.Password), "رمز عبور باید حداقل یک عدد انگلیسی داشته باشد."),
                nameof(IdentityErrorDescriber.PasswordRequiresNonAlphanumeric) =>
                    (nameof(model.Password), "رمز عبور باید حداقل یک نشانه مانند ! یا # داشته باشد."),
                nameof(IdentityErrorDescriber.PasswordRequiresUniqueChars) =>
                    (nameof(model.Password), $"رمز عبور باید حداقل {users.Options.Password.RequiredUniqueChars} کاراکتر متفاوت داشته باشد."),
                _ => (string.Empty, "ساخت حساب انجام نشد. دوباره تلاش کنید.")
            };
            ModelState.AddModelError(field, message);
        }

        return View(model);
    }

    [HttpGet]
    public IActionResult AccessDenied() => StatusCode(403, "دسترسی به این صفحه مجاز نیست.");

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(Index));
    }
}
