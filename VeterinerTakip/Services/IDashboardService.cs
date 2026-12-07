namespace VeterinerTakip.Services;

public record DashboardStats(
    int ClinicCount,
    int VeterinarianCount,
    int MemberCount,
    int PetCount,
    int PendingAppointmentCount,
    int ActiveServiceCount);

public interface IDashboardService
{
    Task<DashboardStats> GetStatsAsync();
}
