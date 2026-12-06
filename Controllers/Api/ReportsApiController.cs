using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.DTOs;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Controllers.Api;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = Roles.Admin)]
public class ReportsApiController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsApiController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("services")]
    public async Task<ActionResult<List<ServiceReportDto>>> GetServiceReport([FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
    {
        var start = from ?? new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);
        var end = to ?? DateOnly.FromDateTime(DateTime.Today);

        if (start > end)
            return BadRequest("Başlangıç tarihi bitiş tarihinden sonra olamaz.");

        var rows = await _reportService.GetServiceReportAsync(start, end);
        return Ok(rows);
    }
}
