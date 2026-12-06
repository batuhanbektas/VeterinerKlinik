using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.DTOs;
using VetClinic.Models.Entities;

namespace VetClinic.Services;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _context;

    public ReportService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<ServiceReportDto>> GetServiceReportAsync(DateOnly from, DateOnly to)
    {
        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue);

        return await _context.Appointments
            .Where(a => a.StartTime >= start && a.StartTime < end &&
                        a.Status != AppointmentStatus.Iptal &&
                        a.Status != AppointmentStatus.Reddedildi)
            .GroupBy(a => new { a.ServiceId, ServiceName = a.Service!.Name })
            .Select(g => new ServiceReportDto
            {
                ServiceId = g.Key.ServiceId,
                ServiceName = g.Key.ServiceName,
                AppointmentCount = g.Count(),
                Revenue = g.Sum(a => a.Status == AppointmentStatus.Tamamlandi ? a.Price : 0m)
            })
            .OrderByDescending(r => r.Revenue)
            .ToListAsync();
    }
}
