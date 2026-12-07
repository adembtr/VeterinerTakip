using Microsoft.EntityFrameworkCore;
using VeterinerTakip.Data;
using VeterinerTakip.Helpers;
using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

public class ClinicService : IClinicService
{
    private readonly ApplicationDbContext _db;

    public ClinicService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<Clinic>> GetAllAsync() =>
        _db.Clinics
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .OrderBy(c => c.Name)
            .AsNoTracking()
            .ToListAsync();

    public Task<Clinic?> GetByIdAsync(int id) =>
        _db.Clinics.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);

    public Task<Clinic?> GetDetailsAsync(int id) =>
        _db.Clinics
            .Include(c => c.WorkingHours)
            .Include(c => c.Services.Where(s => s.IsActive).OrderBy(s => s.Name))
            .Include(c => c.Veterinarians).ThenInclude(v => v.Specialties)
            .Include(c => c.Veterinarians).ThenInclude(v => v.Services) // API'deki serviceIds için
            .AsSplitQuery()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);

    public async Task<ServiceResult<Clinic>> CreateAsync(Clinic clinic)
    {
        var entity = new Clinic();
        CopyFields(clinic, entity);

        // Yeni klinik için varsayılan haftalık saatler: Pazartesi-Cumartesi 09:00-18:00, Pazar kapalı
        foreach (var day in DayNames.WeekOrder)
        {
            entity.WorkingHours.Add(new ClinicWorkingHour
            {
                DayOfWeek = day,
                IsOpen = day != DayOfWeek.Sunday,
                OpenTime = new TimeOnly(9, 0),
                CloseTime = new TimeOnly(18, 0)
            });
        }

        _db.Clinics.Add(entity);
        await _db.SaveChangesAsync();
        return ServiceResult<Clinic>.Ok(entity, "Klinik eklendi. Çalışma saatlerini kontrol etmeyi unutmayın.");
    }

    public async Task<ServiceResult> UpdateAsync(Clinic clinic)
    {
        var entity = await _db.Clinics.FindAsync(clinic.Id);
        if (entity == null)
            return ServiceResult.NotFound("Klinik bulunamadı.");

        CopyFields(clinic, entity);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Klinik güncellendi.");
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var entity = await _db.Clinics.FindAsync(id);
        if (entity == null)
            return ServiceResult.NotFound("Klinik bulunamadı.");

        // Randevu geçmişi olan klinik silinemez (veritabanında da Restrict)
        if (await _db.Appointments.AnyAsync(a => a.ClinicId == id))
            return ServiceResult.Conflict("Bu kliniğe ait randevular olduğu için klinik silinemez.");

        // Hekimlerin giriş hesapları olduğu için önce hekimler silinmeli / taşınmalı
        if (await _db.Veterinarians.AnyAsync(v => v.ClinicId == id))
            return ServiceResult.Conflict("Bu klinikte kayıtlı veteriner hekimler var. Önce hekimleri silin veya başka kliniğe taşıyın.");

        // Hizmetler ve çalışma saatleri Cascade ile birlikte silinir
        _db.Clinics.Remove(entity);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Klinik silindi.");
    }

    public async Task<List<ClinicWorkingHour>> GetWorkingHoursAsync(int clinicId)
    {
        var existing = await _db.ClinicWorkingHours
            .Where(w => w.ClinicId == clinicId)
            .AsNoTracking()
            .ToListAsync();

        return DayNames.WeekOrder
            .Select(day => existing.FirstOrDefault(w => w.DayOfWeek == day)
                           ?? new ClinicWorkingHour { ClinicId = clinicId, DayOfWeek = day, IsOpen = false })
            .ToList();
    }

    public async Task<ServiceResult> UpdateWorkingHoursAsync(int clinicId, IReadOnlyList<ClinicWorkingHour> hours)
    {
        if (!await _db.Clinics.AnyAsync(c => c.Id == clinicId))
            return ServiceResult.NotFound("Klinik bulunamadı.");

        // Kural 1: açık günlerde kapanış saati açılış saatinden sonra olmalı
        foreach (var h in hours.Where(h => h.IsOpen))
        {
            if (h.CloseTime <= h.OpenTime)
                return ServiceResult.Invalid($"{DayNames.Turkish(h.DayOfWeek)}: kapanış saati açılış saatinden sonra olmalıdır.");
        }

        // Kural 2: hekimlerin mevcut müsaitlik aralıkları yeni saatlerin dışında kalamaz
        var slots = await _db.VetAvailabilities
            .Include(a => a.Veterinarian)
            .Where(a => a.Veterinarian.ClinicId == clinicId)
            .AsNoTracking()
            .ToListAsync();

        foreach (var slot in slots)
        {
            var day = hours.FirstOrDefault(h => h.DayOfWeek == slot.DayOfWeek);
            bool inside = day != null && day.IsOpen && slot.StartTime >= day.OpenTime && slot.EndTime <= day.CloseTime;
            if (!inside)
            {
                return ServiceResult.Invalid(
                    $"{slot.Veterinarian.FullName} hekiminin {DayNames.Turkish(slot.DayOfWeek)} {slot.StartTime:HH:mm}-{slot.EndTime:HH:mm} " +
                    "müsaitliği yeni çalışma saatlerinin dışında kalıyor. Önce hekimin müsaitliğini düzenleyin.");
            }
        }

        var existing = await _db.ClinicWorkingHours.Where(w => w.ClinicId == clinicId).ToListAsync();
        foreach (var h in hours)
        {
            var row = existing.FirstOrDefault(w => w.DayOfWeek == h.DayOfWeek);
            if (row == null)
            {
                row = new ClinicWorkingHour { ClinicId = clinicId, DayOfWeek = h.DayOfWeek };
                _db.ClinicWorkingHours.Add(row);
            }
            row.IsOpen = h.IsOpen;
            row.OpenTime = h.OpenTime;
            row.CloseTime = h.CloseTime;
        }

        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Çalışma saatleri kaydedildi.");
    }

    // Sadece formdan değiştirilebilen alanları kopyalar (Id ve ilişkiler korunur)
    private static void CopyFields(Clinic source, Clinic target)
    {
        target.Name = source.Name.Trim();
        target.Address = source.Address.Trim();
        target.Phone = source.Phone.Trim();
        target.Email = string.IsNullOrWhiteSpace(source.Email) ? null : source.Email.Trim();
    }
}
