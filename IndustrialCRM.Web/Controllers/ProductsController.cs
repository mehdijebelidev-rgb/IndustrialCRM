using IndustrialCRM.ApplicationContract.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace IndustrialCRM.Web.Controllers;

public class ProductsController(IProductService products) : Controller
{
    [HttpGet]
    public Task<IActionResult> Index(CancellationToken cancellationToken) =>
        List("محصولات", null, null, cancellationToken);

    [HttpGet]
    public Task<IActionResult> Search(string? q, CancellationToken cancellationToken) =>
        List("نتایج جست‌وجو", null, q, cancellationToken);

    [HttpGet]
    public async Task<IActionResult> Category(string? slug, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return NotFound();

        var category = await products.FindCategoryAsync(slug, cancellationToken);
        if (category is null)
            return NotFound();

        return await List(category.Title, category.Slug, null, cancellationToken);
    }

    [HttpGet]
    public async Task<IActionResult> Details(string? code, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code))
            return NotFound();

        var product = await products.FindProductAsync(code.Trim().ToUpperInvariant(), cancellationToken);
        return product is null ? NotFound() : View(product);
    }

    private async Task<IActionResult> List(string title, string? category, string? query, CancellationToken cancellationToken)
    {
        ViewData["Title"] = title;
        return View("Index", await products.ListAsync(category, query, cancellationToken));
    }
}
