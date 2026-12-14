using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

// Randevu isteği: üye formu, REST API ve MCP aynı nesneyi gönderir
public record BookingRequest(int PetId, int ClinicId, int ServiceId, int VeterinarianId, DateTime Start, string? OwnerNote);

public class AppointmentFilter
{
    public AppointmentStatus? Status { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int? ClinicId { get; set; }
    public int? VeterinarianId { get; set; }
    public int? PetId { get; set; }
    public string? Search { get; set; }        // hayvan adı veya sahibinin adı / e-postası
    public bool UpcomingOnly { get; set; }     // sadece başlangıcı gelecekte olanlar
}

// Bir hekimin seçilen gündeki boş başlangıç saatleri
public record VetSlots(int VeterinarianId, string VeterinarianName, int ClinicId, string ClinicName, List<TimeOnly> Times);

// Kullanıcının bu randevu üzerinde yapabilecekleri (sayfadaki butonlar da servisteki kurallar da bunu kullanır)
public record AppointmentPermissions(
    bool CanEdit, bool CanCancel, bool CanApprove, bool CanReject, bool CanWriteNote, bool CanDelete,
    bool CanViewPet);

// Haftalık takvim verisi: hafta başlangıcı (Pazartesi), kliniğin çalışma saatleri ve haftanın görünen randevuları
// (Bekliyor, Onaylandı, Tamamlandı; iptal / red edilenler saati boşalttığı için gösterilmez)
public record VetWeek(DateOnly WeekStart, string VeterinarianName, string ClinicName,
    IReadOnlyList<ClinicWorkingHour> ClinicHours, IReadOnlyList<Appointment> Appointments)
{
    public DateOnly WeekEnd => WeekStart.AddDays(6);
}

// Randevu listesinde izin verilen sıralama anahtarları (beyaz liste)
public static class AppointmentSortKeys
{
    public const string Date = "date", Status = "status", Vet = "vet", Member = "member", Pet = "pet";
    public static readonly string[] All = { Date, Status, Vet, Member, Pet };
}

public interface IAppointmentService
{
    Task<List<Appointment>> GetListAsync(UserScope scope, AppointmentFilter? filter = null);

    // Yönetim listesi: aynı filtre + sunucu tarafında sayfalama (Skip / Take) ve sıralama.
    // sort: AppointmentSortKeys içindeki anahtarlardan biri (geçersizse "date"); dir: "asc" / "desc" (geçersizse anahtarın varsayılanı).
    // Hekim paneli haftalık takvimi: oturum açmış hekimin KENDİ randevuları (hekim kimliği kapsamdan gelir, istekten asla).
    // week: haftanın herhangi bir günü (yyyy-MM-dd); boş / geçersizse içinde bulunulan hafta. Hafta Pazartesi 00:00 ile
    // sonraki Pazartesi 00:00 arasıdır. Hekim kaydı olmayan kullanıcı için null döner. today: sadece testler için.
    Task<VetWeek?> GetVetWeekAsync(UserScope scope, string? week, DateOnly? today = null);

    Task<PagedResult<Appointment>> GetPagedAsync(UserScope scope, AppointmentFilter? filter, string? sort, string? dir,
        int? page, int pageSize = PagedResult<Appointment>.DefaultPageSize);
    Task<Appointment?> GetDetailsAsync(UserScope scope, int id);
    AppointmentPermissions GetPermissions(UserScope scope, Appointment appointment);

    // Sadece yetki (durum ve saat kuralları ayrıca kontrol edilir). Denetleyiciler bunu form doğrulamasından ÖNCE çağırır.
    bool CanChangeBooking(UserScope scope, Appointment appointment);   // değiştirme: sadece hayvan sahibi
    bool CanActAsVet(UserScope scope, Appointment appointment);        // onay, red, muayene notu: randevunun hekimi veya admin

    // Tüm randevu kuralları burada kontrol edilir; uygun değilse Türkçe neden döner
    Task<ServiceResult<Appointment>> BookAsync(UserScope scope, BookingRequest request);
    Task<ServiceResult> UpdateAsync(UserScope scope, int id, BookingRequest request);
    Task<ServiceResult> CancelAsync(UserScope scope, int id);
    Task<ServiceResult> ApproveAsync(UserScope scope, int id);
    Task<ServiceResult> RejectAsync(UserScope scope, int id, string reason);
    Task<ServiceResult> SaveExamNoteAsync(UserScope scope, int appointmentId, ExaminationNote note);
    Task<ServiceResult> DeleteAsync(UserScope scope, int id);

    // Randevu kurallarıyla aynı kontroller kullanılarak boş 15 dakikalık başlangıç saatleri
    Task<List<VetSlots>> GetAvailableSlotsAsync(int serviceId, DateOnly date, int? clinicId = null, int? vetId = null,
        int? petId = null, int? excludeAppointmentId = null);
}
