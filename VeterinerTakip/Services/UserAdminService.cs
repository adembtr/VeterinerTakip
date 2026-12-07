using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerTakip.Data;
using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

public class UserAdminService : IUserAdminService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public UserAdminService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<List<UserListItem>> SearchAsync(string? query, string? role)
    {
        var users = _db.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query))
        {
            var pattern = $"%{query.Trim()}%";
            users = users.Where(u => EF.Functions.Like(u.FirstName, pattern)
                                  || EF.Functions.Like(u.LastName, pattern)
                                  || EF.Functions.Like(u.Email!, pattern));
        }

        // Kullanıcı -> rol adı eşlemesi (Identity'nin AspNetUserRoles ve AspNetRoles tabloları)
        var userRoles = await (from ur in _db.UserRoles
                               join r in _db.Roles on ur.RoleId equals r.Id
                               select new { ur.UserId, r.Name }).ToListAsync();
        var roleByUser = userRoles.GroupBy(x => x.UserId).ToDictionary(g => g.Key, g => g.First().Name);

        if (!string.IsNullOrWhiteSpace(role))
        {
            var idsInRole = roleByUser.Where(x => x.Value == role).Select(x => x.Key).ToList();
            users = users.Where(u => idsInRole.Contains(u.Id));
        }

        var list = await users
            .OrderBy(u => u.FirstName).ThenBy(u => u.LastName)
            .Select(u => new
            {
                u.Id,
                u.FirstName,
                u.LastName,
                u.Email,
                u.CreatedAt,
                PetCount = u.Pets.Count,
                Vet = u.Veterinarian == null ? null : (u.Veterinarian.FirstName + " " + u.Veterinarian.LastName)
            })
            .ToListAsync();

        return list.Select(u => new UserListItem(
                u.Id, $"{u.FirstName} {u.LastName}", u.Email ?? "", roleByUser.GetValueOrDefault(u.Id),
                u.PetCount, u.Vet, u.CreatedAt))
            .ToList();
    }

    public async Task<ServiceResult> ChangeRoleAsync(string userId, string newRole, string currentUserId)
    {
        if (newRole != Roles.Admin && newRole != Roles.Uye)
            return ServiceResult.Invalid("Veteriner rolü, yönetim panelinde hekim kaydı oluşturularak verilir.");

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return ServiceResult.NotFound("Kullanıcı bulunamadı.");

        if (userId == currentUserId)
            return ServiceResult.Conflict("Kendi rolünüzü değiştiremezsiniz.");

        if (await _db.Veterinarians.AnyAsync(v => v.UserId == userId))
            return ServiceResult.Conflict("Bu hesap bir hekime bağlı. Rolü değiştirmek için önce hekim kaydını silin.");

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (currentRoles.Contains(newRole) && currentRoles.Count == 1)
            return ServiceResult.Ok("Kullanıcı zaten bu rolde.");

        // Son yöneticinin yetkisi alınamaz (sistem yöneticisiz kalmasın)
        if (currentRoles.Contains(Roles.Admin) && newRole != Roles.Admin && await IsLastAdminAsync())
            return ServiceResult.Conflict("Sistemdeki son yöneticinin rolü değiştirilemez.");

        // Her kullanıcının tek rolü olur: eski roller silinir, yenisi eklenir
        await _userManager.RemoveFromRolesAsync(user, currentRoles);
        var result = await _userManager.AddToRoleAsync(user, newRole);
        if (!result.Succeeded)
            return ServiceResult.Invalid(string.Join(" ", result.Errors.Select(e => e.Description).Distinct()));

        // Rol değişikliğinin kullanıcının açık oturumuna da yansıması için güvenlik damgası yenilenir
        await _userManager.UpdateSecurityStampAsync(user);
        return ServiceResult.Ok($"{user.FirstName} {user.LastName} kullanıcısının rolü \"{Roles.DisplayName(newRole)}\" yapıldı.");
    }

    public async Task<ServiceResult> DeleteAsync(string userId, string currentUserId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return ServiceResult.NotFound("Kullanıcı bulunamadı.");

        if (userId == currentUserId)
            return ServiceResult.Conflict("Kendi hesabınızı silemezsiniz.");

        if (await _userManager.IsInRoleAsync(user, Roles.Admin) && await IsLastAdminAsync())
            return ServiceResult.Conflict("Sistemdeki son yönetici silinemez.");

        if (await _db.Veterinarians.AnyAsync(v => v.UserId == userId))
            return ServiceResult.Conflict("Bu hesap bir hekime bağlı. Önce hekim kaydını silin.");

        // Randevu geçmişi olan üyenin silinmesi, hayvanlarıyla birlikte randevu ve muayene kayıtlarını da silerdi
        if (await _db.Appointments.AnyAsync(a => a.Pet.OwnerId == userId))
            return ServiceResult.Conflict("Bu üyenin evcil hayvanlarına ait randevular var; hesap silinemez.");

        // Hayvanlar, aşı kayıtları ve API anahtarları Cascade ile silinir
        var result = await _userManager.DeleteAsync(user);
        if (!result.Succeeded)
            return ServiceResult.Invalid(string.Join(" ", result.Errors.Select(e => e.Description).Distinct()));

        return ServiceResult.Ok($"{user.FirstName} {user.LastName} kullanıcısı silindi.");
    }

    private async Task<bool> IsLastAdminAsync() =>
        (await _userManager.GetUsersInRoleAsync(Roles.Admin)).Count <= 1;
}
