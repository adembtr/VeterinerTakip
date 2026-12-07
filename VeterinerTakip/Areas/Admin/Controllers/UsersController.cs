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

    public async Task<IActionResult> Index(string? q, string? role)
    {
        return View(new UserIndexViewModel
        {
            Query = q,
            Role = role,
            CurrentUserId = _userManager.GetUserId(User)!,
            Users = await _userAdminService.SearchAsync(q, role)
        });
    }

    [HttpPost]
    public async Task<IActionResult> ChangeRole(string id, string role, string? q, string? filterRole)
    {
        SetResultMessage(await _userAdminService.ChangeRoleAsync(id, role, _userManager.GetUserId(User)!));
        return RedirectToAction(nameof(Index), new { q, role = filterRole });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string id, string? q, string? filterRole)
    {
        SetResultMessage(await _userAdminService.DeleteAsync(id, _userManager.GetUserId(User)!));
        return RedirectToAction(nameof(Index), new { q, role = filterRole });
    }
}
