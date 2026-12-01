using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Models;
using VetClinic.Models.Entities;
using VetClinic.Services;

namespace VetClinic.Controllers;

[Authorize(Roles = Roles.Admin + "," + Roles.Veteriner)]
public class AvailabilitiesController : Controller
{
    private readonly IAvailabilityService _availabilityService;
    private readonly UserManager<ApplicationUser> _userManager;

    public AvailabilitiesController(IAvailabilityService availabilityService, UserManager<ApplicationUser> userManager)
    {
        _availabilityService = availabilityService;
        _userManager = userManager;
    }

    private string CurrentUserId => _userManager.GetUserId(User)!;
    private bool IsAdmin => User.IsInRole(Roles.Admin);

    public async Task<IActionResult> Index(int? vetId)
    {
        var vet = await _availabilityService.GetVeterinarianAsync(vetId, CurrentUserId, IsAdmin);
        if (vet == null)
            return NotFound();

        ViewBag.Vet = vet;
        ViewBag.Clinic = await _availabilityService.GetClinicAsync();

        var list = await _availabilityService.GetByVeterinarianAsync(vet.Id);
        return View(list);
    }

    public async Task<IActionResult> Create(int? vetId)
    {
        var vet = await _availabilityService.GetVeterinarianAsync(vetId, CurrentUserId, IsAdmin);
        if (vet == null)
            return NotFound();

        ViewBag.Vet = vet;

        var model = new VetAvailability
        {
            VeterinarianId = vet.Id,
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(17, 0)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("VeterinarianId,DayOfWeek,StartTime,EndTime")] VetAvailability availability)
    {
        var vet = await _availabilityService.GetVeterinarianAsync(availability.VeterinarianId, CurrentUserId, IsAdmin);
        if (vet == null)
            return NotFound();

        availability.VeterinarianId = vet.Id;

        if (ModelState.IsValid)
        {
            var error = await _availabilityService.AddAsync(availability);
            if (error != null)
                ModelState.AddModelError(string.Empty, error);
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Vet = vet;
            return View(availability);
        }

        TempData["Success"] = "Çalışma saati eklendi.";
        return RedirectToAction(nameof(Index), new { vetId = vet.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var availability = await _availabilityService.GetAsync(id, CurrentUserId, IsAdmin);
        if (availability == null)
            return NotFound();

        ViewBag.Vet = availability.Veterinarian;
        return View(availability);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,DayOfWeek,StartTime,EndTime")] VetAvailability form)
    {
        if (id != form.Id)
            return NotFound();

        var availability = await _availabilityService.GetAsync(id, CurrentUserId, IsAdmin);
        if (availability == null)
            return NotFound();

        availability.DayOfWeek = form.DayOfWeek;
        availability.StartTime = form.StartTime;
        availability.EndTime = form.EndTime;

        if (ModelState.IsValid)
        {
            var error = await _availabilityService.UpdateAsync(availability);
            if (error != null)
                ModelState.AddModelError(string.Empty, error);
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Vet = availability.Veterinarian;
            return View(availability);
        }

        TempData["Success"] = "Çalışma saati güncellendi.";
        return RedirectToAction(nameof(Index), new { vetId = availability.VeterinarianId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var availability = await _availabilityService.GetAsync(id, CurrentUserId, IsAdmin);
        if (availability == null)
            return NotFound();

        var vetId = availability.VeterinarianId;
        await _availabilityService.DeleteAsync(availability);

        TempData["Success"] = "Çalışma saati silindi.";
        return RedirectToAction(nameof(Index), new { vetId });
    }
}
