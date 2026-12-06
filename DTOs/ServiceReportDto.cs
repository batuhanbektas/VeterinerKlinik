namespace VetClinic.DTOs;

public class ServiceReportDto
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = "";
    public int AppointmentCount { get; set; }
    public decimal Revenue { get; set; }
}
