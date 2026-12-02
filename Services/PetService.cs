using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models.Entities;

namespace VetClinic.Services;

public class PetService : IPetService
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _env;

    private static readonly string[] PhotoExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxPhotoSize = 2 * 1024 * 1024;

    public PetService(ApplicationDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    public async Task<List<Pet>> GetPetsAsync(string userId, bool isAdmin)
    {
        return await _context.Pets
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations)
            .Where(p => isAdmin || p.OwnerId == userId)
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<Pet?> GetPetAsync(int id, string userId, bool isAdmin)
    {
        return await _context.Pets
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations)
            .Include(p => p.Appointments)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Id == id && (isAdmin || p.OwnerId == userId));
    }

    public async Task<string?> AddAsync(Pet pet, IFormFile? photo)
    {
        var error = await CheckAsync(pet);
        if (error != null)
            return error;

        if (photo != null)
        {
            error = CheckPhoto(photo);
            if (error != null)
                return error;

            pet.PhotoPath = await SavePhotoAsync(photo);
        }

        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> UpdateAsync(Pet pet, IFormFile? photo, bool removePhoto)
    {
        var error = await CheckAsync(pet);
        if (error != null)
            return error;

        if (photo != null)
        {
            error = CheckPhoto(photo);
            if (error != null)
                return error;

            DeletePhoto(pet.PhotoPath);
            pet.PhotoPath = await SavePhotoAsync(photo);
        }
        else if (removePhoto)
        {
            DeletePhoto(pet.PhotoPath);
            pet.PhotoPath = null;
        }

        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> DeleteAsync(Pet pet)
    {
        if (await _context.Appointments.AnyAsync(a => a.PetId == pet.Id))
            return $"{pet.Name} adlı hayvana ait randevular olduğu için silinemez.";

        DeletePhoto(pet.PhotoPath);
        _context.Pets.Remove(pet);
        await _context.SaveChangesAsync();
        return null;
    }

    private async Task<string?> CheckAsync(Pet pet)
    {
        if (pet.BirthDate > DateOnly.FromDateTime(DateTime.Today))
            return "Doğum tarihi bugünden sonra olamaz.";

        var sameName = await _context.Pets.AnyAsync(p =>
            p.OwnerId == pet.OwnerId &&
            p.Name == pet.Name &&
            p.Id != pet.Id);

        if (sameName)
            return $"\"{pet.Name}\" adında bir hayvan zaten kayıtlı. Farklı bir ad gir.";

        return null;
    }

    private static string? CheckPhoto(IFormFile photo)
    {
        var extension = Path.GetExtension(photo.FileName).ToLower();

        if (!PhotoExtensions.Contains(extension) || !photo.ContentType.StartsWith("image/"))
            return "Fotoğraf sadece jpg, png veya webp olabilir.";

        if (photo.Length > MaxPhotoSize)
            return "Fotoğraf en fazla 2 MB olabilir.";

        return null;
    }

    private async Task<string> SavePhotoAsync(IFormFile photo)
    {
        var folder = Path.Combine(_env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(folder);

        var fileName = Guid.NewGuid() + Path.GetExtension(photo.FileName).ToLower();

        using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
        {
            await photo.CopyToAsync(stream);
        }

        return "/uploads/pets/" + fileName;
    }

    private void DeletePhoto(string? photoPath)
    {
        if (string.IsNullOrEmpty(photoPath))
            return;

        var file = Path.Combine(_env.WebRootPath, "uploads", "pets", Path.GetFileName(photoPath));
        if (File.Exists(file))
            File.Delete(file);
    }
}
