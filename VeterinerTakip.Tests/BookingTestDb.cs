using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VeterinerTakip.Data;
using VeterinerTakip.Models;
using VeterinerTakip.Services;

namespace VeterinerTakip.Tests;

// Her test için ayrı, bellekte çalışan SQLite veritabanı (uygulamanın gerçek DbContext'i ve modeli).
// Bağlantı test boyunca açık kalır; kapanınca veritabanı silinir.
//
// Örnek veri (sadece randevu kurallarının ihtiyacı kadar):
//   Klinik: Pazartesi 09:00-17:00, Salı 09:00-17:00 açık; Pazar kapalı.
//   Hizmet: "Muayene", 30 dk.
//   Hekim 1: Pazartesi 09:00-12:00 ve 13:00-17:00 müsait (öğle arası 12:00-13:00); Salı çalışmıyor.
//   Hekim 2: Pazartesi 09:00-17:00 müsait (aynı hayvanın başka hekimdeki randevusu için).
//   Sahip: iki hayvan (Pamuk, Tarçın). İkinci sahip (yetki testleri için): bir hayvan (Duman).
// Yetki testleri de bu sınıfı kullanır: üye ve hekim kapsamları (UserScope) aşağıda hazırdır.
public sealed class BookingTestDb : IDisposable
{
    public const string OwnerId = "owner-1";
    public const string OtherOwnerId = "owner-2";

    private readonly SqliteConnection _connection;

    public int ClinicId { get; }
    public int ServiceId { get; }
    public int VetId { get; }
    public int SecondVetId { get; }
    public int PetId { get; }
    public int OtherPetId { get; }
    public int OtherOwnerPetId { get; }

    public UserScope Owner { get; } = new(OwnerId, IsAdmin: false, VeterinarianId: null);
    public UserScope OtherOwner { get; } = new(OtherOwnerId, IsAdmin: false, VeterinarianId: null);
    public UserScope Vet => new("vet-user-1", IsAdmin: false, VeterinarianId: VetId);
    public UserScope SecondVet => new("vet-user-2", IsAdmin: false, VeterinarianId: SecondVetId);

    public BookingTestDb()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        using var db = NewContext();
        db.Database.EnsureCreated();

        db.Users.Add(new ApplicationUser
        {
            Id = OwnerId, UserName = "sahip@test.local", Email = "sahip@test.local",
            FirstName = "Deneme", LastName = "Sahip"
        });
        db.Users.Add(new ApplicationUser
        {
            Id = OtherOwnerId, UserName = "diger@test.local", Email = "diger@test.local",
            FirstName = "Diğer", LastName = "Sahip"
        });

        var clinic = new Clinic { Name = "Test Kliniği", Address = "Test Mah. 1", Phone = "0264 000 00 00" };
        clinic.WorkingHours.Add(new ClinicWorkingHour { DayOfWeek = DayOfWeek.Monday, OpenTime = new(9, 0), CloseTime = new(17, 0) });
        clinic.WorkingHours.Add(new ClinicWorkingHour { DayOfWeek = DayOfWeek.Tuesday, OpenTime = new(9, 0), CloseTime = new(17, 0) });
        clinic.WorkingHours.Add(new ClinicWorkingHour { DayOfWeek = DayOfWeek.Sunday, IsOpen = false });

        var service = new Service { Clinic = clinic, Name = "Muayene", DurationMinutes = 30, Price = 500m };

        var vet = new Veterinarian { Clinic = clinic, FirstName = "Ayşe", LastName = "Hekim", Title = "Vet. Hekim" };
        vet.Services.Add(service);
        vet.Availabilities.Add(new VetAvailability { DayOfWeek = DayOfWeek.Monday, StartTime = new(9, 0), EndTime = new(12, 0) });
        vet.Availabilities.Add(new VetAvailability { DayOfWeek = DayOfWeek.Monday, StartTime = new(13, 0), EndTime = new(17, 0) });

        var secondVet = new Veterinarian { Clinic = clinic, FirstName = "Mert", LastName = "Hekim", Title = "Vet. Hekim" };
        secondVet.Services.Add(service);
        secondVet.Availabilities.Add(new VetAvailability { DayOfWeek = DayOfWeek.Monday, StartTime = new(9, 0), EndTime = new(17, 0) });

        var pet = new Pet { OwnerId = OwnerId, Name = "Pamuk", Species = "Kedi", BirthDate = new(2022, 3, 4), WeightKg = 4.2m };
        var otherPet = new Pet { OwnerId = OwnerId, Name = "Tarçın", Species = "Köpek", BirthDate = new(2021, 6, 1), WeightKg = 12m };
        var otherOwnerPet = new Pet { OwnerId = OtherOwnerId, Name = "Duman", Species = "Kedi", BirthDate = new(2020, 9, 9), WeightKg = 5m };

        db.AddRange(clinic, service, vet, secondVet, pet, otherPet, otherOwnerPet);
        db.SaveChanges();

        ClinicId = clinic.Id;
        ServiceId = service.Id;
        VetId = vet.Id;
        SecondVetId = secondVet.Id;
        PetId = pet.Id;
        OtherPetId = otherPet.Id;
        OtherOwnerPetId = otherOwnerPet.Id;
    }

    public ApplicationDbContext NewContext() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options);

    // Kontrolörlerin yaptığı gibi servisi doğrudan çağırmak için (her çağrıda yeni DbContext)
    public AppointmentService NewService() => new(NewContext());

    // UserManager sadece adminin başka üye adına hayvan eklemesinde kullanılır (bu testlerde yok); fotoğraf da yüklenmez
    public PetService NewPetService() => new(NewContext(), new NoPhotoStorage(), userManager: null!);

    public VaccinationService NewVaccinationService() => new(NewContext());

    // Kullanıcı listesi sadece okunur (UserManager rol değiştirme / silmede kullanılır, listeleme testlerinde yok)
    public UserAdminService NewUserAdminService() => new(NewContext(), userManager: null!);

    public ReportService NewReportService() => new(NewContext());

    public UserScope Admin { get; } = new("admin-1", IsAdmin: true, VeterinarianId: null);

    public BookingRequest Request(DateTime start, int? petId = null, int? vetId = null) =>
        new(petId ?? PetId, ClinicId, ServiceId, vetId ?? VetId, start, OwnerNote: null);

    public int AddService(string name, decimal price, int? clinicId = null, int durationMinutes = 30)
    {
        using var db = NewContext();
        var service = new Service
        {
            ClinicId = clinicId ?? ClinicId,
            Name = name,
            DurationMinutes = durationMinutes,
            Price = price
        };
        db.Services.Add(service);
        db.SaveChanges();
        return service.Id;
    }

    // Kuralları atlayarak doğrudan mevcut randevu ekler (çakışma ve rapor testleri için)
    public int AddExistingAppointment(DateTime start, AppointmentStatus status, int? petId = null, int? vetId = null,
        int durationMinutes = 30, int? serviceId = null, decimal? price = null)
    {
        using var db = NewContext();
        var appointment = new Appointment
        {
            PetId = petId ?? OtherPetId,
            VeterinarianId = vetId ?? VetId,
            ServiceId = serviceId ?? ServiceId,
            ClinicId = ClinicId,
            StartTime = start,
            EndTime = start.AddMinutes(durationMinutes),
            DurationMinutes = durationMinutes,
            Price = price ?? 500m,
            Status = status
        };
        db.Appointments.Add(appointment);
        db.SaveChanges();
        return appointment.Id;
    }

    public int AddVaccination(int petId, string name = "Kuduz Aşısı")
    {
        using var db = NewContext();
        var vaccination = new Vaccination
        {
            PetId = petId, VaccineName = name,
            DateGiven = DateOnly.FromDateTime(DateTime.Today.AddMonths(-2)),
            NextDueDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(10))
        };
        db.Vaccinations.Add(vaccination);
        db.SaveChanges();
        return vaccination.Id;
    }

    public AppointmentStatus StatusOf(int appointmentId)
    {
        using var db = NewContext();
        return db.Appointments.Single(a => a.Id == appointmentId).Status;
    }

    public bool PetExists(int petId)
    {
        using var db = NewContext();
        return db.Pets.Any(p => p.Id == petId);
    }

    public bool VaccinationExists(int vaccinationId)
    {
        using var db = NewContext();
        return db.Vaccinations.Any(v => v.Id == vaccinationId);
    }

    public int CountAppointments()
    {
        using var db = NewContext();
        return db.Appointments.Count();
    }

    // Servis DateTime.Now kullanır: testler 7-13 gün sonrasındaki ilgili güne randevu ister (her zaman gelecekte kalır)
    public static DateTime NextWeek(DayOfWeek day, string time)
    {
        var date = DateTime.Today.AddDays(7);
        while (date.DayOfWeek != day)
            date = date.AddDays(1);
        return date.Add(TimeSpan.Parse(time, System.Globalization.CultureInfo.InvariantCulture));
    }

    public void Dispose() => _connection.Dispose();
}

// Testlerde dosya sistemine dokunmayan fotoğraf deposu
internal sealed class NoPhotoStorage : IPetPhotoStorage
{
    public Task<ServiceResult<string>> SaveAsync(Microsoft.AspNetCore.Http.IFormFile file) =>
        Task.FromResult(ServiceResult<string>.Invalid("Testlerde fotoğraf yüklenmez."));

    public void Delete(string? relativePath)
    {
    }
}
