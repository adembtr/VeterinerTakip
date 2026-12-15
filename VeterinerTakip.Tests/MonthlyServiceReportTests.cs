using VeterinerTakip.Models;
using VeterinerTakip.Services;

namespace VeterinerTakip.Tests;

// Yönetim paneli "Hizmetlere göre aylık özet" kartının kullandığı ReportService.ByServiceForMonthAsync ve
// ResolveMonthStart testleri. Sabit bugünün tarihi: 15.12.2026 (içinde bulunulan ay: Aralık 2026).
public sealed class MonthlyServiceReportTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 12, 15);
    private static readonly DateOnly CurrentMonthStart = new(2026, 12, 1);

    private readonly BookingTestDb _db = new();

    public void Dispose() => _db.Dispose();

    private Task<MonthlyServiceSummary> MonthSummaryAsync(string? month = null) =>
        _db.NewReportService().ByServiceForMonthAsync(month, Today);

    private int AddAppointment(DateTime start, AppointmentStatus status, int? serviceId = null, decimal price = 500m) =>
        _db.AddExistingAppointment(start, status, serviceId: serviceId, price: price);

    // ================= Ay parametresi ve varsayılan ay =================

    [Theory]
    [InlineData("2026-12", "2026-12-01")]
    [InlineData("2026-01", "2026-01-01")]
    [InlineData("2024-02", "2024-02-01")]
    [InlineData(" 2027-05 ", "2027-05-01")]
    public void ValidMonth_ResolvesToFirstDayOfThatMonth(string month, string expectedFirstDay)
    {
        Assert.Equal(DateOnly.Parse(expectedFirstDay), ReportService.ResolveMonthStart(month, Today));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("2026-00")]
    [InlineData("2026-13")]
    [InlineData("2026-2")]
    [InlineData("2026-12-01")]
    [InlineData("12.2026")]
    [InlineData("12/2026")]
    [InlineData("1999-12")]
    [InlineData("2101-01")]
    [InlineData("2026-12; DROP TABLE Appointments")]
    public void EmptyOrInvalidMonth_FallsBackToCurrentMonthsFirstDay(string? month)
    {
        Assert.Equal(CurrentMonthStart, ReportService.ResolveMonthStart(month, Today));
    }

    [Fact]
    public async Task InvalidMonthParameter_ReturnsCurrentMonth_AndFebruaryRespectsLeapYear()
    {
        var fallback = await MonthSummaryAsync("gecersiz");
        var leapFeb = await MonthSummaryAsync("2024-02");
        var commonFeb = await MonthSummaryAsync("2026-02");

        Assert.Equal((new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)), (fallback.MonthStart, fallback.MonthEnd));
        Assert.Equal((new DateOnly(2024, 2, 1), new DateOnly(2024, 2, 29)), (leapFeb.MonthStart, leapFeb.MonthEnd));
        Assert.Equal((new DateOnly(2026, 2, 1), new DateOnly(2026, 2, 28)), (commonFeb.MonthStart, commonFeb.MonthEnd));
    }

    // ================= Ay sınırları: [1. gün 00:00, sonraki ayın 1. günü 00:00) =================

    [Fact]
    public async Task MonthBoundaries_IncludeFirstDayMidnight_AndLastDayBeforeNextMidnight()
    {
        AddAppointment(new DateTime(2026, 12, 1, 0, 0, 0), AppointmentStatus.Tamamlandi, price: 400m);
        AddAppointment(new DateTime(2026, 12, 31, 23, 59, 0), AppointmentStatus.Tamamlandi, price: 600m);

        var summary = await MonthSummaryAsync("2026-12");

        var row = Assert.Single(summary.Rows);
        Assert.Equal(2, row.AppointmentCount);
        Assert.Equal(1000m, row.Revenue);
        Assert.Equal((2, 1000m), (summary.TotalAppointments, summary.TotalRevenue));
    }

    [Fact]
    public async Task MonthBoundaries_ExcludePreviousMonthEnd_AndNextMonthFirstMidnight()
    {
        AddAppointment(new DateTime(2026, 11, 30, 23, 59, 59), AppointmentStatus.Tamamlandi, price: 350m);
        AddAppointment(new DateTime(2026, 12, 15, 10, 30, 0), AppointmentStatus.Tamamlandi, price: 450m);
        AddAppointment(new DateTime(2027, 1, 1, 0, 0, 0), AppointmentStatus.Tamamlandi, price: 700m);

        var december = await MonthSummaryAsync("2026-12");
        var november = await MonthSummaryAsync("2026-11");
        var january = await MonthSummaryAsync("2027-01");

        Assert.Equal((1, 450m), (december.TotalAppointments, december.TotalRevenue));
        Assert.Equal((1, 350m), (november.TotalAppointments, november.TotalRevenue));
        Assert.Equal((1, 700m), (january.TotalAppointments, january.TotalRevenue));
    }

    // ================= Durum kuralları (API raporuyla aynı) =================

    [Fact]
    public async Task OnlyCompletedAppointmentsContributeToRevenue_WhileAllStatusesCount()
    {
        AddAppointment(new DateTime(2026, 12, 3, 9, 0, 0), AppointmentStatus.Bekliyor, price: 300m);
        AddAppointment(new DateTime(2026, 12, 4, 9, 0, 0), AppointmentStatus.Onaylandi, price: 400m);
        AddAppointment(new DateTime(2026, 12, 5, 9, 0, 0), AppointmentStatus.Reddedildi, price: 500m);
        AddAppointment(new DateTime(2026, 12, 6, 9, 0, 0), AppointmentStatus.Iptal, price: 600m);
        AddAppointment(new DateTime(2026, 12, 7, 9, 0, 0), AppointmentStatus.Tamamlandi, price: 750m);

        var summary = await MonthSummaryAsync("2026-12");

        var row = Assert.Single(summary.Rows);
        Assert.Equal(5, row.AppointmentCount);
        Assert.Equal(1, row.CompletedCount);
        Assert.Equal(2, row.CancelledOrRejectedCount);
        Assert.Equal(750m, row.Revenue);
        Assert.Equal((5, 1, 2, 750m),
            (summary.TotalAppointments, summary.TotalCompleted, summary.TotalCancelledOrRejected, summary.TotalRevenue));
    }

    [Theory]
    [InlineData(AppointmentStatus.Bekliyor)]
    [InlineData(AppointmentStatus.Onaylandi)]
    [InlineData(AppointmentStatus.Reddedildi)]
    [InlineData(AppointmentStatus.Iptal)]
    public async Task NonCompletedStatusAlone_CountsAppointment_WithZeroRevenue(AppointmentStatus status)
    {
        AddAppointment(new DateTime(2026, 12, 10, 11, 0, 0), status, price: 800m);

        var summary = await MonthSummaryAsync("2026-12");

        var row = Assert.Single(summary.Rows);
        Assert.Equal(1, row.AppointmentCount);
        Assert.Equal(0, row.CompletedCount);
        Assert.Equal(0m, row.Revenue);
        Assert.Equal(0m, summary.TotalRevenue);
    }

    // ================= Hizmet bazında toplamlar, sıralama ve API eşliği =================

    [Fact]
    public async Task AggregatesPerService_OrdersByRevenueThenCount_AndMatchesByServiceAsync()
    {
        var surgeryId = _db.AddService("Cerrahi Müdahale", 2500m);
        var vaccineId = _db.AddService("Aşı Uygulaması", 400m);
        var dentalId = _db.AddService("Diş Bakımı", 900m);

        // Muayene (varsayılan hizmet): 2 tamamlandı (1000 ₺) + 1 bekliyor
        AddAppointment(new DateTime(2026, 12, 2, 9, 0, 0), AppointmentStatus.Tamamlandi, _db.ServiceId, 500m);
        AddAppointment(new DateTime(2026, 12, 8, 9, 0, 0), AppointmentStatus.Tamamlandi, _db.ServiceId, 500m);
        AddAppointment(new DateTime(2026, 12, 9, 9, 0, 0), AppointmentStatus.Bekliyor, _db.ServiceId, 500m);

        // Cerrahi Müdahale: 1 tamamlandı (2500 ₺) -> en yüksek ciro
        AddAppointment(new DateTime(2026, 12, 12, 14, 0, 0), AppointmentStatus.Tamamlandi, surgeryId, 2500m);

        // Aşı Uygulaması: 2 onaylandı (0 ₺ ciro, 2 randevu)
        AddAppointment(new DateTime(2026, 12, 18, 10, 0, 0), AppointmentStatus.Onaylandi, vaccineId, 400m);
        AddAppointment(new DateTime(2026, 12, 19, 10, 0, 0), AppointmentStatus.Onaylandi, vaccineId, 400m);

        // Diş Bakımı sadece Kasım ayında: Aralık özetine girmemeli
        AddAppointment(new DateTime(2026, 11, 20, 10, 0, 0), AppointmentStatus.Tamamlandi, dentalId, 900m);

        var report = _db.NewReportService();
        var summary = await report.ByServiceForMonthAsync("2026-12", Today);
        var apiRows = await report.ByServiceAsync(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31));

        Assert.Equal(apiRows, summary.Rows);
        Assert.Equal(new[] { "Cerrahi Müdahale", "Muayene", "Aşı Uygulaması" }, summary.Rows.Select(r => r.ServiceName));
        Assert.Equal(new[] { 1, 3, 2 }, summary.Rows.Select(r => r.AppointmentCount));
        Assert.Equal(new[] { 2500m, 1000m, 0m }, summary.Rows.Select(r => r.Revenue));
        Assert.Equal(6, summary.TotalAppointments);
        Assert.Equal(3, summary.TotalCompleted);
        Assert.Equal(3500m, summary.TotalRevenue);
    }

    [Fact]
    public async Task EmptyMonth_ReturnsNoRows_AndZeroTotals()
    {
        AddAppointment(new DateTime(2026, 12, 10, 10, 0, 0), AppointmentStatus.Tamamlandi, price: 500m);

        var empty = await MonthSummaryAsync("2026-08");

        Assert.Empty(empty.Rows);
        Assert.Equal((0, 0, 0, 0m),
            (empty.TotalAppointments, empty.TotalCompleted, empty.TotalCancelledOrRejected, empty.TotalRevenue));
    }
}
