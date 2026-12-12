# VetCare proje gereksinimleri

## Proje ve çalışma kuralları

- Sakarya Üniversitesi 2026-2027 Güz Dönemi Web Programlama dersi için, tek klinikli Veteriner Kliniği Randevu ve Hasta Takip Sistemi geliştirilmektedir.
- Tek ASP.NET Core MVC uygulaması kullanılır. Mikroservis, CQRS, MediatR veya gereksiz repository pattern kullanılmaz.
- Teknolojiler: .NET 10 LTS, C#, EF Core, SQLite, Code First/Migrations, LINQ, ASP.NET Core Identity, Razor Views, Bootstrap 5, HTML5, CSS3, JavaScript ve jQuery. Üçüncü aşamada `ModelContextProtocol.AspNetCore` kullanılacaktır.
- İş kuralları `Services/` altında bulunmalı; MVC, REST API ve MCP aynı servisleri kullanmalıdır. EF Core DbContext doğrudan serviste kullanılabilir.
- Kod sade, okunabilir ve öğrenci tarafından açıklanabilir olmalı. Arayüz Türkçe, kod ve sınıf adları İngilizce olabilir.
- Gerçek parola, token veya API anahtarı kaynak koda yazılmaz; User Secrets veya environment variable kullanılır.
- GitHub deposu oluşturma, commit ve push kullanıcıya aittir.
- Seed tekrar çalıştırıldığında kayıtları çoğaltmamalıdır. SQLite ile uyumlu tipler, migration'lar ve ilişkiler kullanılmalı; `EnsureCreated` ile migration atlanmamalıdır.

## Proje yapısı ve belgeler

Tek MVC projesi; `Controllers/Api`, `Models/Entities`, `Models/Enums`, `ViewModels`, `DTOs`, `Data`, `Services`, `Views`, `Areas/Admin`, `Areas/Veterinarian`, `Areas/Identity`, `MCP`, `wwwroot` ve `Migrations` bileşenlerini içermelidir.

`AGENTS.md` geliştirme kurallarını; bu dosya zorunlu gereksinimleri ve aşamaları; `PROJECT_STATUS.md` mevcut ilerlemeyi, önemli dosyaları, çalıştırılmış komut/test sonuçlarını, eksikleri ve sıradaki işi saklamalıdır. Kök `README.md` proje/çalıştırma bilgisini ve öğrenci numarası, ad-soyad, ders grubu, GitHub bağlantısı için doldurulacak alanları göstermelidir. `.gitignore` build/yerel veritabanı/geçici/hassas yerel ayar dosyalarını dışarıda bırakmalı; migration dosyalarını dışarıda bırakmamalıdır.

## Veri modeli

- `ApplicationUser`: `IdentityUser` türevi; `FirstName`, `LastName` ve Identity'den gelen `Id`, `Email`, `PhoneNumber`.
- `Clinic`: `Id`, `Name`, `Address`, `Phone`, `Description`.
- `ClinicWorkingHour`: `Id`, `ClinicId`, `DayOfWeek`, `StartTime`, `EndTime`, `IsClosed`.
- `Service`: `Id`, `ClinicId`, `Name`, `Description`, `DurationMinutes`, `Price`, `IsActive`.
- `Veterinarian`: `Id`, `UserId`, `ClinicId`, `Biography`, `IsActive`; bir `ApplicationUser` ile ilişkili.
- `Specialty`: `Id`, `Name`.
- `VeterinarianSpecialty`: `VeterinarianId`, `SpecialtyId`; veteriner/uzmanlık many-to-many ilişkisi.
- `VeterinarianService`: `VeterinarianId`, `ServiceId`; veteriner/hizmet many-to-many ilişkisi.
- `VeterinarianAvailability`: `Id`, `VeterinarianId`, `DayOfWeek`, `StartTime`, `EndTime`; aynı veteriner aynı gün farklı aralıklara sahip olabilir.
- `Pet`: `Id`, `OwnerId`, `Name`, `Species`, `Breed`, `BirthDate`, `WeightKg`; sahibi `ApplicationUser` olmalıdır.
- `VaccinationRecord`: `Id`, `PetId`, `VeterinarianId`, `VaccineName`, `VaccinationDate`, `NextDoseDate`, `Notes`.
- `Appointment`: `Id`, `PetId`, `VeterinarianId`, `ServiceId`, `StartDateTime`, `EndDateTime`, `DurationMinutes`, `Price`, `Status`, `OwnerNotes`, `RejectionReason`, `CreatedAt`. Randevu anındaki hizmet süresi ve fiyatı ayrıca saklanır.
- `AppointmentStatus`: `Pending`, `Approved`, `Rejected`, `Cancelled`, `Completed`.
- `ExaminationNote`: `Id`, `AppointmentId`, `Symptoms`, `Diagnosis`, `Treatment`, `Recommendations`, `CreatedAt`; bir randevuya en fazla bir not.

Gerekli FK ve navigation property'ler, tek klinikte çoklu hizmet/veteriner, üyede çoklu hayvan, veterinerin çoklu uzmanlık/hizmet/çalışma aralığı, hayvanda çoklu aşı/randevu ve veterinerde çoklu randevu ilişkileri tanımlanmalıdır. İlişkisel many-to-many anahtarları, benzersiz klinik/hizmet/uzmanlık ve veteriner kullanıcı kayıtları ile muayene notu başına tek randevu constraint'i korunmalıdır. Fiyat SQLite'ta kuruş hassasiyetinde saklanmalı ve sonraki ciro sorguları için LINQ ile toplanabilmelidir.

## Identity, yetki ve başlangıç verileri

- `Admin`, `Veterinarian`, `Member` rolleri oluşturulmalıdır.
- Normal kullanıcı kayıt olabilir; rol seçim alanı olmamalı ve kayıt sonrası otomatik `Member` atanmalıdır. Giriş, çıkış, rol bazlı yetkilendirme ve erişim reddi sayfası bulunmalıdır.
- Admin, veteriner ve üye için başlangıç sayfaları ve role göre değişen navigasyon bulunmalıdır.
- Admin e-postası `ogrencinumarasi@sakarya.edu.tr` biçiminde yapılandırılabilir olmalıdır. Admin e-postası/parolası ve demo parolaları User Secrets veya environment variable üzerinden alınmalıdır.
- Yerel demo için istenen kısa admin parolası desteklenmeli; bu istisna normal üyelerin parola politikasını gevşetmemelidir.
- Idempotent demo seed: bir klinik ve çalışma saatleri, en az beş hizmet, üç uzmanlık, en az iki veteriner, en az iki üye hesabı, en az üç hayvan, veteriner çalışma saatleri ve örnek aşı kayıtları.
- İki ayrı üyeyle diğer üyelerin hayvan ve kayıtlarına erişilemediği daha sonraki aşamada test edilebilmelidir.

## Temel arayüz ve README

Bu ilk aşamanın arayüzü Bootstrap 5 ile sade olabilir; ana sayfa, giriş, kayıt, admin/veteriner/üye başlangıç sayfaları ve Türkçe role bağlı navigasyon çalışmalıdır. README proje amacını, kullanılan teknolojileri, migration ve çalıştırma komutlarını, admin hesabı yapılandırma yöntemini açıklamalıdır.

## Dört aşamalı geliştirme planı

1. **Altyapı, veritabanı, kullanıcı sistemi ve temel mimari:** .NET 10 MVC, ilişkisel model, migration, Identity/roller, idempotent demo seed ve temel Türkçe sayfalar.
2. **Randevu ve hasta takibi:** üye, veteriner ve yönetici iş akışları; randevu durumları ve hayvan/aşı/muayene kayıtları. Üye verilerinde sahiplik denetimi uygulanır.
3. **REST API ve MCP:** `ModelContextProtocol.AspNetCore` ve aynı Services iş kurallarını kullanan MVC/API/MCP uçları.
4. **Arayüz ve son doğrulama:** detaylı Bootstrap arayüzü ve uygulamanın uçtan uca doğrulanması.

Her aşamada kapsam dışındaki sonraki aşamaya başlanmamalı; durum ve test sonuçları `PROJECT_STATUS.md` içinde güncel tutulmalıdır.

## Aşama 1 tamamlanma kriterleri

`dotnet restore`, `dotnet build`, gerçek EF migration oluşturma ve uygulama, uygulama başlatma ve ana sayfa erişimi, üye olma/giriş ve rol/yetki kontrolleri, rol/seed verilerinin doğrulanması başarıyla tamamlanmalıdır. Aşama 1 bittikten sonra uygulama geliştirme durur; ikinci aşama kendiliğinden başlatılmaz.
