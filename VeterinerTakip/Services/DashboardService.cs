using Microsoft.EntityFrameworkCore;
using VeterinerTakip.Data;
using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _db;

    public DashboardService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardStats> GetStatsAsync()
    {
        // Üye sayısı: "Uye" rolündeki kullanıcılar (LINQ join ile)
        var memberCount = await (from ur in _db.UserRoles
                                 join r in _db.Roles on ur.RoleId equals r.Id
                                 where r.Name == Roles.Uye
                                 select ur.UserId).CountAsync();

        return new DashboardStats(
            ClinicCount: await _db.Clinics.CountAsync(),
            VeterinarianCount: await _db.Veterinarians.CountAsync(),
            MemberCount: memberCount,
            PetCount: await _db.Pets.CountAsync(),
            PendingAppointmentCount: await _db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Bekliyor),
            ActiveServiceCount: await _db.Services.CountAsync(s => s.IsActive));
    }
}
