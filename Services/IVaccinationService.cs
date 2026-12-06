using VetClinic.DTOs;
using VetClinic.Models.Entities;

namespace VetClinic.Services;

public interface IVaccinationService
{
    Task<VaccinationRecord?> GetAsync(int id, string userId, bool isAdmin);
    Task<List<VaccinationDto>?> GetForPetAsync(int petId, string userId, bool isAdmin);
    Task<string?> AddAsync(VaccinationRecord record);
    Task<string?> UpdateAsync(VaccinationRecord record);
    Task DeleteAsync(VaccinationRecord record);
}
