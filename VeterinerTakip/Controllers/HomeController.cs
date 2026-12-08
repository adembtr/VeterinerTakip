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
    private readonly ISpecialtyService _specialtyService;
    private readonly IUserScopeService _scopes;
    private readonly UserManager<ApplicationUser> _userManager;

    public HomeController(IClinicService clinicService, IAppointmentService appointmentService,
        IVaccinationService vaccinationService, IPetService petService, IUserScopeService scopes,
        UserManager<ApplicationUser> userManager, ISpecialtyService specialtyService)
    {
        _clinicService = clinicService;
        _appointmentService = appointmentService;
        _vaccinationService = vaccinationService;
        _petService = petService;
        _scopes = scopes;
        _userManager = userManager;
        _specialtyService = specialtyService;
    }

    public async Task<IActionResult> Index()
    {
        var clinics = await _clinicService.GetAllAsync();
        var model = new HomeViewModel
        {
            Clinics = clinics,
            VeterinarianCount = clinics.Sum(c => c.Veterinarians.Count),
            ServiceCount = clinics.Sum(c => c.Services.Count(s => s.IsActive)),
            Specialties = await _specialtyService.GetAllAsync()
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
                model.Pets = await _petService.GetListAsync(scope);
                model.PetCount = model.Pets.Count;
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
    [IgnoreAntiforgeryToken] // hata POST isteğinde oluştuysa sayfa yine de gösterilmeli
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    // Gövdesi boş hata cevapları için Türkçe sayfa (Program.cs: UseStatusCodePagesWithReExecute).
    // Asıl isteğin yöntemiyle (GET/POST) tekrar çalıştırıldığı için antiforgery kontrolü yapılmaz.
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    [IgnoreAntiforgeryToken]
    public IActionResult StatusPage()
    {
        // Parametre yok: aşırı büyük multipart POST'ta MVC form okuyamadığı için parametre bağlama başarısız olur.
        // Yeniden çalıştırmada asıl durum kodu korunur; doğrudan açılırsa ?code= değeri kullanılır.
        int code = Response.StatusCode >= 400 ? Response.StatusCode
            : int.TryParse(Request.Query["code"], out var c) ? c : 500;
        // İstek boyutu sınırı aşılınca form okunamaz ve 400/413 döner: kullanıcıya nedeni söylenir
        bool tooLarge = code is 400 or 413 && Request.ContentLength > PetsController.MaxRequestBytes;
        var model = new StatusPageViewModel
        {
            Code = code,
            Title = tooLarge ? "Gönderilen dosya çok büyük" : code switch
            {
                400 => "Geçersiz istek",
                404 => "Sayfa bulunamadı",
                413 => "Gönderilen dosya çok büyük",
                _ => "Bir hata oluştu"
            },
            Message = tooLarge || code == 413
                ? "Yüklediğiniz dosya izin verilen boyutu aşıyor. Fotoğraf en fazla 2 MB olabilir; daha küçük bir dosya seçip tekrar deneyin."
                : code switch
                {
                    400 => "İstek işlenemedi. Sayfayı yenileyip tekrar deneyin.",
                    404 => "Aradığınız sayfa veya kayıt bulunamadı ya da bu kaydı görme yetkiniz yok.",
                    _ => "İsteğiniz işlenirken bir sorun oluştu. Lütfen biraz sonra tekrar deneyin."
                }
        };
        return View(model);
    }
}
