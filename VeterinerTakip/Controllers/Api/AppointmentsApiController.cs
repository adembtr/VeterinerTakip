using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerTakip.Dtos;
using VeterinerTakip.Helpers;
using VeterinerTakip.Models;
using VeterinerTakip.Services;

namespace VeterinerTakip.Controllers.Api;

// Randevular. Kapsam: üye kendi hayvanlarının, hekim kendisine gelen, admin tüm randevuları görür.
// Çakışma / saat kuralları AppointmentService'te; ihlal -> 409 ve Türkçe neden.
[Route("api/appointments")]
public class AppointmentsApiController : ApiControllerBase
{
    private readonly IAppointmentService _appointments;
    private readonly IServiceCatalogService _services;

    public AppointmentsApiController(IAppointmentService appointments, IServiceCatalogService services)
    {
        _appointments = appointments;
        _services = services;
    }

    // GET /api/appointments?status=Bekliyor&from=2026-12-01&to=2026-12-31&petId=&vetId=
    [HttpGet]
    public async Task<ActionResult<List<AppointmentDto>>> GetAll(AppointmentStatus? status, [ModelBinder(typeof(IsoDateModelBinder))] DateOnly? from, [ModelBinder(typeof(IsoDateModelBinder))] DateOnly? to,
        int? petId, int? vetId)
    {
        if (from.HasValue && to.HasValue && from > to)
            return FieldError("to", "Bitiş tarihi başlangıç tarihinden önce olamaz.");

        var scope = await GetScopeAsync();
        var filter = new AppointmentFilter { Status = status, From = from, To = to, PetId = petId, VeterinarianId = vetId };
        var list = await _appointments.GetListAsync(scope, filter);
        return list.Select(a => a.ToDto(_appointments.GetPermissions(scope, a))).ToList();
    }

    // GET /api/appointments/7
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentDto>> Get(int id)
    {
        var scope = await GetScopeAsync();
        var a = await _appointments.GetDetailsAsync(scope, id);
        return a == null ? NotFoundError("Randevu bulunamadı.") : a.ToDto(_appointments.GetPermissions(scope, a));
    }

    // POST /api/appointments -> 201 (durum: Bekliyor); çakışma 409, geçersiz alan 400, başkasının hayvanı 404
    [HttpPost]
    [Authorize(Roles = Roles.Uye + "," + Roles.Admin)]
    public async Task<ActionResult<AppointmentDto>> Create(AppointmentCreateDto input)
    {
        var scope = await GetScopeAsync();
        // Klinik verilmezse hizmetin kliniği (hizmet tek bir kliniğe aittir)
        var clinicId = input.ClinicId ?? (await _services.GetByIdAsync(input.ServiceId!.Value))?.ClinicId ?? 0;
        var request = new BookingRequest(input.PetId!.Value, clinicId, input.ServiceId!.Value, input.VeterinarianId!.Value,
            input.StartTime!.Value, input.OwnerNote);

        var result = await _appointments.BookAsync(scope, request);
        if (result.Status == ResultStatus.ValidationError && result.Field == null)
            return FieldError("startTime", result.Message!); // geçmiş saat / 15 dakikalık ızgara dışı
        if (!result.Succeeded)
            return Failure(result);

        var created = await _appointments.GetDetailsAsync(scope, result.Value!.Id);
        return CreatedAtAction(nameof(Get), new { id = created!.Id }, created.ToDto(_appointments.GetPermissions(scope, created)));
    }

    // POST /api/appointments/7/approve (hekim / admin)
    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = Roles.Veteriner + "," + Roles.Admin)]
    public Task<ActionResult<AppointmentDto>> Approve(int id) =>
        RunAsync(id, scope => _appointments.ApproveAsync(scope, id));

    // POST /api/appointments/7/reject  { "reason": "..." } (hekim / admin)
    // Önce yetki (görmediği randevu 404, randevunun hekimi / admin değilse 403), sonra gövde (400).
    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = Roles.Veteriner + "," + Roles.Admin)]
    [AuthorizeBeforeValidation]
    public async Task<ActionResult<AppointmentDto>> Reject(int id, RejectDto input)
    {
        var scope = await GetScopeAsync();
        var existing = await _appointments.GetDetailsAsync(scope, id);
        if (existing == null)
            return NotFoundError("Randevu bulunamadı.");
        if (!_appointments.CanActAsVet(scope, existing))
            return ForbiddenError("Randevuyu sadece ilgili veteriner veya admin reddedebilir.");
        if (!ModelState.IsValid)
            return (ActionResult)InvalidBody();

        return await RunAsync(id, s => _appointments.RejectAsync(s, id, input.Reason!));
    }

    // POST /api/appointments/7/cancel (sahibi veya admin; kurallar serviste)
    [HttpPost("{id:int}/cancel")]
    public Task<ActionResult<AppointmentDto>> Cancel(int id) =>
        RunAsync(id, scope => _appointments.CancelAsync(scope, id));

    // Durum değiştiren işlemler: başarılıysa güncel randevuyu döndürür (200)
    private async Task<ActionResult<AppointmentDto>> RunAsync(int id, Func<UserScope, Task<ServiceResult>> action)
    {
        var scope = await GetScopeAsync();
        var result = await action(scope);
        if (!result.Succeeded)
            return Failure(result);
        var a = (await _appointments.GetDetailsAsync(scope, id))!;
        return a.ToDto(_appointments.GetPermissions(scope, a));
    }
}
