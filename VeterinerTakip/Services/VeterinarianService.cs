using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerTakip.Data;
using VeterinerTakip.Helpers;
using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

public class VeterinarianService : IVeterinarianService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinarianService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public Task<List<Veterinarian>> SearchAsync(int? clinicId = null, int? specialtyId = null, int? serviceId = null)
    {
        IQueryable<Veterinarian> query = _db.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .AsSplitQuery()
            .AsNoTracking();

        if (clinicId.HasValue)
            query = query.Where(v => v.ClinicId == clinicId.Value);
        if (specialtyId.HasValue)
            query = query.Where(v => v.Specialties.Any(s => s.Id == specialtyId.Value));
        if (serviceId.HasValue)
            query = query.Where(v => v.Services.Any(s => s.Id == serviceId.Value && s.IsActive));

        return query.OrderBy(v => v.FirstName).ThenBy(v => v.LastName).ToListAsync();
    }

    public Task<Veterinarian?> GetDetailsAsync(int id) =>
        _db.Veterinarians
            .Include(v => v.Clinic).ThenInclude(c => c.WorkingHours)
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .Include(v => v.Availabilities)
            .Include(v => v.User)
            .AsSplitQuery()
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id);

    public async Task<ServiceResult<Veterinarian>> CreateAsync(Veterinarian vet, IEnumerable<int> specialtyIds,
        IEnumerable<int> serviceIds, string accountEmail, string? accountPassword)
    {
        if (!await _db.Clinics.AnyAsync(c => c.Id == vet.ClinicId))
            return ServiceResult<Veterinarian>.Invalid("Geçerli bir klinik seçiniz.", nameof(Veterinarian.ClinicId));

        var entity = new Veterinarian { ClinicId = vet.ClinicId };
        CopyFields(vet, entity);

        var linkResult = await SetSpecialtiesAndServicesAsync(entity, specialtyIds, serviceIds);
        if (!linkResult.Succeeded)
            return ServiceResult<Veterinarian>.From(linkResult);

        // Hesap ve hekim kaydı ya birlikte oluşur ya da hiç oluşmaz (transaction)
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var accountResult = await CreateOrLinkAccountAsync(entity, accountEmail.Trim(), accountPassword);
        if (!accountResult.Succeeded)
            return ServiceResult<Veterinarian>.From(accountResult);

        _db.Veterinarians.Add(entity);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return ServiceResult<Veterinarian>.Ok(entity, "Veteriner hekim eklendi. Şimdi haftalık müsaitlik saatlerini tanımlayın.");
    }

    public async Task<ServiceResult> UpdateAsync(Veterinarian vet, IEnumerable<int> specialtyIds, IEnumerable<int> serviceIds)
    {
        var entity = await _db.Veterinarians
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == vet.Id);
        if (entity == null)
            return ServiceResult.NotFound("Veteriner hekim bulunamadı.");

        if (entity.ClinicId != vet.ClinicId)
        {
            if (!await _db.Clinics.AnyAsync(c => c.Id == vet.ClinicId))
                return ServiceResult.Invalid("Geçerli bir klinik seçiniz.", nameof(Veterinarian.ClinicId));

            // Randevusu olan hekimin kliniği değişirse eski randevuların kliniği tutarsız olur
            if (await _db.Appointments.AnyAsync(a => a.VeterinarianId == entity.Id))
                return ServiceResult.Invalid("Randevusu olan hekimin kliniği değiştirilemez.", nameof(Veterinarian.ClinicId));

            // Mevcut müsaitlikler yeni kliniğin çalışma saatlerine uymalı
            var newHours = await _db.ClinicWorkingHours.Where(w => w.ClinicId == vet.ClinicId).ToListAsync();
            foreach (var slot in entity.Availabilities)
            {
                var check = CheckInsideClinicHours(newHours, slot.DayOfWeek, slot.StartTime, slot.EndTime);
                if (!check.Succeeded)
                    return ServiceResult.Invalid("Hekimin mevcut müsaitlikleri yeni kliniğin saatlerine uymuyor: " + check.Message,
                        nameof(Veterinarian.ClinicId));
            }
            entity.ClinicId = vet.ClinicId;
        }

        CopyFields(vet, entity);

        var linkResult = await SetSpecialtiesAndServicesAsync(entity, specialtyIds, serviceIds);
        if (!linkResult.Succeeded)
            return linkResult;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Veteriner hekim güncellendi.");
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var entity = await _db.Veterinarians.Include(v => v.User).FirstOrDefaultAsync(v => v.Id == id);
        if (entity == null)
            return ServiceResult.NotFound("Veteriner hekim bulunamadı.");

        if (await _db.Appointments.AnyAsync(a => a.VeterinarianId == id))
            return ServiceResult.Conflict("Bu hekime ait randevular olduğu için hekim silinemez.");

        await using var transaction = await _db.Database.BeginTransactionAsync();

        // Giriş hesabı silinmez; Veteriner rolü alınır ve normal üye olur
        var user = entity.User;
        _db.Veterinarians.Remove(entity); // müsaitlikler ve ara tablo kayıtları Cascade ile silinir
        await _db.SaveChangesAsync();

        if (user != null)
        {
            await _userManager.RemoveFromRoleAsync(user, Roles.Veteriner);
            if (!await _userManager.IsInRoleAsync(user, Roles.Uye))
                await _userManager.AddToRoleAsync(user, Roles.Uye);
        }

        await transaction.CommitAsync();
        return ServiceResult.Ok("Veteriner hekim silindi. Giriş hesabı üye rolüne çevrildi.");
    }

    public async Task<ServiceResult<VetAvailability>> AddAvailabilityAsync(int vetId, DayOfWeek day, TimeOnly start, TimeOnly end)
    {
        var vet = await _db.Veterinarians.Include(v => v.Availabilities).FirstOrDefaultAsync(v => v.Id == vetId);
        if (vet == null)
            return ServiceResult<VetAvailability>.NotFound("Veteriner hekim bulunamadı.");

        // Kural 1: bitiş başlangıçtan sonra
        if (end <= start)
            return ServiceResult<VetAvailability>.Invalid("Bitiş saati başlangıç saatinden sonra olmalıdır.", "EndTime");

        // Kural 2: kliniğin o günkü çalışma saatleri içinde
        var hours = await _db.ClinicWorkingHours.Where(w => w.ClinicId == vet.ClinicId).ToListAsync();
        var inside = CheckInsideClinicHours(hours, day, start, end);
        if (!inside.Succeeded)
            return ServiceResult<VetAvailability>.From(inside);

        // Kural 3: hekimin aynı gündeki diğer aralıklarıyla çakışmamalı (uç uca eklenebilir: 09-12 ve 12-15)
        var overlap = vet.Availabilities.FirstOrDefault(a => a.DayOfWeek == day && start < a.EndTime && a.StartTime < end);
        if (overlap != null)
            return ServiceResult<VetAvailability>.Invalid(
                $"Bu aralık hekimin {DayNames.Turkish(day)} {overlap.StartTime:HH:mm}-{overlap.EndTime:HH:mm} müsaitliğiyle çakışıyor.");

        var slot = new VetAvailability { VeterinarianId = vetId, DayOfWeek = day, StartTime = start, EndTime = end };
        _db.VetAvailabilities.Add(slot);
        await _db.SaveChangesAsync();
        return ServiceResult<VetAvailability>.Ok(slot, "Müsaitlik eklendi.");
    }

    public async Task<ServiceResult> RemoveAvailabilityAsync(int vetId, int availabilityId)
    {
        // vetId de kontrol edilir: başka hekimin kaydı bu adresle silinemez
        var slot = await _db.VetAvailabilities.FirstOrDefaultAsync(a => a.Id == availabilityId && a.VeterinarianId == vetId);
        if (slot == null)
            return ServiceResult.NotFound("Müsaitlik kaydı bulunamadı.");

        _db.VetAvailabilities.Remove(slot);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Müsaitlik silindi.");
    }

    // ---- yardımcı metotlar ----

    private static ServiceResult CheckInsideClinicHours(List<ClinicWorkingHour> hours, DayOfWeek day, TimeOnly start, TimeOnly end)
    {
        var h = hours.FirstOrDefault(w => w.DayOfWeek == day);
        if (h == null || !h.IsOpen)
            return ServiceResult.Invalid($"Klinik {DayNames.Turkish(day)} günü kapalı.", "DayOfWeek");
        if (start < h.OpenTime || end > h.CloseTime)
            return ServiceResult.Invalid(
                $"Müsaitlik, kliniğin {DayNames.Turkish(day)} çalışma saatleri ({h.OpenTime:HH:mm}-{h.CloseTime:HH:mm}) içinde olmalıdır.");
        return ServiceResult.Ok();
    }

    // Uzmanlıkları ve hizmetleri ayarlar. Hizmetler sadece hekimin kendi kliniğine ait olabilir.
    private async Task<ServiceResult> SetSpecialtiesAndServicesAsync(Veterinarian entity, IEnumerable<int> specialtyIds, IEnumerable<int> serviceIds)
    {
        var specIdList = specialtyIds.Distinct().ToList();
        var serviceIdList = serviceIds.Distinct().ToList();

        var specialties = await _db.Specialties.Where(s => specIdList.Contains(s.Id)).ToListAsync();
        if (specialties.Count != specIdList.Count)
            return ServiceResult.Invalid("Seçilen uzmanlık alanlarından biri bulunamadı.");

        var services = await _db.Services.Where(s => serviceIdList.Contains(s.Id)).ToListAsync();
        if (services.Count != serviceIdList.Count)
            return ServiceResult.Invalid("Seçilen hizmetlerden biri bulunamadı.");
        if (services.Any(s => s.ClinicId != entity.ClinicId))
            return ServiceResult.Invalid("Hekim yalnızca kendi kliniğinin hizmetlerini verebilir.", "ServiceIds");

        entity.Specialties.Clear();
        foreach (var s in specialties) entity.Specialties.Add(s);
        entity.Services.Clear();
        foreach (var s in services) entity.Services.Add(s);
        return ServiceResult.Ok();
    }

    private async Task<ServiceResult> CreateOrLinkAccountAsync(Veterinarian entity, string email, string? password)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user != null)
        {
            // Mevcut hesabı bağlama: başka hekime bağlı veya yönetici olmamalı
            if (await _db.Veterinarians.AnyAsync(v => v.UserId == user.Id))
                return ServiceResult.Invalid("Bu e-posta başka bir hekime bağlı.", "AccountEmail");
            if (await _userManager.IsInRoleAsync(user, Roles.Admin))
                return ServiceResult.Invalid("Yönetici hesabı hekime bağlanamaz.", "AccountEmail");

            await _userManager.RemoveFromRolesAsync(user, await _userManager.GetRolesAsync(user));
        }
        else
        {
            if (string.IsNullOrWhiteSpace(password))
                return ServiceResult.Invalid("Yeni hesap için şifre giriniz.", "AccountPassword");

            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = entity.FirstName,
                LastName = entity.LastName,
                PhoneNumber = entity.Phone
            };
            var created = await _userManager.CreateAsync(user, password);
            if (!created.Succeeded)
                return ServiceResult.Invalid(string.Join(" ", created.Errors.Select(e => e.Description).Distinct()), "AccountPassword");
        }

        var roleResult = await _userManager.AddToRoleAsync(user, Roles.Veteriner);
        if (!roleResult.Succeeded)
            return ServiceResult.Invalid(string.Join(" ", roleResult.Errors.Select(e => e.Description).Distinct()));

        entity.UserId = user.Id;
        return ServiceResult.Ok();
    }

    private static void CopyFields(Veterinarian source, Veterinarian target)
    {
        target.FirstName = source.FirstName.Trim();
        target.LastName = source.LastName.Trim();
        target.Title = string.IsNullOrWhiteSpace(source.Title) ? null : source.Title.Trim();
        target.Phone = string.IsNullOrWhiteSpace(source.Phone) ? null : source.Phone.Trim();
        target.Bio = string.IsNullOrWhiteSpace(source.Bio) ? null : source.Bio.Trim();
    }
}
