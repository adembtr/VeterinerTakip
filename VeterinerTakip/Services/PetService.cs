using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerTakip.Data;
using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

public class PetService : IPetService
{
    private readonly ApplicationDbContext _db;
    private readonly IPetPhotoStorage _photos;
    private readonly UserManager<ApplicationUser> _userManager;

    public PetService(ApplicationDbContext db, IPetPhotoStorage photos, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _photos = photos;
        _userManager = userManager;
    }

    // Veterinerin hastası sayılması için bu durumlardan birinde kendisine alınmış randevu olmalı.
    // İptal edilen / reddedilen randevu hayvana erişim vermez.
    public static readonly AppointmentStatus[] VetCareStatuses =
        { AppointmentStatus.Bekliyor, AppointmentStatus.Onaylandi, AppointmentStatus.Tamamlandi };

    // Yetki filtresi tek yerde: tüm sorgular buradan başlar (IDOR koruması).
    // Üye: kendi hayvanları. Veteriner: kendi hastaları (yukarıdaki durumlarda kendisine randevusu olan hayvanlar).
    // Admin: hepsi. Aşılar da aynı kuralı kullanır (VaccinationService).
    public static IQueryable<Pet> Visible(IQueryable<Pet> pets, UserScope scope)
    {
        if (scope.IsAdmin)
            return pets;
        if (scope.IsVet)
            return pets.Where(p => p.OwnerId == scope.UserId
                                   || p.Appointments.Any(a => a.VeterinarianId == scope.VeterinarianId
                                                              && VetCareStatuses.Contains(a.Status)));
        return pets.Where(p => p.OwnerId == scope.UserId);
    }

    public Task<List<Pet>> GetListAsync(UserScope scope, string? species = null, string? name = null)
    {
        var query = Visible(_db.Pets, scope).Include(p => p.Owner).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(species))
            query = query.Where(p => p.Species == species);
        if (!string.IsNullOrWhiteSpace(name))
            query = query.Where(p => EF.Functions.Like(p.Name, $"%{name.Trim()}%"));
        return query.OrderBy(p => p.Name).ToListAsync();
    }

    public Task<List<string>> GetSpeciesAsync(UserScope scope) =>
        Visible(_db.Pets, scope).Select(p => p.Species).Distinct().OrderBy(s => s).ToListAsync();

    public async Task<Pet?> GetDetailsAsync(UserScope scope, int id)
    {
        var pet = await Visible(_db.Pets, scope)
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);
        if (pet == null)
            return null;

        // Randevular ve muayene notları randevu yetki kuralıyla süzülür: veteriner sadece kendi
        // randevularını (ve notlarını) görür, başka hekimin kayıtları gelmez.
        pet.Appointments = await AppointmentService.Visible(_db.Appointments, scope)
            .Where(a => a.PetId == id)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .Include(a => a.Clinic)
            .Include(a => a.ExaminationNote)
            .AsSplitQuery()
            .AsNoTracking()
            .ToListAsync();
        return pet;
    }

    // Hayvan bilgisini sadece sahibi ve admin değiştirebilir (veteriner salt okunur görür)
    public bool CanEdit(UserScope scope, Pet pet) => scope.IsAdmin || pet.OwnerId == scope.UserId;

    public async Task<ServiceResult<Pet>> CreateAsync(UserScope scope, Pet pet, string? ownerId, IFormFile? photo)
    {
        var owner = scope.UserId;
        if (scope.IsAdmin && !string.IsNullOrEmpty(ownerId))
        {
            var user = await _userManager.FindByIdAsync(ownerId);
            if (user == null || !await _userManager.IsInRoleAsync(user, Roles.Uye))
                return ServiceResult<Pet>.Invalid("Geçerli bir hayvan sahibi (üye) seçiniz.", "OwnerId");
            owner = ownerId;
        }

        var check = CheckFields(pet);
        if (!check.Succeeded)
            return ServiceResult<Pet>.From(check);

        var entity = new Pet { OwnerId = owner };
        CopyFields(pet, entity);

        if (photo != null)
        {
            var saved = await _photos.SaveAsync(photo);
            if (!saved.Succeeded)
                return ServiceResult<Pet>.From(saved);
            entity.PhotoPath = saved.Value;
        }

        _db.Pets.Add(entity);
        await _db.SaveChangesAsync();
        return ServiceResult<Pet>.Ok(entity, $"{entity.Name} kaydedildi.");
    }

    public async Task<ServiceResult> UpdateAsync(UserScope scope, Pet pet, IFormFile? photo, bool removePhoto)
    {
        var entity = await Visible(_db.Pets, scope).FirstOrDefaultAsync(p => p.Id == pet.Id);
        if (entity == null)
            return ServiceResult.NotFound("Evcil hayvan bulunamadı.");
        if (!CanEdit(scope, entity))
            return ServiceResult.Forbidden("Bu hayvanın bilgilerini sadece sahibi değiştirebilir.");

        var check = CheckFields(pet);
        if (!check.Succeeded)
            return check;

        // Doğum tarihi, kayıtlı aşıların yapıldığı tarihten sonraya alınamaz (aşı kuralının tersi)
        var firstVaccine = await _db.Vaccinations.Where(v => v.PetId == entity.Id)
            .OrderBy(v => v.DateGiven).Select(v => (DateOnly?)v.DateGiven).FirstOrDefaultAsync();
        if (firstVaccine.HasValue && pet.BirthDate > firstVaccine.Value)
            return ServiceResult.Invalid($"Doğum tarihi, ilk aşı kaydının tarihinden ({firstVaccine.Value:dd.MM.yyyy}) sonra olamaz.",
                nameof(Pet.BirthDate));

        CopyFields(pet, entity);

        var oldPhoto = entity.PhotoPath;
        if (photo != null)
        {
            var saved = await _photos.SaveAsync(photo);
            if (!saved.Succeeded)
                return saved;
            entity.PhotoPath = saved.Value;
        }
        else if (removePhoto)
        {
            entity.PhotoPath = null;
        }

        await _db.SaveChangesAsync();

        // Eski dosya, veritabanı kaydı başarıyla güncellendikten sonra silinir
        if (oldPhoto != entity.PhotoPath)
            _photos.Delete(oldPhoto);

        return ServiceResult.Ok($"{entity.Name} güncellendi.");
    }

    public async Task<ServiceResult> DeleteAsync(UserScope scope, int id)
    {
        var entity = await Visible(_db.Pets, scope).FirstOrDefaultAsync(p => p.Id == id);
        if (entity == null)
            return ServiceResult.NotFound("Evcil hayvan bulunamadı.");
        if (!CanEdit(scope, entity))
            return ServiceResult.Forbidden("Bu hayvanı sadece sahibi silebilir.");

        // Muayene geçmişi veya aktif randevusu olan hayvan silinmez (iptal / reddedilenler silinebilir)
        var keep = new[] { AppointmentStatus.Bekliyor, AppointmentStatus.Onaylandi, AppointmentStatus.Tamamlandi };
        if (await _db.Appointments.AnyAsync(a => a.PetId == id && keep.Contains(a.Status)))
            return ServiceResult.Conflict($"{entity.Name} için aktif randevu veya muayene geçmişi olduğundan kayıt silinemez.");

        var photo = entity.PhotoPath;
        _db.Pets.Remove(entity); // aşılar ve iptal/red edilmiş randevular Cascade ile silinir
        await _db.SaveChangesAsync();
        _photos.Delete(photo);
        return ServiceResult.Ok($"{entity.Name} silindi.");
    }

    private static ServiceResult CheckFields(Pet pet)
    {
        if (!Enum.IsDefined(pet.Gender))
            return ServiceResult.Invalid("Geçerli bir cinsiyet seçiniz.", nameof(Pet.Gender));
        if (pet.BirthDate > DateOnly.FromDateTime(DateTime.Today))
            return ServiceResult.Invalid("Doğum tarihi gelecekte olamaz.", nameof(Pet.BirthDate));
        if (pet.BirthDate < new DateOnly(1980, 1, 1))
            return ServiceResult.Invalid("Doğum tarihi geçersiz.", nameof(Pet.BirthDate));
        return ServiceResult.Ok();
    }

    private static void CopyFields(Pet source, Pet target)
    {
        target.Name = source.Name.Trim();
        target.Species = source.Species.Trim();
        target.Breed = string.IsNullOrWhiteSpace(source.Breed) ? null : source.Breed.Trim();
        target.BirthDate = source.BirthDate;
        target.WeightKg = source.WeightKg;
        target.Gender = source.Gender;
    }
}
