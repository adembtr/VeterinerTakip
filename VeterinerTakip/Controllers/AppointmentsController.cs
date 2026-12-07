using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerTakip.Helpers;
using VeterinerTakip.Models;
using VeterinerTakip.Services;
using VeterinerTakip.ViewModels;

namespace VeterinerTakip.Controllers;

// Randevular: üye randevu alır / değiştirir / iptal eder; veteriner ve admin onaylar / reddeder / muayene notu girer.
// Tüm kurallar IAppointmentService'te; bu controller sadece formu, JSON uçlarını ve sonucu yönetir.
public class AppointmentsController : AppControllerBase
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly IClinicService _clinicService;
    private readonly IServiceCatalogService _serviceCatalog;
    private readonly IVeterinarianService _vetService;
    private readonly IUserScopeService _scopes;

    public AppointmentsController(IAppointmentService appointmentService, IPetService petService, IClinicService clinicService,
        IServiceCatalogService serviceCatalog, IVeterinarianService vetService, IUserScopeService scopes)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _clinicService = clinicService;
        _serviceCatalog = serviceCatalog;
        _vetService = vetService;
        _scopes = scopes;
    }

    // "Randevularım": üye kendi hayvanlarının, veteriner kendisine alınan randevuları görür
    public async Task<IActionResult> Index(AppointmentStatus? status, DateOnly? from, DateOnly? to)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        var list = await _appointmentService.GetListAsync(scope, new AppointmentFilter { Status = status, From = from, To = to });
        var now = DateTime.Now;
        return View(new AppointmentListViewModel
        {
            Status = status,
            From = from,
            To = to,
            // Önce gelecek randevular (en yakın üstte), sonra geçmiş olanlar (en yeni üstte)
            Appointments = list.Where(a => a.StartTime >= now).OrderBy(a => a.StartTime)
                .Concat(list.Where(a => a.StartTime < now).OrderByDescending(a => a.StartTime)).ToList(),
            CurrentUserId = scope.UserId,
            CanBook = User.IsInRole(Roles.Uye)
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        var appointment = await _appointmentService.GetDetailsAsync(scope, id);
        if (appointment == null)
            return NotFound();
        return View(new AppointmentDetailsViewModel
        {
            Appointment = appointment,
            Permissions = _appointmentService.GetPermissions(scope, appointment)
        });
    }

    // ---------------- Randevu alma ----------------

    [HttpGet]
    [Authorize(Roles = Roles.Uye + "," + Roles.Admin)]
    public async Task<IActionResult> Create(int? petId, int? clinicId, int? serviceId, int? vetId)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        var model = new BookingFormViewModel
        {
            PetId = petId ?? 0,
            ClinicId = clinicId ?? 0,
            ServiceId = serviceId ?? 0,
            VeterinarianId = vetId ?? 0,
            Date = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        };
        await FillOptionsAsync(scope, model);
        if (!model.Pets.Any())
        {
            TempData["Error"] = "Randevu almak için önce bir evcil hayvan eklemelisiniz.";
            return RedirectToAction("Create", "Pets");
        }
        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = Roles.Uye + "," + Roles.Admin)]
    public async Task<IActionResult> Create(BookingFormViewModel model)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        if (ModelState.IsValid)
        {
            var result = await _appointmentService.BookAsync(scope, model.ToRequest());
            if (result.Succeeded)
            {
                SetResultMessage(result);
                return RedirectToAction(nameof(Details), new { id = result.Value!.Id });
            }
            // Uygun olmama nedeni (çakışma, müsaitlik, çalışma saati ...) formun üstünde gösterilir
            ModelState.AddServiceError(result);
        }
        await FillOptionsAsync(scope, model);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        var a = await _appointmentService.GetDetailsAsync(scope, id);
        if (a == null)
            return NotFound();
        if (!_appointmentService.GetPermissions(scope, a).CanEdit)
        {
            TempData["Error"] = "Bu randevu değiştirilemez (sadece sahibi, saati gelmemiş bekleyen veya onaylı randevuyu değiştirebilir).";
            return RedirectToAction(nameof(Details), new { id });
        }

        var model = new BookingFormViewModel
        {
            Id = a.Id,
            PetId = a.PetId,
            ClinicId = a.ClinicId,
            ServiceId = a.ServiceId,
            VeterinarianId = a.VeterinarianId,
            Date = DateOnly.FromDateTime(a.StartTime),
            Time = TimeOnly.FromDateTime(a.StartTime),
            OwnerNote = a.OwnerNote
        };
        await FillOptionsAsync(scope, model);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, BookingFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var scope = await _scopes.ForPrincipalAsync(User);
        if (ModelState.IsValid)
        {
            var result = await _appointmentService.UpdateAsync(scope, id, model.ToRequest());
            var error = HttpErrorFor(result);
            if (error != null)
                return error;
            if (result.Succeeded)
            {
                SetResultMessage(result);
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddServiceError(result);
        }
        else if (await _appointmentService.GetDetailsAsync(scope, id) == null)
        {
            return NotFound();
        }
        await FillOptionsAsync(scope, model);
        return View(model);
    }

    // ---------------- Durum değişiklikleri (hepsi POST) ----------------

    [HttpPost]
    public async Task<IActionResult> Cancel(int id) =>
        await RunAndReturn(id, scope => _appointmentService.CancelAsync(scope, id));

    [HttpPost]
    [Authorize(Roles = Roles.Veteriner + "," + Roles.Admin)]
    public async Task<IActionResult> Approve(int id, string? returnUrl) =>
        await RunAndReturn(id, scope => _appointmentService.ApproveAsync(scope, id), returnUrl);

    [HttpPost]
    [Authorize(Roles = Roles.Veteriner + "," + Roles.Admin)]
    public async Task<IActionResult> Reject(int id, string? reason, string? returnUrl) =>
        await RunAndReturn(id, scope => _appointmentService.RejectAsync(scope, id, reason ?? ""), returnUrl);

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id, string? returnUrl)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        var result = await _appointmentService.DeleteAsync(scope, id);
        var error = HttpErrorFor(result);
        if (error != null)
            return error;
        SetResultMessage(result);
        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Appointments", new { area = "Admin" });
    }

    // ---------------- Muayene notu ----------------

    [HttpGet]
    [Authorize(Roles = Roles.Veteriner + "," + Roles.Admin)]
    public async Task<IActionResult> ExamNote(int id)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        var a = await _appointmentService.GetDetailsAsync(scope, id);
        if (a == null)
            return NotFound();
        if (!_appointmentService.GetPermissions(scope, a).CanWriteNote)
        {
            TempData["Error"] = "Muayene notu sadece randevunun veterineri tarafından, onaylanmış ve saati gelmiş randevuya girilebilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var n = a.ExaminationNote;
        return View(new ExamNoteFormViewModel
        {
            AppointmentId = a.Id,
            Appointment = a,
            Diagnosis = n?.Diagnosis ?? "",
            Treatment = n?.Treatment,
            Notes = n?.Notes,
            MeasuredWeightKg = n?.MeasuredWeightKg ?? a.Pet.WeightKg
        });
    }

    [HttpPost]
    [Authorize(Roles = Roles.Veteriner + "," + Roles.Admin)]
    public async Task<IActionResult> ExamNote(int id, ExamNoteFormViewModel model)
    {
        if (id != model.AppointmentId)
            return BadRequest();

        var scope = await _scopes.ForPrincipalAsync(User);
        if (ModelState.IsValid)
        {
            var result = await _appointmentService.SaveExamNoteAsync(scope, id, model.ToEntity());
            var error = HttpErrorFor(result);
            if (error != null)
                return error;
            if (result.Succeeded)
            {
                SetResultMessage(result);
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddServiceError(result);
        }

        model.Appointment = await _appointmentService.GetDetailsAsync(scope, id);
        if (model.Appointment == null)
            return NotFound();
        return View(model);
    }

    // ---------------- JSON uçları (randevu formundaki zincirli listeler ve boş saatler) ----------------

    // Kliniğin aktif hizmetleri
    [HttpGet]
    public async Task<IActionResult> ServiceOptions(int clinicId)
    {
        var services = await _serviceCatalog.GetAllAsync(clinicId, onlyActive: true);
        return Json(services.Select(s => new
        {
            id = s.Id,
            name = s.Name,
            durationMinutes = s.DurationMinutes,
            price = s.Price,
            text = $"{s.Name} ({s.DurationMinutes} dk, {s.Price:N2} ₺)"
        }));
    }

    // Hizmeti veren hekimler
    [HttpGet]
    public async Task<IActionResult> VetOptions(int serviceId)
    {
        var vets = await _vetService.SearchAsync(serviceId: serviceId);
        return Json(vets.Select(v => new { id = v.Id, name = v.FullName }));
    }

    // Seçilen gün için hekimlerin boş başlangıç saatleri (randevu kurallarıyla aynı kontrol)
    [HttpGet]
    public async Task<IActionResult> Slots(int serviceId, DateOnly date, int? clinicId, int? vetId, int? petId, int? excludeId)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        // Hayvan / randevu Id'leri sadece kullanıcının görebildiği kayıtlar için dikkate alınır
        if (petId.HasValue && await _petService.GetDetailsAsync(scope, petId.Value) == null)
            petId = null;
        if (excludeId.HasValue && await _appointmentService.GetDetailsAsync(scope, excludeId.Value) == null)
            excludeId = null;

        var slots = await _appointmentService.GetAvailableSlotsAsync(serviceId, date, clinicId, vetId, petId, excludeId);
        return Json(slots.Select(s => new
        {
            veterinarianId = s.VeterinarianId,
            veterinarianName = s.VeterinarianName,
            times = s.Times.Select(t => t.ToString("HH:mm"))
        }));
    }

    // ---------------- yardımcılar ----------------

    private async Task<IActionResult> RunAndReturn(int id, Func<UserScope, Task<ServiceResult>> action, string? returnUrl = null)
    {
        var scope = await _scopes.ForPrincipalAsync(User);
        var result = await action(scope);
        var error = HttpErrorFor(result);
        if (error != null)
            return error;
        SetResultMessage(result);
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task FillOptionsAsync(UserScope scope, BookingFormViewModel model)
    {
        // Admin dışındakiler sadece kendi hayvanları için randevu alabilir
        var pets = await _petService.GetListAsync(scope);
        if (!scope.IsAdmin)
            pets = pets.Where(p => p.OwnerId == scope.UserId).ToList();
        model.Pets = pets.Select(p => new SelectListItem(
            scope.IsAdmin && p.OwnerId != scope.UserId ? $"{p.Name} ({p.Owner.FirstName} {p.Owner.LastName})" : $"{p.Name} ({p.Species})",
            p.Id.ToString(), p.Id == model.PetId));

        model.Clinics = new SelectList(await _clinicService.GetAllAsync(), "Id", "Name", model.ClinicId);

        if (model.ClinicId > 0)
        {
            var services = await _serviceCatalog.GetAllAsync(model.ClinicId, onlyActive: true);
            model.Services = services.Select(s => new SelectListItem(
                $"{s.Name} ({s.DurationMinutes} dk, {s.Price:N2} ₺)", s.Id.ToString(), s.Id == model.ServiceId));
        }
        if (model.ServiceId > 0)
        {
            var vets = await _vetService.SearchAsync(serviceId: model.ServiceId);
            model.Vets = vets.Select(v => new SelectListItem(v.FullName, v.Id.ToString(), v.Id == model.VeterinarianId));
        }
    }
}
