namespace VetClinic.DTOs;

public class AvailableVetDto
{
    public int VeterinarianId { get; set; }
    public string Name { get; set; } = "";
    public List<string> Times { get; set; } = new();
}
