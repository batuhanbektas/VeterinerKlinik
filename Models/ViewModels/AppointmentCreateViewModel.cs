using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models.ViewModels;

public class AppointmentCreateViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçmelisin.")]
    [Display(Name = "Evcil Hayvan")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçmelisin.")]
    [Display(Name = "Hizmet")]
    public int? ServiceId { get; set; }

    [Required(ErrorMessage = "Tarih seçmelisin.")]
    [Display(Name = "Tarih")]
    public DateOnly? Date { get; set; }

    public int? VeterinarianId { get; set; }

    public TimeOnly? Time { get; set; }

    public List<AvailableVet> AvailableVets { get; set; } = new();

    public bool Searched { get; set; }
}
