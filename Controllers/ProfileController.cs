using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Models.Entities;
using VetClinic.Models.ViewModels;
using VetClinic.Services;

namespace VetClinic.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IApiTokenService _tokenService;

    public ProfileController(UserManager<ApplicationUser> userManager, IApiTokenService tokenService)
    {
        _userManager = userManager;
        _tokenService = tokenService;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return NotFound();

        var model = new ProfileViewModel
        {
            FullName = $"{user.FirstName} {user.LastName}",
            Email = user.Email ?? "",
            Roles = string.Join(", ", await _userManager.GetRolesAsync(user)),
            HasToken = await _tokenService.HasTokenAsync(user),
            NewToken = TempData["NewToken"] as string,
            McpUrl = $"{Request.Scheme}://{Request.Host}/mcp"
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateToken()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return NotFound();

        TempData["NewToken"] = await _tokenService.CreateTokenAsync(user);
        TempData["Success"] = "Yeni token oluşturuldu. Eski token artık çalışmaz.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteToken()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return NotFound();

        await _tokenService.DeleteTokenAsync(user);
        TempData["Success"] = "Token silindi, MCP erişimi kapatıldı.";
        return RedirectToAction(nameof(Index));
    }
}
