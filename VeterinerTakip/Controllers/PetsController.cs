using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerTakip.Helpers;
using VeterinerTakip.Models;
using VeterinerTakip.Services;
using VeterinerTakip.ViewModels;

namespace VeterinerTakip.Controllers;

// Evcil hayvanlar. Kim neyi görür kuralı PetService'te; burada sadece sonuç gösterilir.
public class PetsController : AppControllerBase
{
    // İstek boyutu üst sınırı. Fotoğraf sınırı (2 MB) PetPhotoStorage'da kontrol edilir ve formda Türkçe mesajla
    // gösterilir; bu sınır sadece çok büyük istekleri keser (aşılırsa Home/StatusPage "dosya çok büyük" der).
    public const long MaxRequestBytes = 10 * 1024 * 1024;

    private readonly IPetService _petService;
    private readonly IVaccinationService _vaccinationService;
    private readonly IUserScopeService _scopes;
    private readonly IUserAdminService _userAdminService;

    public PetsController(IPetService petService, IVaccinationService vaccinationService, IUserScopeService scopes,
        IUserAdminService userAdminService)
    {
        _petService = petService;
        _vaccinationService = vaccinationService;
        _scopes = scopes;
        _userAdminService = userAdminService;
    }

    public async Task<IActionResult> Index(string? species, string? name)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        return View(new PetListViewModel
        {
            Species = species,
            Name = name,
            SpeciesOptions = await _petService.GetSpeciesAsync(scope),
            Pets = await _petService.GetListAsync(scope, species, name),
            ShowOwner = scope.IsAdmin || scope.IsVet,
            CanCreate = User.IsInRole(Roles.Uye) || scope.IsAdmin,
            CurrentUserId = scope.UserId
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        var pet = await _petService.GetDetailsAsync(scope, id);
        if (pet == null)
            return NotFound();

        return View(new PetDetailsViewModel
        {
            Pet = pet,
            Vaccinations = await _vaccinationService.GetForPetAsync(scope, id) ?? new(),
            WeightHistory = WeightHistory.Build(pet.Appointments),
            CanEdit = _petService.CanEdit(scope, pet),
            CanBook = pet.OwnerId == scope.UserId
        });
    }

    [HttpGet]
    [Authorize(Roles = Roles.Uye + "," + Roles.Admin)]
    public async Task<IActionResult> Create()
    {
        return View(await FillOwnersAsync(new PetFormViewModel()));
    }

    [HttpPost]
    [Authorize(Roles = Roles.Uye + "," + Roles.Admin)]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        if (ModelState.IsValid)
        {
            var result = await _petService.CreateAsync(scope, model.ToEntity(), model.OwnerId, model.Photo);
            if (result.Succeeded)
            {
                SetResultMessage(result);
                return RedirectToAction(nameof(Details), new { id = result.Value!.Id });
            }
            ModelState.AddServiceError(result);
        }
        return View(await FillOwnersAsync(model));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        var pet = await _petService.GetDetailsAsync(scope, id);
        if (pet == null)
            return NotFound();
        if (!_petService.CanEdit(scope, pet))
            return Forbid();
        return View(PetFormViewModel.FromEntity(pet));
    }

    [HttpPost]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var scope = await _scopes.ForPrincipalAsync(User);
        // Yetki, form doğrulamasından önce kontrol edilir (yetkisiz kullanıcı formu hiç görmez)
        var pet = await _petService.GetDetailsAsync(scope, id);
        if (pet == null)
            return NotFound();
        if (!_petService.CanEdit(scope, pet))
            return Forbid();

        if (ModelState.IsValid)
        {
            var result = await _petService.UpdateAsync(scope, model.ToEntity(), model.Photo, model.RemovePhoto);
            var error = HttpErrorFor(result);
            if (error != null)
                return error;
            if (result.Succeeded)
            {
                SetResultMessage(result);
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddServiceError(result);
        }

        // Formu yeniden gösterirken mevcut fotoğraf yolu sunucudan alınır (formdan gelen değere güvenilmez)
        model.ExistingPhotoPath = pet.PhotoPath;
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        var result = await _petService.DeleteAsync(scope, id);
        var error = HttpErrorFor(result);
        if (error != null)
            return error;

        SetResultMessage(result);
        return result.Succeeded ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Details), new { id });
    }

    private async Task<PetFormViewModel> FillOwnersAsync(PetFormViewModel model)
    {
        if (User.IsInRole(Roles.Admin))
        {
            var members = await _userAdminService.SearchAsync(null, Roles.Uye);
            model.Owners = members.Select(m => new SelectListItem($"{m.FullName} ({m.Email})", m.Id, m.Id == model.OwnerId));
        }
        return model;
    }
}
