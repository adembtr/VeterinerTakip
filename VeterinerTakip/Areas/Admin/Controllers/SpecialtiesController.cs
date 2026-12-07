using Microsoft.AspNetCore.Mvc;
using VeterinerTakip.Helpers;
using VeterinerTakip.Services;
using VeterinerTakip.ViewModels.Admin;

namespace VeterinerTakip.Areas.Admin.Controllers;

public class SpecialtiesController : AdminControllerBase
{
    private readonly ISpecialtyService _specialtyService;

    public SpecialtiesController(ISpecialtyService specialtyService)
    {
        _specialtyService = specialtyService;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _specialtyService.GetAllAsync());
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new SpecialtyFormViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create(SpecialtyFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _specialtyService.CreateAsync(model.Name);
        if (!result.Succeeded)
        {
            ModelState.AddServiceError(result);
            return View(model);
        }

        SetResultMessage(result);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var specialty = await _specialtyService.GetByIdAsync(id);
        if (specialty == null)
            return NotFound();
        return View(new SpecialtyFormViewModel { Id = specialty.Id, Name = specialty.Name });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, SpecialtyFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();
        if (!ModelState.IsValid)
            return View(model);

        var result = await _specialtyService.UpdateAsync(id, model.Name);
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
        SetResultMessage(await _specialtyService.DeleteAsync(id));
        return RedirectToAction(nameof(Index));
    }
}
