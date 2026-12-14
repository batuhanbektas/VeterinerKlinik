using VetClinic.Models;
using VetClinic.Models.Entities;

namespace VetClinic.Services;

public interface IAppointmentService
{
    Task<List<Appointment>> GetAppointmentsAsync(string userId, bool isAdmin);
    Task<Appointment?> GetAsync(int id, string userId, bool isAdmin);
    Task<List<Service>> GetServicesAsync();
    Task<List<AvailableVet>> GetAvailableVetsAsync(int serviceId, DateOnly date);
    Task<string?> CreateAsync(Appointment appointment, string userId, bool isAdmin);
    Task<List<Veterinarian>> GetVeterinariansAsync();
    Task<string?> UpdateAsync(Appointment appointment, int petId, int serviceId, int veterinarianId, DateTime startTime);
    Task<string?> CancelAsync(Appointment appointment);
    Task DeleteAsync(Appointment appointment);

    Task<List<Appointment>> GetVetAppointmentsAsync(string userId);
    Task<Appointment?> GetForVetAsync(int id, string userId, bool isAdmin);
    Task<string?> ApproveAsync(Appointment appointment);
    Task<string?> RejectAsync(Appointment appointment);
    Task<string?> SaveNoteAsync(Appointment appointment, string note);
}
