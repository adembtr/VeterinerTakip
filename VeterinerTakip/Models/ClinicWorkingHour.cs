using System.ComponentModel.DataAnnotations;

namespace VeterinerTakip.Models;

// Kliniğin haftanın bir günü için çalışma saati. (ClinicId, DayOfWeek) çifti tekildir.
public class ClinicWorkingHour
{
    public int Id { get; set; }

    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;

    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; }

    [Display(Name = "Açık mı?")]
    public bool IsOpen { get; set; } = true;

    [DataType(DataType.Time)]
    [Display(Name = "Açılış Saati")]
    public TimeOnly OpenTime { get; set; } = new(9, 0);

    [DataType(DataType.Time)]
    [Display(Name = "Kapanış Saati")]
    public TimeOnly CloseTime { get; set; } = new(18, 0);
}
