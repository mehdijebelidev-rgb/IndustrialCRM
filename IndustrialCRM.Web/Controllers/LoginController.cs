using IndustrialCRM.Domain.Entities.User;
using IndustrialCRM.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IndustrialCRM.Web.Controllers;

public class LoginController(SignInManager<User> signInManager, UserManager<User> users) : Controller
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

    [HttpGet]
    public IActionResult AccessDenied() => StatusCode(403, "دسترسی به این صفحه مجاز نیست.");

    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(Index));
    }
}
