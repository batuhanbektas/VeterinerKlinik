namespace VetClinic.DTOs;

public class VeterinarianDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<string> Specialties { get; set; } = new();
}
