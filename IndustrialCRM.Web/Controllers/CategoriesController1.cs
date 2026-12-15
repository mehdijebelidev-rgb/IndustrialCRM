using Microsoft.AspNetCore.Mvc;

namespace IndustrialCRM.Web.Controllers
{
    public class CategoriesController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
