using System.ComponentModel.DataAnnotations;

namespace VetClinic.DTOs;

// POST /api/appointments isteğinin gövdesi
public class AppointmentCreateDto
{
    [Required(ErrorMessage = "Evcil hayvan zorunludur.")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "Hizmet zorunludur.")]
    public int? ServiceId { get; set; }

    [Required(ErrorMessage = "Hekim zorunludur.")]
    public int? VeterinarianId { get; set; }

    // örnek: "2026-12-15T10:30:00"
    [Required(ErrorMessage = "Tarih ve saat zorunludur.")]
    public DateTime? StartTime { get; set; }
}
