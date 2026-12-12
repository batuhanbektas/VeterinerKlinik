namespace VetClinic.DTOs;

// api'den dönen randevu bilgisi (entity'yi direkt döndürmüyorum)
public class AppointmentDto
{
    public int Id { get; set; }
    public string PetName { get; set; } = "";
    public string ServiceName { get; set; } = "";
    public string VeterinarianName { get; set; } = "";
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public string Status { get; set; } = "";
}
