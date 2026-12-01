using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Models.Entities;
using VetClinic.Models.ViewModels;

namespace VetClinic.Controllers;

[Authorize(Roles = Roles.Admin)]
public class VeterinariansController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinariansController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(int? specialtyId)
    {
        var query = _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .Include(v => v.Availabilities)
            .AsSplitQuery()
            .AsQueryable();

        if (specialtyId != null)
            query = query.Where(v => v.Specialties.Any(s => s.Id == specialtyId));

        var vets = await query
            .OrderBy(v => v.User!.FirstName)
            .ThenBy(v => v.User!.LastName)
            .ToListAsync();

        var specialties = await _context.Specialties.OrderBy(s => s.Name).ToListAsync();
        ViewBag.SpecialtyList = new SelectList(specialties, "Id", "Name", specialtyId);

        return View(vets);
    }

    public async Task<IActionResult> Details(int id)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .Include(v => v.Availabilities)
            .AsSplitQuery()
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null)
            return NotFound();

        ViewBag.AppointmentCount = await _context.Appointments.CountAsync(a => a.VeterinarianId == id);
        return View(vet);
    }

    public async Task<IActionResult> Create()
    {
        await FillListsAsync();
        return View(new VeterinarianCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianCreateViewModel model)
    {
        if (!string.IsNullOrEmpty(model.Email) && await _userManager.FindByEmailAsync(model.Email) != null)
            ModelState.AddModelError("Email", "Bu e-posta ile kayıtlı bir kullanıcı zaten var.");

        if (!ModelState.IsValid)
        {
            await FillListsAsync();
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true,
            FirstName = model.FirstName,
            LastName = model.LastName,
            PhoneNumber = model.PhoneNumber
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            await FillListsAsync();
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, Roles.Veteriner);

        var vet = new Veterinarian
        {
            UserId = user.Id,
            Specialties = await _context.Specialties.Where(s => model.SelectedSpecialtyIds.Contains(s.Id)).ToListAsync(),
            Services = await _context.Services.Where(s => model.SelectedServiceIds.Contains(s.Id)).ToListAsync()
        };

        _context.Veterinarians.Add(vet);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Veteriner eklendi. Şimdi çalışma saatlerini girebilirsin.";
        return RedirectToAction("Index", "Availabilities", new { vetId = vet.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null)
            return NotFound();

        var model = new VeterinarianFormViewModel
        {
            Id = vet.Id,
            FirstName = vet.User!.FirstName,
            LastName = vet.User.LastName,
            Email = vet.User.Email ?? "",
            PhoneNumber = vet.User.PhoneNumber,
            SelectedSpecialtyIds = vet.Specialties.Select(s => s.Id).ToList(),
            SelectedServiceIds = vet.Services.Select(s => s.Id).ToList()
        };

        await FillListsAsync();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianFormViewModel model)
    {
        if (id != model.Id)
            return NotFound();

        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null)
            return NotFound();

        if (!string.IsNullOrEmpty(model.Email))
        {
            var sameEmail = await _userManager.FindByEmailAsync(model.Email);
            if (sameEmail != null && sameEmail.Id != vet.UserId)
                ModelState.AddModelError("Email", "Bu e-posta ile kayıtlı bir kullanıcı zaten var.");
        }

        if (!ModelState.IsValid)
        {
            await FillListsAsync();
            return View(model);
        }

        var user = vet.User!;
        user.FirstName = model.FirstName;
        user.LastName = model.LastName;
        user.PhoneNumber = model.PhoneNumber;
        user.Email = model.Email;
        user.UserName = model.Email;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            await FillListsAsync();
            return View(model);
        }

        vet.Specialties.Clear();
        vet.Specialties.AddRange(await _context.Specialties.Where(s => model.SelectedSpecialtyIds.Contains(s.Id)).ToListAsync());

        vet.Services.Clear();
        vet.Services.AddRange(await _context.Services.Where(s => model.SelectedServiceIds.Contains(s.Id)).ToListAsync());

        await _context.SaveChangesAsync();

        TempData["Success"] = "Veteriner bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null)
            return NotFound();

        ViewBag.AppointmentCount = await _context.Appointments.CountAsync(a => a.VeterinarianId == id);
        return View(vet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null)
            return NotFound();

        if (await _context.Appointments.AnyAsync(a => a.VeterinarianId == id))
        {
            TempData["Error"] = "Bu veterinere ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var user = vet.User!;

        _context.Veterinarians.Remove(vet);
        await _context.SaveChangesAsync();

        if (await _context.Pets.AnyAsync(p => p.OwnerId == user.Id))
        {
            await _userManager.RemoveFromRoleAsync(user, Roles.Veteriner);
            await _userManager.AddToRoleAsync(user, Roles.Uye);
        }
        else
        {
            await _userManager.DeleteAsync(user);
        }

        TempData["Success"] = "Veteriner silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task FillListsAsync()
    {
        ViewBag.AllSpecialties = await _context.Specialties.OrderBy(s => s.Name).ToListAsync();
        ViewBag.AllServices = await _context.Services.OrderBy(s => s.Name).ToListAsync();
    }
}
