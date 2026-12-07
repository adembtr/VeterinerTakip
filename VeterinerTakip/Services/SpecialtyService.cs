using Microsoft.EntityFrameworkCore;
using VeterinerTakip.Data;
using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

public class SpecialtyService : ISpecialtyService
{
    private readonly ApplicationDbContext _db;

    public SpecialtyService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<Specialty>> GetAllAsync() =>
        _db.Specialties.Include(s => s.Veterinarians).OrderBy(s => s.Name).AsNoTracking().ToListAsync();

    public Task<Specialty?> GetByIdAsync(int id) =>
        _db.Specialties.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);

    public async Task<ServiceResult<Specialty>> CreateAsync(string name)
    {
        if (await NameExistsAsync(name, exceptId: null))
            return ServiceResult<Specialty>.Invalid("Bu uzmanlık alanı zaten kayıtlı.", nameof(Specialty.Name));

        var entity = new Specialty { Name = name.Trim() };
        _db.Specialties.Add(entity);
        await _db.SaveChangesAsync();
        return ServiceResult<Specialty>.Ok(entity, "Uzmanlık alanı eklendi.");
    }

    public async Task<ServiceResult> UpdateAsync(int id, string name)
    {
        var entity = await _db.Specialties.FindAsync(id);
        if (entity == null)
            return ServiceResult.NotFound("Uzmanlık alanı bulunamadı.");

        if (await NameExistsAsync(name, exceptId: id))
            return ServiceResult.Invalid("Bu uzmanlık alanı zaten kayıtlı.", nameof(Specialty.Name));

        entity.Name = name.Trim();
        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Uzmanlık alanı güncellendi.");
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var entity = await _db.Specialties.FindAsync(id);
        if (entity == null)
            return ServiceResult.NotFound("Uzmanlık alanı bulunamadı.");

        // Hekimlerle olan bağlantılar (ara tablo) Cascade ile silinir; hekimler etkilenmez
        _db.Specialties.Remove(entity);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Uzmanlık alanı silindi.");
    }

    private async Task<bool> NameExistsAsync(string name, int? exceptId)
    {
        var names = await _db.Specialties.Where(s => s.Id != exceptId).Select(s => s.Name).ToListAsync();
        return names.Any(n => string.Equals(n, name.Trim(), StringComparison.CurrentCultureIgnoreCase));
    }
}
