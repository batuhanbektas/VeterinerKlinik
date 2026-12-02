using VetClinic.Models.Entities;

namespace VetClinic.Services;

public interface IPetService
{
    Task<List<Pet>> GetPetsAsync(string userId, bool isAdmin);
    Task<Pet?> GetPetAsync(int id, string userId, bool isAdmin);
    Task<string?> AddAsync(Pet pet, IFormFile? photo);
    Task<string?> UpdateAsync(Pet pet, IFormFile? photo, bool removePhoto);
    Task<string?> DeleteAsync(Pet pet);
}
