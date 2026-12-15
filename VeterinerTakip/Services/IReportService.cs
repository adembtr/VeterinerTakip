namespace VeterinerTakip.Services;

// Rapor satırları (REST API DTO olarak da kullanılır). Ciro sadece "Tamamlandı" randevulardan hesaplanır.
public record ServiceReportRow(int ServiceId, string ServiceName, string ClinicName,
    int AppointmentCount, int CompletedCount, int CancelledOrRejectedCount, decimal Revenue);

public record VeterinarianReportRow(int VeterinarianId, string VeterinarianName, string ClinicName,
    int AppointmentCount, int CompletedCount, int PendingCount, int CancelledOrRejectedCount, decimal Revenue);

public record MonthlyReportRow(int Month, string MonthName, int AppointmentCount, int CompletedCount, decimal Revenue);

// Seçilen ay için hizmet bazında randevu sayısı ve ciro özeti (yönetim paneli kartı; ByServiceAsync ile aynı kural)
public record MonthlyServiceSummary(
    DateOnly MonthStart,
    DateOnly MonthEnd,
    int TotalAppointments,
    int TotalCompleted,
    int TotalCancelledOrRejected,
    decimal TotalRevenue,
    List<ServiceReportRow> Rows);

public interface IReportService
{
    // Hizmet türüne göre randevu sayısı ve ciro (tarih aralığı randevu başlangıcına göre)
    Task<List<ServiceReportRow>> ByServiceAsync(DateOnly? from, DateOnly? to);
    // Seçilen ay (yyyy-MM; boş veya geçersizse içinde bulunulan ay): [ayın 1'i 00:00, sonraki ayın 1'i 00:00)
    Task<MonthlyServiceSummary> ByServiceForMonthAsync(string? month, DateOnly? today = null);
    Task<List<VeterinarianReportRow>> ByVeterinarianAsync(DateOnly? from, DateOnly? to);
    // Bir yılın 12 ayı
    Task<List<MonthlyReportRow>> MonthlyAsync(int year);
}
