using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerTakip.Helpers;
using VeterinerTakip.Models;
using VeterinerTakip.Services;

namespace VeterinerTakip.ViewModels;

public class PetListViewModel
{
    public string? Species { get; set; }
    public string? Name { get; set; }
    public List<string> SpeciesOptions { get; set; } = new();
    public List<Pet> Pets { get; set; } = new();
    public bool ShowOwner { get; set; }   // admin ve veteriner için sahip sütunu
    public bool CanCreate { get; set; }   // üye ve admin yeni hayvan ekleyebilir
    public string CurrentUserId { get; set; } = string.Empty;
}

public class PetFormViewModel
{
    public int Id { get; set; }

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

    [AllowedImage(PetPhotoStorage.MaxBytes, ".jpg", ".jpeg", ".png", ".webp")]
    [Display(Name = "Fotoğraf")]
    public IFormFile? Photo { get; set; }

    [Display(Name = "Mevcut fotoğrafı kaldır")]
    public bool RemovePhoto { get; set; }

    // Sadece admin, yeni hayvanı bir üye adına ekleyebilir
    [Display(Name = "Hayvan Sahibi")]
    public string? OwnerId { get; set; }

    // Form için yardımcı alanlar
    public string? ExistingPhotoPath { get; set; }
    public IEnumerable<SelectListItem> Owners { get; set; } = Enumerable.Empty<SelectListItem>();
    public static readonly string[] SpeciesSuggestions =
        { "Kedi", "Köpek", "Muhabbet Kuşu", "Kanarya", "Papağan", "Tavşan", "Hamster", "Kaplumbağa", "Balık" };

    public Pet ToEntity() => new()
    {
        Id = Id, Name = Name, Species = Species, Breed = Breed, BirthDate = BirthDate!.Value,
        WeightKg = WeightKg!.Value, Gender = Gender
    };

    public static PetFormViewModel FromEntity(Pet p) => new()
    {
        Id = p.Id, Name = p.Name, Species = p.Species, Breed = p.Breed, BirthDate = p.BirthDate,
        WeightKg = p.WeightKg, Gender = p.Gender, ExistingPhotoPath = p.PhotoPath
    };
}

public class PetDetailsViewModel
{
    public Pet Pet { get; set; } = null!;
    public List<VaccinationItem> Vaccinations { get; set; } = new();
    public List<WeightHistoryEntry> WeightHistory { get; set; } = new();   // muayene notlarındaki ölçümler, en yeni üstte
    public bool CanEdit { get; set; }
    public bool CanBook { get; set; }
}

public class VaccinationFormViewModel
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [NotInFuture]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly? DateGiven { get; set; }

    [DateAfter(nameof(DateGiven))]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? NextDueDate { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    public static readonly string[] VaccineSuggestions =
        { "Karma Aşı (Kedi)", "Karma Aşı (Köpek)", "Kuduz Aşısı", "Lösemi (FeLV)", "Bronşin", "Corona", "İç Parazit", "Dış Parazit" };

    public Vaccination ToEntity() => new()
    {
        Id = Id, PetId = PetId, VaccineName = VaccineName, DateGiven = DateGiven!.Value, NextDueDate = NextDueDate, Notes = Notes
    };
}

public class VaccinationScheduleViewModel
{
    public List<VaccinationItem> Items { get; set; } = new();
    public bool OnlyActionable { get; set; }
}
