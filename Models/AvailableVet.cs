namespace VetClinic.Models;

public class AvailableVet
{
    public int VeterinarianId { get; set; }
    public string Name { get; set; } = "";
    public List<TimeOnly> Times { get; set; } = new();
}
