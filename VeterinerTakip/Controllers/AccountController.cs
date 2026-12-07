using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerTakip.Helpers;
using VeterinerTakip.Models;
using VeterinerTakip.Services;
using VeterinerTakip.ViewModels;

namespace VeterinerTakip.Controllers;

// Kendi kayıt / giriş / profil sayfalarımız (hazır Identity UI kullanılmadı)
public class AccountController : Controller
{
    private readonly IAccountService _accountService;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;

    public AccountController(IAccountService accountService, SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager)
    {
        _accountService = accountService;
        _signInManager = signInManager;
        _userManager = userManager;
    }

    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        return View(new RegisterViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _accountService.RegisterAsync(model.FirstName, model.LastName, model.Email, model.Password);
        if (!result.Succeeded)
        {
            ModelState.AddServiceError(result);
            return View(model);
        }

        await _signInManager.SignInAsync(result.Value!, isPersistent: false);
        TempData["Success"] = result.Message;
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(model);

        // Kullanıcı adı = e-posta olduğu için doğrudan e-posta ile giriş yapılır
        var result = await _signInManager.PasswordSignInAsync(model.Email.Trim(), model.Password, model.RememberMe,
            lockoutOnFailure: false);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        // Açık yönlendirme (open redirect) saldırısına karşı sadece site içi adreslere dönülür
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user != null && await _userManager.IsInRoleAsync(user, Roles.Admin))
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });

        return RedirectToAction("Index", "Home");
    }

    // Çıkış sadece POST ile (bir bağlantı/resim ile kullanıcıyı istemeden çıkarmak engellenir)
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        TempData["Success"] = "Çıkış yaptınız.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Profile()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        return View(await ToProfileViewModelAsync(user));
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        if (!ModelState.IsValid)
            return View(await FillDisplayFieldsAsync(model, user));

        var result = await _accountService.UpdateProfileAsync(user.Id, model.FirstName, model.LastName, model.Email,
            model.PhoneNumber, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            ModelState.AddServiceError(result);
            return View(await FillDisplayFieldsAsync(model, user));
        }

        // E-posta / şifre değişince oturum çerezi yenilenir (yoksa kullanıcı çıkış yapmış sayılırdı)
        await _signInManager.RefreshSignInAsync(user);
        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private async Task<ProfileViewModel> ToProfileViewModelAsync(ApplicationUser user)
    {
        var model = new ProfileViewModel
        {
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email ?? "",
            PhoneNumber = user.PhoneNumber
        };
        return await FillDisplayFieldsAsync(model, user);
    }

    private async Task<ProfileViewModel> FillDisplayFieldsAsync(ProfileViewModel model, ApplicationUser user)
    {
        model.RoleName = Roles.DisplayName((await _userManager.GetRolesAsync(user)).FirstOrDefault());
        model.CreatedAt = user.CreatedAt;
        return model;
    }
}
