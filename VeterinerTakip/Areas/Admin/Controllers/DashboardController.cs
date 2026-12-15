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
}
