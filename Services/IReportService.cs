using VetClinic.DTOs;

namespace VetClinic.Services;

public interface IReportService
{
    Task<List<ServiceReportDto>> GetServiceReportAsync(DateOnly from, DateOnly to);
}
