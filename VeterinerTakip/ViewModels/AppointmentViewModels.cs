using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerTakip.Helpers;
using VeterinerTakip.Models;
using VeterinerTakip.Services;

namespace VeterinerTakip.ViewModels;

public class AppointmentListViewModel
{
    public AppointmentStatus? Status { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public List<Appointment> Appointments { get; set; } = new();
    public string CurrentUserId { get; set; } = string.Empty;
    public bool CanBook { get; set; }
}

// Randevu alma / değiştirme formu
public class BookingFormViewModel
{
    public int Id { get; set; } // 0 = yeni randevu

    [Range(1, int.MaxValue, ErrorMessage = "Lütfen evcil hayvanınızı seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir veteriner hekim seçiniz.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [NotInPast]
    [Display(Name = "Tarih")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Lütfen bir saat seçiniz.")]
    [Display(Name = "Saat")]
    public TimeOnly? Time { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Notunuz (isteğe bağlı)")]
    public string? OwnerNote { get; set; }

    // Seçenekler (sayfa ilk açıldığında ve hata sonrası sunucuda doldurulur; sonra jQuery ile yenilenir)
    public IEnumerable<SelectListItem> Pets { get; set; } = Enumerable.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> Clinics { get; set; } = Enumerable.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> Services { get; set; } = Enumerable.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> Vets { get; set; } = Enumerable.Empty<SelectListItem>();

    public BookingRequest ToRequest() =>
        new(PetId, ClinicId, ServiceId, VeterinarianId, Date!.Value.ToDateTime(Time!.Value), OwnerNote);
}

public class AppointmentDetailsViewModel
{
    public Appointment Appointment { get; set; } = null!;
    public AppointmentPermissions Permissions { get; set; } = null!;
}

public class ExamNoteFormViewModel
{
    public int AppointmentId { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Teşhis")]
    public string Diagnosis { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Tedavi")]
    public string? Treatment { get; set; }

    [StringLength(2000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    [Range(typeof(decimal), "0.01", "1000", ErrorMessage = "{0} {1} ile {2} kg arasında olmalıdır.")]
    [Display(Name = "Ölçülen Kilo (kg)")]
    public decimal? MeasuredWeightKg { get; set; }

    // Gösterim için
    public Appointment? Appointment { get; set; }

    public ExaminationNote ToEntity() => new()
    {
        Diagnosis = Diagnosis, Treatment = Treatment, Notes = Notes, MeasuredWeightKg = MeasuredWeightKg
    };
}
