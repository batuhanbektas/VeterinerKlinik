using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Controllers;

// ana sayfa ve hizmetlerimiz sayfası herkese açık, giriş gerekmiyor
public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        // tek klinik var, çalışma saatlerini ana sayfada göstermek için alıyorum
        ViewBag.Clinic = await _context.Clinics.OrderBy(c => c.Id).FirstOrDefaultAsync();
        ViewBag.VetCount = await _context.Veterinarians.CountAsync();

        // ana sayfada en fazla 6 hizmet gösteriyorum, hepsi Hizmetlerimiz sayfasında
        var services = await _context.Services.OrderBy(s => s.Name).Take(6).ToListAsync();
        return View(services);
    }

    // ziyaretçi de görebilsin diye admin'in ServicesController'ından ayrı bir sayfa yaptım
    public async Task<IActionResult> Services()
    {
        var services = await _context.Services
            .Include(s => s.Veterinarians).ThenInclude(v => v.User)
            .OrderBy(s => s.Name)
            .ToListAsync();

        return View(services);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    // 404, 403 gibi durum kodları için gösterilen sayfa (Program.cs'deki UseStatusCodePagesWithReExecute buraya yönlendiriyor)
    [Route("Home/StatusCode/{code:int}")]
    public IActionResult StatusCodePage(int code)
    {
        ViewBag.Code = code;
        return View("StatusCode");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
