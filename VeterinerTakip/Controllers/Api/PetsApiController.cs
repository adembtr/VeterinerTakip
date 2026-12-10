using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerTakip.Dtos;
using VeterinerTakip.Models;
using VeterinerTakip.Services;

namespace VeterinerTakip.Controllers.Api;

// Evcil hayvanlar: üye sadece kendi hayvanlarını, hekim randevusu olan hayvanları (salt okunur), admin hepsini görür.
// Başkasına ait hayvanın Id'si -> 404 (kaydın varlığı bile belli olmaz).
[Route("api/pets")]
public class PetsApiController : ApiControllerBase
{
    private readonly IPetService _pets;
    private readonly IVaccinationService _vaccinations;

    public PetsApiController(IPetService pets, IVaccinationService vaccinations)
    {
        _pets = pets;
        _vaccinations = vaccinations;
    }

    // GET /api/pets?species=Kedi&name=pam
    [HttpGet]
    public async Task<ActionResult<List<PetDto>>> GetAll(string? species, string? name) =>
        (await _pets.GetListAsync(await GetScopeAsync(), species, name)).Select(p => p.ToDto()).ToList();

    // GET /api/pets/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<PetDto>> Get(int id)
    {
        var pet = await _pets.GetDetailsAsync(await GetScopeAsync(), id);
        return pet == null ? NotFoundError("Evcil hayvan bulunamadı.") : pet.ToDto();
    }

    // POST /api/pets -> 201 + Location: /api/pets/{id}
    [HttpPost]
    [Authorize(Roles = Roles.Uye + "," + Roles.Admin)]
    public async Task<ActionResult<PetDto>> Create(PetInputDto input)
    {
        var scope = await GetScopeAsync();
        var result = await _pets.CreateAsync(scope, input.ToModel(), input.OwnerId, photo: null);
        if (!result.Succeeded)
            return Failure(result);

        var created = await _pets.GetDetailsAsync(scope, result.Value!.Id);
        return CreatedAtAction(nameof(Get), new { id = result.Value.Id }, created!.ToDto());
    }

    // PUT /api/pets/5 -> 204 (fotoğraf değişmez). Önce yetki (görmediği hayvan 404, sahibi değilse 403), sonra gövde (400).
    [HttpPut("{id:int}")]
    [AuthorizeBeforeValidation]
    public async Task<IActionResult> Update(int id, PetInputDto input)
    {
        var scope = await GetScopeAsync();
        var pet = await _pets.GetDetailsAsync(scope, id);
        if (pet == null)
            return NotFoundError("Evcil hayvan bulunamadı.");
        if (!_pets.CanEdit(scope, pet))
            return ForbiddenError("Bu hayvanın bilgilerini sadece sahibi değiştirebilir.");
        if (!ModelState.IsValid)
            return InvalidBody();

        var result = await _pets.UpdateAsync(scope, input.ToModel(id), photo: null, removePhoto: false);
        return result.Succeeded ? NoContent() : Failure(result);
    }

    // DELETE /api/pets/5 -> 204; aktif randevusu / muayene geçmişi varsa 409
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _pets.DeleteAsync(await GetScopeAsync(), id);
        return result.Succeeded ? NoContent() : Failure(result);
    }

    // GET /api/pets/5/vaccinations -> aşı geçmişi + yaklaşan / gecikmiş dozlar (durumlarıyla)
    [HttpGet("{id:int}/vaccinations")]
    public async Task<ActionResult<PetVaccinationsDto>> GetVaccinations(int id)
    {
        var scope = await GetScopeAsync();
        var pet = await _pets.GetDetailsAsync(scope, id);
        var items = pet == null ? null : await _vaccinations.GetForPetAsync(scope, id);
        if (pet == null || items == null)
            return NotFoundError("Evcil hayvan bulunamadı.");
        return DtoMapper.ToVaccinationsDto(pet.Id, pet.Name, items);
    }
}
