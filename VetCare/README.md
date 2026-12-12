# VetCare - Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci numarası:** DOLDURULACAK
- **Adı soyadı:** DOLDURULACAK
- **Ders grubu:** DOLDURULACAK
- **GitHub bağlantısı:** DOLDURULACAK

## Proje amacı

Sakarya Üniversitesi 2026-2027 Güz Dönemi Web Programlama dersi kapsamında tek veteriner kliniği için randevu ve hasta takip uygulaması geliştirilmektedir.

## Teknolojiler

ASP.NET Core MVC ve .NET 10, C#, Entity Framework Core Code First, SQLite, ASP.NET Core Identity, Razor Views, Bootstrap 5, HTML, CSS, JavaScript ve jQuery.

## İlk çalıştırma

Visual Studio veya .NET 10 SDK kurulu olmalıdır. Proje dizininde:

```powershell
dotnet restore
dotnet tool install --global dotnet-ef --version 10.0.15
dotnet user-secrets init
dotnet user-secrets set "Seed:Admin:Email" "ogrencinumarasi@sakarya.edu.tr"
dotnet user-secrets set "Seed:Admin:Password" "<yerel-admin-parolası>"
dotnet user-secrets set "Seed:DemoPassword" "<en-az-8-karakterli-demo-parolası>"
dotnet ef database update
dotnet run
```

Tarayıcı adresi `http://localhost:5106` veya uygulama başlatılırken bildirilen adrestir. Admin e-postasındaki `ogrencinumarasi` kısmını gerçek öğrenci numarasıyla değiştirin. Ders demosunun istediği kısa admin parolası yalnızca bu User Secrets ayarı üzerinden verilir; normal üye kayıtlarının parola kuralları aynı kalır. Admin ve demo hesap parolaları kaynak kodda veya appsettings dosyalarında saklanmaz.

Demo hesaplarının e-posta adresleri: `ayse.ornek@sakarya.edu.tr`, `mehmet.ornek@sakarya.edu.tr`, `dr.elif@sakarya.edu.tr` ve `dr.mert@sakarya.edu.tr`. Parolaları `Seed:DemoPassword` ayarıdır. Roller, klinik, hizmetler, veterinerler, çalışma saatleri, hayvanlar ve aşı kayıtları uygulama açılışında tekrar çalıştırılabilir biçimde seed edilir.

Veritabanı dosyası proje dizininde `vetcare.db` olarak oluşturulur. Şema değişiklikleri migration ile yapılır; migration dosyaları depoda tutulmalı, yerel veritabanı dosyası depoya eklenmemelidir. Uygulama başlangıcında da bekleyen migration'lar uygulanır.

## Proje aşamaları

1. Altyapı, veritabanı, kullanıcı sistemi ve temel mimari.
2. Üye, veteriner ve yönetici için randevu ve hasta takip işlevleri; kullanıcı verilerinin rol ve sahiplik kurallarıyla korunması.
3. REST API ve `ModelContextProtocol.AspNetCore` ile MCP araçları; iş kurallarının ortak Services katmanından yürütülmesi.
4. Türkçe, duyarlı ve erişilebilir arayüzün tamamlanması ve uçtan uca doğrulama.
