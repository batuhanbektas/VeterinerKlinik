using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Models.Entities;

namespace VetClinic.Services;

public class AvailabilityService : IAvailabilityService
{
    private readonly ApplicationDbContext _context;

    public AvailabilityService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Veterinarian?> GetVeterinarianAsync(int? vetId, string userId, bool isAdmin)
    {
        var query = _context.Veterinarians.Include(v => v.User);

        if (isAdmin)
            return await query.FirstOrDefaultAsync(v => v.Id == vetId);

        return await query.FirstOrDefaultAsync(v => v.UserId == userId);
    }

    public async Task<List<VetAvailability>> GetByVeterinarianAsync(int vetId)
    {
        var list = await _context.VetAvailabilities
            .Where(a => a.VeterinarianId == vetId)
            .ToListAsync();

        return list
            .OrderBy(a => Array.IndexOf(WeekDays.All, a.DayOfWeek))
            .ThenBy(a => a.StartTime)
            .ToList();
    }

    public async Task<VetAvailability?> GetAsync(int id, string userId, bool isAdmin)
    {
        return await _context.VetAvailabilities
            .Include(a => a.Veterinarian).ThenInclude(v => v!.User)
            .Where(a => a.Id == id && (isAdmin || a.Veterinarian!.UserId == userId))
            .FirstOrDefaultAsync();
    }

    public async Task<Clinic?> GetClinicAsync()
    {
        return await _context.Clinics.OrderBy(c => c.Id).FirstOrDefaultAsync();
    }

    public async Task<string?> AddAsync(VetAvailability availability)
    {
        var error = await CheckAsync(availability);
        if (error != null)
            return error;

        _context.VetAvailabilities.Add(availability);
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> UpdateAsync(VetAvailability availability)
    {
        var error = await CheckAsync(availability);
        if (error != null)
            return error;

        await _context.SaveChangesAsync();
        return null;
    }

    public async Task DeleteAsync(VetAvailability availability)
    {
        _context.VetAvailabilities.Remove(availability);
        await _context.SaveChangesAsync();
    }

    private async Task<string?> CheckAsync(VetAvailability availability)
    {
        if (availability.EndTime <= availability.StartTime)
            return "Bitiş saati başlangıçtan sonra olmalı.";

        var clinic = await GetClinicAsync();
        if (clinic != null && (availability.StartTime < clinic.OpeningTime || availability.EndTime > clinic.ClosingTime))
            return $"Çalışma saatleri klinik saatleri ({clinic.OpeningTime:HH:mm} - {clinic.ClosingTime:HH:mm}) içinde olmalı.";

        var overlap = await _context.VetAvailabilities.AnyAsync(a =>
            a.VeterinarianId == availability.VeterinarianId &&
            a.DayOfWeek == availability.DayOfWeek &&
            a.Id != availability.Id &&
            a.StartTime < availability.EndTime &&
            availability.StartTime < a.EndTime);

        if (overlap)
            return $"{WeekDays.Name(availability.DayOfWeek)} günü bu saatlerle çakışan başka bir çalışma aralığı var.";

        return null;
    }
}
