using System.ComponentModel.DataAnnotations;

namespace VeterinerTakip.Models;

public class Appointment
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;

    [Display(Name = "Veteriner")]
    public int VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;

    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;

    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;

    [Display(Name = "Başlangıç")]
    public DateTime StartTime { get; set; }

    // StartTime + DurationMinutes; çakışma kontrolünde kullanılır
    [Display(Name = "Bitiş")]
    public DateTime EndTime { get; set; }

    // Randevu anında hizmetten kopyalanır; hizmetin süresi/ücreti sonra değişse de randevu değişmez
    [Display(Name = "Süre (dk)")]
    public int DurationMinutes { get; set; }

    [DataType(DataType.Currency)]
    [Display(Name = "Ücret (₺)")]
    public decimal Price { get; set; }

    [Display(Name = "Durum")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Bekliyor;

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Sahip Notu")]
    public string? OwnerNote { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Red Nedeni")]
    public string? RejectReason { get; set; }

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // Tamamlanan randevu için hekimin girdiği muayene notu (1-1, isteğe bağlı)
    public ExaminationNote? ExaminationNote { get; set; }
}
