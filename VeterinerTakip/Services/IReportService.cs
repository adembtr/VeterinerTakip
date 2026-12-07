namespace VeterinerTakip.Services;

// Rapor satırları (REST API DTO olarak da kullanılır). Ciro sadece "Tamamlandı" randevulardan hesaplanır.
public record ServiceReportRow(int ServiceId, string ServiceName, string ClinicName,
    int AppointmentCount, int CompletedCount, int CancelledOrRejectedCount, decimal Revenue);

public record VeterinarianReportRow(int VeterinarianId, string VeterinarianName, string ClinicName,
    int AppointmentCount, int CompletedCount, int PendingCount, int CancelledOrRejectedCount, decimal Revenue);

public record MonthlyReportRow(int Month, string MonthName, int AppointmentCount, int CompletedCount, decimal Revenue);

public interface IReportService
{
    // Hizmet türüne göre randevu sayısı ve ciro (tarih aralığı randevu başlangıcına göre)
    Task<List<ServiceReportRow>> ByServiceAsync(DateOnly? from, DateOnly? to);
    Task<List<VeterinarianReportRow>> ByVeterinarianAsync(DateOnly? from, DateOnly? to);
    // Bir yılın 12 ayı
    Task<List<MonthlyReportRow>> MonthlyAsync(int year);
}
