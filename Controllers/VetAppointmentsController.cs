using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Models;
using VetClinic.Models.Entities;
using VetClinic.Services;

namespace VetClinic.Controllers;

[Authorize(Roles = Roles.Admin + "," + Roles.Veteriner)]
public class VetAppointmentsController : Controller
{
    private readonly IAppointmentService _appointmentService;
    private readonly UserManager<ApplicationUser> _userManager;

    public VetAppointmentsController(IAppointmentService appointmentService, UserManager<ApplicationUser> userManager)
    {
        _appointmentService = appointmentService;
        _userManager = userManager;
    }

    private string CurrentUserId => _userManager.GetUserId(User)!;
    private bool IsAdmin => User.IsInRole(Roles.Admin);

    [Authorize(Roles = Roles.Veteriner)]
    public async Task<IActionResult> Index()
    {
        var appointments = await _appointmentService.GetVetAppointmentsAsync(CurrentUserId);
        return View(appointments);
    }

    [Authorize(Roles = Roles.Veteriner)]
    public async Task<IActionResult> Details(int id)
    {
        var appointment = await _appointmentService.GetForVetAsync(id, CurrentUserId, false);
        if (appointment == null)
            return NotFound();

        return View(appointment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, string? returnUrl)
    {
        var appointment = await _appointmentService.GetForVetAsync(id, CurrentUserId, IsAdmin);
        if (appointment == null)
            return NotFound();

        var error = await _appointmentService.ApproveAsync(appointment);
        if (error != null)
            TempData["Error"] = error;
        else
            TempData["Success"] = $"{appointment.Pet?.Name} için randevu onaylandı.";

        return GoBack(id, returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? returnUrl)
    {
        var appointment = await _appointmentService.GetForVetAsync(id, CurrentUserId, IsAdmin);
        if (appointment == null)
            return NotFound();

        var error = await _appointmentService.RejectAsync(appointment);
        if (error != null)
            TempData["Error"] = error;
        else
            TempData["Success"] = $"{appointment.Pet?.Name} için randevu reddedildi.";

        return GoBack(id, returnUrl);
    }

    [Authorize(Roles = Roles.Veteriner)]
    public async Task<IActionResult> Note(int id)
    {
        var appointment = await _appointmentService.GetForVetAsync(id, CurrentUserId, false);
        if (appointment == null)
            return NotFound();

        if (appointment.Status != AppointmentStatus.Onaylandi && appointment.Status != AppointmentStatus.Tamamlandi)
        {
            TempData["Error"] = "Bu randevuya muayene notu girilemez.";
            return RedirectToAction(nameof(Details), new { id });
        }

        ViewBag.Appointment = appointment;
        var model = appointment.ExaminationNote ?? new ExaminationNote { AppointmentId = id };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Veteriner)]
    public async Task<IActionResult> Note(int id, [Bind("Note")] ExaminationNote form)
    {
        var appointment = await _appointmentService.GetForVetAsync(id, CurrentUserId, false);
        if (appointment == null)
            return NotFound();

        if (ModelState.IsValid)
        {
            var error = await _appointmentService.SaveNoteAsync(appointment, form.Note);
            if (error == null)
            {
                TempData["Success"] = "Muayene notu kaydedildi.";
                return RedirectToAction(nameof(Details), new { id });
            }

            ModelState.AddModelError(string.Empty, error);
        }

        ViewBag.Appointment = appointment;
        return View(form);
    }

    private IActionResult GoBack(int id, string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        if (IsAdmin)
            return RedirectToAction("Details", "Appointments", new { id });

        return RedirectToAction(nameof(Details), new { id });
    }
}
