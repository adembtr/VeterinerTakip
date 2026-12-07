using System.ComponentModel.DataAnnotations;

namespace VeterinerTakip.Models;

public class Veterinarian
{
    public int Id { get; set; }

    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;

    // Hekimin giriş yapabileceği kullanıcı hesabı (isteğe bağlı, 1-1)
    [Display(Name = "Kullanıcı Hesabı")]
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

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

    [Display(Name = "Ad Soyad")]
    public string FullName => $"{Title} {FirstName} {LastName}".Trim();

    // Çoka-çok: uzmanlık alanları ve verebildiği hizmetler
    public ICollection<Specialty> Specialties { get; set; } = new List<Specialty>();
    public ICollection<Service> Services { get; set; } = new List<Service>();

    public ICollection<VetAvailability> Availabilities { get; set; } = new List<VetAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
