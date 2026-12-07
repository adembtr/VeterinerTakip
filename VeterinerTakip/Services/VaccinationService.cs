using Microsoft.EntityFrameworkCore;
using VeterinerTakip.Data;
using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

public class VaccinationService : IVaccinationService
{
    private readonly ApplicationDbContext _db;

    public VaccinationService(ApplicationDbContext db)
    {
        _db = db;
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    // Aşıyı görebilen = hayvanı görebilen (PetService ile aynı kural)
    private IQueryable<Vaccination> Visible(UserScope scope)
    {
        var visiblePets = PetService.Visible(_db.Pets, scope);
        return _db.Vaccinations.Where(v => visiblePets.Any(p => p.Id == v.PetId));
    }

    public async Task<List<VaccinationItem>?> GetForPetAsync(UserScope scope, int petId)
    {
        var pet = await PetService.Visible(_db.Pets, scope)
            .Include(p => p.Vaccinations)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == petId);
        return pet == null ? null : VaccinationStatusCalculator.ToItems(pet.Vaccinations, pet.Name, Today);
    }

    public async Task<List<VaccinationItem>> GetScheduleAsync(UserScope scope, bool onlyActionable = false)
    {
        var pets = await PetService.Visible(_db.Pets, scope)
            .Include(p => p.Vaccinations)
            .AsNoTracking()
            .ToListAsync();

        var items = pets.SelectMany(p => VaccinationStatusCalculator.ToItems(p.Vaccinations, p.Name, Today));
        if (onlyActionable)
            items = items.Where(i => i.Status is VaccinationStatus.Gecikti or VaccinationStatus.Yaklasiyor);

        // Önce gecikmiş ve yaklaşanlar (en acil en üstte), sonra diğerleri
        return items
            .OrderBy(i => i.Status switch
            {
                VaccinationStatus.Gecikti => 0,
                VaccinationStatus.Yaklasiyor => 1,
                VaccinationStatus.Planlandi => 2,
                _ => 3
            })
            .ThenBy(i => i.NextDueDate ?? DateOnly.MaxValue)
            .ThenBy(i => i.PetName)
            .ToList();
    }

    public Task<Vaccination?> GetByIdAsync(UserScope scope, int id) =>
        Visible(scope).Include(v => v.Pet).AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);

    public async Task<ServiceResult<Vaccination>> CreateAsync(UserScope scope, Vaccination vaccination)
    {
        var birthDate = await PetService.Visible(_db.Pets, scope)
            .Where(p => p.Id == vaccination.PetId)
            .Select(p => (DateOnly?)p.BirthDate)
            .FirstOrDefaultAsync();
        if (birthDate == null)
            return ServiceResult<Vaccination>.NotFound("Evcil hayvan bulunamadı.");

        var check = CheckDates(vaccination, birthDate.Value);
        if (!check.Succeeded)
            return ServiceResult<Vaccination>.From(check);

        var entity = new Vaccination { PetId = vaccination.PetId };
        CopyFields(vaccination, entity);
        _db.Vaccinations.Add(entity);
        await _db.SaveChangesAsync();
        return ServiceResult<Vaccination>.Ok(entity, "Aşı kaydı eklendi.");
    }

    public async Task<ServiceResult> UpdateAsync(UserScope scope, Vaccination vaccination)
    {
        var entity = await Visible(scope).Include(v => v.Pet).FirstOrDefaultAsync(v => v.Id == vaccination.Id);
        if (entity == null)
            return ServiceResult.NotFound("Aşı kaydı bulunamadı.");

        var check = CheckDates(vaccination, entity.Pet.BirthDate);
        if (!check.Succeeded)
            return check;

        CopyFields(vaccination, entity); // PetId değişmez
        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Aşı kaydı güncellendi.");
    }

    public async Task<ServiceResult<int>> DeleteAsync(UserScope scope, int id)
    {
        var entity = await Visible(scope).FirstOrDefaultAsync(v => v.Id == id);
        if (entity == null)
            return ServiceResult<int>.NotFound("Aşı kaydı bulunamadı.");

        _db.Vaccinations.Remove(entity);
        await _db.SaveChangesAsync();
        return ServiceResult<int>.Ok(entity.PetId, "Aşı kaydı silindi.");
    }

    // Kurallar: yapıldığı tarih gelecekte ve hayvanın doğum tarihinden önce olamaz; sonraki doz yapıldığı tarihten sonra olmalı
    private static ServiceResult CheckDates(Vaccination v, DateOnly birthDate)
    {
        if (v.DateGiven > Today)
            return ServiceResult.Invalid("Aşının yapıldığı tarih gelecekte olamaz.", nameof(Vaccination.DateGiven));
        if (v.DateGiven < birthDate)
            return ServiceResult.Invalid($"Aşının yapıldığı tarih, hayvanın doğum tarihinden ({birthDate:dd.MM.yyyy}) önce olamaz.",
                nameof(Vaccination.DateGiven));
        if (v.NextDueDate.HasValue && v.NextDueDate <= v.DateGiven)
            return ServiceResult.Invalid("Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.", nameof(Vaccination.NextDueDate));
        return ServiceResult.Ok();
    }

    private static void CopyFields(Vaccination source, Vaccination target)
    {
        target.VaccineName = source.VaccineName.Trim();
        target.DateGiven = source.DateGiven;
        target.NextDueDate = source.NextDueDate;
        target.Notes = string.IsNullOrWhiteSpace(source.Notes) ? null : source.Notes.Trim();
    }
}
