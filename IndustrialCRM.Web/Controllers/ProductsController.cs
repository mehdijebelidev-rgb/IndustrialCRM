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
        List(text["Products"], null, null, cancellationToken);

    [HttpGet]
    public Task<IActionResult> Search(string? q, CancellationToken cancellationToken) =>
        List(text["SearchResults"], null, q, cancellationToken);

    [HttpGet]
    public async Task<IActionResult> Category(string? slug, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return NotFound();

        ViewData["CategorySlug"] = slug;
        var category = await products.FindCategoryAsync(slug, CatalogText.Language, cancellationToken);
        if (category is not null)
            return await List(category.DisplayTitle(), category.Slug, null, cancellationToken);

        // The public menu is available before its categories are populated.
        var item = CatalogMenu.Products.Concat(CatalogMenu.Trading).FirstOrDefault(item => item.Slug == slug);
        if (item is null)
            return NotFound();

        ViewData["Title"] = text[item.TitleKey].Value;
        return View("Index", Array.Empty<IndustrialCRM.Domain.Entities.Product>());
    }

    [HttpGet]
    public async Task<IActionResult> Details(string? code, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code))
            return NotFound();

        var product = await products.FindProductAsync(code.Trim().ToUpperInvariant(), CatalogText.Language, cancellationToken);
        return product is null ? NotFound() : View(product);
    }

    private async Task<IActionResult> List(string title, string? category, string? query, CancellationToken cancellationToken)
    {
        ViewData["Title"] = title;
        return View("Index", await products.ListAsync(category, query, CatalogText.Language, cancellationToken));
    }
}
