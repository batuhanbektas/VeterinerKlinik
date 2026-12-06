namespace VetClinic.DTOs;

public class VaccinationDto
{
    public int Id { get; set; }
    public string VaccineName { get; set; } = "";
    public DateOnly AdministeredDate { get; set; }
    public DateOnly? NextDueDate { get; set; }
    public bool IsUpcoming { get; set; }
    public int? DaysUntilDue { get; set; }
}
