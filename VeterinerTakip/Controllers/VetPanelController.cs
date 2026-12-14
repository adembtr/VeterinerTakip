using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerTakip.Helpers;
using VeterinerTakip.Models;
using VeterinerTakip.Services;
using VeterinerTakip.ViewModels;
using VeterinerTakip.ViewModels.Admin;

namespace VeterinerTakip.Controllers;

// Veteriner paneli: bugünkü ve yaklaşan randevular, onay bekleyenler, kendi müsaitlik saatleri
[Authorize(Roles = Roles.Veteriner)]
public class VetPanelController : AppControllerBase
{
    private readonly IAppointmentService _appointmentService;
    private readonly IVeterinarianService _vetService;
    private readonly IUserScopeService _scopes;

    public VetPanelController(IAppointmentService appointmentService, IVeterinarianService vetService, IUserScopeService scopes)
    {
        _appointmentService = appointmentService;
        _vetService = vetService;
        _scopes = scopes;
    }

    public async Task<IActionResult> Index()
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        if (!scope.IsVet)
            return NotFound(); // Veteriner rolü var ama hekim kaydı yok
        var vet = await _vetService.GetDetailsAsync(scope.VeterinarianId!.Value);
        if (vet == null)
            return NotFound();

        // Sadece kendisine alınan randevular (kendi hayvanlarının randevuları hariç)
        var mine = (await _appointmentService.GetListAsync(scope, new AppointmentFilter { VeterinarianId = vet.Id }))
            .OrderBy(a => a.StartTime).ToList();
        var now = DateTime.Now;
        var today = DateTime.Today;

        return View(new VetPanelViewModel
        {
            Veterinarian = vet,
            Today = mine.Where(a => a.StartTime.Date == today
                                    && a.Status is AppointmentStatus.Onaylandi or AppointmentStatus.Bekliyor or AppointmentStatus.Tamamlandi).ToList(),
            Pending = mine.Where(a => a.Status == AppointmentStatus.Bekliyor && a.StartTime > now).ToList(),
            UpcomingApproved = mine.Where(a => a.Status == AppointmentStatus.Onaylandi && a.StartTime.Date > today).Take(20).ToList(),
            AwaitingNote = mine.Where(a => a.Status == AppointmentStatus.Onaylandi && a.StartTime <= now).ToList()
        });
    }

    // Haftalık takvim: sadece oturum açmış hekimin kendi randevuları. Hekim kimliği kullanıcıdan gelir, sorgu dizesinden asla;
    // week geçersizse / boşsa içinde bulunulan hafta gösterilir.
    [HttpGet]
    public async Task<IActionResult> Week(string? week)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        var data = await _appointmentService.GetVetWeekAsync(scope, week);
        if (data == null)
            return NotFound(); // Veteriner rolü var ama hekim kaydı yok
        return View(new VetWeekViewModel { Week = data, Calendar = WeekCalendarLayout.Build(data), Today = DateOnly.FromDateTime(DateTime.Today) });
    }

    // "Müsaitliğim": yönetim panelindeki ile aynı servis ve kurallar, sadece kendi hekim kaydı için
    [HttpGet]
    public async Task<IActionResult> Availability()
    {
        var model = await BuildAvailabilityModelAsync(new AvailabilityInput());
        return model == null ? NotFound() : View(model);
    }

    [HttpPost]
    public async Task<IActionResult> AddAvailability([Bind(Prefix = "NewSlot")] AvailabilityInput input)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        if (!scope.IsVet)
            return NotFound();

        if (ModelState.IsValid)
        {
            var result = await _vetService.AddAvailabilityAsync(scope.VeterinarianId!.Value, input.DayOfWeek,
                input.StartTime!.Value, input.EndTime!.Value);
            if (result.Succeeded)
            {
                SetResultMessage(result);
                return RedirectToAction(nameof(Availability));
            }
            ModelState.AddServiceError(result, prefix: "NewSlot");
        }

        var model = await BuildAvailabilityModelAsync(input);
        return model == null ? NotFound() : View(nameof(Availability), model);
    }

    [HttpPost]
    public async Task<IActionResult> RemoveAvailability(int availabilityId)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        if (!scope.IsVet)
            return NotFound();
        // Servis, kaydın bu hekime ait olduğunu kontrol eder; başkasınınki "bulunamadı" olur
        var result = await _vetService.RemoveAvailabilityAsync(scope.VeterinarianId!.Value, availabilityId);
        if (result.Status == ResultStatus.NotFound)
            return NotFound();
        SetResultMessage(result);
        return RedirectToAction(nameof(Availability));
    }

    private async Task<MyAvailabilityViewModel?> BuildAvailabilityModelAsync(AvailabilityInput input)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        if (!scope.IsVet)
            return null;
        var vet = await _vetService.GetDetailsAsync(scope.VeterinarianId!.Value);
        if (vet == null)
            return null;
        return new MyAvailabilityViewModel
        {
            Veterinarian = vet,
            NewSlot = input,
            Days = DayNames.WeekOrder.Select(d => new SelectListItem(DayNames.Turkish(d), d.ToString(), d == input.DayOfWeek))
        };
    }
}
