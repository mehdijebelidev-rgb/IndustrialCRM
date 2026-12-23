using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IndustrialCRM.Web.Controllers;

[AllowAnonymous]
public sealed class CompanyController : Controller
{
    [HttpGet]
    public IActionResult About() => View();

    [HttpGet]
    public IActionResult Certificates() => View();

    [HttpGet]
    public IActionResult Contact() => View();
}
