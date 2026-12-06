using VetClinic.DTOs;

namespace VetClinic.Services;

public interface IVeterinarianService
{
    Task<List<VeterinarianDto>> GetVeterinariansAsync(int? specialtyId);
}
