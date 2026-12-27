using IndustrialCRM.Application.Services;
using IndustrialCRM.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace IndustrialCRM.Web.ViewComponents;

public sealed class RebarPricesViewComponent(PricingService pricing) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(IReadOnlyList<Product> products)
    {
        var rows = await pricing.RebarPrices(products, HttpContext.RequestAborted);
        return View("~/Views/Products/_RebarPrices.cshtml", rows);
    }
}
