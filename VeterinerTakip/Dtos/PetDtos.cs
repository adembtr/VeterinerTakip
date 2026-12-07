using System.ComponentModel.DataAnnotations;
using VeterinerTakip.Helpers;
using VeterinerTakip.Models;

namespace VeterinerTakip.Dtos;

public record PetDto(int Id, string Name, string Species, string? Breed, DateOnly BirthDate, string Age,
    decimal WeightKg, PetGender Gender, string GenderText, string? PhotoUrl, string OwnerId, string OwnerName);

// POST /api/pets ve PUT /api/pets/{id} gövdesi (fotoğraf yükleme web arayüzünden yapılır)
public class PetInputDto
{
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Adı")]
    public string? Name { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Türü")]
    public string? Species { get; set; }

    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Irkı")]
    public string? Breed { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [NotInFuture]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly? BirthDate { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Range(typeof(decimal), "0.01", "1000", ErrorMessage = "{0} {1} ile {2} kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? WeightKg { get; set; }

    [EnumDataType(typeof(PetGender), ErrorMessage = "Geçerli bir cinsiyet seçiniz.")]
    [Display(Name = "Cinsiyet")]
    public PetGender Gender { get; set; } = PetGender.Unknown;

    // Sadece admin: hayvanı bir üye adına ekler (diğer roller için yok sayılır)
    public string? OwnerId { get; set; }

    public Pet ToModel(int id = 0) => new()
    {
        Id = id,
        Name = Name ?? "",
        Species = Species ?? "",
        Breed = Breed,
        BirthDate = BirthDate ?? default,
        WeightKg = WeightKg ?? 0,
        Gender = Gender
    };
}

public record VaccinationDto(int Id, string VaccineName, DateOnly DateGiven, DateOnly? NextDueDate, string? Notes,
    string Status, string StatusText, int? DaysUntilDue);

// GET /api/pets/{id}/vaccinations: geçmiş (tüm kayıtlar) + yaklaşan / gecikmiş / planlanan tekrar dozları
public record PetVaccinationsDto(int PetId, string PetName, List<VaccinationDto> History, List<VaccinationDto> Upcoming);
