using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerTakip.Models;
using VeterinerTakip.Services;

namespace VeterinerTakip.ViewModels.Admin;

// ---------- Yönetim paneli özeti ----------
public class AdminDashboardViewModel
{
    public DashboardStats Stats { get; init; } = null!;
    public MonthlyServiceSummary MonthlyServices { get; init; } = null!;
    public DateOnly CurrentMonthStart { get; init; }

    public DateOnly SelectedMonth => MonthlyServices.MonthStart;
    public DateOnly PreviousMonth => SelectedMonth.AddMonths(-1);
    public DateOnly NextMonth => SelectedMonth.AddMonths(1);
    public bool IsCurrentMonth => SelectedMonth == CurrentMonthStart;

    public string SelectedMonthKey => FormatMonth(SelectedMonth);
    public string PreviousMonthKey => FormatMonth(PreviousMonth);
    public string NextMonthKey => FormatMonth(NextMonth);

    private static string FormatMonth(DateOnly date) =>
        date.ToString("yyyy-MM", CultureInfo.InvariantCulture);
}

// ---------- Klinik ----------
public class ClinicFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Klinik Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(250, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Adres")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "E-posta")]
    public string? Email { get; set; }

    public Clinic ToEntity() => new() { Id = Id, Name = Name, Address = Address, Phone = Phone, Email = Email };

    public static ClinicFormViewModel FromEntity(Clinic c) =>
        new() { Id = c.Id, Name = c.Name, Address = c.Address, Phone = c.Phone, Email = c.Email };
}

public class WorkingHourRow
{
    public DayOfWeek DayOfWeek { get; set; }

    [Display(Name = "Açık")]
    public bool IsOpen { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Display(Name = "Açılış")]
    public TimeOnly OpenTime { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Display(Name = "Kapanış")]
    public TimeOnly CloseTime { get; set; }
}

public class WorkingHoursViewModel
{
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public List<WorkingHourRow> Days { get; set; } = new();
}

// ---------- Hizmet ----------
public class ServiceListViewModel
{
    public int? ClinicId { get; set; }
    public IEnumerable<SelectListItem> Clinics { get; set; } = Enumerable.Empty<SelectListItem>();
    public List<Service> Services { get; set; } = new();
}

public class ServiceFormViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Hizmet Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Range(5, 480, ErrorMessage = "{0} {1} ile {2} dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int DurationMinutes { get; set; } = 30;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "{0} {1} ile {2} arasında olmalıdır.")]
    [Display(Name = "Ücret (₺)")]
    public decimal Price { get; set; }

    [Display(Name = "Aktif (randevuya açık)")]
    public bool IsActive { get; set; } = true;

    // Form için yardımcı alanlar
    public string? ClinicName { get; set; }
    public IEnumerable<SelectListItem> Clinics { get; set; } = Enumerable.Empty<SelectListItem>();

    public Service ToEntity() => new()
    {
        Id = Id, ClinicId = ClinicId, Name = Name, Description = Description,
        DurationMinutes = DurationMinutes, Price = Price, IsActive = IsActive
    };

    public static ServiceFormViewModel FromEntity(Service s) => new()
    {
        Id = s.Id, ClinicId = s.ClinicId, ClinicName = s.Clinic?.Name, Name = s.Name, Description = s.Description,
        DurationMinutes = s.DurationMinutes, Price = s.Price, IsActive = s.IsActive
    };
}

// ---------- Uzmanlık alanı ----------
public class SpecialtyFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string Name { get; set; } = string.Empty;
}

// ---------- Veteriner hekim ----------
public record ServiceOption(int Id, string Name, int ClinicId, string ClinicName);

public class VeterinarianFormViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string LastName { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Unvan")]
    public string? Title { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Özgeçmiş")]
    public string? Bio { get; set; }

    [Display(Name = "Uzmanlık Alanları")]
    public List<int> SpecialtyIds { get; set; } = new();

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> ServiceIds { get; set; } = new();

    // Sadece yeni hekim eklerken: giriş hesabı. Düzenlemede bu alanlar formda yoktur.
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Giriş E-postası")]
    public string? AccountEmail { get; set; }

    [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Giriş Şifresi")]
    public string? AccountPassword { get; set; }

    // Form için yardımcı alanlar
    public bool IsEdit => Id != 0;
    public string? LinkedAccountEmail { get; set; }
    public IEnumerable<SelectListItem> Clinics { get; set; } = Enumerable.Empty<SelectListItem>();
    public List<Specialty> AllSpecialties { get; set; } = new();
    public List<ServiceOption> AllServices { get; set; } = new();

    public Veterinarian ToEntity() => new()
    {
        Id = Id, ClinicId = ClinicId, FirstName = FirstName, LastName = LastName, Title = Title, Phone = Phone, Bio = Bio
    };
}

public class AvailabilityInput
{
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Display(Name = "Başlangıç")]
    public TimeOnly? StartTime { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Display(Name = "Bitiş")]
    public TimeOnly? EndTime { get; set; }
}

public class AvailabilityViewModel
{
    public Veterinarian Veterinarian { get; set; } = null!;
    public AvailabilityInput NewSlot { get; set; } = new();
    public IEnumerable<SelectListItem> Days { get; set; } = Enumerable.Empty<SelectListItem>();
}

// ---------- Kullanıcılar ----------
public class UserIndexViewModel
{
    public string? Query { get; set; }
    public string? Role { get; set; }
    public string CurrentUserId { get; set; } = string.Empty;
    public PagedResult<UserListItem> Paged { get; set; } = new(Array.Empty<UserListItem>(), 1, PagedResult<UserListItem>.DefaultPageSize, 0, UserSortKeys.Name, false);
    public IReadOnlyList<UserListItem> Users => Paged.Items;

    // Sıralama ve sayfa gezgini bağlantılarında korunan filtreler (sort / dir / page hariç)
    public Dictionary<string, string?> FilterRoute => new() { ["role"] = Role, ["q"] = Query };

    public Dictionary<string, string?> PagerRoute
    {
        get
        {
            var route = FilterRoute;
            route["sort"] = Paged.Sort;
            route["dir"] = Paged.Descending ? "desc" : "asc";
            return route;
        }
    }
}
