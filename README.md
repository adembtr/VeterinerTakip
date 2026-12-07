# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

**Öğrenci No:** `<ÖĞRENCİ NO>`  
**Ad Soyad:** Adem Batur  
**Ders Grubu:** `<DERS GRUBU>`  
**GitHub:** `<GITHUB LİNKİ>`

## Proje Hakkında

Bu proje, Web Programlama dersi kapsamında ASP.NET Core MVC ile geliştirilen bir veteriner kliniği randevu ve hasta takip sistemidir.
Sistemde birden fazla klinik tanımlanabilir; her kliniğin kendi çalışma saatleri, hizmetleri (süre ve ücret bilgisiyle) ve veteriner hekimleri bulunur.
Hekimlerin uzmanlık alanları, verebildiği hizmetler ve haftalık müsaitlik saatleri tutulur.
Hayvan sahipleri üye olup birden fazla evcil hayvan kaydedebilir, aşı geçmişini takip edebilir ve uygun hekimden randevu alabilir.
Randevular "Bekliyor" durumunda oluşur; Admin veya ilgili veteriner onaylar ya da reddeder, tamamlanan randevulara muayene notu girilir.
Uygulama ayrıca LINQ ile filtreleme yapan bir REST API ve bir yapay zekâ asistanının çağırabileceği bir MCP sunucusu sunar.

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core (Code First, Migration), LINQ
- SQLite
- ASP.NET Core Identity (rol bazlı yetkilendirme: Admin, Veteriner, Üye)
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery (jQuery Validation)
