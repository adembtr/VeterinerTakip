using System.ComponentModel.DataAnnotations;

namespace VeterinerTakip.Models;

// Evcil hayvanın aşı kaydı: aşı adı, yapıldığı tarih ve (varsa) bir sonraki doz tarihi.
public class Vaccination
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly DateGiven { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? NextDueDate { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }
}
