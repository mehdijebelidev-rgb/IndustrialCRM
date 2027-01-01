using IndustrialCRM.ApplicationContract.Interfaces;
using IndustrialCRM.Web.Localization;
using IndustrialCRM.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace IndustrialCRM.Web.Controllers;

public class ProductsController(IProductService products, IStringLocalizer<CustomerText> text) : Controller
{
    [HttpGet]
    public Task<IActionResult> Index(CancellationToken cancellationToken) =>
        Section(false, cancellationToken);

    [HttpGet]
    public Task<IActionResult> Trading(CancellationToken cancellationToken) =>
        Section(true, cancellationToken);

    private async Task<IActionResult> Section(bool trading, CancellationToken ct)
    {
        ViewData["Trading"] = trading;
        ViewData["Title"] = text[trading ? "TradingProducts" : "ManufacturedProducts"].Value;
        var items = await products.ListAsync(null, null, CatalogText.Language, ct);
        return View("Index", items.Where(p =>
            CatalogMenu.IsTrading(p.Category.Slug, p.Category.Parent?.Slug) == trading).ToArray());
    }

    [HttpGet]
    public Task<IActionResult> Search(string? q, CancellationToken cancellationToken) =>
        List(text["SearchResults"], null, q, cancellationToken);

    [HttpGet]
    public async Task<IActionResult> Category(string? slug, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return NotFound();

        if (CatalogMenu.SteelGroups.Any(item => item.Slug == slug))
            return RedirectToAction(nameof(Category), new { slug = CatalogMenu.IronAndSteelSlug, group = slug });
        ViewData["CategorySlug"] = slug;
        ViewData["Trading"] = CatalogMenu.IsTrading(slug, null);
        var category = await products.FindCategoryAsync(slug, CatalogText.Language, cancellationToken);
        if (category is not null)
        {
            ViewData["Trading"] = CatalogMenu.IsTrading(category.Slug, category.Parent?.Slug);
            return await List(category.DisplayTitle(), category.Slug, null, cancellationToken);
        }

        // The public menu is available before its categories are populated.
        var item = CatalogMenu.Products.Concat(CatalogMenu.Trading).FirstOrDefault(item => item.Slug == slug);
        if (item is null)
            return NotFound();

        ViewData["Title"] = text[item.TitleKey].Value;
        return View("Index", Array.Empty<IndustrialCRM.Domain.Entities.Product>());
    }

    [HttpGet]
    public async Task<IActionResult> Photo(string? id, [FromServices] ProductImages images, CancellationToken ct)
    {
        if (id == null || ProductImages.ContentType(id) is not string mime ||
            !Guid.TryParseExact(Path.GetFileNameWithoutExtension(id), "N", out var key) ||
            id != key.ToString("N") + Path.GetExtension(id))
            return NotFound();
        if (!User.IsInRole(AppRoles.Administrator) && !await products.IsPublishedImageAsync(ProductImages.Url(id), ct))
            return NotFound();
        var path = images.Location(id);
        if (!System.IO.File.Exists(path)) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "private, no-cache";
        return PhysicalFile(path, mime);
    }

    [HttpGet]
    public async Task<IActionResult> Details(string? code, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code))
            return NotFound();

        var key = code.Trim();
        var product = await products.FindProductAsync(key, CatalogText.Language, cancellationToken);
        if (product == null && key != key.ToUpperInvariant())
            product = await products.FindProductAsync(key.ToUpperInvariant(), CatalogText.Language, cancellationToken);
        return product is null ? NotFound() : View(product);
    }

    private async Task<IActionResult> List(string title, string? category, string? query, CancellationToken cancellationToken)
    {
        ViewData["Title"] = title;
        return View("Index", await products.ListAsync(category, query, CatalogText.Language, cancellationToken));
    }
}
