# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

**Öğrenci No:** B241210051  
**Ad Soyad:** Adem Batur  
**Ders Grubu:** 1-B  
**GitHub:** https://github.com/adembtr/VeterinerTakip

## İçindekiler

1. [Proje Hakkında](#proje-hakkında)
2. [Kullanılan Teknolojiler](#kullanılan-teknolojiler)
3. [Proje Yapısı](#proje-yapısı)
4. [Veritabanı Modeli](#veritabanı-modeli)
5. [Roller ve Yetkiler](#roller-ve-yetkiler)
6. [İş Kuralları](#iş-kuralları)
7. [Kurulum ve Çalıştırma](#kurulum-ve-çalıştırma)
8. [Testler](#testler)
9. [Arayüz](#arayüz)
10. [Ekran Görüntüleri](#ekran-görüntüleri)
11. [REST API](#rest-api)
12. [MCP Sunucusu](#mcp-sunucusu)
13. [Sunum için notlar](#sunum-için-notlar)

## Proje Hakkında

Bu proje, Web Programlama dersi kapsamında ASP.NET Core MVC ile geliştirilen bir veteriner kliniği randevu ve hasta takip sistemidir.
Sistemde birden fazla klinik tanımlanabilir; her kliniğin kendi çalışma saatleri, hizmetleri (süre ve ücret bilgisiyle) ve veteriner hekimleri bulunur.
Hekimlerin uzmanlık alanları, verebildiği hizmetler ve haftalık müsaitlik saatleri tutulur.
Hayvan sahipleri üye olup birden fazla evcil hayvan kaydedebilir, aşı geçmişini takip edebilir ve uygun hekimden randevu alabilir.
Randevular "Bekliyor" durumunda oluşur; Admin veya ilgili veteriner onaylar ya da reddeder, tamamlanan randevulara muayene notu girilir.
Uygulama ayrıca LINQ ile filtreleme yapan bir REST API ve bir yapay zekâ asistanının çağırabileceği bir MCP sunucusu sunar.

**Neler yapabiliyor?**

- **Ziyaretçi:** klinikleri, hizmetleri ve veteriner hekimleri (uzmanlık / hizmet / klinik filtresiyle) inceler, üye olur.
- **Üye (hayvan sahibi):** evcil hayvanlarını fotoğrafıyla kaydeder, aşı geçmişini ve yaklaşan / geciken aşıları izler, klinik → hizmet → hekim → boş saat seçerek randevu alır, randevusunu değiştirir veya iptal eder, muayene notlarını okur; hayvan detayında muayenelerde ölçülen kilolardan oluşan **kilo geçmişi** tablosunu (tarih, ölçülen kilo, önceki ölçüme göre değişim; en yeni üstte) görür.
- **Veteriner:** kendi paneli üzerinden bekleyen randevuları onaylar / gerekçeyle reddeder, haftalık müsaitliğini yönetir, kendi randevularını Pazartesi-Pazar **haftalık takvimde** görür (bloklar süreye göre çizilir, durum renkli; önceki / sonraki hafta gezinmesi), muayene notu girer, hastalarının bilgisini ve aşı kayıtlarını görür.
- **Admin (yönetici):** klinik (+ çalışma saatleri), hizmet, uzmanlık alanı ve veteriner hekim (+ giriş hesabı) yönetimi yapar, kullanıcı rollerini değiştirir, tüm randevuları ve raporları görür. Yönetim panelinde seçilen ay için hizmetlere göre randevu sayısı ve tamamlanan ciro özeti (ay seçici, önceki / sonraki ay bağlantıları ve toplam satırıyla) yer alır; seçilen ayın hizmet ve hekim özetleri **CSV olarak indirilebilir** (UTF-8 BOM, `;` ayraç, ondalık virgül; Türkçe Excel'de doğrudan açılır). Randevu ve kullanıcı listeleri sunucu tarafında sayfalanır (20 kayıt) ve sütun başlıklarına tıklayarak sıralanır; filtreler sayfa ve sıralama değişince korunur.
- **Çoklu klinik:** hizmet ve hekim bir kliniğe aittir; randevu kuralları (çalışma saati, hekim müsaitliği, çakışma) kliniğe ve hekime göre ayrı ayrı denetlenir.
- **Yapay zekâ erişimi:** üye, profilinden bir API anahtarı üretir; bu anahtarla MCP destekli bir istemci (ör. VS Code ile GitHub Copilot, Cursor, MCP Inspector) kendi hayvanlarını, aşı takvimini ve randevularını sorgular, randevu oluşturur / iptal eder.

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core (Code First, Migration), LINQ
- SQLite
- ASP.NET Core Identity (rol bazlı yetkilendirme: Admin, Veteriner, Üye)
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5.3 (açık / koyu tema), HTML5, CSS3, JavaScript, jQuery (jQuery Validation)
- Lucide simgeleri (yerel SVG sprite, ISC lisansı)
- xUnit (birim testleri; EF Core SQLite bellek içi veritabanı)

## Proje Yapısı

```text
VeterinerTakip/                      (depo kökü)
├── README.md
├── docs/screenshots/                ekran görüntüleri (bu dosyada kullanılır)
├── dotnet-tools.json                yerel araç: dotnet-ef 10.0.15
├── VeterinerTakip.slnx              çözüm dosyası (uygulama + test projesi)
├── VeterinerTakip.Tests/            xUnit testleri (randevu kuralları, bkz. Testler)
└── VeterinerTakip/                  ASP.NET Core projesi
    ├── Program.cs                   servis kayıtları, kimlik doğrulama, ara katmanlar, /mcp
    ├── Models/                      varlıklar (Clinic, Service, Veterinarian, Pet, Appointment, ApiToken ...)
    ├── Data/                        ApplicationDbContext (ilişkiler, indeksler), DbSeeder (örnek veri)
    ├── Migrations/                  InitialCreate
    ├── Services/                    TÜM iş kuralları (arayüz + sınıf çiftleri, scoped DI)
    ├── Controllers/                 MVC denetleyicileri (üye ve herkese açık sayfalar)
    │   └── Api/                     REST API denetleyicileri (/api/...)
    ├── Areas/Admin/                 yönetim paneli (Controllers + Views)
    ├── Auth/                        API anahtarı (Bearer) kimlik doğrulama işleyicisi
    ├── Dtos/                        API'nin döndürdüğü / aldığı kayıtlar (record) + eşleyici
    ├── Mcp/                         MCP araçları (VeterinerMcpTools)
    ├── ViewModels/                  form ve sayfa modelleri (doğrulama öznitelikleriyle)
    ├── Helpers/                     doğrulama öznitelikleri, Türkçe mesajlar, API hata biçimi, arayüz yardımcıları
    ├── TagHelpers/                  <vt-icon> simge etiketi
    ├── Views/                       Razor görünümleri (_Layout, _PublicLayout, _AuthLayout ve ortak parçalar)
    └── wwwroot/                     css (tema), js (site.js, booking.js, validation-rules.js), img/icons.svg, yüklenen fotoğraflar
```

**Katmanlar:** `Controllers` (MVC) / `Controllers/Api` (REST) / `Mcp` (MCP araçları) → `Services` → `ApplicationDbContext` → SQLite.

```mermaid
flowchart LR
    T["Tarayıcı<br/>(Razor sayfaları)"] -->|çerez| MVC["Controllers<br/>+ Areas/Admin"]
    I["REST istemcisi<br/>(curl, Postman)"] -->|"çerez veya Bearer"| API["Controllers/Api<br/>/api/..."]
    M["MCP istemcisi<br/>(VS Code, Inspector)"] -->|Bearer| MCP["Mcp<br/>VeterinerMcpTools (/mcp)"]

    AUTH["Auth<br/>Identity çerezi + API anahtarı"] -.-> MVC
    AUTH -.-> API
    AUTH -.-> MCP

    MVC --> S["Services<br/>iş kuralları + UserScope<br/>→ ServiceResult"]
    API --> S
    MCP --> S

    S --> DB["ApplicationDbContext<br/>(EF Core, LINQ)"]
    DB --> SQL[("SQLite<br/>veterinertakip.db")]
```

- Denetleyiciler ve MCP araçları **ince**dir: girdiyi alır, ilgili servisi çağırır, sonucu kendi biçimine çevirir (sayfa, HTTP durum kodu veya araç sonucu). İş kuralı yazılmaz.
- Servisler `HttpContext` yerine `UserScope` (kullanıcı kimliği, admin mi, hangi hekim) alır. Böylece aynı kural MVC, REST API ve MCP için tek yerde çalışır.
- Servis sonuçları `ServiceResult` ile döner (`Success`, `ValidationError`, `NotFound`, `Conflict`, `Forbidden`); MVC bunu form hatasına, API bunu 400 / 404 / 409 / 403'e çevirir.
- `Areas/Admin` sadece `Admin` rolüne açıktır; `Auth/` iki giriş yolunu (çerez ve Bearer anahtarı) tek `[Authorize]` kuralı altında birleştirir.

## Veritabanı Modeli

Veritabanı SQLite'tır; EF Core Code First ile oluşturulur (`Migrations/InitialCreate`). Kimlik tabloları (`AspNetUsers`, `AspNetRoles` ...) Identity'den gelir; `ApplicationUser` Identity kullanıcısıdır.

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahibi"
    ApplicationUser ||--o{ ApiToken : "anahtarları"
    ApplicationUser |o--o| Veterinarian : "giriş hesabı"
    Clinic ||--o{ ClinicWorkingHour : "çalışma saati"
    Clinic ||--o{ Service : "hizmetleri"
    Clinic ||--o{ Veterinarian : "hekimleri"
    Clinic ||--o{ Appointment : "randevuları"
    Veterinarian }o--o{ Specialty : "uzmanlıkları"
    Veterinarian }o--o{ Service : "verdiği hizmetler"
    Veterinarian ||--o{ VetAvailability : "müsaitlik"
    Veterinarian ||--o{ Appointment : "randevuları"
    Service ||--o{ Appointment : "hizmet"
    Pet ||--o{ Vaccination : "aşıları"
    Pet ||--o{ Appointment : "randevuları"
    Appointment ||--o| ExaminationNote : "muayene notu"

    ApplicationUser {
        string Id PK
        string Email
        string FirstName
        string LastName
        datetime CreatedAt
    }
    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
        string Email
    }
    ClinicWorkingHour {
        int Id PK
        int ClinicId FK
        int DayOfWeek
        bool IsOpen
        time OpenTime
        time CloseTime
    }
    Service {
        int Id PK
        int ClinicId FK
        string Name
        int DurationMinutes
        decimal Price
        bool IsActive
    }
    Specialty {
        int Id PK
        string Name
    }
    Veterinarian {
        int Id PK
        int ClinicId FK
        string UserId FK
        string Title
        string FirstName
        string LastName
    }
    VetAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
    }
    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal WeightKg
        string Gender
        string PhotoPath
    }
    Vaccination {
        int Id PK
        int PetId FK
        string VaccineName
        date DateGiven
        date NextDueDate
    }
    Appointment {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
        int ClinicId FK
        datetime StartTime
        datetime EndTime
        int DurationMinutes
        decimal Price
        string Status
        string RejectReason
    }
    ExaminationNote {
        int Id PK
        int AppointmentId FK
        string Diagnosis
        string Treatment
        decimal MeasuredWeightKg
    }
    ApiToken {
        int Id PK
        string UserId FK
        string Name
        string TokenHash
        datetime CreatedAt
        datetime LastUsedAt
        datetime RevokedAt
    }
```

### Varlıklar

| Varlık | Açıklama |
| --- | --- |
| `ApplicationUser` | Identity kullanıcısı (ad, soyad, e-posta, rol). Rol: `Admin`, `Veteriner`, `Uye`. |
| `Clinic` | Klinik: ad, adres, telefon, e-posta. Birden fazla klinik olabilir. |
| `ClinicWorkingHour` | Kliniğin haftanın her günü için açık / kapalı bilgisi ve açılış-kapanış saati (klinik + gün tekil). |
| `Service` | Kliniğin verdiği hizmet: süre (dk), ücret, aktif mi. Aynı klinikte aynı ad tekrar edemez. |
| `Specialty` | Uzmanlık alanı (Cerrahi, Dermatoloji ...). Hekimle çoka-çok ilişkilidir. |
| `Veterinarian` | Veteriner hekim: ünvan, ad, soyad, biyografi, klinik. İsteğe bağlı olarak bir kullanıcı hesabına (`UserId`) bağlanır. Uzmanlıklar ve verdiği hizmetlerle çoka-çok ilişkilidir (ara tablolar `VeterinarianSpecialties`, `VeterinarianServices`). |
| `VetAvailability` | Hekimin haftalık müsaitlik aralıkları (gün + başlangıç + bitiş). Bir günde birden fazla aralık olabilir. |
| `Pet` | Evcil hayvan: ad, tür, ırk, doğum tarihi, kilo, cinsiyet, fotoğraf yolu. Sahibi bir üyedir. |
| `Vaccination` | Aşı kaydı: aşı adı, yapıldığı tarih, sonraki doz tarihi, not. |
| `Appointment` | Randevu: hayvan, hekim, hizmet, klinik, başlangıç / bitiş, süre, ücret, durum, sahip notu, red nedeni. |
| `ExaminationNote` | Randevuya bağlı muayene notu (teşhis, tedavi, not, ölçülen kilo); randevu ile 1-1. |
| `ApiToken` | REST API / MCP için kişisel erişim anahtarı: ad, SHA-256 özeti, oluşturulma / son kullanım / iptal zamanı. |

### Tasarım notları

- **Silme davranışları:**
  - Klinik silinirse çalışma saatleri, hizmetleri ve hekimleri de silinir (`Cascade`); ancak randevusu olan klinik / hizmet / hekim `Restrict` ile silinemez, böylece randevu geçmişi ve ciro raporu bozulmaz.
  - Hayvan silinirse aşıları ve randevuları silinir (`Cascade`); fakat servis katmanı aktif randevusu veya muayene geçmişi olan hayvanın silinmesine izin vermez.
  - Hekimin giriş hesabı silinirse hekim kaydı kalır, `UserId` boşalır (`SetNull`).
  - Kullanıcı silinirse evcil hayvanları ve API anahtarları da silinir (`Cascade`).
- **Fiyat ve süre kopyalanır:** randevu oluşturulurken hizmetin o anki süresi ve ücreti `Appointment.DurationMinutes` / `Price` alanına kopyalanır. Hizmet fiyatı sonradan değişse de eski randevunun ücreti ve ciro raporu değişmez.
- **Para ve kilo:** SQLite `decimal` desteklemediği için `Price` ve `WeightKg` veritabanında `double` olarak saklanır (sıralama ve toplama SQL'de çalışsın diye); uygulamada `decimal` kullanılır.
- **Durum metin olarak saklanır:** `Appointment.Status` veritabanında `Bekliyor`, `Onaylandi`, ... biçiminde okunabilir yazılır.
- **Anahtarın özeti saklanır:** API anahtarının kendisi hiçbir yerde tutulmaz; sadece SHA-256 özeti (`TokenHash`, tekil indeks) yazılır. Anahtar oluşturulduğu anda bir kez gösterilir. Veritabanı ele geçirilse bile özetten anahtar geri elde edilemez.
- **İndeksler:** randevu çakışma sorgusu için `(VeterinarianId, StartTime)`, klinik gün saati için `(ClinicId, DayOfWeek)` tekil, `ApiToken.TokenHash` tekil, `Specialty.Name` tekil.

## Roller ve Yetkiler

| İşlem | Ziyaretçi | Üye | Veteriner | Admin |
| --- | :---: | :---: | :---: | :---: |
| Klinik, hizmet, hekim listesi ve detayı | ✔ | ✔ | ✔ | ✔ |
| Üye olma / giriş / profil | ✔ (kayıt, giriş) | ✔ | ✔ | ✔ |
| Evcil hayvan ekleme, düzenleme, silme | – | ✔ (kendi hayvanları) | – (hastalarını sadece görür) | ✔ (hepsi, üye adına da ekler) |
| Aşı kaydı ekleme, düzenleme, silme | – | ✔ (kendi hayvanları) | ✔ (hastası olan hayvanlar) | ✔ |
| Randevu alma, değiştirme | – | ✔ (kendi hayvanı için) | – | ✔ |
| Randevu iptali | – | ✔ (kendi randevusu) | – | ✔ |
| Randevu onaylama / reddetme | – | – | ✔ (kendi randevuları) | ✔ |
| Muayene notu girme | – | – | ✔ (kendi, saati gelmiş onaylı randevu) | ✔ |
| Hekim paneli, müsaitlik yönetimi | – | – | ✔ (kendi) | – (hekim ayarını admin panelinden yapar) |
| Klinik / hizmet / uzmanlık / hekim yönetimi | – | – | – | ✔ |
| Kullanıcı listesi, rol değiştirme | – | – | – | ✔ |
| Randevu silme, tüm randevuları listeleme | – | – | – | ✔ |
| API anahtarı üretme, REST API ve MCP kullanımı | – | ✔ (kendi verisi) | ✔ (kendi kapsamı) | ✔ |
| Raporlar (`/api/reports/*`) | – | – | – | ✔ |

### Başkasının verisine erişim (IDOR) nasıl engelleniyor?

IDOR (Insecure Direct Object Reference), kullanıcının URL'deki Id'yi değiştirerek başkasının kaydına ulaşmasıdır. Burada kontrol denetleyicide değil **servis katmanında ve sorgunun kendisinde** yapılır:

1. Her servis metodu `UserScope` alır ve sorguyu **kapsama göre filtreleyerek** başlatır (`PetService.Visible`, `AppointmentService.Visible`). Üye yalnızca kendi hayvanlarını, veteriner kendi randevularını ve hastalarını, admin her şeyi görür. Id'ye göre arama bile bu filtreli sorgunun üzerinde yapılır.
   - **Veterinerin hastası:** kendisine alınmış `Bekliyor`, `Onaylandı` veya `Tamamlandı` durumunda randevusu olan hayvan. İptal edilen / reddedilen randevu hayvana erişim vermez. Veteriner hastasının bilgisini ve aşılarını görür, aşı kaydı ekleyip düzenleyebilir; hayvan sayfasında **sadece kendi randevularını ve muayene notlarını** görür (başka hekimin randevu ve notları gösterilmez). Bu kural MVC sayfalarında, REST API'de ve MCP'de aynıdır.
2. Kayıt kullanıcının kapsamında **değilse** sistem "yok" gibi davranır: **404 Not Found**. Böylece Id'nin var olup olmadığı bile sızmaz (403 olsaydı "bu kayıt var ama senin değil" bilgisi verilirdi).
3. Kayıt görünür ama işlem yetki dışıysa (ör. veteriner hastasının bilgisini düzenlemek istedi, veteriner üyenin randevusunu iptal etmek istedi) **403 Forbidden** döner.
4. Aynı servisler MVC sayfalarında, REST API'de ve MCP araçlarında kullanıldığı için üç yolun hiçbirinde ayrı bir yetki kodu yoktur; biri açık bırakılamaz.
5. Aşı, randevu oluşturma gibi dolaylı Id'ler de aynı filtreden geçer (başkasının hayvanına randevu veya aşı eklenemez; sonuç 404'tür).
6. API anahtarı da sahibine bağlıdır: anahtar o kullanıcının kimliği ve rolleriyle çalışır; bir kullanıcı başkasının anahtarını iptal edemez (404).

## İş Kuralları

### Randevu kuralları

Randevu oluşturma ve değiştirme tek yerde, `AppointmentService` içinde denetlenir (web formu, REST API ve MCP aynı kodu kullanır). Boş saat listesi de aynı kontrol fonksiyonuyla üretilir; yani ekranda görünen saat gerçekten alınabilir saattir.

1. Hayvan, kullanıcının görebildiği bir hayvan olmalı (değilse 404).
2. Klinik var olmalı; hizmet o klinikte verilmeli ve **aktif** olmalı; hekim o klinikte çalışmalı ve seçilen hizmeti **vermeli**.
3. Saat **gelecekte** olmalı ve **15 dakikalık ızgaraya** oturmalı (10:00, 10:15, 10:30 ...; saniye ve daha küçük birimler de sıfır olmalı).
4. Klinik o gün **açık** olmalı; başlangıç açılış-kapanış saatleri içinde olmalı; hizmet **kapanıştan önce bitmeli** (süre hizmetten gelir).
5. Hekimin o günkü **müsaitlik aralıklarından biri** randevu aralığını tamamen kapsamalı. Uç uca eklenmiş aralıklar tek aralık sayılır (ör. 10:00-12:00 ve 12:00-14:00 → 11:45'te başlayan 40 dakikalık hizmet alınabilir).
6. **Hekim çakışması:** aynı hekimin başka aktif randevusuyla süre bazlı çakışmamalı. İki aralık `[s1, e1)` ve `[s2, e2)` için `s1 < e2 && s2 < e1` ise çakışır; böylece 10:00-10:30 randevusunun yanına 10:30'da yeni randevu alınabilir ama 10:15'te alınamaz.
7. **Hayvan çakışması:** aynı hayvan aynı sürede başka bir hekimde de olsa iki yerde olamaz.
8. Sadece `Bekliyor` ve `Onaylandı` randevular saati kapatır; iptal / reddedilen / tamamlanan randevular yeni randevuyu engellemez.
9. Oluşturma / güncelleme bir **işlem (transaction)** içinde yapılır; hizmetin o anki süresi ve ücreti randevuya kopyalanır.
10. Ihlal durumunda kullanıcıya **Türkçe neden** gösterilir ("Vet. Hek. Kerem Aydoğan hekiminin 10:00-11:00 arasında başka bir randevusu var.").

### Randevu durum akışı

```mermaid
stateDiagram-v2
    [*] --> Bekliyor: Üye randevu alır
    Bekliyor --> Onaylandi: Hekim / admin onaylar
    Bekliyor --> Reddedildi: Hekim / admin reddeder (neden zorunlu)
    Bekliyor --> Iptal: Üye / admin iptal eder
    Onaylandi --> Iptal: Üye / admin iptal eder (saati gelmediyse)
    Onaylandi --> Tamamlandi: Hekim muayene notu girer (saati geldiyse)
    Bekliyor --> Bekliyor: Üye randevuyu değiştirir (yeniden onaya gider)
    Onaylandi --> Bekliyor: Üye randevuyu değiştirir (yeniden onaya gider)
```

- **Bekliyor:** yeni randevu. Onay için saati gelmemiş olmalı (saati geçmiş bekleyen randevu sadece reddedilebilir).
- **Onaylandı:** hekim onayladı. Başlama saati gelince hekim muayene notu girebilir.
- **Reddedildi:** hekim reddetti; red nedeni zorunludur (en fazla 500 karakter) ve üyeye gösterilir.
- **Tamamlandı:** muayene notu girildi. Sadece bu durumdaki randevuların ücreti **cirodan** sayılır. Not sonradan düzenlenebilir.
- **İptal:** üye (veya admin) iptal etti; başlama saati geçmiş randevu iptal edilemez.
- Üye randevuyu değiştirirse tüm kurallar yeniden denetlenir (randevunun kendisi çakışma hesabına katılmaz) ve randevu tekrar `Bekliyor` olur.

### Aşı durum kuralları

Aşı kaydının durumu `VaccinationStatusCalculator` ile hesaplanır (bugüne göre):

| Durum | Kural |
| --- | --- |
| **Yenilendi** | Aynı hayvanda aynı adlı aşının daha yeni tarihli kaydı var (eski kayıt artık takip gerektirmez). |
| **Tek doz** | Sonraki doz tarihi girilmemiş. |
| **Gecikti** | Sonraki doz tarihi geçmiş. |
| **Yaklaşıyor** | Sonraki doz tarihine en fazla 30 gün var. |
| **Planlandı** | Sonraki doz tarihi 30 günden uzakta. |

Ana sayfada ve "Aşı Takvimim" sayfasında önce geciken, sonra yaklaşan aşılar listelenir. Ek kurallar: aşının yapıldığı tarih gelecekte ve hayvanın doğum tarihinden önce olamaz; sonraki doz tarihi yapıldığı tarihten sonra olmalıdır (doğum tarihi de ilk aşı tarihinden sonraya alınamaz).

### Doğrulama (istemci + sunucu)

- **İstemci:** jQuery Validation / Unobtrusive; Türkçe hata mesajları. Özel kurallar (`NotInFuture`, `NotInPast`, `DateAfter`, `AllowedImage`) `wwwroot/js/validation-rules.js` ile tarayıcıya da tanıtılır; ondalık ayırıcı noktadır (4.25). jQuery Validation'ın HTML `min` / `max` / `step` özniteliklerinden ürettiği hazır kurallar da Türkçe mesaj verir; hazır `step` kuralı `type="time"` alanını desteklemediği için randevu saatindeki 15 dakika kontrolü bu dosyada yazılmıştır.
- **Sunucu:** aynı kurallar `ViewModels` üzerindeki öznitelikler (`[Required]`, `[StringLength]`, `[Range]`, `[EmailAddress]`, özel öznitelikler) ve servis katmanındaki iş kurallarıyla tekrar denetlenir; istemci doğrulaması atlansa bile veri bozulmaz. Tüm POST formlarında antiforgery (CSRF) belirteci zorunludur.
- **Fotoğraf yükleme:** en fazla 2 MB, boş dosya kabul edilmez; uzantı (jpg, jpeg, png, webp) **ve dosya imzası (magic bytes)** denetlenir; dosya rastgele GUID adıyla kaydedilir. 10 MB'ı aşan istekler Türkçe "Gönderilen dosya çok büyük" sayfasıyla reddedilir.
- **Hata sayfaları:** gövdesi boş 404 / 400 / 413 cevapları ve beklenmeyen hatalar Türkçe sayfayla gösterilir (`/api` ve `/mcp` kendi JSON hata gövdesini döndürür).
- **API:** doğrulama hataları `400` ve `{ "message": "...", "errors": { "alan": ["..."] } }` gövdesiyle döner.

## Kurulum ve Çalıştırma

Gereksinimler: [.NET 10 SDK](https://dotnet.microsoft.com/download). Veritabanı sunucusu gerekmez (SQLite dosyası otomatik oluşur).

```bash
git clone https://github.com/adembtr/VeterinerTakip
cd VeterinerTakip                 # depo kökü
dotnet tool restore               # dotnet-ef 10.0.15 (yerel araç)
cd VeterinerTakip                 # proje klasörü
dotnet run --launch-profile http
```

Uygulama **http://localhost:5228** adresinde açılır (`--launch-profile https` ile https://localhost:7249). `--launch-profile https` ilk kullanımda geliştirme sertifikası ister: `dotnet dev-certs https --trust`. Profil kullanmadan da çalışır: `dotnet run --no-launch-profile --urls http://localhost:5228` (Production ortamı; derleme anında üretilen stil dosyası da sunulur).

- **Migration otomatiktir:** uygulama başlarken `Database.Migrate()` çalışır; `veterinertakip.db` yoksa oluşturulur ve tablolar kurulur. Elle çalıştırmak istenirse: `dotnet ef database update`.
- **Örnek veri otomatik eklenir (seed):** roller, yönetici hesabı, 2 klinik (çalışma saatleri), 11 hizmet, 5 uzmanlık alanı, 4 hekim (giriş hesaplarıyla, müsaitlikleriyle), 2 üye, 3 evcil hayvan, 4 aşı kaydı ve her durumda randevular. Seed tekrar çalıştırılsa kayıtları çoğaltmaz.
- Sıfırdan başlamak için `veterinertakip.db*` dosyalarını silip uygulamayı yeniden çalıştırmak yeterlidir.
- Yönetici hesabı `appsettings.json` içindeki `Seed:AdminEmail` / `Seed:AdminPassword` değerlerinden oluşturulur (aşağıdaki öğrenci numarası yer tutucudur, teslimde kendi numaranla değiştirilir).

### Demo hesapları

| Rol | E-posta | Şifre | Not |
| --- | --- | --- | --- |
| Admin | `b241210051@sakarya.edu.tr` | `sau` | `Seed:AdminEmail` değeri; yönetim paneli `/Admin` |
| Veteriner | `kerem.aydogan@example.com` | `hekim2026` | Serdivan Dostlar Veteriner Kliniği (cerrahi) |
| Veteriner | `selin.karatas@example.com` | `hekim2026` | Serdivan Dostlar Veteriner Kliniği (dermatoloji) |
| Veteriner | `oguz.tekin@example.com` | `hekim2026` | Sapanca Göl Hayvan Hastanesi |
| Veteriner | `defne.ural@example.com` | `hekim2026` | Sapanca Göl Hayvan Hastanesi |
| Üye | `ece.bozkurt@example.com` | `sahip2026` | Pamuk (kedi) ve Fındık (köpek, Beagle) sahibi |
| Üye | `tolga.erdem@example.com` | `sahip2026` | Cıvıl (kanarya) sahibi |

> Bu hesaplar sadece geliştirme / demo içindir; gerçek bir ortamda şifreler değiştirilmelidir. API anahtarları depoda saklanmaz, her kullanıcı kendi profilinden üretir.

## Testler

`VeterinerTakip.Tests` projesi (xUnit) randevu kurallarını, yetki kapsamını, yönetim listelerinin sayfalama / sıralamasını, hekim haftalık takvimini, hizmetlere göre aylık rapor özetini, raporların CSV çıktısını ve hayvan kilo geçmişini servisler (`AppointmentService`, `PetService`, `VaccinationService`, `UserAdminService`, `ReportService`) üzerinden doğrudan test eder; denetleyiciler de aynı servisleri çağırır. Her test, uygulamanın gerçek `ApplicationDbContext`'i ile **bellek içi SQLite** (`DataSource=:memory:`) veritabanı kurar ve sadece ihtiyacı olan kayıtları ekler (1 klinik, 1 hizmet, 2 hekim, 2 üye, 3 hayvan; sayfalama testlerinde ayrıca 45 randevu ve 50 kullanıcı). Gerçek veritabanı dosyasına dokunulmaz.

Test edilen kurallar:

- **Geçerli randevu** kabul edilir; durumu `Bekliyor`, süre ve ücret hizmetten kopyalanır.
- **Çakışma (süre dikkate alınarak):** uç uca randevular (ör. 10:00-10:30 ile 10:30-11:00) serbest, gerçekten üst üste binenler reddedilir; mevcut randevunun süresi de hesaba katılır. `Bekliyor` ve `Onaylandı` saati kapatır, `İptal` ve `Reddedildi` kapatmaz. Aynı hayvan aynı saatte başka hekimde de randevu alamaz.
- **Klinik çalışma saatleri:** açılıştan önce veya kapanışta başlayan, kapanıştan sonra biten randevu ve kapalı gün reddedilir; tam kapanışta biten kabul edilir.
- **Hekim müsaitliği:** hekimin çalışmadığı gün ve müsaitlik aralığına sığmayan saat (öğle arası, araya taşan randevu) reddedilir.
- **15 dakikalık ızgara:** 10:05, 10:20, saniyeli veya milisaniyeli başlangıçlar reddedilir.
- **Geçmiş saat** reddedilir. Servis `DateTime.Now` kullandığı için testler 7-13 gün sonrasındaki günlere randevu ister.
- **Yetki kapsamı (`AuthorizationScopeTests`):** bir üye başka üyenin hayvanını, aşılarını ve randevularını göremez, değiştiremez, silemez / iptal edemez ve onun hayvanına randevu alamaz (sonuç "bulunamadı"); kendi kayıtlarında hepsini yapabilir.
- **Hekim kapsamı:** hekim sadece kendi randevularını görür, onaylar, reddeder ve muayene notuyla tamamlar; başka hekimin randevusu "bulunamadı" döner. Hastasının bilgisini salt okunur görür (düzenleme / silme yasak), aşı ekleyebilir; iptal edilmiş veya reddedilmiş randevu hayvana erişim vermez.
- **Sayfalama ve sıralama (`PagingAndSortingTests`):** admin randevu ve kullanıcı listelerinde sayfa başına 20 kayıt, toplam sayı, sayfalar arasında kayıt tekrarı / kaybı olmaması, sıralama (tarih, durum, hekim, sahip / ad, e-posta, rol, kayıt tarihi; artan / azalan), filtre ile sayfalamanın birlikte çalışması ve geçersiz sıralama anahtarının / sayfanın varsayılana düşmesi.
- **Hekim haftalık takvimi (`VetWeekTests`):** takvim sadece giriş yapan hekimin kendi randevularını getirir (başka hekimin ve kendi hayvanının başka hekimdeki randevusu gelmez; iptal / reddedilenler çizilmez); hafta Pazartesi 00:00 ile sonraki Pazartesi 00:00 arasıdır (sınırdaki randevular dahil / hariç); boş veya geçersiz `week` değeri içinde bulunulan haftaya düşer; ardışık boş 15 dakikalık dilimler tek dar satıra sıkışır, randevular süresi kadar satır kaplayan tek blok olur.
- **Hizmetlere göre aylık özet (`MonthlyServiceReportTests`):** yönetim panelindeki aylık özet kartının kullandığı `ReportService.ByServiceForMonthAsync` ve `ResolveMonthStart` metotları; ay sınırları (ayın 1'i 00:00 dahil, sonraki ayın 1'i 00:00 hariç, artık yıl Şubat sonu), mevcut API raporuyla aynı durum kuralları (tüm durumlar randevu sayısına girer, ciro yalnızca `Tamamlandı` randevulardan toplanır), hizmet bazında ve genel toplamlar, boş ayda sıfır toplam / boş liste ve boş ya da geçersiz `month` değerinin içinde bulunulan aya düşmesi.
- **Rapor CSV çıktısı (`ReportCsvWriterTests`):** yönetim panelindeki "Hizmet CSV" ve "Hekim CSV" indirmelerinin kullandığı `ReportCsvWriter`; dosyanın UTF-8 BOM ile başlaması, Türkçe başlık satırı, `;` ayraç, ondalık virgül (1234,50), `;` / `"` / satır sonu içeren değerlerin tırnaklanması, `=`, `+`, `-`, `@` ile başlayan hücrelerin formül olarak çalışmaması (CSV enjeksiyonu), en alttaki toplam satırı, boş raporda yalnızca başlık, dosya adı (`hizmet-raporu-2026-12.csv`) ve gerçek servis verisiyle seçilen ayın dışındaki randevuların dosyaya girmemesi.
- **Kilo geçmişi (`WeightHistoryTests`):** hayvan detayındaki kilo geçmişi tablosunun kullandığı `WeightHistory.Build`; yalnızca kilo ölçülmüş muayene notlarının alınması, en yeni ölçümün üstte olması, değişimin bir önceki ölçüme göre hesaplanması (aradaki kilosu girilmemiş muayene farkı bozmaz), ilk ölçümde değişim olmaması, aynı kiloda 0 değişim ve aynı saatteki kayıtların sırası.

Çalıştırma (depo kökünde):

```bash
dotnet test
```

## Arayüz

- **Uygulama düzeni (giriş yapan kullanıcı):** solda sabit, koyu renkli kenar çubuğu. Bağlantılar role göre gruplanır (Genel, Dostlarım, Hekim, Yönetim), her bağlantıda simge vardır ve açık sayfa vurgulanır. Altta kullanıcı kutusu bulunur (baş harf avatarı, ad, rol, Profilim, Çıkış). İçerik alanının üstündeki ince çubukta sayfa başlığı, içerik yolu (breadcrumb), sayfa eylemleri, üye için "Randevu Al" ve tema düğmesi yer alır. Telefonda kenar çubuğu, menü düğmesiyle açılan yan panele (offcanvas) dönüşür. Yönetim paneli de aynı düzeni kullanır; yönetim bağlantıları kenar çubuğundadır.
- **Ziyaretçi düzeni:** açılır menüsü olmayan üst başlık ve çok sütunlu alt bilgi. Açılış sayfasında şunlar vardır:
  - bölünmüş giriş alanı ve "hekim bul" formu (klinik + uzmanlık alanı seçilir, mevcut hekim listesi filtresine gider);
  - "3 adımda randevu" şeridi;
  - klinik kartları.
  Giriş ve kayıt sayfaları bölünmüş ekrandır: bir yanda renkli çizim paneli, diğer yanda form.
- **Renkler:** mürdüm (plum) kenar çubuğu, mercan ve kehribar vurgu, sıcak kırık beyaz zemin. Hepsi `wwwroot/css/site.css` başında CSS değişkeni olarak tek yerde tanımlıdır.
- **Tema:** açık ve koyu tema (Bootstrap 5.3 `data-bs-theme`). Seçim tarayıcıda (localStorage) saklanır. `<head>` içindeki küçük betik temayı CSS'ten önce uyguladığı için sayfa yanlış renkte yanıp sönmez. İlk ziyarette işletim sisteminin tercihi kullanılır.
- **Ortak parçalar:**
  - `_PageHeader`: başlık, içerik yolu, eylemler.
  - `_StatusBadge`: randevu durumu, renkli nokta + yazı.
  - `_EmptyState`: boş liste için simge + açıklama + eylem.
  - `<vt-icon>`: simge etiketi.

  Listeler masaüstünde tablo (avatar sütunu, durum rozetleri), telefonda kart görünümündedir. Durum filtreleri sekme (pill) biçimindedir. Formlar bölümlüdür (bölüm başlığı, masaüstünde iki sütun, kayan etiketler).
- **Simgeler:** [Lucide](https://lucide.dev) v1.89.0. ISC lisanslıdır; bir kısmı Feather projesinden türetilmiştir (MIT). Simgeler `wwwroot/img/icons.svg` içinde yerel bir SVG sprite olarak durur (CDN yok); lisans metni dosyanın başındadır. Emoji sadece içerik olarak kullanılır (hayvan türü).

## Ekran Görüntüleri

Görüntüler `docs/screenshots/` klasöründedir: örnek verilerle, 1366×768 tarayıcı penceresi. İstisnalar: 09 1366×900, 17 1366×1400, 20 ise 390 piksel genişliğinde telefon görünümüdür.

### Herkese açık sayfalar

![Ana sayfa](docs/screenshots/01_anasayfa.png)
*Ziyaretçi açılış sayfası: bölünmüş giriş alanı, "hekim bul" formu (klinik + uzmanlık alanı), klinik / hekim / hizmet sayıları.*

![Kayıt formu doğrulama hataları](docs/screenshots/02_kayit_dogrulama_hatalari.png)
*Üye ol formu: istemci tarafı doğrulama hataları (zorunlu alan, e-posta biçimi, şifre uzunluğu, şifre eşleşmesi).*

![Giriş](docs/screenshots/03_giris.png)
*Giriş sayfası: bölünmüş ekran (solda çizim paneli, sağda form).*

![Klinikler](docs/screenshots/04_klinikler.png)
*Klinik listesi: klinik kartları (adres, telefon, hizmetler, hekim sayısı).*

![Hekimler ve filtre](docs/screenshots/05_hekimler_filtre.png)
*Veteriner hekim listesi; klinik, uzmanlık ve hizmete göre filtre (burada klinik filtresi).*

### Üye

![Üye ana sayfası](docs/screenshots/06_uye_ana_sayfa.png)
*Üye ana sayfası: sıradaki randevu kartı, diğer yaklaşan randevular, evcil hayvan şeridi, yaklaşan / geciken aşılar zaman çizelgesi.*

![Evcil hayvanlarım](docs/screenshots/07_hayvanlarim.png)
*Evcil hayvan listesi: avatar sütunlu tablo, isim ve tür filtresi.*

![Hayvan detayı ve aşılar](docs/screenshots/08_hayvan_detay_asilar.png)
*Hayvan detayı: aşı geçmişi (Yaklaşıyor / Gecikti rozetleri), randevular ve muayene notları.*

![Randevu formu ve boş saat butonları](docs/screenshots/09_randevu_formu_saat_butonlari.png)
*Randevu formu: klinik → hizmet → tarih seçilince hekim hekim boş saat butonları `/api/availability` ucundan gelir.*

![Randevu çakışma mesajı](docs/screenshots/10_randevu_cakisma_mesaji.png)
*Çakışan saat seçilince kuralın nedeni Türkçe olarak gösterilir.*

![Randevularım](docs/screenshots/11_randevularim.png)
*Randevularım: durum sekmeleri, tarih filtresi ve noktalı durum rozetleri.*

### Veteriner

![Hekim paneli](docs/screenshots/12_veteriner_paneli_bekleyen.png)
*Hekim paneli: sayı kutucukları, bugünün gündemi (zaman çizelgesi) ve onay bekleyen randevularda Onayla / Reddet düğmeleri.*

![Red nedeni](docs/screenshots/12b_veteriner_red_nedeni.png)
*Reddet düğmesi: red nedeni zorunludur, hayvan sahibine randevu detayında gösterilir.*

![Muayene notu](docs/screenshots/13_muayene_notu_formu.png)
*Muayene notu formu (teşhis, tedavi, not, ölçülen kilo).*

### Admin

![Yönetim paneli](docs/screenshots/14_admin_panel.png)
*Yönetim paneli özeti: simgeli sayı kutucukları ve hızlı işlemler; yönetim bağlantıları kenar çubuğunda.*

![Klinik çalışma saatleri](docs/screenshots/15_admin_klinik_calisma_saatleri.png)
*Kliniğin haftalık çalışma saatleri (gün gün açık / kapalı).*

![Veteriner hekim formu](docs/screenshots/16_admin_hekim_formu.png)
*Veteriner hekim düzenleme: bölümlü form, uzmanlık alanları ve verebildiği hizmetler.*

### Hesap ve yetki

![API / MCP anahtarları](docs/screenshots/17_profil_api_mcp_anahtarlari.png)
*Profil sayfasında API / MCP anahtarlarım: anahtar sadece oluşturulduğunda bir kez gösterilir (görüntüde değeri gizlenmiştir), listede ad, oluşturulma, son kullanım ve durum vardır.*

![Erişim engellendi](docs/screenshots/18_erisim_engellendi.png)
*Yetkisiz sayfa (üye `/Admin` adresini açmaya çalıştı): erişim engellendi sayfası (HTTP 403).*

### Tema ve mobil görünüm

![Koyu tema](docs/screenshots/19_karanlik_tema.png)
*Koyu tema (üst çubuktaki ay / güneş düğmesi; seçim tarayıcıda saklanır).*

![Mobil menü](docs/screenshots/20_mobil_menu.png)
*Telefon görünümü (390 piksel): kenar çubuğu menü düğmesiyle açılan yan panel olarak.*

MCP istemcisi ekran görüntüleri [MCP Sunucusu](#mcp-sunucusu) bölümündedir.

## REST API

Tüm uçlar `/api` altındadır; istek ve cevaplar JSON'dur (alan adları camelCase, durumlar metin: `"Bekliyor"`). API sadece **DTO** döndürür (varlık nesnesi, kimlik bilgisi sızmaz). Hata gövdesi her yerde aynıdır:

```json
{ "message": "Gönderilen veriler geçersiz.", "errors": { "name": ["Adı alanı zorunludur."] } }
```

`errors` sadece alan hatası varsa bulunur. Tarih parametreleri **yyyy-MM-dd** biçimindedir (belirsiz `09.12.2026` gibi değerler 400 döner).

### Kimlik doğrulama

İki yol vardır ve ikisi de aynı yetki kurallarına tabidir:

1. **Çerez:** tarayıcıda giriş yapmış kullanıcı (web arayüzünün kendi çağrıları).
2. **Bearer anahtarı:** `Authorization: Bearer vt_...` başlığı. Anahtar, **Profilim → API / MCP anahtarlarım** bölümünden oluşturulur (`vt_` önekli, 256 bit rastgele); sadece bir kez gösterilir, iptal edilebilir. Geçersiz veya iptal edilmiş anahtar, herkese açık uçta bile **401** alır.

`/api` ve `/mcp` adreslerinde oturum yoksa giriş sayfasına **yönlendirme yapılmaz**; 401 / 403 ve JSON gövde döner.

### Uç noktalar

| Metot | Yol | Açıklama | Yetki |
| --- | --- | --- | --- |
| GET | `/api/clinics` | Klinik listesi (aktif hizmet ve hekim sayısıyla) | Herkes |
| GET | `/api/clinics/{id}` | Klinik detayı: çalışma saatleri, aktif hizmetler, hekimler | Herkes |
| GET | `/api/services?clinicId=&active=` | Hizmet listesi (klinik / aktiflik filtresi) | Herkes |
| GET | `/api/services/{id}` | Hizmet detayı | Herkes |
| GET | `/api/veterinarians?clinicId=&specialtyId=&serviceId=` | Hekim listesi (klinik, uzmanlık, hizmet filtresi) | Herkes |
| GET | `/api/veterinarians/{id}` | Hekim detayı: uzmanlıklar, hizmetler, haftalık müsaitlik | Herkes |
| GET | `/api/availability?serviceId=&date=&clinicId=&vetId=` | Seçilen gün için hekim hekim boş başlangıç saatleri | Herkes |
| GET | `/api/pets?species=&name=` | Kullanıcının görebildiği evcil hayvanlar | Giriş |
| GET | `/api/pets/{id}` | Evcil hayvan detayı | Giriş (kapsam dışı: 404) |
| POST | `/api/pets` | Yeni evcil hayvan (201 + `Location`) | Üye, Admin |
| PUT | `/api/pets/{id}` | Evcil hayvanı güncelle (204) | Sahibi, Admin |
| DELETE | `/api/pets/{id}` | Evcil hayvanı sil (204; aktif randevu / muayene geçmişi varsa 409) | Sahibi, Admin |
| GET | `/api/pets/{id}/vaccinations` | Aşı geçmişi + yaklaşan / geciken dozlar (durumlarıyla) | Giriş |
| GET | `/api/appointments?status=&from=&to=&petId=&vetId=` | Randevu listesi (kapsama göre) | Giriş |
| GET | `/api/appointments/{id}` | Randevu detayı | Giriş (kapsam dışı: 404) |
| POST | `/api/appointments` | Randevu oluştur (durum `Bekliyor`, 201 + `Location`) | Üye, Admin |
| POST | `/api/appointments/{id}/approve` | Randevuyu onayla | Veteriner (kendi), Admin |
| POST | `/api/appointments/{id}/reject` | Randevuyu reddet, gövde: `{ "reason": "..." }` | Veteriner (kendi), Admin |
| POST | `/api/appointments/{id}/cancel` | Randevuyu iptal et | Sahibi, Admin |
| GET | `/api/reports/services?from=&to=` | Hizmet türüne göre randevu sayısı ve ciro (sadece `Tamamlandı`) | Admin |
| GET | `/api/reports/veterinarians?from=&to=` | Hekime göre randevu sayısı ve ciro | Admin |
| GET | `/api/reports/monthly?year=` | Aylık randevu sayısı ve ciro | Admin |

Filtreler LINQ ile veritabanında uygulanır; raporlar `GroupBy` / `Sum` ile SQL'de hesaplanır.

### Durum kodları

| Kod | Ne zaman |
| --- | --- |
| **200 OK** | Başarılı okuma veya güncel kaydı döndüren işlem (onay, red, iptal). |
| **201 Created** | Kayıt oluşturuldu (hayvan, randevu); `Location` başlığı yeni kaydın adresidir. |
| **204 No Content** | Başarılı `PUT` / `DELETE` (döndürülecek veri yok). |
| **400 Bad Request** | Girdi hatalı: eksik / geçersiz alan, bozuk JSON, tarih biçimi, geçmiş saat, 15 dakikalık ızgaraya uymayan saat. `errors` alan alan açıklar. |
| **401 Unauthorized** | Oturum veya anahtar yok; anahtar bilinmiyor / iptal edilmiş. `WWW-Authenticate: Bearer`. |
| **403 Forbidden** | Giriş var ama rol / kural izin vermiyor (üye → rapor, veteriner → hayvan ekleme, veteriner → hastasının bilgisini düzenleme). |
| **404 Not Found** | Kayıt yok **veya kullanıcının kapsamı dışında** (başkasının hayvanı / randevusu). Var olup olmadığı belli edilmez. |
| **409 Conflict** | İstek geçerli ama mevcut verilerle çelişiyor: hekim / hayvan çakışması, klinik kapalı, hekim o gün çalışmıyor, durumu uygun olmayan randevuya işlem, randevusu olan hayvanı silme. Mesajda neden yazar. |
| **415** | İçerik türü JSON değil. |

**Kontrol sırası:** gövdeli yazma uçlarında önce yetki, sonra gövde kontrol edilir. Kaydı göremeyen kullanıcı gövde hatalı olsa bile **404**, görüp de işlem yetkisi olmayan **403** alır (ör. hastasının bilgisini `PUT /api/pets/{id}` ile değiştirmek isteyen veteriner 403, kendisine alınmamış randevuyu `POST /api/appointments/{id}/reject` ile reddetmek isteyen veteriner 404); **400** sadece işlemi yapmaya yetkili kullanıcıya döner. Böylece yetkisiz istekler doğrulama mesajlarından bilgi edinemez.

### Örnek istek ve cevaplar

Aşağıdaki örnekler çalışan uygulamadan alınmıştır (anahtarlar `$TOKEN_...` ile gizlenmiştir; uzun cevaplar kısaltılmıştır).

**1) Boş saatler (herkese açık)**

```bash
curl "http://localhost:5228/api/availability?serviceId=1&date=2026-12-09"
```

```json
{
  "serviceId": 1,
  "serviceName": "Genel Muayene",
  "durationMinutes": 30,
  "date": "2026-12-09",
  "veterinarians": [
    {
      "veterinarianId": 1,
      "veterinarianName": "Vet. Hek. Kerem Aydoğan",
      "clinicId": 1,
      "clinicName": "Serdivan Dostlar Veteriner Kliniği",
      "times": ["09:00", "09:15", "09:30", "09:45", "10:00", "10:15", "..."]
    }
  ]
}
```

**2) Aşı geçmişi ve yaklaşan dozlar (üye anahtarıyla) → 200**

```bash
curl -H "Authorization: Bearer $TOKEN_UYE_A" http://localhost:5228/api/pets/1/vaccinations
```

```json
{
  "petId": 1,
  "petName": "Pamuk",
  "history": [
    { "id": 4, "vaccineName": "Kuduz Aşısı", "dateGiven": "2025-12-27", "nextDueDate": "2026-12-27",
      "notes": null, "status": "Yaklasiyor", "statusText": "Yaklaşıyor", "daysUntilDue": 20 },
    { "id": 3, "vaccineName": "Karma Aşı (Kedi)", "dateGiven": "2025-11-02", "nextDueDate": "2026-11-02",
      "notes": "Yıllık tekrar dozu gecikti.", "status": "Gecikti", "statusText": "Gecikti", "daysUntilDue": -35 }
  ],
  "upcoming": [ "... (gecikmiş ve yaklaşan dozlar, tarihe göre)" ]
}
```

**3) Randevu oluşturma → 201 Created**

```bash
curl -i -X POST http://localhost:5228/api/appointments \
  -H "Authorization: Bearer $TOKEN_UYE_A" -H "Content-Type: application/json" \
  -d '{"petId":1,"serviceId":1,"veterinarianId":1,"startTime":"2026-12-09T10:00:00","ownerNote":"API testi"}'
```

```http
HTTP/1.1 201 Created
Location: http://localhost:5228/api/appointments/7
```

```json
{
  "id": 7, "status": "Bekliyor", "statusText": "Bekliyor",
  "startTime": "2026-12-09T10:00:00", "endTime": "2026-12-09T10:30:00",
  "durationMinutes": 30, "price": 450,
  "petId": 1, "petName": "Pamuk", "ownerName": "Ece Bozkurt",
  "serviceName": "Genel Muayene", "veterinarianName": "Vet. Hek. Kerem Aydoğan", "clinicName": "Serdivan Dostlar Veteriner Kliniği",
  "ownerNote": "API testi", "rejectReason": null, "examNote": null,
  "permissions": { "canCancel": true, "canApprove": false, "canReject": false }
}
```

**4) Çakışan saat → 409 Conflict (nedeniyle)**

```bash
curl -i -X POST http://localhost:5228/api/appointments \
  -H "Authorization: Bearer $TOKEN_UYE_A" -H "Content-Type: application/json" \
  -d '{"petId":2,"serviceId":1,"veterinarianId":1,"startTime":"2026-12-09T10:15:00"}'
```

```json
{ "message": "Vet. Hek. Kerem Aydoğan hekiminin 10:00-10:30 arasında başka bir randevusu var." }
```

**5) Hatalı alanlar → 400 Bad Request**

```bash
curl -i -X POST http://localhost:5228/api/pets \
  -H "Authorization: Bearer $TOKEN_UYE_A" -H "Content-Type: application/json" \
  -d '{"name":"","species":"Kedi","birthDate":"2030-01-01","weightKg":0}'
```

```json
{
  "message": "Gönderilen veriler geçersiz.",
  "errors": {
    "name": ["Adı alanı zorunludur."],
    "weightKg": ["Kilo (kg) 0.01 ile 1000 kg arasında olmalıdır."],
    "birthDate": ["Doğum Tarihi gelecekte olamaz."]
  }
}
```

**6) Başkasının kaydı → 404 (IDOR koruması), anahtarsız → 401**

```bash
# Üye B (Tolga), Üye A'nın (Ece) hayvanını istiyor
curl -i -H "Authorization: Bearer $TOKEN_UYE_B" http://localhost:5228/api/pets/1
```

```json
{ "message": "Evcil hayvan bulunamadı." }
```

```bash
curl -i http://localhost:5228/api/pets
```

```http
HTTP/1.1 401 Unauthorized
WWW-Authenticate: Bearer
```

```json
{ "message": "Bu işlem için giriş yapmanız veya API anahtarı (Bearer token) göndermeniz gerekli." }
```

**7) Admin raporu (hizmete göre sayı ve ciro; ciro sadece `Tamamlandı`)**

```bash
curl -H "Authorization: Bearer $TOKEN_ADMIN" http://localhost:5228/api/reports/services
# tarih aralığı için: ...?from=2026-01-01&to=2026-12-31
```

```json
{
  "from": null, "to": null, "totalAppointments": 7, "totalRevenue": 450,
  "rows": [
    { "serviceId": 1, "serviceName": "Genel Muayene", "clinicName": "Serdivan Dostlar Veteriner Kliniği",
      "appointmentCount": 2, "completedCount": 1, "cancelledOrRejectedCount": 1, "revenue": 450 }
  ]
}
```

### Bearer anahtarıyla curl

```bash
# 1) Profilim sayfasından anahtar üret ve kopyala, sonra:
export TOKEN="vt_...kopyaladığın anahtar..."

# 2) Kendi evcil hayvanların
curl -H "Authorization: Bearer $TOKEN" http://localhost:5228/api/pets

# 3) Randevularım (sadece bekleyenler)
curl -H "Authorization: Bearer $TOKEN" "http://localhost:5228/api/appointments?status=Bekliyor"
```

## MCP Sunucusu

**MCP (Model Context Protocol)**, yapay zekâ asistanlarının (VS Code'da GitHub Copilot, Cursor vb.) dış sistemlerdeki araçları standart bir biçimde çağırmasını sağlayan açık bir protokoldür. Bu projede MCP sunucusu, kullanıcının asistanına "Pamuk'un aşıları ne zaman?", "Cuma günü boş muayene saati var mı?", "Pamuk için yarın 14:00'e randevu al" gibi işleri yaptırabilmesi için araçlar sunar.

- **Adres:** `http://localhost:5228/mcp` (Streamable HTTP, `ModelContextProtocol.AspNetCore` SDK'sı, durumsuz mod).
- **Kimlik doğrulama:** `Authorization: Bearer vt_...` — Profilim sayfasından üretilen **kişisel API anahtarı**. Anahtarsız veya çerezle yapılan istek **401** alır.
- **Kapsam:** araçlar anahtarın sahibi adına çalışır ve REST API / web sitesiyle **aynı servisleri** çağırır; üye yalnızca kendi hayvanını ve randevusunu görür. Başka birinin hayvan adı, hayvan Id'si veya randevu Id'si verilse "bulunamadı" döner.
- **Hata biçimi:** araç hataları istisna değil, `isError: true` taşıyan Türkçe sonuçtur: `{ "hata": "...", "ayrinti": { ... } }`.

### İstemci ayarı

Önce uygulamayı çalıştırın, Profilim → "API / MCP anahtarlarım" bölümünden bir anahtar üretin (örn. "VS Code") ve anahtarı kopyalayın.

**VS Code** (`.vscode/mcp.json`; anahtar soru olarak istenir, dosyaya yazılmaz):

```json
{
  "inputs": [
    { "type": "promptString", "id": "vt-token", "description": "VetTakip API anahtarı (vt_...)", "password": true }
  ],
  "servers": {
    "veteriner-takip": {
      "type": "http",
      "url": "http://localhost:5228/mcp",
      "headers": { "Authorization": "Bearer ${input:vt-token}" }
    }
  }
}
```

**MCP Inspector** (geliştirici aracı; bu belgedeki görüntüler onunla alınmıştır):

```bash
npx @modelcontextprotocol/inspector
```

Açılan web arayüzünde *Add Servers → Add manually*; Transport `streamable-http`, URL `http://localhost:5228/mcp`; sunucunun *Settings → Custom Headers* bölümüne `Authorization: Bearer <anahtar>` eklenip bağlanılır. Aşağıdaki görüntüler bu şekilde alınmıştır.

### Araçlar

| Araç | Parametreler | Tür | Açıklama |
| --- | --- | --- | --- |
| `klinikler` | – | Okuma | Klinikleri listeler (id, ad, adres, telefon, aktif hizmet ve hekim sayısı). |
| `hizmetler` | `klinikId?` | Okuma | Randevu alınabilen aktif hizmetleri listeler (süre, ücret). |
| `uygun_saatler` | `hizmetId`, `tarih` (yyyy-MM-dd), `klinikId?` | Okuma | Hizmet için o günün boş randevu saatlerini hekim hekim verir (15 dk aralık). |
| `hayvanlarim` | – | Okuma | Kullanıcının evcil hayvanlarını listeler. |
| `asi_takvimi` | `hayvanAdi` (ad veya id) | Okuma | Hayvanın aşı geçmişini ve yaklaşan / geciken dozlarını durumlarıyla verir. |
| `randevularim` | `durum?` (Bekliyor, Onaylandı, Reddedildi, Tamamlandı, İptal) | Okuma | Kullanıcının randevularını listeler. |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarihSaat` (yyyy-MM-dd HH:mm), `not?` | **Yazma** | Randevu talebi oluşturur (`Bekliyor`). Çakışırsa nedeni ve aynı hekimin yakın boş saatlerini döndürür. |
| `randevu_iptal` | `randevuId` | **Yazma** (yıkıcı) | Kullanıcının randevusunu iptal eder. |

Okuma araçları MCP'de `readOnlyHint` ile işaretlidir (istemciler onay istemeden çağırabilir); yazma araçları işaretli değildir, `randevu_iptal` ayrıca `destructiveHint` taşır. Aynı adda iki hayvan varsa araç adayları id'leriyle listeler ve id ile tekrar sormayı ister.

### Örnek çağrılar

JSON-RPC ile (anahtar `$TOKEN` ile gizlenmiştir; `Accept` başlığında hem `application/json` hem `text/event-stream` bulunmalıdır):

```bash
curl -s http://localhost:5228/mcp \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" -H "Accept: application/json, text/event-stream" \
  -d '{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"asi_takvimi","arguments":{"hayvanAdi":"Pamuk"}}}'
```

**`tools/call` → `randevu_olustur` (başarılı)**

```json
{
  "mesaj": "Randevu talebiniz alındı. Durum: Bekliyor (hekim onayı bekleniyor).",
  "randevu": { "id": 7, "status": "Bekliyor", "startTime": "2026-12-14T14:00:00", "petName": "Pamuk",
               "serviceName": "Genel Muayene", "veterinarianName": "Vet. Hek. Kerem Aydoğan", "price": 450 }
}
```

**`randevu_olustur` (çakışma; `isError: true`) → neden + yakın boş saatler**

```json
{
  "hata": "Vet. Hek. Kerem Aydoğan hekiminin 14:00-14:30 arasında başka bir randevusu var.",
  "ayrinti": {
    "neden": "Vet. Hek. Kerem Aydoğan hekiminin 14:00-14:30 arasında başka bir randevusu var.",
    "yakinBosSaatler": ["2026-12-09 12:30", "2026-12-09 14:30", "2026-12-09 14:45", "2026-12-09 15:00"],
    "ipucu": "Bu saatlerden biriyle tekrar deneyebilirsiniz."
  }
}
```

**Kapsam: Üye B, Üye A'nın hayvanını göremez**

```json
{ "hata": "\"Pamuk\" adında evcil hayvanınız bulunamadı.", "ayrinti": { "hayvanlariniz": [ { "id": 3, "name": "Cıvıl", "species": "Kanarya" } ] } }
```

Tüm çağrıların (initialize, tools/list, her araç, hata ve yetki durumları) ham kaydı geliştirme günlüğündedir.

### MCP Inspector ekran görüntüleri

MCP Inspector, üye anahtarıyla gerçek uygulamaya bağlanmıştır (anahtar görüntüde yoktur; demo anahtarı sonradan iptal edilmiştir).

![MCP Inspector: asi_takvimi](docs/screenshots/mcp_inspector_asi_takvimi.png)
*Inspector → Tools: sekiz araç listelenir, okuma araçları `READ-ONLY` rozetiyle gelir. `asi_takvimi` aracı `hayvanAdi = Pamuk` ile çağrıldı; Results panelinde aşı geçmişi ve durumlar görünür.*

![MCP Inspector: randevu_olustur](docs/screenshots/mcp_inspector_randevu_olustur.png)
*`randevu_olustur` (yazma aracı) JSON argümanlarıyla çağrıldı; randevu `Bekliyor` durumunda oluşturuldu.*

![MCP Inspector: randevu çakışması](docs/screenshots/mcp_inspector_randevu_cakisma.png)
*Aynı çağrı tekrarlanınca araç hata sonucu döndürür: çakışma nedeni ve aynı hekimin yakın boş saatleri.*

> Not: Inspector, isteğe bağlı parametrelerin şemadaki `"type": ["integer", "null"]` biçimi için "schema portability" uyarısı (0 hata, 1 uyarı) gösterir. Bu geçerli bir JSON Schema'dır; yalnızca bazı model sağlayıcılar `nullable` biçimini tercih eder.

## Sunum için notlar

Yaklaşık 10 dakikalık canlı gösterim için önerilen sıra (uygulama `dotnet run --launch-profile http`, http://localhost:5228; hesaplar [Demo hesapları](#demo-hesapları) tablosunda):

1. **Ziyaretçi (1 dk):** ana sayfa, klinikler, hizmetler (süre / ücret), hekim listesinde uzmanlık ve klinik filtresi. Açık / koyu tema düğmesi.
2. **Üye: Ece (3 dk):** evcil hayvanlar → Fındık detayı (aşı durumu renkleri, kilo geçmişi tablosu). Randevu al: klinik → hizmet → hekim → boş saat. Dolu saatin listede çıkmadığını ve 15 dakikalık ızgarayı göster; randevu "Bekliyor" olarak oluşur.
3. **Yetki (1 dk):** Ece'nin hayvan adresini Tolga ile açmayı dene: sayfa "bulunamadı" döner (IDOR koruması, servis katmanında `UserScope`).
4. **Veteriner: Kerem (2 dk):** bekleyen randevuyu onayla / gerekçeyle reddet, haftalık takvim (önceki / sonraki hafta), tamamlanan randevuya muayene notu ve kilo gir.
5. **Admin (2 dk):** yönetim paneli aylık özet (ay seçici, toplam satırı), CSV indirme, randevu ve kullanıcı listelerinde sayfalama / sıralama, klinik ve hekim yönetimi, rol değiştirme.
6. **REST API ve MCP (1 dk):** profilden API anahtarı üret; `curl` ile `/api/pets` çağrısı (anahtarsız 401). MCP Inspector'da araç listesi ve bir randevu sorgusu.

Anlatırken vurgulanacaklar:

- **Tek yerde iş kuralı:** MVC, REST API ve MCP aynı servisleri çağırır; kural (çakışma, çalışma saati, hekim müsaitliği, yetki) bir kez yazılır, üç kapıda da aynı çalışır (yukarıdaki mimari şema).
- **Çakışma süreyle hesaplanır:** uç uca randevular serbest, üst üste binenler reddedilir; `İptal` / `Reddedildi` saati kapatmaz.
- **Doğrulama iki tarafta:** istemcide jQuery Validation, sunucuda veri öznitelikleri + servis kuralları; Türkçe hata mesajları.
- **Testler:** `dotnet test` ile xUnit testleri bellek içi SQLite üzerinde çalışır (bkz. [Testler](#testler)).
- **Olası sorular:** neden SQLite (kurulum gerektirmez, `Database.Migrate()` + seed ile ilk çalıştırmada hazır); API anahtarı nasıl saklanır (depoda tutulmaz, kullanıcı profilinden üretir); başka kullanıcının verisi neden görünmez (sorgular `UserScope` ile süzülür, sonuç "bulunamadı").
