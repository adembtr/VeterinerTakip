using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerTakip.Models;
using VeterinerTakip.Services;

namespace VeterinerTakip.ViewModels;

// Ana sayfa: klinik özetleri ve sayılar; giriş yapan üye / veteriner için kişisel özet
public class HomeViewModel
{
    public List<Clinic> Clinics { get; set; } = new();
    public int VeterinarianCount { get; set; }
    public int ServiceCount { get; set; }
    public List<Specialty> Specialties { get; set; } = new(); // açılış sayfasındaki "hekim bul" formu için

    public string? UserFirstName { get; set; }

    // Üye için
    public bool ShowMemberSummary { get; set; }
    public List<Appointment> UpcomingAppointments { get; set; } = new();
    public List<VaccinationItem> DueVaccinations { get; set; } = new();
    public int PetCount { get; set; }
    public List<Pet> Pets { get; set; } = new(); // ana sayfadaki hayvan avatar şeridi

    // Veteriner için
    public bool ShowVetSummary { get; set; }
    public List<Appointment> VetToday { get; set; } = new();
    public List<Appointment> VetPending { get; set; } = new();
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
