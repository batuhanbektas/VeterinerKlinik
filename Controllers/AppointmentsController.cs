using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Models;
using VetClinic.Models.Entities;
using VetClinic.Models.ViewModels;
using VetClinic.Services;

namespace VetClinic.Controllers;

[Authorize(Roles = Roles.Admin + "," + Roles.Uye)]
public class AppointmentsController : Controller
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly UserManager<ApplicationUser> _userManager;

    public AppointmentsController(IAppointmentService appointmentService, IPetService petService, UserManager<ApplicationUser> userManager)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _userManager = userManager;
    }

    private string CurrentUserId => _userManager.GetUserId(User)!;
    private bool IsAdmin => User.IsInRole(Roles.Admin);

    public async Task<IActionResult> Index()
    {
        var appointments = await _appointmentService.GetAppointmentsAsync(CurrentUserId, IsAdmin);
        return View(appointments);
    }

    public async Task<IActionResult> Details(int id)
    {
        var appointment = await _appointmentService.GetAsync(id, CurrentUserId, IsAdmin);
        if (appointment == null)
            return NotFound();

        return View(appointment);
    }

    public async Task<IActionResult> Create(int? petId, int? serviceId, DateOnly? date)
    {
        var model = new AppointmentCreateViewModel
        {
            PetId = petId,
            ServiceId = serviceId,
            Date = date ?? DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        };

        if (serviceId != null && date != null)
        {
            if (petId == null)
                ModelState.AddModelError(nameof(model.PetId), "Evcil hayvan seçmelisin.");

            if (date < DateOnly.FromDateTime(DateTime.Today))
                ModelState.AddModelError(nameof(model.Date), "Geçmiş bir tarih seçilemez.");

            if (ModelState.IsValid)
            {
                model.AvailableVets = await _appointmentService.GetAvailableVetsAsync(serviceId.Value, date.Value);
                model.Searched = true;
            }
        }

        await LoadListsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentCreateViewModel model)
    {
        if (model.VeterinarianId == null || model.Time == null)
            ModelState.AddModelError(string.Empty, "Hekim ve saat seçmelisin.");

        if (ModelState.IsValid)
        {
            var appointment = new Appointment
            {
                PetId = model.PetId!.Value,
                ServiceId = model.ServiceId!.Value,
                VeterinarianId = model.VeterinarianId!.Value,
                StartTime = model.Date!.Value.ToDateTime(model.Time!.Value)
            };

            var error = await _appointmentService.CreateAsync(appointment, CurrentUserId, IsAdmin);
            if (error == null)
            {
                TempData["Success"] = "Randevu oluşturuldu. Hekim onayladığında kesinleşecek.";
                return RedirectToAction(nameof(Details), new { id = appointment.Id });
            }

            ModelState.AddModelError(string.Empty, error);
        }

        if (model.ServiceId != null && model.Date != null)
        {
            model.AvailableVets = await _appointmentService.GetAvailableVetsAsync(model.ServiceId.Value, model.Date.Value);
            model.Searched = true;
        }

        await LoadListsAsync(model);
        return View(model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var appointment = await _appointmentService.GetAsync(id, CurrentUserId, IsAdmin);
        if (appointment == null)
            return NotFound();

        if ((appointment.Status != AppointmentStatus.Bekliyor && appointment.Status != AppointmentStatus.Onaylandi)
            || appointment.StartTime <= DateTime.Now)
        {
            TempData["Error"] = "Sadece ileri tarihli, bekleyen veya onaylanmış randevular düzenlenebilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var model = new AppointmentEditViewModel
        {
            Id = appointment.Id,
            PetId = appointment.PetId,
            ServiceId = appointment.ServiceId,
            VeterinarianId = appointment.VeterinarianId,
            Date = DateOnly.FromDateTime(appointment.StartTime),
            Time = TimeOnly.FromDateTime(appointment.StartTime)
        };

        await LoadEditListsAsync(model, appointment.Pet!.OwnerId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AppointmentEditViewModel model)
    {
        if (id != model.Id)
            return NotFound();

        // sahiplik kontrolü: başkasının randevusuysa null gelir
        var appointment = await _appointmentService.GetAsync(id, CurrentUserId, IsAdmin);
        if (appointment == null)
            return NotFound();

        if (ModelState.IsValid)
        {
            var startTime = model.Date!.Value.ToDateTime(model.Time!.Value);
            var error = await _appointmentService.UpdateAsync(appointment, model.PetId!.Value, model.ServiceId!.Value,
                model.VeterinarianId!.Value, startTime);

            if (error == null)
            {
                TempData["Success"] = "Randevu güncellendi. Tekrar hekim onayına gönderildi.";
                return RedirectToAction(nameof(Details), new { id });
            }

            ModelState.AddModelError(string.Empty, error);
        }

        await LoadEditListsAsync(model, appointment.Pet!.OwnerId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var appointment = await _appointmentService.GetAsync(id, CurrentUserId, IsAdmin);
        if (appointment == null)
            return NotFound();

        var error = await _appointmentService.CancelAsync(appointment);
        if (error != null)
            TempData["Error"] = error;
        else
            TempData["Success"] = "Randevu iptal edildi.";

        return RedirectToAction(nameof(Details), new { id });
    }

    // randevu silme sadece admin'e açık. sınıfta Admin,Uye yetkisi var,
    // buradaki attribute ile ikisi birden sağlanmalı yani sadece admin girebiliyor
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var appointment = await _appointmentService.GetAsync(id, CurrentUserId, IsAdmin);
        if (appointment == null)
            return NotFound();

        return View(appointment);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var appointment = await _appointmentService.GetAsync(id, CurrentUserId, IsAdmin);
        if (appointment == null)
            return NotFound();

        await _appointmentService.DeleteAsync(appointment);

        TempData["Success"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadListsAsync(AppointmentCreateViewModel model)
    {
        var pets = await _petService.GetPetsAsync(CurrentUserId, IsAdmin);

        var petItems = pets.Select(p => new
        {
            p.Id,
            Text = IsAdmin ? $"{p.Name} ({p.Owner?.FirstName} {p.Owner?.LastName})" : $"{p.Name} ({p.Species})"
        });

        ViewBag.Pets = new SelectList(petItems, "Id", "Text", model.PetId);
        ViewBag.PetCount = pets.Count;

        var services = await _appointmentService.GetServicesAsync();

        var serviceItems = services.Select(s => new
        {
            s.Id,
            Text = $"{s.Name} ({s.DurationMinutes} dk, {s.Price:C0})"
        });

        ViewBag.Services = new SelectList(serviceItems, "Id", "Text", model.ServiceId);
        ViewBag.SelectedService = services.FirstOrDefault(s => s.Id == model.ServiceId);
        ViewBag.SelectedPet = pets.FirstOrDefault(p => p.Id == model.PetId);
    }

    // düzenleme formundaki listeler. hayvan listesinde sadece randevu sahibinin hayvanları var
    private async Task LoadEditListsAsync(AppointmentEditViewModel model, string ownerId)
    {
        var pets = await _petService.GetPetsAsync(ownerId, false);
        ViewBag.Pets = new SelectList(pets.Select(p => new { p.Id, Text = $"{p.Name} ({p.Species})" }), "Id", "Text", model.PetId);

        var services = await _appointmentService.GetServicesAsync();
        ViewBag.Services = new SelectList(services.Select(s => new { s.Id, Text = $"{s.Name} ({s.DurationMinutes} dk, {s.Price:C0})" }),
            "Id", "Text", model.ServiceId);

        var vets = await _appointmentService.GetVeterinariansAsync();
        ViewBag.Vets = new SelectList(vets.Select(v => new { v.Id, Text = $"Dr. {v.User!.FirstName} {v.User.LastName}" }),
            "Id", "Text", model.VeterinarianId);
    }
}
