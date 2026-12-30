using IndustrialCRM.Application.Services;
using IndustrialCRM.ApplicationContract.Interfaces;
using IndustrialCRM.Web.Localization;
using IndustrialCRM.Web.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace IndustrialCRM.Web.Controllers
{
    public class HomeController(IProductService products, PricingService pricing) : Controller
    {
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var catalog = await products.ListAsync(null, null, CatalogText.Language, ct);
            string[] preferred = [SteamBoilerCatalog.Code, WarmWaterBoilerCatalog.Code, ThermalOilBoilerCatalog.Code];
            int Rank(string code) => Array.IndexOf(preferred, code) switch { -1 => preferred.Length, var i => i };
            var featured = catalog.Where(p => !CatalogMenu.IsTrading(p.Category.Slug, p.Category.Parent?.Slug))
                .OrderBy(p => Rank(p.Code))
                .ThenByDescending(p => p.Id).Take(3).ToArray();

            var steel = catalog.Where(p => p.Category.Parent?.Slug == CatalogMenu.IronAndSteelSlug ||
                CatalogMenu.SteelGroups.Any(group => group.Slug == p.Category.Slug)).ToArray();
            var available = steel.Select(p => p.Category.Slug).ToHashSet();
            var prices = (await pricing.RebarPrices(steel, ct))
                .Select(r => new SteelQuote(r, r.Ahan100 != null ? r.Ahan100.Price : r.Product.Price,
                    r.Ahan100?.PublishedUtc ?? r.Product.PriceUpdatedAt))
                .Where(q => q.Amount > 0)
                .OrderByDescending(q => q.Published)
                .ThenBy(q => Math.Abs((q.Row.Size ?? 0) - 16))
                .ToList();
            // Show a mix of steel groups before repeating a group for another mill.
            var quotes = prices.DistinctBy(q => q.Row.Product.Category.Slug)
                .Concat(prices).DistinctBy(q => (q.Row.Product.Category.Slug, q.Row.Product.Brand))
                .Take(3).ToArray();
            return View(new HomeCatalog(featured, quotes, available));
        }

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
