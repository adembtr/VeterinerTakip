using Microsoft.AspNetCore.Mvc;
using VeterinerTakip.Services;

namespace VeterinerTakip.Controllers;

// Herkese açık klinik sayfaları (giriş gerekmez). Ekleme/düzenleme yönetim panelindedir.
public class ClinicsController : Controller
{
    private readonly IClinicService _clinicService;

    public ClinicsController(IClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _clinicService.GetAllAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var clinic = await _clinicService.GetDetailsAsync(id);
        if (clinic == null)
            return NotFound();
        return View(clinic);
    }
}
