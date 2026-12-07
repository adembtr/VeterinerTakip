using System.ComponentModel.DataAnnotations;
using VeterinerTakip.Models;

namespace VeterinerTakip.Dtos;

public record ExamNoteDto(string Diagnosis, string? Treatment, string? Notes, decimal? MeasuredWeightKg, DateTime CreatedAt);

public record AppointmentPermissionsDto(bool CanCancel, bool CanApprove, bool CanReject);

public record AppointmentDto(int Id, AppointmentStatus Status, string StatusText,
    DateTime StartTime, DateTime EndTime, int DurationMinutes, decimal Price,
    int PetId, string PetName, string OwnerName,
    int ServiceId, string ServiceName, int VeterinarianId, string VeterinarianName, int ClinicId, string ClinicName,
    string? OwnerNote, string? RejectReason, DateTime CreatedAt, ExamNoteDto? ExamNote, AppointmentPermissionsDto Permissions);

// POST /api/appointments gövdesi. Klinik verilmezse hizmetin kliniği kullanılır.
public class AppointmentCreateDto
{
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Display(Name = "petId")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Display(Name = "serviceId")]
    public int? ServiceId { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Display(Name = "veterinarianId")]
    public int? VeterinarianId { get; set; }

    [Display(Name = "clinicId")]
    public int? ClinicId { get; set; }

    // Yerel saat, ör. "2026-12-10T10:30:00"
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Display(Name = "startTime")]
    public DateTime? StartTime { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "ownerNote")]
    public string? OwnerNote { get; set; }
}

public class RejectDto
{
    [Required(ErrorMessage = "Red nedeni zorunludur.")]
    [StringLength(500, ErrorMessage = "Red nedeni en fazla {1} karakter olabilir.")]
    public string? Reason { get; set; }
}
