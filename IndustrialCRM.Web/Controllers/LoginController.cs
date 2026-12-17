using IndustrialCRM.ApplicationContract.Interfaces;
using IndustrialCRM.Domain.Entities.User;
using IndustrialCRM.Web.Models;
using IndustrialCRM.Web.Localization;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IndustrialCRM.Web.Controllers;

public class LoginController(SignInManager<User> signInManager, UserManager<User> users,
    IUserRegistrationService registration, IStringLocalizer<CustomerText> text) : Controller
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
            ModelState.AddModelError(string.Empty, text["InvalidCredentials"]);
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
                .Where(a => !string.IsNullOrWhiteSpace(a.AddressLine))
                .Select((address, index) => new UserAddressRegistrationItem(
                    string.IsNullOrWhiteSpace(address.Title) ? text["AddressNumber", index + 1].Value : address.Title,
                    address.Province ?? "", address.City ?? "", address.AddressLine,
                    address.PostalCode, address.ReceiverName, address.ReceiverPhone, address.IsDefault))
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
                    (nameof(model.Username), text["DuplicateUsername"]),
                nameof(IdentityErrorDescriber.InvalidUserName) =>
                    (nameof(model.Username), text["InvalidUsername"]),
                nameof(IdentityErrorDescriber.PasswordTooShort) =>
                    (nameof(model.Password), text["PasswordLength", users.Options.Password.RequiredLength]),
                nameof(IdentityErrorDescriber.PasswordRequiresUpper) =>
                    (nameof(model.Password), text["PasswordUpper"]),
                nameof(IdentityErrorDescriber.PasswordRequiresLower) =>
                    (nameof(model.Password), text["PasswordLower"]),
                nameof(IdentityErrorDescriber.PasswordRequiresDigit) =>
                    (nameof(model.Password), text["PasswordDigit"]),
                nameof(IdentityErrorDescriber.PasswordRequiresNonAlphanumeric) =>
                    (nameof(model.Password), text["PasswordSymbol"]),
                nameof(IdentityErrorDescriber.PasswordRequiresUniqueChars) =>
                    (nameof(model.Password), text["PasswordUnique", users.Options.Password.RequiredUniqueChars]),
                _ => (string.Empty, text["RegistrationFailed"])
            };
            ModelState.AddModelError(field, message);
        }

        return View(model);
    }

    [HttpGet]
    public IActionResult AccessDenied() => StatusCode(403, text["AccessDenied"].Value);

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(Index));
    }
}
