using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Models.Entities;

namespace VetClinic.Services;

public class AppointmentService : IAppointmentService
{
    private readonly ApplicationDbContext _context;

    private const int SlotStepMinutes = 15;

    public AppointmentService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Appointment>> GetAppointmentsAsync(string userId, bool isAdmin)
    {
        return await _context.Appointments
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian).ThenInclude(v => v!.User)
            .Where(a => isAdmin || a.Pet!.OwnerId == userId)
            .OrderByDescending(a => a.StartTime)
            .ToListAsync();
    }

    public async Task<Appointment?> GetAsync(int id, string userId, bool isAdmin)
    {
        return await _context.Appointments
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian).ThenInclude(v => v!.User)
            .Include(a => a.ExaminationNote)
            .FirstOrDefaultAsync(a => a.Id == id && (isAdmin || a.Pet!.OwnerId == userId));
    }

    public async Task<List<Service>> GetServicesAsync()
    {
        return await _context.Services.OrderBy(s => s.Name).ToListAsync();
    }

    public async Task<List<AvailableVet>> GetAvailableVetsAsync(int serviceId, DateOnly date)
    {
        var result = new List<AvailableVet>();

        var service = await _context.Services.FindAsync(serviceId);
        if (service == null || date < DateOnly.FromDateTime(DateTime.Today))
            return result;

        var clinic = await GetClinicAsync();

        var vets = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.Availabilities)
            .Where(v => v.Services.Any(s => s.Id == serviceId))
            .ToListAsync();

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var now = DateTime.Now;

        foreach (var vet in vets.OrderBy(v => v.User!.FirstName))
        {
            var item = new AvailableVet
            {
                VeterinarianId = vet.Id,
                Name = $"Dr. {vet.User!.FirstName} {vet.User.LastName}"
            };

            var appointments = await GetActiveAppointmentsAsync(vet.Id, dayStart);
            var dayAvailabilities = vet.Availabilities
                .Where(a => a.DayOfWeek == date.DayOfWeek)
                .OrderBy(a => a.StartTime);

            foreach (var availability in dayAvailabilities)
            {
                var start = availability.StartTime;
                var end = availability.EndTime;

                if (clinic != null)
                {
                    if (start < clinic.OpeningTime)
                        start = clinic.OpeningTime;
                    if (end > clinic.ClosingTime)
                        end = clinic.ClosingTime;
                }

                var slot = date.ToDateTime(start);
                var last = date.ToDateTime(end);

                while (slot.AddMinutes(service.DurationMinutes) <= last)
                {
                    var slotEnd = slot.AddMinutes(service.DurationMinutes);

                    bool busy = appointments.Any(a => a.StartTime < slotEnd && slot < a.StartTime.AddMinutes(a.DurationMinutes));

                    if (!busy && slot > now)
                        item.Times.Add(TimeOnly.FromDateTime(slot));

                    slot = slot.AddMinutes(SlotStepMinutes);
                }
            }

            if (item.Times.Count > 0)
                result.Add(item);
        }

        return result;
    }

    public async Task<string?> CreateAsync(Appointment appointment, string userId, bool isAdmin)
    {
        var pet = await _context.Pets
            .FirstOrDefaultAsync(p => p.Id == appointment.PetId && (isAdmin || p.OwnerId == userId));
        if (pet == null)
            return "Evcil hayvan bulunamadı.";

        var service = await _context.Services.FindAsync(appointment.ServiceId);
        if (service == null)
            return "Hizmet bulunamadı.";

        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.Services)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == appointment.VeterinarianId);
        if (vet == null)
            return "Hekim bulunamadı.";

        appointment.DurationMinutes = service.DurationMinutes;
        appointment.Price = service.Price;
        appointment.Status = AppointmentStatus.Bekliyor;

        var error = await CheckAsync(appointment, pet, service, vet);
        if (error != null)
            return error;

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<List<Veterinarian>> GetVeterinariansAsync()
    {
        return await _context.Veterinarians
            .Include(v => v.User)
            .OrderBy(v => v.User!.FirstName)
            .ToListAsync();
    }

    // randevu düzenleme. oluşturmadaki kontrollerin aynısı (CheckAsync) burada da çalışıyor,
    // CheckAsync randevunun kendi id'sini çakışmadan hariç tuttuğu için kendisiyle çakışmaz
    public async Task<string?> UpdateAsync(Appointment appointment, int petId, int serviceId, int veterinarianId, DateTime startTime)
    {
        if (appointment.Status != AppointmentStatus.Bekliyor && appointment.Status != AppointmentStatus.Onaylandi)
            return "Sadece bekleyen veya onaylanmış randevular düzenlenebilir.";

        if (appointment.StartTime <= DateTime.Now)
            return "Saati geçmiş bir randevu düzenlenemez.";

        // hayvan randevunun sahibine ait olmalı, admin de randevuyu başka birinin hayvanına taşıyamaz
        var pet = await _context.Pets
            .FirstOrDefaultAsync(p => p.Id == petId && p.OwnerId == appointment.Pet!.OwnerId);
        if (pet == null)
            return "Evcil hayvan bulunamadı.";

        var service = await _context.Services.FindAsync(serviceId);
        if (service == null)
            return "Hizmet bulunamadı.";

        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.Services)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId);
        if (vet == null)
            return "Hekim bulunamadı.";

        // hizmet aynı kaldıysa randevu alınırken kaydedilen süre ve ücret korunur,
        // hizmet değiştiyse yeni hizmetin güncel süre ve ücreti alınır
        int duration = appointment.DurationMinutes;
        decimal price = appointment.Price;
        if (service.Id != appointment.ServiceId)
        {
            duration = service.DurationMinutes;
            price = service.Price;
        }

        // kontrol geçmeden asıl kayda dokunmamak için geçici bir nesneyle kontrol ediyoruz
        var check = new Appointment { Id = appointment.Id, StartTime = startTime, DurationMinutes = duration };
        var error = await CheckAsync(check, pet, service, vet);
        if (error != null)
            return error;

        appointment.PetId = pet.Id;
        appointment.Pet = pet;
        appointment.ServiceId = service.Id;
        appointment.Service = service;
        appointment.VeterinarianId = vet.Id;
        appointment.Veterinarian = vet;
        appointment.StartTime = startTime;
        appointment.DurationMinutes = duration;
        appointment.Price = price;

        // değişen randevu tekrar hekim onayına düşer
        appointment.Status = AppointmentStatus.Bekliyor;

        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> CancelAsync(Appointment appointment)
    {
        if (appointment.Status != AppointmentStatus.Bekliyor && appointment.Status != AppointmentStatus.Onaylandi)
            return "Sadece bekleyen veya onaylanmış randevular iptal edilebilir.";

        if (appointment.StartTime <= DateTime.Now)
            return "Saati geçmiş bir randevu iptal edilemez.";

        appointment.Status = AppointmentStatus.Iptal;
        await _context.SaveChangesAsync();
        return null;
    }

    // sadece admin kullanıyor (controller'da yetki kontrolü var).
    // muayene notu randevuya bağlı olduğu için onunla birlikte siliniyor (cascade)
    public async Task DeleteAsync(Appointment appointment)
    {
        _context.Appointments.Remove(appointment);
        await _context.SaveChangesAsync();
    }

    public async Task<List<Appointment>> GetVetAppointmentsAsync(string userId)
    {
        return await _context.Appointments
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Service)
            .Include(a => a.ExaminationNote)
            .Where(a => a.Veterinarian!.UserId == userId)
            .OrderBy(a => a.StartTime)
            .ToListAsync();
    }

    public async Task<Appointment?> GetForVetAsync(int id, string userId, bool isAdmin)
    {
        return await _context.Appointments
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian).ThenInclude(v => v!.User)
            .Include(a => a.ExaminationNote)
            .FirstOrDefaultAsync(a => a.Id == id && (isAdmin || a.Veterinarian!.UserId == userId));
    }

    public async Task<string?> ApproveAsync(Appointment appointment)
    {
        if (appointment.Status != AppointmentStatus.Bekliyor)
            return "Sadece bekleyen randevular onaylanabilir.";

        if (appointment.StartTime <= DateTime.Now)
            return "Saati geçmiş bir randevu onaylanamaz, reddedebilirsin.";

        appointment.Status = AppointmentStatus.Onaylandi;
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> RejectAsync(Appointment appointment)
    {
        if (appointment.Status != AppointmentStatus.Bekliyor)
            return "Sadece bekleyen randevular reddedilebilir.";

        appointment.Status = AppointmentStatus.Reddedildi;
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> SaveNoteAsync(Appointment appointment, string note)
    {
        if (appointment.Status == AppointmentStatus.Onaylandi)
        {
            if (appointment.StartTime.Date > DateTime.Today)
                return "Randevu gününden önce muayene notu girilemez.";

            appointment.Status = AppointmentStatus.Tamamlandi;
        }
        else if (appointment.Status != AppointmentStatus.Tamamlandi)
        {
            return "Sadece onaylanmış veya tamamlanmış randevulara muayene notu girilebilir.";
        }

        if (appointment.ExaminationNote == null)
            appointment.ExaminationNote = new ExaminationNote { Note = note.Trim() };
        else
            appointment.ExaminationNote.Note = note.Trim();

        await _context.SaveChangesAsync();
        return null;
    }

    private async Task<string?> CheckAsync(Appointment appointment, Pet pet, Service service, Veterinarian vet)
    {
        var start = appointment.StartTime;
        var end = start.AddMinutes(appointment.DurationMinutes);
        var vetName = $"Dr. {vet.User!.FirstName} {vet.User.LastName}";
        var dayName = WeekDays.Name(start.DayOfWeek);

        if (start <= DateTime.Now)
            return "Geçmiş bir tarih veya saate randevu alınamaz.";

        if (end.Date != start.Date)
            return "Randevu aynı gün içinde bitmeli.";

        if (!vet.Services.Any(s => s.Id == service.Id))
            return $"{vetName} \"{service.Name}\" hizmetini vermiyor. Başka bir hekim seç.";

        var startTime = TimeOnly.FromDateTime(start);
        var endTime = TimeOnly.FromDateTime(end);

        var clinic = await GetClinicAsync();
        if (clinic != null && (startTime < clinic.OpeningTime || endTime > clinic.ClosingTime))
            return $"Klinik {clinic.OpeningTime:HH:mm} - {clinic.ClosingTime:HH:mm} saatleri arasında açık. " +
                   $"{service.Name} {service.DurationMinutes} dk sürdüğü için {startTime:HH:mm} saatine randevu alınamaz.";

        var dayAvailabilities = vet.Availabilities.Where(a => a.DayOfWeek == start.DayOfWeek).ToList();
        if (dayAvailabilities.Count == 0)
            return $"{vetName} {dayName} günleri çalışmıyor.";

        if (!dayAvailabilities.Any(a => startTime >= a.StartTime && endTime <= a.EndTime))
        {
            var hours = string.Join(", ", dayAvailabilities
                .OrderBy(a => a.StartTime)
                .Select(a => a.StartTime.ToString("HH:mm") + " - " + a.EndTime.ToString("HH:mm")));

            return $"{vetName} {dayName} günü sadece {hours} saatleri arasında çalışıyor. " +
                   $"{service.Name} {service.DurationMinutes} dk sürdüğü için {startTime:HH:mm} saati uygun değil.";
        }

        var dayStart = start.Date;

        var vetAppointments = await GetActiveAppointmentsAsync(vet.Id, dayStart);
        var vetConflict = vetAppointments.FirstOrDefault(a =>
            a.Id != appointment.Id &&
            a.StartTime < end &&
            start < a.StartTime.AddMinutes(a.DurationMinutes));

        if (vetConflict != null)
        {
            var conflictEnd = vetConflict.StartTime.AddMinutes(vetConflict.DurationMinutes);
            return $"{vetName} {vetConflict.StartTime:HH:mm} - {conflictEnd:HH:mm} saatleri arasında başka bir randevuda. " +
                   $"{service.Name} {service.DurationMinutes} dk sürdüğü için bu saat çakışıyor, başka bir saat seç.";
        }

        var petAppointments = await _context.Appointments
            .Where(a => a.PetId == pet.Id &&
                        a.Id != appointment.Id &&
                        (a.Status == AppointmentStatus.Bekliyor || a.Status == AppointmentStatus.Onaylandi) &&
                        a.StartTime >= dayStart &&
                        a.StartTime < dayStart.AddDays(1))
            .ToListAsync();

        if (petAppointments.Any(a => a.StartTime < end && start < a.StartTime.AddMinutes(a.DurationMinutes)))
            return $"{pet.Name} için bu saatlerde zaten başka bir randevu var.";

        return null;
    }

    private async Task<List<Appointment>> GetActiveAppointmentsAsync(int vetId, DateTime dayStart)
    {
        var dayEnd = dayStart.AddDays(1);

        return await _context.Appointments
            .Where(a => a.VeterinarianId == vetId &&
                        (a.Status == AppointmentStatus.Bekliyor || a.Status == AppointmentStatus.Onaylandi) &&
                        a.StartTime >= dayStart &&
                        a.StartTime < dayEnd)
            .ToListAsync();
    }

    private async Task<Clinic?> GetClinicAsync()
    {
        return await _context.Clinics.OrderBy(c => c.Id).FirstOrDefaultAsync();
    }
}
