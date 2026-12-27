using IndustrialCRM.ApplicationContract.Interfaces;
using IndustrialCRM.Application.Services;
using IndustrialCRM.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IndustrialCRM.Web.Controllers;

[Authorize(Roles = AppRoles.Administrator)]
public partial class AdminController(IAccountDirectory accounts, IProductService products, PricingService pricing, ProductAdminService catalog) : Controller
{
    [HttpGet]
    public IActionResult Index() => View();

    [HttpGet]
    public async Task<IActionResult> Pricing(CancellationToken cancellationToken)
    {
        var rows = await products.ListPricingAsync(cancellationToken);
        return View(PricingViewModel.FromRows(rows) with { Offers = await pricing.Offers(cancellationToken) });
    }

    [HttpPost, ValidateAntiForgeryToken, RequestFormLimits(ValueCountLimit = 4096)]
    public async Task<IActionResult> SavePricing(List<PriceInput> changes, string tab, CancellationToken ct)
    {
        TempData["Notice"] = ModelState.IsValid
            ? await pricing.Save(changes, User.Identity!.Name!, ct)
            : "مقادیر ارسالی معتبر نیستند. هیچ قیمتی تغییر نکرد.";
        return RedirectToAction(nameof(Pricing), new { tab = tab == "trading" ? "trading" : "products" });
    }

    [HttpGet]
    public async Task<IActionResult> Customers(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "مشتریان";
        return View("Users", await accounts.ListAsync(customersOnly: true, cancellationToken));
    }

    [HttpGet]
    public async Task<IActionResult> Users(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "کاربران";
        return View(await accounts.ListAsync(customersOnly: false, cancellationToken));
    }
}
