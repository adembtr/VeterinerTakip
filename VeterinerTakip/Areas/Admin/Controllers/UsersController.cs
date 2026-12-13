using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerTakip.Models;
using VeterinerTakip.Services;
using VeterinerTakip.ViewModels.Admin;

namespace VeterinerTakip.Areas.Admin.Controllers;

public class UsersController : AdminControllerBase
{
    private readonly IUserAdminService _userAdminService;
    private readonly UserManager<ApplicationUser> _userManager;

    public UsersController(IUserAdminService userAdminService, UserManager<ApplicationUser> userManager)
    {
        _userAdminService = userAdminService;
        _userManager = userManager;
    }

    // sort / dir / page geçersizse servis varsayılana düşer (ada göre artan, 1. sayfa); sayfa başına 20 kayıt
    public async Task<IActionResult> Index(string? q, string? role, string? sort, string? dir, int? page)
    {
        return View(new UserIndexViewModel
        {
            Query = q,
            Role = role,
            CurrentUserId = _userManager.GetUserId(User)!,
            Paged = await _userAdminService.SearchPagedAsync(q, role, sort, dir, page)
        });
    }

    // Rol değiştirme / silme sonrasında aynı filtre, sıralama ve sayfaya dönülür
    [HttpPost]
    public async Task<IActionResult> ChangeRole(string id, string role, string? q, string? filterRole, string? sort, string? dir, int? page)
    {
        SetResultMessage(await _userAdminService.ChangeRoleAsync(id, role, _userManager.GetUserId(User)!));
        return RedirectToAction(nameof(Index), new { q, role = filterRole, sort, dir, page });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string id, string? q, string? filterRole, string? sort, string? dir, int? page)
    {
        SetResultMessage(await _userAdminService.DeleteAsync(id, _userManager.GetUserId(User)!));
        return RedirectToAction(nameof(Index), new { q, role = filterRole, sort, dir, page });
    }
}
