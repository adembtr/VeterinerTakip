using VeterinerTakip.Helpers;
using VeterinerTakip.Models;
using VeterinerTakip.Services;

namespace VeterinerTakip.Dtos;

// Entity -> DTO dönüşümleri. API hiçbir zaman entity (ve içindeki Identity kullanıcısı, parola özeti vb.) döndürmez.
public static class DtoMapper
{
    public static string Time(TimeOnly t) => t.ToString("HH:mm");

    public static ClinicDto ToDto(this Clinic c) =>
        new(c.Id, c.Name, c.Address, c.Phone, c.Email, c.Services.Count(s => s.IsActive), c.Veterinarians.Count);

    public static ClinicDetailDto ToDetailDto(this Clinic c) =>
        new(c.Id, c.Name, c.Address, c.Phone, c.Email,
            c.WorkingHours.OrderBy(h => DayNames.SortKey(h.DayOfWeek))
                .Select(h => new WorkingHourDto(h.DayOfWeek, DayNames.Turkish(h.DayOfWeek), h.IsOpen,
                    h.IsOpen ? Time(h.OpenTime) : null, h.IsOpen ? Time(h.CloseTime) : null))
                .ToList(),
            c.Services.Select(s => s.ToDto(c.Name)).ToList(),
            c.Veterinarians.OrderBy(v => v.FirstName).Select(v => v.ToSummaryDto(c.Name)).ToList());

    public static ServiceDto ToDto(this Service s, string? clinicName = null) =>
        new(s.Id, s.ClinicId, clinicName ?? s.Clinic?.Name ?? "", s.Name, s.Description, s.DurationMinutes, s.Price, s.IsActive);

    public static VeterinarianSummaryDto ToSummaryDto(this Veterinarian v, string? clinicName = null) =>
        new(v.Id, v.FullName, v.ClinicId, clinicName ?? v.Clinic?.Name,
            v.Specialties.Select(s => s.Name).OrderBy(n => n).ToList(),
            v.Services.Where(s => s.IsActive).Select(s => s.Id).OrderBy(id => id).ToList()); // detaydaki gibi sadece aktif hizmetler

    public static VeterinarianDetailDto ToDetailDto(this Veterinarian v) =>
        new(v.Id, v.FullName, v.Title, v.Bio, v.ClinicId, v.Clinic.Name,
            v.Specialties.Select(s => s.Name).OrderBy(n => n).ToList(),
            v.Services.Where(s => s.IsActive).OrderBy(s => s.Name).Select(s => s.ToDto(v.Clinic.Name)).ToList(),
            v.Availabilities.OrderBy(a => DayNames.SortKey(a.DayOfWeek)).ThenBy(a => a.StartTime)
                .Select(a => new AvailabilityDto(a.DayOfWeek, DayNames.Turkish(a.DayOfWeek), Time(a.StartTime), Time(a.EndTime)))
                .ToList());

    public static VetSlotsDto ToDto(this VetSlots s) =>
        new(s.VeterinarianId, s.VeterinarianName, s.ClinicId, s.ClinicName, s.Times.Select(Time).ToList());

    public static PetDto ToDto(this Pet p) =>
        new(p.Id, p.Name, p.Species, p.Breed, p.BirthDate, DisplayHelpers.Age(p.BirthDate), p.WeightKg, p.Gender,
            DisplayHelpers.GenderText(p.Gender), p.PhotoPath, p.OwnerId,
            p.Owner == null ? "" : $"{p.Owner.FirstName} {p.Owner.LastName}".Trim());

    public static VaccinationDto ToDto(this VaccinationItem v) =>
        new(v.Id, v.VaccineName, v.DateGiven, v.NextDueDate, v.Notes, v.Status.ToString(), v.StatusText, v.DaysUntilDue);

    public static PetVaccinationsDto ToVaccinationsDto(int petId, string petName, List<VaccinationItem> items) =>
        new(petId, petName,
            items.OrderByDescending(v => v.DateGiven).Select(ToDto).ToList(),
            items.Where(v => v.Status is VaccinationStatus.Gecikti or VaccinationStatus.Yaklasiyor or VaccinationStatus.Planlandi)
                .OrderBy(v => v.NextDueDate).Select(ToDto).ToList());

    public static AppointmentDto ToDto(this Appointment a, AppointmentPermissions permissions) =>
        new(a.Id, a.Status, DisplayHelpers.StatusText(a.Status), a.StartTime, a.EndTime, a.DurationMinutes, a.Price,
            a.PetId, a.Pet.Name, a.Pet.Owner == null ? "" : $"{a.Pet.Owner.FirstName} {a.Pet.Owner.LastName}".Trim(),
            a.ServiceId, a.Service.Name, a.VeterinarianId, a.Veterinarian.FullName, a.ClinicId, a.Clinic.Name,
            a.OwnerNote, a.RejectReason, a.CreatedAt,
            a.ExaminationNote == null ? null : new ExamNoteDto(a.ExaminationNote.Diagnosis, a.ExaminationNote.Treatment,
                a.ExaminationNote.Notes, a.ExaminationNote.MeasuredWeightKg, a.ExaminationNote.CreatedAt),
            new AppointmentPermissionsDto(permissions.CanCancel, permissions.CanApprove, permissions.CanReject));
}
