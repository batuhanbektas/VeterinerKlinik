using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Models;
using VetClinic.Models.Entities;
using VetClinic.Services;

namespace VetClinic.Controllers;

[Authorize(Roles = Roles.Admin + "," + Roles.Uye)]
public class PetsController : Controller
{
    private readonly IPetService _petService;
    private readonly UserManager<ApplicationUser> _userManager;

    public PetsController(IPetService petService, UserManager<ApplicationUser> userManager)
    {
        _petService = petService;
        _userManager = userManager;
    }

    private string CurrentUserId => _userManager.GetUserId(User)!;
    private bool IsAdmin => User.IsInRole(Roles.Admin);

    public async Task<IActionResult> Index()
    {
        var pets = await _petService.GetPetsAsync(CurrentUserId, IsAdmin);
        return View(pets);
    }

    public async Task<IActionResult> Details(int id)
    {
        var pet = await _petService.GetPetAsync(id, CurrentUserId, IsAdmin);
        if (pet == null)
            return NotFound();

        return View(pet);
    }

    public async Task<IActionResult> Create()
    {
        if (IsAdmin)
            await LoadOwnersAsync(null);

        return View(new Pet());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Species,Breed,BirthDate,WeightKg,OwnerId")] Pet pet, IFormFile? photo)
    {
        ModelState.Remove(nameof(Pet.OwnerId));

        if (IsAdmin)
        {
            var owner = await _userManager.FindByIdAsync(pet.OwnerId ?? "");
            if (owner == null || !await _userManager.IsInRoleAsync(owner, Roles.Uye))
                ModelState.AddModelError(nameof(Pet.OwnerId), "Hayvan sahibini seçmelisin.");
        }
        else
        {
            pet.OwnerId = CurrentUserId;
        }

        if (ModelState.IsValid)
        {
            var error = await _petService.AddAsync(pet, photo);
            if (error != null)
                ModelState.AddModelError(string.Empty, error);
        }

        if (!ModelState.IsValid)
        {
            if (IsAdmin)
                await LoadOwnersAsync(pet.OwnerId);

            return View(pet);
        }

        TempData["Success"] = $"{pet.Name} eklendi.";
        return RedirectToAction(nameof(Details), new { id = pet.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var pet = await _petService.GetPetAsync(id, CurrentUserId, IsAdmin);
        if (pet == null)
            return NotFound();

        return View(pet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Species,Breed,BirthDate,WeightKg")] Pet form, IFormFile? photo, bool removePhoto)
    {
        if (id != form.Id)
            return NotFound();

        var pet = await _petService.GetPetAsync(id, CurrentUserId, IsAdmin);
        if (pet == null)
            return NotFound();

        ModelState.Remove(nameof(Pet.OwnerId));

        pet.Name = form.Name;
        pet.Species = form.Species;
        pet.Breed = form.Breed;
        pet.BirthDate = form.BirthDate;
        pet.WeightKg = form.WeightKg;

        if (ModelState.IsValid)
        {
            var error = await _petService.UpdateAsync(pet, photo, removePhoto);
            if (error != null)
                ModelState.AddModelError(string.Empty, error);
        }

        if (!ModelState.IsValid)
            return View(pet);

        TempData["Success"] = $"{pet.Name} güncellendi.";
        return RedirectToAction(nameof(Details), new { id = pet.Id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var pet = await _petService.GetPetAsync(id, CurrentUserId, IsAdmin);
        if (pet == null)
            return NotFound();

        return View(pet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var pet = await _petService.GetPetAsync(id, CurrentUserId, IsAdmin);
        if (pet == null)
            return NotFound();

        var error = await _petService.DeleteAsync(pet);
        if (error != null)
        {
            TempData["Error"] = error;
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["Success"] = $"{pet.Name} silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadOwnersAsync(string? selectedId)
    {
        var members = await _userManager.GetUsersInRoleAsync(Roles.Uye);

        var items = members
            .OrderBy(u => u.FirstName)
            .ThenBy(u => u.LastName)
            .Select(u => new { u.Id, Text = $"{u.FirstName} {u.LastName} ({u.Email})" });

        ViewBag.Owners = new SelectList(items, "Id", "Text", selectedId);
    }
}
