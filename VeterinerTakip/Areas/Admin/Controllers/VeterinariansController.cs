using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerTakip.Helpers;
using VeterinerTakip.Services;
using VeterinerTakip.ViewModels.Admin;

namespace VeterinerTakip.Areas.Admin.Controllers;

public class VeterinariansController : AdminControllerBase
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

    public async Task<IActionResult> Index(int? clinicId)
    {
        ViewBag.Clinics = new SelectList(await _clinicService.GetAllAsync(), "Id", "Name", clinicId);
        ViewBag.ClinicId = clinicId;
        return View(await _vetService.SearchAsync(clinicId));
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        return View(await FillOptionsAsync(new VeterinarianFormViewModel()));
    }

    [HttpPost]
    public async Task<IActionResult> Create(VeterinarianFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _vetService.CreateAsync(model.ToEntity(), model.SpecialtyIds, model.ServiceIds,
                model.AccountEmail!, model.AccountPassword);
            if (result.Succeeded)
            {
                SetResultMessage(result);
                return RedirectToAction(nameof(Availability), new { id = result.Value!.Id });
            }
            ModelState.AddServiceError(result);
        }
        return View(await FillOptionsAsync(model));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _vetService.GetDetailsAsync(id);
        if (vet == null)
            return NotFound();

        var model = new VeterinarianFormViewModel
        {
            Id = vet.Id,
            ClinicId = vet.ClinicId,
            FirstName = vet.FirstName,
            LastName = vet.LastName,
            Title = vet.Title,
            Phone = vet.Phone,
            Bio = vet.Bio,
            SpecialtyIds = vet.Specialties.Select(s => s.Id).ToList(),
            ServiceIds = vet.Services.Select(s => s.Id).ToList(),
            LinkedAccountEmail = vet.User?.Email
        };
        return View(await FillOptionsAsync(model));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, VeterinarianFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        // Hesap alanları sadece eklemede kullanılır; düzenlemede doğrulamadan çıkarılır
        ModelState.Remove(nameof(model.AccountEmail));
        ModelState.Remove(nameof(model.AccountPassword));

        if (ModelState.IsValid)
        {
            var result = await _vetService.UpdateAsync(model.ToEntity(), model.SpecialtyIds, model.ServiceIds);
            if (result.Status == ResultStatus.NotFound)
                return NotFound();
            if (result.Succeeded)
            {
                SetResultMessage(result);
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddServiceError(result);
        }

        model.LinkedAccountEmail = (await _vetService.GetDetailsAsync(id))?.User?.Email;
        return View(await FillOptionsAsync(model));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        SetResultMessage(await _vetService.DeleteAsync(id));
        return RedirectToAction(nameof(Index));
    }

    // ---- Haftalık müsaitlik ----

    [HttpGet]
    public async Task<IActionResult> Availability(int id)
    {
        var model = await BuildAvailabilityModelAsync(id, new AvailabilityInput());
        return model == null ? NotFound() : View(model);
    }

    [HttpPost]
    public async Task<IActionResult> AddAvailability(int id, [Bind(Prefix = "NewSlot")] AvailabilityInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await _vetService.AddAvailabilityAsync(id, input.DayOfWeek, input.StartTime!.Value, input.EndTime!.Value);
            if (result.Status == ResultStatus.NotFound)
                return NotFound();
            if (result.Succeeded)
            {
                SetResultMessage(result);
                return RedirectToAction(nameof(Availability), new { id });
            }
            ModelState.AddServiceError(result, prefix: "NewSlot");
        }

        var model = await BuildAvailabilityModelAsync(id, input);
        return model == null ? NotFound() : View(nameof(Availability), model);
    }

    [HttpPost]
    public async Task<IActionResult> RemoveAvailability(int id, int availabilityId)
    {
        SetResultMessage(await _vetService.RemoveAvailabilityAsync(id, availabilityId));
        return RedirectToAction(nameof(Availability), new { id });
    }

    // ---- yardımcılar ----

    private async Task<AvailabilityViewModel?> BuildAvailabilityModelAsync(int vetId, AvailabilityInput input)
    {
        var vet = await _vetService.GetDetailsAsync(vetId);
        if (vet == null)
            return null;

        return new AvailabilityViewModel
        {
            Veterinarian = vet,
            NewSlot = input,
            Days = DayNames.WeekOrder.Select(d => new SelectListItem(DayNames.Turkish(d), d.ToString(), d == input.DayOfWeek))
        };
    }

    private async Task<VeterinarianFormViewModel> FillOptionsAsync(VeterinarianFormViewModel model)
    {
        model.Clinics = new SelectList(await _clinicService.GetAllAsync(), "Id", "Name", model.ClinicId);
        model.AllSpecialties = await _specialtyService.GetAllAsync();
        model.AllServices = (await _serviceCatalog.GetAllAsync())
            .Select(s => new ServiceOption(s.Id, s.IsActive ? s.Name : s.Name + " (pasif)", s.ClinicId, s.Clinic.Name))
            .ToList();
        return model;
    }
}
