using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerTakip.Helpers;
using VeterinerTakip.Services;
using VeterinerTakip.ViewModels.Admin;

namespace VeterinerTakip.Areas.Admin.Controllers;

// Klinik hizmetleri (muayene, aşı, kısırlaştırma ...): listeleme, klinik filtresi, ekleme, düzenleme, silme
public class ServicesController : AdminControllerBase
{
    private readonly IServiceCatalogService _serviceCatalog;
    private readonly IClinicService _clinicService;

    public ServicesController(IServiceCatalogService serviceCatalog, IClinicService clinicService)
    {
        _serviceCatalog = serviceCatalog;
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index(int? clinicId)
    {
        return View(new ServiceListViewModel
        {
            ClinicId = clinicId,
            Clinics = await ClinicSelectListAsync(clinicId),
            Services = await _serviceCatalog.GetAllAsync(clinicId)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? clinicId)
    {
        var model = new ServiceFormViewModel { ClinicId = clinicId ?? 0 };
        model.Clinics = await ClinicSelectListAsync(clinicId);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(ServiceFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _serviceCatalog.CreateAsync(model.ToEntity());
            if (result.Succeeded)
            {
                SetResultMessage(result);
                return RedirectToAction(nameof(Index), new { clinicId = model.ClinicId });
            }
            ModelState.AddServiceError(result);
        }

        model.Clinics = await ClinicSelectListAsync(model.ClinicId);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await _serviceCatalog.GetByIdAsync(id);
        if (service == null)
            return NotFound();
        return View(ServiceFormViewModel.FromEntity(service));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, ServiceFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        if (ModelState.IsValid)
        {
            var result = await _serviceCatalog.UpdateAsync(model.ToEntity());
            if (result.Status == ResultStatus.NotFound)
                return NotFound();
            if (result.Succeeded)
            {
                SetResultMessage(result);
                return RedirectToAction(nameof(Index), new { clinicId = model.ClinicId });
            }
            ModelState.AddServiceError(result);
        }

        model.ClinicName = (await _serviceCatalog.GetByIdAsync(id))?.Clinic.Name;
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, int? clinicId)
    {
        SetResultMessage(await _serviceCatalog.DeleteAsync(id));
        return RedirectToAction(nameof(Index), new { clinicId });
    }

    private async Task<IEnumerable<SelectListItem>> ClinicSelectListAsync(int? selectedId) =>
        new SelectList(await _clinicService.GetAllAsync(), "Id", "Name", selectedId);
}
