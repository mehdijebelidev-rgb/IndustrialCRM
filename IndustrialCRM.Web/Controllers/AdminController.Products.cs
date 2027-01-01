using IndustrialCRM.Application.Services;
using IndustrialCRM.Domain.Entities;
using IndustrialCRM.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace IndustrialCRM.Web.Controllers;

public partial class AdminController
{
    static bool Trading(Category category) =>
        CatalogMenu.IsTrading(category.Slug, category.Parent?.Slug);

    [HttpGet]
    public async Task<IActionResult> Products(string? tab, CancellationToken ct)
    {
        var groups = (await catalog.List(ct)).ToLookup(p => Trading(p.Category));
        var trading = tab != "products";
        return View(new AdminProducts(trading ? "trading" : "products",
            groups[trading].ToList(), groups[false].Count(), groups[true].Count()));
    }

    [HttpGet]
    public async Task<IActionResult> ProductDetails(int id, CancellationToken ct)
    {
        if (id == 0) return RedirectToAction(nameof(Products));
        var product = await catalog.Details(id, ct);
        if (product == null) return NotFound();
        ViewData["Tab"] = Trading(product.Category) ? "trading" : "products";
        return View(product);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetProductActive(int id, bool? active, CancellationToken ct)
    {
        if (!ModelState.IsValid || active is null || id <= 0) return BadRequest();
        if (!await catalog.SetActive(id, active.Value, ct)) return NotFound();
        TempData["Notice"] = active.Value ? "کالا فعال شد." : "کالا غیرفعال شد.";
        return RedirectToAction(nameof(ProductDetails), new { id });
    }

    private async Task LoadCategories(NewProduct input, string? tab, CancellationToken ct)
    {
        var trading = tab == "trading";
        ViewData["Tab"] = trading ? "trading" : "products";
        input.Categories = (await catalog.Categories(ct)).Where(c => trading
            ? Trading(c) && c.Slug != CatalogMenu.IronAndSteelSlug
            : CatalogMenu.Products.Any(t => t.Slug == c.Slug)).ToList();
    }

    [HttpGet]
    public async Task<IActionResult> CreateProduct(string? tab, CancellationToken ct)
    {
        var input = new NewProduct();
        await LoadCategories(input, tab, ct);
        return View(input);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProduct(NewProduct input, string? tab, [FromServices] ProductImages images, CancellationToken ct)
    {
        await LoadCategories(input, tab, ct);
        if (input.CategoryId > 0 && !input.Categories.Any(c => c.Id == input.CategoryId))
            ModelState.AddModelError(nameof(input.CategoryId), "نوع کالا متعلق به این بخش نیست.");
        if (tab == "trading" && string.IsNullOrWhiteSpace(input.Brand))
            ModelState.AddModelError(nameof(input.Brand), "نام کارخانه را وارد کنید.");
        decimal? price = null;
        if (!string.IsNullOrWhiteSpace(input.Amount))
        {
            if (PricingService.TryAmount(input.Amount, out var value)) price = value;
            else ModelState.AddModelError(nameof(input.Amount), "قیمت باید عدد مثبت با حداکثر دو رقم اعشار باشد.");
        }
        if (!ModelState.IsValid) return View(input);

        var product = new Product
        {
            Title = input.Title.Trim(), Code = input.Code, CategoryId = input.CategoryId,
            Unit = input.Unit.Trim(), Brand = tab == "trading" ? input.Brand!.Trim() : "سوپر اکشن", Price = price,
            Description = input.Description?.Trim(), IsActive = input.IsActive
        };
        foreach (var (name, value) in new[] { ("سایز", input.Size), ("گرید", input.Grade), ("نوع", input.Kind) })
            if (!string.IsNullOrWhiteSpace(value))
                product.Attributes.Add(new ProductAttribute { Name = name, Value = value.Trim(), SortOrder = product.Attributes.Count });

        string? photo = null;
        if (tab != "trading" && input.Photo != null)
        {
            photo = await images.Save(input.Photo, ct);
            if (photo == null)
            {
                ModelState.AddModelError(nameof(input.Photo), "عکس باید JPG، PNG یا WebP و حداکثر ۵ مگابایت باشد.");
                return View(input);
            }
            product.ImageUrl = ProductImages.Url(photo);
        }

        string? error;
        var saved = false;
        try
        {
            error = await catalog.Create(product, User.Identity!.Name!, ct);
            saved = error == null;
        }
        finally
        {
            if (!saved && photo != null) System.IO.File.Delete(images.Location(photo));
        }
        if (error != null)
        {
            ModelState.AddModelError("", error);
            return View(input);
        }
        TempData["Notice"] = "کالا ثبت شد.";
        return RedirectToAction(nameof(ProductDetails), new { id = product.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProduct(int id, string? tab, CancellationToken ct)
    {
        if (!await catalog.Delete(id, ct)) return NotFound();
        TempData["Notice"] = "کالا حذف شد. سوابق و اطلاعات آن در پایگاه داده محفوظ است.";
        return RedirectToAction(nameof(Products), new { tab = tab == "trading" ? "trading" : "products" });
    }
}
