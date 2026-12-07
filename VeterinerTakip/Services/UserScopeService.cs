using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerTakip.Data;
using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

public class UserScopeService : IUserScopeService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public UserScopeService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<UserScope> ForPrincipalAsync(ClaimsPrincipal principal)
    {
        var userId = _userManager.GetUserId(principal)
            ?? throw new InvalidOperationException("Giriş yapılmamış.");
        var vetId = await FindVetIdAsync(userId);
        return new UserScope(userId, principal.IsInRole(Roles.Admin), vetId);
    }

    public async Task<UserScope?> ForUserIdAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return null;
        var isAdmin = await _userManager.IsInRoleAsync(user, Roles.Admin);
        return new UserScope(userId, isAdmin, await FindVetIdAsync(userId));
    }

    private async Task<int?> FindVetIdAsync(string userId) =>
        await _db.Veterinarians.Where(v => v.UserId == userId).Select(v => (int?)v.Id).FirstOrDefaultAsync();
}
