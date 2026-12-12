using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.DTOs;
using VetClinic.Models.Entities;

namespace VetClinic.Services;

public class VaccinationService : IVaccinationService
{
    private readonly ApplicationDbContext _context;

    public VaccinationService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<VaccinationRecord?> GetAsync(int id, string userId, bool isAdmin)
    {
        return await _context.VaccinationRecords
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id && (isAdmin || v.Pet!.OwnerId == userId));
    }

    public async Task<string?> AddAsync(VaccinationRecord record)
    {
        var error = Check(record);
        if (error != null)
            return error;

        _context.VaccinationRecords.Add(record);
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> UpdateAsync(VaccinationRecord record)
    {
        var error = Check(record);
        if (error != null)
            return error;

        await _context.SaveChangesAsync();
        return null;
    }

    public async Task DeleteAsync(VaccinationRecord record)
    {
        _context.VaccinationRecords.Remove(record);
        await _context.SaveChangesAsync();
    }

    public async Task<List<VaccinationDto>?> GetForPetAsync(int petId, string userId, bool isAdmin)
    {
        var ownsPet = await _context.Pets.AnyAsync(p => p.Id == petId && (isAdmin || p.OwnerId == userId));
        if (!ownsPet)
            return null;

        var today = DateOnly.FromDateTime(DateTime.Today);

        var records = await _context.VaccinationRecords
            .Where(v => v.PetId == petId)
            .OrderByDescending(v => v.AdministeredDate)
            .ToListAsync();

        return records.Select(v =>
        {
            var upcoming = v.NextDueDate.HasValue && v.NextDueDate.Value >= today;

            return new VaccinationDto
            {
                Id = v.Id,
                VaccineName = v.VaccineName,
                AdministeredDate = v.AdministeredDate,
                NextDueDate = v.NextDueDate,
                IsUpcoming = upcoming,
                IsOverdue = v.NextDueDate.HasValue && v.NextDueDate.Value < today,
                DaysUntilDue = upcoming ? v.NextDueDate!.Value.DayNumber - today.DayNumber : null
            };
        }).ToList();
    }

    private static string? Check(VaccinationRecord record)
    {
        if (record.AdministeredDate > DateOnly.FromDateTime(DateTime.Today))
            return "Yapıldığı tarih bugünden sonra olamaz. İleri tarihli dozu \"Sonraki Doz\" alanına yaz.";

        if (record.Pet?.BirthDate != null && record.AdministeredDate < record.Pet.BirthDate)
            return "Aşı tarihi hayvanın doğum tarihinden önce olamaz.";

        if (record.NextDueDate.HasValue && record.NextDueDate <= record.AdministeredDate)
            return "Sonraki doz tarihi yapıldığı tarihten sonra olmalı.";

        return null;
    }
}
