using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinic.DTOs;
using VetClinic.Models;
using VetClinic.Models.Entities;
using VetClinic.Services;

namespace VetClinic.Controllers.Api;

// randevu api'si: MVC'deki AppointmentsController ile aynı servisi kullanıyor,
// yani çakışma ve sahiplik kontrolleri burada da aynen geçerli
[ApiController]
[Route("api/appointments")]
[Authorize(Roles = Roles.Admin + "," + Roles.Uye)]
public class AppointmentsApiController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;
    private readonly UserManager<ApplicationUser> _userManager;

    public AppointmentsApiController(IAppointmentService appointmentService, UserManager<ApplicationUser> userManager)
    {
        _appointmentService = appointmentService;
        _userManager = userManager;
    }

    private string CurrentUserId => _userManager.GetUserId(User)!;
    private bool IsAdmin => User.IsInRole(Roles.Admin);

    // GET /api/appointments -> kullanıcının randevuları (admin hepsini görür)
    [HttpGet]
    public async Task<ActionResult<List<AppointmentDto>>> GetAll()
    {
        var appointments = await _appointmentService.GetAppointmentsAsync(CurrentUserId, IsAdmin);
        return Ok(appointments.Select(ToDto).ToList());
    }

    // GET /api/appointments/5 -> başkasının randevusuysa 404
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentDto>> Get(int id)
    {
        var appointment = await _appointmentService.GetAsync(id, CurrentUserId, IsAdmin);
        if (appointment == null)
            return NotFound("Randevu bulunamadı.");

        return Ok(ToDto(appointment));
    }

    // POST /api/appointments -> başarılıysa 201 + Location başlığı, kurala uymuyorsa 400 + nedeni
    // [ApiController] olduğu için eksik alan varsa buraya gelmeden otomatik 400 dönüyor
    [HttpPost]
    public async Task<ActionResult<AppointmentDto>> Create(AppointmentCreateDto dto)
    {
        var appointment = new Appointment
        {
            PetId = dto.PetId!.Value,
            ServiceId = dto.ServiceId!.Value,
            VeterinarianId = dto.VeterinarianId!.Value,
            StartTime = dto.StartTime!.Value
        };

        var error = await _appointmentService.CreateAsync(appointment, CurrentUserId, IsAdmin);
        if (error != null)
            return BadRequest(new { error });

        // hayvan, hizmet, hekim adlarıyla birlikte tekrar çekiyorum
        var created = await _appointmentService.GetAsync(appointment.Id, CurrentUserId, IsAdmin);

        // CreatedAtAction: 201 döner ve Location başlığına /api/appointments/{id} yazar
        return CreatedAtAction(nameof(Get), new { id = appointment.Id }, ToDto(created!));
    }

    private static AppointmentDto ToDto(Appointment a)
    {
        return new AppointmentDto
        {
            Id = a.Id,
            PetName = a.Pet?.Name ?? "",
            ServiceName = a.Service?.Name ?? "",
            VeterinarianName = $"Dr. {a.Veterinarian?.User?.FirstName} {a.Veterinarian?.User?.LastName}",
            StartTime = a.StartTime,
            EndTime = a.StartTime.AddMinutes(a.DurationMinutes),
            DurationMinutes = a.DurationMinutes,
            Price = a.Price,
            Status = a.Status switch
            {
                AppointmentStatus.Bekliyor => "Bekliyor",
                AppointmentStatus.Onaylandi => "Onaylandı",
                AppointmentStatus.Reddedildi => "Reddedildi",
                AppointmentStatus.Tamamlandi => "Tamamlandı",
                _ => "İptal"
            }
        };
    }
}
