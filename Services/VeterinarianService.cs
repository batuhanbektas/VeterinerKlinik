using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.DTOs;
using VetClinic.Models.Entities;

namespace VetClinic.Services;

public class VeterinarianService : IVeterinarianService
{
    private readonly ApplicationDbContext _context;

    public VeterinarianService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<VeterinarianDto>> GetVeterinariansAsync(int? specialtyId)
    {
        IQueryable<Veterinarian> query = _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.Specialties);

        if (specialtyId != null)
            query = query.Where(v => v.Specialties.Any(s => s.Id == specialtyId));

        var vets = await query.OrderBy(v => v.User!.FirstName).ToListAsync();

        return vets.Select(v => new VeterinarianDto
        {
            Id = v.Id,
            Name = $"Dr. {v.User!.FirstName} {v.User.LastName}",
            Specialties = v.Specialties.Select(s => s.Name).OrderBy(n => n).ToList()
        }).ToList();
    }
}
