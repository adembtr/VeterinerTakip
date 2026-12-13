using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerTakip.Models;
using VeterinerTakip.Services;
using VeterinerTakip.ViewModels.Admin;

namespace VeterinerTakip.Areas.Admin.Controllers;

// Tüm randevular (filtreli). Detay, onay/red ve not işlemleri ortak randevu sayfasında (/Appointments/Details) yapılır.
public class AppointmentsController : AdminControllerBase
{
    private readonly IAppointmentService _appointmentService;
    private readonly IClinicService _clinicService;
    private readonly IVeterinarianService _vetService;
    private readonly IUserScopeService _scopes;

    public AppointmentsController(IAppointmentService appointmentService, IClinicService clinicService,
        IVeterinarianService vetService, IUserScopeService scopes)
    {
        _appointmentService = appointmentService;
        _clinicService = clinicService;
        _vetService = vetService;
        _scopes = scopes;
    }

    // sort / dir / page geçersizse servis varsayılana düşer (tarih, yeniden eskiye, 1. sayfa); sayfa başına 20 kayıt
    public async Task<IActionResult> Index(AppointmentStatus? status, int? clinicId, int? vetId, DateOnly? from, DateOnly? to,
        string? q, string? sort, string? dir, int? page)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        return View(new AdminAppointmentListViewModel
        {
            Status = status,
            ClinicId = clinicId,
            VetId = vetId,
            From = from,
            To = to,
            Query = q,
            Clinics = new SelectList(await _clinicService.GetAllAsync(), "Id", "Name", clinicId),
            Vets = new SelectList((await _vetService.SearchAsync(clinicId)).Select(v => new { v.Id, Name = v.FullName }), "Id", "Name", vetId),
            Paged = await _appointmentService.GetPagedAsync(scope, new AppointmentFilter
            {
                Status = status, ClinicId = clinicId, VeterinarianId = vetId, From = from, To = to, Search = q
            }, sort, dir, page)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, string? returnUrl)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        var result = await _appointmentService.DeleteAsync(scope, id);
        if (result.Status == ResultStatus.NotFound)
            return NotFound();
        SetResultMessage(result);
        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }
}
