using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.DTOs;
using VetClinic.Services;

namespace VetClinic.Controllers.Api;

[ApiController]
[Route("api/veterinarians")]
[Authorize]
public class VeterinariansApiController : ControllerBase
{
    private readonly IVeterinarianService _veterinarianService;
    private readonly IAppointmentService _appointmentService;

    public VeterinariansApiController(IVeterinarianService veterinarianService, IAppointmentService appointmentService)
    {
        _veterinarianService = veterinarianService;
        _appointmentService = appointmentService;
    }

    [HttpGet]
    public async Task<ActionResult<List<VeterinarianDto>>> GetAll([FromQuery] int? specialtyId)
    {
        var vets = await _veterinarianService.GetVeterinariansAsync(specialtyId);
        return Ok(vets);
    }

    [HttpGet("available")]
    public async Task<ActionResult<List<AvailableVetDto>>> GetAvailable([FromQuery] int serviceId, [FromQuery] DateOnly date)
    {
        if (serviceId <= 0)
            return BadRequest("Geçerli bir hizmet seçilmeli.");

        if (date < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest("Geçmiş bir tarih için müsaitlik sorgulanamaz.");

        var vets = await _appointmentService.GetAvailableVetsAsync(serviceId, date);

        var result = vets.Select(v => new AvailableVetDto
        {
            VeterinarianId = v.VeterinarianId,
            Name = v.Name,
            Times = v.Times.Select(t => t.ToString("HH:mm")).ToList()
        }).ToList();

        return Ok(result);
    }
}
