# VetCare - Veteriner Kliniği Randevu ve Hasta Takip Sistemi

Öğrenci bilgileri, teslim raporu ve güncel kullanım adımları [deponun ana README dosyasında](../README.md) yer alıyor.

## 1. Proje tanıtımı
VetCare; ASP.NET Core MVC, EF Core, SQLite ve Identity kullanarak bir veteriner kliniğinin randevu, hasta takip, aşı, muayene, yönetim ve REST/MCP işlemlerini tek uygulamada sunar.

## 2. Projenin amacı
Üyelerin evcil hayvanlarını kaydetmesi, veteriner seçerek randevu alması ve sağlık geçmişini takip etmesi; veterinerlerin randevuları yönetmesi; yöneticilerin klinik verilerini kontrol etmesini sağlamaktır.

## 3. Kullanılan teknolojiler
.NET 10, ASP.NET Core MVC, C#, EF Core Code First, SQLite, ASP.NET Core Identity, Razor, Bootstrap 5, HTML5, CSS3, JavaScript, jQuery, REST API, ModelContextProtocol.AspNetCore ve xUnit.

## 4. Sistemin temel işlevleri
Klinik ve çalışma saatleri, hizmet, veteriner, uzmanlık ve müsaitlik yönetimi; çoklu evcil hayvan; aşı ve sonraki doz takibi; randevu oluşturma/çakışma kontrolü; onay/red/iptal/tamamlama; muayene notları; REST API; MCP araçları ve rol bazlı erişim.

## 5. Kullanıcı rolleri ve yetkileri
- **Admin:** Tüm yönetim modülleri, raporlar, klinik ayarları, randevu ve kullanıcı verileri.
- **Veterinarian:** Kendisine ait randevular, onay/red/tamamlama, muayene notları ve yetkili hayvanlara aşı kaydı.
- **Member:** Kendi hayvanları, randevuları, sağlık geçmişi ve profil işlemleri. Başka üyelerin kayıtlarına ID ile erişemez.

## 6. Proje mimarisi
Tek ASP.NET Core MVC uygulamasında MVC Controller ve Razor View katmanı, `Services` iş kuralları, `Data/ApplicationDbContext`, `Models/Entities`, `ViewModels`, `DTOs`, REST controller'ları ve `MCP` araçları kullanılır. MVC, API ve MCP randevu, uygunluk ve hasta işlemlerinde ortak servisleri çağırır.

## 7. Veritabanı modeli
Identity tabloları; `Clinic`, `ClinicWorkingHour`, `Service`, `Veterinarian`, `Specialty`, `VeterinarianSpecialty`, `VeterinarianService`, `VeterinarianAvailability`, `Pet`, `VaccinationRecord`, `Appointment`, `ExaminationNote` ve `McpAccessToken`.

## 8. ER diyagramı
```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : owns
    ApplicationUser ||--o| Veterinarian : has_profile
    Clinic ||--o{ ClinicWorkingHour : has
    Clinic ||--o{ Service : offers
    Clinic ||--o{ Veterinarian : employs
    Veterinarian }o--o{ Specialty : through
    Veterinarian }o--o{ Service : provides
    Veterinarian ||--o{ VeterinarianAvailability : has
    Veterinarian ||--o{ Appointment : assigned
    Pet ||--o{ VaccinationRecord : has
    Veterinarian ||--o{ VaccinationRecord : records
    Pet ||--o{ Appointment : has
    Service ||--o{ Appointment : type
    Appointment ||--o| ExaminationNote : has
    ApplicationUser ||--o{ McpAccessToken : creates
```

## 9. Randevu uygunluk ve çakışma algoritması
`AvailabilityService`; klinik çalışma saatlerini, veteriner çalışma aralıklarını, hizmet süresini ve mevcut bekleyen/onaylanmış randevuları kontrol ederek 15 dakikalık adımlarla uygun başlangıç saatleri üretir. `AppointmentService` Serializable transaction içinde geçmiş saat, aktif veteriner/hizmet, veteriner-hizmet ilişkisi, sahiplik, klinik/veteriner çalışma saati ve veteriner ile hayvana ait çakışmaları kontrol eder. İptal ve red edilen randevular bloklamaz.

## 10. Kurulum gereksinimleri
- .NET 10 SDK
- Visual Studio 2026 veya VS Code
- dotnet-ef
- SQLite destekli ortam

## 11. Projenin çalıştırılması
```powershell
cd VetCare
dotnet restore
dotnet build
dotnet run
```
Varsayılan adres uygulama başlatıldığında gösterilir ve launch ayarına göre `http://localhost:5106` olabilir.

## 12. Veritabanı migration işlemleri
```powershell
dotnet tool install --global dotnet-ef --version 10.0.15
dotnet ef migrations list
dotnet ef database update
```
Uygulama başlangıcında `Database.MigrateAsync()` çalışır ve demo seed idempotent biçimde güncellenir. `vetcare.db` depoya eklenmez.

## 13. Admin hesabı yapılandırması
Gerçek parola kaynak kodda yoktur. User Secrets kullanın:
```powershell
dotnet user-secrets init
dotnet user-secrets set "Seed:Admin:Email" "ogrencinumarasi@sakarya.edu.tr"
dotnet user-secrets set "Seed:Admin:Password" "<yerel-admin-parolası>"
dotnet user-secrets set "Seed:DemoPassword" "<demo-parolası>"
```
Normal Identity politika kuralları değiştirilmemiştir.

## 14. REST API endpoint listesi
- `GET /api/veterinarians?serviceId=&specialtyId=`
- `GET /api/services`
- `GET /api/availability?serviceId=&date=&veterinarianId=`
- `GET /api/pets/{id}/vaccinations`
- `POST /api/appointments`
- `GET /api/appointments/{id}`
- `GET /api/reports/services?from=&to=`
- `POST /api/mcp-tokens`

## 15. REST API örnek istek ve cevabı
```powershell
curl "http://localhost:5106/api/availability?serviceId=1&date=2027-01-15"
```
```json
{"serviceId":1,"date":"2027-01-15","durationMinutes":30,"veterinarians":[]}
```

## 16. MCP sunucusu
Gerçek HTTP tabanlı MCP endpoint'i `/mcp` adresinde Streamable HTTP transport ile çalışır. Bearer token zorunludur. Token yalnızca oluşturma anında gösterilir; veritabanında SHA-256 hash saklanır.

## 17. MCP araçları ve parametreleri
- `uygun_saatler(hizmetId, tarih)`
- `asi_takvimi(hayvanAdi)`
- `randevu_olustur(hayvanId, hizmetId, veterinerId, tarih, saat, not?)`
Araçlar kullanıcı kimliğini doğrular ve yetkisiz hayvan/veri erişimini engeller.

## 18. MCP Inspector bağlantı adımları
1. Uygulamayı `dotnet run` ile başlatın.
2. Giriş yapıp `/Identity/Account/Mcp` sayfasından kısa ömürlü token oluşturun.
3. MCP Inspector'da Streamable HTTP seçin.
4. URL: `http://localhost:5106/mcp`
5. Authorization: `Bearer <token>`
6. `tools/list` ile araçları, ardından araçları çağırın.

## 19. Uygulama ekran görüntüleri
Ana sayfa, üyelik formu ve MCP çağrıları [ödev raporunda](../README.md) görülebilir.

## 20. Test ve doğrulama sonuçları
`VetCare.Tests` projesinde SQLite'lı xUnit testleri vardır:
- Onaylanmış randevuyu düzenleme ve kendi saatinin yeniden seçilebilmesi
- Hekimin haftalık saatlerini değiştirme ve mevcut randevuları koruma
- Geçerli randevu oluşturma
- Geçmiş saat reddi
- Süreye göre çakışma reddi
- İptal edilen randevunun saati bloke etmemesi
- Veteriner çalışma saatleri dışı reddi
- Başka üyeye ait randevu ve hayvana güncelleme girişimlerinin reddi
- Türkçe karakter içeren hayvan adlarının aranması
- SQLite üzerinde hizmet raporu ve tamamlanan randevu cirosunun hesaplanması

Çalıştırma:
```powershell
dotnet test VetCare.Tests/VetCare.Tests.csproj
dotnet build VetCare/VetCare.csproj
dotnet test VetCare.Tests/VetCare.Tests.csproj
dotnet build VetCare/VetCare.csproj -c Release
```
