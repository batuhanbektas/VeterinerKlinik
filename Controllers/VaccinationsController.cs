using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Models;
using VetClinic.Models.Entities;
using VetClinic.Services;

namespace VetClinic.Controllers;

[Authorize(Roles = Roles.Admin + "," + Roles.Uye)]
public class VaccinationsController : Controller
{
    private readonly IVaccinationService _vaccinationService;
    private readonly IPetService _petService;
    private readonly UserManager<ApplicationUser> _userManager;

    public VaccinationsController(IVaccinationService vaccinationService, IPetService petService, UserManager<ApplicationUser> userManager)
    {
        _vaccinationService = vaccinationService;
        _petService = petService;
        _userManager = userManager;
    }

    private string CurrentUserId => _userManager.GetUserId(User)!;
    private bool IsAdmin => User.IsInRole(Roles.Admin);

    public async Task<IActionResult> Create(int petId)
    {
        var pet = await _petService.GetPetAsync(petId, CurrentUserId, IsAdmin);
        if (pet == null)
            return NotFound();

        ViewBag.Pet = pet;

        var record = new VaccinationRecord
        {
            PetId = pet.Id,
            AdministeredDate = DateOnly.FromDateTime(DateTime.Today)
        };

        return View(record);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("PetId,VaccineName,AdministeredDate,NextDueDate")] VaccinationRecord record)
    {
        var pet = await _petService.GetPetAsync(record.PetId, CurrentUserId, IsAdmin);
        if (pet == null)
            return NotFound();

        record.Pet = pet;

        if (ModelState.IsValid)
        {
            var error = await _vaccinationService.AddAsync(record);
            if (error != null)
                ModelState.AddModelError(string.Empty, error);
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Pet = pet;
            return View(record);
        }

        TempData["Success"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Details", "Pets", new { id = pet.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var record = await _vaccinationService.GetAsync(id, CurrentUserId, IsAdmin);
        if (record == null)
            return NotFound();

        ViewBag.Pet = record.Pet;
        return View(record);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,VaccineName,AdministeredDate,NextDueDate")] VaccinationRecord form)
    {
        if (id != form.Id)
            return NotFound();

        var record = await _vaccinationService.GetAsync(id, CurrentUserId, IsAdmin);
        if (record == null)
            return NotFound();

        record.VaccineName = form.VaccineName;
        record.AdministeredDate = form.AdministeredDate;
        record.NextDueDate = form.NextDueDate;

        if (ModelState.IsValid)
        {
            var error = await _vaccinationService.UpdateAsync(record);
            if (error != null)
                ModelState.AddModelError(string.Empty, error);
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Pet = record.Pet;
            return View(record);
        }

        TempData["Success"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "Pets", new { id = record.PetId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var record = await _vaccinationService.GetAsync(id, CurrentUserId, IsAdmin);
        if (record == null)
            return NotFound();

        var petId = record.PetId;
        await _vaccinationService.DeleteAsync(record);

        TempData["Success"] = "Aşı kaydı silindi.";
        return RedirectToAction("Details", "Pets", new { id = petId });
    }
}
