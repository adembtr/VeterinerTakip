using VeterinerTakip.Services;

namespace VeterinerTakip.Dtos;

// Rapor uçlarının cevapları: filtre + toplamlar + satırlar (satırlar IReportService kayıtlarıdır)
public record ServiceReportDto(DateOnly? From, DateOnly? To, int TotalAppointments, decimal TotalRevenue,
    List<ServiceReportRow> Rows);

public record VeterinarianReportDto(DateOnly? From, DateOnly? To, int TotalAppointments, decimal TotalRevenue,
    List<VeterinarianReportRow> Rows);

public record MonthlyReportDto(int Year, int TotalAppointments, decimal TotalRevenue, List<MonthlyReportRow> Months);
