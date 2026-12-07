using System.ComponentModel.DataAnnotations;

namespace VeterinerTakip.Models;

public class Pet
{
    public int Id { get; set; }

    // Hayvan sahibi (Üye). Formdan değil, giriş yapan kullanıcıdan atanır.
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser Owner { get; set; } = null!;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Türü")]
    public string Species { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Irkı")]
    public string? Breed { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly BirthDate { get; set; }

    [Range(typeof(decimal), "0.01", "1000", ErrorMessage = "{0} {1} ile {2} kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal WeightKg { get; set; }

    [Display(Name = "Cinsiyet")]
    public PetGender Gender { get; set; } = PetGender.Unknown;

    // wwwroot/uploads altındaki fotoğrafın göreli yolu (isteğe bağlı)
    [StringLength(260)]
    [Display(Name = "Fotoğraf")]
    public string? PhotoPath { get; set; }

    public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
