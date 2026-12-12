using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Models;
using VetClinic.Models.Entities;

namespace VetClinic.Data;

// uygulama açılırken rolleri, admini ve örnek verileri ekler
// her açılışta çalışıyor ama zaten varsa tekrar eklemiyor
public static class DbSeeder
{
    // ödevde istenen admin hesabı (öğrenci no kısmını kendi numaramla değiştireceğim)
    private const string AdminEmail = "G231210379@sakarya.edu.tr";
    private const string AdminPassword = "sau";

    // örnek veteriner ve üyelerin ortak şifresi, test ederken kolaylık olsun
    private const string SamplePassword = "sau123";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        // bekleyen migration varsa uygula, elle database update yapmaya gerek kalmasın
        await context.Database.MigrateAsync();

        // 1) roller
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // 2) admin
        await CreateUserAsync(userManager, AdminEmail, AdminPassword, "Sistem", "Yöneticisi", Roles.Admin);

        // 3) örnek veriler, sadece veritabanı boşsa (hizmet yoksa boş sayıyorum)
        if (await context.Services.AnyAsync())
            return;

        await SeedSampleDataAsync(context, userManager);
    }

    // kullanıcı yoksa oluşturup rolünü verir, varsa var olanı döndürür
    private static async Task<ApplicationUser> CreateUserAsync(UserManager<ApplicationUser> userManager,
        string email, string password, string firstName, string lastName, string role)
    {
        var user = await userManager.FindByEmailAsync(email);

        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email, // giriş e-postayla yapılsın diye kullanıcı adı = e-posta
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new Exception($"{email} oluşturulamadı: " + string.Join(", ", result.Errors.Select(e => e.Description)));
        }

        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);

        return user;
    }

    private static async Task SeedSampleDataAsync(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        // önce kullanıcılar. usermanager kendi içinde SaveChanges çağırdığı için
        // diğer kayıtları bunlardan sonra ekliyorum, karışmasın
        var elifUser = await CreateUserAsync(userManager, "elif.aydin@example.com", SamplePassword, "Elif", "Aydın", Roles.Veteriner);
        var burakUser = await CreateUserAsync(userManager, "burak.sahin@example.com", SamplePassword, "Burak", "Şahin", Roles.Veteriner);
        var emre = await CreateUserAsync(userManager, "emre.celik@example.com", SamplePassword, "Emre", "Çelik", Roles.Uye);
        var selin = await CreateUserAsync(userManager, "selin.arslan@example.com", SamplePassword, "Selin", "Arslan", Roles.Uye);

        // klinik
        context.Clinics.Add(new Clinic
        {
            Name = "Mavi Pati Veteriner Kliniği",
            Address = "Serdivan, Sakarya",
            OpeningTime = new TimeOnly(9, 0),
            ClosingTime = new TimeOnly(18, 30)
        });

        // uzmanlıklar
        var kucukHayvan = new Specialty { Name = "Küçük Hayvan Hekimliği" };
        var egzotik = new Specialty { Name = "Egzotik Hayvanlar" };
        var ortopedi = new Specialty { Name = "Ortopedi" };
        var kardiyoloji = new Specialty { Name = "Kardiyoloji" };
        context.Specialties.AddRange(kucukHayvan, egzotik, ortopedi, kardiyoloji);

        // hizmetler
        var muayene = new Service { Name = "Check-up Muayenesi", DurationMinutes = 30, Price = 650 };
        var asi = new Service { Name = "Aşı Uygulaması", DurationMinutes = 20, Price = 400 };
        var kisirlastirma = new Service { Name = "Kısırlaştırma Operasyonu", DurationMinutes = 120, Price = 3800 };
        var disTemizligi = new Service { Name = "Diş Taşı Temizliği", DurationMinutes = 45, Price = 1750 };
        var bakim = new Service { Name = "Pati ve Tüy Bakımı", DurationMinutes = 60, Price = 750 };
        context.Services.AddRange(muayene, asi, kisirlastirma, disTemizligi, bakim);

        // veterinerler
        var elif = new Veterinarian
        {
            UserId = elifUser.Id,
            Specialties = new List<Specialty> { kucukHayvan, kardiyoloji },
            Services = new List<Service> { muayene, asi, bakim }
        };

        var burak = new Veterinarian
        {
            UserId = burakUser.Id,
            Specialties = new List<Specialty> { ortopedi, egzotik },
            Services = new List<Service> { muayene, kisirlastirma, disTemizligi }
        };

        // elif hafta içi her gün 09:30-17:30
        var haftaIci = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
        foreach (var gun in haftaIci)
        {
            elif.Availabilities.Add(new VetAvailability { DayOfWeek = gun, StartTime = new TimeOnly(9, 30), EndTime = new TimeOnly(17, 30) });
        }

        // burak salı ve perşembe 10-18, cumartesi 09-13
        foreach (var gun in new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday })
        {
            burak.Availabilities.Add(new VetAvailability { DayOfWeek = gun, StartTime = new TimeOnly(10, 0), EndTime = new TimeOnly(18, 0) });
        }
        burak.Availabilities.Add(new VetAvailability { DayOfWeek = DayOfWeek.Saturday, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(13, 0) });

        context.Veterinarians.AddRange(elif, burak);

        // evcil hayvanlar ve aşıları. tarihleri bugüne göre veriyorum ki
        // "geçmiş / yaklaşan aşı" ekranında her zaman ikisi de görünsün
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        var zeytin = new Pet
        {
            OwnerId = emre.Id, Name = "Zeytin", Species = "Kedi", Breed = "British Shorthair",
            BirthDate = new DateOnly(2021, 8, 3), WeightKg = 5.1m
        };
        // bu aşının sonraki dozu geçmiş, gecikmiş aşı örneği olsun
        zeytin.Vaccinations.Add(new VaccinationRecord { VaccineName = "Karma Aşı (FVRCP)", AdministeredDate = bugun.AddYears(-1).AddDays(-15), NextDueDate = bugun.AddDays(-15) });
        zeytin.Vaccinations.Add(new VaccinationRecord { VaccineName = "Kuduz", AdministeredDate = bugun.AddMonths(-4), NextDueDate = bugun.AddMonths(8) });

        var duman = new Pet
        {
            OwnerId = emre.Id, Name = "Duman", Species = "Köpek", Breed = "Sibirya Kurdu",
            BirthDate = new DateOnly(2019, 11, 22), WeightKg = 23.7m
        };
        duman.Vaccinations.Add(new VaccinationRecord { VaccineName = "Leptospiroz", AdministeredDate = bugun.AddMonths(-10), NextDueDate = bugun.AddDays(20) });
        duman.Vaccinations.Add(new VaccinationRecord { VaccineName = "Karma Aşı (DHPP)", AdministeredDate = bugun.AddMonths(-5), NextDueDate = bugun.AddMonths(7) });

        // başka bir üyenin hayvanı, IDOR testi için (emre bunu görememeli)
        var fistik = new Pet
        {
            OwnerId = selin.Id, Name = "Fıstık", Species = "Gelincik", Breed = "Albino",
            BirthDate = new DateOnly(2023, 6, 14), WeightKg = 1.2m
        };
        fistik.Vaccinations.Add(new VaccinationRecord { VaccineName = "Distemper", AdministeredDate = bugun.AddMonths(-7), NextDueDate = bugun.AddMonths(5) });

        context.Pets.AddRange(zeytin, duman, fistik);

        // örnek randevular. süre ve ücret hizmetten kopyalanıyor (randevu anındaki değer)
        context.Appointments.AddRange(
            // geçen haftaki tamamlanmış muayene + muayene notu
            new Appointment
            {
                Pet = duman, Service = muayene, Veterinarian = elif,
                StartTime = NextDay(DayOfWeek.Tuesday, 11).AddDays(-7),
                DurationMinutes = muayene.DurationMinutes, Price = muayene.Price,
                Status = AppointmentStatus.Tamamlandi,
                ExaminationNote = new ExaminationNote { Note = "Tüyleri ve kulakları temiz, kilosu ideal. Leptospiroz aşısının zamanı yaklaşıyor, hatırlatıldı." }
            },
            // onay bekleyen randevu
            new Appointment
            {
                Pet = zeytin, Service = disTemizligi, Veterinarian = burak,
                StartTime = NextDay(DayOfWeek.Thursday, 14),
                DurationMinutes = disTemizligi.DurationMinutes, Price = disTemizligi.Price,
                Status = AppointmentStatus.Bekliyor
            },
            // onaylanmış randevu
            new Appointment
            {
                Pet = fistik, Service = muayene, Veterinarian = burak,
                StartTime = NextDay(DayOfWeek.Saturday, 10),
                DurationMinutes = muayene.DurationMinutes, Price = muayene.Price,
                Status = AppointmentStatus.Onaylandi
            }
        );

        await context.SaveChangesAsync();
    }

    // bugünden sonraki ilk "day" gününü verilen saatle döndürür
    // örnek: NextDay(DayOfWeek.Monday, 10) -> önümüzdeki pazartesi 10:00
    private static DateTime NextDay(DayOfWeek day, int hour)
    {
        var date = DateTime.Today.AddDays(1);
        while (date.DayOfWeek != day)
            date = date.AddDays(1);

        return date.AddHours(hour);
    }
}
