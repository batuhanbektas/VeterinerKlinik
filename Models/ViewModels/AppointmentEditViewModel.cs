using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models.ViewModels;

public class AppointmentEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçmelisin.")]
    [Display(Name = "Evcil Hayvan")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçmelisin.")]
    [Display(Name = "Hizmet")]
    public int? ServiceId { get; set; }

    [Required(ErrorMessage = "Hekim seçmelisin.")]
    [Display(Name = "Hekim")]
    public int? VeterinarianId { get; set; }

    [Required(ErrorMessage = "Tarih seçmelisin.")]
    [Display(Name = "Tarih")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Saat seçmelisin.")]
    [Display(Name = "Saat")]
    public TimeOnly? Time { get; set; }
}
