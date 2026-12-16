# VetClinic: Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci** | Batuhan Bektaş |
| **Öğrenci No** | G231210379 |
| **Ders / Grup** | Web Programlama – 2A |
| **GitHub** | https://github.com/batuhanbektas/VeterinerKlinik |

## Proje Hakkında

Sakarya Üniversitesi Web Programlama dersi proje ödevi. Veteriner kliniği için geliştirilen bir ASP.NET Core MVC uygulamasıdır:

- Hayvan sahipleri kayıt olur, evcil hayvanlarını ve aşı kayıtlarını yönetir, randevu alır.
- Randevular hekimin müsaitliğine, klinik çalışma saatlerine ve hizmet süresine göre çakışma kontrolünden geçer.
- Veterinerler randevularını onaylar/reddeder ve muayene notu girer.
- Admin klinik, hizmet, uzmanlık ve hekimleri yönetir, raporları görür.
- REST API ve MCP sunucusu aynı servis katmanını kullanır.

## Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- Entity Framework Core (Code First + Migration), SQL Server LocalDB
- ASP.NET Core Identity (rol bazlı yetkilendirme)
- ModelContextProtocol.AspNetCore (MCP sunucusu)
- Bootstrap 5, jQuery, jQuery Validation Unobtrusive

## Veritabanı Modeli (ER Diyagramı)

Veritabanı EF Core Code First ile oluşturuldu. Tablolar ve aralarındaki ilişkiler:

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahibi"
    ApplicationUser ||--o| Veterinarian : "hekim hesabı"
    Pet ||--o{ VaccinationRecord : "aşı kayıtları"
    Pet ||--o{ Appointment : "randevular"
    Service ||--o{ Appointment : "hizmet"
    Veterinarian ||--o{ Appointment : "hekim"
    Appointment ||--o| ExaminationNote : "muayene notu"
    Veterinarian ||--o{ VetAvailability : "müsaitlik"
    Veterinarian }o--o{ Specialty : "uzmanlıklar"
    Veterinarian }o--o{ Service : "verebildiği hizmetler"

    ApplicationUser {
        string Id PK
        string Email
        string FirstName
        string LastName
    }
    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal WeightKg
        string PhotoPath
    }
    VaccinationRecord {
        int Id PK
        int PetId FK
        string VaccineName
        date AdministeredDate
        date NextDueDate
    }
    Veterinarian {
        int Id PK
        string UserId FK
    }
    Specialty {
        int Id PK
        string Name
    }
    Service {
        int Id PK
        string Name
        int DurationMinutes
        decimal Price
    }
    VetAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
    }
    Appointment {
        int Id PK
        int PetId FK
        int ServiceId FK
        int VeterinarianId FK
        datetime StartTime
        int DurationMinutes
        decimal Price
        int Status
    }
    ExaminationNote {
        int Id PK
        int AppointmentId FK
        string Note
    }
    Clinic {
        int Id PK
        string Name
        string Address
        time OpeningTime
        time ClosingTime
    }
```

- **ApplicationUser – Pet (1-N):** Bir üyenin birden fazla evcil hayvanı olabilir. Aynı üyede aynı isimde iki hayvan olamaz (`OwnerId + Name` unique).
- **ApplicationUser – Veterinarian (1-1):** Her hekim bir kullanıcı hesabına bağlıdır, giriş bu hesapla yapılır.
- **Pet – VaccinationRecord (1-N):** Bir hayvanın birden fazla aşı kaydı olur.
- **Appointment:** Pet, Service ve Veterinarian'a bağlıdır. `DurationMinutes` ve `Price` randevu anındaki değerlerle kopyalanır, hizmetin fiyatı sonradan değişse de eski randevu etkilenmez. `Status`: Bekliyor / Onaylandı / Reddedildi / Tamamlandı / İptal.
- **Appointment – ExaminationNote (1-1):** Tamamlanan randevuya en fazla bir muayene notu girilir (`AppointmentId` unique).
- **Veterinarian – VetAvailability (1-N):** Hekimin haftanın günlerine göre çalışma aralıkları.
- **Veterinarian – Specialty** ve **Veterinarian – Service (N-N):** EF Core bunlar için `SpecialtyVeterinarian` ve `ServiceVeterinarian` ara tablolarını otomatik oluşturur.
- **Clinic:** Tek klinik olduğu için diğer tablolara bağlı değil, çalışma saatleri randevu kontrolünde kullanılır.
- Randevu ilişkilerinde silme `Restrict`: randevusu olan hayvan, hekim veya hizmet silinemez.

## Ekran Görüntüleri

Görüntüler seed verisiyle (`dotnet run` sonrası) alındı, `docs/screenshots/` klasöründe.

### Ziyaretçi
| Ana sayfa | Hizmetlerimiz |
|---|---|
| ![Ana sayfa](docs/screenshots/01-ana-sayfa.png) | ![Hizmetlerimiz](docs/screenshots/02-hizmetlerimiz.png) |

| Giriş | Kayıt (istemci tarafı validation) |
|---|---|
| ![Giriş](docs/screenshots/03-giris.png) | ![Kayıt validation](docs/screenshots/04-kayit-validation.png) |

### Admin
| Yönetim paneli | Veterinerler |
|---|---|
| ![Admin paneli](docs/screenshots/05-admin-panel.png) | ![Veterinerler](docs/screenshots/06-admin-veterinerler.png) |

| Tüm randevular | Hizmet raporu (REST API + fetch) |
|---|---|
| ![Randevular](docs/screenshots/07-admin-randevular.png) | ![Rapor](docs/screenshots/08-admin-rapor.png) |

### Üye (hayvan sahibi)
| Hayvanlarım | Hayvan detayı ve aşı takvimi |
|---|---|
| ![Hayvanlarım](docs/screenshots/09-uye-hayvanlarim.png) | ![Hayvan detayı](docs/screenshots/10-uye-hayvan-detay.png) |

| Randevu al (uygun saatler) | Randevularım |
|---|---|
| ![Randevu al](docs/screenshots/11-uye-randevu-al.png) | ![Randevularım](docs/screenshots/12-uye-randevularim.png) |

### Veteriner
| Randevular (onay / red) | Çalışma saatleri |
|---|---|
| ![Veteriner randevuları](docs/screenshots/15-veteriner-randevular.png) | ![Çalışma saatleri](docs/screenshots/16-veteriner-calisma-saatleri.png) |

### Yetkilendirme
| Üye admin sayfasına girmeye çalışınca | Üye başkasının hayvanını URL'den açmaya çalışınca (IDOR → 404) |
|---|---|
| ![Erişim engellendi](docs/screenshots/13-yetkisiz-erisim.png) | ![IDOR 404](docs/screenshots/14-idor-404.png) |

## Kurulum

Gereksinimler: .NET 10 SDK, SQL Server LocalDB (Visual Studio ile birlikte gelir).

```bash
# 1) Bağlantı dizesini User Secrets'a kaydet (appsettings.json'a yazılmaz)
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\mssqllocaldb;Database=VetClinicDb;Trusted_Connection=True;MultipleActiveResultSets=true"

# 2) Veritabanını migration'lardan oluştur
#    (uygulama açılırken bekleyen migration'lar otomatik uygulanıyor, bu adım opsiyonel)
dotnet tool install --global dotnet-ef --version "10.*"   # sadece ilk sefer
dotnet ef database update

# 3) Çalıştır
dotnet run
```

İlk çalıştırmada roller (Admin, Veteriner, Uye), admin hesabı ve örnek veriler (klinik, hizmetler, uzmanlıklar, 2 veteriner, 2 üye, evcil hayvanlar, aşılar, randevular) otomatik eklenir (`Data/DbSeeder.cs`).

## Hazır Kullanıcılar

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | `G231210379@sakarya.edu.tr` | `sau` |
| Veteriner | `elif.aydin@example.com` | `sau123` |
| Veteriner | `burak.sahin@example.com` | `sau123` |
| Üye | `emre.celik@example.com` (Zeytin, Duman) | `sau123` |
| Üye | `selin.arslan@example.com` (Fıstık) | `sau123` |

Kayıt sayfasından kayıt olan herkes otomatik olarak **Üye** rolü alır. Ana sayfa ve **Hizmetlerimiz** sayfası (`/Home/Services`) giriş yapmadan da görülebilir; hizmet yönetimi (`/Services`) ise sadece Admin'e açıktır.

Üyeler sadece kendi hayvanlarını ve aşı kayıtlarını görebilir. Örneğin Emre olarak giriş yapıp adres çubuğundaki id'yi Fıstık'ın id'siyle değiştirirsen 404 döner. Hayvan fotoğrafları `wwwroot/uploads/pets` klasörüne kaydedilir ve git'e eklenmez.

## Randevu Kuralları

Randevu alırken `Services/AppointmentService.cs` şunları kontrol eder, uymuyorsa nedenini gösterir:

- Geçmiş bir tarih/saate randevu alınamaz.
- Hekim seçilen hizmeti veriyor olmalı.
- Randevu klinik çalışma saatleri içinde ve hekimin o günkü çalışma aralığında olmalı (hizmet süresi dahil).
- `[başlangıç, başlangıç + süre)` aralığı hekimin Bekliyor/Onaylandı durumundaki başka bir randevusuyla çakışmamalı. Aynı hayvanın da o saatte başka randevusu olmamalı.
- Randevu "Bekliyor" olarak oluşur, süre ve ücret o anki hizmet bilgisinden kopyalanır.

Üye, bekleyen veya onaylanmış ve saati gelmemiş randevusunu iptal edebilir. Admin gerekirse randevuyu tamamen silebilir (muayene notu da silinir).

## Onay / Red ve Muayene Notu

- Veteriner, **Randevularım** sayfasında sadece kendi randevularını görür (onay bekleyen, bugünkü, yaklaşan, geçmiş).
- Bekleyen ve saati geçmemiş randevuyu ilgili veteriner veya Admin **onaylar / reddeder**.
- Onaylanmış randevuya randevu günü geldiğinde veteriner muayene notu girer; not kaydedilince randevu **Tamamlandı** olur. Not sonradan düzenlenebilir.
- Bir veteriner URL'deki id'yi değiştirerek başka hekimin randevusunu açamaz (404).
- Üye, randevusunun durumunu ve muayene notunu kendi randevu detayında görür.

## REST API

API uçları `Controllers/Api/` altında. Hepsi entity yerine DTO döndürür ve MVC ile aynı servisleri kullanır. Kimlik doğrulama tarayıcıdaki giriş çerezi ile yapılır: giriş yapılmamışsa `401`, rol yetmiyorsa `403` döner (login sayfasına yönlendirmez).

| Metot | Uç | Açıklama | Kodlar |
|---|---|---|---|
| GET | `/api/veterinarians?specialtyId=` | Tüm hekimler, uzmanlığa göre filtre opsiyonel | 200 |
| GET | `/api/veterinarians/available?serviceId=&date=` | O gün o hizmet için uygun hekimler ve boş saatler | 200, 400 |
| GET | `/api/pets/{id}/vaccinations` | Yapılan ve yaklaşan aşılar (sadece hayvanın sahibi veya Admin) | 200, 404 |
| GET | `/api/reports/services?from=&to=` | Hizmet türüne göre randevu sayısı ve ciro (Admin) | 200, 400, 403 |
| GET | `/api/appointments` | Kullanıcının randevuları (Admin hepsini görür) | 200 |
| GET | `/api/appointments/{id}` | Tek randevu, başkasınınsa 404 | 200, 404 |
| POST | `/api/appointments` | Yeni "Bekliyor" randevu. Başarılıysa `201 Created` + `Location` başlığı (`CreatedAtAction`), kurala uymuyorsa `400` ve nedeni | 201, 400 |

Randevu formu (hekim/saat listesi) ve admin rapor sayfası bu API'yi `fetch` ile kullanır.

### Örnek istek ve cevaplar

Aşağıdaki çıktılar uygulama çalışırken Emre (`emre.celik@example.com`) olarak giriş yapılıp tarayıcı konsolundan (F12) alındı. Zeytin'in id'si 1, Check-up Muayenesi'nin id'si 1.

**1) Uygun hekim ve saatler**

```http
GET /api/veterinarians/available?serviceId=1&date=2026-12-16
```

`200 OK`. 16 Aralık çarşamba olduğu için sadece Dr. Elif Aydın çıkıyor (Burak salı, perşembe ve cumartesi çalışıyor). Saatler 15 dakika aralıkla, hizmet süresi (30 dk) hekimin mesai bitişini geçmeyecek şekilde listeleniyor:

```json
[
  {
    "veterinarianId": 1,
    "name": "Dr. Elif Aydın",
    "times": ["09:30","09:45","10:00","10:15","10:30","10:45","11:00","11:15",
              "11:30","11:45","12:00","12:15","12:30","12:45","13:00","13:15",
              "13:30","13:45","14:00","14:15","14:30","14:45","15:00","15:15",
              "15:30","15:45","16:00","16:15","16:30","16:45","17:00"]
  }
]
```

**2) Randevu oluşturma**

```http
POST /api/appointments
Content-Type: application/json

{ "petId": 1, "serviceId": 1, "veterinarianId": 1, "startTime": "2026-12-16T09:30" }
```

`201 Created`, `Location: http://localhost:5011/api/appointments/5`. Randevu "Bekliyor" olarak oluşuyor, süre ve ücret o anki hizmet bilgisinden kopyalanıyor:

```json
{
  "id": 5,
  "petName": "Zeytin",
  "serviceName": "Check-up Muayenesi",
  "veterinarianName": "Dr. Elif Aydın",
  "startTime": "2026-12-16T09:30:00",
  "endTime": "2026-12-16T10:00:00",
  "durationMinutes": 30,
  "price": 650.00,
  "status": "Bekliyor"
}
```

**3) Aynı isteği tekrar gönderince (çakışma)**

`400 Bad Request`. Çakışma kontrolü hizmet süresini hesaba katıp nedenini açıklıyor:

```json
{
  "error": "Dr. Elif Aydın 09:30 - 10:00 saatleri arasında başka bir randevuda. Check-up Muayenesi 30 dk sürdüğü için bu saat çakışıyor, başka bir saat seç."
}
```

Eksik alan varsa `[ApiController]` otomatik olarak `400` (validation hataları) döndürür. Giriş yapılmadan istek atılırsa `401` döner.

## MCP Sunucusu

Uygulama `/mcp` adresinde bir MCP sunucusu çalıştırır (`ModelContextProtocol.AspNetCore`, Streamable HTTP, stateless). Araçlar MVC ve REST API ile aynı servisleri kullanır, yani randevu kuralları burada da aynen geçerlidir.

**Yetkilendirme:** Her kullanıcı **Profilim** sayfasından (navbar'daki "Merhaba, ..." linki) kendine özel bir token üretir. İstekte `Authorization: Bearer <token>` başlığı gönderilir. Token yoksa veya yanlışsa `401` döner. Veritabanında token'ın kendisi değil SHA-256 özeti tutulur (`AspNetUserTokens` tablosu), bu yüzden token sadece üretildiği anda bir kez gösterilir. Yeni token üretilince eskisi geçersiz olur. Araçlar sadece token sahibinin verisini döndürür.

| Araç | Açıklama |
|---|---|
| `hizmetler()` | Hizmetleri id, süre ve ücretle listeler |
| `uygun_saatler(hizmetId, tarih)` | O gün o hizmet için müsait hekimler ve boş saatler (`tarih`: `yyyy-MM-dd`) |
| `asi_takvimi(hayvanAdi)` | Kullanıcının o isimdeki hayvanının gecikmiş, yaklaşan ve yapılan aşıları |
| `randevu_olustur(hayvanAdi, hizmetId, hekimId, tarihSaat)` | "Bekliyor" randevu oluşturur, uygun değilse nedenini döner (`tarihSaat`: `yyyy-MM-dd HH:mm`) |
| `randevularim()` | Bekleyen ve onaylanmış yaklaşan randevular |

### MCP Inspector ile test

1. Uygulamayı çalıştır: `dotnet run --launch-profile http` (adres `http://localhost:5011`).
2. Örneğin `emre.celik@example.com` ile giriş yap, **Profilim → Token Oluştur** ile token al.
3. Başka bir terminalde: `npx @modelcontextprotocol/inspector`
4. Açılan sayfada **Transport Type:** Streamable HTTP, **URL:** `http://localhost:5011/mcp`. Authentication kısmında header adı `Authorization`, değeri `Bearer <token>`. **Connect** de.
5. **Tools → List Tools** ile araçları gör, örneğin `asi_takvimi` için `hayvanAdi = Zeytin` ile çalıştır.
6. Token olmadan bağlanmayı dene, `401` almalısın. Selin'in hayvanı `Fıstık`'ı Emre'nin token'ıyla sorgularsan "bulunamadı" döner.

### MCP Inspector ekran görüntüleri

`emre.celik@example.com` kullanıcısının token'ı ile MCP Inspector'dan yapılan çağrılar:

**Bağlantı ve araç listesi:** Token ile bağlanınca 5 araç listeleniyor.

![MCP araç listesi](docs/screenshots/mcp-araclar.png)

**hizmetler():**

![hizmetler](docs/screenshots/mcp-hizmetler.png)

**asi_takvimi("Zeytin"):** gecikmiş aşılar kaç gün geciktiğiyle, yaklaşan aşılar kalan gün sayısıyla, yapılan aşılar sonraki doz tarihiyle geliyor.

![asi_takvimi](docs/screenshots/mcp-asi-takvimi.png)

**asi_takvimi("fistik"):** Fıstık başka bir üyenin (Selin) hayvanı olduğu için bulunamıyor, araç sadece kullanıcının kendi hayvanlarını öneriyor.

![sahiplik kontrolü](docs/screenshots/mcp-sahiplik-kontrolu.png)

**uygun_saatler(1, "2026-12-14"):** Check-up Muayenesi için o gün müsait hekimler ve boş saatler.

![uygun_saatler](docs/screenshots/mcp-uygun-saatler.png)

**randevu_olustur("Zeytin", 1, 1, "2026-12-14 10:00"):** veri yazan araç, randevu "Bekliyor" olarak oluşuyor.

![randevu_olustur](docs/screenshots/mcp-randevu-olustur.png)

**Aynı randevu tekrar gönderilince:** çakışma kontrolü hizmet süresini hesaba katıp nedenini açıklıyor.

![çakışma](docs/screenshots/mcp-cakisma.png)

**Hekimin çalışmadığı bir gün seçilince:** müsaitlik kontrolü.

![müsaitlik](docs/screenshots/mcp-musaitlik.png)

**randevularim():** yeni randevu yaklaşan randevular listesinde.

![randevularim](docs/screenshots/mcp-randevularim.png)

### Claude Desktop ile test

Claude Desktop uzak sunucuya `mcp-remote` köprüsüyle bağlanır (Node.js gerekir). **Settings → Developer → Edit Config** ile `claude_desktop_config.json` dosyasına ekle (aynı örnek Profilim sayfasında da var):

```json
{
  "mcpServers": {
    "vetclinic": {
      "command": "npx",
      "args": [
        "-y", "mcp-remote", "http://localhost:5011/mcp",
        "--allow-http",
        "--header", "Authorization:${AUTH_HEADER}"
      ],
      "env": {
        "AUTH_HEADER": "Bearer <token>"
      }
    }
  }
}
```

Claude Desktop'ı yeniden başlat, uygulama çalışırken örneğin şunu yaz: *"Zeytin'in aşı takvimi ne durumda?"* veya *"Yarın Zeytin için check-up muayenesine uygun saat var mı, varsa ilk saate randevu al."* `randevu_olustur` veri yazan bir araç olduğu için Claude çalıştırmadan önce onay ister.

## Proje Yapısı

```
VeterinerKlinik/
├── Models/Entities/   Veritabanı varlıkları (Pet, Appointment, Veterinarian...)
├── Models/ViewModels/ Form modelleri (giriş, kayıt...)
├── DTOs/              API'nin döndürdüğü veri sınıfları
├── Data/              ApplicationDbContext, DbSeeder (seed), Türkçe Identity hata mesajları
├── Migrations/        EF Core migration dosyaları
├── Services/          İş kuralları (müsaitlik, sahiplik kontrolü...), controller'lar bunları çağırır
├── Controllers/       MVC controller'ları (Api/ altında REST API)
├── Mcp/               MCP araçları ve token ile kimlik doğrulama
└── Views/             Razor görünümleri
```
