using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerTakip.Models;
using VeterinerTakip.Services;

namespace VeterinerTakip.ViewModels.Admin;

public class AdminAppointmentListViewModel
{
    public AppointmentStatus? Status { get; set; }
    public int? ClinicId { get; set; }
    public int? VetId { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public string? Query { get; set; }
    public IEnumerable<SelectListItem> Clinics { get; set; } = Enumerable.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> Vets { get; set; } = Enumerable.Empty<SelectListItem>();
    public PagedResult<Appointment> Paged { get; set; } = new(Array.Empty<Appointment>(), 1, PagedResult<Appointment>.DefaultPageSize, 0, AppointmentSortKeys.Date, true);
    public IReadOnlyList<Appointment> Appointments => Paged.Items;

    // Sıralama ve sayfa gezgini bağlantılarında korunan filtreler (sort / dir / page hariç)
    public Dictionary<string, string?> FilterRoute => new()
    {
        ["status"] = Status?.ToString(),
        ["clinicId"] = ClinicId?.ToString(),
        ["vetId"] = VetId?.ToString(),
        ["from"] = From?.ToString("yyyy-MM-dd"),
        ["to"] = To?.ToString("yyyy-MM-dd"),
        ["q"] = Query
    };

    // Filtre + geçerli sıralama (sayfa gezgini için)
    public Dictionary<string, string?> PagerRoute
    {
        get
        {
            var route = FilterRoute;
            route["sort"] = Paged.Sort;
            route["dir"] = Paged.Descending ? "desc" : "asc";
            return route;
        }
    }
}
