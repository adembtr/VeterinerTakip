using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerTakip.Models;
using VeterinerTakip.Services;
using VeterinerTakip.ViewModels;

namespace VeterinerTakip.Controllers;

public class HomeController : Controller
{
    private readonly IClinicService _clinicService;
    private readonly IAppointmentService _appointmentService;
    private readonly IVaccinationService _vaccinationService;
    private readonly IPetService _petService;
    private readonly IUserScopeService _scopes;
    private readonly UserManager<ApplicationUser> _userManager;

    public HomeController(IClinicService clinicService, IAppointmentService appointmentService,
        IVaccinationService vaccinationService, IPetService petService, IUserScopeService scopes,
        UserManager<ApplicationUser> userManager)
    {
        _clinicService = clinicService;
        _appointmentService = appointmentService;
        _vaccinationService = vaccinationService;
        _petService = petService;
        _scopes = scopes;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var clinics = await _clinicService.GetAllAsync();
        var model = new HomeViewModel
        {
            Clinics = clinics,
            VeterinarianCount = clinics.Sum(c => c.Veterinarians.Count),
            ServiceCount = clinics.Sum(c => c.Services.Count(s => s.IsActive))
        };

        if (User.Identity?.IsAuthenticated == true)
        {
            var scope = await _scopes.ForPrincipalAsync(User);
            model.UserFirstName = (await _userManager.GetUserAsync(User))?.FirstName;

            if (User.IsInRole(Roles.Uye))
            {
                // Üye: yaklaşan randevular ve gecikmiş / yaklaşan aşılar
                model.ShowMemberSummary = true;
                var upcoming = await _appointmentService.GetListAsync(scope, new AppointmentFilter { UpcomingOnly = true });
                model.UpcomingAppointments = upcoming
                    .Where(a => a.Status is AppointmentStatus.Bekliyor or AppointmentStatus.Onaylandi)
                    .OrderBy(a => a.StartTime).Take(5).ToList();
                model.DueVaccinations = await _vaccinationService.GetScheduleAsync(scope, onlyActionable: true);
                model.PetCount = (await _petService.GetListAsync(scope)).Count;
            }

            if (scope.IsVet)
            {
                // Veteriner: bugünkü randevular ve onay bekleyenler
                model.ShowVetSummary = true;
                var mine = await _appointmentService.GetListAsync(scope, new AppointmentFilter { VeterinarianId = scope.VeterinarianId });
                var today = DateTime.Today;
                model.VetToday = mine.Where(a => a.StartTime.Date == today
                        && a.Status is AppointmentStatus.Bekliyor or AppointmentStatus.Onaylandi or AppointmentStatus.Tamamlandi)
                    .OrderBy(a => a.StartTime).ToList();
                model.VetPending = mine.Where(a => a.Status == AppointmentStatus.Bekliyor && a.StartTime > DateTime.Now)
                    .OrderBy(a => a.StartTime).ToList();
            }
        }

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
