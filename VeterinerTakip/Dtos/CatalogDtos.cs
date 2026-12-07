namespace VeterinerTakip.Dtos;

// Klinik, hizmet ve hekim bilgileri (herkese açık uçlar). Saatler "HH:mm" metni olarak döner.

public record ClinicDto(int Id, string Name, string Address, string Phone, string? Email,
    int ActiveServiceCount, int VeterinarianCount);

public record WorkingHourDto(DayOfWeek DayOfWeek, string DayName, bool IsOpen, string? OpenTime, string? CloseTime);

public record ClinicDetailDto(int Id, string Name, string Address, string Phone, string? Email,
    List<WorkingHourDto> WorkingHours, List<ServiceDto> Services, List<VeterinarianSummaryDto> Veterinarians);

public record ServiceDto(int Id, int ClinicId, string ClinicName, string Name, string? Description,
    int DurationMinutes, decimal Price, bool IsActive);

public record VeterinarianSummaryDto(int Id, string FullName, int ClinicId, string? ClinicName,
    List<string> Specialties, List<int> ServiceIds);

public record AvailabilityDto(DayOfWeek DayOfWeek, string DayName, string StartTime, string EndTime);

public record VeterinarianDetailDto(int Id, string FullName, string? Title, string? Bio, int ClinicId, string ClinicName,
    List<string> Specialties, List<ServiceDto> Services, List<AvailabilityDto> WeeklyAvailability);

// GET /api/availability: seçilen gün için hekim hekim boş başlangıç saatleri
public record VetSlotsDto(int VeterinarianId, string VeterinarianName, int ClinicId, string ClinicName, List<string> Times);

public record AvailabilityResultDto(int ServiceId, string ServiceName, int DurationMinutes, DateOnly Date,
    List<VetSlotsDto> Veterinarians);
