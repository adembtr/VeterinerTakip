using Microsoft.AspNetCore.Mvc;
using VeterinerTakip.Helpers;
using VeterinerTakip.Services;
using VeterinerTakip.ViewModels;

namespace VeterinerTakip.Controllers;

// Aşı kayıtları: hayvanı görebilen (sahibi, o hayvana bakan veteriner, admin) ekler / düzenler / siler
public class VaccinationsController : AppControllerBase
{
    private readonly IVaccinationService _vaccinationService;
    private readonly IPetService _petService;
    private readonly IUserScopeService _scopes;

    public VaccinationsController(IVaccinationService vaccinationService, IPetService petService, IUserScopeService scopes)
    {
        _vaccinationService = vaccinationService;
        _petService = petService;
        _scopes = scopes;
    }

    // "Aşı takvimim": görebildiğim tüm hayvanların aşıları, en acil olan en üstte
    public async Task<IActionResult> Index(bool onlyActionable = false)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        return View(new VaccinationScheduleViewModel
        {
            OnlyActionable = onlyActionable,
            Items = await _vaccinationService.GetScheduleAsync(scope, onlyActionable)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int petId)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        var pet = await _petService.GetDetailsAsync(scope, petId);
        if (pet == null)
            return NotFound();
        return View(new VaccinationFormViewModel
        {
            PetId = pet.Id,
            PetName = pet.Name,
            DateGiven = DateOnly.FromDateTime(DateTime.Today)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create(VaccinationFormViewModel model)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        // Yetki, form doğrulamasından önce: görmediği hayvana aşı eklenemez (404)
        var pet = await _petService.GetDetailsAsync(scope, model.PetId);
        if (pet == null)
            return NotFound();

        if (ModelState.IsValid)
        {
            var result = await _vaccinationService.CreateAsync(scope, model.ToEntity());
            var error = HttpErrorFor(result);
            if (error != null)
                return error;
            if (result.Succeeded)
            {
                SetResultMessage(result);
                return RedirectToAction("Details", "Pets", new { id = model.PetId });
            }
            ModelState.AddServiceError(result);
        }

        model.PetName = pet.Name;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        var v = await _vaccinationService.GetByIdAsync(scope, id);
        if (v == null)
            return NotFound();
        return View(new VaccinationFormViewModel
        {
            Id = v.Id,
            PetId = v.PetId,
            PetName = v.Pet.Name,
            VaccineName = v.VaccineName,
            DateGiven = v.DateGiven,
            NextDueDate = v.NextDueDate,
            Notes = v.Notes
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, VaccinationFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var scope = await _scopes.ForPrincipalAsync(User);
        // Hayvan bilgisi formdan değil, veritabanındaki kayıttan alınır
        var existing = await _vaccinationService.GetByIdAsync(scope, id);
        if (existing == null)
            return NotFound();
        model.PetId = existing.PetId;
        model.PetName = existing.Pet.Name;

        if (ModelState.IsValid)
        {
            var result = await _vaccinationService.UpdateAsync(scope, model.ToEntity());
            var error = HttpErrorFor(result);
            if (error != null)
                return error;
            if (result.Succeeded)
            {
                SetResultMessage(result);
                return RedirectToAction("Details", "Pets", new { id = model.PetId });
            }
            ModelState.AddServiceError(result);
        }
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        var result = await _vaccinationService.DeleteAsync(scope, id);
        var error = HttpErrorFor(result);
        if (error != null)
            return error;

        SetResultMessage(result);
        return RedirectToAction("Details", "Pets", new { id = result.Value });
    }
}
