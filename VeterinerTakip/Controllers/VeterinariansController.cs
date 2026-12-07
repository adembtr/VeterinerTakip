using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerTakip.Services;
using VeterinerTakip.ViewModels;

namespace VeterinerTakip.Controllers;

// Herkese açık hekim listesi (klinik / uzmanlık / hizmet filtresi) ve hekim detayı
public class VeterinariansController : Controller
{
    private readonly IVeterinarianService _vetService;
    private readonly IClinicService _clinicService;
    private readonly ISpecialtyService _specialtyService;
    private readonly IServiceCatalogService _serviceCatalog;

    public VeterinariansController(IVeterinarianService vetService, IClinicService clinicService,
        ISpecialtyService specialtyService, IServiceCatalogService serviceCatalog)
    {
        _vetService = vetService;
        _clinicService = clinicService;
        _specialtyService = specialtyService;
        _serviceCatalog = serviceCatalog;
    }

    public async Task<IActionResult> Index(int? clinicId, int? specialtyId, int? serviceId)
    {
        // Hizmet listesi seçili kliniğe göre daraltılır (klinik seçilmediyse tüm aktif hizmetler)
        var services = await _serviceCatalog.GetAllAsync(clinicId, onlyActive: true);

        var model = new VetSearchViewModel
        {
            ClinicId = clinicId,
            SpecialtyId = specialtyId,
            ServiceId = serviceId,
            Clinics = new SelectList(await _clinicService.GetAllAsync(), "Id", "Name", clinicId),
            Specialties = new SelectList(await _specialtyService.GetAllAsync(), "Id", "Name", specialtyId),
            Services = services.Select(s => new SelectListItem(
                clinicId.HasValue ? s.Name : $"{s.Name} ({s.Clinic.Name})", s.Id.ToString(), s.Id == serviceId)),
            Results = await _vetService.SearchAsync(clinicId, specialtyId, serviceId)
        };
        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        var vet = await _vetService.GetDetailsAsync(id);
        if (vet == null)
            return NotFound();
        return View(vet);
    }
}
