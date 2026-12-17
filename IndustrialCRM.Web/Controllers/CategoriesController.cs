using IndustrialCRM.ApplicationContract.Interfaces;
using IndustrialCRM.Web.Localization;
using Microsoft.AspNetCore.Mvc;

namespace IndustrialCRM.Web.Controllers;

public class CategoriesController(IProductService products) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await products.CategoriesAsync(CatalogText.Language, cancellationToken));
}
