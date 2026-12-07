using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerTakip.Services;

namespace VeterinerTakip.Controllers;

// Giriş gerektiren üye / veteriner sayfalarının ortak tabanı
[Authorize]
public abstract class AppControllerBase : Controller
{
    // Servis sonucunu tek seferlik mesaja çevirir
    protected void SetResultMessage(ServiceResult result)
    {
        if (result.Succeeded)
            TempData["Success"] = result.Message ?? "İşlem tamamlandı.";
        else
            TempData["Error"] = result.Message ?? "İşlem gerçekleştirilemedi.";
    }

    // Başkasına ait kayıt -> 404 (kaydın varlığı bile belli olmaz); görebildiği ama yetkisi olmayan işlem -> 403
    protected IActionResult? HttpErrorFor(ServiceResult result) => result.Status switch
    {
        ResultStatus.NotFound => NotFound(),
        ResultStatus.Forbidden => Forbid(),
        _ => null
    };
}
