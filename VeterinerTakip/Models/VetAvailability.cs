using System.ComponentModel.DataAnnotations;

namespace VeterinerTakip.Models;

// Hekimin haftalık müsaitlik aralığı. Bir gün için birden fazla aralık olabilir (ör. 09-12 ve 13-17).
public class VetAvailability
{
    public int Id { get; set; }

    [Display(Name = "Veteriner")]
    public int VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;

    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; }
}
