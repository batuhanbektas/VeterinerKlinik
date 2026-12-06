using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Models;

namespace VetClinic.Controllers;

[Authorize(Roles = Roles.Admin)]
public class ReportsController : Controller
{
    public IActionResult Services()
    {
        ViewData["Title"] = "Hizmet Raporu";
        return View();
    }
}
