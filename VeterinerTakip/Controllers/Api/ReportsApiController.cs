using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerTakip.Dtos;
using VeterinerTakip.Helpers;
using VeterinerTakip.Models;
using VeterinerTakip.Services;

namespace VeterinerTakip.Controllers.Api;

// Yönetim raporları (sadece Admin). Gruplama ve toplamlar ReportService'te LINQ GroupBy ile veritabanında yapılır.
// Ciro sadece "Tamamlandı" durumundaki randevuların ücretlerinden hesaplanır.
[Route("api/reports")]
[Authorize(Roles = Roles.Admin)]
public class ReportsApiController : ApiControllerBase
{
    private readonly IReportService _reports;

    public ReportsApiController(IReportService reports)
    {
        _reports = reports;
    }

    // GET /api/reports/services?from=2026-01-01&to=2026-12-31
    [HttpGet("services")]
    public async Task<ActionResult<ServiceReportDto>> Services([ModelBinder(typeof(IsoDateModelBinder))] DateOnly? from, [ModelBinder(typeof(IsoDateModelBinder))] DateOnly? to)
    {
        if (from.HasValue && to.HasValue && from > to)
            return FieldError("to", "Bitiş tarihi başlangıç tarihinden önce olamaz.");
        var rows = await _reports.ByServiceAsync(from, to);
        return new ServiceReportDto(from, to, rows.Sum(r => r.AppointmentCount), rows.Sum(r => r.Revenue), rows);
    }

    // GET /api/reports/veterinarians?from=&to=
    [HttpGet("veterinarians")]
    public async Task<ActionResult<VeterinarianReportDto>> Veterinarians([ModelBinder(typeof(IsoDateModelBinder))] DateOnly? from, [ModelBinder(typeof(IsoDateModelBinder))] DateOnly? to)
    {
        if (from.HasValue && to.HasValue && from > to)
            return FieldError("to", "Bitiş tarihi başlangıç tarihinden önce olamaz.");
        var rows = await _reports.ByVeterinarianAsync(from, to);
        return new VeterinarianReportDto(from, to, rows.Sum(r => r.AppointmentCount), rows.Sum(r => r.Revenue), rows);
    }

    // GET /api/reports/monthly?year=2026 (yıl verilmezse bu yıl)
    [HttpGet("monthly")]
    public async Task<ActionResult<MonthlyReportDto>> Monthly(int? year)
    {
        var y = year ?? DateTime.Today.Year;
        if (y < 2000 || y > 2100)
            return FieldError("year", "Yıl 2000 ile 2100 arasında olmalıdır.");
        var months = await _reports.MonthlyAsync(y);
        return new MonthlyReportDto(y, months.Sum(m => m.AppointmentCount), months.Sum(m => m.Revenue), months);
    }
}
