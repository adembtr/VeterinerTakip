using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerTakip.Models;
using VeterinerTakip.Services;

namespace VeterinerTakip.Areas.Admin.Controllers;

// Yönetim panelindeki tüm controller'ların ortak tabanı: sadece Admin rolü erişebilir.
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public abstract class AdminControllerBase : Controller
{
    // Servis sonucunu tek seferlik mesaja (TempData) çevirir: başarılıysa yeşil, değilse kırmızı uyarı
    protected void SetResultMessage(ServiceResult result)
    {
        if (result.Succeeded)
            TempData["Success"] = result.Message ?? "İşlem tamamlandı.";
        else
            TempData["Error"] = result.Message ?? "İşlem gerçekleştirilemedi.";
    }
}
