using Microsoft.AspNetCore.Mvc;
using VeterinerTakip.Services;

namespace VeterinerTakip.Areas.Admin.Controllers;

public class DashboardController : AdminControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _dashboardService.GetStatsAsync());
    }
}
