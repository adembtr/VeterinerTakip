using System.ComponentModel.DataAnnotations;

namespace VeterinerTakip.Models;

// Kliniğin sunduğu hizmet (muayene, aşı, kısırlaştırma vb.). Süre ve ücret kliniğe özeldir.
public class Service
{
    public int Id { get; set; }

    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Hizmet Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Range(5, 480, ErrorMessage = "{0} {1} ile {2} dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int DurationMinutes { get; set; } = 30;

    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "{0} {1} ile {2} arasında olmalıdır.")]
    [DataType(DataType.Currency)]
    [Display(Name = "Ücret (₺)")]
    public decimal Price { get; set; }

    [Display(Name = "Aktif mi?")]
    public bool IsActive { get; set; } = true;

    // Bu hizmeti verebilen hekimler (çoka-çok)
    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
