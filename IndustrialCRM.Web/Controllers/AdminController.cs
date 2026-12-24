using IndustrialCRM.ApplicationContract.Interfaces;
using IndustrialCRM.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IndustrialCRM.Web.Controllers;

[Authorize(Roles = AppRoles.Administrator)]
public class AdminController(IAccountDirectory accounts, IProductService products) : Controller
{
    [HttpGet]
    public IActionResult Index() => View();

    [HttpGet]
    public async Task<IActionResult> Pricing(CancellationToken cancellationToken)
    {
        var rows = await products.ListPricingAsync(cancellationToken);
        return View(PricingViewModel.FromRows(rows));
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
