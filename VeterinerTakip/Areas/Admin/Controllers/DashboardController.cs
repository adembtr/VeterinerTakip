using Microsoft.AspNetCore.Mvc;
using VeterinerTakip.Services;
using VeterinerTakip.ViewModels.Admin;

namespace VeterinerTakip.Areas.Admin.Controllers;

public class DashboardController : AdminControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly IReportService _reportService;

    public DashboardController(IDashboardService dashboardService, IReportService reportService)
    {
        _dashboardService = dashboardService;
        _reportService = reportService;
    }

    public async Task<IActionResult> Index(string? month = null)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return View(new AdminDashboardViewModel
        {
            Stats = await _dashboardService.GetStatsAsync(),
            MonthlyServices = await _reportService.ByServiceForMonthAsync(month, today),
            CurrentMonthStart = new DateOnly(today.Year, today.Month, 1)
        });
    }

    // Kartta görülen aylık hizmet özetinin CSV'si (aynı servis metodu, aynı ay; sadece Admin, taban sınıftan)
    public async Task<IActionResult> ServicesCsv(string? month = null)
    {
        var summary = await _reportService.ByServiceForMonthAsync(month, DateOnly.FromDateTime(DateTime.Today));
        return File(ReportCsvWriter.ServiceReport(summary), ReportCsvWriter.ContentType,
            ReportCsvWriter.FileName("hizmet-raporu", summary.MonthStart));
    }

    // Aynı ay için hekimlere göre randevu ve ciro (REST API'deki hekim raporuyla aynı ByVeterinarianAsync sorgusu)
    public async Task<IActionResult> VeterinariansCsv(string? month = null)
    {
        var monthStart = ReportService.ResolveMonthStart(month, DateOnly.FromDateTime(DateTime.Today));
        var rows = await _reportService.ByVeterinarianAsync(monthStart, monthStart.AddMonths(1).AddDays(-1));
        return File(ReportCsvWriter.VeterinarianReport(rows), ReportCsvWriter.ContentType,
            ReportCsvWriter.FileName("hekim-raporu", monthStart));
    }
}
