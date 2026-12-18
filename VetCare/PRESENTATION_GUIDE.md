# VetCare Sunum Çalışma Rehberi

## MVC mimarisinin çalışma mantığı
Tarayıcı isteği `Controllers` üzerinden gelir, iş kuralları `Services` ile yürütülür, veriler `Data/ApplicationDbContext` ve EF Core üzerinden SQLite'a gider, sonuç Razor `Views` ile HTML olarak döner.

Örnek: `Controllers/AppointmentsController.cs` üye kimliğini alır, `Services/AppointmentService.cs` çakışmayı ve sahipliği kontrol eder, `Views/Appointments/Create.cshtml` formu sunar.

## Model, View ve Controller
- Model/entity: `Models/Entities/`
- ViewModel: `ViewModels/AppointmentFormViewModel.cs`
- Controller: `Controllers/AppointmentsController.cs`
- View: `Views/Appointments/Create.cshtml`

## EF Core ve migration
`Data/ApplicationDbContext.cs` DbSet ve ilişkileri tanımlar. `Migrations/` SQL şemasını oluşturur. Uygulama `Program.cs` içinde `Database.MigrateAsync()` çağırır.

## Veritabanı ilişkileri
Bir kullanıcı birden fazla hayvana sahiptir. Hayvanın randevu ve aşıları vardır. Randevu veteriner, hizmet ve hayvana bağlıdır. Muayene notu tek randevuya bağlıdır.

## Identity ve roller
`Program.cs` Identity ve Admin/Veterinarian/Member rollerini yapılandırır. Controller'larda `[Authorize(Roles=...)]` kullanılır.

## Yetkisiz kayıt erişimi
`Controllers/PetsController.cs` ve `Controllers/AppointmentsController.cs` işlemlerinde sorgular giriş yapan kullanıcının ID'sine göre filtrelenir. Veteriner controller'ında veterinerin kendisine ait randevular sorgulanır.

## Randevu çakışma algoritması
`Services/AppointmentService.cs` Serializable transaction ve zaman aralığı kesişimi kullanır. `Services/AvailabilityService.cs` klinik/veteriner saatleri ile randevu bloklarını birleştirir.

## LINQ örnekleri
API ve dashboard sorgularında `Where`, `Include`, `Select`, `OrderBy`, `Any`, `GroupBy` ve `Sum` kullanılır. Örnek dosyalar: `Controllers/Api/ReportsController.cs`, `Areas/Admin/Controllers/HomeController.cs`.

## REST API ve DTO
`Controllers/Api/` uçları JSON döner. Entity yerine `DTOs/ApiDtos.cs` sınıfları `Select`/kayıtlar yoluyla API sözleşmesini belirler.

## AJAX ile API çağrısı
`Views/Appointments/Create.cshtml` jQuery `$.ajax` ile `/api/availability` çağırır, veteriner ve saat seçeneklerini günceller.

## MCP nedir?
MCP, model istemcilerinin uygulama araçlarını standart HTTP protokolüyle çağırmasını sağlar.

## MCP araçlarının çalışması
`MCP/VetCareMcpTools.cs` üç araçtan oluşur; her çağrıya karşılık `AvailabilityService`, `AppointmentService` veya sahiplik kontrollü EF sorguları kullanılır.

## MCP authentication
`Authentication/BearerAuthenticationHandler.cs` Bearer tokenın hashini bulur, süresi ve kullanıcıyı kontrol eder. `McpAccessToken` hash ve son kullanma zamanını saklar.

## Ortak servis katmanının amacı
MVC, API ve MCP aynı iş kurallarını tekrar etmeden kullanır. Bu, çakışma ve sahiplik kurallarının tek yerde kalmasını sağlar.

## 15 temel soru
1. **Bu proje hangi mimariyi kullanır?** Tek ASP.NET Core MVC uygulaması.
2. **EF Core nasıl kullanılıyor?** Code First entity ve migration ile SQLite'a bağlanıyor.
3. **Identity rolü nasıl atanıyor?** Seed aşamasında rol ve kullanıcılar oluşturulup atanıyor.
4. **Üye başka hayvana nasıl erişemez?** Her sorgu oturumdaki OwnerId ile filtreleniyor.
5. **Veteriner başka veterinerin randevusuna nasıl erişemez?** Veteriner ID'si UserId üzerinden eşleşiyor.
6. **Randevu çakışması nasıl bulunur?** Zaman aralıkları kesişme testiyle karşılaştırılıyor.
7. **Hizmet süresi nerede saklanıyor?** Randevu anında `DurationMinutes` ve `Price` olarak saklanıyor.
8. **İptal edilen randevu bloklar mı?** Hayır, yalnızca Pending ve Approved bloklar.
9. **REST API DTO niçin kullanır?** Entity'lerin gereksiz alanlarını açmadan güvenli sözleşme sunar.
10. **API uygun saat nasıl verir?** `AvailabilityService` 15 dakikalık slotları üretir.
11. **AJAX nerede kullanılıyor?** Randevu formunda uygun saatlerin yüklenmesinde.
12. **MCP token neden hash'leniyor?** Açık token veritabanında tutulmaz.
13. **MCP kullanıcı verilerini nasıl sınırlar?** Kullanıcıya ait hayvan/randevu sorguları ve yetki kontrolleri.
14. **Migration neden kullanılıyor?** Şema değişikliklerini sürümlü ve tekrarlanabilir yapar.
15. **Testler neyi doğruluyor?** SQLite üzerinde randevu kuralları ve kritik çakışma davranışı.
