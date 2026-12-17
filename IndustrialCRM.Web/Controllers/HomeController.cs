using IndustrialCRM.ApplicationContract.Interfaces;
using IndustrialCRM.Web.Localization;
using IndustrialCRM.Web.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace IndustrialCRM.Web.Controllers
{
    public class HomeController(IProductService products) : Controller
    {
        public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
            View(await products.CategoriesAsync(CatalogText.Language, cancellationToken));

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
