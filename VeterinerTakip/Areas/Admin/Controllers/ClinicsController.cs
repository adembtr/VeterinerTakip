using Microsoft.AspNetCore.Mvc;
using VeterinerTakip.Helpers;
using VeterinerTakip.Models;
using VeterinerTakip.Services;
using VeterinerTakip.ViewModels.Admin;

namespace VeterinerTakip.Areas.Admin.Controllers;

public class ClinicsController : AdminControllerBase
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

    [HttpGet]
    public IActionResult Create()
    {
        return View(new ClinicFormViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create(ClinicFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _clinicService.CreateAsync(model.ToEntity());
        if (!result.Succeeded)
        {
            ModelState.AddServiceError(result);
            return View(model);
        }

        SetResultMessage(result);
        return RedirectToAction(nameof(WorkingHours), new { id = result.Value!.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var clinic = await _clinicService.GetByIdAsync(id);
        if (clinic == null)
            return NotFound();
        return View(ClinicFormViewModel.FromEntity(clinic));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, ClinicFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();
        if (!ModelState.IsValid)
            return View(model);

        var result = await _clinicService.UpdateAsync(model.ToEntity());
        if (result.Status == ResultStatus.NotFound)
            return NotFound();
        if (!result.Succeeded)
        {
            ModelState.AddServiceError(result);
            return View(model);
        }

        SetResultMessage(result);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        SetResultMessage(await _clinicService.DeleteAsync(id));
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> WorkingHours(int id)
    {
        var clinic = await _clinicService.GetByIdAsync(id);
        if (clinic == null)
            return NotFound();

        var hours = await _clinicService.GetWorkingHoursAsync(id);
        return View(new WorkingHoursViewModel
        {
            ClinicId = id,
            ClinicName = clinic.Name,
            Days = hours.Select(h => new WorkingHourRow
            {
                DayOfWeek = h.DayOfWeek,
                IsOpen = h.IsOpen,
                OpenTime = h.OpenTime,
                CloseTime = h.CloseTime
            }).ToList()
        });
    }

    [HttpPost]
    public async Task<IActionResult> WorkingHours(int id, WorkingHoursViewModel model)
    {
        if (id != model.ClinicId)
            return BadRequest();

        // Formdan gelen gün listesi 7 farklı gün içermeli
        if (model.Days.Count != 7 || model.Days.Select(d => d.DayOfWeek).Distinct().Count() != 7)
            ModelState.AddModelError(string.Empty, "Haftanın 7 günü için saat girilmelidir.");

        if (ModelState.IsValid)
        {
            var hours = model.Days.Select(d => new ClinicWorkingHour
            {
                ClinicId = id,
                DayOfWeek = d.DayOfWeek,
                IsOpen = d.IsOpen,
                OpenTime = d.OpenTime,
                CloseTime = d.CloseTime
            }).ToList();

            var result = await _clinicService.UpdateWorkingHoursAsync(id, hours);
            if (result.Status == ResultStatus.NotFound)
                return NotFound();
            if (result.Succeeded)
            {
                SetResultMessage(result);
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddServiceError(result);
        }

        model.ClinicName = (await _clinicService.GetByIdAsync(id))?.Name ?? "";
        return View(model);
    }
}
