using Microsoft.AspNetCore.Mvc;

namespace IndustrialCRM.Web.Controllers;

// Keep old bookmarks working after retiring the store category directory.
public class CategoriesController : Controller
{
    [HttpGet]
    public IActionResult Index() => RedirectToAction("Index", "Products");
}
