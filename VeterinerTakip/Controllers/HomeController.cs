using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VeterinerTakip.Models;
using VeterinerTakip.Services;
using VeterinerTakip.ViewModels;

namespace VeterinerTakip.Controllers;

public class HomeController : Controller
{
    private readonly IClinicService _clinicService;

    public HomeController(IClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index()
    {
        var clinics = await _clinicService.GetAllAsync();
        return View(new HomeViewModel
        {
            Clinics = clinics,
            VeterinarianCount = clinics.Sum(c => c.Veterinarians.Count),
            ServiceCount = clinics.Sum(c => c.Services.Count(s => s.IsActive))
        });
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
