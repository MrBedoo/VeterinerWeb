# VetCare — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| Öğrenci numarası | Adı soyadı | Ders grubu | GitHub deposu |
| --- | --- | --- | --- |
| G231210034 | Bedirhan AVŞAR | Web Programlama | [MrBedoo/VeterinerWeb](https://github.com/MrBedoo/VeterinerWeb) |

## Projenin amacı

2026–2027 güz dönemi Web Programlama dersi için tek bir veteriner kliniğinin randevu ve hasta kayıtlarını ele aldım. Projeye yön veren soru şuydu: Bir hayvan sahibi, istediği hizmet için hangi hekimin ne zaman müsait olduğunu nasıl öğrenebilir? Örneğin genel muayene yarım saat sürüyorsa saat 10.00’da başlayan bir randevu, aynı hekimin 10.15’te başka bir hastayı kabul etmesini de engellemeli.

Uygulamayı C# ve ASP.NET Core MVC (.NET 10) ile geliştirdim. Sayfalarda Razor, Bootstrap 5 ve jQuery, kullanıcı hesaplarında ASP.NET Core Identity kullandım. Klinik verileri SQLite’ta tutuluyor. Tabloları ve ilişkileri C# sınıflarıyla tanımladım ve EF Core migration’larıyla veritabanına aktardım.

## Bir randevunun izlediği yol

1. **Üye**, hesabını açar ve hayvanını kaydeder. Bir hesapta birden fazla hayvan bulunabilir. Randevu formunda hayvanı, hizmeti ve tarihi seçtiğinde uygulama REST API’den hekimleri ve boş saatleri getirir.
2. **Randevu kaydedilirken** klinik saatleri, hekimin çalışma aralığı ve hizmetin süresi kontrol edilir. Hekimin veya hayvanın o aralıkta başka bir randevusu varsa kullanıcı uyarılır. Uygun bir istek “Bekliyor” durumunda kaydedilir.
3. **İlgili veteriner veya yönetici** randevuyu onaylayabilir ya da reddedebilir. Muayene tamamlanınca veteriner teşhis ve tedavi notlarını girebilir. Hayvan sahibi bu notlara, yapılan aşılara ve bir sonraki doz tarihine kendi hesabından ulaşabilir.
4. **Yönetici**, klinik saatlerini, hizmetlerin ücret ve sürelerini, hekimlerin uzmanlık ve hizmet eşleştirmelerini düzenler. Tarih aralığı seçerek her hizmetten kaç randevu alındığını ve tamamlanan randevuların toplam ücretini görebilir.

Ana sayfada her hizmetin süresi ve ücreti birlikte gösteriliyor.

![Klinik ana sayfasında hizmet süreleri ve ücretleri](docs/screenshots/klinik.png)

Hayvan sahibi aşağıdaki formdan üye olur. Yeni hesaplara üye rolü atanır.

![Hayvan sahibi için üyelik formu](docs/screenshots/uye-kaydi.png)

## Veritabanı modeli

Modelin merkezinde randevu var. Her randevu bir hayvanı, bir hekimi ve bir hizmeti birbirine bağlıyor. Ücret ve süre randevuya ayrıca kaydediliyor. Böylece bir hizmetin fiyatı sonradan değişse bile eski randevunun tutarı korunuyor. Muayene notu randevuya, aşı kaydı ise doğrudan hayvana bağlı. Bu sayede hayvanın farklı ziyaretlerde yapılan aşıları tek geçmişte görülebiliyor.

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahibidir"
    ApplicationUser ||--o| Veterinarian : "hekim profili"
    ApplicationUser ||--o{ McpAccessToken : "erişim verir"
    Clinic ||--o{ ClinicWorkingHour : "çalışma saatleri"
    Clinic ||--o{ Service : "sunar"
    Clinic ||--o{ Veterinarian : "çalıştırır"
    Veterinarian ||--o{ VeterinarianAvailability : "müsaitlik"
    Veterinarian ||--o{ VeterinarianSpecialty : "uzmanlaşır"
    Specialty ||--o{ VeterinarianSpecialty : "uzmanlık alanı"
    Veterinarian ||--o{ VeterinarianService : "uygular"
    Service ||--o{ VeterinarianService : "hekim eşleşmesi"
    Pet ||--o{ Appointment : "randevuları"
    Veterinarian ||--o{ Appointment : "bakacağı hasta"
    Service ||--o{ Appointment : "seçilen hizmet"
    Appointment ||--o| ExaminationNote : "muayene notu"
    Pet ||--o{ VaccinationRecord : "aşı geçmişi"
    Veterinarian ||--o{ VaccinationRecord : "aşıyı kaydeder"
```

## REST API

Randevu formu, hizmet veya tarih değiştiğinde `/api/availability` adresine istek gönderir. API, veritabanındaki kayıtları LINQ ile süzer ve sayfanın kullanacağı alanları DTO olarak döndürür.

| Yöntem ve adres | İşlev |
| --- | --- |
| `GET /api/services` | Aktif hizmetleri süre ve ücretleriyle listeler. |
| `GET /api/veterinarians` | Hekimleri listeler. `serviceId` ve `specialtyId` ile filtrelenebilir. |
| `GET /api/availability` | `serviceId` ve `date` için uygun saatleri getirir. İstenirse `veterinarianId` ile tek hekim seçilir. |
| `GET /api/pets/{id}/vaccinations` | Erişim yetkisi olan kullanıcının seçilen hayvan için aşı kayıtlarını getirir. |
| `POST /api/appointments` | Üyenin hayvanı için randevu açar. Başarılı istekte `201`, çakışmada `409` döner. |
| `GET /api/appointments/{id}` | Randevu ayrıntısını hayvan sahibine, ilgili hekime veya yöneticiye gösterir. |
| `GET /api/reports/services` | Yöneticiye `from` ve `to` tarihleri arasındaki hizmet raporunu verir. |
| `POST /api/mcp-tokens` | Oturum açmış kullanıcı için süreli MCP erişim anahtarı üretir. |

Örnek veritabanında genel muayenenin hizmet numarası 1. Bu hizmeti veren hekimleri sorguladığımda aşağıdaki yanıtı aldım.

```http
GET /api/veterinarians?serviceId=1
```

**Yanıt · HTTP 200**

```json
[
  {
    "id": 1,
    "name": "Elif Yılmaz",
    "specialties": ["Cerrahi", "Küçük hayvan hekimliği"]
  }
]
```

## MCP ile aşı sorgulama ve randevu alma

Uygulama, `ModelContextProtocol.AspNetCore` üzerinden üç araç sunuyor. Randevunun uygunluğuna karar veren servis, istek ister web formundan ister MCP istemcisinden gelsin aynı kontrolü yapıyor.

| Araç | Ne yapar? |
| --- | --- |
| `uygun_saatler(hizmetId, tarih)` | Seçilen gün ve hizmet için hekimleri ve boş başlangıç saatlerini getirir. |
| `asi_takvimi(hayvanAdi)` | Oturumdaki kullanıcının hayvanını adıyla bulur, yapılan aşıları ve sonraki doz tarihlerini gösterir. |
| `randevu_olustur(hayvanId, hizmetId, veterinerId, tarih, saat, not?)` | Uygun saatte veritabanına bekleyen bir randevu kaydeder. Saat doluysa nedenini bildirir. |

Bir MCP istemcisiyle denemek için uygulamada üye olarak giriş yapıp `/Identity/Account/Mcp` sayfasından süreli bir anahtar oluşturulur. İstemcide bağlantı türü **Streamable HTTP**, adres `http://localhost:5106/mcp` ve istek başlığı `Authorization: Bearer <anahtar>` olarak ayarlanır.

![Yerel MCP istemcisinde araçlar ve gerçek çağrı sonucu](docs/screenshots/mcp-cagri.png)

## Yerelde çalıştırma

.NET 10 SDK kurulu bir bilgisayarda aşağıdaki komutlar depo kökünden çalıştırılabilir. İlk çalıştırmadan önce ödevde belirtilen yönetici parolası ve örnek hesaplar için seçilen parola yerel olarak girilir. Örnek hesap parolası en az sekiz karakter olmalı ve büyük harf, küçük harf, rakam ve özel karakter içermelidir.

```powershell
cd VetCare
dotnet user-secrets set "Seed:Admin:Email" "g231210034@sakarya.edu.tr"
dotnet user-secrets set "Seed:Admin:Password" (Read-Host "Ödev yönergesindeki yönetici parolası")
dotnet user-secrets set "Seed:DemoPassword" (Read-Host "Örnek hesaplar için parola")
dotnet run --launch-profile http
```

Tarayıcıdan `http://localhost:5106` adresi açılır. Uygulama ilk açılışta SQLite veritabanını oluşturur ve örnek kayıtları ekler. Üye ekranı için `ayse.ornek@sakarya.edu.tr`, veteriner ekranı için `dr.elif@sakarya.edu.tr` hesabı ve kurulumda seçilen örnek hesap parolası kullanılabilir.

## Kayıtlarda değişiklik yapma

- **Aşı kaydı:** Yönetici, Aşı kayıtları listesinden bir kaydı düzenleyebilir. Veteriner de kendi girdiği kaydın aşı adını, uygulama tarihini, sonraki dozunu ve notunu düzeltebilir. Sonraki doz tarihi uygulama tarihinden önce olamaz.
- **Randevu:** Üye, Randevularım sayfasında bekleyen veya onaylanmış randevusunu düzenleyebilir. Seçili hekim ve saat forma gelir. Tarih, hizmet veya hekim değiştiğinde uygun saatler yeniden hesaplanır. Onaylanmış bir randevu değiştirildiğinde tekrar onay bekler.
- **Hekimin çalışma saatleri:** Yönetici panelinde Veterinerler → Detay altında haftalık çalışma aralıkları eklenir, değiştirilir veya kaldırılır. Aynı gün sabah ve öğleden sonra için ayrı aralıklar girilebilir. Çakışan aralıklar ve mevcut bir randevuyu çalışma saatleri dışında bırakacak değişiklikler reddedilir.

## Testler

Depo kökünde `dotnet test VetCare.Tests/VetCare.Tests.csproj -c Release` komutuyla on test çalıştırıldı ve tamamı geçti. Testlerde randevu çakışması, başka bir üyeye ait kaydı değiştirme girişimi, Türkçe karakter içeren hayvan adlarının aranması ve hizmet raporundaki ciro hesabı gibi durumlar kontrol ediliyor.

Randevu düzenleme testinde, mevcut randevunun kendi saatini kapatmadığı ve değişiklikten sonra yeniden onay beklediği kontrol ediliyor. Çalışma saati testinde ise yeni bir aralığa randevu alınıyor ve bu randevuyu açıkta bırakacak bir değişikliğin engellendiği doğrulanıyor.
