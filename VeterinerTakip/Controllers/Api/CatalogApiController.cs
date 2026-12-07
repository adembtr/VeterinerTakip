using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerTakip.Dtos;
using VeterinerTakip.Helpers;
using VeterinerTakip.Services;

namespace VeterinerTakip.Controllers.Api;

// Herkese açık katalog: klinikler, hizmetler, hekimler ve boş randevu saatleri
[AllowAnonymous]
[Route("api")]
public class CatalogApiController : ApiControllerBase
{
    private readonly IClinicService _clinics;
    private readonly IServiceCatalogService _services;
    private readonly IVeterinarianService _vets;
    private readonly IAppointmentService _appointments;
    private readonly IPetService _pets;

    public CatalogApiController(IClinicService clinics, IServiceCatalogService services, IVeterinarianService vets,
        IAppointmentService appointments, IPetService pets)
    {
        _clinics = clinics;
        _services = services;
        _vets = vets;
        _appointments = appointments;
        _pets = pets;
    }

    // GET /api/clinics
    [HttpGet("clinics")]
    public async Task<ActionResult<List<ClinicDto>>> GetClinics() =>
        (await _clinics.GetAllAsync()).Select(c => c.ToDto()).ToList();

    // GET /api/clinics/5 -> çalışma saatleri, aktif hizmetler ve hekimlerle
    [HttpGet("clinics/{id:int}")]
    public async Task<ActionResult<ClinicDetailDto>> GetClinic(int id)
    {
        var clinic = await _clinics.GetDetailsAsync(id);
        return clinic == null ? NotFoundError("Klinik bulunamadı.") : clinic.ToDetailDto();
    }

    // GET /api/services?clinicId=1&active=true
    [HttpGet("services")]
    public async Task<ActionResult<List<ServiceDto>>> GetServices(int? clinicId, bool? active)
    {
        var services = await _services.GetAllAsync(clinicId, onlyActive: active == true);
        if (active == false)
            services = services.Where(s => !s.IsActive).ToList();
        return services.Select(s => s.ToDto()).ToList();
    }

    // GET /api/services/3
    [HttpGet("services/{id:int}")]
    public async Task<ActionResult<ServiceDto>> GetService(int id)
    {
        var service = await _services.GetByIdAsync(id);
        return service == null ? NotFoundError("Hizmet bulunamadı.") : service.ToDto();
    }

    // GET /api/veterinarians?clinicId=&specialtyId=&serviceId=
    [HttpGet("veterinarians")]
    public async Task<ActionResult<List<VeterinarianSummaryDto>>> GetVeterinarians(int? clinicId, int? specialtyId, int? serviceId) =>
        (await _vets.SearchAsync(clinicId, specialtyId, serviceId)).Select(v => v.ToSummaryDto()).ToList();

    // GET /api/veterinarians/2 -> uzmanlıklar, hizmetler, haftalık müsaitlik
    [HttpGet("veterinarians/{id:int}")]
    public async Task<ActionResult<VeterinarianDetailDto>> GetVeterinarian(int id)
    {
        var vet = await _vets.GetDetailsAsync(id);
        return vet == null ? NotFoundError("Veteriner hekim bulunamadı.") : vet.ToDetailDto();
    }

    // GET /api/availability?serviceId=3&date=2026-12-10&clinicId=1&vetId=2
    // Boş saatler randevu kaydındaki kontrolün aynısıyla hesaplanır (AppointmentService.GetAvailableSlotsAsync).
    // petId / excludeId (randevu düzenleme) sadece giriş yapmış kullanıcının görebildiği kayıtlar için dikkate alınır.
    [HttpGet("availability")]
    public async Task<ActionResult<AvailabilityResultDto>> GetAvailability(
        [Required(ErrorMessage = "serviceId alanı zorunludur.")] int? serviceId,
        [Required(ErrorMessage = "date alanı zorunludur (yyyy-MM-dd).")][ModelBinder(typeof(IsoDateModelBinder))] DateOnly? date,
        int? clinicId, int? vetId, int? petId, int? excludeId)
    {
        var service = await _services.GetByIdAsync(serviceId!.Value);
        if (service == null)
            return NotFoundError("Hizmet bulunamadı.");
        if (clinicId.HasValue && service.ClinicId != clinicId)
            return FieldError("serviceId", "Seçilen hizmet bu klinikte verilmiyor.");

        if (User.Identity?.IsAuthenticated == true && (petId.HasValue || excludeId.HasValue))
        {
            var scope = await GetScopeAsync();
            if (petId.HasValue && await _pets.GetDetailsAsync(scope, petId.Value) == null)
                petId = null;
            if (excludeId.HasValue && await _appointments.GetDetailsAsync(scope, excludeId.Value) == null)
                excludeId = null;
        }
        else
        {
            petId = null;
            excludeId = null;
        }

        var slots = await _appointments.GetAvailableSlotsAsync(service.Id, date!.Value, clinicId, vetId, petId, excludeId);
        return new AvailabilityResultDto(service.Id, service.Name, service.DurationMinutes, date.Value,
            slots.Select(s => s.ToDto()).ToList());
    }
}
