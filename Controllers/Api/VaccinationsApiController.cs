using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinic.DTOs;
using VetClinic.Models;
using VetClinic.Models.Entities;
using VetClinic.Services;

namespace VetClinic.Controllers.Api;

[ApiController]
[Route("api/pets/{petId:int}/vaccinations")]
[Authorize(Roles = Roles.Admin + "," + Roles.Uye)]
public class VaccinationsApiController : ControllerBase
{
    private readonly IVaccinationService _vaccinationService;
    private readonly UserManager<ApplicationUser> _userManager;

    public VaccinationsApiController(IVaccinationService vaccinationService, UserManager<ApplicationUser> userManager)
    {
        _vaccinationService = vaccinationService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<ActionResult<List<VaccinationDto>>> GetForPet(int petId)
    {
        var userId = _userManager.GetUserId(User)!;
        var isAdmin = User.IsInRole(Roles.Admin);

        var records = await _vaccinationService.GetForPetAsync(petId, userId, isAdmin);
        if (records == null)
            return NotFound("Evcil hayvan bulunamadı.");

        return Ok(records);
    }
}
