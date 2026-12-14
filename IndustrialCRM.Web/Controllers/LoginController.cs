using System.Security.Claims;
using IndustrialCRM.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IndustrialCRM.Web.Controllers
{
    public class LoginController(IWebHostEnvironment environment) : Controller
    {
        private const string DevelopmentUsername = "admin";
        private const string DevelopmentPassword = "CrmDev!2026";

        [HttpGet]
        public IActionResult Index([FromQuery] string? returnUrl = null)
        {
            if (!environment.IsDevelopment())
            {
                return NotFound();
            }

            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(LoginViewModel model)
        {
            if (!environment.IsDevelopment())
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (model.Username != DevelopmentUsername || model.Password != DevelopmentPassword)
            {
                ModelState.AddModelError(string.Empty, "نام کاربری یا رمز عبور اشتباه است.");
                return View(model);
            }

            var identity = new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.Name, DevelopmentUsername),
                    new Claim(ClaimTypes.Role, AppRoles.Administrator)
                ],
                CookieAuthenticationDefaults.AuthenticationScheme);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            if (Url.IsLocalUrl(model.ReturnUrl))
            {
                return LocalRedirect(model.ReturnUrl);
            }

            return RedirectToAction(nameof(HomeController.Index), "Home");
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Index));
        }
    }
}
