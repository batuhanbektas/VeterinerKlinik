using VetClinic.Models.Entities;

namespace VetClinic.Services;

public interface IAvailabilityService
{
    Task<Veterinarian?> GetVeterinarianAsync(int? vetId, string userId, bool isAdmin);
    Task<List<VetAvailability>> GetByVeterinarianAsync(int vetId);
    Task<VetAvailability?> GetAsync(int id, string userId, bool isAdmin);
    Task<Clinic?> GetClinicAsync();
    Task<string?> AddAsync(VetAvailability availability);
    Task<string?> UpdateAsync(VetAvailability availability);
    Task DeleteAsync(VetAvailability availability);
}
