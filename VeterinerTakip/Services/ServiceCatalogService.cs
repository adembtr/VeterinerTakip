using Microsoft.EntityFrameworkCore;
using VeterinerTakip.Data;
using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

public class ServiceCatalogService : IServiceCatalogService
{
    private readonly ApplicationDbContext _db;

    public ServiceCatalogService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<Service>> GetAllAsync(int? clinicId = null, bool onlyActive = false)
    {
        var query = _db.Services.Include(s => s.Clinic).AsNoTracking();
        if (clinicId.HasValue)
            query = query.Where(s => s.ClinicId == clinicId.Value);
        if (onlyActive)
            query = query.Where(s => s.IsActive);
        return query.OrderBy(s => s.Clinic.Name).ThenBy(s => s.Name).ToListAsync();
    }

    public Task<Service?> GetByIdAsync(int id) =>
        _db.Services.Include(s => s.Clinic).AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);

    public async Task<ServiceResult<Service>> CreateAsync(Service service)
    {
        if (!await _db.Clinics.AnyAsync(c => c.Id == service.ClinicId))
            return ServiceResult<Service>.Invalid("Geçerli bir klinik seçiniz.", nameof(Service.ClinicId));

        if (await NameExistsAsync(service.ClinicId, service.Name, exceptId: null))
            return ServiceResult<Service>.Invalid("Bu klinikte aynı isimde bir hizmet zaten var.", nameof(Service.Name));

        var entity = new Service { ClinicId = service.ClinicId };
        CopyFields(service, entity);
        _db.Services.Add(entity);
        await _db.SaveChangesAsync();
        return ServiceResult<Service>.Ok(entity, "Hizmet eklendi.");
    }

    public async Task<ServiceResult> UpdateAsync(Service service)
    {
        var entity = await _db.Services.FindAsync(service.Id);
        if (entity == null)
            return ServiceResult.NotFound("Hizmet bulunamadı.");

        if (await NameExistsAsync(entity.ClinicId, service.Name, exceptId: entity.Id))
            return ServiceResult.Invalid("Bu klinikte aynı isimde bir hizmet zaten var.", nameof(Service.Name));

        // Not: süre/ücret değişikliği eski randevuları etkilemez, çünkü randevu bu değerlerin kopyasını tutar
        CopyFields(service, entity);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Hizmet güncellendi.");
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var entity = await _db.Services.FindAsync(id);
        if (entity == null)
            return ServiceResult.NotFound("Hizmet bulunamadı.");

        // Randevu geçmişi (ve ciro raporu) bozulmasın diye randevusu olan hizmet silinmez, pasif yapılır
        if (await _db.Appointments.AnyAsync(a => a.ServiceId == id))
        {
            entity.IsActive = false;
            await _db.SaveChangesAsync();
            return ServiceResult.Ok("Bu hizmete ait randevular olduğu için hizmet silinmedi, pasif yapıldı.");
        }

        // Hekim-hizmet bağlantıları (ara tablo) Cascade ile silinir
        _db.Services.Remove(entity);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Hizmet silindi.");
    }

    // Aynı klinikte büyük/küçük harf farkı gözetmeden aynı isim var mı?
    private async Task<bool> NameExistsAsync(int clinicId, string name, int? exceptId)
    {
        var names = await _db.Services
            .Where(s => s.ClinicId == clinicId && s.Id != exceptId)
            .Select(s => s.Name)
            .ToListAsync();
        return names.Any(n => string.Equals(n.Trim(), name.Trim(), StringComparison.CurrentCultureIgnoreCase));
    }

    private static void CopyFields(Service source, Service target)
    {
        target.Name = source.Name.Trim();
        target.Description = string.IsNullOrWhiteSpace(source.Description) ? null : source.Description.Trim();
        target.DurationMinutes = source.DurationMinutes;
        target.Price = source.Price;
        target.IsActive = source.IsActive;
    }
}
