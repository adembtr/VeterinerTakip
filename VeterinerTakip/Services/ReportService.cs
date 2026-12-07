using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VeterinerTakip.Data;
using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _db;

    public ReportService(ApplicationDbContext db)
    {
        _db = db;
    }

    // Tarih filtresi SQL'de (LINQ Where) uygulanır
    private IQueryable<Appointment> InRange(DateOnly? from, DateOnly? to)
    {
        var query = _db.Appointments.AsNoTracking();
        if (from.HasValue)
        {
            var start = from.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime >= start);
        }
        if (to.HasValue)
        {
            var endExclusive = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime < endExclusive);
        }
        return query;
    }

    public async Task<List<ServiceReportRow>> ByServiceAsync(DateOnly? from, DateOnly? to)
    {
        // LINQ GroupBy SQL'e çevrilir: GROUP BY ServiceId, sayılar ve ciro (sadece Tamamlandı) veritabanında hesaplanır
        var rows = await InRange(from, to)
            .GroupBy(a => new { a.ServiceId, ServiceName = a.Service.Name, ClinicName = a.Clinic.Name })
            .Select(g => new
            {
                g.Key.ServiceId,
                g.Key.ServiceName,
                g.Key.ClinicName,
                Count = g.Count(),
                Completed = g.Count(a => a.Status == AppointmentStatus.Tamamlandi),
                CancelledOrRejected = g.Count(a => a.Status == AppointmentStatus.Iptal || a.Status == AppointmentStatus.Reddedildi),
                Revenue = g.Sum(a => a.Status == AppointmentStatus.Tamamlandi ? (double)a.Price : 0.0)
            })
            .ToListAsync();

        return rows
            .Select(r => new ServiceReportRow(r.ServiceId, r.ServiceName, r.ClinicName, r.Count, r.Completed,
                r.CancelledOrRejected, (decimal)r.Revenue))
            .OrderByDescending(r => r.Revenue).ThenByDescending(r => r.AppointmentCount)
            .ToList();
    }

    public async Task<List<VeterinarianReportRow>> ByVeterinarianAsync(DateOnly? from, DateOnly? to)
    {
        var rows = await InRange(from, to)
            .GroupBy(a => new { a.VeterinarianId, a.Veterinarian.Title, a.Veterinarian.FirstName, a.Veterinarian.LastName, ClinicName = a.Clinic.Name })
            .Select(g => new
            {
                g.Key.VeterinarianId,
                g.Key.Title,
                g.Key.FirstName,
                g.Key.LastName,
                g.Key.ClinicName,
                Count = g.Count(),
                Completed = g.Count(a => a.Status == AppointmentStatus.Tamamlandi),
                Pending = g.Count(a => a.Status == AppointmentStatus.Bekliyor),
                CancelledOrRejected = g.Count(a => a.Status == AppointmentStatus.Iptal || a.Status == AppointmentStatus.Reddedildi),
                Revenue = g.Sum(a => a.Status == AppointmentStatus.Tamamlandi ? (double)a.Price : 0.0)
            })
            .ToListAsync();

        return rows
            .Select(r => new VeterinarianReportRow(r.VeterinarianId, $"{r.Title} {r.FirstName} {r.LastName}".Trim(), r.ClinicName,
                r.Count, r.Completed, r.Pending, r.CancelledOrRejected, (decimal)r.Revenue))
            .OrderByDescending(r => r.Revenue).ThenByDescending(r => r.AppointmentCount)
            .ToList();
    }

    public async Task<List<MonthlyReportRow>> MonthlyAsync(int year)
    {
        var rows = await InRange(new DateOnly(year, 1, 1), new DateOnly(year, 12, 31))
            .GroupBy(a => a.StartTime.Month)
            .Select(g => new
            {
                Month = g.Key,
                Count = g.Count(),
                Completed = g.Count(a => a.Status == AppointmentStatus.Tamamlandi),
                Revenue = g.Sum(a => a.Status == AppointmentStatus.Tamamlandi ? (double)a.Price : 0.0)
            })
            .ToListAsync();

        // Randevusu olmayan aylar da 0 ile listelenir
        var turkish = CultureInfo.GetCultureInfo("tr-TR");
        return Enumerable.Range(1, 12)
            .Select(m =>
            {
                var r = rows.FirstOrDefault(x => x.Month == m);
                return new MonthlyReportRow(m, turkish.DateTimeFormat.GetMonthName(m),
                    r?.Count ?? 0, r?.Completed ?? 0, (decimal)(r?.Revenue ?? 0));
            })
            .ToList();
    }
}
