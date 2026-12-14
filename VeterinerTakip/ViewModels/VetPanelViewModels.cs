using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerTakip.Helpers;
using VeterinerTakip.Models;
using VeterinerTakip.Services;
using VeterinerTakip.ViewModels.Admin;

namespace VeterinerTakip.ViewModels;

public class VetPanelViewModel
{
    public Veterinarian Veterinarian { get; set; } = null!;
    public List<Appointment> Today { get; set; } = new();
    public List<Appointment> Pending { get; set; } = new();
    public List<Appointment> UpcomingApproved { get; set; } = new();
    // Onaylanmış, saati geçmiş ama muayene notu girilmemiş randevular
    public List<Appointment> AwaitingNote { get; set; } = new();
}

// Veterinerin kendi müsaitlik sayfası (yönetim panelindeki form modeli yeniden kullanılır)
public class MyAvailabilityViewModel
{
    public Veterinarian Veterinarian { get; set; } = null!;
    public AvailabilityInput NewSlot { get; set; } = new();
    public IEnumerable<SelectListItem> Days { get; set; } = Enumerable.Empty<SelectListItem>();
}

// Hekim paneli haftalık takvim sayfası
public class VetWeekViewModel
{
    public VetWeek Week { get; set; } = null!;
    public WeekCalendar Calendar { get; set; } = null!;
    public DateOnly Today { get; set; }
    public DateOnly PreviousWeek => Week.WeekStart.AddDays(-7);
    public DateOnly NextWeek => Week.WeekStart.AddDays(7);
    public bool IsCurrentWeek => Today >= Week.WeekStart && Today <= Week.WeekEnd;
}
