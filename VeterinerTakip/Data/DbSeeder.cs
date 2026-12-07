using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerTakip.Models;

namespace VeterinerTakip.Data;

// Uygulama açılışında çalışır. Tekrar tekrar çalışsa da aynı kaydı iki kez eklemez (idempotent).
public static class DbSeeder
{
    private const string VetPassword = "hekim2026";
    private const string MemberPassword = "sahip2026";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var config = services.GetRequiredService<IConfiguration>();

        // 1) Roller
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // 2) Yönetici hesabı (appsettings.json -> Seed:AdminEmail / Seed:AdminPassword)
        var adminEmail = config["Seed:AdminEmail"];
        var adminPassword = config["Seed:AdminPassword"];
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            var admin = await userManager.FindByEmailAsync(adminEmail);
            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true,
                    FirstName = "Sistem",
                    LastName = "Yöneticisi"
                };
                await userManager.CreateAsync(admin, adminPassword);
            }
            if (!await userManager.IsInRoleAsync(admin, Roles.Admin))
                await userManager.AddToRoleAsync(admin, Roles.Admin);
        }

        // 3) Örnek veriler: sadece veritabanı boşsa (hiç klinik yoksa)
        if (await db.Clinics.AnyAsync())
            return;

        await SeedDemoDataAsync(db, userManager);
    }

    private static async Task SeedDemoDataAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        // ---- Uzmanlık alanları ----
        var kucukHayvan = new Specialty { Name = "Küçük Hayvan" };
        var egzotik = new Specialty { Name = "Egzotik Hayvan" };
        var cerrahi = new Specialty { Name = "Cerrahi" };
        var dermatoloji = new Specialty { Name = "Dermatoloji" };
        var icHastaliklari = new Specialty { Name = "İç Hastalıkları" };
        db.Specialties.AddRange(kucukHayvan, egzotik, cerrahi, dermatoloji, icHastaliklari);

        // ---- Klinik 1: Pazar kapalı ----
        var serdivan = new Clinic
        {
            Name = "Serdivan Dostlar Veteriner Kliniği",
            Address = "Arabacıalanı Mah. Cumhuriyet Cad. No:87, Serdivan / Sakarya",
            Phone = "0264 555 10 20",
            Email = "iletisim@serdivandostlar.example.com"
        };
        AddWeek(serdivan, weekday: (9, 0, 19, 0), saturday: (10, 0, 16, 0), sunday: null);

        // ---- Klinik 2: Pazar yarım gün açık ----
        var sapanca = new Clinic
        {
            Name = "Sapanca Göl Hayvan Hastanesi",
            Address = "Tığcılar Mah. Atatürk Bulvarı No:45, Adapazarı / Sakarya",
            Phone = "0264 555 30 40",
            Email = "bilgi@sapancagol.example.com"
        };
        AddWeek(sapanca, weekday: (8, 30, 18, 0), saturday: (8, 30, 18, 0), sunday: (10, 0, 14, 0));
        db.Clinics.AddRange(serdivan, sapanca);

        // ---- Hizmetler (süre dk, ücret TL) ----
        var p_muayene = AddService(serdivan, "Genel Muayene", "Genel sağlık kontrolü ve fiziki muayene.", 30, 450);
        var p_karma = AddService(serdivan, "Karma Aşı", "Kedi ve köpekler için yıllık karma aşı.", 20, 600);
        var p_kuduz = AddService(serdivan, "Kuduz Aşısı", "Yıllık kuduz aşısı uygulaması.", 15, 400);
        var p_kisir = AddService(serdivan, "Kısırlaştırma (Kedi)", "Genel anestezi altında kısırlaştırma operasyonu.", 90, 3500);
        var p_dis = AddService(serdivan, "Diş Taşı Temizliği", "Ultrasonik diş taşı temizliği ve cila.", 60, 2000);
        var p_tiras = AddService(serdivan, "Tıraş ve Bakım", "Yıkama, tüy kesimi, tırnak bakımı.", 60, 750);

        var m_muayene = AddService(sapanca, "Genel Muayene", "Genel sağlık kontrolü ve fiziki muayene.", 30, 500);
        var m_parazit = AddService(sapanca, "İç-Dış Parazit Uygulaması", "Parazit kontrolü ve ilaç uygulaması.", 15, 350);
        var m_egzotik = AddService(sapanca, "Egzotik Hayvan Muayenesi", "Kuş, sürüngen ve kemirgen muayenesi.", 45, 700);
        var m_kisir = AddService(sapanca, "Kısırlaştırma (Köpek)", "Genel anestezi altında kısırlaştırma operasyonu.", 120, 5000);
        var m_deri = AddService(sapanca, "Deri ve Tüy Muayenesi", "Dermatolojik muayene ve deri kazıntısı testi.", 40, 650);

        // ---- Veteriner hekimler (her birinin giriş hesabı var) ----
        var kerem = await AddVetAsync(db, userManager, serdivan, "Kerem", "Aydoğan", "Vet. Hek.", "kerem.aydogan@example.com",
            "Kedi ve köpek cerrahisi üzerine 8 yıllık deneyim.",
            new[] { kucukHayvan, cerrahi }, new[] { p_muayene, p_karma, p_kuduz, p_kisir, p_dis });
        AddSlots(kerem, new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday },
            (9, 0, 13, 0), (14, 0, 18, 0));

        var selin = await AddVetAsync(db, userManager, serdivan, "Selin", "Karataş", "Uzm. Vet. Hek.", "selin.karatas@example.com",
            "Deri hastalıkları ve alerji tedavisi.",
            new[] { dermatoloji, kucukHayvan }, new[] { p_muayene, p_karma, p_kuduz, p_tiras });
        AddSlots(selin, new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday }, (10, 0, 18, 0));
        AddSlots(selin, new[] { DayOfWeek.Saturday }, (10, 0, 16, 0));

        var oguz = await AddVetAsync(db, userManager, sapanca, "Oğuz", "Tekin", "Vet. Hek.", "oguz.tekin@example.com",
            "Kuş, sürüngen ve kemirgenler; iç hastalıkları.",
            new[] { egzotik, icHastaliklari }, new[] { m_muayene, m_parazit, m_egzotik });
        AddSlots(oguz, new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday }, (8, 30, 17, 0));
        AddSlots(oguz, new[] { DayOfWeek.Sunday }, (10, 0, 14, 0));

        var defne = await AddVetAsync(db, userManager, sapanca, "Defne", "Ural", "Op. Dr.", "defne.ural@example.com",
            "Yumuşak doku ve ortopedik cerrahi.",
            new[] { cerrahi, dermatoloji }, new[] { m_muayene, m_kisir, m_deri });
        AddSlots(defne, new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday },
            (9, 0, 12, 30), (13, 30, 18, 0));

        // ---- Üyeler ve evcil hayvanları ----
        var ece = await AddUserAsync(userManager, "Ece", "Bozkurt", "ece.bozkurt@example.com", MemberPassword, Roles.Uye);
        var tolga = await AddUserAsync(userManager, "Tolga", "Erdem", "tolga.erdem@example.com", MemberPassword, Roles.Uye);

        var pamuk = new Pet
        {
            OwnerId = ece.Id, Name = "Pamuk", Species = "Kedi", Breed = "Van Kedisi", Gender = PetGender.Female,
            BirthDate = new DateOnly(2022, 4, 10), WeightKg = 4.2m
        };
        var findik = new Pet
        {
            OwnerId = ece.Id, Name = "Fındık", Species = "Köpek", Breed = "Beagle", Gender = PetGender.Male,
            BirthDate = new DateOnly(2020, 9, 1), WeightKg = 31.5m
        };
        var civil = new Pet
        {
            OwnerId = tolga.Id, Name = "Cıvıl", Species = "Kanarya", Gender = PetGender.Male,
            BirthDate = new DateOnly(2024, 3, 15), WeightKg = 0.04m
        };
        db.Pets.AddRange(pamuk, findik, civil);

        // ---- Aşılar: biri gecikmiş, biri yaklaşan, biri ileri tarihte planlı ----
        pamuk.Vaccinations.Add(new Vaccination
        {
            VaccineName = "Karma Aşı (Kedi)", DateGiven = today.AddDays(-400), NextDueDate = today.AddDays(-35),
            Notes = "Yıllık tekrar dozu gecikti."
        });
        pamuk.Vaccinations.Add(new Vaccination
        {
            // 30 gün içinde: "Yaklaşıyor"
            VaccineName = "Kuduz Aşısı", DateGiven = today.AddDays(-345), NextDueDate = today.AddDays(20)
        });
        findik.Vaccinations.Add(new Vaccination
        {
            // 30 günden ileride: "Planlandı"
            VaccineName = "Kuduz Aşısı", DateGiven = today.AddDays(-30), NextDueDate = today.AddDays(335)
        });
        findik.Vaccinations.Add(new Vaccination
        {
            VaccineName = "İç Parazit", DateGiven = today.AddDays(-60), Notes = "Tek doz uygulandı."
        });

        // ---- Randevular: her durumdan en az bir tane ----
        var completed = NewAppointment(pamuk, kerem, p_muayene, LastDate(today, DayOfWeek.Wednesday), 10, 0, AppointmentStatus.Tamamlandi);
        completed.OwnerNote = "Son günlerde iştahı azaldı.";
        completed.ExaminationNote = new ExaminationNote
        {
            Diagnosis = "Hafif diş eti iltihabı",
            Treatment = "Ağız gargarası ve yumuşak mama önerildi.",
            Notes = "İki hafta sonra kontrol önerilir. Karma aşının tekrarı gecikmiş, hatırlatıldı.",
            MeasuredWeightKg = 4.2m,
            CreatedAt = completed.EndTime
        };

        var cancelled = NewAppointment(findik, selin, p_tiras, LastDate(today, DayOfWeek.Thursday), 11, 0, AppointmentStatus.Iptal);
        cancelled.OwnerNote = "Tüy kesimi ve tırnak bakımı.";

        var pending = NewAppointment(findik, kerem, p_dis, NextDate(today, DayOfWeek.Monday), 10, 0, AppointmentStatus.Bekliyor);
        pending.OwnerNote = "Ağız kokusu var.";

        var approved = NewAppointment(pamuk, selin, p_kuduz, NextDate(today, DayOfWeek.Thursday), 15, 0, AppointmentStatus.Onaylandi);

        var rejected = NewAppointment(civil, oguz, m_egzotik, NextDate(today, DayOfWeek.Wednesday), 9, 0, AppointmentStatus.Reddedildi);
        rejected.RejectReason = "Hekim o gün kongrede; lütfen başka bir gün seçiniz.";

        var pending2 = NewAppointment(civil, oguz, m_egzotik, NextDate(today, DayOfWeek.Friday), 11, 0, AppointmentStatus.Bekliyor);
        pending2.OwnerNote = "Son haftalarda kulağını çok kaşıyor.";

        db.Appointments.AddRange(completed, cancelled, pending, approved, rejected, pending2);
        await db.SaveChangesAsync();
    }

    // ---- yardımcı metotlar ----

    private static void AddWeek(Clinic clinic, (int, int, int, int) weekday, (int, int, int, int)? saturday, (int, int, int, int)? sunday)
    {
        foreach (var day in Enum.GetValues<DayOfWeek>())
        {
            var hours = day switch
            {
                DayOfWeek.Saturday => saturday,
                DayOfWeek.Sunday => sunday,
                _ => weekday
            };
            clinic.WorkingHours.Add(new ClinicWorkingHour
            {
                DayOfWeek = day,
                IsOpen = hours.HasValue,
                OpenTime = hours.HasValue ? new TimeOnly(hours.Value.Item1, hours.Value.Item2) : new TimeOnly(9, 0),
                CloseTime = hours.HasValue ? new TimeOnly(hours.Value.Item3, hours.Value.Item4) : new TimeOnly(18, 0)
            });
        }
    }

    private static Service AddService(Clinic clinic, string name, string description, int minutes, decimal price)
    {
        var service = new Service { Name = name, Description = description, DurationMinutes = minutes, Price = price, IsActive = true };
        clinic.Services.Add(service);
        return service;
    }

    private static async Task<ApplicationUser> AddUserAsync(UserManager<ApplicationUser> userManager,
        string firstName, string lastName, string email, string password, string role)
    {
        var user = new ApplicationUser
        {
            UserName = email, Email = email, EmailConfirmed = true, FirstName = firstName, LastName = lastName
        };
        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException($"Örnek kullanıcı oluşturulamadı: {email}");
        await userManager.AddToRoleAsync(user, role);
        return user;
    }

    private static async Task<Veterinarian> AddVetAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager,
        Clinic clinic, string firstName, string lastName, string title, string email, string bio,
        Specialty[] specialties, Service[] services)
    {
        var user = await AddUserAsync(userManager, firstName, lastName, email, VetPassword, Roles.Veteriner);
        var vet = new Veterinarian
        {
            Clinic = clinic, UserId = user.Id, FirstName = firstName, LastName = lastName, Title = title, Bio = bio,
            Phone = clinic.Phone
        };
        foreach (var s in specialties) vet.Specialties.Add(s);
        foreach (var s in services) vet.Services.Add(s);
        db.Veterinarians.Add(vet);
        return vet;
    }

    private static void AddSlots(Veterinarian vet, DayOfWeek[] days, params (int, int, int, int)[] ranges)
    {
        foreach (var day in days)
        foreach (var r in ranges)
        {
            vet.Availabilities.Add(new VetAvailability
            {
                DayOfWeek = day, StartTime = new TimeOnly(r.Item1, r.Item2), EndTime = new TimeOnly(r.Item3, r.Item4)
            });
        }
    }

    // Süre ve ücret hizmetten kopyalanır (randevu anındaki değerler saklanır)
    private static Appointment NewAppointment(Pet pet, Veterinarian vet, Service service, DateOnly date, int hour, int minute,
        AppointmentStatus status)
    {
        var start = date.ToDateTime(new TimeOnly(hour, minute));
        return new Appointment
        {
            Pet = pet,
            Veterinarian = vet,
            Service = service,
            Clinic = vet.Clinic,
            StartTime = start,
            EndTime = start.AddMinutes(service.DurationMinutes),
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = status,
            // Kayıt tarihi geçmişte olmalı: randevudan 3 gün önce, ama en geç şu an
            CreatedAt = start.AddDays(-3) < DateTime.Now ? start.AddDays(-3) : DateTime.Now
        };
    }

    // Bugünden sonraki ilk verilen gün
    private static DateOnly NextDate(DateOnly today, DayOfWeek day)
    {
        int diff = ((int)day - (int)today.DayOfWeek + 7) % 7;
        return today.AddDays(diff == 0 ? 7 : diff);
    }

    // Bugünden önceki son verilen gün
    private static DateOnly LastDate(DateOnly today, DayOfWeek day)
    {
        int diff = ((int)today.DayOfWeek - (int)day + 7) % 7;
        return today.AddDays(-(diff == 0 ? 7 : diff));
    }
}
