using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerTakip.Models;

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
    public List<Appointment> Appointments { get; set; } = new();
}
