using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerTakip.Models;

namespace VeterinerTakip.ViewModels;

// Ana sayfa: klinik özetleri ve sayılar
public class HomeViewModel
{
    public List<Clinic> Clinics { get; set; } = new();
    public int VeterinarianCount { get; set; }
    public int ServiceCount { get; set; }
}

// Veteriner listesi: filtre değerleri + seçenekler + sonuç
public class VetSearchViewModel
{
    public int? ClinicId { get; set; }
    public int? SpecialtyId { get; set; }
    public int? ServiceId { get; set; }

    public IEnumerable<SelectListItem> Clinics { get; set; } = Enumerable.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> Specialties { get; set; } = Enumerable.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> Services { get; set; } = Enumerable.Empty<SelectListItem>();

    public List<Veterinarian> Results { get; set; } = new();
}
