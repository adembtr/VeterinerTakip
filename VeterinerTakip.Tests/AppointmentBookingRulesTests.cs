using VeterinerTakip.Models;
using VeterinerTakip.Services;
using static VeterinerTakip.Tests.BookingTestDb;

namespace VeterinerTakip.Tests;

// AppointmentService.BookAsync randevu kuralları. Her test kendi bellek içi veritabanını kullanır (xUnit her test için
// sınıfın yeni bir örneğini oluşturur). Örnek veri ve saatler BookingTestDb'de; hizmet süresi 30 dakika.
public sealed class AppointmentBookingRulesTests : IDisposable
{
    private readonly BookingTestDb _db = new();

    public void Dispose() => _db.Dispose();

    private Task<ServiceResult<Appointment>> BookAsync(DateTime start, int? petId = null, int? vetId = null) =>
        _db.NewService().BookAsync(_db.Owner, _db.Request(start, petId, vetId));

    private void AssertRejected(ServiceResult result, ResultStatus status, string reasonPart)
    {
        Assert.False(result.Succeeded);
        Assert.Equal(status, result.Status);
        Assert.Contains(reasonPart, result.Message);
    }

    // ---------- geçerli randevu ----------

    [Fact]
    public async Task ValidBooking_IsAccepted_AsPending_WithServiceDurationAndPrice()
    {
        var start = NextWeek(DayOfWeek.Monday, "10:00");

        var result = await BookAsync(start);

        Assert.True(result.Succeeded, result.Message);
        var a = result.Value!;
        Assert.Equal(AppointmentStatus.Bekliyor, a.Status);
        Assert.Equal(start, a.StartTime);
        Assert.Equal(start.AddMinutes(30), a.EndTime);
        Assert.Equal(30, a.DurationMinutes);
        Assert.Equal(500m, a.Price);
        Assert.Equal(1, _db.CountAppointments());
    }

    // ---------- çakışma (süre dikkate alınır) ----------

    // Mevcut randevu 10:00-10:30. Uç uca (09:30-10:00 ve 10:30-11:00) serbest.
    [Theory]
    [InlineData("09:30")]
    [InlineData("10:30")]
    public async Task TouchingExistingAppointment_EndToStart_IsAllowed(string time)
    {
        _db.AddExistingAppointment(NextWeek(DayOfWeek.Monday, "10:00"), AppointmentStatus.Onaylandi);

        var result = await BookAsync(NextWeek(DayOfWeek.Monday, time));

        Assert.True(result.Succeeded, result.Message);
    }

    // Mevcut randevu 10:00-10:30; 09:45-10:15, 10:00-10:30 ve 10:15-10:45 gerçekten üst üste biner.
    [Theory]
    [InlineData("09:45")]
    [InlineData("10:00")]
    [InlineData("10:15")]
    public async Task OverlappingVetAppointment_IsRejected(string time)
    {
        _db.AddExistingAppointment(NextWeek(DayOfWeek.Monday, "10:00"), AppointmentStatus.Onaylandi);

        var result = await BookAsync(NextWeek(DayOfWeek.Monday, time));

        AssertRejected(result, ResultStatus.Conflict, "başka bir randevusu var");
        Assert.Equal(1, _db.CountAppointments());
    }

    // Mevcut randevunun süresi de hesaba katılır: 60 dakikalık 10:00-11:00 randevusu 10:45'i de kapatır
    [Fact]
    public async Task ExistingAppointmentDuration_IsUsedForOverlap()
    {
        _db.AddExistingAppointment(NextWeek(DayOfWeek.Monday, "10:00"), AppointmentStatus.Bekliyor, durationMinutes: 60);

        var inside = await BookAsync(NextWeek(DayOfWeek.Monday, "10:45"));
        var after = await BookAsync(NextWeek(DayOfWeek.Monday, "11:00"));

        AssertRejected(inside, ResultStatus.Conflict, "başka bir randevusu var");
        Assert.True(after.Succeeded, after.Message);
    }

    [Theory]
    [InlineData(AppointmentStatus.Bekliyor)]
    [InlineData(AppointmentStatus.Onaylandi)]
    public async Task ActiveAppointment_BlocksSameTime(AppointmentStatus status)
    {
        _db.AddExistingAppointment(NextWeek(DayOfWeek.Monday, "10:00"), status);

        var result = await BookAsync(NextWeek(DayOfWeek.Monday, "10:00"));

        AssertRejected(result, ResultStatus.Conflict, "başka bir randevusu var");
    }

    [Theory]
    [InlineData(AppointmentStatus.Iptal)]
    [InlineData(AppointmentStatus.Reddedildi)]
    public async Task CancelledOrRejectedAppointment_DoesNotBlock(AppointmentStatus status)
    {
        _db.AddExistingAppointment(NextWeek(DayOfWeek.Monday, "10:00"), status);

        var result = await BookAsync(NextWeek(DayOfWeek.Monday, "10:00"));

        Assert.True(result.Succeeded, result.Message);
    }

    // Aynı hayvan aynı saatte başka hekimde de olamaz
    [Fact]
    public async Task SamePetWithAnotherVet_AtOverlappingTime_IsRejected()
    {
        _db.AddExistingAppointment(NextWeek(DayOfWeek.Monday, "10:00"), AppointmentStatus.Bekliyor,
            petId: _db.PetId, vetId: _db.SecondVetId);

        var result = await BookAsync(NextWeek(DayOfWeek.Monday, "10:15"));

        AssertRejected(result, ResultStatus.Conflict, "başka bir randevu var");
    }

    // ---------- klinik çalışma saatleri ----------

    // Klinik Pazartesi 09:00-17:00: açılıştan önce veya kapanışta / sonrasında başlayan randevu olmaz
    [Theory]
    [InlineData("08:30")]
    [InlineData("17:00")]
    [InlineData("17:15")]
    public async Task StartOutsideClinicHours_IsRejected(string time)
    {
        var result = await BookAsync(NextWeek(DayOfWeek.Monday, time));

        AssertRejected(result, ResultStatus.Conflict, "çalışma saatleri");
    }

    // 16:45 + 30 dk = 17:15: kapanıştan sonra biter
    [Fact]
    public async Task EndAfterClinicClosing_IsRejected()
    {
        var result = await BookAsync(NextWeek(DayOfWeek.Monday, "16:45"));

        AssertRejected(result, ResultStatus.Conflict, "kapanış saatini");
    }

    // 16:30 + 30 dk = 17:00: tam kapanışta biter, kabul edilir
    [Fact]
    public async Task EndExactlyAtClinicClosing_IsAllowed()
    {
        var result = await BookAsync(NextWeek(DayOfWeek.Monday, "16:30"));

        Assert.True(result.Succeeded, result.Message);
    }

    [Fact]
    public async Task ClinicClosedDay_IsRejected()
    {
        var result = await BookAsync(NextWeek(DayOfWeek.Sunday, "10:00"));

        AssertRejected(result, ResultStatus.Conflict, "günü kapalı");
    }

    // ---------- hekim müsaitliği ----------

    // Klinik Salı açık ama hekimin Salı müsaitliği yok
    [Fact]
    public async Task VetNotWorkingThatDay_IsRejected()
    {
        var result = await BookAsync(NextWeek(DayOfWeek.Tuesday, "10:00"));

        AssertRejected(result, ResultStatus.Conflict, "günü çalışmıyor");
    }

    // Hekim Pazartesi 09:00-12:00 ve 13:00-17:00: öğle arasında başlayan veya araya taşan randevu olmaz
    [Theory]
    [InlineData("12:00")]
    [InlineData("12:30")]
    [InlineData("11:45")]
    public async Task VetNotAvailableAtThatTime_IsRejected(string time)
    {
        var result = await BookAsync(NextWeek(DayOfWeek.Monday, time));

        AssertRejected(result, ResultStatus.Conflict, "müsait değil");
    }

    // Aralığın içinde tam sığan randevu (11:30-12:00, 13:00-13:30) kabul edilir
    [Theory]
    [InlineData("11:30")]
    [InlineData("13:00")]
    public async Task BookingFittingInsideVetAvailability_IsAllowed(string time)
    {
        var result = await BookAsync(NextWeek(DayOfWeek.Monday, time));

        Assert.True(result.Succeeded, result.Message);
    }

    // ---------- 15 dakikalık ızgara ----------

    [Theory]
    [InlineData("10:05")]
    [InlineData("10:20")]
    [InlineData("10:15:30")]
    [InlineData("10:15:00.500")]
    public async Task StartNotOnFifteenMinuteGrid_IsRejected(string time)
    {
        var result = await BookAsync(NextWeek(DayOfWeek.Monday, time));

        AssertRejected(result, ResultStatus.ValidationError, "15 dakikalık");
        Assert.Equal(0, _db.CountAppointments());
    }

    // ---------- geçmiş saat ----------

    [Fact]
    public async Task PastTime_IsRejected()
    {
        var lastMonday = NextWeek(DayOfWeek.Monday, "10:00").AddDays(-14);

        var result = await BookAsync(lastMonday);

        AssertRejected(result, ResultStatus.ValidationError, "Geçmiş");
        Assert.Equal(0, _db.CountAppointments());
    }
}
