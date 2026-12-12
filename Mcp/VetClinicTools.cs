using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using ModelContextProtocol.Server;
using VetClinic.Models.Entities;
using VetClinic.Services;

namespace VetClinic.Mcp;

[McpServerToolType]
public class VetClinicTools
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly IVaccinationService _vaccinationService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public VetClinicTools(IAppointmentService appointmentService, IPetService petService,
        IVaccinationService vaccinationService, IHttpContextAccessor httpContextAccessor)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _vaccinationService = vaccinationService;
        _httpContextAccessor = httpContextAccessor;
    }

    private string UserId => _httpContextAccessor.HttpContext!.User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [McpServerTool(Name = "hizmetler", ReadOnly = true)]
    [Description("Klinikte verilen hizmetleri (muayene, aşı, bakım vb.) id, süre ve ücretleriyle listeler. Diğer araçlarda kullanılacak hizmetId buradan bulunur.")]
    public async Task<string> Hizmetler()
    {
        var services = await _appointmentService.GetServicesAsync();
        if (services.Count == 0)
            return "Klinikte kayıtlı hizmet yok.";

        var sb = new StringBuilder();
        sb.AppendLine("Hizmetler:");
        foreach (var s in services)
            sb.AppendLine($"- id: {s.Id} | {s.Name} | {s.DurationMinutes} dk | {s.Price:C}");

        return sb.ToString();
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Seçilen hizmet ve tarih için o gün müsait olan veteriner hekimleri ve boş randevu saatlerini listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmetin id'si (hizmetler aracıyla bulunabilir)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd formatında (ör. 2026-12-15)")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return "Tarih formatı hatalı. yyyy-MM-dd şeklinde gönder (ör. 2026-12-15).";

        var services = await _appointmentService.GetServicesAsync();
        var service = services.FirstOrDefault(s => s.Id == hizmetId);
        if (service == null)
            return $"{hizmetId} id'li bir hizmet bulunamadı.";

        if (date < DateOnly.FromDateTime(DateTime.Today))
            return "Geçmiş bir tarih için randevu saati listelenemez.";

        var vets = await _appointmentService.GetAvailableVetsAsync(hizmetId, date);
        if (vets.Count == 0)
            return $"{date:dd.MM.yyyy} tarihinde \"{service.Name}\" için müsait hekim veya boş saat yok. Başka bir gün dene.";

        var sb = new StringBuilder();
        sb.AppendLine($"{date:dd.MM.yyyy} - {service.Name} ({service.DurationMinutes} dk) için uygun hekimler:");
        foreach (var vet in vets)
            sb.AppendLine($"- hekimId: {vet.VeterinarianId} | {vet.Name} | saatler: {string.Join(", ", vet.Times.Select(t => t.ToString("HH:mm")))}");

        return sb.ToString();
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Kullanıcının verilen isimdeki evcil hayvanının gecikmiş, yaklaşan ve yapılmış (geçmiş) aşılarını listeler.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı (ör. Zeytin)")] string hayvanAdi)
    {
        var (pet, error) = await FindPetAsync(hayvanAdi);
        if (pet == null)
            return error!;

        var records = await _vaccinationService.GetForPetAsync(pet.Id, UserId, false) ?? new();
        if (records.Count == 0)
            return $"{pet.Name} için kayıtlı aşı yok.";

        var upcoming = records.Where(r => r.IsUpcoming).OrderBy(r => r.NextDueDate).ToList();
        var overdue = records.Where(r => r.IsOverdue).OrderBy(r => r.NextDueDate).ToList();
        var today = DateOnly.FromDateTime(DateTime.Today);

        var sb = new StringBuilder();
        sb.AppendLine($"{pet.Name} ({pet.Species}) aşı takvimi");

        // web arayüzündeki "gecikmiş" rozetiyle aynı bilgi, en önemlisi olduğu için en üstte
        if (overdue.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Gecikmiş aşılar:");
            foreach (var r in overdue)
                sb.AppendLine($"- {r.VaccineName}: {r.NextDueDate:dd.MM.yyyy} ({today.DayNumber - r.NextDueDate!.Value.DayNumber} gün gecikti)");
        }

        sb.AppendLine();
        sb.AppendLine("Yaklaşan aşılar:");
        if (upcoming.Count == 0)
            sb.AppendLine("- Yaklaşan aşı yok.");
        foreach (var r in upcoming)
            sb.AppendLine($"- {r.VaccineName}: {r.NextDueDate:dd.MM.yyyy} ({r.DaysUntilDue} gün kaldı)");

        sb.AppendLine();
        sb.AppendLine("Yapılan aşılar:");
        foreach (var r in records)
        {
            var next = r.NextDueDate.HasValue ? $", sonraki doz: {r.NextDueDate:dd.MM.yyyy}" : "";
            sb.AppendLine($"- {r.VaccineName}: {r.AdministeredDate:dd.MM.yyyy}{next}");
        }

        return sb.ToString();
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("Kullanıcının evcil hayvanı için \"Bekliyor\" durumunda yeni randevu oluşturur. Hekim müsait değilse veya saat çakışıyorsa randevu oluşmaz ve nedeni döner. Veritabanına kayıt yapar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı (ör. Zeytin)")] string hayvanAdi,
        [Description("Hizmetin id'si (hizmetler aracıyla bulunabilir)")] int hizmetId,
        [Description("Hekimin id'si (uygun_saatler aracıyla bulunabilir)")] int hekimId,
        [Description("Randevu tarihi ve saati, yyyy-MM-dd HH:mm formatında (ör. 2026-12-15 10:30)")] string tarihSaat)
    {
        string[] formats = { "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss" };
        if (!DateTime.TryParseExact(tarihSaat, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
            return "Tarih/saat formatı hatalı. yyyy-MM-dd HH:mm şeklinde gönder (ör. 2026-12-15 10:30).";

        var (pet, error) = await FindPetAsync(hayvanAdi);
        if (pet == null)
            return error!;

        var appointment = new Appointment
        {
            PetId = pet.Id,
            ServiceId = hizmetId,
            VeterinarianId = hekimId,
            StartTime = start
        };

        var result = await _appointmentService.CreateAsync(appointment, UserId, false);
        if (result != null)
            return "Randevu oluşturulamadı: " + result;

        return $"Randevu oluşturuldu (no: {appointment.Id}). {pet.Name} için {start:dd.MM.yyyy HH:mm}, " +
               $"süre {appointment.DurationMinutes} dk, ücret {appointment.Price:C}. Durum: Bekliyor, hekim onayladığında kesinleşecek.";
    }

    [McpServerTool(Name = "randevularim", ReadOnly = true)]
    [Description("Kullanıcının bekleyen ve onaylanmış yaklaşan randevularını listeler.")]
    public async Task<string> Randevularim()
    {
        var appointments = (await _appointmentService.GetAppointmentsAsync(UserId, false))
            .Where(a => a.StartTime >= DateTime.Now &&
                        (a.Status == AppointmentStatus.Bekliyor || a.Status == AppointmentStatus.Onaylandi))
            .OrderBy(a => a.StartTime)
            .ToList();

        if (appointments.Count == 0)
            return "Yaklaşan randevun yok.";

        var sb = new StringBuilder();
        sb.AppendLine("Yaklaşan randevuların:");
        foreach (var a in appointments)
        {
            var status = a.Status == AppointmentStatus.Onaylandi ? "Onaylandı" : "Bekliyor";
            sb.AppendLine($"- no: {a.Id} | {a.StartTime:dd.MM.yyyy HH:mm} | {a.Pet!.Name} | {a.Service!.Name} | " +
                          $"Dr. {a.Veterinarian!.User!.FirstName} {a.Veterinarian.User.LastName} | {a.Price:C} | {status}");
        }

        return sb.ToString();
    }

    private async Task<(Pet? pet, string? error)> FindPetAsync(string hayvanAdi)
    {
        var pets = await _petService.GetPetsAsync(UserId, false);
        if (pets.Count == 0)
            return (null, "Kayıtlı evcil hayvanın yok. Önce siteden hayvan eklemelisin.");

        var pet = pets.FirstOrDefault(p => string.Equals(p.Name.Trim(), hayvanAdi?.Trim(), StringComparison.CurrentCultureIgnoreCase));
        if (pet == null)
            return (null, $"\"{hayvanAdi}\" adında bir hayvanın bulunamadı. Hayvanların: {string.Join(", ", pets.Select(p => p.Name))}");

        return (pet, null);
    }
}
