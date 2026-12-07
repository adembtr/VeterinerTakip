using System.ComponentModel.DataAnnotations;

namespace VeterinerTakip.Models;

// Tamamlanan bir randevu için hekimin girdiği muayene notu. Her randevuya en fazla bir not (AppointmentId tekil).
public class ExaminationNote
{
    public int Id { get; set; }

    [Display(Name = "Randevu")]
    public int AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;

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

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
