# VetCare geliştirme kuralları

## Amaç ve teknolojiler

VetCare, Sakarya Üniversitesi 2026-2027 Güz Dönemi Web Programlama dersi için geliştirilen tek klinikli bir veteriner randevu ve hasta takip uygulamasıdır. .NET 10 ASP.NET Core MVC, C#, Entity Framework Core Code First ve SQLite, ASP.NET Core Identity, Razor Views, Bootstrap 5, HTML, CSS, JavaScript ve jQuery kullanılır. Üçüncü aşamada `ModelContextProtocol.AspNetCore` eklenecektir.

## Mimari

- Tek ASP.NET Core MVC uygulaması kullan; mikroservis, CQRS, MediatR veya gereksiz repository soyutlamaları ekleme.
- İş kurallarını `Services/` altında tut. MVC, REST API ve MCP aynı servisleri kullanmalıdır.
- Entity'ler `Models/Entities/`, enum'lar `Models/Enums/`, ekran modelleri `ViewModels/`, kalıcı veri erişimi `Data/` altındadır.
- Şema değişikliklerini EF Core migration ile yönet; `EnsureCreated` kullanma.
- Kullanıcı ve hayvan verilerini kullanıcı sahipliği ve rol yetkileriyle koru.
- Parola, token ve API anahtarlarını kaynak koda veya takip edilen ayar dosyalarına koyma. Yerel hassas ayarlar için User Secrets veya environment variable kullan.
- Örnek veri seed işlemleri tekrar çalıştırıldığında yinelenen kayıt üretmemelidir.
- Türkçe kullanıcı arayüzü, İngilizce kod/sınıf adları tercih edilir. Mevcut kod biçimini koru ve değişiklikleri gereken kapsamla sınırla.
- Değişiklikten sonra ilgili build ve testleri çalıştır; proje durumunu `PROJECT_STATUS.md` içinde güncelle.

## GitHub

GitHub deposu oluşturma, commit, push veya başka GitHub işlemleri yapma. Bu işlemler kullanıcı tarafından gerçekleştirilir.
